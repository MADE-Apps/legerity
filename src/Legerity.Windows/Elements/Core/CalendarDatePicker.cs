// MADE Apps licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Globalization;
using Legerity.Extensions;
using Legerity.Windows.Extensions;
using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Support.UI;

namespace Legerity.Windows.Elements.Core;
/// <summary>
/// Defines a <see cref="AppiumElement"/> wrapper for the core UWP CalendarDatePicker control.
/// </summary>
public class CalendarDatePicker : WindowsElementWrapper
{
    private readonly By calendarViewLocator = MobileBy.AccessibilityId("CalendarView");
    private AppiumElement[]? visibleCalendarsBeforeClick;

    /// <summary>
    /// Initializes a new instance of the <see cref="CalendarDatePicker"/> class.
    /// </summary>
    /// <param name="element">
    /// The <see cref="AppiumElement"/> reference.
    /// </param>
    public CalendarDatePicker(AppiumElement element)
        : base(element)
    {
    }

    /// <summary>
    /// Gets the calendar flyout opened by <see cref="Click"/> on this picker.
    /// </summary>
    /// <exception cref="NoSuchElementException">Thrown when no element matches the expected locator.</exception>
    /// <exception cref="InvalidElementStateException">Thrown when multiple new calendars are visible.</exception>
    public virtual CalendarView CalendarViewFlyout => this.FindCalendarViewFlyout();

    /// <summary>
    /// Opens the calendar flyout and records existing calendars so it can identify the calendar that appears.
    /// </summary>
    public override void Click()
    {
        var element = this.Element;
        this.visibleCalendarsBeforeClick = null;
        var before = this.GetVisibleCalendars(this.Driver).ToArray();
        base.Click();
        this.visibleCalendarsBeforeClick = before;
        GC.KeepAlive(element);
    }

    /// <summary>
    /// Gets the value of the calendar date picker.
    /// </summary>
    /// <exception cref="StaleElementReferenceException">Thrown when an element is no longer valid in the document DOM.</exception>
    public virtual string Value => this.GetValue().RemoveUnicodeCharacters();

    /// <summary>
    /// Gets the value of the calendar date picker as a <see cref="DateTime"/>.
    /// </summary>
    public virtual DateTime? SelectedDate => this.GetSelectedDate();

    /// <summary>
    /// Allows conversion of a <see cref="WebElement"/> to the <see cref="CalendarDatePicker"/> without direct casting.
    /// </summary>
    /// <param name="element">
    /// The <see cref="WebElement"/>.
    /// </param>
    /// <returns>
    /// The <see cref="CalendarDatePicker"/>.
    /// </returns>
    public static implicit operator CalendarDatePicker(WebElement element)
    {
        return new CalendarDatePicker(element as AppiumElement);
    }

    /// <summary>
    /// Sets the selected date of the calendar view.
    /// </summary>
    /// <param name="date">The date to set to.</param>
    /// <exception cref="InvalidElementStateException">Thrown when an element is not enabled.</exception>
    /// <exception cref="StaleElementReferenceException">Thrown when an element is no longer valid in the document DOM.</exception>
    /// <exception cref="NoSuchElementException">Thrown when no element matches the expected locator.</exception>
    public virtual void SetDate(DateTime date)
    {
        var element = this.Element;
        this.Click();
        this.CalendarViewFlyout.SetDate(date);
        GC.KeepAlive(element);
    }

    private CalendarView FindCalendarViewFlyout()
    {
        var before = this.visibleCalendarsBeforeClick ??
            throw new NoSuchElementException("Open this CalendarDatePicker before looking up its calendar flyout.");
        var driver = this.Driver;
        var wait = new WebDriverWait(driver, TimeSpan.FromSeconds(2));
        wait.Message = "No new calendar became visible after opening this CalendarDatePicker.";
        try
        {
            return wait.Until(_ =>
            {
                var candidates = this.GetVisibleCalendars(driver)
                    .Where(calendar => !before.Any(existing => existing.Equals(calendar)))
                    .Take(2)
                    .ToArray();
                if (candidates.Length > 1)
                {
                    throw new InvalidElementStateException("Multiple calendars appeared after opening this CalendarDatePicker.");
                }

                return candidates.SingleOrDefault();
            });
        }
        catch (WebDriverTimeoutException exception)
        {
            throw new NoSuchElementException(wait.Message, exception);
        }
    }

    private IEnumerable<AppiumElement> GetVisibleCalendars(IWebDriver driver)
    {
        return driver.FindElements(this.calendarViewLocator)
            .OfType<AppiumElement>()
            .Where(item => item.GetAttribute("ClassName") == "CalendarView" && item.Displayed);
    }

    private DateTime? GetSelectedDate()
    {
        var value = this.Value;
        return string.IsNullOrEmpty(value) ? default :
            DateTime.TryParse(value, CultureInfo.CurrentCulture, DateTimeStyles.AllowWhiteSpaces, out DateTime date) ? date : default(DateTime?);
    }
}