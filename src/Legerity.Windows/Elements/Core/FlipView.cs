// MADE Apps licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Collections.ObjectModel;
using System.Globalization;
using Legerity.Extensions;
using Legerity.Windows.Extensions;
using OpenQA.Selenium;
using OpenQA.Selenium.Appium;

namespace Legerity.Windows.Elements.Core;
/// <summary>
/// Defines a <see cref="AppiumElement"/> wrapper for the core UWP FlipView control.
/// </summary>
public class FlipView : WindowsElementWrapper
{
    /// <summary>
    /// Initializes a new instance of the <see cref="FlipView"/> class.
    /// </summary>
    /// <param name="element">
    /// The <see cref="AppiumElement"/> reference.
    /// </param>
    public FlipView(AppiumElement element)
        : base(element)
    {
    }

    /// <summary>
    /// Gets the item elements currently exposed by the flip view's automation provider.
    /// </summary>
    /// <remarks>A virtualized provider may expose only the selected item.</remarks>
    public virtual ReadOnlyCollection<AppiumElement> Items => this.Element.FindElements(By.ClassName("FlipViewItem"));

    /// <summary>
    /// Gets the element associated with the next item button.
    /// </summary>
    /// <exception cref="NoSuchElementException">Thrown when no element matches the expected locator.</exception>
    public virtual Button NextButton => this.FindElement(WindowsByExtras.AutomationId("NextButtonHorizontal"));

    /// <summary>
    /// Gets the element associated with the previous item button.
    /// </summary>
    /// <exception cref="NoSuchElementException">Thrown when no element matches the expected locator.</exception>
    public virtual Button PreviousButton => this.FindElement(WindowsByExtras.AutomationId("PreviousButtonHorizontal"));

    /// <summary>
    /// Gets the currently selected item.
    /// </summary>
    public virtual AppiumElement SelectedItem => this.GetSelectedItem(this.Items);

    /// <summary>
    /// Gets the zero-based logical position of the selected item, or -1 when no item is selected.
    /// </summary>
    public virtual int SelectedIndex
    {
        get
        {
            var items = this.Items;
            return GetItemIndex(this.GetSelectedItem(items), items);
        }
    }

    private AppiumElement GetSelectedItem(ReadOnlyCollection<AppiumElement> items)
    {
        // WinUI can expose only the selected item as a child of a virtualized FlipView.
        if (items.Count <= 1)
        {
            return items.FirstOrDefault();
        }

        var selectedName = this.Element.GetAttribute("Selection.Selection");
        return (!string.IsNullOrEmpty(selectedName)
            ? items.FirstOrDefault(item => string.Equals(selectedName, item.GetName(), StringComparison.OrdinalIgnoreCase))
            : null) ?? items.FirstOrDefault(item => item.IsSelected());
    }

    private static int GetItemIndex(AppiumElement item, ReadOnlyCollection<AppiumElement> items)
    {
        return GetPositiveAttribute(item, "PositionInSet") is int position ? position - 1 : items.IndexOf(item);
    }

    private static int? GetPositiveAttribute(AppiumElement item, string attribute)
    {
        return int.TryParse(item?.GetAttribute(attribute), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)
            && value > 0 ? value : null;
    }

    /// <summary>
    /// Allows conversion of a <see cref="WebElement"/> to the <see cref="FlipView"/> without direct casting.
    /// </summary>
    /// <param name="element">
    /// The <see cref="WebElement"/>.
    /// </param>
    /// <returns>
    /// The <see cref="FlipView"/>.
    /// </returns>
    public static implicit operator FlipView(WebElement element)
    {
        return new FlipView(element as AppiumElement);
    }

    /// <summary>
    /// Selects an item in the flip view by the specified name.
    /// </summary>
    /// <param name="name">
    /// The name of the item.
    /// </param>
    /// <exception cref="StaleElementReferenceException">Thrown when an element is no longer valid in the document DOM.</exception>
    /// <exception cref="InvalidElementStateException">Thrown when an element is not enabled.</exception>
    /// <exception cref="NoSuchElementException">Thrown when there is no item matching the name.</exception>
    /// <exception cref="WebDriverTimeoutException">Thrown when the expected selection does not appear.</exception>
    public virtual void SelectItem(string name)
    {
        var element = this.Element;
        var items = this.Items;
        var match = items.FirstOrDefault(MatchesName);
        if (match != null)
        {
            this.SelectItemByIndex(GetItemIndex(match, items));
            GC.KeepAlive(element);
            return;
        }

        var selected = this.GetSelectedItem(items);
        var position = GetPositiveAttribute(selected, "PositionInSet");
        if (position.HasValue && GetPositiveAttribute(selected, "SizeOfSet") is int size && size > items.Count)
        {
            for (var index = 0; index < size; index++)
            {
                this.SelectItemByIndex(index);
                if (MatchesName(this.SelectedItem))
                {
                    GC.KeepAlive(element);
                    return;
                }
            }

            this.SelectItemByIndex(position.Value - 1);
        }

        GC.KeepAlive(element);
        throw new NoSuchElementException($"Unable to find FlipView item using '{name}'.");

        bool MatchesName(AppiumElement item) =>
            item?.Text.Contains(name, CultureInfo.InvariantCulture, CompareOptions.IgnoreCase) == true;
    }

    /// <summary>
    /// Selects an item in the flip view by index.
    /// </summary>
    /// <param name="index">The index of the item to select.</param>
    /// <exception cref="InvalidElementStateException">Thrown when an element is not enabled.</exception>
    /// <exception cref="StaleElementReferenceException">Thrown when an element is no longer valid in the document DOM.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the index is outside the available logical items.</exception>
    /// <exception cref="WebDriverTimeoutException">Thrown when the expected selection does not appear.</exception>
    public virtual void SelectItemByIndex(int index)
    {
        var element = this.Element;
        var size = GetPositiveAttribute(this.SelectedItem, "SizeOfSet");
        if (index < 0 || (size.HasValue && index >= size.Value))
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        var currentItemIdx = this.SelectedIndex;
        if (currentItemIdx < 0)
        {
            throw new InvalidElementStateException("The FlipView has no selected item.");
        }

        if (!size.HasValue && index >= this.Items.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        while (currentItemIdx != index)
        {
            var forward = currentItemIdx < index;
            var expected = currentItemIdx + (forward ? 1 : -1);
            if (forward)
            {
                this.SelectNext();
            }
            else
            {
                this.SelectPrevious();
            }

            this.WaitUntil(flipView => flipView.SelectedIndex == expected, TimeSpan.FromSeconds(3));
            currentItemIdx = expected;
        }

        GC.KeepAlive(element);
    }

    /// <summary>
    /// Selects the next item in the flip view.
    /// </summary>
    /// <exception cref="InvalidElementStateException">Thrown when an element is not enabled.</exception>
    /// <exception cref="StaleElementReferenceException">Thrown when an element is no longer valid in the document DOM.</exception>
    public virtual void SelectNext()
    {
        this.Element.SendKeys(Keys.ArrowRight);
    }

    /// <summary>
    /// Selects the previous item in the flip view.
    /// </summary>
    /// <exception cref="InvalidElementStateException">Thrown when an element is not enabled.</exception>
    /// <exception cref="StaleElementReferenceException">Thrown when an element is no longer valid in the document DOM.</exception>
    public virtual void SelectPrevious()
    {
        this.Element.SendKeys(Keys.ArrowLeft);
    }
}