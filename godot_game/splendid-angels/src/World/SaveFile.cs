using System.Text.Json;
using Godot;
using SplendidAngels.Rules;

namespace SplendidAngels.World;

public static class SaveFile
{
    public static string Path { get; set; } = "user://save.json";

    public static bool Exists => FileAccess.FileExists(Path);

    public static SaveData Load()
    {
        if (!Exists)
            return new SaveData();
        try
        {
            return JsonSerializer.Deserialize<SaveData>(FileAccess.GetFileAsString(Path)) ?? new SaveData();
        }
        catch (JsonException error)
        {
            // Keep the broken file for inspection instead of silently overwriting it.
            GD.PushWarning($"The save file could not be read: {error.Message}");
            DirAccess.CopyAbsolute(Path, Path + ".broken");
            return new SaveData();
        }
    }

    public static void Write(SaveData data)
    {
        using var file = FileAccess.Open(Path, FileAccess.ModeFlags.Write);
        if (file is null)
        {
            GD.PushError($"Could not write the save file: {FileAccess.GetOpenError()}");
            return;
        }
        file.StoreString(JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
    }
}
