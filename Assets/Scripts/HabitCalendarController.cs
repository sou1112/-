using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;

public class HabitCalendarController : MonoBehaviour
{
    [Header("ヘッダーUI")]
    [SerializeField] private TextMeshProUGUI monthTitleText;
    [SerializeField] private Button prevMonthButton;
    [SerializeField] private Button nextMonthButton;

    [Header("カレンダーの親")]
    [SerializeField] private Transform calendarGridParent;

    [Header("スタンプ画像（インスペクターで割り当て）")]
    [SerializeField] private Sprite starSprite;      // 全クリア時の★マーク画像
    [SerializeField] private Sprite coragonSprite;   // 失敗がある日のコラゴン画像

    [Header("下部メッセージUI（任意：割り当てると自動更新）")]
    [SerializeField] private TextMeshProUGUI currentStreakText;  // 例: 現在の★連続記録：2日
    [SerializeField] private TextMeshProUGUI maxStreakText;      // 例: 最高★連続記録：3日
    [SerializeField] private TextMeshProUGUI completedTasksText; // 例: 完了したタスク\n・あさの じゅんび

    [Header("文字色・背景色の設定")]
    [SerializeField] private Color currentMonthTextColor = Color.black;
    [SerializeField] private Color otherMonthTextColor = new Color(0.6f, 0.6f, 0.6f, 1f);
    [SerializeField] private Color todayBackgroundColor = new Color(1f, 0.95f, 0.7f, 1f);
    [SerializeField] private Color selectedBackgroundColor = new Color(0.82f, 0.92f, 1f, 1f);
    [SerializeField] private Color normalBackgroundColor = new Color(0.96f, 0.95f, 0.9f, 1f);

    public UnityEvent<DateTime> onDateSelected;

    // 日付ごとの結果状態（0:記録なし, 1:全クリア(★), 2:失敗あり(コラゴン)）
    private Dictionary<DateTime, int> dailyStatusMap = new Dictionary<DateTime, int>();
    // 日付ごとの完了クエスト名リスト
    private Dictionary<DateTime, List<string>> dailyCompletedTitles = new Dictionary<DateTime, List<string>>();

    private DateTime currentDisplayMonth;
    private DateTime selectedDate;

    private void Start()
    {
        DateTime now = DateTime.Now;
        currentDisplayMonth = new DateTime(now.Year, now.Month, 1);
        selectedDate = DateTime.Today;

        prevMonthButton.onClick.AddListener(() => ChangeMonth(-1));
        nextMonthButton.onClick.AddListener(() => ChangeMonth(1));

        UpdateCalendar();
    }

    public void ChangeMonth(int deltaMonths)
    {
        currentDisplayMonth = currentDisplayMonth.AddMonths(deltaMonths);
        UpdateCalendar();
    }

    /// <summary>
    /// ParentSceneManager からログ取得・承認・却下後に呼び出してカレンダーを更新する
    /// </summary>
    /// <summary>
    /// ParentSceneManager からログ取得・承認・却下後に呼び出してカレンダーを更新する
    /// </summary>
    public void SetLogRecords(Dictionary<DateTime, int> statusMap, Dictionary<DateTime, List<string>> completedTitles)
    {
        dailyStatusMap = statusMap ?? new Dictionary<DateTime, int>();
        dailyCompletedTitles = completedTitles ?? new Dictionary<DateTime, List<string>>();

        UpdateStreakTexts();
        UpdateCompletedTasksDisplay(DateTime.Today); // 下部は常に「今日」の完了タスクを表示
        UpdateCalendar();
    }

    public void UpdateCalendar()
    {
        monthTitleText.text = $"{currentDisplayMonth.Year}年{currentDisplayMonth.Month}月";

        DateTime firstDayOfMonth = new DateTime(currentDisplayMonth.Year, currentDisplayMonth.Month, 1);
        int startOffset = (int)firstDayOfMonth.DayOfWeek;
        DateTime gridStartDate = firstDayOfMonth.AddDays(-startOffset);

        DateTime today = DateTime.Today;
        int cellCount = calendarGridParent.childCount;

        for (int i = 0; i < cellCount; i++)
        {
            Transform cellTransform = calendarGridParent.GetChild(i);
            DateTime cellDate = gridStartDate.AddDays(i);
            bool isCurrentMonth = (cellDate.Month == currentDisplayMonth.Month);
            bool isToday = (cellDate.Date == today);
            bool isSelected = (cellDate.Date == selectedDate.Date);

            TextMeshProUGUI dayText = cellTransform.GetComponentInChildren<TextMeshProUGUI>();
            if (dayText != null)
            {
                dayText.text = cellDate.Day.ToString();
                dayText.color = isCurrentMonth ? currentMonthTextColor : otherMonthTextColor;
            }

            Image cellBg = cellTransform.GetComponent<Image>();
            if (cellBg != null)
            {
                if (isToday) cellBg.color = todayBackgroundColor;
                else if (isSelected) cellBg.color = selectedBackgroundColor;
                else cellBg.color = normalBackgroundColor;
            }

            // マス右下にスタンプ用 Image を自動生成または取得して表示切り替え
            Image stampImg = GetOrCreateStampImage(cellTransform);
            if (isCurrentMonth && dailyStatusMap.TryGetValue(cellDate.Date, out int status))
            {
                if (status == 2 && coragonSprite != null)
                {
                    stampImg.sprite = coragonSprite;
                    stampImg.enabled = true;
                }
                else if (status == 1 && starSprite != null)
                {
                    stampImg.sprite = starSprite;
                    stampImg.enabled = true;
                }
                else
                {
                    stampImg.enabled = false;
                }
            }
            else
            {
                stampImg.enabled = false;
            }

            Button cellButton = cellTransform.GetComponent<Button>();
            if (cellButton != null)
            {
                cellButton.onClick.RemoveAllListeners();
                cellButton.onClick.AddListener(() => OnCellClicked(cellDate));
            }
        }
    }

    // DayCell の子にスタンプ用 Image が無ければ自動作成する（35マス手作業不要）
    private Image GetOrCreateStampImage(Transform cellTransform)
    {
        Transform existing = cellTransform.Find("StatusStamp");
        if (existing != null)
        {
            return existing.GetComponent<Image>();
        }

        GameObject stampObj = new GameObject("StatusStamp", typeof(RectTransform), typeof(Image));
        stampObj.transform.SetParent(cellTransform, false);

        RectTransform rt = stampObj.GetComponent<RectTransform>();
        // 右下に配置（スライド14のレイアウト準拠）
        rt.anchorMin = new Vector2(1f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = new Vector2(-6f, 6f);
        rt.sizeDelta = new Vector2(58f, 58f);

        Image img = stampObj.GetComponent<Image>();
        img.preserveAspect = true;
        img.raycastTarget = false; // マス自体のボタンクリックを邪魔しない
        img.enabled = false;
        return img;
    }

    private void OnCellClicked(DateTime clickedDate)
    {
        selectedDate = clickedDate.Date;
        Debug.Log($"選択された日付: {selectedDate:yyyy/MM/dd}");

        if (clickedDate.Month != currentDisplayMonth.Month || clickedDate.Year != currentDisplayMonth.Year)
        {
            currentDisplayMonth = new DateTime(clickedDate.Year, clickedDate.Month, 1);
        }

        UpdateCalendar();
        onDateSelected?.Invoke(selectedDate); // ParentLogDetailPanel を開くイベントを発火
    }

    // 選択された日の「完了したタスク」を右下に表示
    private void UpdateCompletedTasksDisplay(DateTime date)
    {
        if (completedTasksText == null) return;

        if (dailyCompletedTitles.TryGetValue(date.Date, out List<string> titles) && titles.Count > 0)
        {
            completedTasksText.text = "完了したタスク\n・" + string.Join("\n・", titles);
        }
        else
        {
            completedTasksText.text = "完了したタスク\n・なし";
        }
    }

    // ★（全クリア日）の連続記録を計算して表示
    private void UpdateStreakTexts()
    {
        List<DateTime> starDays = new List<DateTime>();
        foreach (var kvp in dailyStatusMap)
        {
            if (kvp.Value == 1) starDays.Add(kvp.Key.Date);
        }
        starDays.Sort();

        int maxStreak = 0;
        int tempStreak = 0;
        DateTime? prevDate = null;

        foreach (DateTime d in starDays)
        {
            if (prevDate.HasValue && (d - prevDate.Value).TotalDays == 1)
            {
                tempStreak++;
            }
            else
            {
                tempStreak = 1;
            }
            if (tempStreak > maxStreak) maxStreak = tempStreak;
            prevDate = d;
        }

        // 現在の連続記録（今日または昨日から遡って連続している★日数）
        int currentStreak = 0;
        DateTime checkDay = dailyStatusMap.ContainsKey(DateTime.Today) ? DateTime.Today : DateTime.Today.AddDays(-1);
        while (dailyStatusMap.TryGetValue(checkDay, out int st) && st == 1)
        {
            currentStreak++;
            checkDay = checkDay.AddDays(-1);
        }

        if (currentStreakText != null) currentStreakText.text = $"現在の★連続記録：{currentStreak}日";
        if (maxStreakText != null) maxStreakText.text = $"最高★連続記録：{maxStreak}日";
    }
}