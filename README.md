# Leafmark Desktop

A local Windows bookmark organizer for importing, reviewing, organizing, and deduplicating bookmarks.

## Features

- Discover Chrome, Edge, Brave, Chromium, Vivaldi, Opera, and Firefox profiles in their standard locations.
- Import Netscape bookmark HTML, Chromium Bookmarks JSON, and Firefox bookmark JSON exports.
- Search by title, URL, folder, or source. Filter by folder.
- Edit titles and URLs, move multiple bookmarks to a folder, and remove selected entries.
- Review duplicate groups before removing entries. Duplicate matching normalizes HTTP(S) URLs and ignores fragments.
- Export the cleaned library as browser-importable HTML.
- Undo up to 20 changes during the current session.

## Getting started

Install the .NET 10 SDK on Windows, then run from the repository root:

~~~powershell
dotnet run --project LeafmarkDesktop.csproj
~~~

For a standalone executable:

~~~powershell
dotnet publish LeafmarkDesktop.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
~~~

The GitHub Actions workflow also builds ZIPs for Windows x64 and ARM64. Download them from the workflow run's artifacts or from a published GitHub release.

## Workflow

1. Choose **Browser profiles** and select the profiles to copy, or choose **Bookmark files** to import exports.
2. Search or filter the library. Select rows to edit, move, or remove bookmarks.
3. Choose **Find duplicates** and review the checked entries. At least one entry in each group must remain.
4. Choose **Export HTML** to create a cleaned bookmark file.

Browser profile files are opened for reading. Leafmark Desktop never writes changes back to a browser profile. To use the cleaned file in a browser, import it through that browser's bookmark manager. Browsers may merge imported bookmarks with existing ones, so back up your existing bookmarks first.

Firefox reads the profile's SQLite database. If a profile is locked or inaccessible, close Firefox and retry, or import an HTML export. Only HTTP and HTTPS bookmarks are imported. Compressed Firefox `jsonlz4` backups are not supported.

## Local data

The library is stored in `%LOCALAPPDATA%\Leafmark Desktop\library.json`. It stays on the device. Imports append entries, so importing the same profile twice can create duplicates. Export regularly to keep a separate copy. Undo history is kept in memory and resets when the app closes.

## Tests

~~~powershell
dotnet run --project tests/LeafmarkTests.csproj
~~~

The tests cover HTML round trips, URL matching, Chromium JSON, Firefox JSON, and a synthetic Firefox SQLite database on Windows.
