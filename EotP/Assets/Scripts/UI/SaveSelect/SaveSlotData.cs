using System;
using UnityEngine;

[Serializable]
public class SaveSlotData
{
    // Placeholder data for now
    public string slotName = "Slot";
    [TextArea(2, 4)] public string details = "Empty";
    public bool isTestingSlot;

    // Set in code for real save files. Not shown in the Inspector.
    [NonSerialized] public bool isRealSave;
    [NonSerialized] public int slotIndex;
}