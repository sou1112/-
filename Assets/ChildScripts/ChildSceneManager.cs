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

    [Header("1. パネルを割り当て")]
    [SerializeField] private GameObject Tobirasentaku;
    [SerializeField] private GameObject Kuesutosentaku;
    [SerializeField] private GameObject Kuesutozikkou;
    [SerializeField] private GameObject Kuesutozikkouhousyu;
    [SerializeField] private GameObject Kuesutozikkousippai;
    [SerializeField] private GameObject Kyarakutahyouzi;
    [SerializeField] private GameObject Kyarakutakisekae;
    [SerializeField] private GameObject Kyarakutajenkou;

    [Header("2. Tobirasentaku：朝昼夜の扉ボタン")]
    [SerializeField] private Button hairuMorningButton;
    [SerializeField] private Button hairuDayButton;
    [SerializeField] private Button hairuNightButton;
    [SerializeField] private float lockedButtonAlpha = 0.45f;
    [SerializeField] private bool overrideHourForTest = false;
    [SerializeField][Range(0, 23)] private int testHour = 8;

    [Header("3. Kuesutosentaku：ボタン自動生成用（親と複製元ボタン）")]
    [SerializeField] private Transform questButtonContainer;
    [SerializeField] private Button questButtonPrefab;

    [Header("4. Kuesutosentaku：固定ボタン配列（自動生成を使わない場合のみ）")]
    [SerializeField] private Button[] questSelectButtons;
    [SerializeField] private TMP_Text[] questSelectButtonTexts;

    [Header("5. Kuesutozikkou：実行画面の枠内テキスト")]
    [SerializeField] private TMP_Text selectedQuestTitleText; // Yarukoto
    [SerializeField] private TMP_Text rewardPreviewText;      // Gohoubi
    [SerializeField] private TMP_Text nokorizikanText;        // nokorizikan (2)

    [Header("6. タイマー倍率設定（60 = 1分を60秒でカウント）")]
    [SerializeField] private float timeLimitMultiplier = 60f;
    [SerializeField] private float defaultSeconds = 60f;

    [Header("7. 右上ステータス表示UI（全画面のKoin・Reberu・Nextlevelをまとめて登録）")]
    [SerializeField] private TMP_Text childNameText;
    [SerializeField] private GameObject[] levelObjects;       // Reberu (8), Reberu (7) 等
    [SerializeField] private GameObject[] expObjects;         // Nextlevel (6), Nextlevel (5) 等
    [SerializeField] private GameObject[] expPercentObjects;  // パーセント専用テキストがある場合のみ登録（任意）
    [SerializeField] private GameObject[] coinsObjects;       // Koin (8), Koin (7) 等

    [Header("8. レベルアップ計算設定")]
    [SerializeField] private int expPerLevelMultiplier = 25; // レベル1あたりの必要経験値倍率（level × 25）
    [SerializeField] private TMP_Text housyuEarnedSummaryText;

    private List<QuestData> allQuests = new List<QuestData>();
    private List<QuestData> activeDoorQuests = new List<QuestData>();
    private List<Button> spawnedButtons = new List<Button>();
    private QuestData currentSelectedQuest = null;
    private string currentDoorLabel = "朝";

    // DBから取得した現在のステータス（exp = つぎのレベルまでの残り経験値）
    private int currentLevel = 5;
    private int remainingExpToNextLevel = 200;
    private int currentCoins = 150;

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
        UpdateStatusUI();
        FetchUserStatus();
        FetchQuests();
    }

    private void Update()
    {
        if (!isTimerRunning) return;

        remainingSeconds -= Time.deltaTime;

        // 00:00 になったらタイマーを止めて失敗ログを送信し、失敗画面へ自動遷移
        if (remainingSeconds <= 0f)
        {
            remainingSeconds = 0f;
            isTimerRunning = false;
            UpdateTimerUI(0f);

            SendFailedQuestLog();
            ShowPanel(Kuesutozikkousippai);
            return;
        }

        UpdateTimerUI(remainingSeconds);
    }

    // ==========================================
    // 全画面の右上ステータス表示を一括更新
    // ==========================================
    private void UpdateStatusUI()
    {
        int totalRequiredExp = GetRequiredExpForLevel(currentLevel);
        int earnedExp = Mathf.Clamp(totalRequiredExp - remainingExpToNextLevel, 0, totalRequiredExp);
        int expPercent = Mathf.Clamp(Mathf.RoundToInt((float)earnedExp / totalRequiredExp * 100f), 0, 100);

        SetTextToObjects(levelObjects, $"れべる Lv.{currentLevel}");
        SetTextToObjects(expObjects, $"つぎのレベルまで {remainingExpToNextLevel}");
        SetTextToObjects(expPercentObjects, $"{expPercent}%");
        SetTextToObjects(coinsObjects, $"コイン {currentCoins}");
    }

    private void SetTextToObjects(GameObject[] targets, string value)
    {
        if (targets == null) return;

        foreach (var obj in targets)
        {
            if (obj == null) continue;

            TMP_InputField inputField = obj.GetComponentInChildren<TMP_InputField>(true);
            if (inputField != null)
            {
                inputField.text = value;
                continue;
            }

            TMP_Text tmpText = obj.GetComponentInChildren<TMP_Text>(true);
            if (tmpText != null)
            {
                tmpText.text = value;
                continue;
            }

            Text legacyText = obj.GetComponentInChildren<Text>(true);
            if (legacyText != null)
            {
                legacyText.text = value;
            }
        }
    }

    // ==========================================
    // 「できた！」押下時のコイン加算＆レベル・次のレベルまで計算
    // ==========================================
    private void ApplyQuestRewardToStatus(QuestData completedQuest)
    {
        if (completedQuest == null) return;

        int gainedCoins = completedQuest.GetCoins();
        int gainedExp = completedQuest.GetExp();

        // 1. コインはそのまま加算
        currentCoins += gainedCoins;

        // 2. つぎのレベルまで - 獲得した経験値
        int expToSubtract = gainedExp;
        while (expToSubtract > 0)
        {
            if (remainingExpToNextLevel - expToSubtract > 0)
            {
                remainingExpToNextLevel -= expToSubtract;
                expToSubtract = 0;
            }
            else
            {
                // 0以下になったら余り経験値を出し、レベル+1して新しい「次のレベルまで（level × 25）」から余りを引く
                int overflowExp = expToSubtract - remainingExpToNextLevel;
                currentLevel += 1;

                remainingExpToNextLevel = GetRequiredExpForLevel(currentLevel);
                expToSubtract = overflowExp;
            }
        }

        if (housyuEarnedSummaryText != null)
        {
            string extra = completedQuest.GetExtra();
            string extraLine = (!string.IsNullOrEmpty(extra) && extra != "NULL" && extra != "null")
                ? $"\n特別ごほうび：{extra}"
                : "";
            housyuEarnedSummaryText.text = $"コイン +{gainedCoins} / EXP +{gainedExp}{extraLine}";
        }

        UpdateStatusUI();
        SaveUserStatusToDb();
    }

    private int GetRequiredExpForLevel(int level)
    {
        return Mathf.Max(1, level * expPerLevelMultiplier);
    }

    // ==========================================
    // 扉選択の時間帯制御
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
        if (GetCurrentTimeSlot() != TimeSlot.Morning) return;
        OpenQuestSelectForDoor("朝");
    }

    public void OnClickHairuDay()
    {
        if (GetCurrentTimeSlot() != TimeSlot.Day) return;
        OpenQuestSelectForDoor("昼");
    }

    public void OnClickHairuNight()
    {
        if (GetCurrentTimeSlot() != TimeSlot.Night) return;
        OpenQuestSelectForDoor("夜");
    }

    private void OpenQuestSelectForDoor(string doorLabel)
    {
        currentDoorLabel = doorLabel;
        ApplyQuestsToSelectScreen(doorLabel);
        ShowPanel(Kuesutosentaku);
    }

    // ==========================================
    // スケジュール抽出とボタン生成
    // ==========================================
    private void ApplyQuestsToSelectScreen(string doorLabel)
    {
        activeDoorQuests.Clear();
        DateTime today = DateTime.Today;

        foreach (var q in allQuests)
        {
            string dType = q.GetDoorType();
            if (!string.IsNullOrWhiteSpace(dType) && !IsMatchingDoor(dType, doorLabel))
                continue;
            if (!IsWithinDateRange(q.GetStartDate(), q.GetEndDate(), today))
                continue;
            if (!IsMatchingRepeatRule(q.GetRepeatRule(), today))
                continue;

            activeDoorQuests.Add(q);
        }

        if (questButtonContainer != null && questButtonPrefab != null)
        {
            BuildDynamicQuestButtons();
        }
        else
        {
            ApplyToFixedQuestButtons();
        }
    }

    private void BuildDynamicQuestButtons()
    {
        for (int i = 0; i < spawnedButtons.Count; i++)
        {
            if (spawnedButtons[i] != null) Destroy(spawnedButtons[i].gameObject);
        }
        spawnedButtons.Clear();

        if (questButtonPrefab.gameObject.scene.IsValid())
        {
            questButtonPrefab.gameObject.SetActive(false);
        }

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
            else
            {
                Text legacyText = newBtn.GetComponentInChildren<Text>(true);
                if (legacyText != null) legacyText.text = q.GetName();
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

                if (btnText != null) btnText.text = q.GetName();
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
        if (normalized == "毎日" || normalized == "DAILY" || normalized == "EVERYDAY") return true;
        string todayCode = today.DayOfWeek.ToString().Substring(0, 3).ToUpper();
        return normalized.Contains(todayCode);
    }

    private bool IsMatchingDoor(string dbDoorType, string targetDoorLabel)
    {
        if (string.IsNullOrWhiteSpace(dbDoorType)) return false;
        string v = dbDoorType.Trim().ToLower();
        if (targetDoorLabel == "朝") return v == "朝" || v == "morning" || v == "asa";
        if (targetDoorLabel == "昼") return v == "昼" || v == "day" || v == "afternoon" || v == "hiru";
        if (targetDoorLabel == "夜") return v == "夜" || v == "night" || v == "yoru";
        return dbDoorType.Trim() == targetDoorLabel;
    }

    // ==========================================
    // パネル切り替え
    // ==========================================
    public void ShowPanel(GameObject targetPanel)
    {
        if (targetPanel != Kuesutozikkou) isTimerRunning = false;
        if (targetPanel == Tobirasentaku) RefreshDoorButtons();
        if (targetPanel == Kuesutosentaku)
        {
            if (string.IsNullOrEmpty(currentDoorLabel)) currentDoorLabel = GetCurrentDoorLabel();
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
    // API 通信（ステータス取得・保存 / クエスト取得 / 完了・失敗ログ送信）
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
                    currentLevel = Mathf.Max(1, status.level);
                    remainingExpToNextLevel = Mathf.Max(1, status.exp);
                    currentCoins = Mathf.Max(0, status.coins);
                    UpdateStatusUI();
                }
            },
            onError: (err) => Debug.LogError($"[子供] ステータス取得エラー: {err}")
        ));
    }

    public void SaveUserStatusToDb()
    {
        if (ApiClient.Instance == null) return;

        UserStatusUpdateRequest req = new UserStatusUpdateRequest
        {
            userId = GetCurrentUserId(),
            level = currentLevel,
            exp = remainingExpToNextLevel,
            coins = currentCoins
        };

        string json = JsonUtility.ToJson(req);
        StartCoroutine(ApiClient.Instance.PostRequest(
            "/status/update",
            json,
            onSuccess: (res) => Debug.Log($"[子供] DBステータス更新成功: Lv.{currentLevel}, 次まで:{remainingExpToNextLevel}, コイン:{currentCoins}"),
            onError: (err) => Debug.LogWarning($"[子供] DBステータス更新スキップ/エラー: {err}")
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

                if (allQuests.Count == 0) SetFallbackQuests();
                else ApplyQuestsToSelectScreen(currentDoorLabel);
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
            new QuestData { quest_id = "Q001", quest_name = "朝の掃除", time_limit = 30, reward_coins = 100, reward_exp = 50, extra_reward = "服", is_urgent = 0, door_type = "朝", repeat_rule = "MON,WED,FRI", start_date = "2026-11-01", end_date = "2026-12-31" },
            new QuestData { quest_id = "Q003", quest_name = "おふろ", time_limit = 20, reward_coins = 50, reward_exp = 30, extra_reward = "", is_urgent = 0, door_type = "昼", repeat_rule = "毎日", start_date = "2026-12-02", end_date = "2026-12-10" },
            new QuestData { quest_id = "Q001", quest_name = "朝の掃除", time_limit = 30, reward_coins = 100, reward_exp = 50, extra_reward = "服", is_urgent = 0, door_type = "昼", repeat_rule = "毎日", start_date = "2026-12-02", end_date = "2026-12-10" },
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
            string urgentTag = currentSelectedQuest.GetIsUrgent() == 1 ? "【緊急】" : "";
            selectedQuestTitleText.text = $"{urgentTag}{currentSelectedQuest.GetName()}";
        }

        if (rewardPreviewText != null)
        {
            string rewardText = $"コイン +{currentSelectedQuest.GetCoins()} / EXP +{currentSelectedQuest.GetExp()}";
            string extra = currentSelectedQuest.GetExtra();
            if (!string.IsNullOrEmpty(extra) && extra != "NULL" && extra != "null")
            {
                rewardText += $"\n特別ごほうび：{extra}";
            }
            rewardPreviewText.text = rewardText;
        }

        int timeLimit = currentSelectedQuest.GetTimeLimit();
        initialSeconds = timeLimit > 0 ? timeLimit * timeLimitMultiplier : defaultSeconds;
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

    // 「できた！」ボタンを押したときの完了処理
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

        if (ApiClient.Instance == null)
        {
            ApplyQuestRewardToStatus(currentSelectedQuest);
            ShowPanel(Kuesutozikkouhousyu);
            return;
        }

        QuestLogCreateRequest req = new QuestLogCreateRequest
        {
            userId = GetCurrentUserId(),
            questId = targetQuestId,
            durationMinutes = durationMinutes,
            result = "CLEAR"
        };

        string json = JsonUtility.ToJson(req);
        StartCoroutine(ApiClient.Instance.PostRequest(
            "/logs",
            json,
            onSuccess: (responseJson) =>
            {
                Debug.Log($"[子供] クエスト完了ログ送信成功: questId={targetQuestId}");
                ApplyQuestRewardToStatus(currentSelectedQuest);
                ShowPanel(Kuesutozikkouhousyu);
            },
            onError: (err) =>
            {
                Debug.LogError($"[子供] ログ送信エラー: {err}");
                ApplyQuestRewardToStatus(currentSelectedQuest);
                ShowPanel(Kuesutozikkouhousyu);
            }
        ));
    }

    // 時間切れ（失敗）時のログ送信処理
    private void SendFailedQuestLog()
    {
        if (ApiClient.Instance == null) return;

        string targetQuestId = currentSelectedQuest != null ? currentSelectedQuest.GetId() : "Q001";
        int durationMinutes = Mathf.Max(1, Mathf.CeilToInt(initialSeconds / 60f));

        QuestLogCreateRequest req = new QuestLogCreateRequest
        {
            userId = GetCurrentUserId(),
            questId = targetQuestId,
            durationMinutes = durationMinutes,
            result = "FAILED"
        };

        string json = JsonUtility.ToJson(req);
        StartCoroutine(ApiClient.Instance.PostRequest(
            "/logs",
            json,
            onSuccess: (responseJson) =>
            {
                Debug.Log($"[子供] クエスト失敗ログ送信成功: questId={targetQuestId}");
            },
            onError: (err) =>
            {
                Debug.LogError($"[子供] 失敗ログ送信エラー: {err}");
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

    [System.Serializable]
    private class UserStatusData
    {
        public string userId;
        public int level;
        public int exp;
        public int coins;
    }

    [System.Serializable]
    private class UserStatusUpdateRequest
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
        public string scheduleId;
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
        public string result;
    }
}