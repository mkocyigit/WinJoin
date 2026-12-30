# WinJoin

**English** | [Türkçe](README.tr.md)

WinJoin links the windows you choose on Windows: move one and the others follow, keeping their distance.

The user interface is currently in Turkish only.

<img src="docs/screenshot.png" width="480" alt="WinJoin main window: two linked windows on the desktop map, and the list of open windows">

## Features

- Link two or more windows, with several groups at the same time
- Arrange windows side by side (*Yan yana*) or stacked (*Alt alta*), or keep their current layout (*Serbest*)
- Set the gap between arranged windows in pixels (0–200)
- Minimize and restore together (optional)
- Click one to bring them all to the front (optional)
- Closed windows leave their group automatically
- Live desktop map showing window positions and links
- System, light and dark themes

Resizing a window does not move the others. If the group is arranged side by side or stacked, it is laid out again with the same gap.

## Usage

1. Select at least two windows in the list.
2. Click **Birleştir** (Link).
3. Move any one of them. To separate them, click **Ayır** (Unlink).

To link windows that run as administrator, start WinJoin as administrator too. Closing WinJoin ends the program and all links; it does not stay in the background.

Settings are stored in `%AppData%\WinJoin\settings.json`. WinJoin makes no network connections.

## Building

Requires Windows 10 or later and the .NET 11 SDK or newer.

```
dotnet run
```

Single-file build that needs no .NET installation on the target computer:

```
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

## Project layout

| Folder | Contents |
|---|---|
| `Forms/` | Main window |
| `Classes/` | Sync engine (`LinkEngine`), group and window classes, settings |
| `Controls/` | Live desktop map (`LayoutMap`) |
| `Modules/` | Win32 calls (`Native`) and the open window list (`WindowCatalog`) |
| `Themes/` | Color palettes and control styles |
| `Assets/` | Application icon |

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md).

## License

Free and open source under the [MIT License](LICENSE).
