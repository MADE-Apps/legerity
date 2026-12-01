// MADE Apps licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Collections.Concurrent;
using Legerity.Android;
using Legerity.Exceptions;
using Legerity.Extensions;
using Legerity.Helpers;
using Legerity.IOS;
using Legerity.Web;
using Legerity.Windows;
using Legerity.Windows.Helpers;
using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Android;
using OpenQA.Selenium.Appium.iOS;
using OpenQA.Selenium.Appium.Windows;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Edge;
using OpenQA.Selenium.Firefox;
using OpenQA.Selenium.Safari;

namespace Legerity;
/// <summary>
/// Defines a manager for the application under test.
/// </summary>
public static class AppManager
{
    private static readonly ConcurrentDictionary<WebDriver, DriverHost> StartedAppsMap = new();
    private static readonly AsyncLocal<WebDriver> CurrentApp = new();
    private static readonly AsyncLocal<AppScope?> CurrentScope = new();

    /// <summary>
    /// Gets the instance of the started Windows application.
    /// </summary>
    /// <remarks>
    /// This instance should not be used in parallelized test runs. Instead, use the instance returned by the <see cref="StartApp"/> method.
    /// </remarks>
    public static WindowsDriver WindowsApp => App as WindowsDriver;

    /// <summary>
    /// Gets the instance of the started Android application.
    /// </summary>
    /// <remarks>
    /// This instance should not be used in parallelized test runs. Instead, use the instance returned by the <see cref="StartApp"/> method.
    /// </remarks>
    public static AndroidDriver AndroidApp => App as AndroidDriver;

    /// <summary>
    /// Gets the instance of the started iOS application.
    /// </summary>
    /// <remarks>
    /// This instance should not be used in parallelized test runs. Instead, use the instance returned by the <see cref="StartApp"/> method.
    /// </remarks>
    public static IOSDriver IOSApp => App as IOSDriver;

    /// <summary>
    /// Gets the instance of the started web application.
    /// </summary>
    /// <remarks>
    /// This instance should not be used in parallelized test runs. Instead, use the instance returned by the <see cref="StartApp"/> method.
    /// </remarks>
    public static WebDriver WebApp => App;

    /// <summary>
    /// Gets or sets the instance of the started application.
    /// <para>
    /// This could be a <see cref="WindowsDriver"/>, <see cref="AndroidDriver"/>, <see cref="IOSDriver"/>, or web driver.
    /// </para>
    /// </summary>
    /// <remarks>
    /// This property is thread-safe and returns the driver for the current test execution context.
    /// </remarks>
    public static WebDriver App
    {
        get => CurrentScope.Value is { } scope ? scope.App : CurrentApp.Value;
        set
        {
            if (CurrentScope.Value is { } scope)
            {
                scope.App = value;
            }
            else
            {
                CurrentApp.Value = value;
            }
        }
    }

    /// <summary>
    /// Creates an isolated ambient driver scope that child async calls can update.
    /// </summary>
    /// <remarks>
    /// Create a separate scope in each outer test flow before crossing its first async boundary.
    /// Disposing the scope restores the previous ambient driver; stop the drivers separately.
    /// </remarks>
    /// <returns>A scope that restores the previous ambient driver when disposed.</returns>
    public static IDisposable BeginAppScope()
    {
        var scope = new AppScope(CurrentScope.Value);
        CurrentScope.Value = scope;
        return scope;
    }

    /// <summary>
    /// Gets the instances of started applications.
    /// </summary>
    public static IReadOnlyCollection<WebDriver> Apps => StartedAppsMap.Keys.ToArray();

    /// <summary>
    /// Starts the application ready for testing.
    /// </summary>
    /// <param name="opts">
    /// The options to configure the driver with.
    /// </param>
    /// <param name="waitUntil">
    /// An optional condition of the driver to wait on until it is met.
    /// </param>
    /// <param name="waitUntilTimeout">
    /// An optional timeout wait on the conditional wait until being true. If not set, the wait will run immediately, and if not valid, will throw an exception.
    /// </param>
    /// <param name="waitUntilRetries">
    /// An optional count of retries after a timeout on the wait until condition before accepting the failure.
    /// </param>
    /// <exception cref="DriverLoadFailedException">
    /// Thrown when the application is null, the session ID is null once initialized, or the driver fails to configure correctly before returning.
    /// </exception>
    /// <exception cref="WebDriverException">Thrown when the wait until condition is not met in the allocated timeout period if provided.</exception>
    /// <returns>The configured and running application driver.</returns>
    /// <exception cref="LegerityException">
    /// Thrown when:
    /// - The Appium server could not be found when running with <see cref="AndroidAppManagerOptions.LaunchAppiumServer"/> or <see cref="IOSAppManagerOptions.LaunchAppiumServer"/> true.
    /// - The Legerity Windows Driver failed to start when running with <see cref="WindowsAppManagerOptions.LaunchDriver"/> true.
    /// </exception>
    public static WebDriver StartApp(
        AppManagerOptions opts,
        Func<IWebDriver, bool> waitUntil = default,
        TimeSpan? waitUntilTimeout = default,
        int waitUntilRetries = 0)
    {
        WebDriver app = null;
        LegerityWindowsDriverHelper.Host? windowsHost = null;
        var usesAppiumHost = false;
        AppiumOptions? appiumOptions = null;

        if (opts is AppiumManagerOptions appiumOpts)
        {
            lock (appiumOpts)
            {
                appiumOpts.Configure();
                appiumOptions = appiumOpts.AppiumOptions;
            }
        }

        try
        {
            switch (opts)
            {
                case WebAppManagerOptions webOpts:
                {
                    app = webOpts.DriverType switch
                    {
                        WebAppDriverType.Chrome => new ChromeDriver(
                            webOpts.DriverUri,
                            webOpts.DriverOptions as ChromeOptions ?? new ChromeOptions()),
                        WebAppDriverType.Firefox => new FirefoxDriver(
                            webOpts.DriverUri,
                            webOpts.DriverOptions as FirefoxOptions ?? new FirefoxOptions()),
                        WebAppDriverType.Safari => new SafariDriver(
                            webOpts.DriverUri,
                            webOpts.DriverOptions as SafariOptions ?? new SafariOptions()),
                        WebAppDriverType.Edge => new EdgeDriver(
                            webOpts.DriverUri,
                            webOpts.DriverOptions as EdgeOptions ?? new EdgeOptions()),
                        _ => null
                    };

                    VerifyAppDriver(app, webOpts);

                    if (webOpts.Maximize)
                    {
                        app.Manage().Window.Maximize();
                    }
                    else
                    {
                        app.Manage().Window.Size = webOpts.DesiredSize;
                    }

                    app.Url = webOpts.Url;
                    break;
                }

                case WindowsAppManagerOptions winOpts:
                {
                    var uri = new Uri(winOpts.DriverUri);
                    if (winOpts.LaunchDriver && !uri.IsLoopback)
                    {
                        throw new ArgumentException("LaunchDriver requires a loopback driver URI.", nameof(opts));
                    }

                    if (uri.IsLoopback)
                    {
                        windowsHost = LegerityWindowsDriverHelper.Acquire(uri.Port, winOpts.LaunchDriver);
                    }

                    app = new WindowsDriver(uri, appiumOptions);

                    VerifyAppDriver(app, winOpts);

                    if (winOpts.Maximize)
                    {
                        app.Manage().Window.Maximize();
                    }

                    break;
                }

                case AndroidAppManagerOptions androidOpts:
                {
                    if (androidOpts.LaunchAppiumServer)
                    {
                        AppiumServerHelper.Run();
                        usesAppiumHost = true;
                    }

                    app = new AndroidDriver(
                        new Uri(androidOpts.DriverUri),
                        appiumOptions);

                    VerifyAppDriver(app, androidOpts);
                    break;
                }

                case IOSAppManagerOptions iosOpts:
                {
                    if (iosOpts.LaunchAppiumServer)
                    {
                        AppiumServerHelper.Run();
                        usesAppiumHost = true;
                    }

                    app = new IOSDriver(new Uri(iosOpts.DriverUri), appiumOptions);

                    VerifyAppDriver(app, iosOpts);
                    break;
                }

                default:
                    VerifyAppDriver(null, opts);
                    break;
            }
        }
        catch (Exception ex)
        {
            if (app != null)
            {
                StartedAppsMap.TryAdd(app, new DriverHost(windowsHost, usesAppiumHost));
                StopApp(app, true);
            }
            else if (windowsHost != null)
            {
                LegerityWindowsDriverHelper.Release(windowsHost, true);
            }

            if (ex is LegerityException)
            {
                throw;
            }

            throw new DriverLoadFailedException(opts, ex);
        }

        StartedAppsMap.TryAdd(app, new DriverHost(windowsHost, usesAppiumHost));
        try
        {
            if (waitUntil != null)
            {
                app.WaitUntil(waitUntil, waitUntilTimeout, waitUntilRetries);
            }
        }
        catch
        {
            StopApp(app, true);
            throw;
        }

        App = app;
        return app;
    }

    /// <summary>
    /// Stops the <see cref="App"/>, with an option to stop the running driver server.
    /// </summary>
    /// <param name="stopServer">
    /// An optional value indicating whether to stop the running driver server. Default, <b>true</b>.
    /// </param>
    public static void StopApp(bool stopServer = true)
    {
        StopApp(App, stopServer);
        App = null;
    }

    /// <summary>
    /// Stops an application driver, with an option to stop the running driver server.
    /// </summary>
    /// <param name="app">
    /// The <see cref="IWebDriver"/> instance to stop running.
    /// </param>
    /// <param name="stopServer">
    /// An optional value indicating whether to stop the running driver server. Default, <b>false</b>.
    /// </param>
    public static void StopApp(WebDriver app, bool stopServer = false)
    {
        if (app == null)
        {
            return;
        }

        if (!StartedAppsMap.TryRemove(app, out var host))
        {
            // Already stopped by another thread; skip.
            return;
        }

        try
        {
            app.Quit();
        }
        catch (Exception)
        {
            // Driver may be in a partially initialized or already-disposed state.
        }

        if (ReferenceEquals(App, app))
        {
            App = null;
        }

        if (host.Windows != null)
        {
            LegerityWindowsDriverHelper.Release(host.Windows, stopServer);
        }

        if (stopServer && host.UsesAppium && !StartedAppsMap.Values.Any(driver => driver.UsesAppium))
        {
            AppiumServerHelper.Stop();
        }
    }

    /// <summary>
    /// Stops all running application drivers.
    /// </summary>
    public static void StopApps()
    {
        foreach (WebDriver driver in StartedAppsMap.Keys)
        {
            StopApp(driver);
        }
    }

    private sealed record DriverHost(LegerityWindowsDriverHelper.Host? Windows, bool UsesAppium);

    private sealed class AppScope(AppScope? previous) : IDisposable
    {
        public WebDriver App { get; set; }

        public void Dispose()
        {
            if (ReferenceEquals(CurrentScope.Value, this))
            {
                CurrentScope.Value = previous;
            }
        }
    }

    /// <exception cref="T:Legerity.Exceptions.DriverLoadFailedException">Thrown when the driver could not be verified.</exception>
    private static void VerifyAppDriver(WebDriver app, AppManagerOptions opts)
    {
        if (app?.SessionId == null)
        {
            throw new DriverLoadFailedException(opts);
        }

        // Set implicit timeout to 2 seconds to make element search to retry every 500 ms for at most three times.
        app.Manage().Timeouts().ImplicitWait = opts.ImplicitWait;
    }
}