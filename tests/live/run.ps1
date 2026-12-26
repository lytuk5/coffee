param([ValidateSet('cart3','roles','cancel4','delivery','native','payments','resilience','ux3','extra','review38','shop','survey','preview','checkoutreview','reloadreview','voucherreview','voucherrace','conversations','accountflows','adminaccounts','sessionlock','uiaccess','continuity','boundaries','limits','statement','freeship','historyshift','shopper','foodmenu','foodprogress','cartedit','foodcheckout','foodroute','loyaltychoice','registrationbonus','storehours','mergeflow','billdetails','motion','protections')]
    [string[]]$Cases=@('cart3','roles','cancel4','delivery','native','payments','resilience','ux3','extra','review38','shop','survey','preview','checkoutreview','reloadreview','voucherreview','voucherrace','conversations','accountflows','adminaccounts','sessionlock','uiaccess','continuity','boundaries','limits','statement','freeship','historyshift','shopper','foodmenu','foodprogress','cartedit','foodcheckout','foodroute','loyaltychoice','registrationbonus','storehours','mergeflow','billdetails','motion','protections'))
$ErrorActionPreference='Stop'
if($PSScriptRoot -notlike 'D:\*'){throw 'Keep the source on D'}
# A mixed run must not expose other suites to the synthetic reviewer build.
# Each call creates a separate copy with its own database and server logs.
$regular=@($Cases | Where-Object {$_ -ne 'review38'})
if($regular.Count -and $Cases -contains 'review38'){
    $failedGroups=@()
    try { & $PSCommandPath -Cases $regular }
    catch { $failedGroups+="ordinary ($($_.Exception.Message))" }
    try { & $PSCommandPath -Cases @('review38') }
    catch { $failedGroups+="review38 ($($_.Exception.Message))" }
    if($failedGroups.Count){throw "Failed groups $failedGroups"}
    return
}
$synthetic=$Cases -contains 'review38'
$base='D:\coffee-qa\live'
$dir=Join-Path $base ('suite-'+[guid]::NewGuid().ToString('N'))
$env:TMP=$env:TEMP=$env:HOME=$env:USERPROFILE=$env:LOCALAPPDATA=$env:APPDATA=$env:DOTNET_CLI_HOME=$env:XDG_CACHE_HOME=$env:XDG_CONFIG_HOME=$base
$env:DOTNET_ROOT='D:\coffee-qa\sdk'
$env:NUGET_PACKAGES='D:\coffee-qa\packages'
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE='false'
$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH='false'
$env:DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE='true'
$env:MSBUILDDISABLENODEREUSE='1'
$env:Path='D:\coffee-qa\sdk;D:\node.js'
$env:PLAYWRIGHT_BROWSERS_PATH="$base\browsers"
$env:DOTNET_NOLOGO='1'
New-Item -ItemType Directory $dir | Out-Null
Push-Location $dir
try {
    Write-Output $dir
    if($synthetic){
        node "$PSScriptRoot\prepare.cjs" --synthetic-reviewer
    }else{
        node "$PSScriptRoot\prepare.cjs"
    }
    if($LASTEXITCODE){throw 'Failed to prepare isolated copy'}
    # Validate the actual controller copied by prepare.cjs before starting a server.
    $controller='coffee\Controllers\AccountController.cs'
    $original=Join-Path $PSScriptRoot "..\..\$controller"
    $copy=Join-Path $dir 'app\Controllers\AccountController.cs'
    $same=(Get-FileHash -LiteralPath $original).Hash -eq (Get-FileHash -LiteralPath $copy).Hash
    $hasReviewer=Select-String -LiteralPath $copy -SimpleMatch 'QA_SECOND_REVIEWER' -Quiet
    if($same -eq $synthetic -or [bool]$hasReviewer -ne $synthetic){
        throw 'AccountController does not match the requested test group'
    }
    $mode=if($synthetic){'synthetic'}else{'regular'}
    Write-Output "QA BUILD $mode $($Cases -join ',')"
    dotnet build app -c Release -p:UseSharedCompilation=false -p:RestoreSources=https://api.nuget.org/v3/index.json *> build.log
    if($LASTEXITCODE){Get-Content build.log -Tail 10;throw 'Build failed'}
    $failed=@()
    foreach($case in $Cases){
        node runner.cjs $case *> "$case.log"
        $code=$LASTEXITCODE
        Get-Content "$case.log"

        node "$PSScriptRoot\check-server-log.cjs" $case $mode
        if($code -or $LASTEXITCODE){$failed+=$case}
    }
    if($failed.Count){throw "Failed suites $failed"}
}
finally { Pop-Location }
