# ClipboardTool

A small, always-available system tray clipboard utility for Windows. Two features:

1. **Clipboard history** – every `Ctrl+C` is remembered (with date and time). A hotkey opens a list of recent entries – clicking one puts it back on the clipboard (without re-adding it to the history).
2. **Permanent text** – a string you set once, which gets pasted at the cursor position whenever you press a hotkey, without permanently overwriting your current clipboard contents.

## Requirements

- Windows 10/11 (uses native Win32 APIs: global hotkeys, `AddClipboardFormatListener`).
- To **run** the prebuilt `.exe`: nothing else – the build is self-contained (it bundles the .NET runtime).
- To **build from source**: [.NET SDK 9.0+](https://dotnet.microsoft.com/download).

## Default hotkeys

| Hotkey       | Action                                                     |
|--------------|-------------------------------------------------------------|
| `Ctrl+Alt+H` | Opens the clipboard history popup                            |
| `Ctrl+Alt+P` | Pastes the configured permanent text into the active window  |

Both hotkeys are registered globally (they work regardless of which application is focused) and by default don't conflict with Windows or VSCode. If they happen to collide with something on your system, change the `VkH` / `VkP` constants and IDs in [`TrayApplicationContext.cs`](TrayApplicationContext.cs) (`RegisterHotkeys` method) and rebuild the project.

## Usage

Once started, the app hides in the system tray (icon next to the clock). Right-clicking the icon shows a menu:

- **Clipboard history (Ctrl+Alt+H)** – same as the hotkey.
- **Set permanent text (Ctrl+Alt+P pastes it)** – opens a window where you type the text to remember permanently.
- **Clear history** – clears the saved clipboard history.
- **Exit** – closes the app (unregisters the hotkeys).

Double-clicking the icon also opens the clipboard history.

Inside the clipboard history popup:

- Click an entry (or select it and press `Enter`) to put it back on the clipboard.
- Click the small trash icon on the right of an entry (or select it and press `Delete`) to remove just that one entry.
- Click the **Clear All History** button at the top to remove every entry at once (asks for confirmation).

## Where data is stored

- `%APPDATA%\ClipboardTool\history.json` – clipboard history (last 50 entries max, oldest entries are dropped automatically).
- `%APPDATA%\ClipboardTool\permanent.json` – the configured permanent text.

Both files are plain, human-readable JSON.

## Building and generating the .exe

Clone the repository and, from the project directory, run:

```bash
# build/compile only (no publishing) - output in bin/Debug or bin/Release
dotnet build -c Release

# generate a SINGLE .exe file (self-contained, doesn't require .NET on the target machine)
dotnet publish -c Release
```

The resulting executable will be at:

```
bin/Release/net9.0-windows/win-x64/publish/ClipboardTool.exe
```

Publish settings (`PublishSingleFile`, `SelfContained`, `RuntimeIdentifier=win-x64`, etc.) are already configured in [`ClipboardTool.csproj`](ClipboardTool.csproj), so plain `dotnet publish -c Release` is enough – no extra command-line flags needed.

## Running automatically at Windows startup (optional)

To have the app launch automatically after login, place a shortcut to `ClipboardTool.exe` in the Startup folder:

```powershell
$exePath = "C:\path\to\ClipboardTool.exe"
$startupDir = [Environment]::GetFolderPath("Startup")
$shell = New-Object -ComObject WScript.Shell
$shortcut = $shell.CreateShortcut((Join-Path $startupDir "ClipboardTool.lnk"))
$shortcut.TargetPath = $exePath
$shortcut.WorkingDirectory = Split-Path $exePath
$shortcut.Save()
```

## Project structure

| File                        | Responsibility                                                            |
|-----------------------------|-----------------------------------------------------------------------------|
| `Program.cs`                 | Entry point, single-instance enforcement (mutex)                          |
| `TrayApplicationContext.cs`  | Main logic: tray icon, hotkey handling, clipboard logic                   |
| `MessageWindow.cs`           | Hidden window receiving `WM_HOTKEY` / `WM_CLIPBOARDUPDATE`                 |
| `NativeMethods.cs`           | P/Invoke declarations (user32.dll)                                        |
| `HistoryForm.cs`             | Clipboard history popup list                                              |
| `PermanentTextForm.cs`       | Window for setting the permanent text                                     |
| `Storage.cs`                 | Reads/writes history and permanent text to JSON files                     |
| `ClipboardEntry.cs`          | Model for a single history entry (text + timestamp)                       |
| `IconFactory.cs`             | Generates the tray icon on the fly (no need for a `.ico` file)             |

## Known limitations

- Windows-only (uses Win32 APIs).
- History only records text clipboard content (copying images, files, etc. is not recorded in the history).
- Pasting the permanent text (`Ctrl+Alt+P`) works by temporarily swapping the clipboard and simulating `Ctrl+V` – it may not work in applications running with administrator privileges unless ClipboardTool itself is also run as administrator (a Windows restriction – UIPI).
- Only one instance of the app can run at a time (enforced via a mutex).
