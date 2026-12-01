using Legerity.Extensions;
using Legerity.Windows.Tests.Pages;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using Shouldly;

namespace Legerity.Windows.Tests.Tests;

[TestFixtureSource(nameof(PlatformOptions))]
internal class FlipViewTests : BaseTestClass
{
    public FlipViewTests(AppManagerOptions options)
        : base(options)
    {
    }

    [Test]
    public void ShouldSelectNextItem()
    {
        // Arrange
        WebDriver app = this.StartApp();
        FlipViewPage flipViewPage = new HomePage(app).NavigateTo<FlipViewPage>("FlipView").SelectXamlFlipViewItemByIndex(1);
        flipViewPage.XamlFlipView.SelectedIndex.ShouldBe(1);

        // Act
        flipViewPage.SelectNextXamlFlipViewItem();

        // Assert
        new WebDriverWait(app, ImplicitWait).Until(_ => flipViewPage.XamlFlipView.SelectedIndex == 2);
    }

    [Test]
    public void ShouldSelectPreviousItem()
    {
        // Arrange
        WebDriver app = this.StartApp();
        FlipViewPage flipViewPage = new HomePage(app).NavigateTo<FlipViewPage>("FlipView").SelectXamlFlipViewItemByIndex(1);
        flipViewPage.XamlFlipView.SelectedIndex.ShouldBe(1);

        // Act
        flipViewPage.SelectPreviousXamlFlipViewItem();

        // Assert
        new WebDriverWait(app, ImplicitWait).Until(_ => flipViewPage.XamlFlipView.SelectedIndex == 0);
    }

    [Test]
    public void ShouldSelectItemByName()
    {
        // Arrange
        WebDriver app = this.StartApp();
        FlipViewPage flipViewPage = new HomePage(app).NavigateTo<FlipViewPage>("FlipView");
        const string expected = "Grapes";

        // Act
        flipViewPage.SelectXamlFlipViewItem(expected);

        // Assert
        flipViewPage.XamlFlipView.SelectedItem.GetName().ShouldBe(expected);
    }

    [Test]
    public void ShouldSelectItemByIndex()
    {
        // Arrange
        WebDriver app = this.StartApp();
        FlipViewPage flipViewPage = new HomePage(app).NavigateTo<FlipViewPage>("FlipView");
        const int expected = 2;

        // Act
        flipViewPage.SelectXamlFlipViewItemByIndex(expected);

        // Assert
        flipViewPage.XamlFlipView.SelectedIndex.ShouldBe(expected);
    }

    [Test]
    public void ShouldNotChangeTheSelectedItemWhenTheRequestedItemIsMissing()
    {
        var app = this.StartApp();
        var page = new HomePage(app).NavigateTo<FlipViewPage>("FlipView");
        page.SelectXamlFlipViewItemByIndex(1);

        Should.Throw<NoSuchElementException>(() => page.SelectXamlFlipViewItem("Not a Gallery image"));
        page.XamlFlipView.SelectedIndex.ShouldBe(1);
        page.XamlFlipView.SelectedItem.GetName().ShouldBe("Grapes");
    }
}