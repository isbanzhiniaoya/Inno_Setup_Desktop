#requires -Version 5.1
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$sourceDir = Join-Path $root 'src'
$distDir = Join-Path $root 'dist'
$icon = Join-Path $root 'assets\app.ico'
$output = Join-Path $distDir 'InnoSetupDesktop.exe'

if (-not (Test-Path -LiteralPath $csc)) { throw "C# compiler not found: $csc" }
if (-not (Test-Path -LiteralPath $icon)) { throw "Builder icon not found: $icon" }

New-Item -ItemType Directory -Force -Path $distDir | Out-Null
$sources = @(Get-ChildItem -LiteralPath $sourceDir -Filter '*.cs' -File | Sort-Object Name | ForEach-Object { $_.FullName })
if ($sources.Count -eq 0) { throw "No C# source files in $sourceDir" }

$compilerArguments = @(
    '/nologo',
    '/target:winexe',
    '/optimize+',
    '/platform:anycpu',
    '/warn:4'
)
$compilerArguments += ('/win32icon:' + $icon)
$compilerArguments += ('/out:' + $output)
$compilerArguments += @(
    '/r:System.dll',
    '/r:System.Core.dll',
    '/r:System.Drawing.dll',
    '/r:System.Windows.Forms.dll'
)
$compilerArguments += $sources

& $csc @compilerArguments
if ($LASTEXITCODE -ne 0) { throw "C# compilation failed with exit code $LASTEXITCODE" }
if (-not (Test-Path -LiteralPath $output)) { throw "Builder output missing: $output" }

$item = Get-Item -LiteralPath $output
$hash = (Get-FileHash -LiteralPath $output -Algorithm SHA256).Hash
Write-Host "Builder: $($item.FullName)"
Write-Host "Size: $($item.Length) bytes"
Write-Host "SHA256: $hash"
