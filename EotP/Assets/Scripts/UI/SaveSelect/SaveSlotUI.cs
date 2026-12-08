using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SaveSlotUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text slotNameText;
    [SerializeField] private TMP_Text detailsText;

    public Button Button => button;

    void Reset()
    {
        button = GetComponent<Button>();
    }

    public void Setup(SaveSlotData data, Action<SaveSlotData> onSelected)
    {
        slotNameText.text = data.slotName;
        detailsText.text = data.details;

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => onSelected?.Invoke(data));
    }
}
