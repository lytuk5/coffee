# Use PowerShell 7. Never pass the key on the command line.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$project = Join-Path $root 'coffee'
$tests = Join-Path $root 'tests/GrabMapsTests'
$secret = Read-Host 'Geoapify API key' -AsSecureString
try {
    $key = [Net.NetworkCredential]::new('', $secret).Password.Trim()
    if ($key -notmatch '^[a-zA-Z0-9_-]{16,128}$') { throw 'Invalid key format' }
    $previous = $env:Geoapify__ApiKey
    try {
        $env:Geoapify__ApiKey = $key
        dotnet run --project $tests -c Release -- --geoapify-live
        if ($LASTEXITCODE) { throw 'Public route test failed. Settings unchanged.' }
    } finally { $env:Geoapify__ApiKey = $previous }
    @{ 'Geoapify:ApiKey' = $key; 'Delivery:Provider' = 'Geoapify' } |
        ConvertTo-Json -Compress | dotnet user-secrets set --project $project
    if ($LASTEXITCODE) { throw 'Could not save development settings.' }
    Write-Host 'Geoapify enabled for Development. Restart the web application.'
} finally {
    $secret.Dispose()
    $key = $null
}
