using TMPro;
using UnityEngine;

public class FarmHUD : MonoBehaviour
{
    public TMP_Text moneyText;
    public TMP_Text riceText;
    public TMP_Text eggText;

    private void OnEnable()
    {
        SubscribeToManager();
    }

    private void Start()
    {
        SubscribeToManager();
    }

    private void OnDisable()
    {
        if (FarmManager.Instance != null)
            FarmManager.Instance.OnDataChanged -= RefreshUI;
    }

    private void SubscribeToManager()
    {
        if (FarmManager.Instance == null) return;
        FarmManager.Instance.OnDataChanged -= RefreshUI;
        FarmManager.Instance.OnDataChanged += RefreshUI;
        RefreshUI();
    }

    private void RefreshUI()
    {
        var fm = FarmManager.Instance;
        if (fm == null) return;

        if (moneyText != null) moneyText.text = $"Money: ${fm.money}";
        if (riceText != null) riceText.text = $"Rice: {fm.riceCount}";
        if (eggText != null) eggText.text = $"Eggs: {fm.eggCount}";
    }

    public void OnClickSellRice()
    {
        if (FarmManager.Instance != null)
            FarmManager.Instance.SellAllRice();
    }

    public void OnClickSellEggs()
    {
        if (FarmManager.Instance != null)
            FarmManager.Instance.SellAllEggs();
    }
}