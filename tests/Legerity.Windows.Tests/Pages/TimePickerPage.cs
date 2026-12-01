using Legerity.Extensions;
using Legerity.Windows.Elements.Core;
using OpenQA.Selenium;
using OpenQA.Selenium.Appium;

namespace Legerity.Windows.Tests.Pages;

internal class TimePickerPage : BaseNavigationPage
{
    public TimePickerPage(WebDriver app) : base(app)
    {
    }

    public TimePicker TimePicker => this.FindElement(By.Name("time picker"));

    public string SelectedTimeLabel =>
        this.TimePicker.Element.FindElement(MobileBy.AccessibilityId("FlyoutButton")).GetName().RemoveUnicodeCharacters();

    public TimePickerPage SetTimePickerTime(TimeSpan time)
    {
        this.TimePicker.SetTime(time);
        return this;
    }
}