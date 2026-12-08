using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
using Unity.Services.Core;
using UnityEngine;

/// <summary>
/// Backs up the local save to Unity Cloud Save.
/// Creates itself when the game starts (like SaveManager), signs the player in
/// anonymously, and uploads the save every time SaveManager saves locally.
/// The local save file is always written first, so the game still works offline.
/// </summary>
public class CloudSaveManager : MonoBehaviour
{
    public static CloudSaveManager Instance { get; private set; }

    /// <summary>Key the save is stored under in Cloud Save (one slot for now).</summary>
    const string SaveKey = "save_slot0";

    /// <summary>Fires after a successful upload. Hook a "synced" icon to this if you want.</summary>
    public event Action Uploaded;

    public bool IsSignedIn => servicesReady && AuthenticationService.Instance.IsSignedIn;

    bool servicesReady;
    bool uploading;
    bool uploadPending;
    Task<bool> signInTask;

    // Runs after SaveManager has bootstrapped, so SaveManager.Instance exists.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("[CloudSaveManager]");
        go.AddComponent<CloudSaveManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    async void Start()
    {
        if (SaveManager.Instance != null)
            SaveManager.Instance.Saved += OnLocalSaved;
        else
            Debug.LogWarning("[Cloud] No SaveManager found, cloud backup is off.");

        await EnsureSignedIn();
    }

    void OnDestroy()
    {
        if (Instance == this && SaveManager.Instance != null)
            SaveManager.Instance.Saved -= OnLocalSaved;
    }

    // ---------- Sign-in ----------

    /// <summary>
    /// Signs in if needed. If a sign-in is already running, waits for that one
    /// instead of starting a second (UGS throws if you sign in twice at once).
    /// </summary>
    Task<bool> EnsureSignedIn()
    {
        if (IsSignedIn) return Task.FromResult(true);
        if (signInTask == null || signInTask.IsCompleted) signInTask = SignInAsync();
        return signInTask;
    }

    async Task<bool> SignInAsync()
    {
        try
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
                await UnityServices.InitializeAsync();
            servicesReady = true;

            // Anonymous sign-in: no login screen. UGS remembers this player on this PC,
            // so the same player ID comes back every launch.
            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();

            Debug.Log($"[Cloud] Signed in. Player ID: {AuthenticationService.Instance.PlayerId}");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[Cloud] Sign-in failed, playing offline: {e.Message}");
            return false;
        }
    }

    // ---------- Upload ----------

    void OnLocalSaved() => _ = UploadAsync();

    /// <summary>
    /// Uploads the current save. If a save happens while an upload is still running,
    /// one more upload runs afterwards so the cloud always ends up with the latest data.
    /// </summary>
    public async Task UploadAsync()
    {
        if (uploading) { uploadPending = true; return; }
        uploading = true;

        try
        {
            do
            {
                uploadPending = false;

                // Offline: skip. The next local save (checkpoint, arena) tries again.
                if (!await EnsureSignedIn()) return;

                string json = JsonUtility.ToJson(SaveManager.Instance.Data);
                var data = new Dictionary<string, object> { { SaveKey, json } };
                await CloudSaveService.Instance.Data.Player.SaveAsync(data);

                Debug.Log("[Cloud] Save uploaded.");
                Uploaded?.Invoke();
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
}