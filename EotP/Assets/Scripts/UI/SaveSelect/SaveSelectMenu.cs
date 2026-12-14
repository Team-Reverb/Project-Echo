using System;
using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

public class SaveSelectMenu : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SaveSlotUI slotPrefab;
    [SerializeField] private Transform slotContainer;
    [SerializeField] private TMP_Text messageText; // Optional

    [Header("Slots")]
    [Tooltip("Extra placeholder/testing slots shown after the real saves.")]
    [SerializeField] private SaveSlotData[] slots;

    [Header("Scenes")]
    [SerializeField] private string levelSelectSceneName = "LevelSelect";

    private SceneLoader sceneLoader;
    private SaveSlotUI firstSlot;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (sceneLoader == null) sceneLoader = FindAnyObjectByType<SceneLoader>();

        // Wait for the cloud sync so saves from other PCs show up
        CloudSaveManager cloud = CloudSaveManager.Instance;
        if (cloud != null && !cloud.IsSyncComplete)
        {
            if (messageText != null) messageText.text = "Loading saves...";
            cloud.SyncCompleted += OnSyncCompleted;
        }
        else
        {
            BuildAndSelect();
        }
    }

    void OnDestroy()
    {
        if (CloudSaveManager.Instance != null) CloudSaveManager.Instance.SyncCompleted -= OnSyncCompleted;
    }

    void OnSyncCompleted()
    {
        CloudSaveManager.Instance.SyncCompleted -= OnSyncCompleted;
        if (messageText != null) messageText.text = "";
        BuildAndSelect();
    }

    void BuildAndSelect()
    {
        BuildSlots();
        SelectFirstSlot();
    }

    void BuildSlots()
    {
        // Real saves first, one card per save file
        foreach (int slot in SaveSystem.ListSlots())
        {
            SaveData save = SaveSystem.Read(slot);
            if (save == null) continue;

            AddSlot(new SaveSlotData
            {
                slotName = $"Save {slot + 1}",
                details = Describe(save),
                isRealSave = true,
                slotIndex = slot
            });
        }

        // Then any placeholder/testing slots set in the Inspector
        if (slots != null)
        {
            foreach (SaveSlotData data in slots) AddSlot(data);
        }

        if (firstSlot == null && messageText != null)
            messageText.text = "No saves yet. Start a New Game from the main menu.";
    }

    void AddSlot(SaveSlotData data)
    {
        SaveSlotUI slot = Instantiate(slotPrefab, slotContainer);
        slot.Setup(data, OnSlotChosen);
        if (firstSlot == null) firstSlot = slot;
    }

    static string Describe(SaveData save)
    {
        TimeSpan played = TimeSpan.FromSeconds(save.playTimeSeconds);
        string playTime = $"{(int)played.TotalHours}h {played.Minutes:00}m";

        DateTime saved = SaveSystem.ParseSavedTime(save.lastSavedUtc);
        string savedText = saved == DateTime.MinValue ? "Unknown" : saved.ToLocalTime().ToString("MMM d, h:mm tt");

        return $"{save.currentLevel}\nPlay time: {playTime}\nLast saved: {savedText}";
    }

    void OnSlotChosen(SaveSlotData data)
    {
        if (data.isRealSave)
        {
            if (SaveManager.Instance == null || !SaveManager.Instance.SelectSlot(data.slotIndex))
            {
                if (messageText != null) messageText.text = "That save couldn't be loaded";
                return;
            }

            LoadLevelSelect();
            return;
        }

        if (data.isTestingSlot)
        {
            LoadLevelSelect();
            return;
        }

        // Placeholder for now
        Debug.Log("SaveSelectMenu: '" + data.slotName + "' is a placeholder until save loading is wired");
        if (messageText != null) messageText.text = "That save slot isn't available yet";
    }

    void LoadLevelSelect()
    {
        if (sceneLoader == null)
        {
            Debug.LogWarning("SaveSelectMenu: No SceneLoader in the scene");
            return;
        }

        sceneLoader.LoadScene(levelSelectSceneName);
    }

    void SelectFirstSlot()
    {
        if (EventSystem.current == null)
        {
            Debug.LogWarning("SaveSelectMenu: No EventSystem in the scene. Buttons will not respond.");
            return;
        }

        if (firstSlot == null) return;

        EventSystem.current.firstSelectedGameObject = firstSlot.Button.gameObject;
        EventSystem.current.SetSelectedGameObject(firstSlot.Button.gameObject);
    }
}