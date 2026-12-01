using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseManager : MonoBehaviour
{
    public static PauseManager Instance { get; private set; }

    [Header("References")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private Button resumeButton;

    [Header("Scenes")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    public bool IsPaused { get; private set; }

    private PlayerController player;
    private PlayerControls controls;
    private bool inputWasEnabled = true;
    private float timeScaleBeforePause = 1f;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            enabled = false;
            return;
        }
        Instance = this;

        controls = new PlayerControls();

        if (pausePanel != null) pausePanel.SetActive(false);
    }

    void OnEnable()
    {
        if (controls == null) return;

        controls.Player.Pause.performed += OnPausePressed;
        controls.Player.Pause.Enable();
    }

    void OnDisable()
    {
        if (controls == null) return;

        controls.Player.Pause.performed -= OnPausePressed;
        controls.Player.Pause.Disable();
    }

    void OnDestroy()
    {
        if (Instance != this) return;
        Instance = null;

        if (IsPaused) Time.timeScale = timeScaleBeforePause;

        controls.Dispose();
    }

    // Input Callback

    void OnPausePressed(InputAction.CallbackContext context)
    {
        if (IsPaused) Resume();
        else Pause();
    }

    // Pause and Resume 

    public void Pause()
    {
        if (IsPaused) return;

        // Pausing is disabled during dialogue for now
        if (DialogueManager.Instance != null && DialogueManager.Instance.IsActive) return;

        if (player == null) player = FindAnyObjectByType<PlayerController>();

        IsPaused = true;
        timeScaleBeforePause = Time.timeScale;
        Time.timeScale = 0f;

        if (player != null)
        {
            inputWasEnabled = player.InputEnabled;
            player.SetInputEnabled(false);
        }

        if (pausePanel != null) pausePanel.SetActive(true);
        SelectResumeButton();
    }

    public void Resume()
    {
        if (!IsPaused) return;

        IsPaused = false;
        Time.timeScale = timeScaleBeforePause;

        if (pausePanel != null) pausePanel.SetActive(false);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);

        if (player != null) player.SetInputEnabled(inputWasEnabled);
    }

    // Pause Menu Buttons

    public void ExitWithoutSaving()
    {
        if (!Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
        {
            Debug.LogWarning("PauseManager: Scene '" + mainMenuSceneName + "' is not in the Build Settings.");
            return;
        }

        IsPaused = false;
        Time.timeScale = timeScaleBeforePause;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    public void SaveAndExit()
    {
        // Placeholder until saving is implemented
        Debug.Log("PauseManager: Save and Exit is not available yet.");
    }

    // Controller / Keyboard Navigation

    void SelectResumeButton()
    {
        if (EventSystem.current == null)
        {
            Debug.LogWarning("PauseManager: No EventSystem in the scene. Buttons will not respond.");
            return;
        }

        if (resumeButton == null) return;

        EventSystem.current.firstSelectedGameObject = resumeButton.gameObject;
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
    }
}
