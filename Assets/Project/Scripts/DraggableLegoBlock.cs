using UnityEngine;
using UnityEngine.EventSystems;

public class DraggableLegoBlock : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
{
    public bool isPaletteSource = true;
    public BlockType paletteBlockType;
    public int programIndex = -1;

    private bool wasDragged = false;

    public void OnBeginDrag(PointerEventData eventData)
    {
        wasDragged = true;
        BlockCodingUI.Instance?.HandleBeginBlockDrag(this, eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        BlockCodingUI.Instance?.HandleBlockDrag(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        BlockCodingUI.Instance?.HandleEndBlockDrag(this, eventData);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (wasDragged)
        {
            wasDragged = false;
            return;
        }

        // Quick click on a palette brick also snaps it onto the end of the workspace
        if (isPaletteSource)
        {
            BlockCodingUI.Instance?.QuickAddFromPalette(paletteBlockType);
        }
    }
}
