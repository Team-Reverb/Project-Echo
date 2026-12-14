using System;
using System.Collections.Generic;

/// <summary>
/// Everything that gets written to disk. Plain data only — no Unity object references.
/// JsonUtility can't serialize HashSet/Dictionary, so collections are Lists here.
/// Adding a new field later is safe: old saves just load it with its default value.
/// </summary>
[Serializable]
public class SaveData
{
    public int version;

    // Where to resume
    public string currentLevel;          // scene name
    public string checkpointId;          // PersistentId of last rested checkpoint (empty = level start)

    // World progress
    public List<string> clearedArenas = new List<string>();     // PersistentIds
    public List<string> completedLevels = new List<string>();   // scene names

    // Player progression
    public List<string> unlockedAbilities = new List<string>();
    public int pulseLevel;
    public int healthUpgrades;
    public int currency;

    // Meta
    public float playTimeSeconds;
    public string lastSavedUtc;
}