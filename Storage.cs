using System.Text.Json;

namespace ClipboardTool;

public static class Storage
{
    public const int MaxHistoryEntries = 50;

    private static readonly string AppDataDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "ClipboardTool");

    private static readonly string HistoryPath = Path.Combine(AppDataDir, "history.json");
    private static readonly string PermanentPath = Path.Combine(AppDataDir, "permanent.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private static void EnsureDir()
    {
        Directory.CreateDirectory(AppDataDir);
    }

    public static List<ClipboardEntry> LoadHistory()
    {
        try
        {
            if (!File.Exists(HistoryPath))
                return new List<ClipboardEntry>();

            var json = File.ReadAllText(HistoryPath);
            var entries = JsonSerializer.Deserialize<List<ClipboardEntry>>(json, JsonOptions);
            return entries ?? new List<ClipboardEntry>();
        }
        catch
        {
            return new List<ClipboardEntry>();
        }
    }

    public static void SaveHistory(List<ClipboardEntry> entries)
    {
        EnsureDir();
        var json = JsonSerializer.Serialize(entries, JsonOptions);
        File.WriteAllText(HistoryPath, json);
    }

    public static string LoadPermanentText()
    {
        try
        {
            if (!File.Exists(PermanentPath))
                return string.Empty;

            var json = File.ReadAllText(PermanentPath);
            var data = JsonSerializer.Deserialize<PermanentData>(json, JsonOptions);
            return data?.Text ?? string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }

    public static void SavePermanentText(string text)
    {
        EnsureDir();
        var json = JsonSerializer.Serialize(new PermanentData { Text = text }, JsonOptions);
        File.WriteAllText(PermanentPath, json);
    }

    private sealed class PermanentData
    {
        public string Text { get; set; } = string.Empty;
    }
}
