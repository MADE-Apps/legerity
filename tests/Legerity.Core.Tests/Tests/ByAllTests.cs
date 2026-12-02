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
    public void ShouldPreserveTheFirstLocatorsOrderAndDuplicates()
    {
        var page = this.StartRadioForm();
        var paragraphs = page.App.FindElements(By.TagName("p"));
        var first = new ReorderedLocator(By.TagName("p"));
        var second = new ReorderedLocator(ByExtras.PartialText("Please select"));

        var result = new ByAll(first, second).FindElements(page.App);

        result.ShouldBe(new[] { paragraphs[1], paragraphs[0], paragraphs[1] });
        first.Calls.ShouldBe(1);
        second.Calls.ShouldBe(1);
    }

    [Test]
    public void ShouldPreserveElementEqualityForCustomWrappers()
    {
        var page = this.StartRadioForm();
        var realElement = page.App.FindElements(By.TagName("p"))[0];
        var wrapper = new WrappedParagraph(page.App, realElement);
        var wrapped = new SingleElementLocator(wrapper);

        var result = new ByAll(wrapped, By.TagName("p")).FindElements(page.App);

        result.Count.ShouldBe(1);
        result[0].ShouldBeSameAs(wrapper);
    }

    private sealed class WrappedParagraph(WebDriver driver, IWebElement element) : WebElement(driver, "wrapper"), IWrapsElement
    {
        public IWebElement WrappedElement => element;
    }

    private sealed class SingleElementLocator(IWebElement element) : By
    {
        public override ReadOnlyCollection<IWebElement> FindElements(ISearchContext context) =>
            Array.AsReadOnly(new[] { element });
    }

    private sealed class ReorderedLocator(By locator) : By
    {
        public int Calls { get; private set; }

        public override ReadOnlyCollection<IWebElement> FindElements(ISearchContext context)
        {
            this.Calls++;
            var matches = locator.FindElements(context);
            return Array.AsReadOnly(new[] { matches[1], matches[0], matches[1] });
        }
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