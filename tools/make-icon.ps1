param(
    [string]$OutFile = (Join-Path (Split-Path -Parent $PSScriptRoot) "assets\leanwin.ico")
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

function New-RoundedPath([single]$x, [single]$y, [single]$w, [single]$h, [single]$radius) {
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $radius * 2
    $path.AddArc($x, $y, $d, $d, 180, 90)
    $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

$sizes = @(16, 24, 32, 48, 64, 128, 256)
$pngBytes = @()

$navy = [System.Drawing.Color]::FromArgb(15, 27, 51)
$accent = [System.Drawing.Color]::FromArgb(56, 132, 255)
$green = [System.Drawing.Color]::FromArgb(46, 184, 114)
$white = [System.Drawing.Color]::White

foreach ($size in $sizes) {
    $bmp = New-Object System.Drawing.Bitmap $size, $size
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
    $g.Clear([System.Drawing.Color]::Transparent)

    $radius = [single]([Math]::Max(2, [int]($size * 0.22)))
    $bg = New-RoundedPath 0 0 $size $size $radius
    $bgBrush = New-Object System.Drawing.SolidBrush $navy
    $g.FillPath($bgBrush, $bg)

    # vertical accent bar near the left edge
    $barRadius = [single]([Math]::Max(1, [int]($size * 0.05)))
    $barW = [single]([Math]::Max(2, [int]($size * 0.09)))
    $barX = [single]([int]($size * 0.16))
    $barY = [single]([int]($size * 0.24))
    $barH = [single]([int]($size * 0.52))
    $bar = New-RoundedPath $barX $barY $barW $barH $barRadius
    $barBrush = New-Object System.Drawing.SolidBrush $accent
    $g.FillPath($barBrush, $bar)

    # crisp geometric "L"
    $cell = [single]([Math]::Max(2, [int]($size * 0.075)))
    $lx = [single]([int]($size * 0.38))
    $ly = [single]([int]($size * 0.28))
    $lh = [single]([int]($size * 0.44))
    $lw = [single]([int]($size * 0.24))
    $wBrush = New-Object System.Drawing.SolidBrush $white
    $g.FillRectangle($wBrush, $lx, $ly, $cell, $lh)
    $g.FillRectangle($wBrush, $lx, $ly + $lh - $cell, $lw, $cell)

    # green status dot
    $dot = [single]([Math]::Max(2, [int]($size * 0.11)))
    $dotBrush = New-Object System.Drawing.SolidBrush $green
    $g.FillEllipse($dotBrush, [single]([int]($size * 0.68)), [single]([int]($size * 0.56)), $dot, $dot)

    $g.Dispose()
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $pngBytes += ,($ms.ToArray())
    $ms.Dispose()
    $bmp.Dispose()
    $bgBrush.Dispose(); $barBrush.Dispose(); $wBrush.Dispose(); $dotBrush.Dispose()
    $bg.Dispose(); $bar.Dispose()
}

# ICO container with PNG-compressed images (Windows Vista and newer).
$ico = New-Object System.IO.MemoryStream
$writer = New-Object System.IO.BinaryWriter $ico
$writer.Write([UInt16]0)
$writer.Write([UInt16]1)
$writer.Write([UInt16]$sizes.Count)

$offset = 6 + (16 * $sizes.Count)
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $size = $sizes[$i]
    $data = $pngBytes[$i]
    $dim = if ($size -ge 256) { 0 } else { $size }
    $writer.Write([Byte]$dim)
    $writer.Write([Byte]$dim)
    $writer.Write([Byte]0)
    $writer.Write([Byte]0)
    $writer.Write([UInt16]1)
    $writer.Write([UInt16]32)
    $writer.Write([UInt32]$data.Length)
    $writer.Write([UInt32]$offset)
    $offset += $data.Length
}

foreach ($data in $pngBytes) { $writer.Write($data) }
$writer.Flush()

$dir = Split-Path -Parent $OutFile
if (-not (Test-Path $dir)) { New-Item -ItemType Directory -Path $dir | Out-Null }
[System.IO.File]::WriteAllBytes($OutFile, $ico.ToArray())
$writer.Dispose()
$ico.Dispose()

Write-Host "Wrote $OutFile ($([math]::Round((Get-Item $OutFile).Length / 1KB, 1)) KB)"
