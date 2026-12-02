// MADE Apps licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Legerity.Windows.Elements.Core;
using Legerity.Windows.Extensions;
using Legerity.Windows.Helpers;
using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Windows;
using OpenQA.Selenium.Interactions;
using OpenQA.Selenium.Support.UI;
using Shouldly;

namespace Legerity.Windows.Tests.Tests;

[TestFixture]
[NonParallelizable]
internal class WindowsDriverSmokeTests : BaseTestClass
{
    private const string DriverUri = "http://127.0.0.1:4723";
    private const string Fixture = """
        $ErrorActionPreference = 'Stop'
        Add-Type -AssemblyName System.Windows.Forms
        $form = New-Object System.Windows.Forms.Form
        $form.Text = 'Legerity Windows Driver smoke test'
        $form.StartPosition = [System.Windows.Forms.FormStartPosition]::CenterScreen
        $form.TopMost = $true
        $form.Add_Shown({ $form.Activate() })
        $field = New-Object System.Windows.Forms.TextBox
        $field.Text = 'Native UIA'
        $field.AccessibleName = '1 Native Editor'
        $form.Controls.Add($field)
        $button = New-Object System.Windows.Forms.Button
        $button.Top = 40
        $button.Text = 'Commit'
        $button.Add_MouseDown({ $field.Text = 'Pressed' })
        $button.Add_Click({ $field.Text = 'Clicked' })
        $form.Controls.Add($button)
        if ($env:LEGERITY_NATIVE_INPUT_TRACE_FILE) {
            Add-Type -ReferencedAssemblies System.Windows.Forms,System -TypeDefinition (
                Get-Content -Raw -LiteralPath $env:LEGERITY_NATIVE_INPUT_TRACE_SOURCE)
            $formTrace = [MouseTrace]::new($form, $env:LEGERITY_NATIVE_INPUT_TRACE_FILE)
            $buttonTrace = [MouseTrace]::new($button, $env:LEGERITY_NATIVE_INPUT_TRACE_FILE)
            $fieldTrace = [MouseTrace]::new($field, $env:LEGERITY_NATIVE_INPUT_TRACE_FILE)
        }
        [System.Windows.Forms.Application]::Run($form)
        """;

    [Test]
    public void ShouldLaunchAndAttachToTheSameNativeWindowWithoutClosingIt()
    {
        var executable = Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe");
        var command = Convert.ToBase64String(Encoding.Unicode.GetBytes(Fixture));
        var trace = Environment.GetEnvironmentVariable("LEGERITY_NATIVE_INPUT_TRACE_FILE");
        if (!string.IsNullOrEmpty(trace))
        {
            Environment.SetEnvironmentVariable("LEGERITY_NATIVE_INPUT_TRACE_SOURCE",
                Path.Combine(AppContext.BaseDirectory, "Fixtures", "MouseTrace.cs.txt"));
        }

        var launched = this.StartApp(new WindowsAppManagerOptions(executable,
            ("appArguments", $"-NoProfile -STA -EncodedCommand {command}"))
        {
            DriverUri = DriverUri,
            LaunchDriver = true,
            ImplicitWait = ImplicitWait,
        });

        try
        {
            var windows = launched.ShouldBeOfType<WindowsDriver>();
            var handle = launched.CurrentWindowHandle;
            var input = By.TagName("edit");
            var nativeInput = launched.FindElement(input);
            nativeInput.Text.ShouldBe("Native UIA");
            var className = nativeInput.GetAttribute("ClassName");
            className.ShouldContain(".");
            launched.FindElement(By.ClassName(className)).ShouldBe(nativeInput);
            launched.FindElement(By.Name("1 Native Editor")).ShouldBe(nativeInput);
            ((ITakesScreenshot)launched).GetScreenshot().AsByteArray
                .Take(8).ShouldBe(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });

            var attached = this.StartApp(new WindowsAppManagerOptions("Root", ("appTopLevelWindow", $"0x{handle}"))
            {
                DriverUri = DriverUri,
                ImplicitWait = ImplicitWait,
            });
            try
            {
                attached.CurrentWindowHandle.ShouldBe(handle);
                attached.FindElement(input).Text.ShouldBe("Native UIA");
            }

            finally
            {
                this.StopApp(attached);
            }

            launched.FindElement(input).Text.ShouldBe("Native UIA");
            var commit = launched.FindElement(By.Name("Commit"));
            var inputWait = new WebDriverWait(windows, TimeSpan.FromSeconds(8));
            if (!string.IsNullOrEmpty(trace))
            {
                new Actions(windows).MoveToElement(commit).Perform();
                NativeInputProbe.WriteSnapshot("before mouse down", handle).ShouldBeTrue(
                    "The cursor must hit the fixture and no unrelated window may hold mouse capture.");
                new Actions(windows).ClickAndHold().Perform();
            }
            else
            {
                new Actions(windows).ClickAndHold(commit).Perform();
            }

            try
            {
                inputWait.Message = "The native button never received mouse down.";
                inputWait.Until(_ => nativeInput.Text == "Pressed");
            }
            finally
            {
                if (!string.IsNullOrEmpty(trace))
                {
                    NativeInputProbe.WriteSnapshot("before reset", handle);
                }

                windows.ResetInputState();
            }

            inputWait.Message = "The native button never received a click after input state was reset.";
            inputWait.Until(_ => nativeInput.Text == "Clicked");
        }
        finally
        {
            this.StopApp(launched, true);
            if (!string.IsNullOrEmpty(trace) && File.Exists(trace))
            {
                TestContext.Out.WriteLine(File.ReadAllText(trace));
            }
        }
    }

    [Test]
    public async Task ShouldSerializeSameSessionCommandsAndDeletion()
    {
        var first = this.StartApp(DesktopOptions(DriverUri));
        WebDriver? second = null;
        try
        {
            second = this.StartApp(DesktopOptions(DriverUri));
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            using var http = new HttpClient { BaseAddress = new Uri(DriverUri) };
            using var connection = new TcpClient();
            await connection.ConnectAsync("127.0.0.1", 4723, timeout.Token);
            await using var stream = connection.GetStream();
            using var reader = new StreamReader(stream);
            const string body = """{"implicit":300}""";
            var path = $"/session/{first.SessionId}/timeouts";
            await stream.WriteAsync(Encoding.ASCII.GetBytes(
                $"POST {path} HTTP/1.1\r\nHost: localhost:4723\r\nContent-Type: application/json\r\n" +
                $"Content-Length: {body.Length}\r\nExpect: 100-continue\r\nConnection: close\r\n\r\n"), timeout.Token);

            // Kestrel sends 100 Continue when the endpoint starts reading its body.
            (await reader.ReadLineAsync(timeout.Token)).ShouldStartWith("HTTP/1.1 100");
            (await reader.ReadLineAsync(timeout.Token)).ShouldBeEmpty();

            var sameSession = http.GetAsync(path, timeout.Token);
            var deletion = http.DeleteAsync($"/session/{first.SessionId}", timeout.Token);
            using var independent = await http.GetAsync($"/session/{second.SessionId}/timeouts", timeout.Token);
            independent.StatusCode.ShouldBe(HttpStatusCode.OK);
            await Task.WhenAny(sameSession, deletion, Task.Delay(500, timeout.Token));
            sameSession.IsCompleted.ShouldBeFalse("Commands on the same session must not overlap.");
            deletion.IsCompleted.ShouldBeFalse("DELETE should wait for the in-flight command on the same session.");

            await stream.WriteAsync(Encoding.ASCII.GetBytes(body), timeout.Token);
            (await reader.ReadLineAsync(timeout.Token)).ShouldStartWith("HTTP/1.1 200");
            using var deleted = await deletion;
            deleted.StatusCode.ShouldBe(HttpStatusCode.OK);
            using var queued = await sameSession;
            (queued.StatusCode is HttpStatusCode.OK or HttpStatusCode.NotFound).ShouldBeTrue();
            using var after = await http.GetAsync(path, timeout.Token);
            after.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        }
        finally
        {
            this.StopApp(first, second is null);
            if (second is not null)
            {
                this.StopApp(second, true);
            }
        }
    }

    [Test]
    public async Task ShouldStartWithShortPortAliasAndRestrictHttpRequestHeaders()
    {
        const int port = 4739;
        using var driver = Process.Start(new ProcessStartInfo
        {
            FileName = LegerityWindowsDriverHelper.DriverPath ?? "Legerity.WindowsDriver.exe",
            Arguments = $"-p {port}",
            UseShellExecute = false,
            CreateNoWindow = true,
        }) ?? throw new InvalidOperationException("The Windows driver did not start.");
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            using var http = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{port}") };
            while (true)
            {
                if (driver.HasExited)
                {
                    throw new InvalidOperationException($"The Windows driver exited with code {driver.ExitCode}.");
                }

                try
                {
                    using var status = await http.GetAsync("/status", timeout.Token);
                    status.StatusCode.ShouldBe(HttpStatusCode.OK);
                    break;
                }
                catch (HttpRequestException)
                {
                    await Task.Delay(100, timeout.Token);
                }
            }

            using var foreignHost = new HttpRequestMessage(HttpMethod.Get, "/status");
            foreignHost.Headers.Host = "example.invalid";
            using var hostResponse = await http.SendAsync(foreignHost, timeout.Token);
            hostResponse.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            using var browser = new HttpRequestMessage(HttpMethod.Get, "/status");
            browser.Headers.Add("Origin", "https://example.invalid");
            using var originResponse = await http.SendAsync(browser, timeout.Token);
            originResponse.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }
        finally
        {
            if (!driver.HasExited)
            {
                driver.Kill(entireProcessTree: true);
                await driver.WaitForExitAsync();
            }
        }
    }

    [Test]
    public void ShouldSelectListItemsByExactAndPartialName()
    {
        const string fixture = """
            $ErrorActionPreference = 'Stop'
            Add-Type -AssemblyName PresentationFramework
            $list = [System.Windows.Controls.ListBox]::new()
            [System.Windows.Automation.AutomationProperties]::SetAutomationId($list, 'ColorList')
            foreach ($color in 'Red', 'Green', 'Blue') {
                $item = [System.Windows.Controls.ListBoxItem]::new()
                $item.Content = $color
                [System.Windows.Automation.AutomationProperties]::SetName($item, $color)
                [void] $list.Items.Add($item)
            }
            $window = [System.Windows.Window]::new()
            $window.Title = 'Legerity ListBox fixture'
            $window.Content = $list
            [void] $window.ShowDialog()
            """;

        var executable = Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe");
        var command = Convert.ToBase64String(Encoding.Unicode.GetBytes(fixture));
        var app = this.StartApp(new WindowsAppManagerOptions(executable,
            ("appArguments", $"-NoProfile -STA -EncodedCommand {command}"))
        {
            DriverUri = DriverUri,
            LaunchDriver = true,
            ImplicitWait = ImplicitWait,
        });

        try
        {
            var element = app.FindElement(MobileBy.AccessibilityId("ColorList")).ShouldBeOfType<AppiumElement>();
            var list = new ListBox(element);

            list.ClickItem("Red");
            list.SelectedItem.VerifyNameOrAutomationIdEquals("Red").ShouldBeTrue();
            list.ClickItemByPartialName("Gre");
            list.SelectedItem.VerifyNameOrAutomationIdEquals("Green").ShouldBeTrue();

            GC.KeepAlive(element);
        }
        finally
        {
            this.StopApp(app, true);
        }
    }

    [Test]
    public void ShouldNotStopSessionsOnTheSameOrAnotherOwnedHost()
    {
        var first = this.StartApp(DesktopOptions(DriverUri));
        WebDriver? shared = null;
        WebDriver? independent = null;
        try
        {
            shared = this.StartApp(DesktopOptions(DriverUri));
            independent = this.StartApp(DesktopOptions("http://127.0.0.1:4737"));
            this.StopApp(first, true);
            shared.CurrentWindowHandle.ShouldNotBeNullOrEmpty();
            independent.CurrentWindowHandle.ShouldNotBeNullOrEmpty();

            this.StopApp(shared, true);
            independent.CurrentWindowHandle.ShouldNotBeNullOrEmpty();
        }
        finally
        {
            this.StopApp(first, true);
            if (shared != null)
            {
                this.StopApp(shared, true);
            }

            if (independent != null)
            {
                this.StopApp(independent, true);
            }
        }
    }

    private static WindowsAppManagerOptions DesktopOptions(string uri) => new("Root")
    {
        DriverUri = uri,
        LaunchDriver = true,
        ImplicitWait = ImplicitWait,
    };

    [Test]
    public async Task ShouldAcceptANewSessionAfterTheLastSessionHasBeenIdle()
    {
        const int port = 4738;
        const string endpoint = "http://127.0.0.1:4738";
        LegerityWindowsDriverHelper.Run(port);
        WebDriver? first = null;
        WebDriver? second = null;
        try
        {
            var options = DesktopOptions(endpoint);
            options.LaunchDriver = false;
            first = this.StartApp(options);
            this.StopApp(first);
            await Task.Delay(TimeSpan.FromSeconds(11));
            second = this.StartApp(options);
            second.CurrentWindowHandle.ShouldNotBeNullOrEmpty();
        }
        finally
        {
            this.StopApp(first);
            this.StopApp(second, true);
            if (second is null)
            {
                LegerityWindowsDriverHelper.Stop();
            }
        }
    }
}
