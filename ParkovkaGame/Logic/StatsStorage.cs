using System.Text.Json;
using System.IO;

namespace ParkovkaGame.Logic;

public static class StatsStorage
{
    private static string FilePath => Path.Combine(AppContext.BaseDirectory, "stats.json");

    public static GameStats Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var json = File.ReadAllText(FilePath);
                var s = JsonSerializer.Deserialize<GameStats>(json);
                if (s != null) return s;
            }
        }
        catch { }
        return new GameStats();
    }

    public static void Save(GameStats stats)
    {
        try
        {
            var json = JsonSerializer.Serialize(stats, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(FilePath, json);
        }
        catch { }
    }
}
