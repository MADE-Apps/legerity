# Legerity Windows Driver

A WebDriver server for Windows desktop UI testing with Legerity or Appium's `WindowsDriver`.

## Features

- **W3C WebDriver protocol** - Native Windows commands; no browser DOM or JavaScript execution
- **Windows UI Automation** - Uses UIA3 via FlaUI for reliable element interaction
- **Session management** - Launch and manage Windows application sessions
- **Element finding** - Supports AutomationId, Name, ClassName, XPath, and TagName locator strategies
- **Element interaction** - Click, send keys, get text, get attributes, and more
- **Self-contained** - Single executable, no .NET runtime installation required

## Installation

Once the package is approved in the winget community catalog, install it with:

```powershell
winget install --id MADE-Apps.LegerityWindowsDriver --exact --source winget
```

winget selects the native x64 or ARM64 build and exposes `Legerity.WindowsDriver.exe` on your user `PATH`. Open a new terminal after installation. Upgrade with `winget upgrade --id MADE-Apps.LegerityWindowsDriver --exact --source winget` or uninstall with `winget uninstall --id MADE-Apps.LegerityWindowsDriver --exact`.

### Manual download

Download the latest release from [GitHub Releases](https://github.com/MADE-Apps/legerity/releases) for your platform:

- **win-x64** - 64-bit Intel/AMD Windows
- **win-arm64** - ARM64 Windows (Surface Pro X, etc.)

Extract the zip and add the folder to your system `PATH`. The Legerity test framework will automatically discover `Legerity.WindowsDriver.exe` on the PATH.

### Automatic discovery

`LegerityWindowsDriverHelper` resolves the driver in this order:

1. **Explicit path** - `LegerityWindowsDriverHelper.DriverPath` if set
2. **System PATH** - Searches for `Legerity.WindowsDriver.exe` on PATH
3. **Local build output** - Searches `tools/Legerity.WindowsDriver/bin/` in the repository (for development)

## Usage

```bash
Legerity.WindowsDriver --port 4723
```

The server starts on `http://localhost:4723` by default and accepts standard W3C WebDriver requests.

## Supported Locator Strategies

| Strategy | UIA Property |
|----------|-------------|
| `accessibility id` | AutomationId |
| `name` | Name |
| `class name` | ClassName |
| `xpath` | XPath over UIA tree |
| `tag name` | LocalizedControlType |

## Supported Endpoints

### Session
- `POST /session` - Launch an application or attach by hexadecimal `appTopLevelWindow`
- `DELETE /session/{id}` - Quit session; attached applications are left running

### Element Finding
- `POST /session/{id}/element` - Find element
- `POST /session/{id}/elements` - Find elements
- `POST /session/{id}/element/{eid}/element` - Find child element
- `POST /session/{id}/element/{eid}/elements` - Find child elements

### Element Interaction
- `POST /session/{id}/element/{eid}/click` - Click element
- `POST /session/{id}/element/{eid}/value` - Send keys to element
- `POST /session/{id}/element/{eid}/clear` - Clear element
- `GET /session/{id}/element/{eid}/text` - Get element text
- `GET /session/{id}/element/{eid}/name` - Get element tag name
- `GET /session/{id}/element/{eid}/attribute/{name}` - Get element attribute
- `GET /session/{id}/element/{eid}/property/{name}` - Get element property
- `GET /session/{id}/element/{eid}/displayed` - Is element displayed
- `GET /session/{id}/element/{eid}/enabled` - Is element enabled
- `GET /session/{id}/element/{eid}/selected` - Is element selected
- `GET /session/{id}/element/{eid}/rect` - Get element rect
- `POST /session/{id}/actions` - Move, press, or release a single mouse pointer
- `DELETE /session/{id}/actions` - Release held mouse buttons

### Window
- `GET /session/{id}/window` - Get current window handle
- `GET /session/{id}/window/handles` - Get all window handles
- `POST /session/{id}/window` - Switch to window
- `POST /session/{id}/window/maximize` - Maximize window
- `GET /session/{id}/window/rect` - Get window rect
- `DELETE /session/{id}/window` - Close window

### Other
- `GET /session/{id}/source` - Get page source (UIA tree as XML)
- `POST /session/{id}/timeouts` - Set timeouts
- `GET /session/{id}/screenshot` - Take screenshot
- `GET /session/{id}/element/{eid}/screenshot` - Take element screenshot
- `GET /status` - Server status
