
using Legerity.Windows.Elements.Core;
using OpenQA.Selenium;

namespace Legerity.Windows.Tests.Pages;

internal class ComboBoxPage : BaseNavigationPage
{
    private static readonly By ColorComboBoxLocator = By.Name("Colors");

    public ComboBoxPage(WebDriver app) : base(app)
    {
    }

    protected override By Trait => ColorComboBoxLocator;

    public ComboBox ColorComboBox => this.FindElement(ColorComboBoxLocator);

    public ComboBoxPage SelectColorByName(string name)
    {
        this.ColorComboBox.SelectItem(name);
        return this;
    }

    public ComboBoxPage SelectColorByPartialName(string name)
    {
        this.ColorComboBox.SelectItemByPartialName(name);
        return this;
    }
}