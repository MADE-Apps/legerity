using System.Globalization;
using Legerity.Windows.Elements.Core;
using Legerity.Windows.Tests.Pages;
using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using Shouldly;

namespace Legerity.Windows.Tests.Tests;

[TestFixtureSource(nameof(PlatformOptions))]
internal class DatePickerTests : BaseTestClass
{
    public DatePickerTests(AppManagerOptions options)
        : base(options)
    {
    }

    [TestCaseSource(nameof(DateTestCases))]
    public void ShouldSelectDate(DateTime expectedDate)
    {
        // Arrange
        WebDriver app = this.StartApp();
        DatePickerPage datePickerPage = new HomePage(app).NavigateTo<DatePickerPage>("DatePicker");

        // Act
        datePickerPage.SetSimpleDatePickerDate(expectedDate);

        // Assert
        datePickerPage.SimpleDatePicker.SelectedDate.ShouldBe(expectedDate);
    }

    [Test]
    public void ShouldSelectDateWithFormat()
    {
        // Arrange
        DateTime expectedDate = DateTime.Now.AddDays(1);
        WebDriver app = this.StartApp();
        DatePickerPage datePickerPage = new HomePage(app).NavigateTo<DatePickerPage>("DatePicker");

        // Act
        datePickerPage.SetSimpleDatePickerDate(expectedDate);

        // Assert
        datePickerPage.SimpleDatePicker.Value.ShouldBe(expectedDate.ToString("MMMM d, yyyy", CultureInfo.CurrentCulture));
    }

    [Test]
    public void ShouldKeepThePickerAliveUntilTheFlyoutIsOpened()
    {
        WebDriver app = this.StartApp();
        var page = new HomePage(app).NavigateTo<DatePickerPage>("DatePicker");
        var expected = DateTime.Today.AddDays(1);
        var picker = new CollectBeforeOpeningDatePicker(page.SimpleDatePicker.Element);

        picker.SetDate(expected);

        page.SimpleDatePicker.SelectedDate.ShouldBe(expected);
    }

    private sealed class CollectBeforeOpeningDatePicker(AppiumElement element) : DatePicker(element)
    {
        public override void Click()
        {
            GC.Collect();
            base.Click();
        }
    }

    private static IEnumerable<DateTime> DateTestCases()
    {
        // Ensures that all looping selectors are tested.
        yield return DateTime.Now.AddDays(1).Date;
        yield return DateTime.Now.AddMonths(1).Date;
        yield return DateTime.Now.AddYears(1).Date;
    }
}