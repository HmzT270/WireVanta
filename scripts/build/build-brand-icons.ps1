[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$brand = Join-Path $root 'desktop/src/WireVanta.Desktop/Branding'
New-Item -ItemType Directory -Path $brand -Force | Out-Null

function New-Frame([int] $Size, [float] $Stroke, [float] $NodeRadius) {
    $canvas = [Drawing.Bitmap]::new($Size, $Size, [Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [Drawing.Graphics]::FromImage($canvas)
    $background = [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#181B19'))
    $accent = [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#E6AA45'))
    $pen = [Drawing.Pen]::new($accent, $Stroke)
    $frame = [Drawing.Drawing2D.GraphicsPath]::new()
    $png = [IO.MemoryStream]::new()
    try {
        $graphics.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $graphics.ScaleTransform($Size / 32.0, $Size / 32.0)
        $frame.AddArc(1, 1, 12, 12, 180, 90)
        $frame.AddArc(19, 1, 12, 12, 270, 90)
        $frame.AddArc(19, 19, 12, 12, 0, 90)
        $frame.AddArc(1, 19, 12, 12, 90, 90)
        $frame.CloseFigure()
        $graphics.FillPath($background, $frame)
        $pen.LineJoin = [Drawing.Drawing2D.LineJoin]::Round
        $pen.StartCap = [Drawing.Drawing2D.LineCap]::Round
        $pen.EndCap = [Drawing.Drawing2D.LineCap]::Round
        $left = [Drawing.PointF]::new(6, 8)
        $middle = [Drawing.PointF]::new(16, 14)
        $right = [Drawing.PointF]::new(26, 8)
        $graphics.DrawLines($pen, [Drawing.PointF[]]@($left, [Drawing.PointF]::new(10.5, 23), $middle,
            [Drawing.PointF]::new(21.5, 23), $right))
        foreach ($node in @($left, $middle, $right)) {
            $graphics.FillEllipse($accent, $node.X - $NodeRadius, $node.Y - $NodeRadius, 2 * $NodeRadius, 2 * $NodeRadius)
        }
        $canvas.Save($png, [Drawing.Imaging.ImageFormat]::Png)
        return ,$png.ToArray()
    }
    finally {
        $png.Dispose()
        $frame.Dispose()
        $pen.Dispose()
        $accent.Dispose()
        $background.Dispose()
        $graphics.Dispose()
        $canvas.Dispose()
    }
}

function Write-Icon([string] $Name, [int[]] $Sizes, [float] $Stroke, [float] $NodeRadius) {
    $frames = [Collections.Generic.List[byte[]]]::new()
    foreach ($size in $Sizes) { $frames.Add((New-Frame $size $Stroke $NodeRadius)) }
    $content = [IO.MemoryStream]::new()
    $writer = [IO.BinaryWriter]::new($content)
    try {
        $writer.Write([UInt16]0)
        $writer.Write([UInt16]1)
        $writer.Write([UInt16]$Sizes.Count)
        $offset = 6 + 16 * $Sizes.Count
        for ($index = 0; $index -lt $Sizes.Count; $index++) {
            $size = [byte]($Sizes[$index] % 256)
            $writer.Write($size)
            $writer.Write($size)
            $writer.Write([UInt16]0)
            $writer.Write([UInt16]1)
            $writer.Write([UInt16]32)
            $writer.Write([UInt32]$frames[$index].Length)
            $writer.Write([UInt32]$offset)
            $offset += $frames[$index].Length
        }
        foreach ($frameBytes in $frames) { $writer.Write($frameBytes) }
        $writer.Flush()
        [IO.File]::WriteAllBytes((Join-Path $brand $Name), $content.ToArray())
    }
    finally {
        $writer.Dispose()
        $content.Dispose()
    }
}

Write-Icon 'WireVanta.ico' @(16, 24, 32, 48, 64, 256) 2.9 2.2
Write-Icon 'WireVanta.Tray.ico' @(16, 24, 32, 48) 3.1 2.2
