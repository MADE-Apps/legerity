using Legerity.Windows.Elements.Core;
using OpenQA.Selenium;

namespace Legerity.Windows.Tests.Pages;

internal class FlipViewPage : BaseNavigationPage
{
    private readonly By flipViewLocator = By.ClassName(nameof(FlipView));

    public FlipViewPage(WebDriver app) : base(app)
    {
    }

    // Both Gallery versions declare the horizontal image example before the vertical one.
    public FlipView XamlFlipView => this.FindElement(this.flipViewLocator);

    public FlipViewPage SelectXamlFlipViewItem(string name)
    {
        this.XamlFlipView.SelectItem(name);
        return this;
    }

    public FlipViewPage SelectXamlFlipViewItemByIndex(int index)
    {
        this.XamlFlipView.SelectItemByIndex(index);
        return this;
    }

    public FlipViewPage SelectNextXamlFlipViewItem()
    {
        this.XamlFlipView.SelectNext();
        return this;
    }

    public FlipViewPage SelectPreviousXamlFlipViewItem()
    {
        this.XamlFlipView.SelectPrevious();
        return this;
    }

    public FlipViewPage ClickNextXamlFlipViewItem()
    {
        this.XamlFlipView.NextButton.Click();
        return this;
    }

    public FlipViewPage ClickPreviousXamlFlipViewItem()
    {
        this.XamlFlipView.PreviousButton.Click();
        return this;
    }
}