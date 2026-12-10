[CmdletBinding()]
param(
    [switch]$DebugBuild
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$fw = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319"
if (-not (Test-Path (Join-Path $fw "csc.exe"))) {
    $fw = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319"
}
$csc = Join-Path $fw "csc.exe"
if (-not (Test-Path $csc)) {
    throw "C# compiler not found. Windows 10/11 should ship .NET Framework 4.x."
}

$references = @(
    "System.dll",
    "System.Core.dll",
    "System.Drawing.dll",
    "System.Runtime.Serialization.dll",
    "System.Windows.Forms.dll"
)

$refArgs = @()
foreach ($reference in $references) {
    $refArgs += "/r:`"$(Join-Path $fw $reference)`""
}

$sources = @()
foreach ($file in Get-ChildItem (Join-Path $root "src\*.cs")) {
    $sources += "`"$($file.FullName)`""
}

$dist = Join-Path $root "dist"
if (-not (Test-Path $dist)) {
    New-Item -ItemType Directory -Path $dist | Out-Null
}
$output = Join-Path $dist "LeanWin.exe"

$cscArgs = @(
    "/nologo",
    "/target:winexe",
    "/platform:anycpu",
    "/codepage:65001",
    "/win32manifest:`"$root\app.manifest`"",
    "/out:`"$output`""
)

$icon = Join-Path $root "assets\leanwin.ico"
if (Test-Path $icon) {
    $cscArgs += "/win32icon:`"$icon`""
}

if (-not $DebugBuild) {
    $cscArgs += "/optimize+"
    $cscArgs += "/debug-"
}

$cscArgs += $refArgs
$cscArgs += $sources

Write-Host "Compiling LeanWin..."
& $csc $cscArgs
if ($LASTEXITCODE -ne 0) {
    throw "Build failed with exit code $LASTEXITCODE"
}

$info = Get-Item $output
Write-Host ""
Write-Host "Built: $output"
Write-Host "Size:  $([math]::Round($info.Length / 1KB)) KB"
Write-Host ""
Write-Host "The exe embeds an 'administrator' manifest, so Windows will ask for elevation."
