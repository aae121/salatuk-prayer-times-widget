# Captures every screenshot from the real card templates, using headless Microsoft Edge:
#   src\PrayerWidget\Assets\Screenshot*.png   the widget picker previews
#   docs\images\*.png                         README
#   docs\store\images\*.png                   Microsoft Store listing (1920 x 1080)
# Run "dotnet run --project tools\PreviewData" first so the sample cards are current.
# Needs preview\vendor.js (cd preview; npm install; node build.js).
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$edge = @("${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe", "$env:ProgramFiles\Microsoft\Edge\Application\msedge.exe") |
    Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $edge) { throw 'Microsoft Edge not found.' }
$base = 'http://127.0.0.1:5173/preview/preview.html'

# Start the preview server unless it is already running.
$server = $null
try { Invoke-WebRequest $base -UseBasicParsing -TimeoutSec 2 | Out-Null }
catch {
    $server = Start-Process node -ArgumentList (Join-Path $root 'preview\serve.js') -PassThru -WindowStyle Hidden
    Start-Sleep 2
}

$edgeProfile = Join-Path ([IO.Path]::GetTempPath()) 'prayer-widget-shots'
function Save-Shot([string]$query, [string]$file, [int]$width, [int]$height, [double]$scale) {
    New-Item -ItemType Directory -Force (Split-Path $file) | Out-Null
    $p = Start-Process $edge -PassThru -WindowStyle Hidden -ArgumentList @(
        '--headless=new', '--disable-gpu', '--hide-scrollbars', "--force-device-scale-factor=$scale",
        "--user-data-dir=$edgeProfile", "--window-size=$width,$height", "--screenshot=$file", "$base`?$query")
    $p.WaitForExit(30000) | Out-Null
    Write-Host (Split-Path $file -Leaf)
}
function Escape([string]$s) { [Uri]::EscapeDataString($s) }

try {
    # Widget picker previews (shown when adding the widget)
    $assets = Join-Path $root 'src\PrayerWidget\Assets'
    Save-Shot 'only=medium&theme=light' (Join-Path $assets 'Screenshot.png') 300 304 1
    Save-Shot 'only=medium&theme=dark' (Join-Path $assets 'ScreenshotDark.png') 300 304 1

    # README
    $readme = Join-Path $root 'docs\images'
    foreach ($theme in 'light', 'dark') {
        Save-Shot "shot=small,medium,large&theme=$theme" (Join-Path $readme "sizes-$theme.png") 996 544 2
        Save-Shot "shot=ar-small,ar-medium,ar-large&theme=$theme" (Join-Path $readme "arabic-$theme.png") 996 544 2
        Save-Shot "shot=settings,location,results&theme=$theme" (Join-Path $readme "settings-$theme.png") 996 352 2
        Save-Shot "shot=medium,accent-green,accent-orange,accent-purple,accent-neutral&theme=$theme" (Join-Path $readme "colours-$theme.png") 1644 352 2
    }

    # Microsoft Store (1280 x 720 at 1.5x = 1920 x 1080)
    $store = Join-Path $root 'docs\store\images'
    $shots = @(
        @('en-1-next-prayer', 'small,medium,large', 'dark', 'The next prayer at a glance'),
        @('en-2-accent', 'medium,accent-green,accent-purple', 'light', 'Matches your Windows accent colour'),
        @('en-3-light-mode', 'small,medium,large', 'light', 'Follows light and dark mode'),
        @('en-4-settings', 'settings,location,results', 'dark', 'Settings right inside the widget'),
        @('en-5-arabic', 'ar-small,ar-medium,ar-large', 'light', 'Full Arabic, right to left'),
        @('ar-1-next-prayer', 'ar-small,ar-medium,ar-large', 'dark', 'الصلاة القادمة بنظرة واحدة'),
        @('ar-2-light-mode', 'ar-small,ar-medium,ar-large', 'light', 'يتبع الوضع الفاتح والداكن'),
        @('ar-3-settings', 'ar-settings,ar-results,ar-medium', 'dark', 'الإعدادات داخل الأداة نفسها')
    )
    foreach ($s in $shots) {
        Save-Shot "shot=$($s[1])&theme=$($s[2])&caption=$(Escape $s[3])" (Join-Path $store "$($s[0]).png") 1280 720 1.5
    }
}
finally { if ($server) { Stop-Process -Id $server.Id -Force } }
