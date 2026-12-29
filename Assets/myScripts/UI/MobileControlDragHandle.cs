using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Drag handler used only while the mobile-control layout editor is open.</summary>
public sealed class MobileControlDragHandle : MonoBehaviour, IBeginDragHandler, IDragHandler
{
    private RectTransform dragArea;
    private RectTransform buttonRect;
    private int buttonIndex;
    private MobileControlsLayoutSettings owner;
    private Vector2 pointerOffset;

    public void Configure(RectTransform area, RectTransform button, int index, MobileControlsLayoutSettings settings)
    {
        dragArea = area;
        buttonRect = button;
        buttonIndex = index;
        owner = settings;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (dragArea == null || buttonRect == null) return;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                dragArea, eventData.position, eventData.pressEventCamera, out Vector2 point))
            pointerOffset = buttonRect.anchoredPosition - point;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (dragArea == null || buttonRect == null || owner == null) return;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                dragArea, eventData.position, eventData.pressEventCamera, out Vector2 point)) return;
        owner.OnButtonDragged(buttonIndex, point + pointerOffset);
    }
}
