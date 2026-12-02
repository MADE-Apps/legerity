param(
    [Parameter(Mandatory)] [string] $OutputDirectory,
    [string] $BuildToolsVersion = '37.0.0',
    [string] $Platform = 'android-37.0'
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

$sdk = $env:ANDROID_HOME
$java = $env:JAVA_HOME
if (-not $sdk -or -not $java) {
    throw 'Set ANDROID_HOME and JAVA_HOME to an Android SDK and JDK installation.'
}

$tools = Join-Path $sdk "build-tools/$BuildToolsVersion"
$jar = Join-Path $sdk "platforms/$Platform/android.jar"
$aapt2 = Join-Path $tools $(if ($IsWindows) { 'aapt2.exe' } else { 'aapt2' })
$d8 = Join-Path $tools $(if ($IsWindows) { 'd8.bat' } else { 'd8' })
$apksigner = Join-Path $tools $(if ($IsWindows) { 'apksigner.bat' } else { 'apksigner' })

New-Item $OutputDirectory -ItemType Directory -Force | Out-Null
$OutputDirectory = (Resolve-Path $OutputDirectory).Path
$classes = Join-Path $OutputDirectory 'classes'
New-Item $classes -ItemType Directory -Force | Out-Null

$resources = Join-Path $OutputDirectory 'resources.zip'
$unsigned = Join-Path $OutputDirectory 'unsigned.apk'
$fixture = Join-Path $OutputDirectory 'legerity-controls.apk'
$keystore = Join-Path $OutputDirectory 'fixture.keystore'
& $aapt2 compile --dir (Join-Path $PSScriptRoot 'res') -o $resources
& $aapt2 link -I $jar --manifest (Join-Path $PSScriptRoot 'AndroidManifest.xml') --java $OutputDirectory -o $unsigned $resources
& (Join-Path $java 'bin/javac') --release 8 -cp $jar -d $classes (Join-Path $OutputDirectory 'com/legerity/testfixture/R.java') (Join-Path $PSScriptRoot 'MainActivity.java')
$bytecode = (Get-ChildItem $classes -Filter '*.class' -Recurse).FullName
& $d8 --lib $jar --output $OutputDirectory $bytecode
& (Join-Path $java 'bin/jar') uf $unsigned -C $OutputDirectory 'classes.dex'

if (-not (Test-Path $keystore)) {
    & (Join-Path $java 'bin/keytool') -genkeypair -keystore $keystore -storepass android -keypass android -alias fixture -dname 'CN=Legerity test fixture' -keyalg RSA -validity 3650
}

& $apksigner sign --ks $keystore --ks-pass pass:android --out $fixture $unsigned
& $apksigner verify $fixture
Write-Output $fixture
