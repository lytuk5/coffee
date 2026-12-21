param([ValidateSet('cart3','roles','cancel4','delivery','native','payments','resilience','ux3','extra','review38','shop','survey','preview')]
    [string[]]$Cases=@('cart3','roles','cancel4','delivery','native','payments','resilience','ux3','extra','review38','shop','survey','preview'))
$ErrorActionPreference='Stop'
if($PSScriptRoot -notlike 'D:\*'){throw 'Keep the source on D'}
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
    node "$PSScriptRoot\prepare.cjs"
    if($LASTEXITCODE){throw 'Failed to prepare isolated copy'}
    dotnet build app -c Release -p:UseSharedCompilation=false -p:RestoreSources=https://api.nuget.org/v3/index.json *> build.log
    if($LASTEXITCODE){Get-Content build.log -Tail 10;throw 'Build failed'}
    $failed=@()
    foreach($case in $Cases){
        node runner.cjs $case *> "$case.log"
        $code=$LASTEXITCODE
        Get-Content "$case.log"
        if($code){$failed+=$case}
    }
    if($failed.Count){throw "Failed suites $failed"}
}
finally { Pop-Location }
