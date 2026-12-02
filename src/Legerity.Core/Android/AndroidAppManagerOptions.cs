// MADE Apps licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using OpenQA.Selenium.Appium;

namespace Legerity.Android;
/// <summary>
/// Defines a specific <see cref="AppiumManagerOptions"/> for an Android application.
/// </summary>
public class AndroidAppManagerOptions : AppiumManagerOptions
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidAppManagerOptions"/> class.
    /// </summary>
    public AndroidAppManagerOptions()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidAppManagerOptions"/> class.
    /// </summary>
    /// <param name="appPath">
    /// The path of the application under test, e.g. c:/users/legerity/source/myapp/com.instagram.android.apk.
    /// </param>
    public AndroidAppManagerOptions(string appPath)
        : this(null, null, appPath, null, null, null, null)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidAppManagerOptions"/> class.
    /// </summary>
    /// <param name="appPath">
    /// The path of the application under test, e.g. c:/users/legerity/source/myapp/com.instagram.android.apk.
    /// </param>
    /// <param name="additionalOptions">
    /// The additional options to apply to the <see cref="AppiumOptions"/>.
    /// </param>
    public AndroidAppManagerOptions(
        string appPath,
        params (string, object)[] additionalOptions)
        : this(null, null, appPath, null, null, null, additionalOptions)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidAppManagerOptions"/> class.
    /// </summary>
    /// <param name="appId">
    /// The ID of the application under test, e.g. com.instagram.android.
    /// </param>
    /// <param name="appActivity">
    /// The activity of the application to start, e.g. com.instagram.android.activity.MainTabActivity.
    /// </param>
    public AndroidAppManagerOptions(
        string appId,
        string appActivity)
        : this(appId, appActivity, null, null, null, null, null)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidAppManagerOptions"/> class.
    /// </summary>
    /// <param name="appId">
    /// The ID of the application under test, e.g. com.instagram.android.
    /// </param>
    /// <param name="appActivity">
    /// The activity of the application to start, e.g. com.instagram.android.activity.MainTabActivity.
    /// </param>
    /// <param name="additionalOptions">
    /// The additional options to apply to the <see cref="AppiumOptions"/>.
    /// </param>
    public AndroidAppManagerOptions(
        string appId,
        string appActivity,
        params (string, object)[] additionalOptions)
        : this(appId, appActivity, null, null, null, null, additionalOptions)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidAppManagerOptions"/> class.
    /// </summary>
    /// <param name="appId">
    /// The ID of the application under test, e.g. com.instagram.android.
    /// </param>
    /// <param name="appActivity">
    /// The activity of the application to start, e.g. com.instagram.android.activity.MainTabActivity.
    /// </param>
    /// <param name="appPath">
    /// The path of the application under test, e.g. c:/users/legerity/source/myapp/com.instagram.android.apk.
    /// </param>
    /// <param name="osVersion">
    /// The version of Android to run the application on.
    /// </param>
    /// <param name="deviceName">
    /// The name of the Android device to run the application on.
    /// </param>
    /// <param name="deviceId">
    /// The ID of the Android device to run the application on.
    /// </param>
    /// <param name="additionalOptions">
    /// The additional options to apply to the <see cref="AppiumOptions"/>.
    /// </param>
    public AndroidAppManagerOptions(
        string appId,
        string appActivity,
        string appPath,
        string osVersion,
        string deviceName,
        string deviceId,
        params (string, object)[] additionalOptions)
    {
        this.AppId = appId;
        this.AppActivity = appActivity;
        this.AppPath = appPath;
        this.OSVersion = osVersion;
        this.DeviceName = deviceName;
        this.DeviceId = deviceId;
        this.AdditionalOptions = additionalOptions;
    }

    /// <summary>
    /// Gets or sets the ID of the application under test.
    /// </summary>
    public string AppId { get; set; }

    /// <summary>
    /// Gets or sets the activity of the application to start, e.g. com.instagram.android.activity.MainTabActivity.
    /// </summary>
    public string AppActivity { get; set; }

    /// <summary>
    /// Gets or sets the path of the application under test, e.g. c:/users/legerity/source/myapp/com.instagram.android.apk.
    /// </summary>
    public string AppPath { get; set; }

    /// <summary>
    /// Gets or sets the version of Android to run the application on.
    /// </summary>
    public string OSVersion { get; set; }

    /// <summary>
    /// Gets or sets the name of the Android device to run the application on.
    /// </summary>
    public string DeviceName { get; set; }

    /// <summary>
    /// Gets or sets the ID of the Android device to run the application on.
    /// </summary>
    public string DeviceId { get; set; }

    /// <summary>
    /// Gets or sets the Appium automation engine. Defaults to <c>UiAutomator2</c>.
    /// </summary>
    public string AutomationName { get; set; } = "UiAutomator2";

    /// <summary>
    /// Gets or sets a value indicating whether to launch the Appium server instance.
    /// </summary>
    public bool LaunchAppiumServer { get; set; }

    /// <summary>
    /// Configures the <see cref="AppiumManagerOptions.AppiumOptions"/> with the specified additional options.
    /// </summary>
    public override void Configure()
    {
        base.Configure();

        this.AppiumOptions.PlatformName = "Android";
        this.AppiumOptions.AutomationName = this.AutomationName;

        if (!string.IsNullOrWhiteSpace(this.OSVersion))
        {
            this.AppiumOptions.PlatformVersion = this.OSVersion;
        }

        if (!string.IsNullOrWhiteSpace(this.DeviceName))
        {
            this.AppiumOptions.DeviceName = this.DeviceName;
        }

        if (!string.IsNullOrWhiteSpace(this.DeviceId))
        {
            this.AppiumOptions.AddAdditionalAppiumOption("udid", this.DeviceId);
        }

        if (!string.IsNullOrWhiteSpace(this.AppId))
        {
            this.AppiumOptions.AddAdditionalAppiumOption("appPackage", this.AppId);
        }

        if (!string.IsNullOrWhiteSpace(this.AppActivity))
        {
            this.AppiumOptions.AddAdditionalAppiumOption("appActivity", this.AppActivity);
        }

        if (!string.IsNullOrWhiteSpace(this.AppPath))
        {
            this.AppiumOptions.App = this.AppPath;
        }
    }

    /// <summary>
    /// Configures the <see cref="AppiumOptions"/> with the specified additional options.
    /// </summary>
    /// <param name="additionalOptions">
    /// The additional options to apply to the <see cref="AppiumOptions"/>.
    /// </param>
    public void Configure((string, object)[] additionalOptions)
    {
        this.AdditionalOptions = additionalOptions;
        this.Configure();
    }

    /// <summary>Returns a string that represents the current object.</summary>
    /// <returns>A string that represents the current object.</returns>
    public override string ToString()
    {
        return $"Platform [Android], {base.ToString()}, {this.GetOptionDetails()}";
    }

    private string GetOptionDetails()
    {
        var options = new List<string>();

        if (!string.IsNullOrWhiteSpace(this.AppId))
        {
            options.Add($"App ID [{this.AppId}]");
        }

        if (!string.IsNullOrWhiteSpace(this.AppPath))
        {
            options.Add($"App Path [{this.AppPath}]");
        }

        if (!string.IsNullOrWhiteSpace(this.DeviceId))
        {
            options.Add($"Device ID [{this.DeviceId}]");
        }

        if (!string.IsNullOrWhiteSpace(this.DeviceName))
        {
            options.Add($"Device Name [{this.DeviceName}]");
        }

        if (this.AdditionalOptions != null)
        {
            foreach ((var name, var value) in this.AdditionalOptions)
            {
                options.Add($"{name} [{value}]");
            }
        }

        return string.Join(", ", options);
    }
}