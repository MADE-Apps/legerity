// MADE Apps licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Legerity.Core.Tests.Tests;
using OpenQA.Selenium;

namespace Legerity.Core.Tests.Pages;

internal sealed class RadioFormPage(WebDriver app) : BasePage(app, BaseTestClass.ImplicitWait)
{
    public static string Url { get; } = "data:text/html;charset=utf-8," + Uri.EscapeDataString("""
        <!doctype html>
        <title>Radio form test fixture</title>
        <p>Please select your favorite Web language:</p>
        <form id="language-form">
          <label><input type="radio" name="fav_language" value="HTML">HTML</label>
          <label><input type="radio" name="fav_language" value="CSS">CSS</label>
          <label><input type="radio" name="fav_language" value="JavaScript">JavaScript</label>
        </form>
        <p>Please select your preferred test platform:</p>
        <form id="platform-form">
          <label><input type="radio" name="platform" value="Windows">Windows</label>
          <label><input type="radio" name="platform" value="Android">Android</label>
          <label><input type="radio" name="platform" value="iOS">iOS</label>
        </form>
        """);

    protected override By Trait => By.Id("language-form");
}