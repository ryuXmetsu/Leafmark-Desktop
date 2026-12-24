Add-Type -AssemblyName System.Drawing
$ErrorActionPreference = 'Stop'
$frames = @()
foreach ($size in @(16,24,32,48,64,128,256)) {
    $bmp = [System.Drawing.Bitmap]::new(($size * 3), ($size * 3))
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.ScaleTransform(($size * 3 / 48), ($size * 3 / 48))
    $g.TranslateTransform(2, 2)
    $handle = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(23,62,48), 6)
    $handle.StartCap = 'Round'; $handle.EndCap = 'Round'
    $edge = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(150,186,126), 8)
    $edge.StartCap = 'Round'; $edge.EndCap = 'Round'
    $g.DrawLine($edge,29,29,41,41)
    $g.DrawLine($handle,29,29,41,41)
    $contrast = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(214,239,157),5)
    $ring = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(47,105,75),3)
    $lens = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(247,248,242))
    $g.DrawEllipse($contrast,1,1,33,33)
    $g.FillEllipse($lens,2,2,31,31); $g.DrawEllipse($ring,2,2,31,31)
    $spiralPen = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(170,197,165),1.1)
    $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $path.AddBezier(18,18,18,14,24,15,24,19)
    $path.AddBezier(24,19,24,25,15,25,13,19)
    $path.AddBezier(13,19,11,12,22,9,27,16)
    $g.DrawPath($spiralPen,$path)
    $medallion = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(234,241,220))
    $g.FillEllipse($medallion,11,11,14,14)
    $points = [System.Drawing.PointF[]]::new(10)
    for ($i=0; $i -lt 10; $i++) {
        $angle = -[Math]::PI / 2 + $i * [Math]::PI / 5
        $radius = if ($i % 2 -eq 0) { 8.2 } else { 3.8 }
        $points[$i] = [System.Drawing.PointF]::new((18 + [Math]::Cos($angle)*$radius),(18 + [Math]::Sin($angle)*$radius))
    }
    $star = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(190,225,133))
    $outline = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(46,101,74),0.7)
    $g.FillPolygon($star,$points); $g.DrawPolygon($outline,$points)
    $small = [System.Drawing.Bitmap]::new($size,$size)
    $sg = [System.Drawing.Graphics]::FromImage($small)
    $sg.InterpolationMode = 'HighQualityBicubic'
    $sg.DrawImage($bmp,0,0,$size,$size)
    $memory = [System.IO.MemoryStream]::new()
    if ($size -eq 256) {
        $small.Save($memory,[System.Drawing.Imaging.ImageFormat]::Png)
    } else {
        # Windows shell icon extraction also needs a valid 1-bit transparency mask.
        $dib = [System.IO.BinaryWriter]::new($memory, [System.Text.Encoding]::UTF8, $true)
        $stride = [int]([Math]::Ceiling($size / 32.0) * 4)
        $dib.Write([uint32]40); $dib.Write([int]$size); $dib.Write([int]($size * 2))
        $dib.Write([uint16]1); $dib.Write([uint16]32)
        $dib.Write([uint32]0); $dib.Write([uint32]($size * $size * 4 + $stride * $size))
        for ($n=0; $n -lt 4; $n++) { $dib.Write([uint32]0) }
        for ($y=$size-1; $y -ge 0; $y--) {
            for ($x=0; $x -lt $size; $x++) {
                $pixel = $small.GetPixel($x,$y)
                $dib.Write([byte]$pixel.B); $dib.Write([byte]$pixel.G)
                $dib.Write([byte]$pixel.R); $dib.Write([byte]$pixel.A)
            }
        }
        for ($y=$size-1; $y -ge 0; $y--) {
            $mask = [byte[]]::new($stride)
            for ($x=0; $x -lt $size; $x++) {
                if ($small.GetPixel($x,$y).A -eq 0) {
                    $mask[[int][Math]::Floor($x / 8.0)] = $mask[[int][Math]::Floor($x / 8.0)] -bor (128 -shr ($x % 8))
                }
            }
            $dib.Write($mask)
        }
        $dib.Dispose()
    }
    $frames += @{ Size=$size; Bytes=$memory.ToArray() }
    foreach ($resource in @($memory,$sg,$small,$outline,$star,$medallion,$path,$spiralPen,$lens,$ring,$contrast,$handle,$edge,$g,$bmp)) { $resource.Dispose() }
}
$stream = [System.IO.File]::Create((Join-Path $PSScriptRoot 'leafmark.ico'))
$writer = [System.IO.BinaryWriter]::new($stream)
try {
    $writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$frames.Count)
    $offset = 6 + 16 * $frames.Count
    foreach ($frame in $frames) {
        $dimension = if ($frame.Size -eq 256) { 0 } else { $frame.Size }
        $writer.Write([byte]$dimension); $writer.Write([byte]$dimension)
        $writer.Write([byte]0); $writer.Write([byte]0)
        $writer.Write([uint16]1); $writer.Write([uint16]32)
        $writer.Write([uint32]$frame.Bytes.Length); $writer.Write([uint32]$offset)
        $offset += $frame.Bytes.Length
    }
    foreach ($frame in $frames) { $writer.Write([byte[]]$frame.Bytes  ) }
} finally { $writer.Dispose(); $stream.Dispose() }

