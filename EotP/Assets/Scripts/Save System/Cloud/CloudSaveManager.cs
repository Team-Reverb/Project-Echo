using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.CloudSave;
using UnityEngine;

/// <summary>
/// Backs up every save slot to Unity Cloud Save and restores them from there.
/// Creates itself when the game starts. Signing in is handled by AccountManager.
/// Each slot is stored under its own key: save_slot0, save_slot1, and so on.
///
/// Every time a player signs in, it syncs once. For each slot, whichever copy (local or cloud)
/// has the newer lastSavedUtc wins:
///   - Cloud newer (or the slot only exists in the cloud): the cloud copy is written locally.
///   - Local newer (e.g. saved while offline): the local copy is uploaded.
/// After that, it uploads the current slot every time SaveManager saves.
/// The local save files are always what the game reads, so the game still works offline.
/// </summary>
public class CloudSaveManager : MonoBehaviour
{
    public static CloudSaveManager Instance { get; private set; }

    const string KeyPrefix = "save_slot";

    /// <summary>
    /// Editor-only switch (Tools/Save System/Cloud Sync). Stored per machine, not in Git.
    /// Builds always sync.
    /// </summary>
    public const string EditorSyncPrefKey = "EotP.CloudSyncEnabled";

    /// <summary>Fires after a successful upload. Hook a "synced" icon to this if you want.</summary>
    public event Action Uploaded;

    /// <summary>Fires when a sync finishes, whether it worked or not. Menus wait for this.</summary>
    public event Action SyncCompleted;

    /// <summary>False only while a sync is running. Menus wait until this is true.</summary>
    public bool IsSyncComplete => !syncRunning;

    static bool IsSignedIn => AccountManager.Instance != null && AccountManager.Instance.IsSignedIn;

    bool syncRunning;
    bool uploading;
    bool uploadPending;
    Task syncTask;

    // Runs after SaveManager and AccountManager have bootstrapped.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;

#if UNITY_EDITOR
        // Turned off from the Tools menu: no download, no upload. The local saves still work.
        if (!UnityEditor.EditorPrefs.GetBool(EditorSyncPrefKey, true))
        {
            Debug.Log("[Cloud] Cloud sync is off in the editor (Tools/Save System/Cloud Sync).");
            return;
        }
#endif

        var go = new GameObject("[CloudSaveManager]");
        go.AddComponent<CloudSaveManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (AccountManager.Instance != null) AccountManager.Instance.SignedIn += OnSignedIn;
    }

    void Start()
    {
        if (SaveManager.Instance != null)
            SaveManager.Instance.Saved += OnLocalSaved;
        else
            Debug.LogWarning("[Cloud] No SaveManager found, cloud backup is off.");
    }

    void OnDestroy()
    {
        if (Instance != this) return;
        if (AccountManager.Instance != null) AccountManager.Instance.SignedIn -= OnSignedIn;
        if (SaveManager.Instance != null) SaveManager.Instance.Saved -= OnLocalSaved;
    }

    static string KeyFor(int slot) => KeyPrefix + slot;

    void OnSignedIn()
    {
        // Set before the sync starts, so menus that check right away know to wait
        syncRunning = true;
        syncTask = SyncFromCloudAsync();
    }

    /// <summary>Compares every local and cloud slot of the signed-in player and keeps the newer copy of each.</summary>
    async Task SyncFromCloudAsync()
    {
        try
        {
            if (!IsSignedIn) return;

            Dictionary<int, SaveData> cloudSaves = await DownloadAllAsync();

            var slots = new HashSet<int>(cloudSaves.Keys);
            foreach (int slot in SaveSystem.ListSlots()) slots.Add(slot);

            bool restoredAny = false;
            foreach (int slot in slots)
            {
                cloudSaves.TryGetValue(slot, out SaveData cloud);
                SaveData local = SaveSystem.Read(slot);
                if (await SyncSlotAsync(slot, local, cloud)) restoredAny = true;
            }

            if (restoredAny && SaveManager.Instance != null) SaveManager.Instance.ReloadFromDisk();
            Debug.Log($"[Cloud] Sync finished ({slots.Count} save slot(s)).");
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Cloud] Sync failed, using the local saves: {e.Message}");
        }
        finally
        {
            syncRunning = false;
            SyncCompleted?.Invoke();
        }
    }

    /// <summary>Syncs one slot. Returns true if the cloud copy was written to disk.</summary>
    async Task<bool> SyncSlotAsync(int slot, SaveData local, SaveData cloud)
    {
        if (cloud == null)
        {
            if (local != null)
            {
                Debug.Log($"[Cloud] Slot {slot}: no cloud copy yet, uploading it.");
                await UploadDataAsync(slot, local);
            }
            return false;
        }

        DateTime cloudTime = SaveSystem.ParseSavedTime(cloud.lastSavedUtc);
        DateTime localTime = local != null ? SaveSystem.ParseSavedTime(local.lastSavedUtc) : DateTime.MinValue;

        if (local == null || cloudTime > localTime)
        {
            // Keep the cloud's timestamp so both copies match afterwards
            if (SaveSystem.Write(cloud, slot, stampTime: false))
            {
                Debug.Log($"[Cloud] Slot {slot}: cloud save is newer, restored it locally.");
                return true;
            }
            return false;
        }

        if (localTime > cloudTime)
        {
            Debug.Log($"[Cloud] Slot {slot}: local save is newer, uploading it.");
            await UploadDataAsync(slot, local);
        }
        return false;
    }

    /// <summary>Downloads every save slot the signed-in player has in the cloud.</summary>
    async Task<Dictionary<int, SaveData>> DownloadAllAsync()
    {
        var result = new Dictionary<int, SaveData>();

        var keys = await CloudSaveService.Instance.Data.Player.ListAllKeysAsync();
        var saveKeys = new HashSet<string>();
        foreach (var key in keys)
            if (key.Key.StartsWith(KeyPrefix)) saveKeys.Add(key.Key);

        if (saveKeys.Count == 0) return result;

        var items = await CloudSaveService.Instance.Data.Player.LoadAsync(saveKeys);
        foreach (var pair in items)
        {
            if (!int.TryParse(pair.Key.Substring(KeyPrefix.Length), out int slot)) continue;

            string json = pair.Value.Value.GetAs<string>();
            if (string.IsNullOrEmpty(json)) continue;

            SaveData data = JsonUtility.FromJson<SaveData>(json);
            if (data != null) result[slot] = data;
        }
        return result;
    }

    void OnLocalSaved() => _ = UploadAsync();

    /// <summary>
    /// Uploads the current slot. Waits for any running sync first, so an old local save
    /// can't overwrite newer cloud progress. If a save happens while an upload is running,
    /// one more upload runs afterwards so the cloud always ends up with the latest data.
    /// </summary>
    public async Task UploadAsync()
    {
        if (uploading) { uploadPending = true; return; }
        uploading = true;

        try
        {
            if (syncTask != null) await syncTask;

            do
            {
                uploadPending = false;

                // Offline or signed out: the local save is enough. The next sync uploads it.
                if (!IsSignedIn) return;

                await UploadDataAsync(SaveManager.Instance.CurrentSlot, SaveManager.Instance.Data);
            }
            while (uploadPending);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Cloud] Upload failed, the local save is still fine: {e.Message}");
        }
        finally
        {
            uploading = false;
        }
    }

    async Task UploadDataAsync(int slot, SaveData data)
    {
        string json = JsonUtility.ToJson(data);
        var payload = new Dictionary<string, object> { { KeyFor(slot), json } };
        await CloudSaveService.Instance.Data.Player.SaveAsync(payload);

        Debug.Log($"[Cloud] Save uploaded (slot {slot}).");
        Uploaded?.Invoke();
    }
}