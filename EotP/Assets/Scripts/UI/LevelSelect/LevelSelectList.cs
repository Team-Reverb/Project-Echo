using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

public class LevelSelectList : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private LevelEntryUI entryPrefab;
    [SerializeField] private Transform listContainer;
    [SerializeField] private GameObject backButton;

    [Header("Levels")]
    [Tooltip("Levels ticked Is Unlocked here are always playable. The save also unlocks its current level and any finished levels.")]
    [SerializeField] private LevelData[] levels;

    private SceneLoader sceneLoader;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (sceneLoader == null) sceneLoader = FindAnyObjectByType<SceneLoader>();

        LevelEntryUI firstPlayable = BuildList();
        SelectStartingButton(firstPlayable);
    }

    LevelEntryUI BuildList()
    {
        LevelEntryUI firstPlayable = null;

        foreach (LevelData data in levels)
        {
            // Copy so the Inspector values aren't changed at runtime
            LevelData shown = new LevelData
            {
                displayName = data.displayName,
                description = data.description,
                sceneName = data.sceneName,
                isUnlocked = data.isUnlocked || IsUnlockedInSave(data.sceneName)
            };

            LevelEntryUI entry = Instantiate(entryPrefab, listContainer);
            entry.Setup(shown, OnPlayPressed);

            if (firstPlayable == null && shown.isUnlocked) firstPlayable = entry;
        }

        return firstPlayable;
    }

    static bool IsUnlockedInSave(string sceneName)
    {
        return SaveManager.Instance != null && SaveManager.Instance.IsLevelAvailable(sceneName);
    }

    void OnPlayPressed(LevelData data)
    {
        if (!data.isUnlocked) return;

        if (sceneLoader == null)
        {
            Debug.LogWarning("LevelSelectList: No SceneLoader in the scene.");
            return;
        }

        // Scene not in the build yet: let SceneLoader show its "not available" message
        if (SaveManager.Instance == null || !Application.CanStreamedLevelBeLoaded(data.sceneName))
        {
            sceneLoader.LoadScene(data.sceneName);
            return;
        }

        // The save's current level resumes at the last checkpoint. Other levels start from the beginning.
        SaveManager.Instance.PlayLevel(data.sceneName);
    }

    void SelectStartingButton(LevelEntryUI firstPlayable)
    {
        if (EventSystem.current == null)
        {
            Debug.LogWarning("LevelSelectList: No EventSystem in the scene. Buttons will not respond.");
            return;
        }

        GameObject target = firstPlayable != null ? firstPlayable.PlayButton.gameObject : backButton;
        if (target == null) return;

        EventSystem.current.firstSelectedGameObject = target;
        EventSystem.current.SetSelectedGameObject(target);
    }
}