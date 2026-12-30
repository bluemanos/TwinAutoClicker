# TwinAutoClicker

An auto clicker for Windows 10 with two independent profiles, each with its own hotkey. Only one profile runs at a time: starting one stops the other.

![Program window with profiles A and B](docs/screenshots/main-window.png)

## Getting started

Download `TwinAutoClicker.exe` from **Releases**, or from the artifacts of the latest run in **Actions**. There is nothing to install: the program uses .NET Framework 4.8, which is part of Windows 10 since version 1903.

The file is not digitally signed, so SmartScreen may show a warning the first time you run it.

## Usage

**F6** starts and stops profile A, and **F7** does the same for profile B, even when the program window is in the background. While a profile is running, its settings are locked.

| Setting | Meaning |
|---|---|
| Start / stop key | Click the button and press a new key, optionally with Ctrl, Alt or Shift. Esc cancels. |
| Enabled | Clear it to disable the profile. Its key is then free and works normally in other programs. |
| Click interval | Time between clicks. *Random offset* adds a random value within ± the given number of ms. The shortest interval is 1 ms. **All zeros hold the mouse button down** until you press the key again; the random offset and the click type do not apply then. |
| Click position | The current cursor position, or a fixed point that you can choose on the screen with *Pick…*. *Random offset* moves each click by up to ± the given number of pixels on both axes. |
| Click options | The mouse button, and a single or double click. |

Profile A while clicking:

![Profile A is running and its settings are locked](docs/screenshots/running.png)

Profile A holding the button down, because its interval is zero:

![Profile A is holding the mouse button](docs/screenshots/holding.png)

Profile B disabled, which leaves F7 free for other programs:

![Profile B is disabled](docs/screenshots/disabled.png)

Choosing a new key for profile A:

![The button is waiting for a new key](docs/screenshots/choosing-key.png)

The window title shows the version of the program. **About** shows it too, together with the author. Like the settings, the button is locked while a profile is running.

Settings are saved automatically to `%AppData%\TwinAutoClicker\settings.json`. Use `--settings path` to choose a different file.

To click in programs that run as administrator, run TwinAutoClicker as administrator too.

## Building

```
dotnet build TwinAutoClicker.sln -c Release
dotnet test tests/TwinAutoClicker.Tests -c Release
```

The [build.yml](.github/workflows/build.yml) workflow does the same on Windows. It then starts the finished program, presses its hotkeys and checks that the clicks reach a test window. Screenshots from that test are in the `smoke-test` artifact.

## Releasing

Pushing a tag such as `v0.1.0` creates a GitHub Release with the finished `.exe`.
