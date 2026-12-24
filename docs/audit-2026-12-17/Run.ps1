# Offline test runner. Only copies sources to a new temp folder. Never launches Program.Main.
[CmdletBinding()]
param([switch]$GL, [switch]$Video)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..\..')).Path
$work = Join-Path ([IO.Path]::GetTempPath()) ('YamatoAudit-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $work | Out-Null
Write-Host "Temporary workspace $work"
foreach ($part in 'src','wallpapers','YamatoCore.csproj','app.manifest') {
    Copy-Item -LiteralPath (Join-Path $root $part) -Destination $work -Recurse
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Checks.cs') -Destination (Join-Path $work 'src\Tests\Audit.cs')
Set-Content -LiteralPath (Join-Path $work 'NuGet.Config') -Encoding UTF8 -Value '<configuration><packageSources><clear /></packageSources></configuration>'
Push-Location -LiteralPath $work
$oldTemp = $env:TEMP
$oldTmp = $env:TMP
try {
    $env:TEMP = $work
    $env:TMP = $work
    dotnet build YamatoCore.csproj -c Release -o ./test -p:YamatoTests=true -p:StartupObject=Yamato.Test -p:OutputType=Exe -p:EnableTrimAnalyzer=false -p:NuGetAudit=false --nologo -v q
    if ($LASTEXITCODE -ne 0) { throw 'Cannot compile audit checks' }
    if ($Video) {
        # Synthetic local stream, no sound or external inputs.
        ffmpeg -nostdin -loglevel error -f lavfi -i 'testsrc2=size=320x180:rate=24' -t 6 -an -c:v libx264 -pix_fmt yuv420p ./sample.mp4
        if ($LASTEXITCODE -ne 0) { throw 'Cannot prepare video fixture' }
    }
    $mode = if ($GL -or $Video) { 'gl' } else { 'logic' }
    dotnet ./test/YamatoCore.dll $mode
    $rc = $LASTEXITCODE
} finally {
    $env:TEMP = $oldTemp
    $env:TMP = $oldTmp
    Pop-Location
}
exit $rc
