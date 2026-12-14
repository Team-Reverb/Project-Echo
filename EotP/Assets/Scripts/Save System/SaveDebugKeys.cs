using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// TEMPORARY: for testing the save system until the main menu exists.
// F5 = New Game, F9 = Continue. Don't commit the object this is on.
public class SaveDebugKeys : MonoBehaviour
{
    [Tooltip("Exact name of your first level scene (must be in Build Profiles > Scene List).")]
    [SerializeField] private string firstLevelScene = "Level1";

    void Update()
    {
        if (NewGamePressed())
        {
            Debug.Log("[SaveDebug] New Game");
            SaveManager.Instance.NewGame(firstLevelScene);
        }

        if (ContinuePressed())
        {
            if (!SaveManager.Instance.HasSave)
            {
                Debug.LogWarning("[SaveDebug] No save yet. Rest at a checkpoint first.");
                return;
            }
            Debug.Log("[SaveDebug] Continue");
            SaveManager.Instance.Continue();
        }
    }

    // Works whether the project uses the new Input System, the old Input Manager, or both
    bool NewGamePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.f5Key.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.F5);
#endif
    }

    bool ContinuePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.F9);
#endif
    }
}