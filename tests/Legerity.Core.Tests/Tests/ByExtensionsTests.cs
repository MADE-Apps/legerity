// MADE Apps licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Collections.ObjectModel;
using Legerity.Core.Tests.Pages;
using Legerity.Extensions;
using OpenQA.Selenium;
using Shouldly;

namespace Legerity.Core.Tests.Tests;

[TestFixture]
[Parallelizable(ParallelScope.All)]
internal class ByExtensionsTests : BaseTestClass
{
    [Test]
    public void ShouldMatchQuotedTextAndAttributesOnlyWithinTheParent()
    {
        var page = this.StartRadioForm();
        const string label = "Pat's \"test\" button";
        var parent = By.Id("quoted-local");

        var exact = page.FindElements(parent.ThenFind(By.TagName("button").WithText(label).WithAttribute("data-label", label)));
        var partial = page.FindElements(parent.ThenFind(by => by
            .TagName("button")
            .HasPartialText("Pat's \"test\"")
            .HasPartialAttribute("data-label", "Pat's \"test\"")));

        exact.Select(element => element.GetDomAttribute("id")).ShouldBe(["quoted-target"]);
        partial.Select(element => element.GetDomAttribute("id")).ShouldBe(["quoted-target"]);
    }

    [Test]
    public void ShouldFindElementWithText()
    {
        // Arrange
        RadioFormPage page = this.StartRadioForm();

        // Act
        WebElement element = page.FindElement(By.TagName("p").WithText("Please select your favorite Web language:"));

        // Assert
        element.ShouldNotBeNull();
        element.Text.ShouldBe("Please select your favorite Web language:");
    }

    [Test]
    public void ShouldFindElementsWithPartialText()
    {
        // Arrange
        RadioFormPage page = this.StartRadioForm();

        // Act
        ReadOnlyCollection<WebElement> elements =
            page.FindElements(By.TagName("p").WithPartialText("Please select"));

        // Assert
        elements.ShouldNotBeNull();
        elements.Count.ShouldBe(2);
    }

    [Test]
    public void ShouldFindNestedElementWithThenFind()
    {
        // Arrange
        RadioFormPage page = this.StartRadioForm();

        // Act
        ReadOnlyCollection<WebElement> elements =
            page.FindElements(By.TagName("form").ThenFind(By.TagName("input")));

        // Assert
        elements.ShouldNotBeNull();
        elements.Count.ShouldBeGreaterThan(0);
    }

    [Test]
    public void ShouldFindElementWithAttribute()
    {
        // Arrange
        RadioFormPage page = this.StartRadioForm();

        // Act
        WebElement element = page.FindElement(By.TagName("input").WithAttribute("type", "radio"));

        // Assert
        element.ShouldNotBeNull();
    }

    [Test]
    public void ShouldFindElementWithAndChaining()
    {
        // Arrange
        RadioFormPage page = this.StartRadioForm();

        // Act - find a paragraph that also contains specific text
        WebElement element = page.FindElement(By.TagName("p").And(ByExtras.PartialText("Please select")));

        // Assert
        element.ShouldNotBeNull();
        element.Text.ShouldContain("Please select");
    }

    [Test]
    public void ShouldFindElementWithThatBuilder()
    {
        // Arrange
        RadioFormPage page = this.StartRadioForm();

        // Act
        WebElement element = page.FindElement(
            By.TagName("p").That(by => by.HasPartialText("Please select")));

        // Assert
        element.ShouldNotBeNull();
        element.Text.ShouldContain("Please select");
    }

    [Test]
    public void ShouldFindElementWithThatBuilderMultipleConstraints()
    {
        // Arrange
        RadioFormPage page = this.StartRadioForm();

        // Act - find input that has type=radio AND name=fav_language
        WebElement element = page.FindElement(
            By.TagName("input").That(by => by
                .HasAttribute("type", "radio")
                .HasAttribute("name", "fav_language")));

        // Assert
        element.ShouldNotBeNull();
    }

    [Test]
    public void ShouldFindElementWithThenFindBuilder()
    {
        // Arrange
        RadioFormPage page = this.StartRadioForm();

        // Act - find input elements within form using builder
        ReadOnlyCollection<WebElement> elements = page.FindElements(
            By.TagName("form").ThenFind(by => by.TagName("input")));

        // Assert
        elements.ShouldNotBeNull();
        elements.Count.ShouldBeGreaterThan(0);
    }

    [Test]
    public void ShouldFindElementWithThenFindBuilderAndConstraints()
    {
        // Arrange
        RadioFormPage page = this.StartRadioForm();

        // Act - find radio inputs within form using builder
        WebElement element = page.FindElement(
            By.TagName("form").ThenFind(by => by
                .TagName("input")
                .HasAttribute("type", "radio")));

        // Assert
        element.ShouldNotBeNull();
    }
}