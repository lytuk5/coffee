param([string[]]$Cases=@('Routing','RoutingOffline','Online','CartIsolation','Guest','Member','Operations','Security'),[switch]$Browser)
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$dir=Join-Path $root coffee
$previousPassword=$env:COFFEE_TEST_PASSWORD
$liveKey=$env:Geoapify__ApiKey
$env:ASPNETCORE_ENVIRONMENT='Development'
$env:Delivery__Provider='Geoapify'
$env:BankTransfer__BankCode='MB'
$env:BankTransfer__BankName='Test bank'
$env:BankTransfer__AccountNumber='0000000000'
$env:BankTransfer__AccountName='TEST ONLY'
$env:Logging__LogLevel__Default='Error'
$mock=$null
if (($Cases -ne 'GeoapifyLive')) {
    $mock=Start-Process node -ArgumentList 'mock-route.cjs' -WorkingDirectory $PSScriptRoot -WindowStyle Hidden -PassThru
}
$failed=@()
try {
    foreach($case in $Cases){
        $db='CafeDuaHauTest_'+[guid]::NewGuid().ToString('N')
        $env:ConnectionStrings__CafeDatabase="Server=(localdb)\MSSQLLocalDB;Database=$db;Trusted_Connection=True;TrustServerCertificate=True"
        $port=Get-Random -Minimum 20000 -Maximum 40000
        $env:ASPNETCORE_URLS="http://127.0.0.1:$port"
        $env:Geoapify__ApiKey=if($case -eq 'GeoapifyLive'){$liveKey}else{'local-fixture'}
        $env:MockOffline=if($case -eq 'RoutingOffline'){'true'}else{'false'}
        "Running $case"
        if($case -eq 'Operations'){$env:BankTransfer__WebhookApiKey=[guid]::NewGuid().ToString('N')}else{$env:BankTransfer__WebhookApiKey=''}
        $probe="$env:ASPNETCORE_URLS/Menu"
        $env:ASPNETCORE_ENVIRONMENT='Development'
        if ($case -eq 'Security') {
            $httpsPort=Get-Random -Minimum 40001 -Maximum 50000
            $env:ASPNETCORE_ENVIRONMENT='Production'
            $env:ASPNETCORE_URLS+=";https://localhost:$httpsPort"
            $probe="https://localhost:$httpsPort/Menu"
        }
        sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -Q "CREATE DATABASE [$db]"
        if ($LASTEXITCODE) { throw 'Cannot create the isolated database.' }
        $app = $null
        try{
            sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -I -f 65001 -d $db -i "$dir/Database/CafeDuaHau.sql"
            if ($LASTEXITCODE) { throw 'Database First SQL setup failed.' }
            $app=Start-Process dotnet -ArgumentList 'bin/Release/net10.0/do_an_1.dll' -WorkingDirectory $dir -WindowStyle Hidden -PassThru
            for($i=0;$i -lt 60;$i++){
                if($app.HasExited -or $mock.HasExited){throw 'Server failed'}
                try{$null=Invoke-WebRequest $probe -SkipCertificateCheck -TimeoutSec 5;break}catch{Start-Sleep -Milliseconds 350}
            }
            if($i -ge 60 -or $app.HasExited){throw 'Startup failed'}
            if ($case -eq 'Security') {
                & "$PSScriptRoot/security-regression.ps1" -Database $db -Port $httpsPort -HttpPort $port -BuildDir "$dir/bin/Release/net10.0"
                continue
            }
            if((Invoke-WebRequest "$env:ASPNETCORE_URLS/Cart/Add" -Method Post -SkipHttpErrorCheck).StatusCode -ne 400){throw 'Expected 400'}
            if((Invoke-WebRequest "$env:ASPNETCORE_URLS/missing-test" -SkipHttpErrorCheck).StatusCode -ne 404){throw 'Expected 404'}
            if($case -eq 'GeoapifyLive'){
                sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -d $db -Q "UPDATE OnlineSettings SET ShopAddress='Test store',ShopPin='106.705600,10.787800',PricePerKm=5000,FreeKm=0,MaxKm=10,Paused=0,Opens='00:00',Closes='00:00'"
                if($LASTEXITCODE){throw 'Fixture failed'}
                node "$PSScriptRoot/browser-geoapify.cjs"
                if($LASTEXITCODE){throw 'Geoapify checkout failed'}
                continue
            }
            $env:COFFEE_TEST_PASSWORD=[guid]::NewGuid().ToString('N')
            $argsCase=@{}
            if($case -eq 'CartIsolation'){$argsCase.Guest=$true}
            if($case -eq 'Operations'){$argsCase.Webhook=$true}
            if($case -eq 'Cancellation'){$argsCase.Online=$true}
            elseif($case -ne 'Member'){$argsCase[$case]=$true}
            & "$PSScriptRoot/checkout-regression.ps1" -Database $db -Port $port @argsCase
            if($case -eq 'Cancellation'){
                node "$PSScriptRoot/browser-cancellation.cjs"
                if($LASTEXITCODE){throw 'Cancellation browser test failed'}
            }
            if($Browser -and $case -eq 'Online'){
                node "$PSScriptRoot/browser-checkout.cjs"
                if($LASTEXITCODE){throw 'Browser checkout failed'}
            }
        }catch{$failed+=$case;Write-Warning "$case $_ $($_.ScriptStackTrace)"}
        finally{
            if($app -and !$app.HasExited){$app.Kill();$app.WaitForExit()}
            sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -Q "IF DB_ID('$db') IS NOT NULL DROP DATABASE [$db]"
        }
    }
} finally {
    $env:COFFEE_TEST_PASSWORD=$previousPassword
    $env:Geoapify__ApiKey=$liveKey
    if($mock -and !$mock.HasExited){$mock.Kill()}
}
if($failed){throw "Failed $failed"}
