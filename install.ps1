# Installs Time Zone Converter for the current user (no admin needed):
# copies the exe to %LOCALAPPDATA%\Programs\TimeZoneConverter and adds a Start Menu shortcut.
# Usage:  powershell -ExecutionPolicy Bypass -File install.ps1  [-Desktop] [-Uninstall]
param([switch]$Desktop, [switch]$Uninstall)
$ErrorActionPreference = 'Stop'

$dir      = Join-Path $env:LOCALAPPDATA 'Programs\TimeZoneConverter'
$exe      = Join-Path $dir 'TimeZoneConverter.exe'
$startLnk = Join-Path ([Environment]::GetFolderPath('Programs')) 'Time Zone Converter.lnk'
$deskLnk  = Join-Path ([Environment]::GetFolderPath('Desktop')) 'Time Zone Converter.lnk'

if ($Uninstall) {
    Remove-Item $startLnk, $deskLnk -ErrorAction SilentlyContinue
    Remove-Item $dir -Recurse -Force -ErrorAction SilentlyContinue
    Write-Host 'Uninstalled.'
    return
}

$src = Join-Path $PSScriptRoot 'dist\TimeZoneConverter.exe'
if (-not (Test-Path $src)) { $src = Join-Path $PSScriptRoot 'TimeZoneConverter.exe' }
if (-not (Test-Path $src)) { throw 'TimeZoneConverter.exe not found. Run build.ps1 first.' }

New-Item -ItemType Directory -Force $dir | Out-Null
Copy-Item $src $exe -Force

$shell = New-Object -ComObject WScript.Shell
$targets = @($startLnk)
if ($Desktop) { $targets += $deskLnk }
foreach ($lnkPath in $targets) {
    $lnk = $shell.CreateShortcut($lnkPath)
    $lnk.TargetPath = $exe
    $lnk.WorkingDirectory = $dir
    $lnk.Description = 'Convert a time from any timezone to yours'
    $lnk.IconLocation = "$exe,0"
    $lnk.Save()
}
Write-Host "Installed to $exe"
Write-Host 'Find "Time Zone Converter" in the Start Menu. Right-click it > Pin to taskbar for one-click access.'
