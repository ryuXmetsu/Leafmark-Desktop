using System.Text.Json;
using System.Text.RegularExpressions;

namespace LeafmarkDesktop;

public sealed class Bookmark
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Title { get; set; } = "";
    public string Url { get; set; } = "";
    public string Folder { get; set; } = "";
    public string Source { get; set; } = "";
    public string Description { get; set; } = "";
    public List<string> Tags { get; set; } = new();
    public string TagsText => string.Join(", ", Tags);
    public DateTimeOffset? Added { get; set; }
}

public static class LibraryStore
{
    public static string DirectoryPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Leafmark Desktop");
    public static string FilePath => Path.Combine(DirectoryPath, "library.json");
    static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    public static List<Bookmark> Load()
    {
        if (!File.Exists(FilePath)) return new();
        return JsonSerializer.Deserialize<List<Bookmark>>(File.ReadAllText(FilePath), Options)
            ?? throw new InvalidDataException("The library file is empty.");
    }
    public static void Save(List<Bookmark> items)
    {
        Directory.CreateDirectory(DirectoryPath);
        var temp = FilePath + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(items, Options));
        File.Move(temp, FilePath, true);
    }
}

public static class AppSettings
{
    static string FilePath => Path.Combine(LibraryStore.DirectoryPath, "settings.json");
    public static bool LoadDarkMode()
    {
        try
        {
            if (!File.Exists(FilePath)) return false;
            using var document = JsonDocument.Parse(File.ReadAllText(FilePath));
            return document.RootElement.TryGetProperty("darkMode", out var value) && value.ValueKind == JsonValueKind.True;
        }
        catch { return false; }
    }
    public static void SaveDarkMode(bool enabled)
    {
        Directory.CreateDirectory(LibraryStore.DirectoryPath);
        var temporaryPath = FilePath + ".tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(new { darkMode = enabled }));
        File.Move(temporaryPath, FilePath, true);
    }
}

public static class BookmarkRules
{
    public static bool IsWebUrl(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
        (uri.Scheme == "http" || uri.Scheme == "https");

    public static string DuplicateKey(string value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)) return value.Trim();
        if (uri.Scheme != "http" && uri.Scheme != "https") return value.Trim();
        var builder = new UriBuilder(uri) { Fragment = "" };
        return builder.Uri.AbsoluteUri;
    }
    public static List<List<Bookmark>> Duplicates(IEnumerable<Bookmark> items) =>
        items.GroupBy(x => DuplicateKey(x.Url), StringComparer.Ordinal)
            .Where(g => g.Count() > 1).Select(g => g.ToList()).ToList();
}

public static class BookmarkEnrichment
{
    static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "about", "after", "again", "also", "and", "are", "back", "best", "can", "com",
        "for", "from", "get", "guide", "how", "http", "https", "into", "just", "more",
        "new", "not", "org", "our", "out", "page", "read", "site", "the", "this", "use",
        "using", "with", "www", "your"
    };

    public static (string Description, List<string> Tags) Suggest(Bookmark bookmark)
    {
        var uri = new Uri(bookmark.Url);
        string host = uri.Host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? uri.Host[4..] : uri.Host;
        string title = string.IsNullOrWhiteSpace(bookmark.Title) ? host : bookmark.Title.Trim();
        var titleTerms = Regex.Matches(title.ToLowerInvariant(), @"[p{L}p{N}]{3,}")
            .Select(m => m.Value)
            .Where(word => !StopWords.Contains(word) && !word.StartsWith("http", StringComparison.Ordinal))
            .Distinct(StringComparer.OrdinalIgnoreCase);
        string hostLabel = host.Split('.')[0].Replace('-', ' ').Replace('_', ' ');
        var tags = titleTerms.Take(4).ToList();
        if (!string.IsNullOrWhiteSpace(hostLabel) && !StopWords.Contains(hostLabel) &&
            !tags.Contains(hostLabel, StringComparer.OrdinalIgnoreCase))
            tags.Add(hostLabel);
        if (tags.Count == 0) tags.Add("bookmark");
        string description = string.IsNullOrWhiteSpace(bookmark.Title) || bookmark.Title.Equals(host, StringComparison.OrdinalIgnoreCase)
            ? $"Saved link from {host}."
            : $"{title} — saved from {host}.";
        return (description, tags);
    }

    public static int FillMissing(IEnumerable<Bookmark> bookmarks)
    {
        int changed = 0;
        foreach (var bookmark in bookmarks)
        {
            var suggestion = Suggest(bookmark);
            bool itemChanged = false;
            if (string.IsNullOrWhiteSpace(bookmark.Description))
            { bookmark.Description = suggestion.Description; itemChanged = true; }
            if (bookmark.Tags.Count == 0)
            { bookmark.Tags = suggestion.Tags; itemChanged = true; }
            if (itemChanged) changed++;
        }
        return changed;
    }
}
