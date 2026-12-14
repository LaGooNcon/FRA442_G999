using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(BoxCollider2D))]
public class WorldActionButton : MonoBehaviour, IPointerClickHandler
{
    public SpriteRenderer backgroundRenderer;
    public TMP_Text labelText;

    private Action clickCallback;
    private bool isInteractable = true;

    public void Bind(Action onClick)
    {
        clickCallback = onClick;
    }

    public void SetState(string text, Color bgColor, Color textColor, bool interactable = true)
    {
        isInteractable = interactable;
        if (labelText != null)
        {
            labelText.text = text;
            labelText.color = textColor;
        }
        if (backgroundRenderer != null)
        {
            backgroundRenderer.color = bgColor;
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!isInteractable) return;
        if (DayCycleManager.Instance != null && !DayCycleManager.Instance.IsDayRunning) return;
        clickCallback?.Invoke();
    }
}
