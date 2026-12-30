# Builds the embedded offline city list from GeoNames cities15000.txt
# (https://download.geonames.org/export/dump/cities15000.zip, CC BY 4.0, https://www.geonames.org/).
# Usage: scripts\make-cities.ps1 -Source <path to extracted cities15000.txt>
param([Parameter(Mandatory)][string]$Source)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root 'src\PrayerCore\Data\cities.tsv.gz'
New-Item -ItemType Directory -Force (Split-Path $out) | Out-Null

# City sections (neighbourhood names) and historical, abandoned or destroyed places are left out.
$skip = 'PPLX', 'PPLH', 'PPLQ', 'PPLW'
$inv = [Globalization.CultureInfo]::InvariantCulture
$sb = New-Object Text.StringBuilder
$count = 0
foreach ($line in [IO.File]::ReadLines($Source, [Text.Encoding]::UTF8)) {
    $f = $line.Split("`t")
    if ($f.Count -lt 9 -or $skip -contains $f[7]) { continue }
    $lat = [double]::Parse($f[4], $inv).ToString('0.####', $inv)
    $lon = [double]::Parse($f[5], $inv).ToString('0.####', $inv)
    [void]$sb.Append($f[1]).Append("`t").Append($f[8]).Append("`t").Append($lat).Append("`t").Append($lon).Append("`n")
    $count++
}

# Name <TAB> ISO country code <TAB> latitude <TAB> longitude, one city per line, gzip-compressed.
$bytes = (New-Object Text.UTF8Encoding $false).GetBytes($sb.ToString())
$fs = [IO.File]::Create($out)
$gz = New-Object IO.Compression.GZipStream($fs, [IO.Compression.CompressionLevel]::Optimal)
$gz.Write($bytes, 0, $bytes.Length)
$gz.Dispose(); $fs.Dispose()
"Wrote $count cities to $out ($([math]::Round((Get-Item $out).Length / 1KB)) KB)"
