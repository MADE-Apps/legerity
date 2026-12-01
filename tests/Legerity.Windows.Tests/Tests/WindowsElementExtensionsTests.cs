
using Legerity.Windows.Elements.Core;
using Legerity.Windows.Extensions;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Windows;
using Shouldly;

namespace Legerity.Windows.Tests.Tests;

[TestFixtureSource(nameof(PlatformOptions))]
internal class WindowsElementExtensionsTests : BaseTestClass
{
    public WindowsElementExtensionsTests(AppManagerOptions options)
        : base(options)
    {
    }

    [Test]
    public void ShouldFindWindowsDriverElementByAutomationId()
    {
        // Arrange
        WindowsDriver app = this.StartWindowsApp();

        // Act
        var element = app.FindElementByAutomationId(GetHomeLocators(app).ImageId);

        // Assert
        element.ShouldNotBeNull();
    }

    [Test]
    public void ShouldFindNestedWrapperElementByAutomationId()
    {
        // Arrange
        WindowsDriver app = this.StartWindowsApp();
        var locators = GetHomeLocators(app);
        AppiumElement itemGridView = app.FindElement(WindowsByExtras.AutomationId(locators.GridId));

        // Act
        AppiumElement element = itemGridView.FindElementByAutomationId(locators.ImageId);

        // Assert
        element.ShouldNotBeNull();
    }

    [Test]
    public void ShouldTryWaitUntilWrapperElementConditionIsMet()
    {
        // Arrange
        WindowsDriver app = this.StartWindowsApp();
        GridView itemGridView = app.FindElement(WindowsByExtras.AutomationId(GetHomeLocators(app).GridId));

        // Act
        var success = itemGridView.TryWaitUntil(gridView => gridView.IsVisible, ImplicitWait);

        // Assert
        success.ShouldBeTrue();
    }

    private static (string GridId, string ImageId) GetHomeLocators(WindowsDriver app)
    {
        const string updatedGrid = "RecentlyAddedAndUpdatedGridView";
        return app.FindElements(MobileBy.AccessibilityId(updatedGrid)).Count > 0
            ? (updatedGrid, "gridImage")
            : ("ItemGridView", "headerImage");
    }
}