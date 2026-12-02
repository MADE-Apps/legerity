using Legerity.Windows.Extensions;
using Legerity.WinUI.Tests.Pages;
using Legerity.Windows.Elements.WinUI;
using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using Shouldly;

namespace Legerity.WinUI.Tests.Tests;

[TestFixtureSource(nameof(PlatformOptions))]
internal class NavigationViewTests : BaseTestClass
{
    public NavigationViewTests(AppManagerOptions options)
        : base(options)
    {
    }

    [Test]
    public void ShouldClickMenuOption()
    {
        // Arrange
        NavigationViewPage navigationViewPage = this.StartAndNavigateToPage();

        // Act
        navigationViewPage.SelectNavigationViewMenuOption("Menu Item2");

        // Assert
        navigationViewPage.NavigationView.SelectedMenuItem.Element.VerifyNameOrAutomationIdEquals("Menu Item2").ShouldBeTrue();
    }

    [Test]
    public void ShouldClickMenuOptionByPartialName()
    {
        // Arrange
        NavigationViewPage navigationViewPage = this.StartAndNavigateToPage();

        // Act
        navigationViewPage.SelectNavigationViewMenuOptionByPartialName("Item2");

        // Assert
        navigationViewPage.NavigationView.SelectedMenuItem.Element.VerifyNameOrAutomationIdEquals("Menu Item2").ShouldBeTrue();
    }

    [Test]
    public void ShouldOpenSettings()
    {
        // Arrange
        NavigationViewPage navigationViewPage = this.StartAndNavigateToPage();

        // Act
        navigationViewPage.OpenNavigationViewSettings();

        // Assert
        navigationViewPage.NavigationView.SettingsMenuItem.IsSelected().ShouldBeTrue();
    }

    [Test]
    public void ShouldOpenPane()
    {
        // Arrange
        NavigationViewPage navigationViewPage = this.StartAndNavigateToPage().CloseNavigationView();

        // Act
        navigationViewPage.OpenNavigationView();

        // Assert
        navigationViewPage.NavigationView.IsPaneOpen.ShouldBeTrue();
    }

    [Test]
    public void ShouldKeepThePaneElementAliveWhileToggling()
    {
        var page = this.StartAndNavigateToPage().CloseNavigationView();
        var locator = WindowsByExtras.AutomationId("nvSample5");
        var pane = new CollectAfterReadingStateNavigationView((AppiumElement)page.FindElement(locator));

        pane.OpenNavigationPane();
        page.NavigationView.IsPaneOpen.ShouldBeTrue();
    }

    private sealed class CollectAfterReadingStateNavigationView(AppiumElement element) : NavigationView(element)
    {
        public override bool IsPaneOpen
        {
            get
            {
                var open = base.IsPaneOpen;
                GC.Collect();
                return open;
            }
        }
    }

    [Test]
    public void ShouldKeepPaneOpenIfOpenPane()
    {
        // Arrange
        NavigationViewPage navigationViewPage = this.StartAndNavigateToPage().CloseNavigationView().OpenNavigationView();

        // Act
        navigationViewPage.OpenNavigationView();

        // Assert
        navigationViewPage.NavigationView.IsPaneOpen.ShouldBeTrue();
    }

    [Test]
    public void ShouldClosePane()
    {
        // Arrange
        NavigationViewPage navigationViewPage = this.StartAndNavigateToPage().OpenNavigationView();

        // Act
        navigationViewPage.CloseNavigationView();

        // Assert
        navigationViewPage.NavigationView.IsPaneOpen.ShouldBeFalse();
    }

    [Test]
    public void ShouldKeepPaneClosedIfClosePane()
    {
        // Arrange
        NavigationViewPage navigationViewPage = this.StartAndNavigateToPage().OpenNavigationView().CloseNavigationView();

        // Act
        navigationViewPage.CloseNavigationView();

        // Assert
        navigationViewPage.NavigationView.IsPaneOpen.ShouldBeFalse();
    }

    private NavigationViewPage StartAndNavigateToPage()
    {
        WebDriver app = this.StartApp();
        return new HomePage(app).NavigateTo<NavigationViewPage>("NavigationView");
    }
}