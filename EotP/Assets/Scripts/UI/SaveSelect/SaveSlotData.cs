using System;
using UnityEngine;

[Serializable]
public class SaveSlotData
{
    // Placeholder data for now
    public string slotName = "Slot";
    [TextArea(2, 4)] public string details = "Empty";
    public bool isTestingSlot;
}
