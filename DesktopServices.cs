using System.Diagnostics;
using System.Text.Json;
using System.Runtime.InteropServices;

namespace LeafmarkDesktop;

internal static class DesktopUpdater
{
    const string Repository = "ryuXmetsu/Leafmark-Desktop";
    static readonly HttpClient Client = CreateClient();
    static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromMinutes(15) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("LeafmarkDesktop/2.0");
        return client;
    }
    internal sealed record Release(Version Version, string Page, string Installer, string FileName, string? Digest);
    public static async Task<Release?> LatestAsync()
    {
        using var response = await Client.GetAsync($"https://api.github.com/repos/{Repository}/releases/latest");
        response.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = doc.RootElement;
        if (!Version.TryParse(root.GetProperty("tag_name").GetString()?.TrimStart('v', 'V'), out var version))
            throw new InvalidDataException("The release version could not be read.");
        var arch = RuntimeInformation.OSArchitecture switch
        {
            Architecture.Arm64 => "win-arm64",
            Architecture.X64 => "win-x64",
            _ => throw new PlatformNotSupportedException("This Windows architecture is unsupported.")
        };
        string suffix = $"-{arch}-setup.exe";
        foreach (var asset in root.GetProperty("assets").EnumerateArray())
        {
            string name = asset.GetProperty("name").GetString() ?? "";
            if (!name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) || Path.GetFileName(name) != name) continue;
            string url = asset.GetProperty("browser_download_url").GetString() ?? "";
            var expected = $"https://github.com/{Repository}/releases/download/";
            if (!url.StartsWith(expected, StringComparison.OrdinalIgnoreCase)) continue;
            string? digest = asset.TryGetProperty("digest", out var hash) ? hash.GetString() : null;
            return new Release(version, root.GetProperty("html_url").GetString() ?? "", url, name, digest);
        }
        throw new InvalidDataException("The release does not contain a matching Windows installer yet.");
    }
    public static async Task DownloadAndInstallAsync(Release release, IProgress<int> progress)
    {
        string directory = Path.Combine(Path.GetTempPath(), "LeafmarkDesktop", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        string file = Path.Combine(directory, release.FileName);
        try
        {
            using var response = await Client.GetAsync(release.Installer, HttpCompletionOption.ResponseHeadersRead);
            response.EnsureSuccessStatusCode();
            long length = response.Content.Headers.ContentLength ?? 0;
            using (var source = await response.Content.ReadAsStreamAsync())
            using (var target = File.Create(file))
            {
                var buffer = new byte[81920];
                long total = 0;
                int count;
                while ((count = await source.ReadAsync(buffer)) > 0)
                {
                    await target.WriteAsync(buffer.AsMemory(0, count));
                    total += count;
                    if (length > 0) progress.Report((int)(100 * total / length));
                }
            }
            if (release.Digest?.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) == true)
            {
                using var stream = File.OpenRead(file);
                using var sha = System.Security.Cryptography.SHA256.Create();
                string actual = Convert.ToHexString(sha.ComputeHash(stream));
                if (!actual.Equals(release.Digest[7..], StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("The downloaded installer did not match the release checksum.");
            }
            Process.Start(new ProcessStartInfo(file, "/SILENT /CLOSEAPPLICATIONS /NORESTART /RESTARTLEAFMARK=1") { UseShellExecute = true });
        }
        catch
        {
            try { Directory.Delete(directory, true); } catch { }
            throw;
        }
    }
}

internal sealed record LinkResult(Bookmark Bookmark, string Status, string Detail);
internal static class BookmarkLinkChecker
{
    static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(15) };
    public static async Task<List<LinkResult>> CheckAsync(IEnumerable<Bookmark> bookmarks,
        IProgress<int> progress, CancellationToken cancellation)
    {
        var items = bookmarks.ToList();
        var results = new System.Collections.Concurrent.ConcurrentBag<LinkResult>();
        int finished = 0;
        using var gate = new SemaphoreSlim(4);
        await Task.WhenAll(items.Select(async item =>
        {
            await gate.WaitAsync(cancellation);
            try
            {
                if (!BookmarkRules.IsWebUrl(item.Url)) { results.Add(new(item, "Skipped", "Not an HTTP or HTTPS link")); return; }
                using var request = new HttpRequestMessage(HttpMethod.Head, item.Url);
                using var response = await Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellation);
                int code = (int)response.StatusCode;
                if (code == 405 || code == 501)
                {
                    using var fallback = new HttpRequestMessage(HttpMethod.Get, item.Url);
                    using var get = await Client.SendAsync(fallback, HttpCompletionOption.ResponseHeadersRead, cancellation);
                    code = (int)get.StatusCode;
                }
                string status = code == 404 || code == 410 ? "Dead" : code >= 200 && code < 400 ? "Working" : "Review";
                results.Add(new(item, status, $"HTTP {code}"));
            }
            catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
            { results.Add(new(item, "Review", "Timed out")); }
            catch (HttpRequestException)
            { results.Add(new(item, "Review", "Connection failed")); }
            finally { gate.Release(); progress.Report(Interlocked.Increment(ref finished)); }
        }));
        return results.OrderBy(x => x.Status == "Dead" ? 0 : x.Status == "Review" ? 1 : 2)
            .ThenBy(x => x.Bookmark.Title).ToList();
    }
}

internal static class UpdatePreferences
{
    static string FilePath => Path.Combine(LibraryStore.DirectoryPath, "updates.json");
    public static bool Automatic
    {
        get
        {
            try { return File.Exists(FilePath) && File.ReadAllText(FilePath).Trim() == "true"; }
            catch { return false; }
        }
    }
    public static void Save(bool enabled)
    {
        Directory.CreateDirectory(LibraryStore.DirectoryPath);
        File.WriteAllText(FilePath, enabled ? "true" : "false");
    }
}
