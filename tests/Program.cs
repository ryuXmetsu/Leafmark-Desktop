using LeafmarkDesktop;

static void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
}
string dir = Path.Combine(Path.GetTempPath(), "leafmark-tests-" + Guid.NewGuid());
Directory.CreateDirectory(dir);
try
{
    var items = new List<Bookmark>
    {
        new() { Title = "A & B", Url = "https://example.com/?a=1&b=2", Folder = "Reading / Design" },
        new() { Title = "Home", Url = "https://example.org/", Folder = "" }
    };
    string html = Path.Combine(dir, "bookmarks.html");
    BookmarkHtml.Write(html, items);
    var roundtrip = BookmarkFiles.Read(html);
    Check(roundtrip.Count == 2, "HTML bookmark count");
    Check(roundtrip.Any(x => x.Title == "A & B" && x.Url == items[0].Url && x.Folder == "Reading / Design"), "HTML folder and entity round trip");
    Check(BookmarkRules.Duplicates(new[] { new Bookmark { Url = "https://EXAMPLE.com/#one" },
        new Bookmark { Url = "https://example.com/#two" } }).Count == 1, "Duplicate normalization");
    string chrome = Path.Combine(dir, "Bookmarks");
    File.WriteAllText(chrome, @"{""roots"":{""bookmark_bar"":{""type"":""folder"",""name"":""Bookmarks bar"",""children"":[{""type"":""url"",""name"":""Docs"",""url"":""https://example.com/docs""}]}}}");
    var chromeItems = BrowserImport.Read(new("Chrome", "Default", chrome, false));
    Check(chromeItems.Count == 1 && chromeItems[0].Folder == "Bookmarks bar", "Chromium import");
    string json = Path.Combine(dir, "firefox.json");
    File.WriteAllText(json, @"{""children"":[{""title"":""Reading"",""children"":[{""title"":""Example"",""uri"":""https://example.org/""}]}]}");
    var firefoxItems = BookmarkFiles.Read(json);
    Check(firefoxItems.Count == 1 && firefoxItems[0].Folder == "Reading", "Firefox JSON import");
    if (OperatingSystem.IsWindows())
    {
        string db = Path.Combine(dir, "places.sqlite");
        Check(TestSqlite.Open(db, out var handle) == 0, "Create Firefox fixture");
        try
        {
            const string sql = "CREATE TABLE moz_places(id INTEGER PRIMARY KEY,url TEXT); " +
                "CREATE TABLE moz_bookmarks(id INTEGER PRIMARY KEY,parent INTEGER,type INTEGER,title TEXT,fk INTEGER,dateAdded INTEGER,guid TEXT); " +
                "INSERT INTO moz_places VALUES(1,'https://example.org/'); " +
                "INSERT INTO moz_bookmarks VALUES(1,0,2,'root',NULL,0,'root________'),(2,1,2,'Reading',NULL,0,'folder______'),(3,2,1,'Example',1,1700000000000000,'bookmark____');";
            Check(TestSqlite.Exec(handle, sql, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero) == 0, "Populate Firefox fixture");
        }
        finally { TestSqlite.Close(handle); }
        var fromDb = BrowserImport.Read(new("Firefox", "Test", db, true));
        Check(fromDb.Count == 1 && fromDb[0].Folder == "Reading", "Firefox database import");
    }
    Console.WriteLine("All bookmark tests passed.");
}
finally { Directory.Delete(dir, true); }

static class TestSqlite
{
    [System.Runtime.InteropServices.DllImport("winsqlite3", EntryPoint = "sqlite3_open", CallingConvention = System.Runtime.InteropServices.CallingConvention.Cdecl)]
    public static extern int Open([System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPUTF8Str)] string file, out IntPtr db);
    [System.Runtime.InteropServices.DllImport("winsqlite3", EntryPoint = "sqlite3_exec", CallingConvention = System.Runtime.InteropServices.CallingConvention.Cdecl)]
    public static extern int Exec(IntPtr db, [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPUTF8Str)] string sql, IntPtr callback, IntPtr arg, IntPtr error);
    [System.Runtime.InteropServices.DllImport("winsqlite3", EntryPoint = "sqlite3_close", CallingConvention = System.Runtime.InteropServices.CallingConvention.Cdecl)]
    public static extern int Close(IntPtr db);
}
