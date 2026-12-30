# Generates the crescent icons for the package, and the 300 x 300 tile for the Store listing.
# The widget-picker previews are real captures: see scripts\make-screenshots.ps1.
# Run with Windows PowerShell 5.1:  powershell -File scripts\make-assets.ps1
Add-Type -AssemblyName System.Drawing
$out = Join-Path $PSScriptRoot '..\src\PrayerWidget\Assets'
New-Item -ItemType Directory -Force $out | Out-Null
$accent = [System.Drawing.Color]::FromArgb(255, 0, 120, 212)

function New-Crescent([int]$size, [string]$name, [bool]$tile, [System.Drawing.Color]$color = $accent) {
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
    $g.FillRegion((New-Object System.Drawing.SolidBrush $color), $region)
    # small star
    $s = [single]($size * 0.10)
    $cx = [single]($size * 0.70); $cy = [single]($size * 0.36)
    $pts = for ($i = 0; $i -lt 10; $i++) {
        $r = if ($i % 2 -eq 0) { $s } else { $s * 0.42 }
        $a = [Math]::PI / 5 * $i - [Math]::PI / 2
        New-Object System.Drawing.PointF ([single]($cx + $r * [Math]::Cos($a))), ([single]($cy + $r * [Math]::Sin($a)))
    }
    $g.FillPolygon((New-Object System.Drawing.SolidBrush $color), [System.Drawing.PointF[]]$pts)
    $bmp.Save((Join-Path $out $name), [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose()
}


New-Crescent 50 'StoreLogo.png' $false
New-Crescent 44 'Square44x44Logo.png' $false
New-Crescent 150 'Square150x150Logo.png' $false
New-Crescent 64 'Icon.png' $false
# The widget's header icon follows the board's text colour, so it matches any colour setting.
New-Crescent 64 'IconLight.png' $false ([System.Drawing.Color]::FromArgb(255, 26, 26, 26))
New-Crescent 64 'IconDark.png' $false ([System.Drawing.Color]::White)
$out = Join-Path $PSScriptRoot '..\docs\store\images'
New-Item -ItemType Directory -Force $out | Out-Null
New-Crescent 300 'tile-300x300.png' $false
Get-ChildItem $out | Select-Object Name, Length
