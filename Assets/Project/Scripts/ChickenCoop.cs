using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(BoxCollider2D))]
public class ChickenCoop : MonoBehaviour, IPointerClickHandler
{
    [Header("Egg Production")]
    public float secondsPerEgg = 3f;
    public int maxEggs = 10;

    [Header("World Display (Optional)")]
    public TMP_Text eggCountLabel;

    private int storedEggs = 0;
    private float timer = 0f;

    private void Start()
    {
        UpdateLabel();
    }

    private void Update()
    {
        if (storedEggs >= maxEggs) return;

        timer += Time.deltaTime;
        if (timer >= secondsPerEgg)
        {
            timer = 0f;
            storedEggs++;
            UpdateLabel();
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        CollectEggs();
    }

    // --- Public API สำหรับเครื่องเก็บไข่อัตโนมัติ ---
    public int GetEggCount()
    {
        return storedEggs;
    }

    public int CollectEggs()
    {
        if (storedEggs <= 0 || FarmManager.Instance == null) return 0;

        int collected = storedEggs;
        storedEggs = 0;
        FarmManager.Instance.AddEggs(collected);
        UpdateLabel();
        return collected;
    }

    private void UpdateLabel()
    {
        if (eggCountLabel != null)
        {
            eggCountLabel.text = $"Eggs: {storedEggs}/{maxEggs}";
        }
    }
}