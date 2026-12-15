using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Editor-only helpers. Must live in a folder named "Editor".</summary>
public static class SaveTools
{
    /// <summary>
    /// Deletes every local save slot. If Cloud Sync is on, the cloud copies come back
    /// the next time you press Play, so untick Tools/Save System/Cloud Sync for a real fresh start.
    /// </summary>
    [MenuItem("Tools/Save System/Delete All Saves")]
    static void DeleteAllSaves()
    {
        int count = SaveSystem.ListSlots().Count;
        SaveSystem.DeleteAll();
        Debug.Log($"[Save] Deleted {count} local save slot(s).");
    }

    [MenuItem("Tools/Save System/Open Save Folder")]
    static void OpenFolder()
    {
        // Select the most recent save file if there is one, otherwise just open the folder
        int recent = SaveSystem.MostRecentSlot();
        if (recent >= 0) EditorUtility.RevealInFinder(SaveSystem.PathFor(recent));
        else EditorUtility.OpenWithDefaultApp(Application.persistentDataPath);
    }

    [MenuItem("Tools/Save System/Fix Duplicate IDs In Open Scenes")]
    static void FixDuplicateIds()
    {
        var seen = new HashSet<string>();
        int fixedCount = 0;

        foreach (var p in Object.FindObjectsByType<PersistentId>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!string.IsNullOrEmpty(p.Id) && seen.Add(p.Id)) continue;

            Undo.RecordObject(p, "Regenerate PersistentId");
            p.Regenerate();
            seen.Add(p.Id);
            fixedCount++;
            Debug.Log($"[Save] New ID for {p.name}", p);
        }

        if (fixedCount > 0) EditorSceneManager.MarkAllScenesDirty();
        Debug.Log($"[Save] Fixed {fixedCount} duplicate/missing IDs.");
    }
}