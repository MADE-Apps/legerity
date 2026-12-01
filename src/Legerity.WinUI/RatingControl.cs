// MADE Apps licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Legerity.Extensions;
using Legerity.Windows.Extensions;
using OpenQA.Selenium;
using OpenQA.Selenium.Appium;

namespace Legerity.Windows.Elements.WinUI;
/// <summary>
/// Defines a <see cref="AppiumElement"/> wrapper for the WinUI Rating control.
/// </summary>
public class RatingControl : WindowsElementWrapper
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RatingControl"/> class.
    /// </summary>
    /// <param name="element">
    /// The <see cref="AppiumElement"/> reference.
    /// </param>
    public RatingControl(AppiumElement element)
        : base(element)
    {
    }

    /// <summary>
    /// Gets the value of the rating out of 5.
    /// </summary>
    /// <exception cref="StaleElementReferenceException">Thrown when an element is no longer valid in the document DOM.</exception>
    public virtual double Value => this.GetRangeValue();

    /// <summary>
    /// Gets a value indicating whether the control is in a readonly state.
    /// </summary>
    /// <exception cref="StaleElementReferenceException">Thrown when an element is no longer valid in the document DOM.</exception>
    public virtual bool IsReadonly => this.IsRangeReadonly();

    /// <summary>
    /// Gets the minimum rating value.
    /// </summary>
    /// <exception cref="StaleElementReferenceException">Thrown when an element is no longer valid in the document DOM.</exception>
    public virtual double Minimum => this.GetRangeMinimum();

    /// <summary>
    /// Gets the maximum rating value.
    /// </summary>
    /// <exception cref="StaleElementReferenceException">Thrown when an element is no longer valid in the document DOM.</exception>
    public virtual double Maximum => this.GetRangeMaximum();

    /// <summary>
    /// Allows conversion of a <see cref="WebElement"/> to the <see cref="RatingControl"/> without direct casting.
    /// </summary>
    /// <param name="element">
    /// The <see cref="WebElement"/>.
    /// </param>
    /// <returns>
    /// The <see cref="RatingControl"/>.
    /// </returns>
    public static implicit operator RatingControl(WebElement element)
    {
        return new RatingControl(element as AppiumElement);
    }

    /// <summary>
    /// Sets the value of the rating control.
    /// </summary>
    /// <param name="value">
    /// The value.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the value is out of the minimum and maximum range of the rating control.
    /// </exception>
    /// <exception cref="StaleElementReferenceException">Thrown when an element is no longer valid in the document DOM.</exception>
    /// <exception cref="InvalidElementStateException">Thrown when an element is not enabled.</exception>
    /// <exception cref="WebDriverTimeoutException">Thrown when the rating does not change after a key press.</exception>
    public virtual void SetValue(double value)
    {
        var min = this.Minimum;
        var max = this.Maximum;

        if (value < min)
        {
            throw new ArgumentOutOfRangeException(
                nameof(value),
                value,
                $"Value must be greater than or equal to the minimum value {min}");
        }

        if (value > max)
        {
            throw new ArgumentOutOfRangeException(
                nameof(value),
                value,
                $"Value must be less than or equal to the maximum value {max}");
        }

        var element = this.Element;
        this.Click();

        var currentValue = this.Value;
        while (Math.Abs(currentValue - value) > double.Epsilon)
        {
            element.SendKeys(currentValue < value ? Keys.ArrowRight : Keys.ArrowLeft);
            double nextValue = currentValue;
            this.WaitUntil(_ =>
            {
                nextValue = this.Value;
                return nextValue != currentValue;
            }, TimeSpan.FromSeconds(3));

            if (Math.Abs(nextValue - value) >= Math.Abs(currentValue - value))
            {
                throw new InvalidElementStateException($"The rating changed from {currentValue} to {nextValue} instead of advancing toward {value}.");
            }

            currentValue = nextValue;
        }

        GC.KeepAlive(element);
    }
}