# Installs the widget: trusts the test certificate (one admin prompt), then installs the package for you.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$cer = Join-Path $root 'certs\PrayerTimesWidget.cer'
$msix = Get-ChildItem (Join-Path $root 'dist') -Recurse -Filter *.msix | Sort-Object LastWriteTime -Descending | Select-Object -First 1
if (-not $msix) { throw 'No package found. Run scripts\build-package.ps1 first.' }

$thumb = (Get-Content (Join-Path $root 'certs\thumbprint.txt')).Trim()
if (-not (Get-ChildItem Cert:\LocalMachine\TrustedPeople | Where-Object Thumbprint -eq $thumb)) {
    Write-Host 'Trusting the test certificate (Windows will ask for administrator permission)...'
    $cmd = "Import-Certificate -FilePath '$cer' -CertStoreLocation Cert:\LocalMachine\TrustedPeople | Out-Null"
    Start-Process powershell -Verb RunAs -Wait -ArgumentList '-NoProfile', '-Command', $cmd
    if (-not (Get-ChildItem Cert:\LocalMachine\TrustedPeople | Where-Object Thumbprint -eq $thumb)) { throw 'Certificate was not trusted.' }
}

# Stop a running provider so the update can replace it.
Get-Process PrayerWidget -ErrorAction SilentlyContinue | Stop-Process -Force
Add-AppxPackage -Path $msix.FullName -ForceUpdateFromAnyVersion -ForceApplicationShutdown
Get-AppxPackage PrayerTimesWidget | Select-Object Name, Version, Status
Write-Host 'Installed. Press Win+W, choose "+" (Add widgets), and pick "Prayer Times".'
