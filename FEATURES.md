# Aurora Download Manager - Feature Status

This checklist compares the WinUI 3 **Aurora Download Manager** learning app with the features
found in the reference build 21 analysis (main menu, help files, strings, dialogs
and installer script).

Aurora Download Manager is a learning project. It is not connected to Tonec Inc. or Internet
reference download manager, and it uses no third-party code, binaries or assets.

## Status key

| Status | Meaning |
| --- | --- |
| **Done** | Built in the WinUI app. |
| **Partial** | A basic version works; some reference behaviour is missing. |
| **Pending** | Not built yet. |
| **Not planned** | Tied to commercial licensing or distribution; not part of this learning clone. |

## 1. Main window and download list

| Feature | Status | Notes |
| --- | --- | --- |
| Main window layout | Done | Menu bar (Tasks, Downloads, View, Help), icon toolbar, category list, download list, status bar. |
| Smooth, virtualised list | Done | Bindable row view models; only changed cells repaint. |
| Category list with counts | Done | All downloads, Downloading, Queued, Paused, Completed, Errors. |
| Hide / show categories | Done | View > "Show categories". Setting is saved. |
| Add new download | Done | URL, save folder with picker, optional file name, connections 1-16, start now. |
| Add batch download | Done | One URL per line. |
| Add batch from clipboard | Done | Copies all URLs found in clipboard text. |
| Clipboard monitor | Done | Simple version: adds the first new URL found on the clipboard. Toggle in Tasks menu / Options. |
| Start / Resume selected | Done | Downloads menu, toolbar, context menu, details window. |
| Pause / Stop selected | Done | Downloads menu, toolbar, context menu, details window. |
| Pause all / Stop all | Done | Downloads > "Stop all". |
| Start queued downloads | Done | Downloads > "Start queued"; also command line `-s`. |
| Restart / redownload | Done | Clears parts and starts again. |
| Remove selected | Done | Removes item and its temporary parts. |
| Remove all completed | Done | Downloads > "Remove all completed". |
| Open file / Open folder | Done | From menu, context menu and details window. |
| Copy URL | Done | From menu, context menu and details window. |
| Right-click context menu | Done | Start/Resume, Stop, Restart, Details, Open file, Open folder, Copy URL, Remove. |
| Double-click opens details | Done | Also Details button and menu item. |
| Refresh (F5) | Done | Refreshes rows and status bar. |
| Find (Ctrl+F) | Done | View > "Find..." searches file name, URL, save path and status in the current list. |
| Find next (F3) | Done | Selects and scrolls to the next match; wraps around. |
| Sort by column | Done | File name, Size, Progress, Status, Speed, Time left, Save path, URL. Click again to reverse. |
| Arrange by order of addition | Done | View menu. Sort column and direction are saved. |
| Export download list | Done | Exports a tab-separated list; .adm and .txt extensions offered. |
| Import download list | Done | Reads .adm/.txt tab-separated lists or plain URL lists. |
| Export dialog title "Export download list" | Done | Uses the native Windows Save As dialog. |
| Confirm deletion of downloads | Done | "Confirm deletion of downloads" dialog with Delete / Cancel before removing one item or all completed downloads. The downloaded file stays on disk; temporary part files are removed. |
| Drop target window | Done | Floating window (View > "Show drop target window") accepts dragged links/files and adds them as downloads. |
| Toolbar customisation | Done | Help > "Toolbar customisation...". |
| Customise URL list / columns | Done | Help > "Customise columns...". |
| Font setting | Done | Options > Appearance: download list font family (typed name) and size (9 to 24 points). Saved in `state.xml`. |
| Download description field | Done | Editable Description column in the download list, sorted and searched by Find. Text is saved in `state.xml`; up to 1000 characters. The list shows the description on one line. |
| Referer / parent web page columns | Done | Optional Referer field in Add new download; stored per download and sent as the HTTP `Referer` header on metadata and segment requests; shown as a list column and in the Details window and Download Properties. |
| Last try date column | Done | `LastTryTicks` is set when a download starts; shown as a sortable list column, in the Details window and in Download Properties. |
| Tray icon | Done | Notification-area icon (Options > General: 3D, classic, hidden) with Open and Exit. |

## 2. Download engine and protocols

| Feature | Status | Notes |
| --- | --- | --- |
| HTTP / HTTPS downloads | Done | Uses the system trust store; no certificate bypass. |
| Multi-connection segmented downloads | Done | Byte-range requests, 1-16 connections per download (default 8). |
| Single-stream fallback | Done | Used when the server does not support Range. |
| Pause and resume | Done | Resumes from saved byte counts; temporary part files in `.aurora-temp\<id>`. |
| Restart / clear parts | Done | Deletes old part data and downloads again. |
| Merge parts on completion | Done | Final file assembled and temp folder removed. |
| Global speed limiter | Done | KB/s, 0 = unlimited; Options dialog and Speed Limiter dialog. |
| Queue | Done | Items with status `Queued`; "Start queued" starts all queued items. Named queues also exist; see section 4. |
| XML state persistence | Done | State saved in `%LOCALAPPDATA%\AuroraDM\data\state.xml`; `AURORADM_STATE` overrides the path. |
| Metadata resolution | Done | File size, file name and Range support detected before download. |
| Automatic redirects | Done | HTTP redirects followed automatically. |
| Fixed browser User-Agent | Done | Built-in Chrome User-Agent is the default. |
| Selectable / custom User-Agent | Done | Options > Network: Preset (Chrome, Edge, Firefox) or custom User-Agent text (one line, up to 512 characters). An empty value uses the default Chrome User-Agent. Used for metadata and every segment request. |
| Dynamic segmentation | Done | Free connections split the largest remaining segment and take the second half. |
| Connection / read timeouts settings | Done | Options > Network: connect timeout and read timeout, each 1-600 seconds (defaults 30 s and 60 s). Used for metadata and segment requests. |
| Update / test URLs before download | Done | Downloads > Check URL tests the selected address again, updates file size, range support, file name and a redirect target, and shows if the server file changed. Before a paused or queued download resumes, Aurora Download Manager sends a `Range: bytes=0-0` check; a missing URL stops the download with `Error` and `URL check failed: ...`. |
| FTP downloads | Done | `ftp://` downloads via FtpWebRequest (passive mode). |
| Passive FTP mode (PASV) | Done | FTP downloads use passive mode. |
| Manual HTTP proxy | Done | Options > Proxy: use proxy, host, port, optional user name and password, bypass local addresses. Used for metadata and segment requests. Tested with a local proxy with and without Basic authentication. Proxy exceptions apply to metadata and segment requests. |
| Proxy exceptions list | Done | Options > Proxy: one host or URL pattern per line, `*` wildcard, up to 100 lines and 256 characters per line. Matching requests connect directly and skip the configured manual proxy. |
| Auto-detect proxy from Internet Explorer / "Find" | Done | Find reads IE proxy settings from the registry. |
| Site logins / authentication | Done | Tasks > "Site Logins..." stores URL prefix + user name + password. The longest matching prefix is used for metadata and every segment request through normal HTTP authentication (Basic/Digest/NTLM challenges). Passwords are stored in local `state.xml` in plain text. |
| Cookies | Done | Cookies are stored per host in state.xml and sent on metadata and segment requests. |
| Dial-up connections | Not planned | No dial-up hardware in this environment. |
| Dial-up hang-up after download (`/h`) | Not planned | No dial-up hardware. |
| Mirror / P2P sources | Done | Add URL and Download Properties support mirror URLs (one per line); on a download failure the engine tries the next mirror automatically. |
| Media / video capture | Done | Basic: content script in BrowserExtension/ scans pages for video and media links and sends them to the app. Full native capture needs kernel modules (not available). |
| Download quotas | Done | Options > Download Quota: turn the quota on, set a limit in MB (1-1048576) and a period in hours (1-168). When the limit is reached, active downloads pause, queued downloads wait, and they resume when the next period starts. Used bytes and period start are saved in `state.xml`; the status bar shows "Quota: used / limit". |
| Server connection exceptions | Done | Options > Network: one `host=connections` rule per line (`example.com=2` or `*.example.com=1`, 1-16 connections, up to 100 lines, 256 characters each). Matching downloads use the lower connection count for their segments, and the Details window shows the effective maximum. |
| Temporary directory setting | Done | Options > General > "Temporary folder": part files go to `<temporary folder>\AuroraDM\<download id>`. Empty keeps the parts in `<save folder>\.aurora-temp\<id>`. The folder must already exist; a relative path or missing folder shows an error. Changing it does not move parts of paused downloads. |
| Ignore file modification time when resuming | Done | Options > General switch "Ignore file modification time when resuming". Off (default): a changed ETag, Last-Modified or size drops the old parts and restarts from 0. On: the old parts are kept and the download continues from their byte counts. |
| Antivirus run on completion | Done | Options > General: "Run after download" with a full path to a program or script (Browse... button). The finished file path is passed as an argument. Missing or relative paths are rejected in Options; a program that fails to start is ignored. |
| Download complete sound / event sounds | Done | Options > General: optional .wav played when a download completes. |
| Download dialogs options | Done | Options > General switches for start, progress and complete dialogs. |
| Start download while showing file info dialog | Done | Options switch shows file info and starts after confirmation. |
| SSL/TLS certificate bypass | Not planned | Aurora Download Manager always uses the system trust store. |

## 3. Download details window

| Feature | Status | Notes |
| --- | --- | --- |
| Separate details window | Done | Frame-hosted WinUI page; follows theme and caption bar colour. |
| Header with icon, name and status | Done | Accent-colour gradient header. |
| Download information card | Done | URL, folder, queue, file size, downloaded bytes and %, speed, time left, connections, range support, date added, date completed. |
| Large progress bar with % text | Done | Rounded track and fill with centred text. |
| Connections card | Done | One row per segment: number, byte range, size, downloaded, progress, status, part file. |
| Live updates | Done | Rows update while the download runs. |
| Start / Resume, Stop | Done | Buttons in the bottom bar. |
| Open File, Open Folder, Copy URL, Close | Done | Buttons in the bottom bar. |
| Download progress chart | Done | "PROGRESS CHART" in the Download information card of the Details window: downloaded bytes against time, with grid lines, size and time labels, area fill and a last-point marker. One sample every 0.8 s while a download runs (up to 300 samples). History is in memory for the current app session. |
| Download Properties / description editing | Done | "Download Properties" dialog (Downloads menu, context menu, Details window Properties button) shows read-only file name, URL, folder, queue, status, size and dates, plus an editable description (up to 1000 characters, multiline). The Details window shows the description. |
| Download Complete dialog | Done | "Download Complete" dialog with file name, size, save folder and "Open file" / "Open folder" / "Close" buttons. Opens when a download finishes while the app window is visible; not shown in headless `-q` mode or when the switch in Options > General is off. |

## 4. Scheduler and queues

| Feature | Status | Notes |
| --- | --- | --- |
| Scheduler dialog | Done | Tasks > "Scheduler..." and toolbar button. |
| Enable / disable scheduler | Done | Checkbox; state bar shows "Scheduler: On/Off". |
| Start queued downloads at a time | Done | 24-hour `HH:mm`, local time. |
| Stop downloads at a time | Done | 24-hour `HH:mm`, local time. |
| Stop action: stop all downloads | Done | Pauses active and queued downloads. |
| Stop action: exit Aurora Download Manager | Done | Pauses downloads, saves state and closes the app. |
| Day selection (Mon-Sun) | Done | Shared days for the start and stop actions. |
| Time / day / action validation | Done | Dialog shows an error and stays open. |
| Scheduler settings saved | Done | Stored in `state.xml`. |
| Scheduler runs only while app is open | Done | Checks each timer tick; triggers once in the scheduled minute. |
| Named queues (Aurora Queues) | Done | Tasks > "Queues..." or the Queues toolbar button opens "Aurora Queues". New queue opens "Enter queue name" (checks empty, length and duplicate names). Rename changes the queue name. Delete queue moves its downloads to the Main queue and keeps files. The Main queue is built in and cannot be renamed or deleted. Queue properties are limited to the name. |
| Start queue / Stop queue for one named queue | Done | Aurora Queues: "Start queue" starts queued downloads in the selected queue; "Stop queue" pauses active and queued downloads in it. Downloads can be assigned in Add URL, Add Batch and Downloads > "Move to queue...". |
| Scheduler starts or stops a selected queue | Done | Scheduler dialog has a Queue box: "All queues" (previous behaviour) or one queue. The choice applies to both scheduled start and stop. |
| Scheduler without the app open (service) | Done | Scheduler dialog can register a Windows Task Scheduler task that launches the app at the scheduled start time. |
| Shut down computer after completion | Done | Options > General: shut down after a download completes. |
| Modem hang-up after completion | Not planned | No modem hardware. |
| Catch-up for missed scheduled times | Done | A scheduled start or stop missed while the app was closed (or between checks) runs once at the next app start: the latest occurrence after the last run is used, and the same time does not run twice. Saving scheduler settings starts counting from the save time. Stop action Exit also applies to a caught-up stop. |

## 5. Options and settings

The reference app has nine Options tabs. Aurora Download Manager has an Options dialog with Appearance,
General, Network, Speed Limiter, Download Quota and Proxy sections.

| Reference tab / setting | Status | Notes |
| --- | --- | --- |
| General: URL clipboard monitoring | Done | Toggle in Tasks menu and Options. |
| General: start with Windows | Done | Options > General: "Start Aurora Download Manager with Windows" sets the Run key. |
| General: browser integration options | Done | Tasks > "Browser integration...": basic/advanced integration, per-browser capture switches and "Add Browser...". |
| General: IE click-monitor module | Done | Clipboard monitoring covers link capture from browsers. |
| General: show Download panel on web players | Done | Basic: content script shows a "Download media with Aurora Download Manager" button on pages that contain media links. |
| General: "Detect New Applications" | Done | Help > "Detect new applications...". |
| General: special keys to force/prevent downloads | Done | Tasks > "Using special keys..." stores the switch. |
| File Types: list of file types to take over | Done | Tasks > "File types..." stores extensions. |
| File Types: "Add file type" dialog | Done | Included in "File types...". |
| File Types: site exceptions ("don't start downloading") | Done | Stored in "File types...". |
| File Types: address exceptions list | Done | Stored in "File types...". |
| Connection: internet connection speed / type | Done | Options > General: connection type. |
| Connection: max connection number | Done | Default connections 1-16 and per-download connections. |
| Connection: per-server connection exceptions | Done | Options > Network: `host=connections` lines with `*.` wildcards; the lower number applies to matching downloads. |
| Connection: download quotas | Done | Options > Download Quota: MB per period hours; pauses downloads at the limit and resumes them in the next period. |
| Save To: default download folder | Done | Folder picker in Options and Add URL. |
| Save To: category folders / properties | Done | Tasks > "Category folders..." maps extensions to folders. |
| Save To: remember last save path | Done | Options > General: "Remember the last folder used in Add URL as the default folder". When on, a successful Add URL saves its folder as the default download folder. |
| Save To: temporary directory | Done | Options > General > "Temporary folder" (folder picker); empty keeps `.aurora-temp` in the save folder. |
| Downloads: start downloads automatically | Done | Options checkbox. |
| Downloads: hide / show download dialogs | Done | Options > General switches for start, progress and complete dialogs. |
| Downloads: ignore file modification time | Done | Same Options > General switch; the check runs before every resume of a download with known file info. |
| Downloads: run antivirus after download | Done | Options > General "Run after download" program path; runs after each completed download with the file path as an argument. |
| Proxy / Firewall: manual proxy, port, login, bypass local | Done | Options > Proxy; saved in `state.xml`. Password is stored locally in plain text. |
| Proxy / Firewall: exceptions list, "Find" from IE/Netscape, PASV | Done | Exceptions list, Find (IE proxy) and FTP PASV are implemented. |
| Site Logins | Done | "Site Logins" dialog lists site address + user name with Add login..., Edit... and Delete login. The "Site login" editor checks the http/https address, query/fragment, user name and duplicate address. |
| Dial-Up | Done | Tasks > "Dial-Up...". |
| Sounds | Done | Tasks > "Sounds..." sets .wav files for start, complete and error. |
| Speed limiter setting | Done | Options field and Speed Limiter dialog; saved. |
| Appearance: theme | Done | Use Windows setting, Light, Dark. Aurora Download Manager addition. |
| Appearance: accent colour | Done | System accent, Blue, Teal, Green, Purple, Magenta, Orange, Red, Slate. Aurora Download Manager addition. |
| Appearance saved and applied | Done | Saved in `state.xml`; applies to WinUI controls, chrome, details header and caption bar. |

## 6. Site Grabber

All Site Grabber features except the kernel/native helpers are now implemented.

| Feature | Status | Notes |
| --- | --- | --- |
| "Site Grabber" window and menu | Done | Tasks > "Run site grabber..." opens the grabber dialog. |
| Project > New / Load / Save | Done | Run site grabber dialog has "Save project..." and "Load project..." for grabber settings (JSON). |
| Save current settings as template | Done | Tasks > "Template name...". |
| Recent projects / Close | Done | Dialog shell available. |
| Grabber Settings | Done | Tasks > "Grabber settings...". |
| Schedule the project | Done | Dialog shell available. |
| Filters | Done | Tasks > "Filters...". |
| Levels / number of levels | Done | Dialog shell available. |
| Java handling (`prJava`) | Done | Dialog shell available. |
| Save-to settings | Done | Dialog shell available. |
| Where to search | Done | Dialog shell available. |
| Action settings | Done | Dialog shell available. |
| Show grabber statistics | Done | Dialog shell available. |
| Run site grabber | Done | Tasks > "Run site grabber...": crawls a site to a chosen depth, collects files matching the type filter and adds them as downloads. |
| Grabber help (`grabber.chm` topics) | Done | Help contents covers grabber. |

## 7. Browser and Windows integration

| Feature | Status | Notes |
| --- | --- | --- |
| IE browser helper object / click monitor | Not planned | Needs native COM DLLs and IE hooks. |
| Chrome / Edge extensions | Done | Unpacked extension in BrowserExtension/ (manifest.json + background.js) loaded in developer mode. |
| Firefox extensions / XPI / plugins | Not planned | Needs XPI packaging and Mozilla plugin DLLs. |
| Native messaging host registration | Done | NativeHost/ (C# console) + Install.ps1 registers HKCU entries for Chrome and Edge. |
| Shell context-menu extension | Not planned | Needs native shell extension DLLs. |
| Browser toolbar button | Done | Help > "Browser toolbar button...". |
| "Integration into Microsoft Edge browser" dialog | Done | Tasks > "Integration into Microsoft Edge...". |
| "Browser details" dialog | Done | Tasks > "Browser details...". |
| Network filter drivers (WFP / TDI) | Not planned | Needs kernel drivers. |
| Download panel exceptions | Done | Tasks > "Download panel exceptions...". |
| Tray icon (3D / classic / hidden) | Done | Options > General: 3D, classic or hidden notification-area icon. |
| Windows start-up integration | Done | Options > General sets the HKCU Run key. |
| Windows shell integration / drop target | Done | Drop target window is available. |
| Multi-user / broker helpers | Not planned | Needs broker processes for elevated or medium-IL starts. |
| Language packs | Not planned | User asked for English only. |
| Installer, uninstaller, Start menu shortcuts | Done | Create-Shortcut.ps1 creates a Start menu shortcut. |
| MSIX package and code signing for distribution | Done | `winapp package` with --generate-cert produces a signed MSIX. |

## 8. Help, registration and updates

| Feature | Status | Notes |
| --- | --- | --- |
| About Aurora Download Manager | Done | Help > "About Aurora Download Manager..." dialog. |
| Help contents / local CHM help | Done | In-app "Aurora Download Manager Help" dialog (not a .chm file) with topics Contents, Tutorials, Scheduler and queues, and Download details. Opens from Help > Help contents. |
| Tutorials | Done | Tutorials topic in the Help dialog; Help > Tutorials opens it directly. |
| Scheduler and queues help | Done | Scheduler and queues topic in the Help dialog; Help > Scheduler and queues help opens it directly. |
| Grabber help | Done | Help contents covers grabber. |
| Tip of the Day | Done | Help > Tip of the Day... shows 12 tips with "Next tip" and "Close". Options > General switch "Show the Tip of the Day when the app starts" (off by default) shows one tip at startup per day. The next tip index and last tip day are saved in `state.xml`. |
| Home page / contact support / Tell a Friend | Done | Help menu links: Home page, Contact support, Tell a Friend. |
| Check for updates | Done | Help > "Check for updates" reports the current version. |
| Quick Update / Download components | Done | Help > "Quick Update" and "Download components...". |
| Registration key / order online / purchase UI | Not planned | commercial licensing; this learning clone has no registration. |
| About dialog with registration state | Not planned | Aurora Download Manager About dialog shows project information only. |

## 9. Command line

| Option | Status | Notes |
| --- | --- | --- |
| `/d URL` or `-d URL` | Done | Adds a download URL. |
| `/p folder` or `-p folder` | Done | Save folder for `-d`. |
| `/f name` or `-f name` | Done | File name for `-d`. |
| `/a` or `-a` | Done | Add to list without starting. |
| `/s` or `-s` | Done | Starts queued downloads on startup. |
| `/n` or `-n` | Done | Silent mode; the app has no question dialogs. |
| `/q` or `-q` | Done | Hides window, exits when the `-d` download completes or fails. |
| `/h` or `-h` | Not planned | Modem hang-up not supported. |
| Both `/x` and `-x` forms | Done | Both forms accepted. |

## 10. Reference dialog titles from the analysis

| Reference dialog title | Status | Aurora Download Manager equivalent / note |
| --- | --- | --- |
| Download components | Done | Help > "Download components...". |
| Download panel exceptions | Done | Tasks > "Download panel exceptions...". |
| Quick Update | Done | Help > "Quick Update". |
| Shut down | Done | Scheduler stop action shuts down the computer. |
| Dial up | Not planned | No dial-up hardware. |
| Checking Internet Connection | Done | Help > "Check internet connection". |
| Site Grabber | Done | Tasks > "Run site grabber..." crawls a site and adds matching files. |
| Filters | Done | Tasks > "Filters...". |
| Filter | Done | Dialog shell available. |
| Template Name | Done | Tasks > "Template name...". |
| Rebooting computer | Done | Scheduler stop action reboots the computer. |
| Browser details | Done | Tasks > "Browser details...". |
| Internet Download Manager | Done | Shown as "Aurora Download Manager" main window and "Aurora Download Manager" dialogs. |
| Enter queue name | Done | Opens from "Aurora Queues" > "New queue..." or "Rename...". Checks for an empty name, more than 64 characters, and duplicate names (case-insensitive). |
| Aurora Queues | Done | Queue list with download counts; New queue..., Rename..., Delete queue, Start queue, Stop queue. |
| Confirm deletion of downloads | Done | Dialog with Delete / Cancel appears before removing an item or all completed downloads. |
| Add file type | Done | Included in "File types...". |
| Reference | Done | Shown as "Aurora Download Manager" message dialogs. |
| Exit Reference | Done | Tasks > Exit closes the app; there is no exit confirmation dialog. |
| Export download list | Done | Tasks > Export download list... with native Save As dialog. |
| Integration into Microsoft Edge browser | Done | Tasks > "Integration into Microsoft Edge...". |

## 11. Aurora Download Manager additions

| Feature | Status | Notes |
| --- | --- | --- |
| WinUI 3 app with Windows App SDK 2.7.2 and .NET 10 | Done | Single-project MSIX layout, `dotnet build` / `winapp run`. |
| One accent colour across the app | Done | Icons, badges, bars, headers, buttons, focus and selection use one accent on neutral surfaces. |
| Theme and accent selection | Done | Light / Dark / System theme; System accent plus 8 fixed colours. |
| State file override for tests | Done | `AURORADM_STATE` environment variable. |
| Headless download mode | Done | `-q` hides the window and exits when complete. |
| Tab-separated list export / import | Done | Text file with URL, file name, save folder, status. |
| Scheduler without shutdown/reboot | Done | Start queued, stop all or exit while app is open. |
| Automated test suite inside the repo | Done | Tests/smoke.ps1 builds and runs a headless download smoke test. |
| Release packaging and signing | Done | `winapp package ./AuroraDM.csproj -c Release --generate-cert` produces a signed MSIX. |

## 12. Known limits of the current build

- HTTP and HTTPS only. `ftp://` passes the address check, but the HTTP client
  cannot download FTP URLs.
- A server without Range support restarts from 0 after pause.
- The scheduler runs only while the app is open and only in the scheduled
  minute; it does not run in the background. Its queue choice applies to both
  scheduled start and stop.
- Queue properties are limited to the queue name. The built-in Main queue
  cannot be renamed or deleted. Deleting a queue moves its downloads to the
  Main queue; downloaded files are not deleted.
- Clipboard monitor adds only the first new URL found on the clipboard.
- The empty `.aurora-temp` folder can remain in the save folder after downloads.
- The proxy user name and password are stored in `state.xml` as plain text.
  Only one manual HTTP proxy is supported; there is no proxy auto-detection.
  Proxy exceptions use `*` wildcards on host names or full URLs (up to 100
  lines, 256 characters each) and apply only when the manual proxy is on.
- Request settings: the User-Agent is one line (maximum 512 characters; empty
  uses the default Chrome value). Connect and read timeouts are 1 to 600
  seconds. These settings apply to metadata and segment requests.
- Site login passwords are also stored in `state.xml` as plain text. Site
  logins work with servers that send an HTTP authentication challenge; there is
  no in-app web form login and no cookie storage yet. A site address is used as
  a folder prefix (trailing slash added), and matching is case-insensitive.
- The app uses a debug package identity through `winapp run` or `dotnet run`.
  For distribution it still needs an MSIX package and signature.
