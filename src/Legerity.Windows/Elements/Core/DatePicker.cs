// MADE Apps licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Globalization;
using System.Text.RegularExpressions;
using Legerity.Extensions;
using Legerity.Windows.Extensions;
using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Support.UI;

namespace Legerity.Windows.Elements.Core;
/// <summary>
/// Defines a <see cref="AppiumElement"/> wrapper for the core UWP DatePicker control.
/// </summary>
public class DatePicker : WindowsElementWrapper
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DatePicker"/> class.
    /// </summary>
    /// <param name="element">
    /// The <see cref="AppiumElement"/> reference.
    /// </param>
    public DatePicker(AppiumElement element)
        : base(element)
    {
    }

    /// <summary>
    /// Gets the value of the date picker.
    /// </summary>
    /// <exception cref="NoSuchElementException">Thrown when no element matches the expected locator.</exception>
    /// <exception cref="StaleElementReferenceException">Thrown when an element is no longer valid in the document DOM.</exception>
    public virtual string Value => this.GetValue();

    /// <summary>
    /// Gets the value of the date picker as a <see cref="DateTime"/>.
    /// </summary>
    public virtual DateTime? SelectedDate => this.GetSelectedDate();

    /// <summary>
    /// Allows conversion of a <see cref="WebElement"/> to the <see cref="DatePicker"/> without direct casting.
    /// </summary>
    /// <param name="element">
    /// The <see cref="WebElement"/>.
    /// </param>
    /// <returns>
    /// The <see cref="DatePicker"/>.
    /// </returns>
    public static implicit operator DatePicker(WebElement element)
    {
        return new DatePicker(element as AppiumElement);
    }

    /// <summary>
    /// Sets the date to the specified date.
    /// </summary>
    /// <param name="date">The date to set.</param>
    /// <exception cref="InvalidElementStateException">Thrown when an element is not enabled.</exception>
    /// <exception cref="StaleElementReferenceException">Thrown when an element is no longer valid in the document DOM.</exception>
    /// <exception cref="NoSuchElementException">Thrown when no element matches the expected locator.</exception>
    /// <exception cref="WebDriverTimeoutException">Thrown when a date component does not settle on the requested value.</exception>
    public virtual void SetDate(DateTime date)
    {
        var element = this.Element;
        DateTime? selectedDate = this.SelectedDate;
        if (selectedDate.HasValue && selectedDate.Value.Date == date.Date)
        {
            return;
        }

        var selectedDay = selectedDate?.ToString("%d");
        var selectedMonth = selectedDate?.ToString("MMMM");
        var selectedYear = selectedDate?.ToString("yyyy");

        // Taps the date picker to show the popup.
        this.Click();

        // Native accessibility IDs avoid serializing the flyout's looping selectors for XPath.
        var driver = this.Driver;
        var popup = driver.FindElement(MobileBy.AccessibilityId("DatePickerFlyoutPresenter"));

        AppiumElement FindPart(string id) => popup.FindElement(MobileBy.AccessibilityId(id));
        void SelectPart(string id, string value)
        {
            var item = FindPart(id).FindElement(By.Name(value));
            item.Click();
            new WebDriverWait(driver, TimeSpan.FromSeconds(3)).Until(_ => item.Selected);
        }

        if (selectedYear != date.ToString("yyyy"))
        {
            SelectPart("YearLoopingSelector", date.ToString("yyyy"));
        }

        if (selectedMonth != date.ToString("MMMM"))
        {
            SelectPart("MonthLoopingSelector", date.ToString("MMMM"));
        }

        if (selectedDay != date.ToString("%d"))
        {
            SelectPart("DayLoopingSelector", date.ToString("%d"));
        }

        FindPart("AcceptButton").Click();
        GC.KeepAlive(element);
    }

    /// <inheritdoc/>
    public override void Click()
    {
        this.Element.FindElementByAutomationId("FlyoutButton").Click();
    }

    /// <exception cref="NoSuchElementException">Thrown when no element matches the expected locator.</exception>
    /// <exception cref="StaleElementReferenceException">Thrown when an element is no longer valid in the document DOM.</exception>
    private string GetValue()
    {
        AppiumElement button = this.FindElement(WindowsByExtras.AutomationId("FlyoutButton"));
        var name = button.GetName().RemoveUnicodeCharacters();
        Match match = Regex.Match(name, @"\w+\s\d{1,2},\s\d{4}");
        return match.Success ? match.Value : null;
    }

    private DateTime? GetSelectedDate()
    {
        var value = this.Value;
        return string.IsNullOrEmpty(value) ? default :
            DateTime.TryParse(value, CultureInfo.CurrentCulture, DateTimeStyles.AllowWhiteSpaces, out DateTime date) ? date : default(DateTime?);
    }
}