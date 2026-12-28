# Lumos

*by Etharic*

Lumos is a lightweight Windows 11 display comfort and accessibility utility built around the Windows Magnification API fullscreen color effect.

## Locked Algorithm Version 1

The validated color behavior is intentionally frozen:
- Grayscale
- Red Tint with intensity and brightness
- Screen Warmth
- Reduce White Point
- Fixed composition order: Grayscale -> Red Tint or Screen Warmth -> Reduce White Point
- Red Tint and Screen Warmth are mutually exclusive

## Lifecycle rules

- Lumos can start with Windows and remain available in the system tray.
- Application/Windows startup never enables a filter by itself.
- The selected preset or custom filter values are remembered with Master Off.
- Ctrl + Alt + R toggles the remembered configuration even when the settings window is hidden.
- Closing the settings window hides Lumos to the tray.
- Tray Exit restores the captured display state when safe and terminates Lumos.
- An explicitly enabled schedule is the only automatic filter-activation path.

## Storage and migration

Settings are stored under `%LOCALAPPDATA%\Lumos\settings.json`. On first run, Lumos can copy the prior development settings from `%LOCALAPPDATA%\RedFilter\settings.json` when no Lumos settings file exists.

## Build

```powershell
dotnet build RedFilter/RedFilter.csproj -c Release
dotnet test RedFilter.Tests/RedFilter.Tests.csproj -c Release
dotnet publish RedFilter/RedFilter.csproj -c Release
```

The application assembly/executable is named `Lumos` while the source project/folder and internal namespaces remain `RedFilter` in this migration build to minimize regression risk. A source-namespace rename can be performed later without changing runtime behavior.


## Branding

Lumos is by Etharic. The application uses a restrained 2D lantern icon for the executable, window, and system tray.
