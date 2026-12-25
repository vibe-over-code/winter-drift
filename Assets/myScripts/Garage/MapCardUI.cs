using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Visual part of one map card prefab.</summary>
public sealed class MapCardUI : MonoBehaviour
{
    [SerializeField] private Image previewImage;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private GameObject selectedMarker;

    public void SetData(MapDefinition map, bool selected)
    {
        if (map == null) return;

        if (previewImage != null)
        {
            previewImage.sprite = map.preview;
            previewImage.enabled = map.preview != null;
        }

        if (titleText != null) titleText.text = map.displayName;
        if (descriptionText != null) descriptionText.text = map.description;
        SetSelected(selected);
    }

    public void SetSelected(bool selected)
    {
        if (selectedMarker != null) selectedMarker.SetActive(selected);
    }
}
