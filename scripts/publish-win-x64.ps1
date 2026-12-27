param(
    [string]$Version = "",
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64",
    [switch]$SkipTests
)

$root = Split-Path -Parent $PSScriptRoot
& (Join-Path $root "build-windows.ps1") -Version $Version -Configuration $Configuration -Runtime $Runtime -SkipTests:$SkipTests
