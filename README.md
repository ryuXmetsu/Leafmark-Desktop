# Leafmark Desktop

A local Windows bookmark organizer for importing, reviewing, organizing, and deduplicating bookmarks.

## Features

- Discover Chrome, Edge, Brave, Chromium, Vivaldi, Opera, and Firefox profiles in their standard locations.
- Import Netscape bookmark HTML, Chromium Bookmarks JSON, and Firefox bookmark JSON exports.
- Import Firefox bookmark backup files directly, including compressed `.jsonlz4` backups.
- Search by title, URL, folder, or source. Filter by folder.
- Edit titles and URLs, move multiple bookmarks to a folder, and remove selected entries.
- Generate local descriptions and tags from bookmark titles and URLs, either for selected bookmarks or for the whole library.
- Flatten folder paths so all bookmarks sit in one place while keeping the bookmarks and metadata.
- Review duplicate groups before removing entries. Duplicate matching normalizes HTTP(S) URLs and ignores fragments.
- Export the cleaned library as browser-importable HTML.
- Undo up to 20 changes during the current session.
- Download and install updates from GitHub, with optional automatic installation on startup.
- Switch between light and dark themes; the choice is saved on this device.
- Scale controls for high-DPI displays to keep text fully visible.
- Match native scrollbars and window title bars to the selected theme, and include the Leafmark icon in the installed app.

## Getting started

Install the .NET 10 SDK on Windows, then run from the repository root:

~~~powershell
dotnet run --project LeafmarkDesktop.csproj
~~~

For a standalone executable:

~~~powershell
dotnet publish LeafmarkDesktop.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
~~~

The GitHub Actions workflow builds installers and portable ZIPs for Windows x64 and ARM64. Download them from a published GitHub release or the workflow run's artifacts.

## Windows installer

Download the setup executable matching your processor architecture from [Releases](https://github.com/ryuXmetsu/Leafmark-Desktop/releases). The installer adds a Start menu shortcut and an uninstaller. A desktop shortcut is optional. Installation is per user and leaves the local bookmark library in place when uninstalled.

To build the installer locally, install Inno Setup 6.3 or newer, publish the app as shown above, then run the following command from the repository root.

~~~powershell
./installer/Build-Installer.ps1 -TargetRid win-x64
~~~

Use `win-arm64` for an ARM64 publish. The installer is written to `installer-output`. Release installers are currently unsigned.

## Workflow

1. Choose **Firefox backup file** to open a Firefox `.jsonlz4`, JSON, or HTML backup, or choose **Browser profiles** or **Bookmark files**.
2. Search or filter the library. Select rows to edit, move, or remove bookmarks.
3. Choose **Find duplicates** and review the checked entries. At least one entry in each group must remain.
4. Choose **Auto tags & descriptions** to fill missing metadata. Existing descriptions and tags are kept.
5. Choose **Flatten folders** to remove folder paths from all bookmarks.
6. Choose **Export HTML** to create a cleaned bookmark file.

Automatic descriptions and tags are generated locally from each bookmark's title and URL. They are useful starting points and can be edited in the bookmark editor.

Browser profile files are opened for reading. Leafmark Desktop never writes changes back to a browser profile. To use the cleaned file in a browser, import it through that browser's bookmark manager. Browsers may merge imported bookmarks with existing ones, so back up your existing bookmarks first.

Firefox profile import reads the profile's SQLite database. If a profile is locked or inaccessible, close Firefox and retry, or import a bookmark backup file. Firefox compressed `.jsonlz4` backups and JSON/HTML exports are supported. Only HTTP and HTTPS bookmarks are imported.

## Local data

The library is stored in `%LOCALAPPDATA%\Leafmark Desktop\library.json`. It stays on the device. Imports append entries, so importing the same profile twice can create duplicates. Export regularly to keep a separate copy. Undo history is kept in memory and resets when the app closes.

## Tests

~~~powershell
dotnet run --project tests/LeafmarkTests.csproj
~~~

The tests cover HTML round trips, URL matching, Chromium JSON, Firefox JSON, and a synthetic Firefox SQLite database on Windows.

## Version 2.0

Use **Check dead links** to check the local library. HTTP 404 and 410 responses are marked dead. Timeouts, connection failures and other unexpected responses are marked for review. Select entries in the results dialog to remove them. The local library remains unchanged until you confirm. Link checks contact the saved websites.

Use **Check for updates** to download and launch the matching Windows installer. Enable **Install updates automatically** to check on startup and install available updates without a prompt. Leafmark closes when the installer starts. Automatic updates are off by default.
