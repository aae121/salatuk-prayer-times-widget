# Generates the package and widget-picker images (crescent icon + preview screenshots).
# Run with Windows PowerShell 5.1:  powershell -File scripts\make-assets.ps1
Add-Type -AssemblyName System.Drawing
$out = Join-Path $PSScriptRoot '..\src\PrayerWidget\Assets'
New-Item -ItemType Directory -Force $out | Out-Null
$accent = [System.Drawing.Color]::FromArgb(255, 0, 120, 212)

function New-Crescent([int]$size, [string]$name, [bool]$tile) {
    $bmp = New-Object System.Drawing.Bitmap $size, $size
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.Clear([System.Drawing.Color]::Transparent)
    $pad = [int]($size * 0.12)
    $d = $size - 2 * $pad
    $outer = New-Object System.Drawing.Drawing2D.GraphicsPath
    $outer.AddEllipse($pad, $pad, $d, $d)
    $inner = New-Object System.Drawing.Drawing2D.GraphicsPath
    $off = [int]($d * 0.30)
    $inner.AddEllipse($pad + $off, $pad - [int]($d * 0.08), $d, $d)
    $region = New-Object System.Drawing.Region $outer
    $region.Exclude($inner)
    $g.FillRegion((New-Object System.Drawing.SolidBrush $accent), $region)
    # small star
    $s = [single]($size * 0.10)
    $cx = [single]($size * 0.70); $cy = [single]($size * 0.36)
    $pts = for ($i = 0; $i -lt 10; $i++) {
        $r = if ($i % 2 -eq 0) { $s } else { $s * 0.42 }
        $a = [Math]::PI / 5 * $i - [Math]::PI / 2
        New-Object System.Drawing.PointF ([single]($cx + $r * [Math]::Cos($a))), ([single]($cy + $r * [Math]::Sin($a)))
    }
    $g.FillPolygon((New-Object System.Drawing.SolidBrush $accent), [System.Drawing.PointF[]]$pts)
    $bmp.Save((Join-Path $out $name), [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose()
}

function New-Preview([string]$name, [bool]$dark) {
    $w = 300; $h = 304
    $bmp = New-Object System.Drawing.Bitmap $w, $h
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'; $g.TextRenderingHint = 'AntiAliasGridFit'
    $bg = if ($dark) { [System.Drawing.Color]::FromArgb(255, 44, 44, 44) } else { [System.Drawing.Color]::FromArgb(255, 251, 251, 251) }
    $fg = if ($dark) { [System.Drawing.Color]::White } else { [System.Drawing.Color]::FromArgb(255, 26, 26, 26) }
    $sub = if ($dark) { [System.Drawing.Color]::FromArgb(255, 170, 170, 170) } else { [System.Drawing.Color]::FromArgb(255, 96, 96, 96) }
    $emph = if ($dark) { [System.Drawing.Color]::FromArgb(255, 58, 58, 58) } else { [System.Drawing.Color]::FromArgb(255, 238, 238, 238) }
    $acc = if ($dark) { [System.Drawing.Color]::FromArgb(255, 96, 205, 255) } else { $accent }
    $g.Clear($bg)
    $f = 'Segoe UI Variable Text'
    $bold = New-Object System.Drawing.Font $f, 13, ([System.Drawing.FontStyle]::Bold), ([System.Drawing.GraphicsUnit]::Pixel)
    $big = New-Object System.Drawing.Font $f, 16, ([System.Drawing.FontStyle]::Bold), ([System.Drawing.GraphicsUnit]::Pixel)
    $reg = New-Object System.Drawing.Font $f, 13, ([System.Drawing.FontStyle]::Regular), ([System.Drawing.GraphicsUnit]::Pixel)
    $small = New-Object System.Drawing.Font $f, 11, ([System.Drawing.FontStyle]::Regular), ([System.Drawing.GraphicsUnit]::Pixel)
    $fgB = New-Object System.Drawing.SolidBrush $fg; $subB = New-Object System.Drawing.SolidBrush $sub; $accB = New-Object System.Drawing.SolidBrush $acc
    $right = New-Object System.Drawing.StringFormat; $right.Alignment = 'Far'
    $g.DrawString('Cairo, Egypt', $big, $fgB, 16, 14)
    $g.DrawString('6 Shaban 1448', $small, $subB, 16, 38)
    $g.DrawString('Friday, 15 January 2027', $small, $subB, 16, 53)
    $g.FillRectangle((New-Object System.Drawing.SolidBrush $emph), 12, 76, $w - 24, 30)
    $g.DrawString('Asr', $bold, $accB, 20, 83)
    $g.DrawString('in 1h 12m', $bold, $accB, (New-Object System.Drawing.RectangleF 20, 83, ($w - 40), 20), $right)
    $rows = @(@('Fajr','5:21 AM'),@('Sunrise','6:52 AM'),@('Dhuhr','12:04 PM'),@('Asr','2:57 PM'),@('Maghrib','5:17 PM'),@('Isha','6:39 PM'))
    $y = 118
    foreach ($r in $rows) {
        $isNext = $r[0] -eq 'Asr'
        $font = if ($isNext) { $bold } else { $reg }
        $brush = if ($isNext) { $accB } else { $fgB }
        $g.DrawString($r[0], $font, $brush, 16, $y)
        $g.DrawString($r[1], $font, $brush, (New-Object System.Drawing.RectangleF 16, $y, ($w - 32), 20), $right)
        $y += 28
    }
    $bmp.Save((Join-Path $out $name), [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose()
}

New-Crescent 50 'StoreLogo.png' $false
New-Crescent 44 'Square44x44Logo.png' $false
New-Crescent 150 'Square150x150Logo.png' $false
New-Crescent 64 'Icon.png' $false
New-Preview 'Screenshot.png' $false
New-Preview 'ScreenshotDark.png' $true
Get-ChildItem $out | Select-Object Name, Length
