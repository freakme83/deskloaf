# DeskLoaf Windows Runtime (`win/`)

Native C# 5 WPF desktop pet runtime for Windows 10 and Windows 11, implementing the `runtime.json` and `behavior.json` contract from `freakme83/deskloaf`. Compiles directly with the built-in .NET Framework 4.x compiler (`csc.exe`) with no external NuGet packages or `.NET SDK` installation required.

## Requirements

- Windows 10 or Windows 11 (`.NET Framework 4.x` / `csc.exe` included with Windows)
- Python 3.10+ and `Pillow` (`pip install -r tools/requirements.txt`) for `tools/package_m31.py` and `tools/validate_runtime.py`

## Quick Start (Yoko Demo)

Build and launch the Yoko demo from the repository root:

```powershell
powershell -ExecutionPolicy Bypass -File .\win\build.ps1
.\win\.build\DeskLoaf.exe
```

Or double-click `run-yoko.bat`.

## Custom Character Builds & CLI Flags

Run an unpacked character without rebuilding:

```powershell
.\win\.build\DeskLoaf.exe --runtime "C:\path\to\runtime.json" --character-id my-cat --display-name "My Cat"
```

Build an isolated per-character executable:

```powershell
powershell -ExecutionPolicy Bypass -File .\win\build.ps1 `
  -RuntimeDir ".\characters\my-cat\runtime" `
  -BehaviorFile ".\characters\my-cat\behavior.json" `
  -CharacterId "my-cat" `
  -OutputDir ".\win\.build-my-cat" `
  -ExeName "MyCat.exe" `
  -IconPath ".\path\to\icon.ico"
```

Supported CLI flags:
- `--runtime <path>` — path to `runtime.json` (defaults to `.\runtime\runtime.json` beside the executable)
- `--character-id <id>` — character profile ID used for preferences, startup entry, and single-instance `Mutex`
- `--display-name <name>` — custom tray icon tooltip text
- `--lang <en|tr>` — override automatic UI language selection (`tr` on Turkish Windows UI culture, `en` otherwise)
- `--validate-character <runtime.json>` — headless load check (`PASS: native character runtime loaded`)
- `--smoke-test` — renders an initial frame cleanly and prints `SMOKE PASS: ...`
- `--enable-startup` — registers the executable under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`

## Implemented Features

- Click-through, transparent, `Topmost` WPF overlay aligned to `SystemParameters.WorkArea` (`WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE`)
- `PerMonitorV2` DPI awareness (`win/app.manifest`) with backing-pixel snapping and `NearestNeighbor` bitmap scaling
- Full `runtime.json` + `behavior.json` state machine parity (capability gating for minimal 3-clip characters up to 17-clip Yoko, plus optional weighted `idle.fidgets` in `seated-idle`)
- Tray menu: Autonomous Mode, Pause / Resume, Hide / Show Pet, Animation switcher, Demo Mode, Activity Level (`Calm` / `Normal` / `Active`), Character Height (`64`–`256 px`), Ground Offset (`-32`..`+32 px`), per-user Start with Windows, Quit
- Preferences persisted per character in `%LocalAppData%\DeskLoaf\<characterId>\preferences.json`

## Tests

```powershell
powershell -ExecutionPolicy Bypass -File .\win\test.ps1
```

## Known Limitations

- The pet runs on the primary monitor `WorkArea` (interactive multi-monitor selection/dragging is not implemented yet).
- On Windows without Administrator rights or Developer Mode enabled, 1 of 10 upstream Python tests (`tools/test_calibrate.py::test_malformed_paths_alpha_and_no_overwrite`) fails with `[WinError 1314]` when calling `Path.symlink_to`.
