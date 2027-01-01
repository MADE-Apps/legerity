---
uid: tools-windows-driver
title: Windows Driver
---

# Windows Driver

`Legerity.WindowsDriver` is a standalone WebDriver server for native Windows desktop automation. It uses [FlaUI](https://github.com/FlaUI/FlaUI) (UIA3) to launch applications, attach to existing windows, and interact with native controls. The self-contained Windows x64 and ARM64 executable does not require the Legerity framework or a separate Appium server.

Use Legerity or Appium's `WindowsDriver` for native controls. Browser-only features such as JavaScript execution and DOM APIs are not supported; for example, Selenium's generic `RemoteWebDriver` uses a browser script for `WebElement.Displayed`, while Appium's Windows client uses the native element endpoint.

## Installation

Once approved in the winget community catalog, install the native x64 or ARM64 driver with:

```powershell
winget install --id MADE-Apps.LegerityWindowsDriver --exact --source winget
```

Open a new terminal after installation so the portable executable is available on your user `PATH`. Legerity discovers `Legerity.WindowsDriver.exe` automatically. Use `winget upgrade --id MADE-Apps.LegerityWindowsDriver --exact --source winget` to update it, or `winget uninstall --id MADE-Apps.LegerityWindowsDriver --exact` to remove it.

### Manual download

Download the latest release from the [GitHub Releases page](https://github.com/MADE-Apps/legerity/releases) for your platform:

| Platform | Download |
|----------|----------|
| Windows x64 | `Legerity.WindowsDriver-{version}-win-x64.zip` |
| Windows ARM64 | `Legerity.WindowsDriver-{version}-win-arm64.zip` |

Extract the zip to a folder (e.g. `C:\tools\Legerity.WindowsDriver`) and add it to your system `PATH`.

> [!NOTE]
> The driver is self-contained and does not require a .NET runtime to be installed. It requires Windows 10 or later.

## Use the standalone driver with Appium .NET

Start the downloaded executable on the Windows machine running the app:

```powershell
Legerity.WindowsDriver.exe --port 4723
```

In your .NET test project, install the [Appium .NET client](https://www.nuget.org/packages/Appium.WebDriver/). The client is a NuGet package, not an Appium server.

```powershell
dotnet add package Appium.WebDriver --version 9.0.0
```

Connect Appium's `WindowsDriver` client directly to `http://localhost:4723`:

```csharp
using System;
using OpenQA.Selenium;
using OpenQA.Selenium.Appium;
using OpenQA.Selenium.Appium.Windows;

var options = new AppiumOptions
{
    PlatformName = "Windows",
    App = "Microsoft.WindowsCalculator_8wekyb3d8bbwe!App",
};

using var driver = new WindowsDriver(new Uri("http://localhost:4723"), options);
var result = driver.FindElement(By.Name("Display is 0"));
```

The server accepts loopback HTTP hosts only and rejects requests carrying an `Origin` header. Use a native WebDriver client rather than browser JavaScript to send commands.

### Options

| Option | Description | Default |
|--------|-------------|---------|
| `--port`, `-p` | The port to listen on. | `4723` |

## Key features

- **W3C WebDriver protocol** for the native Windows commands listed below.
- **No Developer Mode required** on the Windows machine.
- **Built on FlaUI/UIA3** which provides reliable access to the Windows UI Automation tree.
- **Included in the repository** and distributed as a self-contained executable via [GitHub Releases](https://github.com/MADE-Apps/legerity/releases).

## Supported capabilities

### Session management

- Create sessions (launch applications by AUMID or executable path)
- Attach to an exact existing window with `appium:appTopLevelWindow` (a hexadecimal HWND)
- Delete sessions (applications launched by the driver are closed; attached applications are left running)

Deleting the last session does not stop the server. Stop a manually launched server with Ctrl+C. When Legerity owns the server, a stop request waits for the last session to finish, or the owning test process cleans it up on exit.

### Element finding

| Strategy | Description |
|----------|-------------|
| `AutomationId` | The primary identifier for Windows UI elements. |
| `Name` | The element's name/label. |
| `ClassName` | The UI control type (e.g., `Button`, `TextBox`). |
| `XPath` | XPath queries over the UI Automation tree. |
| `TagName` | The localized UI Automation control type. |

### Element interaction

- **Click** - Click/tap elements.
- **SendKeys** - Type text into elements.
- **Clear** - Clear text fields.
- **Text** - Read element text content.
- **Attributes** - Read UI Automation properties (Name, AutomationId, Value.Value, etc.).
- **Password boxes** - Use the reveal button to change the visual display. The driver masks returned text and value attributes even while the reveal button is held.
- **Displayed/Enabled/Selected** - Check element state.
- **Rect** - Get element bounding rectangle.
- **Pointer actions** - Move, press, and release one mouse pointer, including click-and-hold. Touch, pen, and multi-source sequences are not supported.

### Window management

- **Window handle** - Get the current window handle.
- **Switch window** - Switch between application windows.
- **Maximize** - Maximize the window.
- **Close** - Close the current window.
- **Window rect** - Get window position and size.

### Other capabilities

- **Page source** - Get the UI Automation tree as XML.
- **Screenshots** - Capture screenshots of the current window.
- **Timeouts** - Configure implicit wait timeouts.

## Using with Legerity

If you use the Legerity framework, point `WindowsAppManagerOptions` at the running driver:

```csharp
public abstract class BaseTestClass : LegerityTestClass
{
    public BaseTestClass()
        : base(new WindowsAppManagerOptions
        {
            AppId = "Microsoft.WindowsCalculator_8wekyb3d8bbwe!App",
            DriverUri = "http://localhost:4723",
            ImplicitWait = TimeSpan.FromSeconds(5),
        })
    {
    }
}
```

To let Legerity launch the server instead, set `LaunchDriver = true`. When `Legerity.WindowsDriver.exe` is on your `PATH`, Legerity can find it automatically.

## Running in CI

Use an interactive Windows agent with the application under test installed. Download or publish the driver executable and add its directory to `PATH`:

```yaml
# GitHub Actions example
steps:
  - name: Publish Windows Driver
    run: |
      dotnet publish tools/Legerity.WindowsDriver/Legerity.WindowsDriver.csproj -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -o driver
      (Resolve-Path driver).Path >> $env:GITHUB_PATH

  - name: Run tests
    run: dotnet test tests/Legerity.Windows.Tests --configuration Release
```

The full repository Windows and WinUI suites use both [WinUI 2 Gallery](https://apps.microsoft.com/detail/9msvh128x2zt) and [WinUI 3 Gallery](https://apps.microsoft.com/detail/9p3jfpwwdzrc). Install both packages for the account running the tests, then run each suite sequentially on a dedicated, unlocked Windows test VM or desktop; the suites send real keyboard and mouse input. The hosted driver smoke uses a separate WinForms fixture and is not a substitute for these suites.

```powershell
dotnet test tests/Legerity.Windows.Tests --configuration Release --logger 'trx;LogFileName=windows-gallery.trx'
dotnet test tests/Legerity.WinUI.Tests --configuration Release --logger 'trx;LogFileName=winui-gallery.trx'
```

## Best practices

- **Use `LaunchDriver` for automatic lifecycle management.** Set `LaunchDriver = true` on your `WindowsAppManagerOptions` and Legerity will start the driver on `StartApp()` and stop it on `StopApp()`. This is the recommended approach for both local development and CI.
- **Use a fixed port.** The default `4723` is the conventional Appium port. Use a different port if you need to run multiple driver instances.
- **Use `AutomationId` as your primary locator.** It's the most reliable identifier for Windows UI elements and maps directly to the `AutomationProperties.AutomationId` set in XAML.
