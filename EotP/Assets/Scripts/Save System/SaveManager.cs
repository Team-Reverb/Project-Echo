using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Game-facing save API. Creates itself before the first scene loads, so you don't
/// need to place it in any scene.
///
/// There can be any number of save slots. CurrentSlot is the one being played, and
/// Data is its live progression state: other systems read from it and write to it
/// (e.g. pulse upgrade sets Data.pulseLevel). It only hits disk on Save(), which runs
/// on checkpoint rest, arena clear and level complete.
/// Quitting does NOT save, so the player can't quit mid-platforming to skip a section.
/// </summary>
public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance { get; private set; }

    public int CurrentSlot { get; private set; }
    public SaveData Data { get; private set; }

    /// <summary>True if at least one save slot exists. The main menu uses this for Continue.</summary>
    public bool HasSave => SaveSystem.HasAnySave();

    /// <summary>Fires after a successful write. Hook a "saving..." icon to this.</summary>
    public event Action Saved;

    /// <summary>
    /// Fires after a level is loaded from the save. Arg is the saved checkpoint's
    /// GameObject, or null if starting at the level start. CheckpointManager listens
    /// to this to place the player and mark that checkpoint active.
    /// </summary>
    public event Action<GameObject> PlayerRestored;

    HashSet<string> clearedArenas = new HashSet<string>();
    HashSet<string> abilities = new HashSet<string>();
    bool restorePending;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("[SaveManager]");
        go.AddComponent<SaveManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;

        // Start on the most recent save (or a blank one), so pressing Play on any level scene works.
        ReloadProfile();
    }

    void OnDestroy()
    {
        if (Instance == this) SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void Update()
    {
        Data.playTimeSeconds += Time.deltaTime; // paused (timeScale 0) time isn't counted
    }

    // Menus

    /// <summary>Makes a new save slot starting at firstLevel and saves it. Does not load a scene.</summary>
    public void CreateNewSlot(string firstLevel)
    {
        CurrentSlot = SaveSystem.NextFreeSlot();
        SetData(NewData(firstLevel));
        Save();
    }

    /// <summary>Makes a new save slot and loads its first level straight away.</summary>
    public void NewGame(string firstLevel)
    {
        CreateNewSlot(firstLevel);
        restorePending = true;
        SceneManager.LoadScene(firstLevel);
    }

    /// <summary>Switches to an existing save slot. Returns false if it can't be read.</summary>
    public bool SelectSlot(int slot)
    {
        var loaded = SaveSystem.Read(slot);
        if (loaded == null)
        {
            Debug.LogWarning($"[Save] Slot {slot} couldn't be loaded.");
            return false;
        }

        CurrentSlot = slot;
        SetData(loaded);
        return true;
    }

    /// <summary>Loads the current slot's level and puts the player at its last checkpoint.</summary>
    public void Continue()
    {
        var loaded = SaveSystem.Read(CurrentSlot);
        if (loaded == null) { Debug.LogWarning("[Save] No save to continue."); return; }
        SetData(loaded);
        restorePending = true;
        SceneManager.LoadScene(Data.currentLevel);
    }

    /// <summary>
    /// Used by Level Select. The save's current level resumes at its last checkpoint.
    /// Any other level (a replay) starts from the beginning.
    /// </summary>
    public void PlayLevel(string sceneName)
    {
        if (sceneName == Data.currentLevel)
        {
            Continue();
            return;
        }

        Data.currentLevel = sceneName;
        Data.checkpointId = "";
        restorePending = true;
        SceneManager.LoadScene(sceneName);
    }

    // Autosave triggers

    public void RestAtCheckpoint(string checkpointId)
    {
        Data.currentLevel = SceneManager.GetActiveScene().name;
        Data.checkpointId = checkpointId;
        Save();
    }

    public void MarkArenaCleared(string arenaId)
    {
        SyncCurrentLevel();
        if (clearedArenas.Add(arenaId)) Data.clearedArenas.Add(arenaId);
        Save();
    }

    /// <summary>Call when a mission ends. Next Continue starts at the next level's start.</summary>
    public void CompleteLevel(string nextLevel)
    {
        string current = SceneManager.GetActiveScene().name;
        if (!Data.completedLevels.Contains(current)) Data.completedLevels.Add(current);
        Data.currentLevel = nextLevel;
        Data.checkpointId = "";
        Save();
    }

    public void Save()
    {
        if (SaveSystem.Write(Data, CurrentSlot)) Saved?.Invoke();
    }

    /// <summary>
    /// Re-reads the current slot from disk. CloudSaveManager calls this after it restores
    /// cloud saves, so the in-memory progress matches the files.
    /// </summary>
    public void ReloadFromDisk()
    {
        // The current slot may not exist locally yet (e.g. a new PC), so fall back to the newest save
        if (!SaveSystem.HasSave(CurrentSlot))
        {
            int recent = SaveSystem.MostRecentSlot();
            if (recent < 0) return;
            CurrentSlot = recent;
        }

        var loaded = SaveSystem.Read(CurrentSlot);
        if (loaded != null) SetData(loaded);
    }

    /// <summary>
    /// Loads the most recent save of the current save profile (or a blank one).
    /// AccountManager calls this after signing in or out, since each player has their own saves.
    /// </summary>
    public void ReloadProfile()
    {
        int recent = SaveSystem.MostRecentSlot();
        CurrentSlot = recent >= 0 ? recent : 0;
        SetData(SaveSystem.Read(CurrentSlot) ?? NewData(SceneManager.GetActiveScene().name));
    }

    // Queries / progression helpers

    public bool IsArenaCleared(string arenaId) => clearedArenas.Contains(arenaId);
    public bool HasAbility(string ability) => abilities.Contains(ability);
    public bool IsLevelCompleted(string scene) => Data.completedLevels.Contains(scene);

    /// <summary>True for the save's current level and any level it has finished. Level Select uses this.</summary>
    public bool IsLevelAvailable(string scene) => Data.currentLevel == scene || IsLevelCompleted(scene);

    /// <summary>Unlocks in memory only, gets written at the next checkpoint/arena save.</summary>
    public void UnlockAbility(string ability)
    {
        if (abilities.Add(ability)) Data.unlockedAbilities.Add(ability);
    }

    // Internals

    static SaveData NewData(string level) => new SaveData { currentLevel = level, checkpointId = "" };

    void SetData(SaveData data)
    {
        Data = data;
        clearedArenas = new HashSet<string>(data.clearedArenas);
        abilities = new HashSet<string>(data.unlockedAbilities);
    }

    // If you hit Play directly on a level in the editor, the save might point at another level.
    void SyncCurrentLevel()
    {
        string active = SceneManager.GetActiveScene().name;
        if (Data.currentLevel == active) return;
        Data.currentLevel = active;
        Data.checkpointId = "";
    }

    // Finds the saved checkpoint and hands it to whoever listens (CheckpointManager),
    // which places the player and marks the checkpoint active.
    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!restorePending || scene.name != Data.currentLevel) return;
        restorePending = false;

        GameObject checkpoint = FindById(Data.checkpointId);
        if (checkpoint == null && !string.IsNullOrEmpty(Data.checkpointId))
            Debug.LogWarning($"[Save] Checkpoint {Data.checkpointId} not found in {scene.name}; using level start.");

        PlayerRestored?.Invoke(checkpoint);
    }

    static GameObject FindById(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        foreach (var p in FindObjectsByType<PersistentId>(FindObjectsSortMode.None))
            if (p.Id == id) return p.gameObject;
        return null;
    }
}