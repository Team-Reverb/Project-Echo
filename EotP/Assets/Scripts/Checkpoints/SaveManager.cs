using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Game-facing save API. Creates itself before the first scene loads, so you don't
/// need to place it in any scene.
///
/// Data is the live progression state: other systems read from it and write to it
/// (e.g. pulse upgrade sets Data.pulseLevel). It only hits disk on Save(), which runs
/// on checkpoint rest, arena clear and level complete.
/// Quitting does NOT save, so the player can't quit mid-platforming to skip a section.
/// </summary>
public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance { get; private set; }

    const int Slot = 0;

    public SaveData Data { get; private set; }
    public bool HasSave => SaveSystem.HasSave(Slot);

    /// <summary>Fires after a successful write. Hook a "saving..." icon to this.</summary>
    public event Action Saved;

    /// <summary>
    /// Fires after Continue/New Game loads a level. Arg is the saved checkpoint's
    /// GameObject, or null if resuming at the level start. CheckpointManager listens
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

        // Load existing save (or start blank) so pressing Play on any level scene works.
        SetData(SaveSystem.Read(Slot) ?? NewData(SceneManager.GetActiveScene().name));
    }

    void OnDestroy()
    {
        if (Instance == this) SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void Update()
    {
        Data.playTimeSeconds += Time.deltaTime; // paused (timeScale 0) time isn't counted
    }

    // Main menu
    public void NewGame(string firstLevel)
    {
        SetData(NewData(firstLevel));
        Save();
        restorePending = true;
        SceneManager.LoadScene(firstLevel);
    }

    public void Continue()
    {
        var loaded = SaveSystem.Read(Slot);
        if (loaded == null) { Debug.LogWarning("[Save] No save to continue."); return; }
        SetData(loaded);
        restorePending = true;
        SceneManager.LoadScene(Data.currentLevel);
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
        if (SaveSystem.Write(Data, Slot)) Saved?.Invoke();
    }

    // Queries / progression helpers

    public bool IsArenaCleared(string arenaId) => clearedArenas.Contains(arenaId);
    public bool HasAbility(string ability) => abilities.Contains(ability);
    public bool IsLevelCompleted(string scene) => Data.completedLevels.Contains(scene);

    /// <summary>Unlocks in memory only — gets written at the next checkpoint/arena save.</summary>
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