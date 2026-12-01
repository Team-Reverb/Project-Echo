using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Editor-only helpers. Must live in a folder named "Editor".</summary>
public static class SaveTools
{
    [MenuItem("Tools/Save System/Delete Save")]
    static void DeleteSave()
    {
        SaveSystem.Delete(0);
        Debug.Log("[Save] Save deleted.");
    }

    [MenuItem("Tools/Save System/Open Save Folder")]
    static void OpenFolder() => EditorUtility.RevealInFinder(SaveSystem.PathFor(0));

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