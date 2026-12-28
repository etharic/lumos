# Lumos 1.0.0 — Release Packaging

Lumos is packaged as a self-contained Windows x64 application. The end user does not need to install .NET separately.

## Build the release

From PowerShell in the source root:

```powershell
powershell -ExecutionPolicy Bypass -File .\packaging\Build-Release.ps1
```

The script runs the full regression suite, publishes `Lumos.exe`, verifies the locked Algorithm V1 hashes, and—when Inno Setup 6 is installed—builds the installer.

Outputs:
- `artifacts\publish\win-x64\Lumos.exe` — self-contained application
- `artifacts\installer\Lumos-Setup-1.0.0-win-x64.exe` — installer, when Inno Setup 6 is available

## Installation behavior

- Per-user installation under `%LOCALAPPDATA%\Programs\Lumos`; no administrator privileges required.
- Startup registration is offered and selected by default.
- Windows startup launches Lumos in the tray with Master OFF.
- Existing `%LOCALAPPDATA%\Lumos` settings are preserved across updates/uninstall.
- The installer removes the obsolete `RedFilter` startup registration.
- Lumos must be exited normally from its tray before installing/updating; the installer deliberately refuses to force-kill it so display restoration is not bypassed.

## Version

Product version: 1.0.0
Publisher: Etharic
