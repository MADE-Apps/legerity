param(
    [Parameter(Mandatory)] [ValidateSet('Prepare', 'Run')] [string] $Mode,
    [string] $Workspace = (Get-Location).Path
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

function Replace-Once($File, $Before, $After) {
    $path = Join-Path $Workspace $File
    $text = [IO.File]::ReadAllText($path).Replace("`r`n", "`n")
    $Before = $Before.Replace("`r`n", "`n")
    $After = $After.Replace("`r`n", "`n")
    $first = $text.IndexOf($Before, [StringComparison]::Ordinal)
    if ($first -lt 0 -or $text.IndexOf($Before, $first + $Before.Length, [StringComparison]::Ordinal) -ge 0) {
        throw "Expected one diagnostic anchor in $File."
    }

    [IO.File]::WriteAllText($path, $text.Remove($first, $Before.Length).Insert($first, $After))
}

if ($Mode -eq 'Prepare') {
    foreach ($suite in 'Windows', 'WinUI') {
        Replace-Once "tests\Legerity.$suite.Tests\Tests\BaseTestClass.cs" @'
        new WindowsAppManagerOptions(WinUI3Application)
        {
            DriverUri = "http://127.0.0.1:4723",
            LaunchDriver = true,
'@ @'
        new WindowsAppManagerOptions(Environment.GetEnvironmentVariable("LEGERITY_WINUI3_DATE_PROBE_AUMID") ?? WinUI3Application)
        {
            DriverUri = "http://127.0.0.1:4723",
            LaunchDriver = string.IsNullOrEmpty(Environment.GetEnvironmentVariable("LEGERITY_WINUI3_DATE_PROBE_AUMID")),
'@
    }

    $navigation = 'src\Legerity.WinUI\NavigationView.cs'
    foreach ($part in 'MenuItemsHost', 'SettingsItem', 'PaneRoot') {
        Replace-Once $navigation "this.FindElement(WindowsByExtras.AutomationId(`"$part`"))" "this.FindProbePart(`"$part`")"
    }
    Replace-Once $navigation '    public virtual bool VerifyPaneOpen(int expectedCompactPaneWidth)' @'
    private AppiumElement FindProbePart(string id)
    {
        var parent = this.Element;
        Console.WriteLine($"NavigationView native search: part={id}, parentWidth={parent.Rect.Width}");
        var result = parent.FindElement(MobileBy.AccessibilityId(id));
        Console.WriteLine($"NavigationView native found: part={id}, width={result.Rect.Width}, displayed={result.Displayed}");
        return result;
    }

    public virtual bool VerifyPaneOpen(int expectedCompactPaneWidth)
'@

    Replace-Once 'src\Legerity.Windows\Elements\Core\Pivot.cs' @'
        AppiumElement item = this.Items.FirstOrDefault(element => element.VerifyNameOrAutomationIdEquals(name)) ?? throw new NoSuchElementException($"Unable to find element using {name}");
'@ @'
        var items = this.Items;
        foreach (var candidate in items)
        {
            var observed = candidate.GetAttribute("Name") ?? string.Empty;
            var codePoints = new List<string>();
            foreach (var rune in observed.EnumerateRunes())
            {
                codePoints.Add($"{rune.Value:X}");
            }

            Console.WriteLine($"Pivot item: Name='{observed}', codePoints={string.Join(",", codePoints)}, Id={candidate.GetAttribute("AutomationId")}, class={candidate.GetAttribute("ClassName")}");
        }

        AppiumElement item = items.FirstOrDefault(element => element.VerifyNameOrAutomationIdEquals(name)) ?? throw new NoSuchElementException($"Unable to find element using {name}");
'@
    return
}

if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted' -or
    $env:RUNNER_ARCH -ne 'X64' -or $env:GITHUB_REPOSITORY -cne 'MADE-Apps/legerity' -or
    $env:GITHUB_REF -ne 'refs/pull/282/merge') {
    throw 'Physical input is restricted to the designated GitHub-hosted x64 job for PR 282.'
}

$evidence = Join-Path $env:RUNNER_TEMP 'winui3-date-evidence'
$source = Join-Path $env:RUNNER_TEMP 'winui3-gallery'
$packages = Join-Path $env:RUNNER_TEMP 'winui3-gallery-packages'
$revision = '71b5f04d3f7e3d02f91dc0d86d4d92d6d31c719b'
$name = 'Microsoft.WinUI3ControlsGallery'
$dotnet = (Get-Command dotnet).Source
$driverDir = Join-Path $env:RUNNER_TEMP 'daterun-driver'
$fixtureFilter = 'FullyQualifiedName~Microsoft.WinUI3ControlsGallery'
$batches = @(
    @{ Suite = 'Windows'; Name = 'time-password'; Classes = 'TimePicker PasswordBox'; Limit = 150; Expected = 2 },
    @{ Suite = 'Windows'; Name = 'flip-slider'; Classes = 'FlipView Slider'; Limit = 180; Expected = 10 },
    @{ Suite = 'Windows'; Name = 'extensions-pivot'; Classes = 'WindowsElementExtensions Pivot'; Limit = 135; Expected = 5 },
    @{ Suite = 'WinUI'; Name = 'rating'; Classes = 'RatingControl'; Limit = 100; Expected = 3 },
    @{ Suite = 'WinUI'; Name = 'navigation'; Classes = 'NavigationView'; Limit = 215; Expected = 8 }
)
New-Item $evidence -ItemType Directory | Out-Null

function Stop-ExactProcess([Diagnostics.Process] $Process) {
    if (!$Process -or $Process.HasExited) { return }
    try { $Process.Kill($true) }
    catch [InvalidOperationException] { if (!$Process.HasExited) { throw } }
    if (!$Process.WaitForExit(5000)) { throw "Process $($Process.Id) did not exit after stopping its tree." }
}

function Get-TestProject($Suite) {
    Join-Path $Workspace "tests\Legerity.$Suite.Tests\Legerity.$Suite.Tests.csproj"
}

function Get-TestCount($Project, $Filter, $Log) {
    $list = & $dotnet test $Project --configuration Release --no-build --no-restore --list-tests --filter $Filter
    $list | Set-Content -LiteralPath (Join-Path $evidence $Log)
    @($list | Where-Object { $_ -match '^    \S' }).Count
}

function Invoke-GalleryBatch($Project, $Label, $Filter, $Seconds) {
    $driverLog = Join-Path $evidence "$Label.driver.log"
    $driver = $test = $null
    try {
        if (Get-NetTCPConnection -LocalPort 4723 -State Listen -ErrorAction SilentlyContinue) {
            throw 'Test port is in use.'
        }
        $driver = Start-Process (Join-Path $driverDir 'Legerity.WindowsDriver.exe') -PassThru -NoNewWindow `
            -RedirectStandardOutput $driverLog -RedirectStandardError (Join-Path $evidence "$Label.driver.err.log")
        $ready = $false
        for ($i = 0; $i -lt 40 -and !$driver.HasExited; $i++) {
            try {
                $status = Invoke-RestMethod 'http://127.0.0.1:4723/status' -TimeoutSec 1
                if ($status.value.ready) { $ready = $true; break }
            } catch [System.Net.Http.HttpRequestException], [System.Threading.Tasks.TaskCanceledException] {
                if ($driver.HasExited) { throw }
            }
            Start-Sleep -Milliseconds 250
        }
        if (!$ready) { throw "Diagnostic driver did not become ready for $Label." }

        $arguments = "test `"$Project`" --configuration Release --no-build --no-restore --filter `"$Filter`" --results-directory `"$evidence`" --logger `"trx;LogFileName=$Label.trx`" --logger `"console;verbosity=detailed`" -- NUnit.NumberOfTestWorkers=0"
        $test = Start-Process $dotnet -ArgumentList $arguments -PassThru -NoNewWindow `
            -RedirectStandardOutput (Join-Path $evidence "$Label.test.log") `
            -RedirectStandardError (Join-Path $evidence "$Label.test.err.log")
        if (!$test.WaitForExit($Seconds * 1000)) {
            Write-Host "$Label timed out after $Seconds seconds."
            return 124
        }

        return $test.ExitCode
    } finally {
        Stop-ExactProcess $test
        Stop-ExactProcess $driver
        foreach ($process in @(Get-Process -Name WinUIGallery -ErrorAction SilentlyContinue)) {
            if ($process.Path -and $process.Path.StartsWith("$($installed.InstallLocation)\", [StringComparison]::OrdinalIgnoreCase)) {
                Stop-ExactProcess $process
            }
        }
    }
}

$certificate = $trusted = $installed = $null
try {
    if (Get-AppxPackage -Name $name) { throw 'The hosted VM already has a Gallery registration.' }
    git init --quiet $source
    git -C $source fetch --quiet --depth=1 https://github.com/microsoft/WinUI-Gallery.git $revision
    git -C $source checkout --quiet --detach FETCH_HEAD
    if ((git -C $source rev-parse HEAD) -ne $revision) { throw 'Unexpected WinUI 3 source revision.' }

    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    $msbuild = & $vswhere -latest -products '*' -find 'MSBuild\Current\Bin\amd64\MSBuild.exe' | Select-Object -First 1
    if (!$msbuild) { throw 'The hosted runner does not have x64 MSBuild.' }
    $metadataSdk = '10.0.26100.0'
    $platformXml = Join-Path ${env:ProgramFiles(x86)} "Windows Kits\10\Platforms\UAP\$metadataSdk\Platform.xml"
    if (!(Test-Path -LiteralPath $platformXml)) { throw "Windows SDK $metadataSdk metadata is unavailable." }
    $certificate = New-SelfSignedCertificate -Type CodeSigningCert -Subject 'CN=Legerity Hosted Gallery Fixture' `
        -CertStoreLocation Cert:\CurrentUser\My -NotAfter (Get-Date).AddDays(1)
    $trusted = [Security.Cryptography.X509Certificates.X509Store]::new('TrustedPeople', 'LocalMachine')
    $trusted.Open('ReadWrite')
    $trusted.Add($certificate)
    $manifestPath = Join-Path $source 'WinUIGallery\Package.appxmanifest'
    [xml] $manifest = Get-Content -Raw -LiteralPath $manifestPath
    $manifest.Package.Identity.Publisher = $certificate.Subject
    $manifest.Save($manifestPath)
    Push-Location $source
    try {
        & $msbuild (Join-Path $source 'WinUIGallery\WinUIGallery.csproj') /restore /m:2 /p:Configuration=Release `
            /p:Platform=x64 /p:RuntimeIdentifier=win-x64 /p:GenerateAppxPackageOnBuild=true /p:AppxBundle=Never `
            "/p:CsWinRTWindowsMetadata=$metadataSdk" /p:UapAppxPackageBuildMode=SideloadOnly `
            "/p:AppxPackageDir=$packages\" /p:PackageCertificateKeyFile= `
            "/p:PackageCertificateThumbprint=$($certificate.Thumbprint)" /verbosity:minimal `
            /fl "/flp:logfile=$evidence\gallery-build.log;verbosity=normal"
    } finally {
        Pop-Location
    }
    $packageFiles = @(Get-ChildItem -LiteralPath $packages -Recurse -File | Where-Object Extension -In '.appx', '.msix')
    $package = @($packageFiles | Where-Object FullName -NotMatch '\\Dependencies\\')
    if ($package.Count -ne 1) { throw "Expected one x64 Gallery package but found $($package.Count)." }
    $dependencies = @($packageFiles | Where-Object FullName -Match '\\Dependencies\\(x64|neutral)\\')
    if ($dependencies.Count) {
        Add-AppxPackage -Path $package[0].FullName -DependencyPath $dependencies.FullName
    } else {
        Add-AppxPackage -Path $package[0].FullName
    }
    $installed = Get-AppxPackage -Name $name
    if (!$installed -or $installed.Publisher -ne $certificate.Subject) {
        throw 'The source-built WinUI 3 Gallery did not register under the transient fixture identity.'
    }
    $installed | Select-Object Name,Version,Architecture,PackageFamilyName | Format-List
    $env:LEGERITY_WINUI3_DATE_PROBE_AUMID = "$($installed.PackageFamilyName)!App"

    & $PSCommandPath -Mode Prepare -Workspace $Workspace
    & $dotnet publish (Join-Path $Workspace 'tools\Legerity.WindowsDriver\Legerity.WindowsDriver.csproj') `
        --configuration Release --runtime win-x64 --self-contained -p:PublishSingleFile=true --output $driverDir
    foreach ($suite in 'Windows', 'WinUI') {
        $project = Get-TestProject $suite
        & $dotnet build $project --configuration Release
    }
    foreach ($batch in $batches) {
        $cases = ($batch.Classes.Split(' ') | ForEach-Object { "FullyQualifiedName~.Tests.${_}Tests" }) -join '|'
        $batch.Filter = "($cases)&$fixtureFilter"
        $batch.Label = "$($batch.Suite)-$($batch.Name)"
        $batch.Count = Get-TestCount (Get-TestProject $batch.Suite) $batch.Filter "$($batch.Label).discovery.log"
        if ($batch.Count -ne $batch.Expected) { throw "Unexpected $($batch.Label) discovery: $($batch.Count)." }
    }

    $summary = @()
    foreach ($batch in $batches) {
        $label = $batch.Label
        Write-Host "Running $label ($($batch.Count) cases; limit $($batch.Limit)s)"
        $exitCode = Invoke-GalleryBatch (Get-TestProject $batch.Suite) $label $batch.Filter $batch.Limit
        $trx = Join-Path $evidence "$label.trx"
        $result = if (Test-Path -LiteralPath $trx) { [xml] (Get-Content -Raw -LiteralPath $trx) }
        $counters = $result.TestRun.ResultSummary.Counters
        $summary += [pscustomobject]@{
            Batch = $label
            Expected = $batch.Count
            Total = $counters.total
            Passed = $counters.passed
            Failed = $counters.failed
            Skipped = @($result.TestRun.Results.UnitTestResult | Where-Object outcome -EQ 'NotExecuted').Count
            Exit = $exitCode
        }
        $summary | Export-Csv -NoTypeInformation -LiteralPath (Join-Path $evidence 'summary.csv')
        $summary[-1] | Format-Table
        if ($exitCode -ne 0) { Get-Content -LiteralPath (Join-Path $evidence "$label.test.log") -Tail 18 }
    }
    if ($summary | Where-Object { $_.Exit -ne 0 -or $_.Total -ne $_.Expected -or $_.Passed -ne $_.Expected }) {
        throw 'One or more WinUI 3 batches did not pass all expected cases; see the retained TRX and summary.'
    }
} finally {
    if ($installed) { Remove-AppxPackage -Package $installed.PackageFullName }
    if ($trusted) {
        try { if ($certificate) { $trusted.Remove($certificate) } }
        finally { $trusted.Dispose() }
    }
    if ($certificate) { Remove-Item "Cert:\CurrentUser\My\$($certificate.Thumbprint)" }
}
