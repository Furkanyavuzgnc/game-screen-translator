using System.Text;
using System.Text.Json;

namespace EkranCeviri;

/// <summary>The only thing this program writes to disk: languages and the shortcut key.</summary>
public sealed class Settings
{
    public string Target { get; set; } = "tr";
    public string Source { get; set; } = Languages.Auto;
    public Keys Key { get; set; } = DefaultKey();

    private static string FilePath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "EkranCeviri", "ayarlar.json");

    /// <summary>The key left of "1", which types the quotation mark on Turkish Q keyboards.</summary>
    private static Keys DefaultKey() => Native.MapVirtualKey(0x29, 1) is var k and not 0 ? (Keys)k : Keys.Oemtilde;

    public static Settings Load()
    {
        try
        {
            var s = JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new();
            if (Languages.Targets.All(l => l.Code != s.Target)) s.Target = "tr";
            if (Languages.Sources.All(l => l.Code != s.Source)) s.Source = Languages.Auto;
            return s;
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { return new(); }
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this));
    }

    public static string NameOf(Keys key)
    {
        var name = new StringBuilder();
        if (key.HasFlag(Keys.Control)) name.Append("Ctrl + ");
        if (key.HasFlag(Keys.Alt)) name.Append("Alt + ");
        if (key.HasFlag(Keys.Shift)) name.Append("Shift + ");
        var code = key & Keys.KeyCode;
        uint character = Native.MapVirtualKey((uint)code, 2) & 0xFFFF;
        if (character > 32) return name.Append((char)character).ToString();
        uint scan = Native.MapVirtualKey((uint)code, 4);
        var text = new StringBuilder(64);
        bool navigation = code is Keys.Insert or Keys.Delete or Keys.Home or Keys.End or Keys.PageUp or Keys.PageDown
            or Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.NumLock;
        int extended = navigation || (scan & 0xFF00) != 0 ? 1 << 24 : 0;
        return name.Append(Native.GetKeyNameText((int)((scan & 0xFF) << 16) | extended, text, 64) > 0 ? text.ToString() : code.ToString()).ToString();
    }
}
