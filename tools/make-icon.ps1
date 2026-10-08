# Regenerates icon.ico: a green disc with three sound arcs and a red "muted" slash.
param([string]$OutputPath = (Join-Path $PSScriptRoot '..\icon.ico'))

Add-Type -AssemblyName System.Drawing

$sizes = 16, 24, 32, 48, 64, 256

function New-IconPng([int]$size) {
    $bitmap = New-Object System.Drawing.Bitmap $size, $size
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = 'AntiAlias'
    $graphics.Clear([System.Drawing.Color]::Transparent)

    $green = [System.Drawing.Color]::FromArgb(29, 185, 84)
    $dark = [System.Drawing.Color]::FromArgb(18, 18, 18)
    $red = [System.Drawing.Color]::FromArgb(235, 40, 40)
    $unit = $size / 100.0

    $graphics.FillEllipse((New-Object System.Drawing.SolidBrush $green), 2 * $unit, 2 * $unit, 96 * $unit, 96 * $unit)

    # Three arcs, widest at the bottom, like the Spotify logo.
    $arcs = @(@{ Width = 70; Top = 22; Pen = 9 }, @{ Width = 56; Top = 38; Pen = 8 }, @{ Width = 42; Top = 54; Pen = 7 })
    foreach ($arc in $arcs) {
        $pen = New-Object System.Drawing.Pen $dark, ($arc.Pen * $unit)
        $pen.StartCap = 'Round'
        $pen.EndCap = 'Round'
        $left = (50 - $arc.Width / 2) * $unit
        $graphics.DrawArc($pen, $left, $arc.Top * $unit, $arc.Width * $unit, $arc.Width * 0.55 * $unit, 200, 140)
    }

    # Mute slash: dark outline first so it stays readable on the green.
    foreach ($stroke in @(@{ Color = $dark; Width = 14 }, @{ Color = $red; Width = 8 })) {
        $pen = New-Object System.Drawing.Pen $stroke.Color, ($stroke.Width * $unit)
        $pen.StartCap = 'Round'
        $pen.EndCap = 'Round'
        $graphics.DrawLine($pen, 18 * $unit, 18 * $unit, 82 * $unit, 82 * $unit)
    }

    $graphics.Dispose()
    $stream = New-Object System.IO.MemoryStream
    $bitmap.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
    $bitmap.Dispose()
    , $stream.ToArray()
}

$images = foreach ($size in $sizes) { , (New-IconPng $size) }

$file = New-Object System.IO.MemoryStream
$writer = New-Object System.IO.BinaryWriter $file
$writer.Write([uint16]0)
$writer.Write([uint16]1)
$writer.Write([uint16]$sizes.Count)

$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $dimension = if ($sizes[$i] -ge 256) { 0 } else { $sizes[$i] }
    $writer.Write([byte]$dimension)
    $writer.Write([byte]$dimension)
    $writer.Write([byte]0)
    $writer.Write([byte]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]32)
    $writer.Write([uint32]$images[$i].Length)
    $writer.Write([uint32]$offset)
    $offset += $images[$i].Length
}
foreach ($image in $images) { $writer.Write($image) }

[System.IO.File]::WriteAllBytes((Resolve-Path -LiteralPath (Split-Path $OutputPath)).Path + '\' + (Split-Path $OutputPath -Leaf), $file.ToArray())
