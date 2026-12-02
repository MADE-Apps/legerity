
using Legerity.Windows.Elements.Core;
using OpenQA.Selenium;

namespace Legerity.Windows.Tests.Pages;

internal class AppBarToggleButtonPage : BaseNavigationPage
{
    private static readonly By SymbolButton = By.Name("SymbolIcon");

    public AppBarToggleButtonPage(WebDriver app) : base(app)
    {
    }

    public AppBarToggleButton SymbolToggleButton => this.FindElement(SymbolButton);

    protected override By Trait => SymbolButton;

    public AppBarToggleButtonPage ToggleSymbolOn()
    {
        this.SymbolToggleButton.ToggleOn();
        return this;
    }

    public AppBarToggleButtonPage ToggleSymbolOff()
    {
        this.SymbolToggleButton.ToggleOff();
        return this;
    }
}