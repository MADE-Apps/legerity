// MADE Apps licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Xml;
using OpenQA.Selenium;

namespace Legerity;
/// <summary>
/// Defines a collection of extra locator constraints for <see cref="By"/>.
/// </summary>
public static class ByExtras
{
    /// <summary>
    /// Gets a mechanism to find elements by the text content.
    /// </summary>
    /// <param name="text">The text to find.</param>
    /// <returns>A <see cref="By"/> object the driver can use to find elements.</returns>
    public static By Text(string text)
    {
        return By.XPath($".//*[text()={XPathLiteral(text)}]");
    }

    /// <summary>
    /// Gets a mechanism to find elements by partial text content.
    /// </summary>
    /// <param name="text">The text to find.</param>
    /// <returns>A <see cref="By"/> object the driver can use to find elements.</returns>
    public static By PartialText(string text)
    {
        return By.XPath($".//*[contains(text(),{XPathLiteral(text)})]");
    }

    /// <summary>Finds elements with an exact attribute value within the search context.</summary>
    /// <param name="name">The attribute name.</param>
    /// <param name="value">The exact value to match.</param>
    /// <returns>A locator for matching elements.</returns>
    public static By Attribute(string name, string value) =>
        By.XPath($".//*[@{XmlConvert.VerifyNCName(name)}={XPathLiteral(value)}]");

    /// <summary>Finds elements with an attribute containing the specified value within the search context.</summary>
    /// <param name="name">The attribute name.</param>
    /// <param name="value">The partial value to match.</param>
    /// <returns>A locator for matching elements.</returns>
    public static By PartialAttribute(string name, string value) =>
        By.XPath($".//*[@{XmlConvert.VerifyNCName(name)} and contains(@{name},{XPathLiteral(value)})]");

    private static string XPathLiteral(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (!value.Contains('\''))
        {
            return $"'{value}'";
        }

        if (!value.Contains('"'))
        {
            return $"\"{value}\"";
        }

        return "concat('" + string.Join("',\"'\",'", value.Split('\'')) + "')";
    }
}