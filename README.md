# Hex Picker

A color picker for Windows that lives in the tray. Press a hotkey, hover over anything on the screen to see its hex code, and click to copy it.

![The Hex Picker window](docs/window.png)

## Features

- Global hotkey to pick a color (Ctrl+Alt+C by default), and an optional one to open the window
- Magnifier with the exact color, hex code and RGB values under the cursor
- A name for each color, such as "Navy blue", with a plain description, such as "Dark blue"
- Shades of each color, and ready-to-paste formats: HEX, RGB, HSL, HSB, .NET, Unity and CSS
- 24 favorites and the 24 most recent colors
- Options for the `#`, always on top, and starting with Windows
- Minimizes to the taskbar, and closes to the tray or quits, as you prefer

While picking: click, Enter or Space copies. The arrow keys move one pixel, or ten with Shift. Esc or a right-click cancels.

## Build

You need the [.NET SDK](https://dotnet.microsoft.com/download), version 8 or later.

```
dotnet build -c Release
```

The program is `bin/Release/net48/HexPicker.exe`. It runs on the .NET Framework 4.8 that comes with current versions of Windows 10 and 11, so there is nothing else to install.

Settings are kept in `%APPDATA%\HexPicker\settings.ini`.

## Code

| File | What it does |
| --- | --- |
| `Program.cs` | Start-up, tray icon, hotkeys and the picking flow |
| `PickerOverlay.cs`, `Lens.cs`, `ScreenShot.cs` | The full-screen picker and its magnifier |
| `MainWindow.cs`, `ColorViews.cs`, `SettingsViews.cs` | The main window |
| `SmallWindows.cs` | The "Copied" note and the tray menu |
| `Ui.cs` | Shared colors, icons, animation and buttons |
| `ColorNames.cs` | Names and describes a color |
| `ColorFormats.cs`, `Hotkey.cs`, `Settings.cs`, `Native.cs` | Formats, hotkeys, saved settings and Windows calls |
