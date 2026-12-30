<div align="center">

# StretcherUI

[![CI](https://github.com/CellStretcher/stretcher-ui/actions/workflows/ci.yml/badge.svg?event=pull_request)](https://github.com/CellStretcher/stretcher-ui/actions/workflows/ci.yml)
[![.NET 9](https://img.shields.io/badge/.NET-9.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/download/dotnet/9.0)
[![Avalonia](https://img.shields.io/badge/Avalonia-11.3-8B44AC)](https://avaloniaui.net/)
[![Windows](https://img.shields.io/badge/Windows-0078D4?logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9IjAgMCAyNCAyNCIgZmlsbD0iI2ZmZiI%2BPHBhdGggZD0iTTEgMWgxMC41djEwLjVIMXpNMTIuNSAxSDIzdjEwLjVIMTIuNXpNMSAxMi41aDEwLjVWMjNIMXpNMTIuNSAxMi41SDIzVjIzSDEyLjV6Ii8%2BPC9zdmc%2B)](https://github.com/CellStretcher/stretcher-ui/releases)
[![macOS](https://img.shields.io/badge/macOS-000000?logo=apple&logoColor=white)](https://github.com/CellStretcher/stretcher-ui/releases)

Desktop app for controlling a cell stretcher, a device that stretches and contracts a membrane. Move the device by hand, or build protocols that run a stretch sequence automatically.

</div>

## Features

- Guided setup to connect, initialize and align the device
- Manual control with keyboard or game controller
- Saved points to return to positions quickly
- Protocol editor with stretch, wait and loop steps and a preview graph
- Import and export of protocols to share them
- Customizable shortcuts, speed and step size
- Simulation modes for using the app without a device

## Installation

1. Download the latest version from the [releases page](https://github.com/CellStretcher/stretcher-ui/releases):
   - **Windows:** `StretcherUI_windows.zip`
   - **macOS:** `StretcherUI_macos.tar.gz`
2. Extract the archive.
3. Start `StretcherUI`.

## Getting started

1. Connect the stretcher to your computer and start the app.
2. Select the serial port and follow the setup to initialize and align the device.
3. Insert the membrane and set the current position as the 100% reference.
4. Control the device manually, or create a protocol in the **Editor** tab and run it.

> [!WARNING]
> Clear the stretcher arms before initializing the device. Anything left on them can cause permanent damage.

Set **Operating Mode** to `Mock` in the danger zone of the settings to simulate a stretcher.

### Default controls

| Action | Keyboard | Controller |
| --- | --- | --- |
| Move | `W` `A` `S` `D` | D-pad / left stick |
| Stretch | `Q` | `LB` / `LT` |
| Contract | `E` | `RB` / `RT` |
| Stop | `Space` | `B` |
| Save point | `U` | `A` |
| Set 100% reference | `T` | `Y` |
| Go to 100% | `Z` | `X` |
| Pause / resume protocol | `P` | – |
| Cancel protocol after current step | `C` | – |

All shortcuts can be changed in the settings.

## Development

You need the [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0).

```sh
dotnet run --project StretcherUI   # start the app
dotnet test                        # run the tests
```

## Documentation

Usage and technical details are covered in the [documentation](https://stretcher.pndl.net/).

## License

StretcherUI is licensed under the [GNU General Public License v3.0](LICENSE).
