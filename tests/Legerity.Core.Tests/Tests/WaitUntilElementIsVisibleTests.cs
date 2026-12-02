// MADE Apps licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Legerity.Core.Tests.Pages;
using Legerity.Extensions;
using Legerity.Helpers;
using Legerity.Web.Elements.Core;
using OpenQA.Selenium;

namespace Legerity.Core.Tests.Tests;

[TestFixture]
[Parallelizable(ParallelScope.All)]
internal class WaitUntilElementIsVisibleTests : BaseTestClass
{
    [Test]
    public void ShouldWaitUntilElementIsVisible()
    {
        // Arrange
        WebDriver app = this.StartApp(CreateChromeOptions());

        // Act & Assert
        app.WaitUntil(WaitUntilConditions.ElementIsVisible(By.TagName("input")), ImplicitWait);
    }

    [Test]
    public void ShouldWaitUntilElementIsVisibleInElement()
    {
        // Arrange
        RadioFormPage page = this.StartRadioForm();

        WebElement element = page.FindElement(By.TagName("form"));

        // Act & Assert
        element.WaitUntil(WaitUntilConditions.ElementIsVisibleInElement<WebElement>(By.TagName("input")),
            ImplicitWait);
    }

    [Test]
    public void ShouldWaitUntilElementIsVisibleInElementWrapper()
    {
        // Arrange
        RadioFormPage page = this.StartRadioForm();

        Form form = page.FindElement(By.TagName("form"));

        // Act & Assert
        form.WaitUntil(WaitUntilConditions.ElementIsVisibleInElementWrapper<WebElement>(By.TagName("input")),
            ImplicitWait);
    }

    [Test]
    public void ShouldWaitUntilElementIsVisibleInPageObject()
    {
        // Arrange
        RadioFormPage page = this.StartRadioForm();

        // Act & Assert
        page.WaitUntil(WaitUntilConditions.ElementIsVisibleInPage<RadioFormPage>(By.TagName("input")), ImplicitWait);
    }
}