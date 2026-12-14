# Draws the app icon (a clock face with a globe-blue ring) and writes a multi-size PNG .ico file.
param([string]$OutFile = (Join-Path $PSScriptRoot 'app.ico'))
Add-Type -AssemblyName System.Drawing

function New-ClockPng([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap $size, $size
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.Clear([System.Drawing.Color]::Transparent)
    $pad = [Math]::Max(1, $size * 0.04)
    $d = $size - 2 * $pad
    $blue = [System.Drawing.Color]::FromArgb(255, 0, 103, 192)
    $g.FillEllipse((New-Object System.Drawing.SolidBrush $blue), $pad, $pad, $d, $d)
    $inner = $size * 0.13
    $g.FillEllipse([System.Drawing.Brushes]::White, $pad + $inner, $pad + $inner, $d - 2 * $inner, $d - 2 * $inner)
    $c = $size / 2.0
    $pen = New-Object System.Drawing.Pen $blue, ([Math]::Max(1.5, $size * 0.075))
    $pen.StartCap = 'Round'; $pen.EndCap = 'Round'
    $g.DrawLine($pen, $c, $c, $c, $c - $size * 0.25)          # minute hand -> 12
    $g.DrawLine($pen, $c, $c, $c + $size * 0.18, $c + $size * 0.05) # hour hand -> ~3
    $dot = [Math]::Max(2, $size * 0.09)
    $g.FillEllipse((New-Object System.Drawing.SolidBrush $blue), $c - $dot / 2, $c - $dot / 2, $dot, $dot)
    $g.Dispose()
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    return ,$ms.ToArray()
}

$sizes = 16, 24, 32, 48, 64, 128, 256
$pngs = $sizes | ForEach-Object { ,(New-ClockPng $_) }
$fs = [System.IO.File]::Create($OutFile)
$w = New-Object System.IO.BinaryWriter $fs
$w.Write([UInt16]0); $w.Write([UInt16]1); $w.Write([UInt16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]; $b = if ($s -ge 256) { 0 } else { $s }
    $w.Write([byte]$b); $w.Write([byte]$b); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([UInt16]1); $w.Write([UInt16]32)
    $w.Write([UInt32]$pngs[$i].Length); $w.Write([UInt32]$offset)
    $offset += $pngs[$i].Length
}
foreach ($p in $pngs) { $w.Write($p) }
$w.Close()
Write-Host "Wrote $OutFile"
