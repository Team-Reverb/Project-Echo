using UnityEngine;

/// <summary>
/// Stable unique ID for anything the save needs to refer to (checkpoints, arenas, pickups...).
/// Auto-generates a GUID when added in the editor. If you Ctrl+D an object, the copy keeps the
/// same ID - run Tools > Save System > Fix Duplicate IDs after duplicating stuff.
/// </summary>
[DisallowMultipleComponent]
public class PersistentId : MonoBehaviour
{
    [SerializeField] string id;
    public string Id => id;

#if UNITY_EDITOR
    void OnValidate()
    {
        if (!string.IsNullOrEmpty(id)) return;
        // Don't stamp an ID on the prefab asset itself, or every instance would share it.
        if (UnityEditor.PrefabUtility.IsPartOfPrefabAsset(this)) return;
        Regenerate();
    }

    [ContextMenu("Regenerate ID")]
    public void Regenerate()
    {
        id = System.Guid.NewGuid().ToString("N");
        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif
}