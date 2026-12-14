using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Save handling for the main menu.
/// New Game makes a new save slot and opens Level Select (hook NewGame() to the New Game button).
/// Continue can only be clicked when at least one save exists. Its On Click still opens Select Save.
/// </summary>
public class MainMenuButtons : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Button continueButton;

    [Header("Scenes")]
    [SerializeField] private string firstLevelSceneName = "Level1";
    [SerializeField] private string levelSelectSceneName = "LevelSelect";

    private SceneLoader sceneLoader;

    void Start()
    {
        sceneLoader = FindAnyObjectByType<SceneLoader>();

        // Wait for the cloud sync, so saves from other PCs count before deciding on Continue
        CloudSaveManager cloud = CloudSaveManager.Instance;
        if (cloud != null && !cloud.IsSyncComplete)
        {
            SetContinueInteractable(false);
            cloud.SyncCompleted += RefreshContinue;
        }
        else
        {
            RefreshContinue();
        }
    }

    void OnDestroy()
    {
        if (CloudSaveManager.Instance != null) CloudSaveManager.Instance.SyncCompleted -= RefreshContinue;
    }

    // Hook this to the New Game button's On Click
    public void NewGame()
    {
        if (SaveManager.Instance == null)
        {
            Debug.LogWarning("MainMenuButtons: No SaveManager found.");
            return;
        }

        SaveManager.Instance.CreateNewSlot(firstLevelSceneName);

        if (sceneLoader != null) sceneLoader.LoadScene(levelSelectSceneName);
        else SceneManager.LoadScene(levelSelectSceneName);
    }

    void RefreshContinue()
    {
        SetContinueInteractable(SaveManager.Instance != null && SaveManager.Instance.HasSave);
    }

    void SetContinueInteractable(bool interactable)
    {
        if (continueButton != null) continueButton.interactable = interactable;
    }
}