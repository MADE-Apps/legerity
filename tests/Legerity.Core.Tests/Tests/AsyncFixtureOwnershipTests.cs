// MADE Apps licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Legerity.Core.Tests.Pages;
using OpenQA.Selenium;
using Shouldly;

namespace Legerity.Core.Tests.Tests;

[TestFixture]
internal class AsyncFixtureOwnershipTests : BaseTestClass
{
    private WebDriver? driver;

    [SetUp]
    public async Task StartBrowser()
    {
        await Task.Yield();
        this.driver = this.StartApp(CreateChromeOptions());
    }

    [Test]
    public void ShouldUseTheDriverRetainedByAsyncSetup()
    {
        var page = new RadioFormPage(this.driver.ShouldNotBeNull());
        page.FindElement(By.Id("language-form")).Displayed.ShouldBeTrue();
    }

    [TearDown]
    public async Task StopBrowser()
    {
        await Task.Yield();
        if (this.driver is { } launched)
        {
            this.StopApp(launched, false);
            launched.SessionId.ShouldBeNull();
            AppManager.Apps.ShouldNotContain(launched);
            this.driver = null;
        }
    }
}
