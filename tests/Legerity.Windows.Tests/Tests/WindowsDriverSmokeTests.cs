// MADE Apps licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Text;
using OpenQA.Selenium;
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
        $field = New-Object System.Windows.Forms.TextBox
        $field.Text = 'Native UIA'
        $form.Controls.Add($field)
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
            var handle = launched.CurrentWindowHandle;
            var input = By.TagName("edit");
            launched.FindElement(input).Text.ShouldBe("Native UIA");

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
        }
        finally
        {
            this.StopApp(launched, true);
        }
    }
}
