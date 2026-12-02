using Legerity.Windows.Tests.Pages;
using OpenQA.Selenium;
using Shouldly;

namespace Legerity.Windows.Tests.Tests;

[TestFixtureSource(nameof(PlatformOptions))]
internal class TimePickerTests : BaseTestClass
{
    public TimePickerTests(AppManagerOptions options)
        : base(options)
    {
    }

    [Test]
    public void ShouldSetTime()
    {
        // Arrange
        TimePickerPage timePickerPage = this.StartAndNavigateToPage();

        // Act
        timePickerPage.SetTimePickerTime(new TimeSpan(12, 30, 0));

        // Assert
        timePickerPage.SelectedTimeLabel.ShouldContain("12:30");
    }

    private TimePickerPage StartAndNavigateToPage()
    {
        WebDriver app = this.StartApp();
        return new HomePage(app).NavigateTo<TimePickerPage>("TimePicker");
    }
}