# Aurora Download Manager - WinUI 3

A learning download manager for Windows, built from scratch with **WinUI 3**, the
**Windows App SDK 2.7.2** and **.NET 10**. This is the WinUI 3 version of the app;
the earlier WinForms prototype remains in the git history.

It is a standalone project and uses no third-party code, binaries or assets.

Full status of every implemented, partial and pending feature:
[FEATURES.md](FEATURES.md).

![Main window](docs/images/main-window.png)

![Download details window](docs/images/download-details.png)

## Features

- **Main window:** menu bar on top (Tasks, Downloads, View, Help), icon toolbar,
  category list (All downloads, Downloading, Queued, Paused, Completed, Errors)
  with icons and live counts, download list with status icons, status text and
  progress bars, and a status bar with clipboard state, item count, total speed
  and speed limit. All icons, badges, bars and chrome use one accent colour on
  neutral light or dark surfaces.
- **Smooth list:** rows are view models with change notification. Only changed
  values repaint, so the list does not flicker while a download runs.
- **Downloads:** add URL, batch add (one URL per line), add batch from clipboard,
  start/resume, pause/stop, stop all, start queued, restart, remove, remove all
  completed, open file, open folder, copy URL. Right-click menu and double-click
  details. Remove and Remove Completed open the "Confirm deletion of downloads"
  dialog (Delete / Cancel); Cancel keeps the item. Deleting from the list keeps
  the downloaded file on disk and removes temporary part files.
- **Download list extras:** click a column header to sort (File name, Size,
  Progress, Status, Speed, Time left, Save path, Description, URL); click again
  to reverse. View menu has "Arrange by order of addition" and "Show categories"
  (hide or show the category list). Sort column, sort direction and category
  visibility are saved in `state.xml`.
- **Find:** View > Find... (Ctrl+F) searches the current list by file name, URL,
  save path, status or description. Find next (F3) selects the next match and
  scrolls to it.
- **Export / import list:** Tasks > Export download list... writes a tab-separated
  text file (URL, file name, save folder, status). Tasks > Import download list...
  reads that format or any text file with URLs and adds new downloads as queued,
  skipping URLs already in the list.
- **Download properties and description:** Downloads > "Properties..." and the
  list context menu open "Download Properties". It shows read-only file name,
  URL, save folder, queue, status, file size and dates, and an editable
  description (multiline, up to 1000 characters, with a character counter). The
  description is saved in `state.xml`, appears in the Description column on one
  line, and can be edited from the Details window too.
- **Download progress chart:** the Download information card in the Details
  window has a PROGRESS CHART on the right: downloaded bytes against time, with
  grid lines, size labels, start/end time labels, area fill and a last-point
  marker. A sample is recorded every 0.8 s while a download runs (up to 300
  samples). The chart shows "No progress data yet" before the first samples.
  History stays in memory for the current app session and is cleared on restart
  or remove.
- **Download Complete dialog:** when a download finishes while the app window is
  visible, the "Download Complete" dialog shows the file name, size, save folder
  and the buttons "Open file", "Open folder" and "Close". Several completions
  show one after another. The dialog is not shown in headless `-q` mode. The
  switch is Options > General > "Show the Download Complete dialog when a
  download finishes" (on by default).
- **Details window:** separate window with an accent-colour gradient header, a Download
  information card (progress bar with centred text, URL, folder, size, speed,
  time left, connections, range support, dates, description, progress chart)
  and a Connections card with one row per segment (range, size, downloaded,
  progress, status, part file). Buttons: Start/Resume, Stop, Open File,
  Open Folder, Copy URL, Properties, Close.
- **Dialogs:** Add new download, Add batch download, Speed Limiter, Scheduler,
  Aurora Queues, Enter queue name, Move to queue, Download Properties, Options and
  About, built as WinUI `ContentDialog`s with native folder picker.
- **Scheduler:** Tasks > Scheduler... (or the Scheduler toolbar button) opens the
  Scheduler dialog. You can enable the scheduler, set "Start queued downloads at"
  and/or "Stop downloads at" (24-hour `HH:mm`, local time), choose the days
  (Mon-Sun), choose "All queues" or one named queue, and choose what happens
  when stopping: "Stop all downloads" or "Exit Aurora Download Manager". The queue choice
  applies to both scheduled start and stop. The dialog checks for valid times,
  at least one day and at least one action. The scheduler runs while the app is
  open and triggers each action once in its scheduled minute. If a scheduled
  start or stop passed while the app was closed, the latest missed occurrence
  runs once at the next app start; saving scheduler settings starts counting
  from the save time. Settings are saved in `state.xml`; the status bar shows
  "Scheduler: On" or "Scheduler: Off".
- **Named queues:** Tasks > "Queues..." (or the Queues toolbar button) opens
  "Aurora Queues". It lists the built-in Main queue and custom queues with download
  counts. New queue and Rename open "Enter queue name" (empty, length and
  duplicate checks). Delete queue moves its downloads to the Main queue and
  keeps files. Start queue starts queued downloads in the selected queue; Stop
  queue pauses active and queued downloads in it. Add URL, Add Batch and
  Downloads > "Move to queue..." assign downloads to a queue. The Details window
  shows the queue name.
- **Site logins:** Tasks > "Site Logins..." opens the Site Logins dialog with a
  list of site addresses and user names. Add login... and Edit... open the Site
  login editor (site address, user name, password). The dialog checks the
  http/https address, rejects query strings and fragments, requires a user name,
  and rejects duplicate site addresses. The address is a folder prefix; a
  trailing slash is added when it is missing. For each download, Aurora Download Manager uses
  the login with the longest matching prefix for metadata and all segment
  requests. Delete login removes an entry. Passwords are masked in the editor
  and stored in the local `state.xml` file in plain text.
- **Request settings:** Options > Network has a User-Agent preset (Chrome on
  Windows, Microsoft Edge on Windows, Firefox on Windows) or custom text. An
  empty value uses the default Chrome User-Agent; the text is limited to one
  line and 512 characters. Connect timeout and read timeout are 1-600 seconds
  (defaults 30 s and 60 s). Metadata and segment requests use the saved
  User-Agent and timeouts.
- **Server connection exceptions:** Options > Network takes `host=connections`
  rules, one per line (for example `example.com=2` or `*.example.com=1`),
  1-16 connections, up to 100 lines and 256 characters each. Duplicate hosts
  and bad lines are rejected. A matching download uses the lower of its own
  connection count and the rule, and the Details window shows the effective
  maximum in its Connections row.
- **Download quota:** Options > Download Quota has an on/off box, a limit in MB
  (1-1048576) and a period in hours (1-168). While the quota is on, downloaded
  bytes count toward the current period. When the limit is reached, active
  downloads pause and queued downloads wait. They start again automatically
  when the next period begins. The used bytes and period start are saved in
  `state.xml`; the status bar shows "Quota: Off" or "Quota: used / limit".
- **Program to run after a download:** Options > General > "Run after
  download" takes a full path to a program or script (with a `...` browse
  button). After each completed download, Aurora Download Manager starts the program and
  passes the full path of the finished file as an argument. Missing or
  relative paths are rejected in Options with an error.
- **URL check and resume check:** Downloads > "Check URL" (and the context
  menu) tests the selected address with a `Range: bytes=0-0` request, updates
  file size, range support, file name and a redirect target, and shows a
  message: "URL check OK. File size: N bytes. Range support: yes/no.", "URL
  check OK. The file changed on the server; the download starts again from 0
  when resumed." or "URL check failed: ...". Before a paused or queued download
  resumes, the engine repeats the check: a changed ETag, Last-Modified value or
  size drops the old parts and restarts from 0; a failed check sets `Error`
  with `URL check failed: ...`. Options > General > "Ignore file modification
  time when resuming" (off by default) keeps the old parts when the server file
  changed.
- **Help and tips:** Help > "Help contents" opens the "Aurora Download Manager Help" dialog
  with a topic list (Contents, Tutorials, Scheduler and queues, Download
  details) and a scrollable text pane. Help > "Tutorials" and Help > "Scheduler
  and queues help" open those topics directly. Help > "Tip of the Day..." shows
  one of 12 tips with "Next tip" and "Close"; the next tip index is saved.
  Options > General > "Show the Tip of the Day when the app starts" (off by
  default) shows one tip at startup per day.
- **Download folders:** Options > General has the default download folder, a
  temporary folder for part files (empty keeps `.aurora-temp` in the save folder;
  when set, parts go to `<temporary folder>\AuroraDM\<download id>`), and
  "Remember the last folder used in Add URL as the default folder". With that
  switch on, a successful Add URL saves its folder as the default folder.
- **Options:** appearance (theme and accent colour), default download folder,
  temporary folder, remember last Add URL folder, default connections (1-16),
  start downloads automatically, clipboard monitor, show the Download Complete
  dialog, ignore file modification time when resuming, show the Tip of the Day
  at startup, program to run after a download, network settings (User-Agent
  preset/custom text, connect/read timeouts, server connection exceptions),
  speed limiter in KB/s, download quota, and proxy settings with proxy
  exceptions. The Options dialog is in
  `Dialogs/OptionsDialog.cs` and its content scrolls when the window is short.
- **Proxy:** Options > Proxy has "Use a proxy server", proxy host, port, optional
  user name and password (Basic proxy authentication), "Do not use the proxy for
  local addresses", and a proxy exceptions list (one host or URL pattern per
  line, `*` wildcard, up to 100 lines and 256 characters per line). Host
  patterns match the host name; patterns with `://` or `/` match the full URL.
  Matching requests connect directly and skip the proxy. The host is checked
  when the proxy is on. Settings are saved in `state.xml` and used for metadata
  and download requests. When the proxy is off, requests use the normal system
  default.
- **Appearance:** theme choice (Use Windows setting, Light, Dark) and accent
  colour choice (System accent, Blue, Teal, Green, Purple, Magenta, Orange, Red,
  Slate). The choice is saved in `state.xml`. After OK, the accent is applied to
  WinUI controls (primary buttons, check boxes, toggles, focus, selection bar)
  and to the app chrome, details windows close, and the main page reloads with
  the new theme and accent.
- **Engine (ported from the WinForms app):** HTTP/HTTPS range downloads with up
  to 16 connections, pause and resume from saved byte counts, restart, merge
  parts, global speed limit, queue, XML state persistence.
- **Headless mode:** `-q` hides the window, downloads, and exits when the
  download completes or fails.

## Requirements

- Windows 10 version 1809 (build 17763) or later; Windows 11 recommended.
- **Developer Mode** on (Settings > System > For developers).
- **.NET 10 SDK** (`Microsoft.DotNet.SDK.10`).
- **WinApp CLI 0.9.0** (`Microsoft.WinAppCli`) for `winapp run` and
  `winapp ui`. Visual Studio and a separate Windows SDK are not required.

Install with WinGet:

```powershell
winget install --id Microsoft.DotNet.SDK.10 --exact --source winget
winget install --id Microsoft.WinAppCli --exact --source winget
```

NuGet restore fetches `Microsoft.WindowsAppSDK` 2.7.2 and the build tools into
the project cache.

## Build and run

From the project folder:

```sh
dotnet build
winapp run .
```

- `dotnet build` compiles `AuroraDM.exe` under `bin/Debug/net10.0-windows10.0.26100.0/win-x64/`.
- `winapp run .` builds, registers the debug package identity and launches the app.
- Pass app arguments after `--`:

```sh
winapp run . -- -d "http://127.0.0.1:8790/test.bin" -p "C:\Downloads" -f "test.bin" -q
```

If `winapp` is not on PATH, use
`"C:\Users\<you>\AppData\Local\Programs\WinAppCli\winapp.exe"`.
`dotnet run` also launches the app (requires Developer Mode).

## Command line options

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

Both `-x` and `/x` forms are accepted.

## Data

- State file: `%LOCALAPPDATA%\AuroraDM\data\state.xml` (download list with
  descriptions, queues, queue ids, scheduler queue choice, site logins,
  User-Agent, connect/read timeouts, proxy exceptions and other settings,
  including proxy and site login passwords in plain text, server connection
  exceptions, quota settings with used bytes and period start, the
  post-download program path, temporary folder, remember-folder switch,
  scheduler last-run times, ignore-file-time switch, Tip of the Day switch,
  next tip index and last tip day; each download also stores its ETag and
  Last-Modified values). Progress chart history is not saved in
  `state.xml`. Set the environment
  variable `AURORADM_STATE` to use another file (used for tests).
- Temporary parts: `<save folder>\.aurora-temp\<id>\part_N.bin`. The part folder is
  removed from the file list after completion; the empty `.aurora-temp` folder can
  stay.
- Unfinished downloads pause when the app closes and resume from saved byte
  counts on the next start.

## Project layout

```
App.xaml(.cs)                 app startup, command line, shared engine instance
MainWindow.xaml(.cs)          window, custom title bar, frame host
MainPage.xaml(.cs)            main UI: menu, toolbar, categories, list, status, actions
DetailsWindow.xaml(.cs)       details window host (frame + page)
DetailsPage.xaml(.cs)         details content: header, cards, connections, buttons
Dialogs.cs                    Add URL, Batch, Speed Limiter, Find and About dialogs
Dialogs/DownloadPropertiesDialog.cs  Download Properties dialog (info + description editor)
Dialogs/OptionsDialog.cs      Options dialog (Appearance, General, Network, Speed Limiter, Proxy)
Dialogs/QueueDialogs.cs       Aurora Queues, Enter queue name and Move to queue dialogs
Dialogs/SiteLoginDialogs.cs   Site Logins list and Site login editor dialogs
Dialogs/SchedulerDialog.cs    Scheduler dialog
Dialogs/HelpDialog.cs         Aurora Download Manager Help dialog and Tip of the Day dialog
AppTheme.cs                   accent palette, theme choice, light/dark resources, title bar
ViewModels.cs                 bindable rows/categories, status glyphs, formatting
ProgressChart.cs              progress chart drawing on a Canvas (line, area, labels)
NativeClipboard.cs            Win32 clipboard text helper
Engine/Models.cs              DownloadItem, Segment, DownloadQueue, SiteLogin, AppState
Engine/DownloadEngine.cs      download engine, parts, resume, merge, XML save
Engine/QueueService.cs        queue rules: validation, assignment, start/stop, delete
Engine/SiteLoginService.cs    site login rules: prefix validation and longest-prefix matching
Engine/RequestSettings.cs     User-Agent, timeout and proxy exception rules + bypass proxy wrapper
Engine/DownloadProperties.cs  description rules: normalize, validate, one-line text
Engine/ProgressHistory.cs     in-memory progress samples for the details chart
Engine/QuotaService.cs        download quota: window reset, byte count, pause/resume
Engine/ServerConnectionRules.cs  per-server connection limit rules (host=connections)
Engine/PostDownload.cs        post-download program path rules
Services/SchedulerService.cs  scheduler rules and selected-queue actions
FEATURES.md                   complete completed / partial / pending feature checklist
docs/images/                  screenshots used in this README
```

## UI notes

- Data templates use classic `{Binding ... , Mode=OneWay}` with
  `INotifyPropertyChanged` view models. `x:Bind` is used only for the two
  `ItemsSource` bindings on the page root; this avoids an XAML compiler crash
  seen with `x:Bind` inside data templates on the Window/page content.
- Clipboard calls use `user32.dll` through `NativeClipboard`; the WinRT
  `Clipboard` API caused a fail-fast exit in the packaged app on this machine.
- The details progress bar is a rounded track with a fill whose width is set
  from the percentage in code, with the percentage text centred on top.
- List progress cells are a thin WinUI `ProgressBar` with the percentage under
  it, so the bar never strikes through the text.
- All icons are Segoe Fluent Icons glyphs (`FontIcon`); no image assets are used
  for controls.
- Colours: neutral surfaces, text and borders live in `App.xaml` theme
  dictionaries (`Light`, `Dark`, `HighContrast`). Accent shades are computed in
  `AppTheme.cs` from the one chosen accent. Hard-coded element colours are not
  used in the pages.

## What was checked

- `dotnet build`: 0 warnings, 0 errors.
- `winapp run .` with a seeded test state: main window, details window for a
  paused download, Options dialog and Add URL dialog opened and were captured as
  screenshots (see `docs/images/`).
- Real download: a 16 MB file served by a local HTTP Range test server
  downloaded with 8 connections; speed, progress, time left, categories and
  status bar updated live; details window showed active connections; final file
  SHA-256 matched the source; state became `Completed`; `.aurora-temp\<id>` was
  removed.
- Headless mode: `winapp run . -- -d <url> -p <folder> -f <name> -q` exited with
  code 0, SHA-256 matched the source, and state became `Completed`.

Not checked with UI automation: Batch dialog, About dialog, clipboard monitor,
pause/resume/restart buttons clicked through the UI, live mouse hover and
right-click menus. The engine code for pause/resume/restart was verified in the
WinForms version.

Appearance checks (UI automation): Options dialog in light theme with Blue
accent, switched to Dark + Purple and then Light + Teal through the dialog.
The selected values were saved in `state.xml`; the main page reloaded with the
new accent and theme; an open details window closed on apply; the details window
and its caption bar rendered in Dark + Purple. Light + System accent picked up
the Windows accent colour. The details window, Options dialog and Add URL
dialog were also captured in the updated `docs/images/` screenshots.

List checks (UI automation):

- Sort: Size ascending and descending, then File name; row order and header
  arrow changed, and `SortColumn` / `SortAscending` were saved.
- Show categories: hidden and shown from the View menu; the list filled the
  window when hidden, and `ShowCategories` was saved.
- Arrange by order of addition: restored the original add order.
- Find / Find next: "work" selected `project-assets.zip` by its save path;
  "example.com" selected `movie-sample.mp4`; F3 then selected `report-2026.pdf`.
- Export: saved 5 items through the native Save As dialog; the text file had the
  header and 5 tab-separated rows.
- Import: imported a test file with one plain URL, one tab-separated row with
  name and folder, and one existing URL; result: 2 items added with the right
  name and folder, 1 duplicate skipped (7 items total in `state.xml`).
- Scheduler dialog: enabled the scheduler, set start 23:45, stop 06:30, cleared
  Sunday and selected "Exit Aurora Download Manager"; an invalid time `25:99` showed the error
  and kept the dialog open; saving wrote all fields to `state.xml` and the status
  bar showed "Scheduler: On".
- Scheduled start: a queued 1 MiB local download with start time set to the
  current minute started by itself, completed, and its SHA-256 matched the
  source.
- Scheduled stop: a queued item with stop time set to the current minute became
  `Paused`.
- Scheduled exit: with stop action "Exit Aurora Download Manager" at the current minute, the
  app paused the queued item, closed itself, and `winapp run` returned exit 0.

Proxy checks (UI automation and local test servers):

- Options dialog: seeded proxy values loaded into the fields. Enabling "Use a
  proxy server" with an empty host showed the error and kept the dialog open.
  Saving host `127.0.0.1`, port `9090`, a test user name and password, and
  clearing "Do not use the proxy for local addresses" wrote all fields to
  `state.xml`.
- Local test proxy, no authentication: a 2 MiB download from an unresolvable
  test host (`http://proxy-test.invalid/proxy-test.bin`) completed through the
  proxy. The proxy log showed the metadata request and 4 byte-range segment
  requests; `winapp run` exited with code 0 and SHA-256 matched the source.
- Local test proxy with Basic authentication: the proxy replied with 407, then
  accepted authenticated requests; the download completed, `winapp run` exited
  with code 0 and SHA-256 matched the source.
- Not tested in that proxy pass: HTTPS through a proxy, a real external proxy,
  and automatic proxy detection (not implemented). Proxy exceptions are checked
  below.

Confirm remove checks (UI automation):

- Remove selected: the "Confirm deletion of downloads" dialog appeared with
  Delete and Cancel. Cancel kept the item and its temporary part files. Delete
  removed the item from the list and `state.xml`, and deleted its
  `.aurora-temp\<id>` folder. The item text was gone from the window.
- Remove Completed: the dialog appeared; Delete removed the completed item from
  the list and `state.xml` while the downloaded file stayed on disk.

Named queue checks (UI automation and a slow local HTTP Range server):

- Old state without queues: the app added the built-in Main queue on load; the
  Aurora Queues dialog listed "Main queue [default]" with 2 downloads (1 queued,
  1 completed).
- Aurora Queues dialog: an empty queue name showed "Enter a queue name." and a
  duplicate name (`night` after `Night`) showed "A queue with this name already
  exists." The dialog stayed open on both. New queues Night and Day were saved
  to `state.xml`; Rename changed Night to Night Shift.
- Add URL: the Queue box listed Main queue, Night Shift and Day. A queued item
  added with Night Shift selected was saved with that queue id. The Add batch
  dialog showed the Queue box too.
- Move to queue: Downloads > Move to queue... moved a completed item to Day.
  The item's `QueueId` changed in `state.xml`.
- Start queue / Stop queue: Start queue started the queued 64 MB download in
  Night Shift (`Downloading`), and Stop queue paused it (`Paused`); the status
  line reported the action. The Main queue item was not touched.
- Delete queue: Delete queue removed Day, moved its download to the Main queue
  in `state.xml`, and kept the file on disk.
- Details window: the Download information card showed Queue: Night Shift.
- Scheduler dialog: selecting Night Shift in the Queue box saved
  `ScheduleQueueId` in `state.xml`.
- Scheduled start for one queue: with the start time set to the current minute
  and Night Shift selected, only the Night Shift item started (`Downloading`);
  the Main queue item stayed `Queued`.
- Scheduled stop for one queue: with the stop time set to the current minute
  and Night Shift selected, only the Night Shift queued item became `Paused`;
  the Main queue item stayed `Queued`.
- Also checked: Start queue was disabled for an empty queue.
- Not checked: assigning a queue through Add batch (only the Queue box was
  checked).

Site login checks (UI automation and a local HTTP server with Basic auth):

- Site Logins dialog: initially showed "No site logins yet." and Edit... /
  Delete login were disabled. Tasks > Site Logins... opened the dialog.
- Site login editor: Save with an empty address showed "Enter the site address,
  for example https://example.com/files/." and stayed open. `ftp://` showed
  "Enter an http:// or https:// site address." A valid address with an empty user
  name showed "Enter a user name." Saving `http://127.0.0.1:8793/protected`
  with user `siteuser` and password stored the normalized prefix
  `http://127.0.0.1:8793/protected/` in `state.xml`.
- Duplicate check: an address in different case with a trailing slash
  (`HTTP://127.0.0.1:8793/PROTECTED/`) showed "A login for this site address
  already exists." and stayed open. A login for `http://127.0.0.1:8793/` was
  added as a second entry.
- Edit: the editor opened with the saved address, user and masked password.
  The user name was changed to `rootrenamed` and the new value was saved.
  Delete login removed that entry; the status line showed the deletion and
  `state.xml` kept the other login.
- Authenticated download with the UI-created login: headless `-q` download of
  `http://127.0.0.1:8793/protected/secret.bin` (2 MiB, Range server) completed,
  exited 0, SHA-256 matched the source, and the server saw Basic authentication
  for the metadata request and all 8 range requests.
- Longest-prefix matching: with a wrong host-level login (`/`) and a correct
  login for `/protected/`, the protected download succeeded with the specific
  credentials; the wrong host credentials were not sent. An `/admin/` download
  (only the wrong host-level login matches) failed with
  `(401) Unauthorized`. With no login, `/protected/` also failed with 401.
- Public download: with only a wrong host-level login, `/public/open.bin`
  completed with matching SHA-256 and no credentials were sent (the server did
  not challenge it).
- Not checked: HTTPS sites, Digest/NTLM sites, site logins together with a
  proxy, and cookie-based logins (cookies are not implemented).

Request settings checks (UI automation and local HTTP servers):

- Options dialog: with a seeded state, the Network section showed the default
  Chrome User-Agent, connect timeout 30 and read timeout 60; Proxy exceptions
  showed `old.example.com`.
- User-Agent preset: choosing "Firefox on Windows" changed the User-Agent box to
  `Mozilla/5.0 (Windows NT 10.0; Win64; x64; rv:121.0) Gecko/20100101
  Firefox/121.0`. The text was then changed to `AuroraDM-UI-Agent/1.0`.
- Timeouts and exceptions: set connect timeout 12 and read timeout 34. A
  300-character proxy exception showed "Each proxy exception must be 256
  characters or less." and the dialog stayed open. A valid list with a blank
  line and `127.0.0.1` / `*.example.com` was saved as two lines. `state.xml`
  stored the custom User-Agent, timeouts 12/34 and the two exceptions.
- Saved User-Agent in a download: a headless download with the UI-saved state
  sent `User-Agent: AuroraDM-UI-Agent/1.0` for the metadata request and all
  range requests; the 1 MiB file matched the source SHA-256.
- Connect timeout: a local Range server delayed headers by 2.5 s. With connect
  timeout 1 s the download ended in `Error` with "The operation has timed out.";
  with 10 s it completed and matched the source.
- Read timeout: a local Range server sent headers at once and delayed the body
  by 2.5 s. With read timeout 1 s the download ended in `Error` (transport
  connection timeout); with 10 s it completed and matched the source.
- Proxy exceptions (local forwarding proxy + Range server, "Do not use the
  proxy for local addresses" off): exception `127.0.0.1` downloaded from
  `http://127.0.0.1:8796/file.bin` directly (0 proxy requests), completed and
  matched the source; exception `*.example.test` used the proxy (5 requests),
  completed and matched. For `http://bypass-test.invalid/file.bin`, exception
  `*.invalid` connected directly and failed with "No such host is known"
  (0 proxy requests); nonmatching `*.example.test` used the proxy (5 requests),
  completed and matched.
- Not checked: full URL pattern exceptions (`http://example.com/*`), HTTPS
  through a proxy, a real external proxy, and timeout values near the 600 s
  limit. The Options dialog was checked through the UI automation tree, not
  reviewed visually with a screenshot.

Description and Properties checks (UI automation):

- Description column: a seeded state with descriptions `Old note` and
  `Zulu note` showed the Description column header and both texts in the list.
- Download Properties dialog (Downloads > Properties...): the read-only rows
  showed file name `alpha.bin`, URL, save folder, queue `Main queue`, status
  `Completed`, size `1.0 KB`, and the added/completed dates. The description box
  held `Old note` and the counter showed `8 / 1000 characters`.
- Description validation: a 1001-character value changed the counter to
  `1001 / 1000 characters`. Save showed "The description must be 1000
  characters or less." and the dialog stayed open.
- Multiline save: `  First line\n\nSecond   line  ` was saved as
  `First line\n\nSecond   line` in `state.xml`; the list showed it on one line
  as `First line Second line`.
- Sort by Description: ascending then descending put `zulu.zip` before
  `alpha.bin`, the header showed a down arrow, and `state.xml` saved
  `SortColumn = Description` and `SortAscending = false`.
- Find: searching `Second line` selected `alpha.bin` (its file name, URL, path
  and status do not contain the words), and Details opened for `alpha.bin`.
- Details window: the Download information card showed the Description row with
  `First line Second line`, and the Properties button opened "Download Properties"
  for the same item. Saving `Edited from details` updated the Details row, the
  main list column and `state.xml`.
- Load/save cleanup: a seeded description with outer spaces, 500 `\r\n` line
  breaks and 1504 characters was saved on exit with LF line endings, no outer
  spaces and 1000 characters or less (998 characters).
- Not checked: the right-click context menu "Properties..." item was not clicked
  (the same handler is used by the Downloads menu item). The dialog, Details
  window and Description column were checked through the UI automation tree,
  not reviewed visually with a screenshot.

Progress chart and Download Complete checks (UI automation and a local throttled
HTTP Range server):

- Empty chart: a paused 2 MiB item opened in the Details window showed
  "PROGRESS CHART" and "No progress data yet".
- Live chart: after Resume, while the item was downloading through 4
  connections, the chart area showed size labels (`880.0 KB`, `440.0 KB`, `0`)
  and the `0s` start label; the Details window showed the download running and
  the speed.
- Completed chart: after the 2 MiB download completed, the chart showed labels
  `2.0 MB`, `1.0 MB`, `0`, `0s` and `3s`, and the Details window showed
  `Completed`. The output file was 2,097,152 bytes and all four 512 KiB
  segments matched the server data.
- Download Complete dialog: when the download finished, the main window showed
  the "Download Complete" dialog with the file name `slow.bin`, "The download
  completed successfully. Size: 2.0 MB.", the save folder and the buttons
  "Open file", "Open folder" and "Close". Close dismissed the dialog and the
  app stayed open.
- Options switch: the checkbox "Show the Download Complete dialog when a
  download finishes" was on by default. Turning it off and pressing OK saved
  `ShowCompleteDialog` as `false` in `state.xml`. A second item resumed after
  that completed without any dialog. Turning the checkbox back on saved
  `ShowCompleteDialog` as `true`.
- Headless mode: `winapp run . --no-build -- -d <fast URL> -p <folder> -f
  headless.bin -q` with the dialog switch on exited with code 0, saved the
  262,144-byte file and did not wait on a dialog.
- Not checked: the "Open file" and "Open folder" buttons in the Download
  Complete dialog were not clicked (they call the same helpers as the Downloads
  menu items). Two downloads finishing at the same time were not tested. The
  chart and dialog were checked through the UI automation tree, not reviewed
  visually with a screenshot.

Quota, server connection rule and post-download program checks (UI automation
and a local throttled HTTP Range server):

- Options validation: server exceptions `bad line` showed "Each server
  exception must be host=connections, for example example.com=2.";
  `127.0.0.1=20` showed "Connections must be a number from 1 to 16." The
  antivirus path `C:\Windows\notepad_missing.exe` showed "The program file was
  not found"; `notepad.exe` showed "Enter a full path to the program". The
  dialog stayed open on each error.
- Options save: ` 127.0.0.1 = 2 \n\n*.example.com=1 ` was saved as two lines
  `127.0.0.1=2` and `*.example.com=1`. A `.cmd` script path was saved as the
  post-download program. Turning the quota checkbox on kept 1 MB and 1 hour,
  saved `QuotaEnabled = true` and set `QuotaWindowTicks`. The status bar showed
  `Quota: 0 B / 1.0 MB`.
- Quota pause: a paused 2 MiB item with 4 connections was resumed. Download
  requests paused at 1,064,960 bytes (1.0 MB) with status `Paused`, the item id
  in `QuotaPausedIds`, and the period start unchanged. The status bar showed
  `Quota: 1.0 MB / 1.0 MB`. Clicking Resume again changed the item to `Queued`
  and it did not start while the period was full.
- Quota reset and auto-resume: a seeded state had an expired period start and
  `QuotaUsedBytes = 1048576`, with a 256 KiB item in `QuotaPausedIds`. On the
  next app start the period reset, the item started by itself, completed
  (262,144 bytes), `QuotaPausedIds` became empty and `QuotaUsedBytes` counted
  the new 262,144 bytes.
- Post-download program: when that item completed, the saved `.cmd` script ran
  and its marker file held the full path `...\dl\fast_av.bin`.
- Server connection rules: with rule `127.0.0.1=2`, a 4-connection 2 MiB item
  created 2 segments (ranges 0-1048575 and 1048576-2097151). With rule
  `*.0.0.1=1` it created 1 segment. With non-matching rule `*.example.test=1`
  it created 4 segments.
- Not checked: the `...` browse button for the post-download program, a real
  antivirus program, a quota period that expires by waiting (it was tested by
  seeding an old period start), disabling the quota from Options, the upper
  limits (100 rules / 16 connections), and visual review with a screenshot
  (UI automation tree only).

Temporary folder, remember save folder and scheduler catch-up checks (UI
automation and a local HTTP Range server):

- Options temporary folder: `parts_rel` showed "Enter a full path for the
  temporary folder, or leave it empty."; `C:\Windows\missing_tmp_xyz` showed
  "The temporary folder was not found: ...". A valid existing folder was saved
  as `TempDir` in `state.xml`.
- Custom temporary folder: a 2 MiB download with 2 connections wrote
  `part_0.bin` and `part_1.bin` under `<temp>\AuroraDM\itemQ1\` (409,600 bytes
  each while running) and did not create `dl\.aurora-temp`. On completion the
  2,097,152-byte file was in the save folder and the part folder was removed.
- Default temporary folder: after clearing the temp folder in Options
  (`TempDir` empty), a new download wrote its parts under
  `dl\.aurora-temp\itemD1\` (393,216 bytes each).
- Remember last save folder: with the switch on, Add URL to `dl\saved` changed
  `DefaultSaveDir` to that folder and saved `saved1.bin` there (262,144 bytes).
  With the switch off, Add URL to `dl\other2` saved `saved5.bin` there and left
  `DefaultSaveDir` as `dl\saved`.
- Scheduler start catch-up: seeded an enabled start at the current time minus
  2 minutes, today selected, last start 3 hours earlier and one queued item. On
  app start the queued item started and completed (262,144 bytes), the file was
  saved, and `ScheduleLastStartTicks` became today at that time. A relaunch did
  not trigger it again.
- Scheduler stop catch-up: seeded a stop at the current time minus 2 minutes
  with action Stop and one queued item. On app start the item became `Paused`,
  no file was created and `ScheduleLastStopTicks` was updated. A relaunch did
  not repeat it.
- Scheduler dialog save: pressing OK set both `ScheduleLastStartTicks` and
  `ScheduleLastStopTicks` to the save time (2 seconds before the check).
- Not checked: the `...` folder picker buttons, changing the temporary folder
  while a download is paused and then resuming it, the Exit action on a
  caught-up stop, and visual review with a screenshot (UI automation tree only).

URL check, Help and Tip of the Day checks (UI automation and a local HTTP
server with ETag and Last-Modified headers):

- Changed file, default option: a paused 2 MiB download seeded with ETag `"v1"`
  and 786,432 bytes in two parts resumed against a server that sent ETag `"v2"`
  and a new Last-Modified value. The log showed `/change.bin bytes=0-0`, then
  `bytes=0-1048575` and `bytes=1048576-2097151` (restart from 0). The finished
  file matched the new content from byte 0, `ETag` became `"v2"`, and the part
  folder was removed.
- Changed file, ignore option on: with `IgnoreFileModification` true, the check
  showed `bytes=0-0`, then `bytes=524288-1048575` and
  `bytes=1310720-2097151`. The finished file kept the old part bytes and matched
  the expected mixed pattern from the kept byte counts.
- Unchanged file: a paused download with ETag `"fast1"` matched the server. The
  log showed `bytes=0-0`, then `bytes=131072-262143`; the finished file matched
  the source from byte 0. A seeded paused item whose URL returned 404 changed to
  `Error` with `URL check failed: The remote server returned an error: (404) Not
  Found.`
- Downloads > Check URL: on a queued item with a redirect URL, the dialog showed
  "URL check OK. File size: 262144 bytes. Range support: yes." (the text wraps
  in the dialog). The item URL became `http://127.0.0.1:8798/fast.bin`, the file
  name became `fast.bin`, with size 262,144, range support true and ETag
  `"fast1"`. On a 404 URL the dialog showed "URL check failed: The remote server
  returned an error: (404) Not Found." and the item stayed unchanged. The server
  log showed the three `bytes=0-0` requests.
- Options switches: toggling "Ignore file modification time when resuming" and
  "Show the Tip of the Day when the app starts" in Options and pressing OK
  saved `IgnoreFileModification` and `ShowTipOfDay` as true.
- Tip of the Day: with `ShowTipOfDay` true and an old `LastTipDay`, the app
  opened "Tip of the Day" at startup showing "Tip 1 of 12"; "Next tip" changed
  it to "Tip 2 of 12"; Close saved `LastTipDay` as the current date and
  `TipIndex` as 2. A relaunch on the same day showed no tip dialog. Help > "Tip
  of the Day..." then showed "Tip 3 of 12", "Next tip" showed "Tip 4 of 12", and
  Close saved `TipIndex` as 4.
- Help dialog: Help > "Help contents" opened the "Aurora Download Manager Help" dialog with
  the Contents text; selecting "Tutorials" in the topic list showed the
  TUTORIALS text; Close closed it. Help > "Tutorials" opened the TUTORIALS
  topic directly, and Help > "Scheduler and queues help" opened the SCHEDULER
  AND QUEUES topic; both closed with Close.
- Not checked: the "Download details" help topic selected by click, the tip
  startup across two different days (the date was seeded), and visual review
  with a screenshot (UI automation tree only).

## Installation (end users)

This app is shipped as an MSIX package. You do not need administrator rights
to install or run it.

Option A - Microsoft Store (recommended)
- Install from the Microsoft Store when available. The Store handles updates.

Option B - Sideload the MSIX from a GitHub release
1. Download the `.msix` file from the GitHub Releases page.
2. If Windows blocks it, enable Developer mode: Settings > System > For developers > Developer Mode.
3. Double-click the `.msix` file and click Install.
4. The app appears in the Start menu as "Aurora Download Manager".

Option C - Build from source
- See "Build and run" below. You need the .NET 10 SDK and the WinApp CLI.

The installer is per-user. It does not change system-wide settings and does not
require elevation.

## Administrator privileges

No. Aurora Download Manager runs at normal user level. Installing the MSIX is
per-user and does not need an administrator. The only operations that touch the
system are optional and off by default: "Start with Windows" (writes a
per-user Run registry value) and the Task Scheduler option (creates a task in
your user task folder). Neither requires elevation.

## License

This project is released under the MIT License. See [LICENSE](LICENSE).

## Icon

The app icon is stored in `Assets/AppIcon.ico` and the logo PNGs. If you want a
custom icon, replace those files and rebuild. (Icon generation was not automated
in this repository.)

## Feature checklist and limits

See [FEATURES.md](FEATURES.md) for the detailed completed, partial and pending
feature list (main menu, help files, Options
tabs, dialogs, command line and installer script).

- HTTP and HTTPS only (no FTP download yet; `ftp://` URLs pass the address
  check but the HTTP client cannot download them), no cookies, no automatic
  proxy detection. Proxy exceptions apply only to the manual proxy; they match
  host names or full URLs with `*` wildcards. Proxy and site login passwords
  are stored in plain text in the local `state.xml` file.
- Request settings: the User-Agent is one line, maximum 512 characters (empty
  uses the default Chrome value). Connect and read timeouts are 1 to 600
  seconds.
- Site logins work with HTTP authentication challenges (Basic, Digest or NTLM
  as offered by the server). There is no in-app web form login. The site address
  is a folder prefix and matching is case-insensitive.
- Scheduler runs only while the app is open and only in the scheduled minute;
  its queue choice applies to both start and stop; shutdown/reboot actions and
  background scheduling are pending.
- Queue properties are limited to the name; the built-in Main queue cannot be
  renamed or deleted. Deleting a queue moves its downloads to the Main queue.
- Download descriptions are plain text, up to 1000 characters. The list shows
  the description on one line; line breaks stay in `state.xml`. Descriptions are
  not included in the exported text download list.
- The progress chart keeps up to 300 samples (one every 0.8 s) in memory only.
  It is not saved, so downloads from an earlier session show "No progress data
  yet". Pauses leave a flat span on the line. The Download Complete dialog has
  only the Open file, Open folder and Close actions, and only the complete
  dialog has a show/hide switch.
- The download quota counts bytes downloaded by Aurora Download Manager while the app runs
  with the quota on; bytes downloaded while the quota was off are not added.
  When the limit is reached, active downloads pause, and they resume when the
  next period starts while the app is running. The post-download program runs
  with the file path as its only argument; its exit code and output are not
  checked. Server connection rules do not change the number saved on the
  download; they limit it at start time.
- Part files go to the temporary folder when one is set, or to `.aurora-temp` in
  the save folder. Changing the temporary folder does not move existing parts;
  a paused download resumed after the change starts again from 0. The scheduler
  catches up only the latest missed start or stop, and only when the app starts;
  it still does not run while the app is closed. Remember last save folder
  updates the default folder only after a successful Add URL.
- Resume checks compare ETag, Last-Modified and size with the metadata saved at
  the first request. Changed files restart from 0 unless "Ignore file
  modification time when resuming" is on; when on, old parts are kept even if
  the content changed. Check URL and resume checks do not read the old parts.
  Help is an in-app dialog, not a `.chm` file and not available from outside
  the app. The startup tip shows at most one tip per day.
- Browser integration is limited to the in-app dialog; native browser extensions,
  shell context menu, network drivers and language packs are not included.
- A server without Range support restarts from 0 after pause.
- Packaged app identity: run through `winapp run` or `dotnet run`. For
  distribution you still need to sign and package an MSIX (`winapp package`).
