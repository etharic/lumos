$ErrorActionPreference = 'Stop'
$Root = Split-Path -Parent $PSScriptRoot
$Project = Join-Path $Root 'RedFilter\RedFilter.csproj'
$Tests = Join-Path $Root 'RedFilter.Tests\RedFilter.Tests.csproj'
$Artifacts = Join-Path $Root 'artifacts'
$Publish = Join-Path $Artifacts 'publish\win-x64'
$Installer = Join-Path $Artifacts 'installer'

Write-Host 'Lumos release build' -ForegroundColor Cyan
Write-Host '1/4 Running regression tests...'
dotnet test $Tests -c Release
if ($LASTEXITCODE -ne 0) { throw 'Tests failed.' }

Write-Host '2/4 Publishing self-contained win-x64 build...'
if (Test-Path $Publish) { Remove-Item $Publish -Recurse -Force }
dotnet publish $Project -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:PublishTrimmed=false -o $Publish
if ($LASTEXITCODE -ne 0) { throw 'Publish failed.' }

$Exe = Join-Path $Publish 'Lumos.exe'
if (!(Test-Path $Exe)) { throw 'Published Lumos.exe was not produced.' }

Write-Host '3/4 Verifying Algorithm V1 lock...'
$expected = @{}
Get-Content (Join-Path $Root 'LOCKED-ALGORITHM-V1.sha256') | ForEach-Object {
    if ($_ -match '^([0-9a-fA-F]{64})\s+(.+)$') { $expected[$matches[2].Replace('/','\')] = $matches[1].ToLowerInvariant() }
}
foreach ($rel in @('RedFilter\Core\ColorMatrix.cs','RedFilter\Core\ColorReferenceEngine.cs')) {
    $actual = (Get-FileHash (Join-Path $Root $rel) -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($expected[$rel] -ne $actual) { throw "Algorithm V1 lock failed for $rel" }
}

Write-Host '4/4 Looking for Inno Setup...'
$isccCandidates = @(
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles(x86)\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
) | Where-Object { $_ -and (Test-Path $_) }

if ($isccCandidates.Count -gt 0) {
    New-Item -ItemType Directory -Force -Path $Installer | Out-Null
    & $isccCandidates[0] (Join-Path $PSScriptRoot 'Lumos.iss')
    if ($LASTEXITCODE -ne 0) { throw 'Installer compilation failed.' }
    Write-Host "Installer created under: $Installer" -ForegroundColor Green
} else {
    Write-Host 'Inno Setup 6 not found. Portable/self-contained Lumos.exe is ready.' -ForegroundColor Yellow
    Write-Host 'Install Inno Setup 6 and rerun this script to also create Lumos Setup.' -ForegroundColor Yellow
}

Write-Host "Published app: $Exe" -ForegroundColor Green
