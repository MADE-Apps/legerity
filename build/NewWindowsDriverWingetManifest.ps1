[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidatePattern('^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)(-[0-9A-Za-z.-]+)?$')]
    [string]$Version,

    [Parameter(Mandatory)]
    [string]$ArchiveDirectory,

    [Parameter(Mandatory)]
    [string]$OutputDirectory
)

$ErrorActionPreference = 'Stop'
$packageId = 'MADE-Apps.LegerityWindowsDriver'
$repositoryUrl = 'https://github.com/MADE-Apps/legerity'
$schemaVersion = '1.10.0'
$installers = foreach ($architecture in 'x64', 'arm64') {
    $archiveName = "Legerity.WindowsDriver-$Version-win-$architecture.zip"
    $archivePath = Join-Path $ArchiveDirectory $archiveName
    $archive = [System.IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $archivePath).Path)
    try {
        $executable = $archive.GetEntry('Legerity.WindowsDriver.exe')
        if ($null -eq $executable -or $executable.Length -eq 0) {
            throw "$archiveName must contain Legerity.WindowsDriver.exe at the archive root."
        }
    } finally {
        $archive.Dispose()
    }
    $hash = (Get-FileHash -LiteralPath $archivePath -Algorithm SHA256).Hash
    @"
- Architecture: $architecture
  InstallerUrl: $repositoryUrl/releases/download/v$Version/$archiveName
  InstallerSha256: $hash
"@
}

$manifestDirectory = Join-Path $OutputDirectory "m/MADE-Apps/LegerityWindowsDriver/$Version"
New-Item -ItemType Directory -Path $manifestDirectory -Force | Out-Null
@"
# yaml-language-server: `$schema=https://aka.ms/winget-manifest.version.$schemaVersion.schema.json
PackageIdentifier: $packageId
PackageVersion: $Version
DefaultLocale: en-US
ManifestType: version
ManifestVersion: $schemaVersion
"@ | Set-Content -LiteralPath (Join-Path $manifestDirectory "$packageId.yaml") -Encoding utf8

@"
# yaml-language-server: `$schema=https://aka.ms/winget-manifest.installer.$schemaVersion.schema.json
PackageIdentifier: $packageId
PackageVersion: $Version
MinimumOSVersion: 10.0.17763.0
InstallerType: zip
NestedInstallerType: portable
NestedInstallerFiles:
- RelativeFilePath: Legerity.WindowsDriver.exe
  PortableCommandAlias: Legerity.WindowsDriver
Scope: user
Commands:
- Legerity.WindowsDriver
Installers:
$($installers -join "`n")
ManifestType: installer
ManifestVersion: $schemaVersion
"@ | Set-Content -LiteralPath (Join-Path $manifestDirectory "$packageId.installer.yaml") -Encoding utf8

@"
# yaml-language-server: `$schema=https://aka.ms/winget-manifest.defaultLocale.$schemaVersion.schema.json
PackageIdentifier: $packageId
PackageVersion: $Version
PackageLocale: en-US
Publisher: MADE Apps
PublisherUrl: https://made-apps.com
PublisherSupportUrl: $repositoryUrl/issues
PackageName: Legerity Windows Driver
PackageUrl: $repositoryUrl
License: MIT
LicenseUrl: $repositoryUrl/blob/v$Version/LICENSE
ShortDescription: A W3C WebDriver server for native Windows desktop UI testing.
Description: A self-contained Windows UI Automation driver for Legerity and Appium clients. No separate .NET runtime or Appium server is required.
Tags:
- automation
- testing
- webdriver
- windows
ReleaseNotesUrl: $repositoryUrl/releases/tag/v$Version
ManifestType: defaultLocale
ManifestVersion: $schemaVersion
"@ | Set-Content -LiteralPath (Join-Path $manifestDirectory "$packageId.locale.en-US.yaml") -Encoding utf8

(Resolve-Path -LiteralPath $manifestDirectory).Path
