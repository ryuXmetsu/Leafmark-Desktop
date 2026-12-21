using System.Text.Json;
using System.Text.RegularExpressions;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;

namespace LeafmarkDesktop;

public sealed record BrowserProfile(string Browser, string Name, string FilePath, bool Firefox)
{
    public override string ToString() => Browser + " · " + Name;
}

public static class BrowserImport
{
    public static List<BrowserProfile> Discover()
    {
        var result = new List<BrowserProfile>();
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var chromium = new (string Name, string Root)[]
        {
            ("Chrome", Path.Combine(local, "Google", "Chrome", "User Data")),
            ("Edge", Path.Combine(local, "Microsoft", "Edge", "User Data")),
            ("Brave", Path.Combine(local, "BraveSoftware", "Brave-Browser", "User Data")),
            ("Chromium", Path.Combine(local, "Chromium", "User Data")),
            ("Vivaldi", Path.Combine(local, "Vivaldi", "User Data")),
            ("Opera", Path.Combine(roaming, "Opera Software", "Opera Stable"))
        };
        foreach (var browser in chromium)
        {
            if (!Directory.Exists(browser.Root)) continue;
            try
            {
                foreach (var dir in new[] { browser.Root }.Concat(Directory.GetDirectories(browser.Root)))
                {
                    string file = Path.Combine(dir, "Bookmarks");
                    if (File.Exists(file))
                        result.Add(new(browser.Name, dir == browser.Root ? "Default" : Path.GetFileName(dir), file, false));
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        string firefoxRoot = Path.Combine(roaming, "Mozilla", "Firefox");
        string ini = Path.Combine(firefoxRoot, "profiles.ini");
        var dirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (File.Exists(ini))
        {
            try
            {
                var sections = Regex.Split(File.ReadAllText(ini), @"(?m)^\[");
                foreach (var section in sections)
                {
                    if (!section.StartsWith("Profile", StringComparison.OrdinalIgnoreCase)) continue;
                    string? path = Regex.Match(section, @"(?m)^Path=(.+)$").Groups[1].Value.Trim();
                    bool relative = !Regex.IsMatch(section, @"(?m)^IsRelative=0\s*$");
                    if (!string.IsNullOrEmpty(path))
                        dirs.Add(relative ? Path.GetFullPath(Path.Combine(firefoxRoot, path)) : path);
                }
            }
            catch (IOException) { }
            catch (ArgumentException) { }
        }
        string profiles = Path.Combine(firefoxRoot, "Profiles");
        if (Directory.Exists(profiles))
        {
            try { foreach (var dir in Directory.GetDirectories(profiles)) dirs.Add(dir); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        foreach (var dir in dirs)
        {
            string file = Path.Combine(dir, "places.sqlite");
            if (File.Exists(file)) result.Add(new("Firefox", Path.GetFileName(dir), file, true));
        }
        return result.OrderBy(p => p.Browser).ThenBy(p => p.Name).ToList();
    }

    public static List<Bookmark> Read(BrowserProfile profile) =>
        profile.Firefox ? FirefoxReader.Read(profile.FilePath, profile.ToString())
                        : ReadChromium(profile.FilePath, profile.ToString());

    static List<Bookmark> ReadChromium(string file, string source)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(file));
        var items = new List<Bookmark>();
        if (!doc.RootElement.TryGetProperty("roots", out var roots)) return items;
        void Walk(JsonElement node, string folder)
        {
            string Get(string key) => node.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
            string type = Get("type"), title = Get("name");
            if (type == "url")
            {
                string url = Get("url");
                if (BookmarkRules.IsWebUrl(url))
                {
                    DateTimeOffset? added = null;
                    if (long.TryParse(Get("date_added"), out long micros))
                        try { added = DateTimeOffset.FromFileTime(micros * 10); } catch (ArgumentOutOfRangeException) { }
                    items.Add(new() { Title = string.IsNullOrWhiteSpace(title) ? url : title, Url = url, Folder = folder, Source = source, Added = added });
                }
            }
            else if (node.TryGetProperty("children", out var children) && children.ValueKind == JsonValueKind.Array)
            {
                string next = string.IsNullOrWhiteSpace(title) ? folder : Join(folder, title);
                foreach (var child in children.EnumerateArray()) Walk(child, next);
            }
        }
        foreach (var root in roots.EnumerateObject()) Walk(root.Value, "");
        return items;
    }
    internal static string Join(string parent, string name) =>
        string.IsNullOrEmpty(parent) ? name : parent + " / " + name;
}

// Windows includes winsqlite3.dll. Open the Firefox database read-only.
internal static class FirefoxReader
{
    const int ReadOnly = 1, Row = 100, Done = 101;
    [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)]
    static extern int sqlite3_open_v2([MarshalAs(UnmanagedType.LPUTF8Str)] string path, out IntPtr db, int flags, IntPtr vfs);
    [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)]
    static extern int sqlite3_close(IntPtr db);
    [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)]
    static extern int sqlite3_prepare_v2(IntPtr db, [MarshalAs(UnmanagedType.LPUTF8Str)] string sql, int length, out IntPtr stmt, IntPtr tail);
    [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)]
    static extern int sqlite3_step(IntPtr stmt);
    [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)]
    static extern int sqlite3_finalize(IntPtr stmt);
    [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)]
    static extern long sqlite3_column_int64(IntPtr stmt, int column);
    [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)]
    static extern IntPtr sqlite3_column_text(IntPtr stmt, int column);
    [DllImport("winsqlite3", CallingConvention = CallingConvention.Cdecl)]
    static extern IntPtr sqlite3_errmsg(IntPtr db);

    public static List<Bookmark> Read(string file, string source)
    {
        int rc = sqlite3_open_v2(file, out IntPtr db, ReadOnly, IntPtr.Zero);
        if (rc != 0)
        {
            string message = db == IntPtr.Zero ? "Cannot open Firefox database." : Marshal.PtrToStringUTF8(sqlite3_errmsg(db)) ?? "Cannot open database.";
            if (db != IntPtr.Zero) sqlite3_close(db);
            throw new IOException(message);
        }
        IntPtr stmt = IntPtr.Zero;
        try
        {
            const string sql = "SELECT b.id,b.parent,b.type,b.title,p.url,b.dateAdded,b.guid FROM moz_bookmarks b LEFT JOIN moz_places p ON b.fk=p.id";
            if (sqlite3_prepare_v2(db, sql, -1, out stmt, IntPtr.Zero) != 0)
                throw new IOException(Marshal.PtrToStringUTF8(sqlite3_errmsg(db)));
            string Str(int col) => Marshal.PtrToStringUTF8(sqlite3_column_text(stmt, col)) ?? "";
            var rows = new Dictionary<long, (long Parent, int Type, string Title, string Url, long Date, string Guid)>();
            while ((rc = sqlite3_step(stmt)) == Row)
                rows[sqlite3_column_int64(stmt, 0)] = (sqlite3_column_int64(stmt, 1), (int)sqlite3_column_int64(stmt, 2), Str(3), Str(4), sqlite3_column_int64(stmt, 5), Str(6));
            if (rc != Done) throw new IOException(Marshal.PtrToStringUTF8(sqlite3_errmsg(db)));
            var result = new List<Bookmark>();
            foreach (var row in rows.Values.Where(r => r.Type == 1 && BookmarkRules.IsWebUrl(r.Url)))
            {
                var parts = new List<string>();
                long parent = row.Parent;
                bool tag = false;
                var seen = new HashSet<long>();
                while (rows.TryGetValue(parent, out var folder) && seen.Add(parent))
                {
                    if (folder.Guid == "tags________") { tag = true; break; }
                    if (folder.Guid != "root________" && !string.IsNullOrWhiteSpace(folder.Title)) parts.Add(folder.Title);
                    parent = folder.Parent;
                }
                if (tag) continue;
                parts.Reverse();
                DateTimeOffset? added = null;
                if (row.Date > 0)
                    try { added = DateTimeOffset.FromUnixTimeMilliseconds(row.Date / 1000); } catch (ArgumentOutOfRangeException) { }
                result.Add(new() { Title = string.IsNullOrWhiteSpace(row.Title) ? row.Url : row.Title, Url = row.Url, Folder = string.Join(" / ", parts), Source = source, Added = added });
            }
            return result;
        }
        finally
        {
            if (stmt != IntPtr.Zero) sqlite3_finalize(stmt);
            sqlite3_close(db);
        }
    }
}

public static class BookmarkHtml
{
    static readonly Regex Tokens = new(@"<(?<close>/)?(?<tag>H3|A|DL)\b(?<attrs>[^>]*)>(?<text>[^<]*)", RegexOptions.IgnoreCase | RegexOptions.Singleline);
    static readonly Regex Attr = new(@"(?<key>[\w-]+)\s*=\s*(?:""(?<v>[^""]*)""|'(?<v>[^']*)'|(?<v>[^\s>]+))", RegexOptions.IgnoreCase);
    public static List<Bookmark> Read(string file)
    {
        string html = File.ReadAllText(file);
        var result = new List<Bookmark>();
        var stack = new Stack<string>();
        string? pending = null;
        foreach (Match m in Tokens.Matches(html))
        {
            string tag = m.Groups["tag"].Value.ToUpperInvariant();
            bool close = m.Groups["close"].Success;
            string title = WebUtility.HtmlDecode(m.Groups["text"].Value).Trim();
            if (tag == "H3" && !close) pending = title;
            if (tag == "DL")
            {
                if (close) { if (stack.Count > 0) stack.Pop(); }
                else { stack.Push(pending ?? ""); pending = null; }
            }
            if (tag != "A" || close) continue;
            var attrs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (Match a in Attr.Matches(m.Groups["attrs"].Value))
                attrs[a.Groups["key"].Value] = WebUtility.HtmlDecode(a.Groups["v"].Value);
            if (!attrs.TryGetValue("href", out var url) || !BookmarkRules.IsWebUrl(url)) continue;
            DateTimeOffset? added = null;
            if (attrs.TryGetValue("add_date", out var date) && long.TryParse(date, out long seconds))
                try { added = DateTimeOffset.FromUnixTimeSeconds(seconds); } catch (ArgumentOutOfRangeException) { }
            result.Add(new() { Title = string.IsNullOrWhiteSpace(title) ? url : title, Url = url,
                Folder = string.Join(" / ", stack.Reverse().Where(s => !string.IsNullOrEmpty(s))),
                Source = Path.GetFileName(file), Added = added });
        }
        return result;
    }
    public static void Write(string file, IEnumerable<Bookmark> items)
    {
        static string E(string s) => WebUtility.HtmlEncode(s);
        var sb = new StringBuilder("<!DOCTYPE NETSCAPE-Bookmark-file-1>\n<META HTTP-EQUIV=\"Content-Type\" CONTENT=\"text/html; charset=UTF-8\">\n<TITLE>Bookmarks</TITLE>\n<H1>Bookmarks</H1>\n<DL><p>\n");
        var tree = new FolderNode();
        foreach (var item in items)
        {
            var node = tree;
            foreach (string part in item.Folder.Split(" / ", StringSplitOptions.RemoveEmptyEntries))
            {
                if (!node.Children.TryGetValue(part, out var child)) node.Children[part] = child = new();
                node = child;
            }
            node.Items.Add(item);
        }
        void WriteNode(FolderNode node, string indent)
        {
            foreach (var item in node.Items)
            {
                string date = item.Added.HasValue ? " ADD_DATE=\"" + item.Added.Value.ToUnixTimeSeconds() + "\"" : "";
                sb.AppendLine(indent + "<DT><A HREF=\"" + E(item.Url) + "\"" + date + ">" + E(item.Title) + "</A>");
            }
            foreach (var pair in node.Children)
            {
                sb.AppendLine(indent + "<DT><H3>" + E(pair.Key) + "</H3>");
                sb.AppendLine(indent + "<DL><p>");
                WriteNode(pair.Value, indent + "    ");
                sb.AppendLine(indent + "</DL><p>");
            }
        }
        WriteNode(tree, "    ");
        sb.AppendLine("</DL><p>");
        File.WriteAllText(file, sb.ToString(), new UTF8Encoding(false));
    }
    sealed class FolderNode
    {
        public Dictionary<string, FolderNode> Children { get; } = new();
        public List<Bookmark> Items { get; } = new();
    }
}

public static class BookmarkFiles
{
    public static List<Bookmark> Read(string file)
    {
        string extension = Path.GetExtension(file);
        if (extension.Equals(".jsonlz4", StringComparison.OrdinalIgnoreCase))
            return ReadJson(file, DecodeFirefoxBackup(File.ReadAllBytes(file)));
        if (!extension.Equals(".json", StringComparison.OrdinalIgnoreCase))
            return BookmarkHtml.Read(file);
        return ReadJson(file, File.ReadAllText(file));
    }

    static List<Bookmark> ReadJson(string file, string json)
    {
        using var doc = JsonDocument.Parse(json);
        var result = new List<Bookmark>();
        string Get(JsonElement node, string key) => node.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";
        void Walk(JsonElement node, string folder)
        {
            if (node.ValueKind != JsonValueKind.Object) return;
            string title = Get(node, "title");
            if (string.IsNullOrEmpty(title)) title = Get(node, "name");
            string url = Get(node, "uri");
            if (string.IsNullOrEmpty(url)) url = Get(node, "url");
            if (BookmarkRules.IsWebUrl(url))
            {
                DateTimeOffset? added = null;
                if (node.TryGetProperty("dateAdded", out var date) && date.TryGetInt64(out long micros) && micros > 0)
                    try { added = DateTimeOffset.FromUnixTimeMilliseconds(micros / 1000); } catch (ArgumentOutOfRangeException) { }
                result.Add(new() { Title = string.IsNullOrWhiteSpace(title) ? url : title, Url = url,
                    Folder = folder, Source = Path.GetFileName(file), Added = added });
            }
            if (node.TryGetProperty("children", out var children) && children.ValueKind == JsonValueKind.Array)
            {
                string next = string.IsNullOrWhiteSpace(title) ? folder : BrowserImport.Join(folder, title);
                foreach (var child in children.EnumerateArray()) Walk(child, next);
            }
        }
        var root = doc.RootElement;
        if (root.TryGetProperty("roots", out var roots) && roots.ValueKind == JsonValueKind.Object)
            foreach (var property in roots.EnumerateObject()) Walk(property.Value, "");
        else if (root.TryGetProperty("children", out var children) && children.ValueKind == JsonValueKind.Array)
            foreach (var child in children.EnumerateArray()) Walk(child, "");
        else throw new InvalidDataException("This JSON file is not a supported bookmark export.");
        return result;
    }

    static string DecodeFirefoxBackup(byte[] bytes)
    {
        byte[] magic = Encoding.ASCII.GetBytes("mozLz40\0");
        if (bytes.Length < 12 || !bytes.AsSpan(0, 8).SequenceEqual(magic))
            throw new InvalidDataException("This is not a Firefox .jsonlz4 backup.");
        uint declaredSize = BitConverter.ToUInt32(bytes, 8);
        if (declaredSize == 0 || declaredSize > 512 * 1024 * 1024)
            throw new InvalidDataException("The Firefox backup has an invalid or oversized uncompressed length.");
        byte[] output = new byte[(int)declaredSize];
        int source = 12, target = 0;

        int ExtendedLength(int length)
        {
            if (length != 15) return length;
            byte next;
            do
            {
                if (source >= bytes.Length) throw new InvalidDataException("The Firefox backup ended inside an LZ4 length.");
                next = bytes[source++];
                length = checked(length + next);
            } while (next == 255);
            return length;
        }

        while (source < bytes.Length)
        {
            byte token = bytes[source++];
            int literals = ExtendedLength(token >> 4);
            if (literals > bytes.Length - source || literals > output.Length - target)
                throw new InvalidDataException("The Firefox backup contains an invalid LZ4 literal range.");
            Buffer.BlockCopy(bytes, source, output, target, literals);
            source += literals;
            target += literals;
            if (source == bytes.Length) break;
            if (source + 2 > bytes.Length) throw new InvalidDataException("The Firefox backup ended inside an LZ4 match.");
            int offset = bytes[source] | bytes[source + 1] << 8;
            source += 2;
            if (offset == 0 || offset > target) throw new InvalidDataException("The Firefox backup contains an invalid LZ4 offset.");
            int match = checked(ExtendedLength(token & 0x0f) + 4);
            if (match > output.Length - target) throw new InvalidDataException("The Firefox backup expands beyond its declared size.");
            for (int i = 0; i < match; i++) output[target + i] = output[target + i - offset];
            target += match;
        }
        if (target != output.Length) throw new InvalidDataException("The Firefox backup length does not match its header.");
        return new UTF8Encoding(false, true).GetString(output);
    }
}
