using System.Text.Json;

namespace LeafmarkDesktop;

public sealed class Bookmark
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Title { get; set; } = "";
    public string Url { get; set; } = "";
    public string Folder { get; set; } = "";
    public string Source { get; set; } = "";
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
