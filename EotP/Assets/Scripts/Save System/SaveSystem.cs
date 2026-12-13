using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

/// <summary>
/// Disk I/O only. Knows nothing about gameplay.
/// Each save slot is its own file: save_0.json, save_1.json, and so on.
/// There is no limit on the number of slots.
/// </summary>
public static class SaveSystem
{
    public const int CurrentVersion = 1;

    const string FilePrefix = "save_";
    const string FileExtension = ".json";

    public static string PathFor(int slot) => Path.Combine(Application.persistentDataPath, $"{FilePrefix}{slot}{FileExtension}");
    static string BackupFor(int slot) => PathFor(slot) + ".bak";
    static string TempFor(int slot) => PathFor(slot) + ".tmp";

    public static bool HasSave(int slot) => File.Exists(PathFor(slot)) || File.Exists(BackupFor(slot));

    public static bool HasAnySave() => ListSlots().Count > 0;

    /// <summary>All slot numbers that have a save file, lowest first.</summary>
    public static List<int> ListSlots()
    {
        var slots = new List<int>();
        string folder = Application.persistentDataPath;
        if (!Directory.Exists(folder)) return slots;

        foreach (string file in Directory.GetFiles(folder, FilePrefix + "*" + FileExtension))
        {
            if (!file.EndsWith(FileExtension)) continue; // skip .bak and .tmp files

            string name = Path.GetFileNameWithoutExtension(file); // e.g. save_3
            if (int.TryParse(name.Substring(FilePrefix.Length), out int slot) && !slots.Contains(slot))
                slots.Add(slot);
        }

        slots.Sort();
        return slots;
    }

    /// <summary>The slot number a brand new save should use.</summary>
    public static int NextFreeSlot()
    {
        List<int> slots = ListSlots();
        return slots.Count == 0 ? 0 : slots[slots.Count - 1] + 1;
    }

    /// <summary>The slot that was saved most recently, or -1 if there are no saves.</summary>
    public static int MostRecentSlot()
    {
        int best = -1;
        DateTime bestTime = DateTime.MinValue;

        foreach (int slot in ListSlots())
        {
            SaveData data = Read(slot);
            if (data == null) continue;

            DateTime time = ParseSavedTime(data.lastSavedUtc);
            if (best < 0 || time > bestTime)
            {
                best = slot;
                bestTime = time;
            }
        }
        return best;
    }

    /// <summary>
    /// Writes to a temp file first, then swaps it in. If the game crashes mid-write,
    /// the old save is still intact (and the previous one is kept as .bak).
    /// stampTime: false keeps the data's existing lastSavedUtc. CloudSaveManager uses this
    /// when restoring a cloud save, so the local and cloud copies keep the same timestamp.
    /// </summary>
    public static bool Write(SaveData data, int slot, bool stampTime = true)
    {
        string path = PathFor(slot), tmp = TempFor(slot), bak = BackupFor(slot);
        try
        {
            data.version = CurrentVersion;
            if (stampTime || string.IsNullOrEmpty(data.lastSavedUtc))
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

    public static void DeleteAll()
    {
        foreach (int slot in ListSlots()) Delete(slot);
    }

    /// <summary>Reads a lastSavedUtc value. Missing or broken timestamps count as the oldest possible.</summary>
    public static DateTime ParseSavedTime(string iso)
    {
        if (DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime time))
            return time.ToUniversalTime();
        return DateTime.MinValue;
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