# Local IDM - Download Manager (Learning Clone)

A small Windows download manager built from scratch with C# WinForms on
.NET Framework 4. It supports multi-connection HTTP/HTTPS downloads, resume,
pause, queues, categories, a download details window with per-connection
progress, options, a speed limiter, and clipboard monitoring.

It is a learning project. It is not connected to Tonec Inc. or Internet
Download Manager (IDM), and it uses no IDM code, binaries, or assets. All
icons and colours are drawn by code.

![Main window](docs/images/main-window.png)

![Download details window](docs/images/download-details.png)

## Features

- **Main window:** menu on top (Tasks, Downloads, View, Help), coloured
  toolbar, category list (All downloads, Downloading, Queued, Paused,
  Completed, Errors) with icons, colours and item counts, and a download list
  with status icons, coloured rows, and coloured progress bars. Columns: file
  name, size, progress, status, speed, time left, save path, URL.
- **Smooth list:** the list and the details table use a custom drawn,
  double-buffered table control (`src/Controls.cs`). It has hover row
  highlight, keyboard selection (arrow keys, Page Up/Down, Home/End), mouse
  wheel and a scroll bar. Rows repaint only when a value changes.
- **Add download:** URL, save folder picker, optional file name, connections
  (1-16), start now checkbox. Batch add (one URL per line) and add batch from
  clipboard.
- **Download engine:** HTTP/HTTPS byte-range downloads with up to 8
  connections by default, automatic fallback to one stream when the server
  has no range support, pause and resume using saved byte counts, restart,
  and a global speed limit in KB/s.
- **Download details window:** double-click a row, or use the Details button,
  the Downloads menu or the right-click menu. It has a blue gradient header,
  an information card, and a Connections card with one row per connection or
  segment (number, byte range, size, downloaded, progress bar, status, part
  file). Buttons: Start/Resume, Stop, Open File, Open Folder, Copy URL, Close.
- **Options dialog:** default download folder, default connections, start
  downloads automatically, clipboard monitor, speed limit.
- **Right-click menu:** Start/Resume, Stop, Restart, Details, Open file, Open
  folder, Copy URL, Remove.
- **Persistence:** the download list and settings are saved in
  `data/state.xml` next to the exe. Unfinished downloads pause on exit and
  resume from the saved byte counts.
- **Headless mode:** `-q` runs without a window and exits when the download
  finishes.

## Requirements

- Windows with .NET Framework 4 (included in Windows 10 and 11)
- The C# compiler that ships with Windows
  (`C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`)
- For the tests: Python 3 (for the local test HTTP server) and Git Bash
  (for the shell commands below)

## Build

```sh
git clone https://github.com/suvayan-m/download-manager.git
cd download-manager
bash build.sh
```

`build.sh` uses the built-in C# 5 compiler and writes `LocalIDM.exe` in the
repo root. From `cmd.exe` the same build is:

```bat
"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" -nologo -target:winexe -out:LocalIDM.exe ^
  -r:System.dll -r:System.Core.dll -r:System.Drawing.dll -r:System.Windows.Forms.dll -r:System.Xml.dll ^
  src\Models.cs src\Icons.cs src\Controls.cs src\DownloadEngine.cs src\Forms.cs src\Program.cs
```

The built `LocalIDM.exe`, the `data/` folder and test output are ignored by
git.

## Run

```sh
./LocalIDM.exe        # open the window
```

Command line options (same shape as the IDM help file):

```
LocalIDM.exe -d URL [-p folder] [-f name] [-n] [-q] [-a] [-h]
LocalIDM.exe -s
```

| Option | Meaning |
| --- | --- |
| `-d URL` | Add this URL. With `-p` and `-f` you set the folder and file name. |
| `-p folder` | Save folder for `-d`. |
| `-f name` | File name for `-d`. |
| `-a` | Add the URL to the list but do not start it. |
| `-n` | Silent mode. The app has no question dialogs. |
| `-q` | Exit when the download from `-d` finishes. The window stays hidden. |
| `-s` | Start all queued downloads on startup. |
| `-h` | Accepted but does nothing. Modem hang-up is not supported. |

Both `-x` and `/x` forms are accepted. In Git Bash, arguments that start with
`/` are changed into paths, so use the `-` form there, or set
`MSYS2_ARG_CONV_EXCL='*'` first.

Example headless download:

```sh
./LocalIDM.exe -n -q -d "http://127.0.0.1:8765/test.bin" -p "C:\\Temp\\dl" -f "test.bin"
```

## Options and data

![Options dialog](docs/images/options.png)

Open **Tasks > Options** or the **Options** toolbar button:

- Default download folder
- Default connections per download (1-16)
- Start downloads automatically when they are added
- Monitor the clipboard for download links
- Speed limiter in KB/s (0 = unlimited)

Files written by the app:

- `data/state.xml` (next to the exe): download list and settings
- `<save folder>\.idm-temp\<id>\part_N.bin`: partial parts while a download
  is active or paused

Both are excluded by `.gitignore`.

## Project layout

```
build.sh                    build script for Git Bash
src/
  Program.cs                entry point, command line options, startup
  Forms.cs                  main window, details window, dialogs, UI drawing helpers
  Controls.cs               GridTable (custom double-buffered table) and IconButton
  DownloadEngine.cs         download engine, parts, resume, merge, XML save
  Models.cs                 DownloadItem, Segment, AppState
  Icons.cs                  all icons drawn by code (no image files)
tests/
  EngineTest.cs             headless engine test
  PauseTest.cs              pause and resume test
  RestartTest.cs            restart test
  UiProbe.cs                off-screen UI layout, refresh and render check
  LayoutProbe.cs            prints control bounds of the main window
  test-range-server.py      local HTTP server with Range support
docs/images/                screenshots used in this README
```

## Tests

The tests are small C# console programs. Compile them from the repo root with
the built-in compiler and run them against the local test server.

Start the test server in one terminal (serve any file, for example 1 MB of
random data):

```sh
mkdir -p /tmp/localidm-test
head -c 1048576 /dev/urandom > /tmp/localidm-test/source.bin
python tests/test-range-server.py 8765 "$(cygpath -w /tmp/localidm-test/source.bin)"
```

In a second Git Bash terminal, from the repo root:

```sh
CSC=/c/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe
TMP=$(cygpath -w "$(cygpath -u "$TEMP")/localidm-test")
mkdir -p "$(cygpath -u "$TEMP")/localidm-test/dl"

# Note: Git Bash turns src/Models.cs into a csc option, so use src\\Models.cs
# (double backslash inside double quotes) when you call csc from Git Bash.

# Pause and resume
$CSC -nologo -target:exe -out:tests/PauseTest.exe -r:System.dll -r:System.Core.dll -r:System.Xml.dll \
  "src\\Models.cs" "src\\Icons.cs" "src\\DownloadEngine.cs" "tests\\PauseTest.cs"
./tests/PauseTest.exe "$TMP\\state-pause.xml" "http://127.0.0.1:8765/test.bin" "$TMP\\dl" "pause-test.bin"
sha256sum "$(cygpath -u "$TEMP")/localidm-test/source.bin" "$(cygpath -u "$TEMP")/localidm-test/dl/pause-test.bin"

# Restart
$CSC -nologo -target:exe -out:tests/RestartTest.exe -r:System.dll -r:System.Core.dll -r:System.Xml.dll \
  "src\\Models.cs" "src\\Icons.cs" "src\\DownloadEngine.cs" "tests\\RestartTest.cs"
./tests/RestartTest.exe "$TMP\\state-restart.xml" "http://127.0.0.1:8765/test.bin" "$TMP\\dl" "restart.bin" "$TMP\\source.bin"

# Headless app download
bash build.sh
./LocalIDM.exe -n -q -d "http://127.0.0.1:8765/test.bin" -p "$TMP\\dl" -f "downloaded.bin"

# UI probe: checks layout and refresh, and renders PNG files
$CSC -nologo -target:exe -out:tests/UiProbe.exe \
  -r:System.dll -r:System.Core.dll -r:System.Xml.dll -r:System.Windows.Forms.dll -r:System.Drawing.dll \
  "src\\Models.cs" "src\\Icons.cs" "src\\Controls.cs" "src\\DownloadEngine.cs" "src\\Forms.cs" "tests\\UiProbe.cs"
./tests/UiProbe.exe "$(cygpath -w "$(cygpath -u "$TEMP")/localidm-uiprobe")"
```

Notes:

- `UiProbe.cs` creates the forms off-screen and renders them with
  `DrawToBitmap`. It does not touch the network and does not need the server.
- Compile the tests with the `CSC` command above; `tests/*.exe` and generated
  PNG files are ignored by git.

## Limits

- HTTP and HTTPS only (no FTP), no cookies or login UI, no proxy settings
- No scheduler, no Site Grabber, no browser integration, no tray icon, no
  kernel drivers, no language packs
- Uses the system trust store for HTTPS; no certificate bypass
- A server without Range support restarts from 0 after pause
- The parent `.idm-temp` folder stays in the save folder after a download

## License and credits

This is a personal learning project. It is not affiliated with, endorsed by,
or connected to Tonec Inc. or Internet Download Manager. "Internet Download
Manager" and "IDM" are trademarks of their owner.
