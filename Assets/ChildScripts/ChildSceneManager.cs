using System;
using System.Collections.Generic;
using Unity.VectorGraphics;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class ChildSceneManager : MonoBehaviour
{
    public enum TimeSlot
    {
        Morning, // 朝
        Day,     // 昼
        Night    // 夜
    }

    [Header("パネルを割り当て")]
    [SerializeField] private GameObject Tobirasentaku;
    [SerializeField] private GameObject Kuesutosentaku;
    [SerializeField] private GameObject Kuesutozikkou;
    [SerializeField] private GameObject Kuesutozikkouhousyu;
    [SerializeField] private GameObject Kuesutozikkousippai;
    [SerializeField] private GameObject Kyarakutahyouzi;
    [SerializeField] private GameObject Kyarakutakisekae;
    [SerializeField] private GameObject Kyarakutajenkou;

    [Header("Tobirasentaku：朝昼夜の扉ボタン（Hairu / Hairu(1) / Hairu(2)）")]
    [SerializeField] private Button hairuMorningButton;
    [SerializeField] private Button hairuDayButton;
    [SerializeField] private Button hairuNightButton;
    [SerializeField] private float lockedButtonAlpha = 0.45f;
    [SerializeField] private bool overrideHourForTest = false;
    [SerializeField][Range(0, 23)] private int testHour = 8;

    [Header("Kuesutosentaku：固定ボタン配列（自動生成を使わない場合）")]
    [SerializeField] private Button[] questSelectButtons;
    [SerializeField] private TMP_Text[] questSelectButtonTexts;

    [Header("Kuesutosentaku：スケジュール件数に合わせてボタンを自動生成する場合")]
    [SerializeField] private Transform questButtonContainer; // ボタンを並べる親（Vertical/Horizontal/Grid Layout Group付き）
    [SerializeField] private Button questButtonPrefab;       // 複製元にする1個のボタン

    [Header("API連携用：ステータス表示UI（任意）")]
    [SerializeField] private TMP_Text childNameText;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private TMP_Text expText;
    [SerializeField] private TMP_Text coinsText;

    [Header("API連携用：クエスト選択・実行・報酬表示UI（任意）")]
    [SerializeField] private TMP_Text questListSummaryText;
    [SerializeField] private TMP_Text selectedQuestTitleText; // Yarukoto を割り当て
    [SerializeField] private TMP_Text rewardPreviewText;      // Gohoubi を割り当て

    [Header("Kuesutozikkou：タイマー設定（01:00 → 00:59 形式・標準Text）")]
    [SerializeField] private Text nokorizikanText;         // nokorizikan (2) 内の標準 Text を割り当て
    [SerializeField] private float timeLimitMultiplier = 60f; // time_limit が「分」なら 60f、「秒」なら 1f
    [SerializeField] private float defaultSeconds = 60f;

    private List<QuestData> allQuests = new List<QuestData>();
    private List<QuestData> activeDoorQuests = new List<QuestData>();
    private List<Button> spawnedButtons = new List<Button>();
    private QuestData currentSelectedQuest = null;
    private string currentDoorLabel = "朝";

    private float remainingSeconds = 0f;
    private float initialSeconds = 0f;
    private bool isTimerRunning = false;

    private void Start()
    {
        ShowPanel(Tobirasentaku);
        RefreshDoorButtons();

        if (childNameText != null && !string.IsNullOrEmpty(UserSession.ChildName))
        {
            childNameText.text = UserSession.ChildName;
        }

        UpdateTimerUI(defaultSeconds);
        FetchUserStatus();
        FetchQuests();
    }

    private void Update()
    {
        if (!isTimerRunning) return;

        remainingSeconds -= Time.deltaTime;

        if (remainingSeconds <= 0f)
        {
            remainingSeconds = 0f;
            isTimerRunning = false;
            UpdateTimerUI(0f);

            ShowPanel(Kuesutozikkousippai);
            return;
        }

        UpdateTimerUI(remainingSeconds);
    }

    // ==========================================
    // 扉選択（Hairu / Hairu(1) / Hairu(2)）の時間帯制御
    // ==========================================
    public void RefreshDoorButtons()
    {
        TimeSlot currentSlot = GetCurrentTimeSlot();

        SetDoorButtonState(hairuMorningButton, currentSlot == TimeSlot.Morning);
        SetDoorButtonState(hairuDayButton, currentSlot == TimeSlot.Day);
        SetDoorButtonState(hairuNightButton, currentSlot == TimeSlot.Night);
    }

    private TimeSlot GetCurrentTimeSlot()
    {
        int hour = overrideHourForTest ? testHour : DateTime.Now.Hour;

        if (hour >= 5 && hour < 11) return TimeSlot.Morning;
        if (hour >= 11 && hour < 17) return TimeSlot.Day;
        return TimeSlot.Night;
    }

    private string GetCurrentDoorLabel()
    {
        switch (GetCurrentTimeSlot())
        {
            case TimeSlot.Morning: return "朝";
            case TimeSlot.Day: return "昼";
            default: return "夜";
        }
    }

    private void SetDoorButtonState(Button btn, bool canPress)
    {
        if (btn == null) return;

        btn.interactable = canPress;

        CanvasGroup cg = btn.GetComponent<CanvasGroup>();
        if (cg != null)
        {
            cg.alpha = canPress ? 1f : lockedButtonAlpha;
            cg.interactable = canPress;
            cg.blocksRaycasts = canPress;
        }
    }

    public void OnClickHairuMorning()
    {
        if (GetCurrentTimeSlot() != TimeSlot.Morning)
        {
            Debug.Log("[Tobirasentaku] 朝の時間帯ではないため遷移できません");
            return;
        }
        OpenQuestSelectForDoor("朝");
    }

    public void OnClickHairuDay()
    {
        if (GetCurrentTimeSlot() != TimeSlot.Day)
        {
            Debug.Log("[Tobirasentaku] 昼の時間帯ではないため遷移できません");
            return;
        }
        OpenQuestSelectForDoor("昼");
    }

    public void OnClickHairuNight()
    {
        if (GetCurrentTimeSlot() != TimeSlot.Night)
        {
            Debug.Log("[Tobirasentaku] 夜の時間帯ではないため遷移できません");
            return;
        }
        OpenQuestSelectForDoor("夜");
    }

    private void OpenQuestSelectForDoor(string doorLabel)
    {
        currentDoorLabel = doorLabel;
        ApplyQuestsToSelectScreen(doorLabel);
        ShowPanel(Kuesutosentaku);
    }

    // ==========================================
    // 現在時刻・期間・曜日に一致するスケジュールの抽出とボタン生成
    // ==========================================
    private void ApplyQuestsToSelectScreen(string doorLabel)
    {
        activeDoorQuests.Clear();
        DateTime today = DateTime.Today;

        foreach (var q in allQuests)
        {
            // 1. 時間帯（door_type）判定
            string dType = q.GetDoorType();
            if (!string.IsNullOrWhiteSpace(dType) && !IsMatchingDoor(dType, doorLabel))
                continue;

            // 2. 期間（start_date ～ end_date）判定
            if (!IsWithinDateRange(q.GetStartDate(), q.GetEndDate(), today))
                continue;

            // 3. 曜日・繰り返し（repeat_rule）判定
            if (!IsMatchingRepeatRule(q.GetRepeatRule(), today))
                continue;

            activeDoorQuests.Add(q);
        }

        // パターンA：コンテナとプレハブが設定されている場合は件数分だけボタンを動的生成
        if (questButtonContainer != null && questButtonPrefab != null)
        {
            BuildDynamicQuestButtons();
        }
        // パターンB：既存の固定ボタン配列を使う場合
        else
        {
            ApplyToFixedQuestButtons();
        }

        if (questListSummaryText != null)
        {
            if (activeDoorQuests.Count == 0)
            {
                questListSummaryText.text = $"{doorLabel}のクエストはありません";
            }
            else
            {
                string summary = "";
                for (int i = 0; i < activeDoorQuests.Count; i++)
                {
                    var q = activeDoorQuests[i];
                    summary += $"{i + 1}. {q.GetName()}（制限:{q.GetTimeLimit()}分 / コイン:{q.GetCoins()} / EXP:{q.GetExp()}）\n";
                }
                questListSummaryText.text = summary;
            }
        }
    }

    private void BuildDynamicQuestButtons()
    {
        // 前回生成したボタンを削除
        for (int i = 0; i < spawnedButtons.Count; i++)
        {
            if (spawnedButtons[i] != null)
            {
                Destroy(spawnedButtons[i].gameObject);
            }
        }
        spawnedButtons.Clear();

        // 雛形がシーン上のオブジェクトなら非表示にしておく
        if (questButtonPrefab.gameObject.scene.IsValid())
        {
            questButtonPrefab.gameObject.SetActive(false);
        }

        // 該当スケジュール件数だけボタンを生成
        for (int i = 0; i < activeDoorQuests.Count; i++)
        {
            QuestData q = activeDoorQuests[i];
            int capturedIndex = i;

            Button newBtn = Instantiate(questButtonPrefab, questButtonContainer);
            newBtn.gameObject.SetActive(true);
            newBtn.interactable = true;
            newBtn.onClick.RemoveAllListeners();
            newBtn.onClick.AddListener(() => StartQuestByIndex(capturedIndex));

            TMP_Text btnText = newBtn.GetComponentInChildren<TMP_Text>(true);
            if (btnText != null)
            {
                btnText.text = q.GetName();
            }

            spawnedButtons.Add(newBtn);
        }
    }

    private void ApplyToFixedQuestButtons()
    {
        int buttonCount = questSelectButtons != null ? questSelectButtons.Length : 0;
        for (int i = 0; i < buttonCount; i++)
        {
            Button btn = questSelectButtons[i];
            if (btn == null) continue;

            btn.onClick.RemoveAllListeners();

            if (i < activeDoorQuests.Count)
            {
                QuestData q = activeDoorQuests[i];
                int capturedIndex = i;

                btn.gameObject.SetActive(true);
                btn.interactable = true;
                btn.onClick.AddListener(() => StartQuestByIndex(capturedIndex));

                TMP_Text btnText = (questSelectButtonTexts != null && i < questSelectButtonTexts.Length && questSelectButtonTexts[i] != null)
                    ? questSelectButtonTexts[i]
                    : btn.GetComponentInChildren<TMP_Text>(true);

                if (btnText != null)
                {
                    btnText.text = q.GetName();
                }
            }
            else
            {
                btn.gameObject.SetActive(false);
            }
        }
    }

    private bool IsWithinDateRange(string startStr, string endStr, DateTime today)
    {
        if (!string.IsNullOrWhiteSpace(startStr) && DateTime.TryParse(startStr, out DateTime startDate))
        {
            if (today < startDate.Date) return false;
        }
        if (!string.IsNullOrWhiteSpace(endStr) && DateTime.TryParse(endStr, out DateTime endDate))
        {
            if (today > endDate.Date) return false;
        }
        return true;
    }

    private bool IsMatchingRepeatRule(string rule, DateTime today)
    {
        if (string.IsNullOrWhiteSpace(rule)) return true;

        string normalized = rule.Trim().ToUpper();
        if (normalized == "毎日" || normalized == "DAILY" || normalized == "EVERYDAY")
            return true;

        // MON, TUE, WED, THU, FRI, SAT, SUN の判定
        string todayCode = today.DayOfWeek.ToString().Substring(0, 3).ToUpper();
        return normalized.Contains(todayCode);
    }

    private bool IsMatchingDoor(string dbDoorType, string targetDoorLabel)
    {
        if (string.IsNullOrWhiteSpace(dbDoorType)) return false;
        string v = dbDoorType.Trim().ToLower();

        if (targetDoorLabel == "朝")
            return v == "朝" || v == "morning" || v == "asa";
        if (targetDoorLabel == "昼")
            return v == "昼" || v == "day" || v == "afternoon" || v == "hiru";
        if (targetDoorLabel == "夜")
            return v == "夜" || v == "night" || v == "yoru";

        return dbDoorType.Trim() == targetDoorLabel;
    }

    // ==========================================
    // パネル・シーン制御
    // ==========================================
    public void ShowPanel(GameObject targetPanel)
    {
        if (targetPanel != Kuesutozikkou)
        {
            isTimerRunning = false;
        }

        if (targetPanel == Tobirasentaku)
        {
            RefreshDoorButtons();
        }

        if (targetPanel == Kuesutosentaku)
        {
            // 直接 Kuesutosentaku を開いた場合も現在時間帯のスケジュールを反映
            if (string.IsNullOrEmpty(currentDoorLabel))
            {
                currentDoorLabel = GetCurrentDoorLabel();
            }
            ApplyQuestsToSelectScreen(currentDoorLabel);
        }

        if (Tobirasentaku != null) Tobirasentaku.SetActive(targetPanel == Tobirasentaku);
        if (Kuesutosentaku != null) Kuesutosentaku.SetActive(targetPanel == Kuesutosentaku);
        if (Kuesutozikkou != null) Kuesutozikkou.SetActive(targetPanel == Kuesutozikkou);
        if (Kuesutozikkouhousyu != null) Kuesutozikkouhousyu.SetActive(targetPanel == Kuesutozikkouhousyu);
        if (Kuesutozikkousippai != null) Kuesutozikkousippai.SetActive(targetPanel == Kuesutozikkousippai);
        if (Kyarakutahyouzi != null) Kyarakutahyouzi.SetActive(targetPanel == Kyarakutahyouzi);
        if (Kyarakutakisekae != null) Kyarakutakisekae.SetActive(targetPanel == Kyarakutakisekae);
        if (Kyarakutajenkou != null) Kyarakutajenkou.SetActive(targetPanel == Kyarakutajenkou);
    }

    public void StartTimer()
    {
        if (remainingSeconds <= 0f)
        {
            initialSeconds = currentSelectedQuest != null && currentSelectedQuest.GetTimeLimit() > 0
                ? currentSelectedQuest.GetTimeLimit() * timeLimitMultiplier
                : defaultSeconds;
            remainingSeconds = initialSeconds;
        }

        isTimerRunning = remainingSeconds > 0f;
        UpdateTimerUI(remainingSeconds);
    }

    public void StartTimerWithSeconds(float seconds)
    {
        initialSeconds = Mathf.Max(0f, seconds);
        remainingSeconds = initialSeconds;
        isTimerRunning = remainingSeconds > 0f;
        UpdateTimerUI(remainingSeconds);
        ShowPanel(Kuesutozikkou);
    }

    public void OpenDialog(GameObject dialogPanel)
    {
        if (dialogPanel != null) dialogPanel.SetActive(true);
    }

    public void CloseDialog(GameObject dialogPanel)
    {
        if (dialogPanel != null) dialogPanel.SetActive(false);
    }

    public void LoadSceneByName(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }

    // ==========================================
    // API 連携・クエスト実行・タイマー
    // ==========================================
    private string GetCurrentUserId()
    {
        return string.IsNullOrEmpty(UserSession.UserId) ? "U001" : UserSession.UserId;
    }

    public void FetchUserStatus()
    {
        string userId = GetCurrentUserId();
        if (ApiClient.Instance == null) return;

        StartCoroutine(ApiClient.Instance.GetRequest(
            $"/status?userId={userId}",
            onSuccess: (json) =>
            {
                UserStatusData status = JsonUtility.FromJson<UserStatusData>(json);
                if (status != null)
                {
                    if (levelText != null) levelText.text = $"Lv.{status.level}";
                    if (expText != null) expText.text = $"{status.exp} EXP";
                    if (coinsText != null) coinsText.text = $"{status.coins}";
                }
            },
            onError: (err) => Debug.LogError($"[子供] ステータス取得エラー: {err}")
        ));
    }

    public void FetchQuests()
    {
        currentDoorLabel = GetCurrentDoorLabel();
        string userId = GetCurrentUserId();

        if (ApiClient.Instance == null)
        {
            SetFallbackQuests();
            return;
        }

        StartCoroutine(ApiClient.Instance.GetRequest(
            $"/quests/scheduled?userId={userId}",
         
            onSuccess: (json) =>
            {
                string trimmed = json.Trim();
                string parseTarget = trimmed.StartsWith("[") ? "{\"items\":" + trimmed + "}" : trimmed;

                QuestListResponse res = JsonUtility.FromJson<QuestListResponse>(parseTarget);
                allQuests = res != null && res.items != null ? res.items : new List<QuestData>();

                if (allQuests.Count == 0)
                {
                    SetFallbackQuests();
                }
                else
                {
                    ApplyQuestsToSelectScreen(currentDoorLabel);
                }
            },
            onError: (err) =>
            {
                Debug.LogError($"[子供] クエスト取得エラー: {err}");
                SetFallbackQuests();
            }
        ));
    }

    private void SetFallbackQuests()
    {
        allQuests = new List<QuestData>
        {
            new QuestData { quest_id = "Q001", quest_name = "朝の掃除", time_limit = 30, reward_coins = 100, reward_exp = 50, extra_reward = "服", is_urgent = 1, door_type = "朝", repeat_rule = "MON,WED,FRI", start_date = "2026-11-01", end_date = "2026-12-31" },
            new QuestData { quest_id = "Q003", quest_name = "おふろ", time_limit = 20, reward_coins = 50, reward_exp = 30, extra_reward = "", is_urgent = 0, door_type = "昼", repeat_rule = "毎日", start_date = "2026-12-02", end_date = "2026-12-10" },
            new QuestData { quest_id = "Q001", quest_name = "朝の掃除", time_limit = 30, reward_coins = 100, reward_exp = 50, extra_reward = "服", is_urgent = 1, door_type = "昼", repeat_rule = "毎日", start_date = "2026-12-02", end_date = "2026-12-10" },
            new QuestData { quest_id = "Q002", quest_name = "はみがき", time_limit = 5, reward_coins = 20, reward_exp = 10, extra_reward = "", is_urgent = 0, door_type = "夜", repeat_rule = "毎日", start_date = "2026-11-01", end_date = "2026-12-31" }
        };
        ApplyQuestsToSelectScreen(currentDoorLabel);
    }

    public void SelectQuestByIndex(int index)
    {
        if (activeDoorQuests == null || index < 0 || index >= activeDoorQuests.Count)
        {
            Debug.LogWarning("指定された番号のクエストが存在しません");
            return;
        }

        currentSelectedQuest = activeDoorQuests[index];

        if (selectedQuestTitleText != null)
        {
            string urgentPrefix = currentSelectedQuest.GetIsUrgent() == 1 ? "【緊急】" : "";
            selectedQuestTitleText.text = $"{urgentPrefix}{currentSelectedQuest.GetName()}";
        }

        if (rewardPreviewText != null)
        {
            string rewardText = $"コイン +{currentSelectedQuest.GetCoins()} / EXP +{currentSelectedQuest.GetExp()}";
            string extra = currentSelectedQuest.GetExtra();
            if (!string.IsNullOrEmpty(extra) && extra != "NULL")
            {
                rewardText += $"\nごほうび：{extra}";
            }
            rewardPreviewText.text = rewardText;
        }

        initialSeconds = Mathf.Max(0f, currentSelectedQuest.GetTimeLimit() * timeLimitMultiplier);
        remainingSeconds = initialSeconds;
        UpdateTimerUI(remainingSeconds);
    }

    public void StartQuestByIndex(int index)
    {
        SelectQuestByIndex(index);
        if (currentSelectedQuest == null) return;

        ShowPanel(Kuesutozikkou);
        remainingSeconds = initialSeconds;
        isTimerRunning = remainingSeconds > 0f;
        UpdateTimerUI(remainingSeconds);
    }

    public void OnClickCompleteQuest()
    {
        if (!isTimerRunning && remainingSeconds <= 0f) return;

        isTimerRunning = false;
        float elapsedSeconds = Mathf.Max(0f, initialSeconds - remainingSeconds);
        int durationMinutes = Mathf.Max(1, Mathf.CeilToInt(elapsedSeconds / 60f));
        OnClickCompleteQuestWithDuration(durationMinutes);
    }

    public void OnClickCompleteQuestWithDuration(int durationMinutes)
    {
        string targetQuestId = currentSelectedQuest != null ? currentSelectedQuest.GetId() : "Q001";

        QuestLogCreateRequest req = new QuestLogCreateRequest
        {
            userId = GetCurrentUserId(),
            questId = targetQuestId,
            durationMinutes = durationMinutes
        };

        string json = JsonUtility.ToJson(req);
        StartCoroutine(ApiClient.Instance.PostRequest(
            "/logs",
            json,
            onSuccess: (responseJson) =>
            {
                Debug.Log($"[子供] クエスト完了ログ送信成功: questId={targetQuestId}");
                ShowPanel(Kuesutozikkouhousyu);
                FetchUserStatus();
            },
            onError: (err) =>
            {
                Debug.LogError($"[子供] ログ送信エラー: {err}");
                ShowPanel(Kuesutozikkousippai);
            }
        ));
    }

    private void UpdateTimerUI(float seconds)
    {
        if (nokorizikanText == null) return;

        int totalSec = Mathf.CeilToInt(seconds);
        int mins = totalSec / 60;
        int secs = totalSec % 60;
        nokorizikanText.text = $"{mins:00}:{secs:00}";
    }

    // ==========================================
    // JSON 変換用データクラス
    // ==========================================
    [System.Serializable]
    private class UserStatusData
    {
        public string userId;
        public int level;
        public int exp;
        public int coins;
    }

    [System.Serializable]
    private class QuestListResponse
    {
        public List<QuestData> items;
    }

    [System.Serializable]
    private class QuestData
    {
        public string questId;
        public string quest_id;
        public string userId;
        public string user_id;
        public string questName;
        public string quest_name;
        public int timeLimit;
        public int time_limit;
        public int rewardCoins;
        public int reward_coins;
        public int rewardExp;
        public int reward_exp;
        public string extraReward;
        public string extra_reward;
        public int isUrgent;
        public int is_urgent;
        public string illustration;
        public string color;
        public string doorType;
        public string door_type;
        public string repeatRule;
        public string repeat_rule;
        public string startDate;
        public string start_date;
        public string endDate;
        public string end_date;

        public string GetId() => !string.IsNullOrEmpty(questId) ? questId : quest_id;
        public string GetName() => !string.IsNullOrEmpty(questName) ? questName : quest_name;
        public int GetTimeLimit() => timeLimit > 0 ? timeLimit : time_limit;
        public int GetCoins() => rewardCoins > 0 ? rewardCoins : reward_coins;
        public int GetExp() => rewardExp > 0 ? rewardExp : reward_exp;
        public string GetExtra() => !string.IsNullOrEmpty(extraReward) ? extraReward : extra_reward;
        public int GetIsUrgent() => isUrgent > 0 ? isUrgent : is_urgent;
        public string GetDoorType() => !string.IsNullOrEmpty(doorType) ? doorType : door_type;
        public string GetRepeatRule() => !string.IsNullOrEmpty(repeatRule) ? repeatRule : repeat_rule;
        public string GetStartDate() => !string.IsNullOrEmpty(startDate) ? startDate : start_date;
        public string GetEndDate() => !string.IsNullOrEmpty(endDate) ? endDate : end_date;
    }

    [System.Serializable]
    private class QuestLogCreateRequest
    {
        public string userId;
        public string questId;
        public int durationMinutes;
    }
}