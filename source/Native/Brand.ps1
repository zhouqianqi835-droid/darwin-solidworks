# Render the same chevron used by the WPF header at Windows shell icon sizes.
param([Parameter(Mandatory=$true)][string]$OutputPath)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$sizes = @(16,24,32,48,64,128,256)
$images = [System.Collections.Generic.List[byte[]]]::new()
foreach ($size in $sizes) {
    $image = [Drawing.Bitmap]::new($size,$size)
    $g = [Drawing.Graphics]::FromImage($image)
    $path = [Drawing.Drawing2D.GraphicsPath]::new()
    $buffer = [IO.MemoryStream]::new()
    $dark = [Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(16,21,24))
    $lime = [Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(190,245,116))
    try {
        $g.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $g.ScaleTransform($size/64.0,$size/64.0)
        $path.AddArc(1,1,26,26,180,90)
        $path.AddArc(37,1,26,26,270,90)
        $path.AddArc(37,37,26,26,0,90)
        $path.AddArc(1,37,26,26,90,90)
        $path.CloseFigure()
        $g.FillPath($dark,$path)
        foreach ($x in 12,28) {
            $g.FillPolygon($lime,[Drawing.Point[]]@(
                [Drawing.Point]::new($x,14),[Drawing.Point]::new(($x+10),14),
                [Drawing.Point]::new(($x+28),32),[Drawing.Point]::new(($x+10),50),
                [Drawing.Point]::new($x,50),[Drawing.Point]::new(($x+18),32)))
        }
        $image.Save($buffer,[Drawing.Imaging.ImageFormat]::Png)
        $images.Add($buffer.ToArray())
    } finally {
        $lime.Dispose(); $dark.Dispose(); $buffer.Dispose(); $path.Dispose(); $g.Dispose(); $image.Dispose()
    }
}
$writer = [IO.BinaryWriter]::new([IO.File]::Create($OutputPath))
try {
    $writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$sizes.Length)
    $offset = 6 + $sizes.Length * 16
    for ($i=0; $i -lt $sizes.Length; $i++) {
        $n=[byte]($sizes[$i]%256)
        $writer.Write($n); $writer.Write($n); $writer.Write([uint16]0)
        $writer.Write([uint16]1); $writer.Write([uint16]32)
        $writer.Write([int]$images[$i].Length); $writer.Write([int]$offset)
        $offset += $images[$i].Length
    }
    foreach ($bytes in $images) { $writer.Write($bytes) }
} finally { $writer.Dispose() }
