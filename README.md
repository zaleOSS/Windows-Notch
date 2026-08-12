# Windows-Notch

Displays a macOS-style black notch at the top center of the Windows screen. Purely decorative, no functionality.

## Features

- **Stealth Running** — Does not appear in the taskbar or Alt+Tab switch list, does not steal focus
- **System Tray** — Tray icon in the bottom-right corner, right-click to exit

## Notch Dimensions

| Parameter | Value |
|-----------|-------|
| Body Width | 234px |
| Total Width | 254px |
| Height | 32px |

## Download & Usage

Go to the `https://github.com/zaleOSS/Windows-Notch/releases` page to download the latest version.

### Option 1: Direct Run (Recommended)

Download `Notch.exe` and double-click to run. The single file includes the .NET runtime, no additional environment installation required.

### Option 2: Source Code + exe

Download `Windows-Notch-v1.0.0.zip`, which contains the complete source code and a compiled `Notch.exe`.

## Build from Source

### Requirements

- `https://dotnet.microsoft.com/download/dotnet/8.0` or later
- Windows 10 / 11

### Compile

```bash
git clone `https://github.com/zaleOSS/Windows-Notch.git`
cd Windows-Notch
dotnet build -c Release
```

Output path: `bin\Release\net8.0-windows\Notch.exe`

### Publish Single File

```bash
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o publish
```

Output path: `publish\Notch.exe`

## Set as Startup

You can achieve auto-start on boot via Windows Task Scheduler:

```powershell
schtasks /create /tn "Windows-Notch" /tr "path\Notch.exe" /sc onlogon /rl highest /f
```

## Technical Implementation

| Feature | Implementation |
|---------|---------------|
| Notch Shape | WPF Path + ArcTo arc commands, a single continuous closed path |
| Window Transparency | `AllowsTransparency=True` + `Background=Transparent` |
| Click-through | `WS_EX_TRANSPARENT` extended style |
| No Alt+Tab | `WS_EX_TOOLWINDOW` extended style |
| No Focus Stealing | `WS_EX_NOACTIVATE` extended style |
| Always on Top | `SetWindowPos(HWND_TOPMOST)` + 16ms timer continuous refresh |
| Z-Order Lock | Intercept `WM_WINDOWPOSCHANGING`, force `hwndInsertAfter = HWND_TOPMOST` |
| Position Lock | `LocationChanged` event + timer dual protection, auto-correct on deviation |

## Project Structure

```
Windows-Notch/
├── App.xaml          # WPF application entry
├── App.xaml.cs       # Application code
├── MainWindow.xaml   # Notch window XAML (Path shape definition)
├── MainWindow.xaml.cs # Window logic (topmost/click-through/tray)
├── Notch.csproj      # Project configuration
└── app.manifest      # Application manifest
```

## License

MIT License

