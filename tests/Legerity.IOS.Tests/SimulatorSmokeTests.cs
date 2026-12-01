// MADE Apps licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Net;
using System.Text.Json;
using Legerity.IOS.Elements.Core;
using NUnit.Framework;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.iOS;
using OpenQA.Selenium.Support.UI;
using Shouldly;

namespace Legerity.IOS.Tests;

[TestFixture]
internal class SimulatorSmokeTests
{
    [Test]
    public async Task ShouldLaunchInteractWithAndQuitTheSimulatorApp()
    {
        const string endpoint = "http://127.0.0.1:4723";
        var fixture = RequiredEnvironmentVariable("LEGERITY_IOS_FIXTURE_APP");
        Directory.Exists(fixture).ShouldBeTrue($"Missing iOS simulator app: {fixture}");
        var app = AppManager.StartApp(new IOSAppManagerOptions
        {
            AppId = fixture,
            DeviceId = RequiredEnvironmentVariable("LEGERITY_IOS_UDID"),
            DeviceName = RequiredEnvironmentVariable("LEGERITY_IOS_DEVICE_NAME"),
            OSVersion = RequiredEnvironmentVariable("LEGERITY_IOS_VERSION"),
            DriverUri = endpoint,
            ImplicitWait = TimeSpan.FromSeconds(10),
            AdditionalOptions =
            [
                ("usePrebuiltWDA", true),
                ("isHeadless", true),
                ("derivedDataPath", RequiredEnvironmentVariable("LEGERITY_IOS_WDA_DERIVED_DATA")),
                ("wdaStartupRetries", 1),
                ("wdaLaunchTimeout", 180_000),
                ("settings[keyboardWaitTimeout]", 10.0),
                ("showXcodeLog", true)
            ],
        });
        var session = app.SessionId;

        try
        {
            app.ShouldBeOfType<IOSDriver>();
            var input = (AppiumElement)app.FindElement(MobileBy.AccessibilityId("fixture-input"));
            input.Displayed.ShouldBeTrue();
            var field = new TextField(input);
            field.AppendText("Legerity");
            field.Text.ShouldBe("Legerity");
            app.FindElement(MobileBy.AccessibilityId("fixture-submit")).Click();
            new WebDriverWait(app, TimeSpan.FromSeconds(10)).Until(driver =>
                driver.FindElement(MobileBy.AccessibilityId("fixture-result")).Text == "Submitted: Legerity");
            GC.KeepAlive(input);
        }
        finally
        {
            AppManager.StopApp(app);
        }

        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        using var response = await http.GetAsync($"{endpoint}/session/{session}/source");
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        body.RootElement.GetProperty("value").GetProperty("error").GetString().ShouldBe("invalid session id");
    }

    private static string RequiredEnvironmentVariable(string name) =>
        Environment.GetEnvironmentVariable(name) is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException($"Set {name} before running iOS simulator tests.");
}
