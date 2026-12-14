# Builds TimeZoneConverter.exe with the C# compiler that ships with Windows (.NET Framework 4.x).
# No SDK or Visual Studio needed.  Usage:  powershell -ExecutionPolicy Bypass -File build.ps1 [-Test]
param([switch]$Test)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$csc  = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path $csc)) { throw 'csc.exe not found. .NET Framework 4.x is required.' }

$out = Join-Path $root 'dist'
New-Item -ItemType Directory -Force $out | Out-Null
$icon = Join-Path $root 'assets\app.ico'
if (-not (Test-Path $icon)) { & (Join-Path $root 'assets\make-icon.ps1') -OutFile $icon }

$src  = 'TimeParser.cs', 'Settings.cs', 'MainForm.cs', 'Program.cs' | ForEach-Object { Join-Path $root "src\$_" }
$refs = '/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll'

& $csc /nologo /target:winexe /optimize+ /platform:anycpu "/out:$out\TimeZoneConverter.exe" `
    "/win32icon:$icon" "/win32manifest:$root\src\app.manifest" @refs @src
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
Write-Host "Built $out\TimeZoneConverter.exe"

if ($Test) {
    $testExe = Join-Path $env:TEMP 'TimeZoneConverter.Tests.exe'
    & $csc /nologo /target:exe "/out:$testExe" /r:System.dll /r:System.Core.dll `
        (Join-Path $root 'src\TimeParser.cs') (Join-Path $root 'tests\ParserTests.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Test build failed.' }
    & $testExe
    $code = $LASTEXITCODE
    Remove-Item $testExe -ErrorAction SilentlyContinue
    if ($code -ne 0) { throw 'Tests failed.' }
}
