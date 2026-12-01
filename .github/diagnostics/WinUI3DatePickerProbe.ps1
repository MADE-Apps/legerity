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
    Replace-Once 'tests\Legerity.Windows.Tests\Tests\BaseTestClass.cs' @'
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
    Replace-Once 'src\Legerity.Windows\Elements\Core\DatePicker.cs' @'
        WindowsElementWrapper popup = this.Driver.FindElement(WindowsByExtras.AutomationId("DatePickerFlyoutPresenter"));

        if (selectedDay != date.ToString("%d"))
        {
            popup.FindElement(WindowsByExtras.AutomationId("DayLoopingSelector")).FindElement(By.Name(date.ToString("%d"))).Click();
        }

        if (selectedMonth != date.ToString("MMMM"))
        {
            popup.FindElement(WindowsByExtras.AutomationId("MonthLoopingSelector")).FindElement(By.Name(date.ToString("MMMM"))).Click();
        }

        if (selectedYear != date.ToString("yyyy"))
        {
            popup.FindElement(WindowsByExtras.AutomationId("YearLoopingSelector")).FindElement(By.Name(date.ToString("yyyy"))).Click();
        }

        popup.FindElement(WindowsByExtras.AutomationId("AcceptButton")).Click();
'@ @'
        var route = Environment.GetEnvironmentVariable("LEGERITY_WINUI3_DATE_PROBE_ROUTE");
        WindowsElementWrapper popup = this.Driver.FindElement(route == "parts"
            ? MobileBy.AccessibilityId("DatePickerFlyoutPresenter")
            : WindowsByExtras.AutomationId("DatePickerFlyoutPresenter"));

        AppiumElement FindPart(string id) => route == "parts" || (route == "accept" && id == "AcceptButton")
            ? popup.Element.FindElementByAutomationId(id)
            : popup.FindElement(WindowsByExtras.AutomationId(id));

        if (selectedDay != date.ToString("%d"))
        {
            FindPart("DayLoopingSelector").FindElement(By.Name(date.ToString("%d"))).Click();
        }

        if (selectedMonth != date.ToString("MMMM"))
        {
            FindPart("MonthLoopingSelector").FindElement(By.Name(date.ToString("MMMM"))).Click();
        }

        if (selectedYear != date.ToString("yyyy"))
        {
            FindPart("YearLoopingSelector").FindElement(By.Name(date.ToString("yyyy"))).Click();
        }

        FindPart("AcceptButton").Click();
'@
    Replace-Once 'tools\Legerity.WindowsDriver\Endpoints\WebDriverEndpoints.cs' @'
            var element = session.FindElement(req.Using, req.Value);
            var elementId = session.RegisterElement(element);
'@ @'
            var watch = System.Diagnostics.Stopwatch.StartNew();
            Console.WriteLine($"DatePickerTrace {context.TraceIdentifier} 0ms root {req.Using} {req.Value} provider-find:start");
            var element = session.FindElement(req.Using, req.Value);
            Console.WriteLine($"DatePickerTrace {context.TraceIdentifier} {watch.ElapsedMilliseconds}ms root {req.Using} {req.Value} register:start");
            var elementId = session.RegisterElement(element);
            Console.WriteLine($"DatePickerTrace {context.TraceIdentifier} {watch.ElapsedMilliseconds}ms root {req.Using} {req.Value} register:done");
'@
    Replace-Once 'tools\Legerity.WindowsDriver\Endpoints\WebDriverEndpoints.cs' @'
            var parent = session.GetElement(elementId);
            var req = await ReadBody<FindElementRequest>(context);
            var element = session.FindElement(req.Using, req.Value, parent);
            var newId = session.RegisterElement(element);
'@ @'
            var watch = System.Diagnostics.Stopwatch.StartNew();
            Console.WriteLine($"DatePickerTrace {context.TraceIdentifier} 0ms parent={elementId} get-parent:start");
            var parent = session.GetElement(elementId);
            Console.WriteLine($"DatePickerTrace {context.TraceIdentifier} {watch.ElapsedMilliseconds}ms parent={elementId} get-parent:done");

            var req = await ReadBody<FindElementRequest>(context);
            void Trace(string stage) => Console.WriteLine(
                $"DatePickerTrace {context.TraceIdentifier} {watch.ElapsedMilliseconds}ms parent={elementId} {req.Using} {req.Value} {stage}");

            if (req.Using == "accessibility id" && req.Value == "AcceptButton" &&
                Environment.GetEnvironmentVariable("LEGERITY_WINUI3_DATE_PROBE_CHILD") == "1")
            {
                Trace("direct-child:start");
                var childMatch = parent.FindFirstChild(cf => cf.ByAutomationId("AcceptButton"));
                Trace(childMatch == null ? "direct-child:missing" : "direct-child:match");
            }

            Trace("provider-find:start");
            var element = session.FindElement(req.Using, req.Value, parent);
            Trace("register:start");
            var newId = session.RegisterElement(element);
            Trace("register:done");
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
$project = Join-Path $Workspace 'tests\Legerity.Windows.Tests\Legerity.Windows.Tests.csproj'
$driverDir = Join-Path $env:RUNNER_TEMP 'daterun-driver'
$fixtureFilter = 'FullyQualifiedName~.Tests.DatePickerTests&FullyQualifiedName~Microsoft.WinUI3ControlsGallery'
New-Item $evidence -ItemType Directory | Out-Null

function Stop-ExactProcess([Diagnostics.Process] $Process) {
    if (!$Process -or $Process.HasExited) { return }
    try { $Process.Kill($true) }
    catch [InvalidOperationException] { if (!$Process.HasExited) { throw } }
    if (!$Process.WaitForExit(5000)) { throw "Process $($Process.Id) did not exit after stopping its tree." }
}

function Invoke-DateCase($Label, $Filter, $Expected, $Seconds) {
    $list = & $dotnet test $project --configuration Release --no-build --no-restore --list-tests --filter $Filter
    $discovered = @($list | Where-Object { $_ -match '^\s+ShouldSelectDate' }).Count
    if ($discovered -ne $Expected) {
        throw "Found $discovered DatePicker cases for $Label, expected $Expected."
    }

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

        $arguments = "test `"$project`" --configuration Release --no-build --no-restore --filter `"$Filter`" --results-directory `"$evidence`" --logger `"trx;LogFileName=$Label.trx`" --logger `"console;verbosity=detailed`""
        $test = Start-Process $dotnet -ArgumentList $arguments -PassThru -NoNewWindow `
            -RedirectStandardOutput (Join-Path $evidence "$Label.test.log") `
            -RedirectStandardError (Join-Path $evidence "$Label.test.err.log")
        if (!$test.WaitForExit($Seconds * 1000)) {
            Write-Host "$Label timed out after $Seconds seconds."
            return 124
        }

        if (!(Test-Path -LiteralPath (Join-Path $evidence "$Label.trx"))) {
            throw "$Label did not produce its expected TRX."
        }
        return $test.ExitCode
    } finally {
        Stop-ExactProcess $test
        Stop-ExactProcess $driver
        if (Test-Path -LiteralPath $driverLog) {
            Select-String -LiteralPath $driverLog -Pattern 'DatePickerTrace|Request finished.* (200|404|500)' | ForEach-Object { Write-Host $_.Line }
        }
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
    & $dotnet build $project --configuration Release
    $oneCase = "$fixtureFilter&Name=ShouldSelectDateWithFormat"
    Write-Host 'Using the original 120.382s XPath baseline from run 46685389726.'
    $env:LEGERITY_WINUI3_DATE_PROBE_ROUTE = 'accept'
    $native = Invoke-DateCase 'native-accept-only' $oneCase 1 175
    Write-Host "Native accept-only counterfactual exited with $native (see trace)."
    $env:LEGERITY_WINUI3_DATE_PROBE_ROUTE = 'parts'
    $parts = Invoke-DateCase 'native-template-parts' $oneCase 1 55
    if ($parts -ne 0) { throw "The native template-part route did not finish and pass inside the original guard (exit $parts)." }

    $env:LEGERITY_WINUI3_DATE_PROBE_CHILD = '1'
    $child = Invoke-DateCase 'native-child-evidence' $oneCase 1 65
    Remove-Item Env:\LEGERITY_WINUI3_DATE_PROBE_CHILD
    Write-Host "Direct-child evidence probe exited with $child (see trace)."
    $all = Invoke-DateCase 'native-accessibility-id-four-cases' $fixtureFilter 4 200
    if ($all -ne 0) { throw "The four original WinUI 3 cases did not all pass (exit $all)." }
} finally {
    if ($installed) { Remove-AppxPackage -Package $installed.PackageFullName }
    if ($trusted) {
        try { if ($certificate) { $trusted.Remove($certificate) } }
        finally { $trusted.Dispose() }
    }
    if ($certificate) { Remove-Item "Cert:\CurrentUser\My\$($certificate.Thumbprint)" }
}
