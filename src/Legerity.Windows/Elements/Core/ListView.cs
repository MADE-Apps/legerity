// MADE Apps licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Collections.ObjectModel;
using Legerity.Exceptions;
using Legerity.Windows.Extensions;

using OpenQA.Selenium;
using OpenQA.Selenium.Appium;

namespace Legerity.Windows.Elements.Core;
/// <summary>
/// Defines a <see cref="AppiumElement"/> wrapper for the core UWP ListView control.
/// </summary>
public class ListView : WindowsElementWrapper
{
    private readonly By listViewItemLocator = By.ClassName("ListViewItem");

    /// <summary>
    /// Initializes a new instance of the <see cref="ListView"/> class.
    /// </summary>
    /// <param name="element">
    /// The <see cref="AppiumElement"/> reference.
    /// </param>
    public ListView(AppiumElement element)
        : base(element)
    {
    }

    /// <summary>
    /// Gets the collection of items associated with the list view.
    /// </summary>
    public virtual ReadOnlyCollection<AppiumElement> Items => this.Element.FindElements(this.listViewItemLocator);

    /// <summary>
    /// Gets the element associated with the currently selected item.
    /// </summary>
    /// <exception cref="StaleElementReferenceException">Thrown when an element is no longer valid in the document DOM.</exception>
    public virtual AppiumElement SelectedItem => this.Items.FirstOrDefault(i => i.IsSelected());

    /// <summary>
    /// Allows conversion of a <see cref="WebElement"/> to the <see cref="ListView"/> without direct casting.
    /// </summary>
    /// <param name="element">
    /// The <see cref="WebElement"/>.
    /// </param>
    /// <returns>
    /// The <see cref="ListView"/>.
    /// </returns>
    public static implicit operator ListView(WebElement element)
    {
        return new ListView(element as AppiumElement);
    }

    /// <summary>
    /// Clicks on an item in the list view with the specified item name.
    /// </summary>
    /// <param name="name">
    /// The name of the item to click.
    /// </param>
    /// <exception cref="ElementsNotShownException">Thrown when no elements are shown for the expected locator.</exception>
    /// <exception cref="NoSuchElementException">Thrown when no element matches the expected locator.</exception>
    /// <exception cref="InvalidElementStateException">Thrown when an element is not enabled.</exception>
    /// <exception cref="StaleElementReferenceException">Thrown when an element is no longer valid in the document DOM.</exception>
    public virtual void ClickItem(string name)
    {
        var element = this.Element;
        this.VerifyElementsShown(this.listViewItemLocator, TimeSpan.FromSeconds(2));
        AppiumElement item = this.Items.FirstOrDefault(candidate => candidate.VerifyNameOrAutomationIdEquals(name)) ?? throw new NoSuchElementException($"Unable to find element using {name}");
        item.Click();
        GC.KeepAlive(element);
    }

    /// <summary>
    /// Clicks on an item in the list view with the specified partial item name.
    /// </summary>
    /// <param name="partialName">The partial name match for the item to click.</param>
    /// <exception cref="ElementsNotShownException">Thrown when no elements are shown for the expected locator.</exception>
    /// <exception cref="NoSuchElementException">Thrown when no element matches the expected locator.</exception>
    /// <exception cref="InvalidElementStateException">Thrown when an element is not enabled.</exception>
    /// <exception cref="StaleElementReferenceException">Thrown when an element is no longer valid in the document DOM.</exception>
    public virtual void ClickItemByPartialName(string partialName)
    {
        var element = this.Element;
        this.VerifyElementsShown(this.listViewItemLocator, TimeSpan.FromSeconds(2));
        AppiumElement item =
            this.Items.FirstOrDefault(candidate => candidate.VerifyNameOrAutomationIdContains(partialName)) ?? throw new NoSuchElementException($"Unable to find element using {partialName}");
        item.Click();
        GC.KeepAlive(element);
    }
}