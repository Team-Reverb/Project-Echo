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
    [SerializeField] private SaveSlotData[] slots;

    [Header("Scenes")]
    [SerializeField] private string levelSelectSceneName = "LevelSelect";

    private SceneLoader sceneLoader;
    private SaveSlotUI firstSlot;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (sceneLoader == null) sceneLoader = FindAnyObjectByType<SceneLoader>();

        BuildSlots();
        SelectFirstSlot();
    }

    void BuildSlots()
    {
        foreach (SaveSlotData data in slots)
        {
            SaveSlotUI slot = Instantiate(slotPrefab, slotContainer);
            slot.Setup(data, OnSlotChosen);
            if (firstSlot == null) firstSlot = slot;
        }
    }

    void OnSlotChosen(SaveSlotData data)
    {
        if (data.isTestingSlot)
        {
            if (sceneLoader == null)
            {
                Debug.LogWarning("SaveSelectMenu: No SceneLoader in the scene");
                return;
            }

            sceneLoader.LoadScene(levelSelectSceneName);
            return;
        }

        // Placeholder for now
        Debug.Log("SaveSelectMenu: '" + data.slotName + "' is a placeholder until save loading is wired");
        if (messageText != null) messageText.text = "That save slot isn't available yet";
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
