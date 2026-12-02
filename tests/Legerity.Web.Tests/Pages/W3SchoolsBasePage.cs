// MADE Apps licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Legerity.Extensions;
using Legerity.Web.Tests.Tests;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace Legerity.Web.Tests.Pages;

internal abstract class W3SchoolsBasePage : BasePage
{
    private readonly By contentFrameLocator = By.Id("iframeResult");
    private readonly By cmpFrameLocator = By.Id("fast-cmp-iframe");
    private readonly By acceptCookiesButtonLocator = By.TagName("button").WithText("Accept");

    protected W3SchoolsBasePage(WebDriver app)
        : base(app, BaseTestClass.ImplicitWait)
    {
    }

    protected override By Trait => this.contentFrameLocator;

    public T AcceptCookies<T>() where T : W3SchoolsBasePage
    {
        var frames = this.App.FindElements(this.cmpFrameLocator);
        if (frames.Count == 0)
        {
            return (T)this;
        }

        this.App.SwitchTo().Frame(frames[0]);
        try
        {
            var wait = new WebDriverWait(this.App, this.WaitTimeout);
            wait.Until(driver =>
            {
                var button = driver.FindElement(this.acceptCookiesButtonLocator);
                return button.Displayed && button.Enabled ? button : null;
            }).Click();
        }
        catch (WebDriverTimeoutException)
        {
            // Cookie banner did not appear; continue without it.
        }
        finally
        {
            this.App.SwitchTo().DefaultContent();
        }

        return (T)this;
    }

    public T SwitchToContentFrame<T>() where T : W3SchoolsBasePage
    {
        this.WaitUntil(
            _ => this.App.FindElement(this.contentFrameLocator).Displayed,
            this.WaitTimeout);
        this.App.SwitchTo().Frame(this.App.FindElement(this.contentFrameLocator));
        return (T)this;
    }
}