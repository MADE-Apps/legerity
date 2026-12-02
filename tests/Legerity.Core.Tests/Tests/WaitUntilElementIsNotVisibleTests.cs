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
internal class WaitUntilElementIsNotVisibleTests : BaseTestClass
{
    [Test]
    public void ShouldWaitUntilElementIsNotVisible()
    {
        // Arrange
        WebDriver app = this.StartApp(CreateChromeOptions());

        // Act & Assert
        app.WaitUntil(WaitUntilConditions.ElementIsNotVisible(By.TagName("select")), ImplicitWait);
    }

    [Test]
    public void ShouldWaitUntilElementIsNotVisibleInElement()
    {
        // Arrange
        RadioFormPage page = this.StartRadioForm();

        WebElement element = page.FindElement(By.TagName("form"));

        // Act & Assert
        element.WaitUntil(WaitUntilConditions.ElementIsNotVisibleInElement<WebElement>(By.TagName("select")),
            ImplicitWait);
    }

    [Test]
    public void ShouldWaitUntilElementIsNotVisibleInElementWrapper()
    {
        // Arrange
        RadioFormPage page = this.StartRadioForm();

        Form form = page.FindElement(By.TagName("form"));

        // Act & Assert
        form.WaitUntil(WaitUntilConditions.ElementIsNotVisibleInElementWrapper<WebElement>(By.TagName("select")),
            ImplicitWait);
    }

    [Test]
    public void ShouldWaitUntilElementIsNotVisibleInPageObject()
    {
        // Arrange
        RadioFormPage page = this.StartRadioForm();

        // Act & Assert
        page.WaitUntil(WaitUntilConditions.ElementIsNotVisibleInPage<RadioFormPage>(By.TagName("select")), ImplicitWait);
    }
}