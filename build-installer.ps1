#requires -Version 5.1
[CmdletBinding()]
param(
    [string]$IsccPath = $env:INNO_SETUP_ISCC,
    [switch]$TestBuild,
    [switch]$SkipAppBuild
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot

if (-not $SkipAppBuild) {
    & (Join-Path $root 'build.ps1')
    if ($LASTEXITCODE -ne 0) {
        throw "Application build failed with exit code $LASTEXITCODE"
    }
}

$candidates = New-Object System.Collections.Generic.List[string]
if (-not [string]::IsNullOrWhiteSpace($IsccPath)) {
    $candidates.Add($IsccPath)
}
$cmd = Get-Command 'ISCC.exe' -ErrorAction SilentlyContinue
if ($null -ne $cmd) {
    $candidates.Add($cmd.Source)
}
$roots = @(
    $env:ProgramFiles,
    ${env:ProgramFiles(x86)},
    (Join-Path $env:LOCALAPPDATA 'Programs'),
    $root,
    (Split-Path -Parent $root)
)
$folders = @('Inno Setup 7', 'Inno Setup 6', 'InnoSetup_7.1.1', 'InnoSetup7', 'InnoSetup')
foreach ($base in $roots) {
    if ([string]::IsNullOrWhiteSpace($base)) { continue }
    foreach ($folder in $folders) {
        $candidates.Add((Join-Path (Join-Path $base $folder) 'ISCC.exe'))
    }
}

$iscc = $null
foreach ($candidate in $candidates) {
    if (-not [string]::IsNullOrWhiteSpace($candidate) -and (Test-Path -LiteralPath $candidate -PathType Leaf)) {
        $iscc = [System.IO.Path]::GetFullPath($candidate)
        break
    }
}
if ($null -eq $iscc) {
    throw 'ISCC.exe not found. Install Inno Setup 7.1.1, or pass -IsccPath C:\path\to\ISCC.exe.'
}

$iss = Join-Path $root 'installer\InnoSetupDesktop.iss'
$arguments = @()
if ($TestBuild) {
    $arguments += '--define=INSTALLER_TEST=1'
}
$arguments += $iss

& $iscc @arguments
if ($LASTEXITCODE -ne 0) {
    throw "Inno Setup installer build failed with exit code $LASTEXITCODE"
}

if ($TestBuild) {
    $output = Join-Path $root 'verify-installer\InnoSetupDesktop-Setup-test.exe'
} else {
    $output = Join-Path $root 'release-artifacts\InnoSetupDesktop-Setup-1.0.2.exe'
}
if (-not (Test-Path -LiteralPath $output)) {
    throw "Expected installer output missing: $output"
}
$file = Get-Item -LiteralPath $output
$hash = (Get-FileHash -LiteralPath $output -Algorithm SHA256).Hash
Write-Host ''
Write-Host "Installer: $($file.FullName)"
Write-Host "Size: $($file.Length) bytes"
Write-Host "SHA256: $hash"
