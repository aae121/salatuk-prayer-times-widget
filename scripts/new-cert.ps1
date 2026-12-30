# Creates a self-signed code-signing certificate for the widget package (once per PC).
# The certificate stays in your user certificate store; its public part is exported to certs\.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$certs = Join-Path $root 'certs'
New-Item -ItemType Directory -Force $certs | Out-Null

$existing = Get-ChildItem Cert:\CurrentUser\My | Where-Object { $_.Subject -eq 'CN=PrayerTimesWidget' -and $_.NotAfter -gt (Get-Date) } | Select-Object -First 1
if ($existing) {
    $cert = $existing
    Write-Host "Using existing certificate $($cert.Thumbprint)"
} else {
    $cert = New-SelfSignedCertificate -Type Custom -Subject 'CN=PrayerTimesWidget' -FriendlyName 'Prayer Times Widget (test signing)' `
        -KeyUsage DigitalSignature -CertStoreLocation Cert:\CurrentUser\My -NotAfter (Get-Date).AddYears(3) `
        -TextExtension @('2.5.29.37={text}1.3.6.1.5.5.7.3.3', '2.5.29.19={text}')
    Write-Host "Created certificate $($cert.Thumbprint)"
}
Export-Certificate -Cert $cert -FilePath (Join-Path $certs 'PrayerTimesWidget.cer') | Out-Null
Set-Content (Join-Path $certs 'thumbprint.txt') $cert.Thumbprint
