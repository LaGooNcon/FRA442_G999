using System;
using UnityEngine;

public class DayCycleManager : MonoBehaviour
{
    public static DayCycleManager Instance { get; private set; }

    [Header("Day Settings")]
    [Tooltip("Real-time seconds for one full in-game day.")]
    public float dayDurationSeconds = 180f;
    public int startHour = 6;
    public int endHour = 22;

    public float HalfDaySeconds => dayDurationSeconds * 0.5f;

    public int CurrentDay { get; private set; } = 1;
    public float ElapsedDaySeconds { get; private set; } = 0f;
    public bool IsDayRunning { get; private set; } = false;

    public float NormalizedTime => dayDurationSeconds > 0f
        ? Mathf.Clamp01(ElapsedDaySeconds / dayDurationSeconds)
        : 1f;

    public string FormattedTime
    {
        get
        {
            int totalMinutes = Mathf.RoundToInt(Mathf.Lerp(startHour * 60f, endHour * 60f, NormalizedTime));
            int hours = (totalMinutes / 60) % 24;
            int minutes = totalMinutes % 60;
            return $"{hours:00}:{minutes:00}";
        }
    }

    public event Action<int> OnDayStarted;
    public event Action<int> OnDayEnded;
    public event Action OnTimeUpdated;

    private int lastDisplayedMinute = -1;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        StartDay(1);
    }

    private void Update()
    {
        if (!IsDayRunning) return;

        ElapsedDaySeconds += Time.deltaTime;

        int currentMinute = Mathf.FloorToInt(Mathf.Lerp(startHour * 60f, endHour * 60f, NormalizedTime));
        if (currentMinute != lastDisplayedMinute)
        {
            lastDisplayedMinute = currentMinute;
            OnTimeUpdated?.Invoke();
        }

        if (ElapsedDaySeconds >= dayDurationSeconds)
        {
            EndDayNow();
        }
    }

    public void StartDay(int dayNumber)
    {
        CurrentDay = Mathf.Max(1, dayNumber);
        ElapsedDaySeconds = 0f;
        lastDisplayedMinute = -1;
        IsDayRunning = true;
        Time.timeScale = 1f;

        if (FarmManager.Instance != null)
        {
            FarmManager.Instance.ResetDailyStats();
        }

        OnDayStarted?.Invoke(CurrentDay);
        OnTimeUpdated?.Invoke();
    }

    public void EndDayNow()
    {
        if (!IsDayRunning) return;

        IsDayRunning = false;
        ElapsedDaySeconds = dayDurationSeconds;
        Time.timeScale = 0f;

        OnTimeUpdated?.Invoke();
        OnDayEnded?.Invoke(CurrentDay);
    }

    public void StartNextDay()
    {
        StartDay(CurrentDay + 1);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Time.timeScale = 1f;
            Instance = null;
        }
    }
}
