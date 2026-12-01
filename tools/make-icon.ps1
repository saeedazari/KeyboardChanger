# Generates src/KeyboardChanger.Desktop/Assets/KeyboardChanger.ico.
#
# The icon is a blue rounded square with a white keycap, which stays readable at 16 px in the
# notification area. Re-run this script after changing the design; the committed .ico is the
# build input (ApplicationIcon + embedded tray resource).
#
#   powershell -ExecutionPolicy Bypass -File tools/make-icon.ps1

[CmdletBinding()]
param(
    [string] $OutputPath
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

if ([string]::IsNullOrEmpty($OutputPath)) {
    $scriptDirectory = if ($PSScriptRoot) { $PSScriptRoot } else { Split-Path -Parent $MyInvocation.MyCommand.Path }
    $OutputPath = Join-Path $scriptDirectory '..\src\KeyboardChanger.Desktop\Assets\KeyboardChanger.ico'
}

function New-RoundedPath {
    param([single] $X, [single] $Y, [single] $Width, [single] $Height, [single] $Radius)

    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $diameter = [single]([Math]::Min($Radius * 2, [Math]::Min($Width, $Height)))
    $arc = New-Object System.Drawing.RectangleF($X, $Y, $diameter, $diameter)

    $path.AddArc($arc, 180, 90)
    $arc.X = $X + $Width - $diameter
    $path.AddArc($arc, 270, 90)
    $arc.Y = $Y + $Height - $diameter
    $path.AddArc($arc, 0, 90)
    $arc.X = $X
    $path.AddArc($arc, 90, 90)
    $path.CloseFigure()

    return $path
}

# 256 px is stored as PNG (Vista and later); a DIB that large would bloat the file. Every other
# frame is a 32-bit DIB, because System.Drawing.Icon.ToBitmap and older shell paths cannot decode
# PNG-compressed frames.
function ConvertTo-IconFrame {
    param([System.Drawing.Bitmap] $Bitmap)

    $size = $Bitmap.Width

    if ($size -ge 256) {
        $png = New-Object System.IO.MemoryStream
        $Bitmap.Save($png, [System.Drawing.Imaging.ImageFormat]::Png)
        $bytes = $png.ToArray()
        $png.Dispose()
        return ,$bytes
    }

    $maskStride = [int]([Math]::Floor(($size + 31) / 32) * 4)
    $maskSize = $maskStride * $size

    $buffer = New-Object System.IO.MemoryStream
    $writer = New-Object System.IO.BinaryWriter($buffer)

    # BITMAPINFOHEADER; the height is doubled to cover the XOR image plus the AND mask.
    $writer.Write([UInt32] 40)
    $writer.Write([Int32] $size)
    $writer.Write([Int32] ($size * 2))
    $writer.Write([UInt16] 1)
    $writer.Write([UInt16] 32)
    $writer.Write([UInt32] 0)
    $writer.Write([UInt32] ($size * $size * 4 + $maskSize))
    $writer.Write([Int32] 0)
    $writer.Write([Int32] 0)
    $writer.Write([UInt32] 0)
    $writer.Write([UInt32] 0)

    for ($y = $size - 1; $y -ge 0; $y--) {
        for ($x = 0; $x -lt $size; $x++) {
            $colour = $Bitmap.GetPixel($x, $y)
            $writer.Write([byte] $colour.B)
            $writer.Write([byte] $colour.G)
            $writer.Write([byte] $colour.R)
            $writer.Write([byte] $colour.A)
        }
    }

    # Fully transparent AND mask: alpha in the XOR image does the work.
    $writer.Write((New-Object byte[] $maskSize))
    $writer.Flush()

    $bytes = $buffer.ToArray()
    $writer.Dispose()
    $buffer.Dispose()
    return ,$bytes
}

$sizes = 16, 24, 32, 48, 64, 128, 256
$frames = @()

foreach ($size in $sizes) {
    $bitmap = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)

    try {
        $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $graphics.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
        $graphics.Clear([System.Drawing.Color]::Transparent)

        $accent = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 37, 99, 235))
        $white = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
        $capInk = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 29, 78, 216))

        # Body.
        $body = New-RoundedPath 0 0 $size $size ([single]($size * 0.22))
        $graphics.FillPath($accent, $body)

        # Keycap.
        $inset = [single]($size * 0.17)
        $cap = New-RoundedPath $inset $inset ($size - 2 * $inset) ($size - 2 * $inset) ([single]($size * 0.12))
        $graphics.FillPath($white, $cap)

        # The letter is drawn only where it can still be recognised; below that the keycap alone
        # reads better than a smudge.
        if ($size -ge 32) {
            $font = New-Object System.Drawing.Font(
                'Segoe UI',
                [single]($size * 0.40),
                [System.Drawing.FontStyle]::Bold,
                [System.Drawing.GraphicsUnit]::Pixel)
            $format = New-Object System.Drawing.StringFormat
            $format.Alignment = [System.Drawing.StringAlignment]::Center
            $format.LineAlignment = [System.Drawing.StringAlignment]::Center
            $textArea = New-Object System.Drawing.RectangleF($inset, $inset, ($size - 2 * $inset), ($size - 2 * $inset))
            $graphics.DrawString('S', $font, $capInk, $textArea, $format)
            $font.Dispose()
            $format.Dispose()
        }

        $frames += [pscustomobject]@{ Size = $size; Bytes = (ConvertTo-IconFrame $bitmap) }

        $body.Dispose()
        $cap.Dispose()
        $accent.Dispose()
        $white.Dispose()
        $capInk.Dispose()
    }
    finally {
        $graphics.Dispose()
        $bitmap.Dispose()
    }
}

# ICO container: 6-byte header, one 16-byte directory entry per frame, then the PNG payloads.
$iconStream = New-Object System.IO.MemoryStream
$writer = New-Object System.IO.BinaryWriter($iconStream)

$writer.Write([UInt16] 0)                  # reserved
$writer.Write([UInt16] 1)                  # type: icon
$writer.Write([UInt16] $frames.Count)

$offset = 6 + 16 * $frames.Count
foreach ($frame in $frames) {
    $dimension = if ($frame.Size -ge 256) { 0 } else { $frame.Size }
    $writer.Write([byte] $dimension)       # width
    $writer.Write([byte] $dimension)       # height
    $writer.Write([byte] 0)                # palette
    $writer.Write([byte] 0)                # reserved
    $writer.Write([UInt16] 1)              # colour planes
    $writer.Write([UInt16] 32)             # bits per pixel
    $writer.Write([UInt32] $frame.Bytes.Length)
    $writer.Write([UInt32] $offset)
    $offset += $frame.Bytes.Length
}

foreach ($frame in $frames) {
    $writer.Write($frame.Bytes)
}

$writer.Flush()
$directory = Split-Path -Parent $OutputPath
if (-not (Test-Path $directory)) {
    New-Item -ItemType Directory -Path $directory | Out-Null
}

[System.IO.File]::WriteAllBytes($OutputPath, $iconStream.ToArray())
$writer.Dispose()
$iconStream.Dispose()

Write-Output "Wrote $OutputPath ($($sizes -join ', ') px)"
