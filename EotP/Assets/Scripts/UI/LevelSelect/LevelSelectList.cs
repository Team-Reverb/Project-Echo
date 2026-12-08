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
            LevelEntryUI entry = Instantiate(entryPrefab, listContainer);
            entry.Setup(data, OnPlayPressed);

            if (firstPlayable == null && data.isUnlocked) firstPlayable = entry;
        }

        return firstPlayable;
    }

    void OnPlayPressed(LevelData data)
    {
        if (!data.isUnlocked) return;

        if (sceneLoader == null)
        {
            Debug.LogWarning("LevelSelectList: No SceneLoader in the scene.");
            return;
        }

        sceneLoader.LoadScene(data.sceneName);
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
