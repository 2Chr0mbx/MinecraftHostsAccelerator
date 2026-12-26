$ErrorActionPreference = 'Stop'

$sourceDir = $PSScriptRoot
$projectDir = Split-Path -Parent $sourceDir
$buildDir = Join-Path $projectDir 'build'
$exePath = Join-Path $buildDir 'MinecraftHostsAccelerator.exe'
$manifestPath = Join-Path $sourceDir 'app.manifest'
$windowsDir = [Environment]::GetFolderPath([Environment+SpecialFolder]::Windows)
if ([string]::IsNullOrEmpty($windowsDir)) { $windowsDir = $env:WINDIR }
$cscCandidates = @(
    (Join-Path $windowsDir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'),
    (Join-Path $windowsDir 'Microsoft.NET\Framework\v4.0.30319\csc.exe')
)
$csc = $cscCandidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $csc) { throw 'Cannot find the .NET Framework C# compiler csc.exe.' }
if (-not (Test-Path -LiteralPath $manifestPath)) { throw 'Cannot find app.manifest.' }
if (-not (Test-Path -LiteralPath $buildDir)) { New-Item -ItemType Directory -Path $buildDir | Out-Null }

$sources = @(Get-ChildItem -LiteralPath $sourceDir -Filter '*.cs' | Sort-Object Name | ForEach-Object { $_.FullName })
if ($sources.Count -eq 0) { throw 'No source files found.' }

$arguments = @(
    '/nologo',
    '/target:winexe',
    '/optimize+',
    '/platform:anycpu',
    '/codepage:65001',
    '/warn:4',
    ('/win32manifest:' + $manifestPath),
    ('/out:' + $exePath),
    '/reference:System.dll',
    '/reference:System.Core.dll',
    '/reference:System.Drawing.dll',
    '/reference:System.Windows.Forms.dll'
) + $sources

& $csc @arguments
if ($LASTEXITCODE -ne 0) { throw ('Compilation failed with exit code ' + $LASTEXITCODE) }

$item = Get-Item -LiteralPath $exePath
$hash = (Get-FileHash -LiteralPath $exePath -Algorithm SHA256).Hash
$version = $item.VersionInfo.FileVersion
Write-Output ('Built: ' + $exePath)
Write-Output ('Size: ' + $item.Length + ' bytes')
Write-Output ('FileVersion: ' + $version)
Write-Output ('SHA256: ' + $hash)
