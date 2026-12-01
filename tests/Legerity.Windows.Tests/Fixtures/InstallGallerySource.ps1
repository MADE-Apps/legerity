$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ARCH -ne 'X64') {
    throw 'Test Gallery packages may only be built and signed on the dedicated hosted x64 runner.'
}

$fixtures = @(
    @{ Name = 'Microsoft.XAMLControlsGallery'; Ref = '820a8e971adbf88ee587b805a9c9d5bc29c01a73'; Variable = 'LEGERITY_WINUI2_AUMID' },
    @{ Name = 'Microsoft.WinUI3ControlsGallery'; Ref = '71b5f04d3f7e3d02f91dc0d86d4d92d6d31c719b'; Variable = 'LEGERITY_WINUI3_AUMID' }
)
$root = Join-Path $env:RUNNER_TEMP 'native-gallery-source'
New-Item $root -ItemType Directory -Force | Out-Null
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$msbuild = & $vswhere -latest -products '*' -requires Microsoft.VisualStudio.Workload.Universal -find 'MSBuild\Current\Bin\MSBuild.exe' | Select-Object -First 1
if (-not $msbuild) { throw 'MSBuild with the Universal Windows Platform workload is unavailable.' }

$certificate = New-SelfSignedCertificate -Type CodeSigningCert -Subject 'CN=Legerity Hosted Gallery Fixture' `
    -CertStoreLocation Cert:\CurrentUser\My -NotAfter (Get-Date).AddDays(1)
$trusted = New-Object System.Security.Cryptography.X509Certificates.X509Store('TrustedPeople', 'LocalMachine')
$trusted.Open('ReadWrite')
try { $trusted.Add($certificate) } finally { $trusted.Dispose() }

foreach ($fixture in $fixtures) {
    $folder = Join-Path $root $fixture.Ref
    git init --quiet $folder
    git -C $folder fetch --quiet --depth=1 https://github.com/microsoft/WinUI-Gallery.git $fixture.Ref
    git -C $folder checkout --quiet --detach FETCH_HEAD

    $project = Join-Path $folder 'WinUIGallery\WinUIGallery.csproj'
    $manifestPath = Join-Path $folder 'WinUIGallery\Package.appxmanifest'
    [xml] $manifest = Get-Content -Raw $manifestPath
    $manifest.Package.Identity.Publisher = $certificate.Subject
    $manifest.Save($manifestPath)
    $packages = Join-Path $folder 'fixture-packages'
    & $msbuild $project /restore /m:2 /p:Configuration=Release /p:Platform=x64 `
        /p:TargetPlatformVersion=10.0.26100.0 /p:GenerateAppxPackageOnBuild=true /p:AppxBundle=Never `
        /p:UapAppxPackageBuildMode=SideloadOnly "/p:AppxPackageDir=$packages\" `
        /p:PackageCertificateKeyFile= "/p:PackageCertificateThumbprint=$($certificate.Thumbprint)" /verbosity:minimal

    $package = Get-ChildItem $packages -Recurse -File |
        Where-Object { $_.Extension -in '.appx','.msix' -and $_.FullName -notmatch '\\Dependencies\\' } |
        Select-Object -First 1
    if (-not $package) { throw "No packaged build found for $($fixture.Name)." }
    $dependencies = @(Get-ChildItem $packages -Recurse -File | Where-Object {
        $_.Extension -in '.appx','.msix' -and $_.FullName -match '\\Dependencies\\(x64|neutral)\\'
    })
    if ($dependencies.Count) {
        Add-AppxPackage -Path $package.FullName -DependencyPath $dependencies.FullName
    } else {
        Add-AppxPackage -Path $package.FullName
    }

    $installed = Get-AppxPackage -Name $fixture.Name
    if (-not $installed) { throw "Source-built Gallery is not registered: $($fixture.Name)." }
    $installed | Select-Object Name,Version,Architecture,PackageFamilyName | Format-List
    "$($fixture.Variable)=$($installed.PackageFamilyName)!App" >> $env:GITHUB_ENV
}
