using UnityEditor;
using UnityEngine;

/// <summary>
/// Adds Tools/Save System/Cloud Sync, a checkbox for turning cloud sync on or off
/// while testing in the editor. Takes effect the next time you press Play.
/// The setting is saved on this machine only, so it doesn't affect teammates or builds.
/// </summary>
public static class CloudSyncToggle
{
    const string MenuPath = "Tools/Save System/Cloud Sync";

    static bool Enabled => EditorPrefs.GetBool(CloudSaveManager.EditorSyncPrefKey, true);

    [MenuItem(MenuPath)]
    static void Toggle()
    {
        bool on = !Enabled;
        EditorPrefs.SetBool(CloudSaveManager.EditorSyncPrefKey, on);
        Menu.SetChecked(MenuPath, on);
        Debug.Log($"[Cloud] Cloud sync in the editor is now {(on ? "ON" : "OFF")}. Takes effect the next time you press Play.");
    }

    // Keeps the checkmark next to the menu item in sync with the saved setting
    [MenuItem(MenuPath, true)]
    static bool ToggleValidate()
    {
        Menu.SetChecked(MenuPath, Enabled);
        return true;
    }
}