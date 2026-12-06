using System;
using UnityEngine;

[Serializable]
public class LevelData
{
    // Mostly placeholder data for now
    public string displayName = "Level";
    [TextArea(2, 4)] public string description;
    public string sceneName;
    public bool isUnlocked;
}
