param(
    [string]$Version = "",
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64",
    [switch]$SkipTests
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$solution = Join-Path $root "FMOrigins.sln"
$project = Join-Path $root "src\FMOrigins\FMOrigins.csproj"
$distDir = Join-Path $root "dist"

$versionProps = @()
if (-not [string]::IsNullOrWhiteSpace($Version)) {
    if ($Version -notmatch '^\d+\.\d+\.\d+$') {
        throw "Sürüm biçimi X.Y.Z olmalı (örn. 1.8.0). Verilen: $Version"
    }
    $versionProps = @(
        "-p:Version=$Version",
        "-p:AssemblyVersion=$Version.0",
        "-p:FileVersion=$Version.0",
        "-p:InformationalVersion=$Version"
    )
}

Write-Host "==> Restore: $solution" -ForegroundColor Cyan
dotnet restore $solution
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

if (-not $SkipTests) {
    Write-Host "==> Test: $solution" -ForegroundColor Cyan
    dotnet test $solution -c $Configuration --no-restore
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

if (Test-Path $distDir) {
    Remove-Item $distDir -Recurse -Force
}
New-Item -ItemType Directory -Path $distDir | Out-Null

Write-Host "==> Publish ($Runtime, $Configuration): $project" -ForegroundColor Cyan
dotnet publish $project `
    -c $Configuration `
    -r $Runtime `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:DebugType=none `
    @versionProps `
    -o $distDir
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$exePath = Join-Path $distDir "FMOrigins.exe"
if (-not (Test-Path $exePath)) {
    throw "Beklenen çıktı bulunamadı: $exePath"
}

$hashInfo = Get-FileHash -LiteralPath $exePath -Algorithm SHA256
@{
    file      = "FMOrigins.exe"
    algorithm = "SHA256"
    hash      = $hashInfo.Hash
    version   = if ($Version) { $Version } else { "Directory.Build.props" }
    runtime   = $Runtime
} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $distDir "checksums.json") -Encoding utf8

"$($hashInfo.Hash)  FMOrigins.exe" | Out-File -LiteralPath (Join-Path $distDir "SHA256SUMS.txt") -Encoding ascii

Write-Host "==> Derleme tamamlandı: $distDir" -ForegroundColor Green
