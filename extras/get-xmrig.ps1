# get-xmrig.ps1 - YD Release 1.2: fetches the OFFICIAL XMRig release (https://github.com/xmrig/xmrig)
# into "mining\xmrig.exe" next to YamatoDesktop.exe, so the opt-in MINING tab has something to run.
# Called once by Build.bat, on the first build only - if mining\xmrig.exe already exists, nothing happens.
# Never overwrites a file the user already placed there by hand. Any failure here (no internet, GitHub
# unreachable, antivirus quarantine...) is non-fatal: the app still builds and runs, the MINING tab just
# shows "xmrig.exe not found" with the same manual instructions as mining\README.txt until this is retried.

param([switch]$CudaOnly)   # Release 1.3: -CudaOnly fetches just the xmrig-cuda plugin (NVIDIA GPU mining)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot   # extras\.. = the YD Release root, next to YamatoDesktop.exe
$miningDir = Join-Path $root 'mining'
$dest = Join-Path $miningDir 'xmrig.exe'

# Release 1.3: the official xmrig-cuda plugin (https://github.com/xmrig/xmrig-cuda) = CUDA backend for NVIDIA cards.
# Picks the newest build the installed driver supports (nvidia-smi header "CUDA Version: 12.4"), unpacks xmrig-cuda.dll + cudart*.dll next to xmrig.exe.
# Never fatal: without the plugin the GPU mode falls back to OpenCL.
function Get-XmrigCuda {
    $cudaDll = Join-Path $miningDir 'xmrig-cuda.dll'
    if (Test-Path $cudaDll) { Write-Host "mining\xmrig-cuda.dll already there - skipping download."; return }
    try {
        New-Item -ItemType Directory -Force -Path $miningDir | Out-Null
        [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12 -bor [Net.SecurityProtocolType]::Tls11 -bor [Net.SecurityProtocolType]::Tls
        $ua = 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36'
        $hdr = @{ 'User-Agent' = $ua; 'Accept' = '*/*' }
        $maxMaj = 12; $maxMin = 9
        try {
            $smi = Join-Path $env:SystemRoot 'System32\nvidia-smi.exe'
            if (Test-Path $smi) { $o = (& $smi 2>&1 | Out-String); if ($o -match 'CUDA Version:\s*(\d+)\.(\d+)') { $maxMaj = [int]$Matches[1]; $maxMin = [int]$Matches[2] } }
        } catch { }
        Write-Host ("Looking up the xmrig-cuda plugin (driver supports CUDA " + $maxMaj + "." + $maxMin + ")...")
        $assets = @()
        try {
            $api = @{ 'User-Agent' = $ua; 'Accept' = 'application/vnd.github+json' }
            $rel = Invoke-RestMethod -Uri 'https://api.github.com/repos/xmrig/xmrig-cuda/releases/latest' -Headers $api -TimeoutSec 15
            foreach ($a in $rel.assets) { if ($a.name -match 'cuda(\d+)_(\d+)-win64\.zip$') { $assets += [pscustomobject]@{ url = $a.browser_download_url; name = $a.name; maj = [int]$Matches[1]; min = [int]$Matches[2] } } }
        } catch { Write-Host ("API unavailable (" + $_.Exception.Message + ") - trying the plain github.com pages...") }
        if ($assets.Count -eq 0) {
            $r = Invoke-WebRequest -Uri 'https://github.com/xmrig/xmrig-cuda/releases/latest' -Headers $hdr -UseBasicParsing -TimeoutSec 15
            $final = $r.BaseResponse.ResponseUri.AbsoluteUri
            if ($final -match '/tag/(v[0-9][^/?#]*)') {
                $tag = $Matches[1]
                $page = Invoke-WebRequest -Uri ("https://github.com/xmrig/xmrig-cuda/releases/expanded_assets/" + $tag) -Headers $hdr -UseBasicParsing -TimeoutSec 15
                foreach ($m in [regex]::Matches($page.Content, 'href="(/xmrig/xmrig-cuda/releases/download/[^"]+?cuda(\d+)_(\d+)-win64\.zip)"')) {
                    $assets += [pscustomobject]@{ url = ("https://github.com" + $m.Groups[1].Value); name = (Split-Path $m.Groups[1].Value -Leaf); maj = [int]$m.Groups[2].Value; min = [int]$m.Groups[3].Value }
                }
            }
        }
        if ($assets.Count -eq 0) { throw "no xmrig-cuda Windows download found." }
        $pick = $assets | Where-Object { ($_.maj -lt $maxMaj) -or ($_.maj -eq $maxMaj -and $_.min -le $maxMin) } | Sort-Object -Property maj, min -Descending | Select-Object -First 1
        if (-not $pick) { throw ("no xmrig-cuda build for CUDA " + $maxMaj + "." + $maxMin + " - update the NVIDIA driver, or use OpenCL.") }
        $tmpDir = Join-Path $env:TEMP ("yd-xmrig-cuda-" + [guid]::NewGuid().ToString('N'))
        New-Item -ItemType Directory -Force -Path $tmpDir | Out-Null
        $zipPath = Join-Path $tmpDir $pick.name
        Write-Host ("Downloading " + $pick.name + "...")
        Invoke-WebRequest -Uri $pick.url -Headers $hdr -UseBasicParsing -OutFile $zipPath -TimeoutSec 180
        Write-Host "Unpacking..."
        Expand-Archive -Path $zipPath -DestinationPath $tmpDir -Force
        $dll = Get-ChildItem -Path $tmpDir -Filter 'xmrig-cuda.dll' -Recurse | Select-Object -First 1
        if (-not $dll) { throw "xmrig-cuda.dll was not found inside the downloaded archive." }
        Get-ChildItem -Path $dll.DirectoryName -Filter '*.dll' | ForEach-Object { Copy-Item -Path $_.FullName -Destination $miningDir -Force }
        Remove-Item -Path $tmpDir -Recurse -Force -ErrorAction SilentlyContinue
        Write-Host ("OK - mining\xmrig-cuda.dll installed (" + $pick.name + ").")
    } catch {
        Write-Host ("Could not fetch the CUDA plugin: " + $_.Exception.Message)
        Write-Host "GPU mining will use OpenCL instead (slower on NVIDIA)."
    }
}
if ($CudaOnly) { Get-XmrigCuda; exit 0 }

if (Test-Path $dest) {
    Write-Host "mining\xmrig.exe already there - skipping download."
    exit 0
}

try {
    New-Item -ItemType Directory -Force -Path $miningDir | Out-Null
    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12 -bor [Net.SecurityProtocolType]::Tls11 -bor [Net.SecurityProtocolType]::Tls

    $headers = @{ 'User-Agent' = 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36'; 'Accept' = '*/*' }
    $url = $null; $name = $null; $tag = $null; $why = @()

    # 1) GitHub API (fast, but api.github.com answers 403 when the IP is rate-limited or shared: VPN, work/campus network)
    try {
        Write-Host "Looking up the latest official XMRig release (github.com/xmrig/xmrig)..."
        $api = @{ 'User-Agent' = $headers['User-Agent']; 'Accept' = 'application/vnd.github+json' }
        $release = Invoke-RestMethod -Uri 'https://api.github.com/repos/xmrig/xmrig/releases/latest' -Headers $api -TimeoutSec 15
        $asset = $release.assets | Where-Object { $_.name -match '(msvc-win64|windows-x64)\.zip$' } | Select-Object -First 1
        if (-not $asset) { $asset = $release.assets | Where-Object { $_.name -match 'win64\.zip$' } | Select-Object -First 1 }
        if ($asset) { $url = $asset.browser_download_url; $name = $asset.name; $tag = $release.tag_name }
    } catch { $why += ("api: " + $_.Exception.Message) }

    # 2) no API: github.com itself. /releases/latest redirects to the tag, expanded_assets lists the files.
    if (-not $url) {
        try {
            Write-Host "API unavailable ($($why -join '; ')) - trying the plain github.com pages..."
            $r = Invoke-WebRequest -Uri 'https://github.com/xmrig/xmrig/releases/latest' -Headers $headers -UseBasicParsing -TimeoutSec 15
            $final = $r.BaseResponse.ResponseUri.AbsoluteUri
            if ($final -match '/tag/(v[0-9][^/?#]*)') { $tag = $Matches[1] }
            if ($tag) {
                $page = Invoke-WebRequest -Uri ("https://github.com/xmrig/xmrig/releases/expanded_assets/" + $tag) -Headers $headers -UseBasicParsing -TimeoutSec 15
                $m = [regex]::Matches($page.Content, 'href="(/xmrig/xmrig/releases/download/[^"]+?(msvc-win64|windows-x64)\.zip)"')
                if ($m.Count -gt 0) { $url = "https://github.com" + $m[0].Groups[1].Value; $name = Split-Path $url -Leaf }
            }
        } catch { $why += ("html: " + $_.Exception.Message) }
    }

    # 3) Direct known official releases fallback (bypasses GitHub API rate limits completely)
    if (-not $url) {
        Write-Host "Trying direct official release download links..."
        $knownVersions = @(
            @{ tag = 'v6.22.2'; file = 'xmrig-6.22.2-msvc-win64.zip' },
            @{ tag = 'v6.22.0'; file = 'xmrig-6.22.0-msvc-win64.zip' },
            @{ tag = 'v6.21.3'; file = 'xmrig-6.21.3-msvc-win64.zip' }
        )
        foreach ($kv in $knownVersions) {
            $testUrl = "https://github.com/xmrig/xmrig/releases/download/$($kv.tag)/$($kv.file)"
            try {
                $headReq = [System.Net.HttpWebRequest]::Create($testUrl)
                $headReq.UserAgent = $headers['User-Agent']
                $headReq.Method = "HEAD"
                $headReq.Timeout = 10000
                $headResp = $headReq.GetResponse()
                if ([int]$headResp.StatusCode -eq 200) {
                    $url = $testUrl
                    $name = $kv.file
                    $tag = $kv.tag
                    $headResp.Close()
                    break
                }
                $headResp.Close()
            } catch {
                $why += ("direct $($kv.tag): " + $_.Exception.Message)
            }
        }
    }

    if (-not $url) { throw ("no Windows x64 download found. " + ($why -join ' | ')) }

    $tmpDir = Join-Path $env:TEMP ("yd-xmrig-" + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Force -Path $tmpDir | Out-Null
    $zipPath = Join-Path $tmpDir $name

    Write-Host ("Downloading " + $name + " (" + $tag + ")...")
    Invoke-WebRequest -Uri $url -Headers $headers -UseBasicParsing -OutFile $zipPath -TimeoutSec 180

    Write-Host "Unpacking..."
    Expand-Archive -Path $zipPath -DestinationPath $tmpDir -Force

    $exe = Get-ChildItem -Path $tmpDir -Filter 'xmrig.exe' -Recurse | Select-Object -First 1
    if (-not $exe) { throw "xmrig.exe was not found inside the downloaded archive." }

    Copy-Item -Path $exe.FullName -Destination $dest -Force
    Remove-Item -Path $tmpDir -Recurse -Force -ErrorAction SilentlyContinue

    Write-Host ("OK - mining\xmrig.exe installed (" + $tag + "). Edit -> MINING is ready to use.")
    exit 0
}
catch {
    Write-Host ("Could not fetch XMRig automatically: " + $_.Exception.Message)
    Write-Host "Mining will show as unavailable until xmrig.exe is placed in mining\ by hand - see mining\README.txt."
    exit 0   # never fail the build over this
}
