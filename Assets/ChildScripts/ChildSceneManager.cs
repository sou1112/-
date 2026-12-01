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
    [SerializeField] private GameObject Kuesutozikkousippai; // Kuesutozikkou sippai を割り当て
    [SerializeField] private GameObject Kyarakutahyouzi;
    [SerializeField] private GameObject Kyarakutakisekae;
    [SerializeField] private GameObject Kyarakutajenkou;

    [Header("Tobirasentaku：朝昼夜の扉ボタン（Hairu / Hairu(1) / Hairu(2)）")]
    [SerializeField] private Button hairuMorningButton; // Hairu（朝）
    [SerializeField] private Button hairuDayButton;     // Hairu (1)（昼）
    [SerializeField] private Button hairuNightButton;   // Hairu (2)（夜）
    [SerializeField] private float lockedButtonAlpha = 0.45f;
    [SerializeField] private bool overrideHourForTest = false;
    [SerializeField][Range(0, 23)] private int testHour = 8;

    [Header("Kuesutosentaku：時間帯別クエストを反映するボタン（任意）")]
    [SerializeField] private Button[] questSelectButtons;
    [SerializeField] private TMP_Text[] questSelectButtonTexts;

    [Header("API連携用：ステータス表示UI（任意）")]
    [SerializeField] private TMP_Text childNameText;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private TMP_Text expText;
    [SerializeField] private TMP_Text coinsText;

    [Header("API連携用：クエスト選択・実行・報酬表示UI（任意）")]
    [SerializeField] private TMP_Text questListSummaryText;
    [SerializeField] private TMP_Text selectedQuestTitleText;
    [SerializeField] private TMP_Text rewardPreviewText;

    [Header("Kuesutozikkou：タイマー設定（01:00 → 00:59 形式・標準Text）")]
    [SerializeField] private Text nokorizikanText;         // nokorizikan (2) 内の標準 Text を割り当て
    [SerializeField] private float timeLimitMultiplier = 60f; // time_limit が「分」なら 60f、「秒」なら 1f
    [SerializeField] private float defaultSeconds = 60f;      // 60秒（01:00）スタート用のフォールバック

    private List<QuestData> allQuests = new List<QuestData>();
    private List<QuestData> activeDoorQuests = new List<QuestData>();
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

            // タイマーが0になったら失敗画面へ遷移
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
        int hour = overrideHourForTest ? testHour : System.DateTime.Now.Hour;

        if (hour >= 5 && hour < 11) return TimeSlot.Morning;
        if (hour >= 11 && hour < 17) return TimeSlot.Day;
        return TimeSlot.Night;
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

    // Hairu（朝）の OnClick に設定
    public void OnClickHairuMorning()
    {
        if (GetCurrentTimeSlot() != TimeSlot.Morning)
        {
            Debug.Log("[Tobirasentaku] 朝の時間帯ではないため遷移できません");
            return;
        }
        OpenQuestSelectForDoor("朝");
    }

    // Hairu (1)（昼）の OnClick に設定
    public void OnClickHairuDay()
    {
        if (GetCurrentTimeSlot() != TimeSlot.Day)
        {
            Debug.Log("[Tobirasentaku] 昼の時間帯ではないため遷移できません");
            return;
        }
        OpenQuestSelectForDoor("昼");
    }

    // Hairu (2)（夜）の OnClick に設定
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
    // 時間帯別クエストの反映
    // ==========================================
    private void ApplyQuestsToSelectScreen(string doorLabel)
    {
        activeDoorQuests.Clear();

        foreach (var q in allQuests)
        {
            if (IsMatchingDoor(q.door_type, doorLabel))
            {
                activeDoorQuests.Add(q);
            }
        }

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

                if (questSelectButtonTexts != null && i < questSelectButtonTexts.Length && questSelectButtonTexts[i] != null)
                {
                    questSelectButtonTexts[i].text = $"{q.quest_name}\n({q.time_limit}分)";
                }
            }
            else
            {
                btn.gameObject.SetActive(false);
            }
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
                    summary += $"{i + 1}. {q.quest_name}（制限:{q.time_limit} / コイン:{q.reward_coins} / EXP:{q.reward_exp}）\n";
                }
                questListSummaryText.text = summary;
            }
        }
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
            initialSeconds = currentSelectedQuest != null && currentSelectedQuest.time_limit > 0
                ? currentSelectedQuest.time_limit * timeLimitMultiplier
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
        StartCoroutine(ApiClient.Instance.GetRequest(
            $"/status?userId={userId}",
            onSuccess: (json) =>
            {
                UserStatusData status = JsonUtility.FromJson<UserStatusData>(json);
                if (status != null)
                {
                    Debug.Log($"[子供] ステータス取得成功: Lv.{status.level}, EXP:{status.exp}, Coins:{status.coins}");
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
        string userId = GetCurrentUserId();
        StartCoroutine(ApiClient.Instance.GetRequest(
            $"/quests?userId={userId}",
            onSuccess: (json) =>
            {
                QuestListResponse res = JsonUtility.FromJson<QuestListResponse>(json);
                allQuests = res != null && res.items != null ? res.items : new List<QuestData>();
                Debug.Log($"[子供] クエスト一覧取得成功: {allQuests.Count}件");

                ApplyQuestsToSelectScreen(currentDoorLabel);
            },
            onError: (err) => Debug.LogError($"[子供] クエスト取得エラー: {err}")
        ));
    }

    public void SelectQuestByIndex(int index)
    {
        if (activeDoorQuests == null || index < 0 || index >= activeDoorQuests.Count)
        {
            Debug.LogWarning("指定された番号のクエストが存在しません");
            return;
        }

        currentSelectedQuest = activeDoorQuests[index];
        if (selectedQuestTitleText != null) selectedQuestTitleText.text = currentSelectedQuest.quest_name;
        if (rewardPreviewText != null)
        {
            rewardPreviewText.text = $"コイン +{currentSelectedQuest.reward_coins} / EXP +{currentSelectedQuest.reward_exp}";
        }

        initialSeconds = Mathf.Max(0f, currentSelectedQuest.time_limit * timeLimitMultiplier);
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

    // タイマーが0になる前に Dekita ボタンが押されたときの処理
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
        string targetQuestId = currentSelectedQuest != null ? currentSelectedQuest.quest_id : "Q001";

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
        public string quest_id;
        public string user_id;
        public string quest_name;
        public int time_limit;
        public int reward_coins;
        public int reward_exp;
        public string extra_reward;
        public int is_urgent;
        public string illustration;
        public string color;
        public string door_type;
    }

    [System.Serializable]
    private class QuestLogCreateRequest
    {
        public string userId;
        public string questId;
        public int durationMinutes;
    }
}