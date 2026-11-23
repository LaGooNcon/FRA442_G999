using UnityEngine;
using UnityEngine.EventSystems;

public enum PlotState
{
    Empty,
    Growing,
    Ready
}

[RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
public class FarmPlot : MonoBehaviour, IPointerClickHandler
{
    [Header("Crop Settings")]
    public float growDuration = 5f;
    public int harvestYield = 1;

    [Header("Sprites (Optional)")]
    public Sprite emptySprite;
    public Sprite growingSprite;
    public Sprite readySprite;

    public PlotState CurrentState { get; private set; } = PlotState.Empty;

    private float growTimer = 0f;
    private SpriteRenderer sr;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        UpdateVisual();
    }

    private void Update()
    {
        if (CurrentState == PlotState.Growing)
        {
            growTimer += Time.deltaTime;
            if (growTimer >= growDuration)
            {
                CurrentState = PlotState.Ready;
                UpdateVisual();
            }
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (FarmManager.Instance == null) return;

        if (CurrentState == PlotState.Empty)
        {
            Plant();
        }
        else if (CurrentState == PlotState.Ready)
        {
            Harvest();
        }
    }

    // --- Public API สำหรับระบบเขียนโค้ดอัตโนมัติในเฟสถัดไป ---
    public bool Plant()
    {
        if (CurrentState != PlotState.Empty || FarmManager.Instance == null) return false;
        if (!FarmManager.Instance.TrySpendMoney(FarmManager.Instance.riceSeedCost))
        {
            Debug.Log("เงินไม่พอซื้อเมล็ดข้าว!");
            return false;
        }

        CurrentState = PlotState.Growing;
        growTimer = 0f;
        UpdateVisual();
        return true;
    }

    public bool Harvest()
    {
        if (CurrentState != PlotState.Ready || FarmManager.Instance == null) return false;

        FarmManager.Instance.AddRice(harvestYield);
        CurrentState = PlotState.Empty;
        growTimer = 0f;
        UpdateVisual();
        return true;
    }

    public bool IsReady() => CurrentState == PlotState.Ready;
    public bool IsEmpty() => CurrentState == PlotState.Empty;

    private void UpdateVisual()
    {
        if (emptySprite != null && growingSprite != null && readySprite != null)
        {
            sr.color = Color.white;
            sr.sprite = CurrentState switch
            {
                PlotState.Empty => emptySprite,
                PlotState.Growing => growingSprite,
                PlotState.Ready => readySprite,
                _ => emptySprite
            };
        }
        else
        {
            sr.color = CurrentState switch
            {
                PlotState.Empty => new Color(0.55f, 0.35f, 0.2f),
                PlotState.Growing => new Color(0.4f, 0.8f, 0.3f),
                PlotState.Ready => new Color(0.95f, 0.8f, 0.2f),
                _ => Color.white
            };
        }
    }
}