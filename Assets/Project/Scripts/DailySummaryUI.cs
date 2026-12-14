using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class DailySummaryUI : MonoBehaviour
{
    [Header("Panel References")]
    public GameObject panelRoot;
    public TMP_Text titleText;
    public TMP_Text detailsText;
    public TMP_Text netProfitText;
    public TMP_Text balanceText;
    public Button actionButton;
    public TMP_Text actionButtonText;

    private bool isBankruptState = false;

    private void OnEnable()
    {
        SubscribeToDayCycle();
    }

    private void Start()
    {
        SubscribeToDayCycle();
        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }
    }

    private void OnDisable()
    {
        if (DayCycleManager.Instance != null)
        {
            DayCycleManager.Instance.OnDayEnded -= HandleDayEnded;
        }
    }

    private void SubscribeToDayCycle()
    {
        if (DayCycleManager.Instance == null) return;
        DayCycleManager.Instance.OnDayEnded -= HandleDayEnded;
        DayCycleManager.Instance.OnDayEnded += HandleDayEnded;
    }

    private void HandleDayEnded(int dayNumber)
    {
        if (FarmManager.Instance == null) return;

        DailySummaryData summary = FarmManager.Instance.ProcessEndOfDay(dayNumber);
        ShowSummary(summary);
    }

    public void ShowSummary(DailySummaryData summary)
    {
        isBankruptState = summary.isBankrupt;

        if (titleText != null)
        {
            titleText.text = summary.isBankrupt
                ? $"DAY {summary.dayNumber} SUMMARY - BANKRUPT"
                : $"DAY {summary.dayNumber} SUMMARY";
        }

        if (detailsText != null)
        {
            int taxPct = Mathf.RoundToInt((FarmManager.Instance != null ? FarmManager.Instance.taxRate : 0.1f) * 100f);
            string botInfo = summary.botActionsExecuted > 0 ? $" (incl. {summary.botActionsExecuted} bot tasks)" : "";
            string upgradeLine = summary.upgradeExpense > 0
                ? $"Upgrades & Livestock Bought:  -${summary.upgradeExpense}\n"
                : "";

            detailsText.text =
                $"Sales (R:{summary.riceSold} C:{summary.cornSold} D:{summary.durianSold} Egg:{summary.eggsSold} Milk:{summary.milkSold}):  +${summary.revenue}\n" +
                $"Seeds Bought ({summary.cropsPlanted} planted today):  -${summary.seedExpense}\n" +
                upgradeLine +
                $"Water Bill:  -${summary.waterBill}\n" +
                $"Electricity Bill{botInfo}:  -${summary.electricityBill}\n" +
                $"Tax ({taxPct}%):  -${summary.tax}\n" +
                $"End-of-Day Bills Deducted:  -${summary.totalEndOfDayBills}";
        }

        if (netProfitText != null)
        {
            string sign = summary.netProfit >= 0 ? "+" : "-";
            netProfitText.text = $"Operating Profit Today:  {sign}${Mathf.Abs(summary.netProfit)}";
            netProfitText.color = summary.netProfit >= 0
                ? new Color(0.35f, 0.9f, 0.45f)
                : new Color(0.95f, 0.35f, 0.35f);
        }

        if (balanceText != null)
        {
            balanceText.text = $"Remaining Balance:  ${summary.endingMoney}";
            balanceText.color = summary.isBankrupt
                ? new Color(0.95f, 0.35f, 0.35f)
                : Color.white;
        }

        if (actionButtonText != null)
        {
            actionButtonText.text = summary.isBankrupt ? "Restart Farm" : $"Start Day {summary.dayNumber + 1}";
        }

        if (panelRoot != null)
        {
            panelRoot.SetActive(true);
        }
    }

    public void OnClickActionButton()
    {
        if (isBankruptState)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }

        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }

        if (DayCycleManager.Instance != null)
        {
            DayCycleManager.Instance.StartNextDay();
        }
    }
}
