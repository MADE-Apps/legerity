
using Legerity.Windows.Elements.Core;
using OpenQA.Selenium;

namespace Legerity.Windows.Tests.Pages;

internal class CheckBoxPage : BaseNavigationPage
{
    public CheckBoxPage(WebDriver app) : base(app)
    {
    }

    public CheckBox TwoStateCheckBox => this.FindElement(By.XPath(".//*[@Name='Two-state' or @Name='Two-state CheckBox']"));

    public CheckBox ThreeStateCheckBox => this.FindElement(By.XPath(".//*[@Name='Three-state' or @Name='Three-state CheckBox']"));

    public CheckBoxPage CheckOnTwoStateCheckBox()
    {
        this.TwoStateCheckBox.CheckOn();
        return this;
    }

    public CheckBoxPage CheckOffTwoStateCheckBox()
    {
        this.TwoStateCheckBox.CheckOff();
        return this;
    }

    public CheckBoxPage CheckIndeterminateThreeStateCheckBox()
    {
        while (!this.ThreeStateCheckBox.IsIndeterminate)
        {
            this.ThreeStateCheckBox.Click();
        }

        return this;
    }
}