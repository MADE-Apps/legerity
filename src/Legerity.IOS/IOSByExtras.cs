// MADE Apps licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using OpenQA.Selenium;

namespace Legerity.IOS;
/// <summary>
/// Defines a collection of extra locator constraints for <see cref="By"/>.
/// </summary>
public static class IOSByExtras
{
    /// <summary>
    /// Gets a mechanism to find elements by the label.
    /// </summary>
    /// <param name="label">The label to find.</param>
    /// <returns>A <see cref="By"/> object the driver can use to find elements.</returns>
    public static By Label(string label)
    {
        return ByExtras.Attribute("label", label);
    }

    /// <summary>
    /// Gets a mechanism to find elements by a partial label.
    /// </summary>
    /// <param name="label">The label to find.</param>
    /// <returns>A <see cref="By"/> object the driver can use to find elements.</returns>
    public static By PartialLabel(string label)
    {
        return ByExtras.PartialAttribute("label", label);
    }

    /// <summary>
    /// Gets a mechanism to find elements by the value.
    /// </summary>
    /// <param name="value">The value to find.</param>
    /// <returns>A <see cref="By"/> object the driver can use to find elements.</returns>
    public static By Value(string value)
    {
        return ByExtras.Attribute("value", value);
    }

    /// <summary>
    /// Gets a mechanism to find elements by a partial value.
    /// </summary>
    /// <param name="value">The value to find.</param>
    /// <returns>A <see cref="By"/> object the driver can use to find elements.</returns>
    public static By PartialValue(string value)
    {
        return ByExtras.PartialAttribute("value", value);
    }
}