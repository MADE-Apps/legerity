using Legerity.Helpers;
using Legerity.Web.Tests.Pages;
using OpenQA.Selenium;

namespace Legerity.Web.Tests.Tests;

internal abstract class W3SchoolsBaseTestClass : BaseTestClass
{
    protected W3SchoolsBaseTestClass()
    {
    }

    protected W3SchoolsBaseTestClass(AppManagerOptions options)
        : base(options)
    {
    }

    protected WebDriver StartApp(AppManagerOptions options = default)
    {
        return this.StartApp(options ?? this.Options, WaitUntilConditions.TitleContains(LocalWebFixture.Title), ImplicitWait);
    }
}