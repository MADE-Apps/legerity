using Legerity.Windows.Tests.Pages;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using Shouldly;

namespace Legerity.Windows.Tests.Tests;

[TestFixtureSource(nameof(PlatformOptions))]
internal class PasswordBoxTests : BaseTestClass
{
    public PasswordBoxTests(AppManagerOptions options)
        : base(options)
    {
    }

    [Test]
    public void ShouldSetPassword()
    {
        // Arrange
        WebDriver app = this.StartApp();
        PasswordBoxPage passwordBoxPage = new HomePage(app).NavigateTo<PasswordBoxPage>("PasswordBox");

        const string input = "password";
        var passwordBox = passwordBoxPage.PasswordBox;

        passwordBox.SetText(input);
        new WebDriverWait(app, ImplicitWait).Until(_ => passwordBox.Password.Length == input.Length);
        AssertMasked(passwordBox.Password);
        passwordBox.RevealPassword();
        try
        {
            AssertMasked(passwordBox.Password);
            AssertMasked(passwordBox.Element.GetAttribute("Value.Value"));
        }
        finally
        {
            passwordBox.HidePassword();
        }

        AssertMasked(passwordBox.Password);

        static void AssertMasked(string value)
        {
            value.Length.ShouldBe(input.Length);
            value.All(character => character == value[0]).ShouldBeTrue();
        }
    }
}