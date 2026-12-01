// MADE Apps licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Collections.ObjectModel;
using Legerity.Core.Tests.Pages;
using Legerity.Web.Extensions;
using OpenQA.Selenium;
using Shouldly;

namespace Legerity.Core.Tests.Tests;

[TestFixture]
[Parallelizable(ParallelScope.All)]
internal class ByNestedTests : BaseTestClass
{
    [Test]
    public void ShouldFindElementByNested()
    {
        // Arrange
        RadioFormPage page = this.StartRadioForm();

        // Act
        WebElement element = page.FindElement(new ByNested(By.TagName("form"), By.TagName("input")));

        // Assert
        element.ShouldNotBeNull();
        element.GetValue().ShouldBe("HTML");
    }

    [Test]
    public void ShouldFindElementsByNested()
    {
        // Arrange
        RadioFormPage page = this.StartRadioForm();

        // Act
        ReadOnlyCollection<WebElement> elements =
            page.FindElements(new ByNested(By.TagName("form"), WebByExtras.InputType("radio")));

        // Assert
        elements.ShouldNotBeNull();
        elements.Count.ShouldBe(6);
    }

    [Test]
    public void ShouldThrowNoSuchElementExceptionIfFindElementReturnsNoResult()
    {
        RadioFormPage page = this.StartRadioForm();

        // Act & Assert
        Should.Throw<NoSuchElementException>(
            () => page.FindElement(new ByNested(By.TagName("form"), By.TagName("div"))));
    }

    [Test]
    public void ShouldReturnEmptyCollectionIfFindElementsReturnsNoResult()
    {
        // Arrange
        RadioFormPage page = this.StartRadioForm();

        // Act
        ReadOnlyCollection<WebElement> elements =
            page.FindElements(new ByNested(By.TagName("form"), By.TagName("div")));

        // Assert
        elements.ShouldNotBeNull();
        elements.Count.ShouldBe(0);
    }
}