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
$arabic = [regex]'[\u0600-\u06FF]'
$latin = [regex]"^[A-Za-z][A-Za-z .'-]{2,}$"
$inv = [Globalization.CultureInfo]::InvariantCulture
$sb = New-Object Text.StringBuilder
$count = 0
foreach ($line in [IO.File]::ReadLines($Source, [Text.Encoding]::UTF8)) {
    $f = $line.Split("`t")
    if ($f.Count -lt 18 -or $skip -contains $f[7]) { continue }
    $name = $f[1]
    $ascii = if ($f[2] -ne $name) { $f[2] } else { '' }
    $lat = [double]::Parse($f[4], $inv).ToString('0.####', $inv)
    $lon = [double]::Parse($f[5], $inv).ToString('0.####', $inv)
    $pop = [int64]$f[14]
    # Search names: every Arabic-script name, plus English-style spellings for cities of 300k+ (e.g. Mecca).
    $alts = foreach ($a in $f[3].Split(',')) {
        $a = $a.Trim()
        if ($a -eq '' -or $a -eq $name -or $a -eq $ascii) { continue }
        if ($arabic.IsMatch($a) -or ($pop -ge 300000 -and $latin.IsMatch($a))) { $a }
    }
    $alt = ($alts | Select-Object -Unique) -join '|'
    [void]$sb.Append($name).Append("`t").Append($ascii).Append("`t").Append($f[8]).Append("`t").Append($lat).Append("`t").Append($lon).Append("`t").Append($pop).Append("`t").Append($f[17]).Append("`t").Append($alt).Append("`n")
    $count++
}

# name <TAB> ascii name (if different) <TAB> ISO country <TAB> lat <TAB> lon <TAB> population <TAB> IANA time zone <TAB> alt names (|-separated)
$bytes = (New-Object Text.UTF8Encoding $false).GetBytes($sb.ToString())
$fs = [IO.File]::Create($out)
$gz = New-Object IO.Compression.GZipStream($fs, [IO.Compression.CompressionLevel]::Optimal)
$gz.Write($bytes, 0, $bytes.Length)
$gz.Dispose(); $fs.Dispose()
"Wrote $count cities to $out ($([math]::Round((Get-Item $out).Length / 1KB)) KB)"
