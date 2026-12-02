// MADE Apps licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Net;

namespace Legerity.Web.Tests.Pages;

internal static class LocalWebFixture
{
    public const string Title = "Legerity Web Test Fixture";

    public static string Url { get; } = CreateUrl(multiple: false, showBanner: true);

    public static string MultipleSelectUrl { get; } = CreateUrl(multiple: true, showBanner: false);

    private static string CreateUrl(bool multiple, bool showBanner)
    {
        var content = $$"""
            <button type="button" onclick="this.textContent='Clicked!'">Click Me!</button>
            <input id="vehicle1" type="checkbox">
            <input id="birthday" type="date">
            <input id="myfile" type="file">
            <img src="data:image/gif;name=img_girl.jpg;base64,R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7" alt="Girl in a jacket" width="500" height="600">
            <ol><li>Coffee</li><li>Tea</li><li>Milk</li></ol>
            <input id="quantity" type="number" min="1" max="5">
            <input id="vol" type="range" min="0" max="50">
            <input id="fname" type="text">
            <textarea id="w3review" rows="4" cols="50"></textarea>
            <form>
              <input id="html" type="radio" name="fav_language" value="HTML">
              <input id="css" type="radio" name="fav_language" value="CSS">
              <input id="javascript" type="radio" name="fav_language" value="JavaScript">
            </form>
            <form>
              <input type="radio" name="platform" value="Windows">
              <input type="radio" name="platform" value="Android">
              <input type="radio" name="platform" value="iOS">
            </form>
            <select id="cars" {{(multiple ? "multiple" : "")}}>
              <option value="volvo">Volvo</option>
              <option value="saab">Saab</option>
              <option value="opel">Opel</option>
              <option value="audi">Audi</option>
            </select>
            <table>
              <tr><th>Company</th><th>Contact</th><th>Country</th></tr>
              <tr><td>Alfreds Futterkiste</td><td>Maria Anders</td><td>Germany</td></tr>
              <tr><td>Centro comercial Moctezuma</td><td>Contact B</td><td>Mexico</td></tr>
              <tr><td>Ernst Handel</td><td>Contact C</td><td>Austria</td></tr>
              <tr><td>Island Trading</td><td>Contact D</td><td>UK</td></tr>
              <tr><td>Laughing Bacchus Winecellars</td><td>Contact E</td><td>Canada</td></tr>
              <tr><td>Magazzini Alimentari Riuniti</td><td>Contact F</td><td>Italy</td></tr>
            </table>
            <table hidden><tr><td>Unrelated table</td></tr></table>
            """;

        var banner = showBanner
            ? """<iframe id="fast-cmp-iframe" srcdoc="<button>Accept</button>"></iframe>"""
            : "";
        var html = $"""
            <!doctype html>
            <title>{Title}</title>
            {banner}
            <iframe id="iframeResult" width="900" height="650" srcdoc="{WebUtility.HtmlEncode(content)}"></iframe>
            """;
        return "data:text/html;charset=utf-8," + Uri.EscapeDataString(html);
    }
}
