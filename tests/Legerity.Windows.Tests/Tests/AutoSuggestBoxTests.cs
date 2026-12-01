using System.Collections.ObjectModel;
using Legerity.Windows.Elements.Core;
using Legerity.Windows.Tests.Pages;
using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using Shouldly;

namespace Legerity.Windows.Tests.Tests;

[TestFixtureSource(nameof(PlatformOptions))]
internal class AutoSuggestBoxTests : BaseTestClass
{
    public AutoSuggestBoxTests(AppManagerOptions options)
        : base(options)
    {
    }

    [Test]
    public void ShouldSetText()
    {
        // Arrange
        const string expectedText = "British Shorthair";

        WebDriver app = this.StartApp();
        AutoSuggestBoxPage autoSuggestBoxPage = new HomePage(app).NavigateTo<AutoSuggestBoxPage>("AutoSuggestBox");

        // Act
        autoSuggestBoxPage.SetBasicSuggestionText(expectedText);

        // Assert
        autoSuggestBoxPage.BasicAutoSuggestBox.Text.ShouldBe(expectedText);
    }

    [Test]
    public void ShouldSelectSuggestion()
    {
        // Arrange
        const string expectedText = "British Shorthair";

        WebDriver app = this.StartApp();
        AutoSuggestBoxPage autoSuggestBoxPage = new HomePage(app).NavigateTo<AutoSuggestBoxPage>("AutoSuggestBox");

        // Act
        autoSuggestBoxPage.SelectBasicSuggestion(expectedText);

        // Assert
        autoSuggestBoxPage.BasicAutoSuggestBox.Text.ShouldBe(expectedText);
    }

    [Test]
    public void ShouldSelectSuggestionByValue()
    {
        // Arrange
        const string expectedText = "British Shorthair";

        WebDriver app = this.StartApp();
        AutoSuggestBoxPage autoSuggestBoxPage = new HomePage(app).NavigateTo<AutoSuggestBoxPage>("AutoSuggestBox");

        // Act
        autoSuggestBoxPage.SelectBasicSuggestionByValue("British", expectedText);

        // Assert
        autoSuggestBoxPage.BasicAutoSuggestBox.Text.ShouldBe(expectedText);
    }

    [Test]
    public void ShouldSelectSuggestionByPartialSuggestion()
    {
        // Arrange
        WebDriver app = this.StartApp();
        AutoSuggestBoxPage autoSuggestBoxPage = new HomePage(app).NavigateTo<AutoSuggestBoxPage>("AutoSuggestBox");

        // Act
        autoSuggestBoxPage.SelectBasicSuggestionByPartialSuggestion("British", "Shorthair");

        // Assert
        autoSuggestBoxPage.BasicAutoSuggestBox.Text.ShouldBe("British Shorthair");
    }

    [Test]
    public void ShouldKeepTheSuggestionListAliveBetweenWaitingAndFinding()
    {
        var app = this.StartApp();
        var page = new HomePage(app).NavigateTo<AutoSuggestBoxPage>("AutoSuggestBox");
        page.BasicAutoSuggestBox.SetText("British");
        var list = new CollectBeforeReadingItemsListView(page.BasicAutoSuggestBox.SuggestionList.Element);

        list.ClickItem("British Shorthair");

        page.BasicAutoSuggestBox.Text.ShouldBe("British Shorthair");
    }

    [Test]
    public void ShouldKeepTheSuggestionBoxAliveAfterEnteringText()
    {
        var app = this.StartApp();
        var page = new HomePage(app).NavigateTo<AutoSuggestBoxPage>("AutoSuggestBox");
        var box = new CollectAfterEnteringTextAutoSuggestBox(page.BasicAutoSuggestBox.Element);

        box.SelectSuggestion("British", "British Shorthair");

        page.BasicAutoSuggestBox.Text.ShouldBe("British Shorthair");
    }

    private sealed class CollectAfterEnteringTextAutoSuggestBox(AppiumElement element) : AutoSuggestBox(element)
    {
        public override void SetText(string value)
        {
            base.SetText(value);
            GC.Collect();
        }
    }

    private sealed class CollectBeforeReadingItemsListView(AppiumElement element) : ListView(element)
    {
        public override ReadOnlyCollection<AppiumElement> Items
        {
            get
            {
                GC.Collect();
                return base.Items;
            }
        }
    }
}