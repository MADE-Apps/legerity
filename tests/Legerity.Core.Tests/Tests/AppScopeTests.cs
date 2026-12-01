// MADE Apps licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using OpenQA.Selenium;
using Shouldly;

namespace Legerity.Core.Tests.Tests;

[TestFixture]
internal class AppScopeTests : BaseTestClass
{
    [Test]
    public async Task ShouldKeepDriversAndOptionsIsolatedBetweenAsyncTestFlows()
    {
        var defaults = this.Options;
        using var barrier = new Barrier(2);
        await Task.WhenAll(Task.Run(() => VerifyFlowAsync("First")), Task.Run(() => VerifyFlowAsync("Second")));
        this.Options.ShouldBe(defaults);

        async Task VerifyFlowAsync(string name)
        {
            using var scope = AppManager.BeginAppScope();
            WebDriver launched = await LaunchAsync(name);
            try
            {
                barrier.SignalAndWait(TimeSpan.FromSeconds(45)).ShouldBeTrue();
                App.ShouldBeSameAs(launched);
                AppManager.WebApp.ShouldBeSameAs(launched);
                App.Title.ShouldBe(name);
            }
            finally
            {
                this.StopApp(false);
            }

            App.ShouldBeNull();
            AppManager.Apps.ShouldNotContain(launched);
        }

        async Task<WebDriver> LaunchAsync(string name)
        {
            await Task.Yield();
            var options = CreateChromeOptions();
            options.Url = $"data:text/html,<title>{name}</title>";
            return this.StartApp(options);
        }
    }
}
