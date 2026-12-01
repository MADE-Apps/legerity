// MADE Apps licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Collections.ObjectModel;
using Legerity.Core.Tests.Pages;
using OpenQA.Selenium;
using Shouldly;

namespace Legerity.Core.Tests.Tests;

[TestFixture]
[Parallelizable(ParallelScope.All)]
internal class ByAllTests : BaseTestClass
{
    [Test]
    public void ShouldFindElementByAll()
    {
        // Arrange
        RadioFormPage page = this.StartRadioForm();

        // Act
        WebElement element = page.FindElement(new ByAll(By.TagName("p"), ByExtras.PartialText("Please select")));

        // Assert
        element.ShouldNotBeNull();
        element.Text.ShouldBe("Please select your favorite Web language:");
    }

    [Test]
    public void ShouldFindElementsByAll()
    {
        // Arrange
        RadioFormPage page = this.StartRadioForm();

        // Act
        ReadOnlyCollection<WebElement> elements =
            page.FindElements(new ByAll(By.TagName("p"), ByExtras.PartialText("Please select")));

        // Assert
        elements.ShouldNotBeNull();
        elements.Count.ShouldBe(2);
    }

    [Test]
    public void ShouldThrowNoSuchElementExceptionIfFindElementReturnsNoResult()
    {
        // Arrange
        RadioFormPage page = this.StartRadioForm();

        // Act & Assert
        Should.Throw<NoSuchElementException>(() =>
            page.FindElement(new ByAll(By.TagName("p"), ByExtras.PartialText("This text does not exist"))));
    }

    [Test]
    public void ShouldReturnEmptyCollectionIfFindElementsReturnsNoResult()
    {
        // Arrange
        RadioFormPage page = this.StartRadioForm();

        // Act
        ReadOnlyCollection<WebElement> elements =
            page.FindElements(new ByAll(By.TagName("p"), ByExtras.PartialText("This text does not exist")));

        // Assert
        elements.ShouldNotBeNull();
        elements.Count.ShouldBe(0);
    }
}