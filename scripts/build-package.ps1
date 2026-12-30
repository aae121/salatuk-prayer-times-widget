# Builds the widget package.
#   scripts\build-package.ps1          Signed x64 package for installing on this PC (run scripts\new-cert.ps1 first).
#   scripts\build-package.ps1 -Store   Unsigned x64 + ARM64 bundle for Partner Center, using store-identity.json.
#                                      The Store signs it after certification.
param(
    [string]$Dotnet = (Join-Path $HOME '.dotnet\dotnet.exe'),
    [switch]$Store
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
if (-not (Test-Path $Dotnet)) { $Dotnet = 'dotnet' }
$project = Join-Path $root 'src\PrayerWidget\PrayerWidget.csproj'
$manifest = Join-Path $root 'src\PrayerWidget\Package.appxmanifest'

if (-not $Store) {
    $thumb = (Get-Content (Join-Path $root 'certs\thumbprint.txt')).Trim()
    $out = Join-Path $root 'dist\'
    & $Dotnet build $project -c Release -p:Platform=x64 `
        -p:GenerateAppxPackageOnBuild=true -p:AppxBundle=Never -p:UapAppxPackageBuildMode=SideloadOnly `
        -p:AppxPackageSigningEnabled=true -p:PackageCertificateThumbprint=$thumb -p:AppxPackageDir=$out
    if ($LASTEXITCODE -ne 0) { throw "Build failed ($LASTEXITCODE)" }
    $msix = Get-ChildItem $out -Recurse -Filter *.msix | Sort-Object LastWriteTime -Descending | Select-Object -First 1
    Write-Host "Package: $($msix.FullName)"
    return
}

# --- Store bundle ---
$id = Get-Content (Join-Path $root 'store-identity.json') -Raw | ConvertFrom-Json
foreach ($field in 'Name', 'Publisher', 'PublisherDisplayName', 'DisplayName') {
    if ([string]::IsNullOrWhiteSpace($id.$field)) { throw "store-identity.json: fill in '$field' from Partner Center > Product identity." }
}
if ($id.Publisher -notlike 'CN=*') { throw "store-identity.json: Publisher should look like CN=XXXXXXXX-XXXX-..." }

# A copy of the manifest with the Store identity; the original keeps the local test identity.
[xml]$xml = Get-Content $manifest -Raw
$ns = New-Object Xml.XmlNamespaceManager $xml.NameTable
$ns.AddNamespace('m', 'http://schemas.microsoft.com/appx/manifest/foundation/windows10')
$ns.AddNamespace('uap', 'http://schemas.microsoft.com/appx/manifest/uap/windows10')
$identity = $xml.SelectSingleNode('/m:Package/m:Identity', $ns)
$identity.Name = $id.Name
$identity.Publisher = $id.Publisher
$version = $identity.Version
if ($version -notmatch '\.0$') { throw "The Store needs the last part of the version to be 0 (now $version)." }
$xml.SelectSingleNode('/m:Package/m:Properties/m:DisplayName', $ns).InnerText = $id.DisplayName
$xml.SelectSingleNode('/m:Package/m:Properties/m:PublisherDisplayName', $ns).InnerText = $id.PublisherDisplayName
$xml.SelectSingleNode('//uap:VisualElements', $ns).SetAttribute('DisplayName', $id.DisplayName)
$storeDir = Join-Path $root 'obj\store'
New-Item -ItemType Directory -Force $storeDir | Out-Null
$storeManifest = Join-Path $storeDir 'Package.appxmanifest'
$xml.Save($storeManifest)

$out = Join-Path $root 'dist\store'
if (Test-Path $out) { Remove-Item $out -Recurse -Force }
$parts = Join-Path $out 'parts'
New-Item -ItemType Directory -Force $parts | Out-Null
foreach ($arch in 'x64', 'ARM64') {
    $archOut = Join-Path $out "$arch\"
    & $Dotnet build $project -c Release -p:Platform=$arch -p:StoreManifest=$storeManifest `
        -p:GenerateAppxPackageOnBuild=true -p:AppxBundle=Never -p:UapAppxPackageBuildMode=SideloadOnly `
        -p:AppxPackageSigningEnabled=false -p:AppxPackageDir=$archOut
    if ($LASTEXITCODE -ne 0) { throw "$arch build failed ($LASTEXITCODE)" }
    $msix = Get-ChildItem $archOut -Recurse -Filter *.msix | Sort-Object LastWriteTime -Descending | Select-Object -First 1
    Copy-Item $msix.FullName (Join-Path $parts "$($id.Name)_$($version)_$arch.msix")
}

# MakeAppx comes with the Windows SDK build tools package the project already uses.
$makeAppx = Get-ChildItem (Join-Path $env:USERPROFILE '.nuget\packages\microsoft.windows.sdk.buildtools') -Recurse -Filter makeappx.exe |
    Where-Object { $_.Directory.Name -eq 'x64' } | Sort-Object FullName -Descending | Select-Object -First 1
if (-not $makeAppx) { throw 'makeappx.exe not found: build once normally so the SDK build tools are restored.' }
$bundle = Join-Path $out "$($id.Name)_$version.msixbundle"
& $makeAppx.FullName bundle /d $parts /p $bundle /bv $version /o | Out-Null
if ($LASTEXITCODE -ne 0) { throw "Bundling failed ($LASTEXITCODE)" }
Write-Host "Store bundle: $bundle"
Write-Host 'Upload it in Partner Center > your app > Packages.'
