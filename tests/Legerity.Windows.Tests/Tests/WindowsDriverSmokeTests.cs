// MADE Apps licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Text;
using OpenQA.Selenium;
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
        [System.Windows.Forms.Application]::Run($form)
        """;

    [Test]
    public void ShouldLaunchAndAttachToTheSameNativeWindowWithoutClosingIt()
    {
        var executable = Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe");
        var command = Convert.ToBase64String(Encoding.Unicode.GetBytes(Fixture));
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
            new Actions(windows).ClickAndHold(commit).Perform();
            try
            {
                inputWait.Message = "The native button never received mouse down.";
                inputWait.Until(_ => nativeInput.Text == "Pressed");
            }
            finally
            {
                windows.ResetInputState();
            }

            inputWait.Message = "The native button never received a click after input state was reset.";
            inputWait.Until(_ => nativeInput.Text == "Clicked");
        }
        finally
        {
            this.StopApp(launched, true);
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
}
