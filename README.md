# Time Zone Converter

A tiny Windows app that turns times like **"11am PT"** into **your** local time — no googling.

<p>
  <img src="docs/screenshot-dark.png" width="400" alt="Dark mode">
  <img src="docs/screenshot-light.png" width="400" alt="Light mode">
</p>

Type or paste text such as:

| You type | It understands |
|---|---|
| `11am PT` | 11:00 today, Pacific Time |
| `3:30 pm EST tomorrow` | tomorrow 15:30, US Eastern |
| `Dec 20 14:00 CET` | 20 December, Central European Time |
| `9:00 UTC+5:30` | a raw UTC offset |
| `Fri 6pm London` | this Friday, London time |
| `2026-12-20T14:00Z` | ISO 8601 timestamps |
| `12/11 9am ET` | month/day for US zones, day/month elsewhere (it tells you which) |

It shows the result in your timezone, the date (with "next day" / "previous day"), how long from now, and exactly how it read your input.

## Features

- **Finds your timezone automatically** from Windows, and follows it if you travel or change it.
- **Or set it manually** from the drop-down; click **Auto-detect** to go back.
- Handles daylight saving correctly for the date you enter, and warns if you write e.g. `PDT` in winter.
- Knows common abbreviations (PT, ET, CT, MT, CET, BST, IST, JST, AEST, …), zone names ("pacific", "eastern time") and 70+ cities.
- If no timezone is written, it uses one you choose (UTC by default).
- **Reads the clipboard on start**: copy "11am PT", open the app, the answer is already there (can be turned off).
- Windows 11 Fluent-style design with **dark mode (default)** and light mode; switch with the sun/moon button.
- Day/night icons next to each time, a "+1 day" badge when the date changes, and clickable examples.
- Copy the result (`Ctrl+Shift+C`), always-on-top mode, `Esc` to close.
- One small `.exe`, no install required, no internet, no telemetry. Settings live in `%APPDATA%\TimeZoneConverter\settings.ini`.

## Install

1. Download `TimeZoneConverter.exe` from the [Releases](../../releases) page.
2. Run it. That's it.

To get a Start Menu entry, put `install.ps1` next to the exe and run:

```powershell
powershell -ExecutionPolicy Bypass -File install.ps1
```

Add `-Desktop` for a desktop shortcut too, or `-Uninstall` to remove it. Then right-click the Start Menu entry → **Pin to taskbar**.

> Windows SmartScreen may warn about an unsigned app the first time. Click **More info → Run anyway**.

## Build from source

Needs only Windows 10/11 — it compiles with the C# compiler that ships with the .NET Framework 4.x already on every Windows PC.

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1 -Test
```

The exe lands in `dist\`. `-Test` also runs the parser tests in `tests\ParserTests.cs`.

## Project layout

```
src/TimeParser.cs   text -> date/time/zone parsing and conversion
src/MainWindow.cs   the window (WPF)
src/MainView.xaml   window layout
src/Theme.xaml      Fluent-style control styles
src/Theme.cs        dark/light color palettes, dark title bar
src/Settings.cs     settings file
assets/make-icon.ps1  draws the app icon
tests/ParserTests.cs
build.ps1, install.ps1
```

## License

MIT — see [LICENSE](LICENSE).
