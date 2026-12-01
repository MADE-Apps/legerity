// MADE Apps licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Legerity.Extensions;
using OpenQA.Selenium;
using OpenQA.Selenium.Appium;

namespace Legerity.Windows.Elements.Core;
/// <summary>
/// Defines a <see cref="AppiumElement"/> wrapper for the core UWP PasswordBox control.
/// </summary>
public class PasswordBox : TextBox
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PasswordBox"/> class.
    /// </summary>
    /// <param name="element">
    /// The <see cref="AppiumElement"/> reference.
    /// </param>
    public PasswordBox(AppiumElement element)
        : base(element)
    {
    }

    /// <summary>
    /// Gets the element associated with the reveal password button.
    /// </summary>
    /// <exception cref="NoSuchElementException">Thrown when no element matches the expected locator.</exception>
    public virtual ToggleButton RevealButton => this.FindElement(WindowsByExtras.AutomationId("RevealButton"));

    /// <summary>
    /// Gets the password box text as exposed by the automation provider.
    /// </summary>
    /// <remarks>
    /// <see cref="RevealPassword"/> changes the visual display. The Windows UI Automation provider
    /// can continue to return masked characters even while the reveal button is held.
    /// </remarks>
    /// <exception cref="StaleElementReferenceException">Thrown when an element is no longer valid in the document DOM.</exception>
    public virtual string Password => this.Text;

    /// <summary>
    /// Allows conversion of a <see cref="WebElement"/> to the <see cref="PasswordBox"/> without direct casting.
    /// </summary>
    /// <param name="element">
    /// The <see cref="WebElement"/>.
    /// </param>
    /// <returns>
    /// The <see cref="PasswordBox"/>.
    /// </returns>
    public static implicit operator PasswordBox(WebElement element)
    {
        return new PasswordBox(element as AppiumElement);
    }

    /// <summary>
    /// Holds the reveal button to show the password visually without changing automation access.
    /// </summary>
    /// <exception cref="NoSuchElementException">Thrown when no element matches the expected locator.</exception>
    public virtual void RevealPassword()
    {
        this.RevealButton.ClickAndHold();
    }

    /// <summary>
    /// Hides the password text in the password box.
    /// </summary>
    /// <exception cref="NoSuchElementException">Thrown when no element matches the expected locator.</exception>
    public virtual void HidePassword()
    {
        this.RevealButton.ReleaseHold();
    }
}