using Legerity.Windows.Extensions;
using Legerity.Windows.Tests.Pages;
using OpenQA.Selenium;
using Shouldly;

namespace Legerity.Windows.Tests.Tests;

[TestFixtureSource(nameof(PlatformOptions))]
internal class PivotTests : BaseTestClass
{
    public PivotTests(AppManagerOptions options)
        : base(options)
    {
    }

    [Test]
    public void ShouldSelectPivotItem()
    {
        // Arrange
        WebDriver app = this.StartApp();
        PivotPage pivotPage = new HomePage(app).NavigateTo<PivotPage>("Pivot");
        const string header = "Flagged";
        const string contentName = "flagged emails go here.";
        var exactName = pivotPage.EmailPivot.Items.Any(item => item.VerifyNameOrAutomationIdEquals(header))
            ? header
            : contentName;

        // Act
        pivotPage.ClickEmailTab(exactName);

        // Assert
        pivotPage.EmailPivot.SelectedItem.VerifyNameOrAutomationIdEquals(exactName).ShouldBeTrue();
    }

    [Test]
    public void ShouldSelectPivotItemByPartialName()
    {
        // Arrange
        WebDriver app = this.StartApp();
        PivotPage pivotPage = new HomePage(app).NavigateTo<PivotPage>("Pivot");

        // Act
        pivotPage.ClickEmailTabByPartialName("Flag");

        // Assert
        pivotPage.EmailPivot.SelectedItem.VerifyNameOrAutomationIdContains("Flagged").ShouldBeTrue();
    }
}