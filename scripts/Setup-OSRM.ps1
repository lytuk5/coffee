param(
    [string]$Root = 'D:\OSRM',
    [string]$Name = 'coffee-osrm',
    [ValidateRange(1024,65535)][int]$Port = 5050
)
$ErrorActionPreference = 'Stop'
$image = 'ghcr.io/project-osrm/osrm-backend@sha256:e1929ae2818226284d7ef007329098a30851c11528ab3712bc9c8d68da78278b'
$url = "http://127.0.0.1:$Port/route/v1/driving/106.698200,10.772500;106.705600,10.787800?overview=false"

function Invoke-Docker {
    & docker.exe @args
    if ($LASTEXITCODE -ne 0) { throw "Docker failed: $($args[0]). Xem loi o tren roi chay lai." }
}

function Test-Engine {
    $ErrorActionPreference = 'Continue'
    $os = docker.exe info --format '{{.OSType}}' 2>$null
    return ($LASTEXITCODE -eq 0 -and $os -eq 'linux')
}

function Confirm-Route {
    foreach ($attempt in 1..60) {
        try {
            $result = Invoke-RestMethod $url -TimeoutSec 3
            if ($result.code -eq 'Ok' -and $result.routes[0].distance -gt 0) {
                Write-Host "OK - http://127.0.0.1:$Port - Tuyen thu: $($result.routes[0].distance) m" -ForegroundColor Green
                return
            }
        } catch { }
        Start-Sleep 2
    }
    docker.exe logs --tail 12 $Name
    throw "Chua tinh duoc tuyen duong. Kiem tra docker logs $Name"
}

function Test-Download($Path, $Expected) {
    if (!(Test-Path -LiteralPath $Path -PathType Leaf)) { return $false }
    $hash = [Security.Cryptography.MD5]::Create()
    $stream = [IO.File]::OpenRead($Path)
    try {
        return [BitConverter]::ToString($hash.ComputeHash($stream)).Replace('-', '') -eq $Expected
    } finally {
        $stream.Dispose()
        $hash.Dispose()
    }
}

function Get-VietnamMap {
    $source = Join-Path $Root 'data'
    New-Item -ItemType Directory -Path $source -Force | Out-Null
    $file = Join-Path $source 'vn.osm.pbf'
    if (!(Test-Path $file)) {
        Write-Host 'Tai ban do Viet Nam tu Geofabrik...'
        $link = 'https://download.geofabrik.de/asia/vietnam/vietnam-latest.osm.pbf'
        $checksum = curl.exe -fsSL --retry 3 "$link.md5"
        if ($LASTEXITCODE -ne 0 -or $checksum -notmatch '^([0-9a-f]{32})\s') { throw 'Khong doc duoc ma kiem tra ban do.' }
        $expected = $Matches[1]
        if (!(Test-Download "$file.part" $expected)) {
            curl.exe -fL --retry 3 -o "$file.part" $link
            if ($LASTEXITCODE -ne 0 -or !(Test-Download "$file.part" $expected)) {
                throw 'Ban do tai chua du hoac sai ma kiem tra. Hay chay lai.'
            }
        }
        Move-Item -LiteralPath "$file.part" -Destination $file
    }
    return $source
}

try {
    $desktop = @('D:\Docker\App', "$env:ProgramFiles\Docker\Docker", "$env:LOCALAPPDATA\Programs\DockerDesktop") |
        Where-Object { Test-Path "$_\Docker Desktop.exe" } | Select-Object -First 1
    if ($desktop) { $env:Path += ";$desktop\resources\bin" }
    if (!(Get-Command docker.exe -ErrorAction SilentlyContinue)) { throw 'Hay cai Docker Desktop va mo lai file nay.' }
    if (!(Test-Engine)) {
        if ($desktop) { Start-Process "$desktop\Docker Desktop.exe" -WindowStyle Hidden }
        Write-Host 'Dang cho Docker Desktop (Linux containers)...'
        foreach ($i in 1..60) {
            Start-Sleep 3
            if (Test-Engine) { break }
        }
        if (!(Test-Engine)) { throw 'Hay mo Docker Desktop, chon Linux containers va chay lai.' }
    }
    if ($Root -eq 'D:\OSRM' -and !(Test-Path 'D:\')) { $Root = Join-Path $env:LOCALAPPDATA 'OSRM' }
    $dir = Join-Path $Root 'hcm'
    Write-Host "Du lieu: $dir"
    if (!(Test-Path "$dir\addresses.tsv") -or !(Test-Path "$dir\hcm.osrm.mldgr")) {
        New-Item -ItemType Directory -Path $dir -Force | Out-Null
        if (!(Test-Path "$dir\hcm.osm.pbf")) {
            $source = Get-VietnamMap
            Write-Host 'Cat khu vuc TP.HCM va vung lan can...'
            $clip = 'apt-get update && apt-get install -y --no-install-recommends osmium-tool && osmium extract -O -s complete_ways -b 106.1,10.25,107.35,11.4 /source/vn.osm.pbf -o /data/clip.tmp.osm.pbf'
            Invoke-Docker run --rm -v "${source}:/source:ro" -v "${dir}:/data" $image sh -c $clip
            Move-Item "$dir\clip.tmp.osm.pbf" "$dir\hcm.osm.pbf"
        }
    }
    if (!(Test-Path "$dir\addresses.tsv")) {
        Write-Host 'Tao danh muc dia chi giao hang...'
        $build = 'apt-get update && apt-get install -y --no-install-recommends python3-pyosmium && python3 /scripts/build-addresses.py /data'
        Invoke-Docker run --rm -v "${PSScriptRoot}:/scripts:ro" -v "${dir}:/data" $image sh -c $build
    }
    if ((Invoke-Docker ps -a --format '{{.Names}}') -contains $Name) {
        $binding = Invoke-Docker inspect --format '{{json .HostConfig.PortBindings}}' $Name | ConvertFrom-Json
        $endpoint = $binding.'5000/tcp'
        if ($endpoint.Count -ne 1 -or $endpoint[0].HostIp -ne '127.0.0.1' -or $endpoint[0].HostPort -ne "$Port") {
            throw "Container $Name da ton tai voi cong khac. Khong ghi de."
        }
        Invoke-Docker start $Name
        Confirm-Route
        Invoke-Docker update --restart unless-stopped $Name | Out-Null
        exit 0
    }
    $marker = Join-Path $dir '.setup-in-progress'
    if ((Test-Path $marker) -or !(Test-Path "$dir\hcm.osrm.cell_metrics") -or !(Test-Path "$dir\hcm.osrm.mldgr")) {
        Set-Content -Path $marker -Value 'Processing'
        $mount = "${dir}:/data"
        Invoke-Docker run --rm -v $mount $image osrm-extract -t 3 -p /opt/car.lua /data/hcm.osm.pbf
        Invoke-Docker run --rm -v $mount $image osrm-partition -t 3 /data/hcm.osrm
        Invoke-Docker run --rm -v $mount $image osrm-customize -t 3 /data/hcm.osrm
        Remove-Item -LiteralPath $marker
    }
    Invoke-Docker run -d --name $Name --restart unless-stopped -p "127.0.0.1:${Port}:5000" -v "${dir}:/data:ro" $image osrm-routed --algorithm mld /data/hcm.osrm
    Confirm-Route
} catch {
    Write-Host "LOI: $_" -ForegroundColor Red
    exit 1
}
