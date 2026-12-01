using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Disk I/O only. Knows nothing about gameplay.
/// Kept separate so a cloud backend can be swapped in later without touching game code.
/// </summary>
public static class SaveSystem
{
    public const int CurrentVersion = 1;

    public static string PathFor(int slot) => Path.Combine(Application.persistentDataPath, $"save_{slot}.json");
    static string BackupFor(int slot) => PathFor(slot) + ".bak";
    static string TempFor(int slot) => PathFor(slot) + ".tmp";

    public static bool HasSave(int slot) => File.Exists(PathFor(slot)) || File.Exists(BackupFor(slot));

    /// <summary>
    /// Writes to a temp file first, then swaps it in. If the game crashes mid-write,
    /// the old save is still intact (and the previous one is kept as .bak).
    /// </summary>
    public static bool Write(SaveData data, int slot)
    {
        string path = PathFor(slot), tmp = TempFor(slot), bak = BackupFor(slot);
        try
        {
            data.version = CurrentVersion;
            data.lastSavedUtc = DateTime.UtcNow.ToString("o");
            File.WriteAllText(tmp, JsonUtility.ToJson(data, prettyPrint: true));

            if (File.Exists(path))
            {
                try { File.Replace(tmp, path, bak); }
                catch (PlatformNotSupportedException)
                {
                    File.Copy(path, bak, overwrite: true);
                    File.Copy(tmp, path, overwrite: true);
                    File.Delete(tmp);
                }
            }
            else
            {
                File.Move(tmp, path);
            }
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[Save] Failed to write slot {slot}: {e}");
            return false;
        }
    }

    /// <summary>Returns null if there's no usable save. Falls back to the backup if the main file is corrupt.</summary>
    public static SaveData Read(int slot) => TryRead(PathFor(slot)) ?? TryRead(BackupFor(slot));

    public static void Delete(int slot)
    {
        foreach (var p in new[] { PathFor(slot), BackupFor(slot), TempFor(slot) })
            if (File.Exists(p)) File.Delete(p);
    }

    static SaveData TryRead(string path)
    {
        if (!File.Exists(path)) return null;
        try
        {
            var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            return data == null ? null : Migrate(data);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Save] Couldn't read {path}: {e.Message}");
            return null;
        }
    }

    /// <summary>Upgrade old saves when SaveData changes shape.</summary>
    static SaveData Migrate(SaveData data)
    {
        // Example for later:
        // if (data.version < 2) { data.someNewField = sensibleDefault; }

        data.clearedArenas ??= new();
        data.completedLevels ??= new();
        data.unlockedAbilities ??= new();
        data.version = CurrentVersion;
        return data;
    }
}