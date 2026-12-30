# Builds the signed MSIX package. Run scripts\new-cert.ps1 first.
param([string]$Dotnet = (Join-Path $HOME '.dotnet\dotnet.exe'))
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
if (-not (Test-Path $Dotnet)) { $Dotnet = 'dotnet' }
$thumb = (Get-Content (Join-Path $root 'certs\thumbprint.txt')).Trim()
$out = Join-Path $root 'dist\'

& $Dotnet build (Join-Path $root 'src\PrayerWidget\PrayerWidget.csproj') -c Release -p:Platform=x64 `
    -p:GenerateAppxPackageOnBuild=true -p:AppxBundle=Never -p:UapAppxPackageBuildMode=SideloadOnly `
    -p:AppxPackageSigningEnabled=true -p:PackageCertificateThumbprint=$thumb -p:AppxPackageDir=$out
if ($LASTEXITCODE -ne 0) { throw "Build failed ($LASTEXITCODE)" }

$msix = Get-ChildItem $out -Recurse -Filter *.msix | Sort-Object LastWriteTime -Descending | Select-Object -First 1
Write-Host "Package: $($msix.FullName)"
