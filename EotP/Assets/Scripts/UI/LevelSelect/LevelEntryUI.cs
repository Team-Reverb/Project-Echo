using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LevelEntryUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private Button playButton;

    public Button PlayButton => playButton;

    public void Setup(LevelData data, Action<LevelData> onPlay)
    {
        bool locked = !data.isUnlocked;

        nameText.text = locked ? "???" : data.displayName;
        descriptionText.text = locked ? "???" : data.description;
        playButton.interactable = !locked;

        playButton.onClick.RemoveAllListeners();
        playButton.onClick.AddListener(() => onPlay?.Invoke(data));
    }
}
