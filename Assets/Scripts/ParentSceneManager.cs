using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class ParentSceneManager : MonoBehaviour
{
    [Header("7つのパネルを割り当て")]
    [SerializeField] private GameObject parentHomeCalenderPanel;
    [SerializeField] private GameObject parentLogDetailPanel;
    [SerializeField] private GameObject parentQuestApprovePanel;
    [SerializeField] private GameObject parentTimeZoneSetPanel;
    [SerializeField] private GameObject parentQuestEditPanel;
    [SerializeField] private GameObject parentDailyQuestSelectPanel;
    [SerializeField] private GameObject parentQuestListPanel;

    [Header("API連携用：クエストログ動的生成UI")]
    [SerializeField] private Transform questLogContent;   // QuestLogPanel を割り当て
    [SerializeField] private GameObject logAreaPrefab;    // プレハブ化した LogArea を割り当て

    [Header("API連携用：クエスト一覧・ログ表示（任意・デバッグ/画面表示用）")]
    [SerializeField] private TMP_Text questListSummaryText;   // クエスト一覧をテキスト表示する場合
    [SerializeField] private TMP_Text unapprovedLogText;      // 未承認ログ一覧をテキスト表示する場合

    [Header("API連携用：クエスト新規作成・編集入力UI")]
    [SerializeField] private TMP_Text editAreaTitleText;          // AreaTitleText（「クエスト新規作成」/「既存クエスト編集」）
    [SerializeField] private TMP_InputField questTitleInput;      // QuestNameInput
    [SerializeField] private TMP_InputField questDescriptionInput;// QuestDescriptionInput (1)
    [SerializeField] private TMP_InputField timeLimitInput;       // TimeLimitInput
    [SerializeField] private TMP_Dropdown repeatDropdown;         // RepeatDropDown
    [SerializeField] private TMP_InputField startDateInput;       // StartDateInput
    [SerializeField] private TMP_InputField endDateInput;         // EndDateInput
    [SerializeField] private TMP_Dropdown questTypeDropdown;      // QuestTypeDropdown（朝・昼・夜）
    [SerializeField] private TMP_Dropdown illustDropdown;         // IllustDropDown
    [SerializeField] private TMP_Text illustLabelText;            // IllustLabel（任意：未設定でも自動検索して「アイコン」に変更）
    [SerializeField] private TMP_Dropdown colorDropdown;          // ColorDropDown
    [SerializeField] private TMP_InputField rewardCoinsInput;     // GetCoinInput
    [SerializeField] private TMP_InputField rewardExpInput;       // GetExpInput
    [SerializeField] private TMP_InputField extraRewardInput;     // ExtraRewardInput
    [SerializeField] private TMP_Dropdown notificationDropdown;   // NotificationDropDown
    [SerializeField] private Toggle emergencyFlagToggle;          // EmergencyFlagToggle
    [SerializeField] private Button leftActionButton;             // DeleteButton（「キャンセル」/「削除」）
    [SerializeField] private Button rightActionButton;            // CompleteButton（「作成」/「更新」）
    [SerializeField] private TMP_Text saveFeedbackText;

    private string editingScheduleId = ""; // 空なら新規作成モード、値が入っていれば既存編集モード

    // ==========================================
    // フィールド欄に追加
    // ==========================================
    [Header("API連携用：クエスト承認パネルUI")]
    [SerializeField] private TMP_Text approveDateText;   // ParentQuestApprovePanel > MainArea > DateText
    [SerializeField] private TMP_Text approveLogText;    // ParentQuestApprovePanel > MainArea > LogText

    [Header("API連携用：習慣カレンダー")]
    [SerializeField] private HabitCalendarController habitCalendarController;
    [SerializeField] private HabitCalendarController editScreenCalendarController; // ← この1行を追加

    [Header("API連携用：日付別詳細記録パネル（ParentLogDetailPanel）")]
    [SerializeField] private TMP_Text detailHeaderDateText;     // HeaderArea > Text (TMP)
    [SerializeField] private TMP_Text detailMorningDoorText;    // MorningLogArea > DoorNameText
    [SerializeField] private TMP_Text detailMorningLogText;     // MorningLogArea > LogText
    [SerializeField] private TMP_Text detailAfternoonDoorText;  // AfternoonLogArea > DoorNameText
    [SerializeField] private TMP_Text detailAfternoonLogText;   // AfternoonLogArea > LogText
    [SerializeField] private TMP_Text detailNightDoorText;      // NightLogArea > DoorNameText
    [SerializeField] private TMP_Text detailNightLogText;       // NightLogArea > LogText
    [SerializeField] private TMP_Text detailNoteText;           // NoteArea > Text (TMP)

    [Header("API連携用：編集クエスト選択ダイアログ（ParentDailyQuestSelectPanel）")]
    [SerializeField] private TMP_Text dailySelectHeaderDateText;     // HeaderArea > Text (TMP)
    [SerializeField] private Transform dailySelectMorningArea;     // QuestSelectArea > MorningLogArea
    [SerializeField] private Toggle dailySelectMorningToggleTemp;  // MorningLogArea > Toggle（雛形）
    [SerializeField] private Transform dailySelectAfternoonArea;   // QuestSelectArea > AfternoonLogArea
    [SerializeField] private Toggle dailySelectAfternoonToggleTemp;// AfternoonLogArea > Toggle（雛形）
    [SerializeField] private Transform dailySelectNightArea;       // QuestSelectArea > NightLogArea
    [SerializeField] private Toggle dailySelectNightToggleTemp;    // NightLogArea > Toggle（雛形）

    [Header("API連携用：クエスト一覧画面（ParentQuestListPanel）")]
    [SerializeField] private Transform questListTableParent;     // QuestTable
    [SerializeField] private GameObject questListRowTemplate;     // QuestRow（雛形）
    [SerializeField] private Button questListDeleteModeButton;    // HeaderArea内の「一覧から削除」ボタン

    [Header("API連携用：時間帯設定（ParentTimeZoneSetPanel）")]
    [SerializeField] private TMP_InputField morningStartInput;    // MorningArea > InputField (TMP)
    [SerializeField] private TMP_InputField afternoonStartInput;  // AfternoonArea > InputField (TMP)
    [SerializeField] private TMP_InputField nightStartInput;      // NightArea > InputField (TMP)
    [SerializeField] private Button timeZoneSaveButton;           // ChangeButton
    [SerializeField] private Button timeZoneCloseButton;          // HeaderArea > CloseButton

    private bool isQuestListDeleteMode = false;
    private List<GameObject> spawnedQuestListRows = new List<GameObject>();
    private List<Button> spawnedQuestListDeleteButtons = new List<Button>();

    private System.DateTime selectedEditDate;
    private string selectedQuestIdForEdit = "";
    private List<Toggle> spawnedDailyToggles = new List<Toggle>();

    // 取得したデータの保持リスト（承認や編集で参照）
    private List<QuestData> cachedQuests = new List<QuestData>();
    private List<QuestData> cachedScheduledQuests = new List<QuestData>(); // ← 追加
    private List<QuestLogData> cachedLogs = new List<QuestLogData>();
    private string selectedLogIdForApproval = "";

    private void Start()
    {
        SetupIconDropdown();
        // ゲーム開始時はホーム画面を表示
        ShowPanel(parentHomeCalenderPanel);

        // 先にクエスト一覧を取得し、完了後にログ一覧を取得（questId→タイトル変換のため）
        FetchQuestsAndLogs();

        if (habitCalendarController != null)
        {
            habitCalendarController.onDateSelected.AddListener(OpenLogDetailForDate);
        }

        if (editScreenCalendarController != null)
        {
            editScreenCalendarController.onDateSelected.AddListener(OpenDailyQuestSelectForDate);
        }
    }

    // パネル切り替え用（他を全部隠して指定した1枚だけ出す）
    public void ShowPanel(GameObject targetPanel)
    {
        parentHomeCalenderPanel.SetActive(false);
        parentLogDetailPanel.SetActive(false);
        parentQuestApprovePanel.SetActive(false);
        parentTimeZoneSetPanel.SetActive(false);
        parentQuestEditPanel.SetActive(false);
        parentDailyQuestSelectPanel.SetActive(false);
        parentQuestListPanel.SetActive(false);

        if (targetPanel != null)
        {
            targetPanel.SetActive(true);
        }
    }

    // ダイアログ用（後ろの画面を残したまま上に重ねて出す）
    public void OpenDialog(GameObject dialogPanel)
    {
        if (dialogPanel != null) dialogPanel.SetActive(true);
    }

    public void CloseDialog(GameObject dialogPanel)
    {
        if (dialogPanel != null) dialogPanel.SetActive(false);
    }

    // シーン移動用（共通シーンへ戻る）
    public void LoadSceneByName(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }

    // ==========================================
    // ここから API 連携メソッド
    // ==========================================

    private string GetCurrentUserId()
    {
        // 単体テスト時（共通シーンを通らず再生した場合）はサンプルID U001 を使用
        return string.IsNullOrEmpty(UserSession.UserId) ? "U001" : UserSession.UserId;
    }

    // クエスト一覧 ➔ スケジュール一覧 ➔ ログ一覧の順で取得
    public void FetchQuestsAndLogs()
    {
        string userId = GetCurrentUserId();
        StartCoroutine(ApiClient.Instance.GetRequest(
            $"/quests?userId={userId}",
            onSuccess: (json) =>
            {
                QuestListResponse res = JsonUtility.FromJson<QuestListResponse>(json);
                cachedQuests = res != null && res.items != null ? res.items : new List<QuestData>();
                Debug.Log($"[保護者] クエスト一覧取得成功: {cachedQuests.Count}件");
                UpdateQuestSummaryText();

                // 続けて編集画面用のスケジュール一覧を取得
                FetchScheduledQuests(() => FetchLogs());
            },
            onError: (err) =>
            {
                Debug.LogError($"[保護者] クエスト取得エラー: {err}");
                FetchScheduledQuests(() => FetchLogs());
            }
        ));
    }

    // 編集画面用：スケジュール一覧を取得（GET /api/quests/scheduled?userId=...）
    public void FetchScheduledQuests(System.Action onComplete = null)
    {
        string userId = GetCurrentUserId();
        StartCoroutine(ApiClient.Instance.GetRequest(
            $"/quests/scheduled?userId={userId}",
            onSuccess: (json) =>
            {
                QuestListResponse res = JsonUtility.FromJson<QuestListResponse>(json);
                cachedScheduledQuests = res != null && res.items != null ? res.items : new List<QuestData>();
                Debug.Log($"[保護者] スケジュール一覧取得成功: {cachedScheduledQuests.Count}件");
                onComplete?.Invoke();
            },
            onError: (err) =>
            {
                Debug.LogError($"[保護者] スケジュール取得エラー: {err}");
                onComplete?.Invoke();
            }
        ));
    }

    // 1. クエスト一覧を取得（GET /api/quests?userId=...）
    public void FetchQuests()
    {
        string userId = GetCurrentUserId();
        StartCoroutine(ApiClient.Instance.GetRequest(
            $"/quests/scheduled?userId={userId}",
            onSuccess: (json) =>
            {
                QuestListResponse res = JsonUtility.FromJson<QuestListResponse>(json);
                cachedQuests = res != null && res.items != null ? res.items : new List<QuestData>();
                Debug.Log($"[保護者] クエスト一覧取得成功: {cachedQuests.Count}件");
                UpdateQuestSummaryText();
                FetchLogs(); // ← この1行を追加（クエスト名一覧の取得完了後にログとカレンダーを描画する）
            },
            onError: (err) => Debug.LogError($"[保護者] クエスト取得エラー: {err}")
        ));
    }

    private void UpdateQuestSummaryText()
    {
        if (questListSummaryText == null) return;
        string display = "";
        foreach (var q in cachedQuests)
        {
            string title = GetQuestTitleById(q.questId);
            display += $"・{title}（コイン:{q.rewardCoins} / EXP:{q.rewardExp}）\n";
        }
        questListSummaryText.text = string.IsNullOrEmpty(display) ? "登録されたクエストはありません" : display;
    }

    // 2. クエストログ一覧を取得（GET /api/logs?userId=...）
    public void FetchLogs()
    {
        string userId = GetCurrentUserId();
        StartCoroutine(ApiClient.Instance.GetRequest(
            $"/logs?userId={userId}",
            onSuccess: (json) =>
            {
                QuestLogListResponse res = JsonUtility.FromJson<QuestLogListResponse>(json);
                cachedLogs = res != null && res.items != null ? res.items : new List<QuestLogData>();
                Debug.Log($"[保護者] ログ一覧取得成功: {cachedLogs.Count}件");

                selectedLogIdForApproval = "";
                string display = "";
                foreach (var log in cachedLogs)
                {
                    string status = log.parentApprovalStatus ? "【承認済】" : "【未承認】";
                    display += $"{status} {log.executedAt} (クエストID: {log.questId})\n";

                    if (!log.parentApprovalStatus && string.IsNullOrEmpty(selectedLogIdForApproval))
                    {
                        selectedLogIdForApproval = log.logId;
                    }
                }

                if (unapprovedLogText != null)
                {
                    unapprovedLogText.text = string.IsNullOrEmpty(display) ? "クエスト履歴はありません" : display;
                }

                // 画面右側の QuestLogPanel 内にログ行を動的生成
                RenderQuestLogList();
                UpdateCalendarFromLogs();
            },
            onError: (err) => Debug.LogError($"[保護者] ログ取得エラー: {err}")
        ));
    }

    // ログ一覧とクエスト予定を集計して各カレンダーへ渡す
    private void UpdateCalendarFromLogs()
    {
        // 1. ホーム画面用：過去の実行ログ集計（0:記録なし, 1:全クリア(★), 2:失敗あり(コラゴン)）
        var statusMap = new Dictionary<System.DateTime, int>();
        var completedTitles = new Dictionary<System.DateTime, List<string>>();

        foreach (var log in cachedLogs)
        {
            if (string.IsNullOrEmpty(log.executedAt)) continue;
            if (!System.DateTime.TryParse(log.executedAt, out System.DateTime dt)) continue;

            System.DateTime dateKey = dt.Date;
            bool isFailed = string.Equals(log.result, "FAILED", System.StringComparison.OrdinalIgnoreCase);

            if (isFailed)
            {
                // 1件でも FAILED があればその日はコラゴン（2）確定
                statusMap[dateKey] = 2;
            }
            else
            {
                // まだ失敗が記録されていなければ★（1）にする
                if (!statusMap.ContainsKey(dateKey))
                {
                    statusMap[dateKey] = 1;
                }

                // 完了したタスク名リストに追加（同じクエストの重複は除外）
                if (!completedTitles.ContainsKey(dateKey))
                {
                    completedTitles[dateKey] = new List<string>();
                }
                string title = GetQuestTitleById(log.questId);
                if (!completedTitles[dateKey].Contains(title))
                {
                    completedTitles[dateKey].Add(title);
                }
            }
        }

        if (habitCalendarController != null)
        {
            habitCalendarController.SetLogRecords(statusMap, completedTitles);
        }

        // 2. 編集画面用：朝(1)・昼(2)・夜(4)のスケジュール登録状況をビットマスクで集計
        if (editScreenCalendarController != null)
        {
            var scheduleBitmaskMap = new Dictionary<System.DateTime, int>();
            System.DateTime startRange = System.DateTime.Today.AddMonths(-6);
            System.DateTime endRange = System.DateTime.Today.AddMonths(12);

            for (System.DateTime d = startRange; d <= endRange; d = d.AddDays(1))
            {
                int mask = 0;
                foreach (var q in cachedScheduledQuests)
                {
                    if (!IsQuestScheduledForDate(q, d)) continue;

                    string tz = !string.IsNullOrEmpty(q.doorType) ? q.doorType.ToUpper() : "";
                    if (tz.Contains("MORNING") || tz.Contains("朝")) mask |= 1;
                    else if (tz.Contains("AFTERNOON") || tz.Contains("昼")) mask |= 2;
                    else mask |= 4;
                }

                if (mask > 0)
                {
                    scheduleBitmaskMap[d] = mask;
                }
            }

            editScreenCalendarController.SetScheduleBitmasks(scheduleBitmaskMap);
        }
    }

    // QuestLogPanel 内に LogArea プレハブを動的生成して縦に並べる
    private void RenderQuestLogList()
    {
        if (questLogContent == null || logAreaPrefab == null)
        {
            Debug.LogWarning("[保護者] QuestLogContent または LogAreaPrefab が未割り当てです");
            return;
        }

        // Content に付いているレイアウト自動調整コンポーネントがあれば無効化（コード側で正確に並べるため）
        var vlg = questLogContent.GetComponent<VerticalLayoutGroup>();
        if (vlg != null) vlg.enabled = false;
        var csf = questLogContent.GetComponent<ContentSizeFitter>();
        if (csf != null) csf.enabled = false;

        // 既存の行をすべて削除
        foreach (Transform child in questLogContent)
        {
            Destroy(child.gameObject);
        }

        // Content 自体の RectTransform を上端ストレッチ（幅いっぱい）に強制設定
        RectTransform contentRect = questLogContent.GetComponent<RectTransform>();
        if (contentRect != null)
        {
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.offsetMin = new Vector2(0f, contentRect.offsetMin.y);
            contentRect.offsetMax = new Vector2(0f, 0f);
            contentRect.anchoredPosition = Vector2.zero;
        }

        float rowHeight = 120f; // 1行あたりの高さ（必要に応じて 100〜140 で調整可）

        // ログ件数分だけ行を生成し、上から順に Y 座標をずらして配置
        for (int i = 0; i < cachedLogs.Count; i++)
        {
            var log = cachedLogs[i];
            GameObject row = Instantiate(logAreaPrefab, questLogContent);

            RectTransform rowRect = row.GetComponent<RectTransform>();
            if (rowRect != null)
            {
                rowRect.anchorMin = new Vector2(0f, 1f);
                rowRect.anchorMax = new Vector2(1f, 1f);
                rowRect.pivot = new Vector2(0.5f, 1f);
                rowRect.offsetMin = new Vector2(0f, -rowHeight * (i + 1));
                rowRect.offsetMax = new Vector2(0f, -rowHeight * i);
                rowRect.localScale = Vector3.one;
            }

            bool isFailed = string.Equals(log.result, "FAILED", System.StringComparison.OrdinalIgnoreCase);

            // 1. LogMessage の日時とクエスト名を反映
            Transform msgTrans = row.transform.Find("LogMessage");
            if (msgTrans != null)
            {
                TMP_Text msgText = msgTrans.GetComponent<TMP_Text>();
                if (msgText != null)
                {
                    string questTitle = GetQuestTitleById(log.questId);
                    string formattedTime = FormatExecutedAt(log.executedAt);

                    if (isFailed)
                    {
                        msgText.text = $"{formattedTime}\n「{questTitle}」失敗…";
                    }
                    else
                    {
                        msgText.text = $"{formattedTime}\n「{questTitle}」クリア！";
                    }
                }
            }

            // 2. ConfirmButton の状態（失敗 / 済み / 確認）と色・クリックイベントを設定
            Transform btnTrans = row.transform.Find("ConfirmButton");
            if (btnTrans != null)
            {
                btnTrans.gameObject.SetActive(true);
                Button btn = btnTrans.GetComponent<Button>();
                Image btnImg = btnTrans.GetComponent<Image>();
                TMP_Text btnText = btnTrans.GetComponentInChildren<TMP_Text>();

                if (isFailed)
                {
                    // 失敗：グレーの「失敗」（操作無効）
                    if (btnText != null) btnText.text = "失敗";
                    if (btnImg != null) btnImg.color = new Color(0.6f, 0.6f, 0.6f, 1f);
                    if (btn != null) btn.interactable = false;
                }
                else if (log.parentApprovalStatus)
                {
                    // 承認済み：グレーの「済み」（操作無効）
                    if (btnText != null) btnText.text = "済み";
                    if (btnImg != null) btnImg.color = new Color(0.6f, 0.6f, 0.6f, 1f);
                    if (btn != null) btn.interactable = false;
                }
                else
                {
                    // 未承認：赤色の「確認」（タップで承認パネルへ）
                    if (btnText != null) btnText.text = "確認";
                    if (btnImg != null) btnImg.color = new Color(0.9f, 0.1f, 0.1f, 1f);
                    if (btn != null)
                    {
                        btn.interactable = true;
                        string targetLogId = log.logId;
                        btn.onClick.RemoveAllListeners();
                        btn.onClick.AddListener(() => OnClickLogConfirmButton(targetLogId));
                    }
                }
            }
        }

        // Content の全体の高さを「行数 × 1行の高さ」に設定（これでスクロール範囲が自動決定される）
        if (contentRect != null)
        {
            contentRect.sizeDelta = new Vector2(0f, rowHeight * cachedLogs.Count);
        }
    }

    // questId（例: Q001）からクエスト名を取得
    private string GetQuestTitleById(string questId)
    {
        if (string.IsNullOrEmpty(questId)) return "";
        QuestData q = cachedQuests.Find(item => item.questId == questId);
        if (q != null)
        {
            if (!string.IsNullOrEmpty(q.questName)) return q.questName;
            if (!string.IsNullOrEmpty(q.title)) return q.title;
        }
        return questId;
    }

    // "2026-11-27T19:30:00" を "11/27 7:30 PM" 形式に変換
    private string FormatExecutedAt(string isoString)
    {
        if (System.DateTime.TryParse(isoString, out System.DateTime dt))
        {
            return dt.ToString("M/d h:mm tt", System.Globalization.CultureInfo.InvariantCulture);
        }
        return isoString ?? "";
    }

    // 3. クエスト新規登録・保存（POST /api/quests）
    // ParentQuestEditPanel の「保存」ボタンの OnClick に設定
    public void OnClickSaveQuest()
    {
        if (questTitleInput == null || string.IsNullOrWhiteSpace(questTitleInput.text))
        {
            if (saveFeedbackText != null) saveFeedbackText.text = "クエスト名を入力してください";
            return;
        }

        int coins = 10;
        int exp = 20;
        if (rewardCoinsInput != null) int.TryParse(rewardCoinsInput.text, out coins);
        if (rewardExpInput != null) int.TryParse(rewardExpInput.text, out exp);

        QuestSaveRequest req = new QuestSaveRequest
        {
            userId = GetCurrentUserId(),
            title = questTitleInput.text.Trim(),
            rewardCoins = coins,
            rewardExp = exp
        };

        string json = JsonUtility.ToJson(req);
        StartCoroutine(ApiClient.Instance.PostRequest(
            "/quests",
            json,
            onSuccess: (responseJson) =>
            {
                Debug.Log("[保護者] クエスト保存成功");
                if (saveFeedbackText != null) saveFeedbackText.text = "クエストを保存しました！";
                FetchQuests();
                ShowPanel(parentQuestListPanel);
            },
            onError: (err) =>
            {
                if (saveFeedbackText != null) saveFeedbackText.text = "保存に失敗しました";
            }
        ));
    }

    // ==========================================
    // OnClickLogConfirmButton と 承認・却下メソッドを差し替え
    // ==========================================

    // 赤色の「確認」ボタンを押したときの処理
    private void OnClickLogConfirmButton(string logId)
    {
        selectedLogIdForApproval = logId;
        QuestLogData targetLog = cachedLogs.Find(l => l.logId == logId);

        if (targetLog != null)
        {
            if (approveDateText != null)
            {
                approveDateText.text = FormatExecutedAt(targetLog.executedAt);
            }

            if (approveLogText != null)
            {
                QuestData q = cachedQuests.Find(item => item.questId == targetLog.questId);
                string title = GetQuestTitleById(targetLog.questId);
                int coins = q != null ? q.rewardCoins : 0;
                int exp = q != null ? q.rewardExp : 0;

                approveLogText.text = $"{title}[完了]（所要時間：{targetLog.durationMinutes}分）\n付与報酬：コイン +{coins}枚 / EXP +{exp}";
            }
        }

        // ホーム画面の後ろに重ねてダイアログ表示
        OpenDialog(parentQuestApprovePanel);
    }

    // ParentQuestApprovePanel の「承認する」ボタンの OnClick に設定
    public void OnClickApproveLatestLog()
    {
        if (string.IsNullOrEmpty(selectedLogIdForApproval)) return;
        ApproveLog(selectedLogIdForApproval);
    }

    public void ApproveLog(string targetLogId)
    {
        ApproveRequest req = new ApproveRequest
        {
            logId = targetLogId,
            userId = GetCurrentUserId()
        };

        string json = JsonUtility.ToJson(req);
        StartCoroutine(ApiClient.Instance.PostRequest(
            "/logs/approve",
            json,
            onSuccess: (responseJson) =>
            {
                Debug.Log($"[保護者] ログ承認完了: {targetLogId}");
                CloseDialog(parentQuestApprovePanel);
                FetchLogs(); // ホーム画面のボタンをグレーの「済み」に更新
            },
            onError: (err) => Debug.LogError($"[保護者] 承認エラー: {err}")
        ));
    }

    // ParentQuestApprovePanel の「却下する」ボタンの OnClick に設定
    public void OnClickRejectSelectedLog()
    {
        if (string.IsNullOrEmpty(selectedLogIdForApproval)) return;

        ApproveRequest req = new ApproveRequest
        {
            logId = selectedLogIdForApproval,
            userId = GetCurrentUserId()
        };

        string json = JsonUtility.ToJson(req);
        StartCoroutine(ApiClient.Instance.PostRequest(
            "/logs/reject",
            json,
            onSuccess: (responseJson) =>
            {
                Debug.Log($"[保護者] ログ却下完了: {selectedLogIdForApproval}");
                CloseDialog(parentQuestApprovePanel);
                FetchLogs(); // ホーム画面のボタンをグレーの「失敗」に更新
            },
            onError: (err) => Debug.LogError($"[保護者] 却下エラー: {err}")
        ));
    }

    // カレンダーの日付タップ時に呼ばれ、その日の詳細記録ダイアログを開く
    public void OpenLogDetailForDate(System.DateTime targetDate)
    {
        // 曜日（日〜土）付きのヘッダー文字列を作成（絵文字を使わず文字化け防止）
        string[] weekDays = { "日", "月", "火", "水", "木", "金", "土" };
        string dayOfWeekStr = weekDays[(int)targetDate.DayOfWeek];
        if (detailHeaderDateText != null)
        {
            detailHeaderDateText.text = $"{targetDate.Month}月{targetDate.Day}日({dayOfWeekStr})の記録";
        }

        // とびら見出しの文字化け防止（■ や ◆ などフォントに含まれる記号を使用）
        if (detailMorningDoorText != null) detailMorningDoorText.text = "■【あさの とびら】";
        if (detailAfternoonDoorText != null) detailAfternoonDoorText.text = "■【ひるの とびら】";
        if (detailNightDoorText != null) detailNightDoorText.text = "■【よるの とびら】";

        List<string> morningLines = new List<string>();
        List<string> afternoonLines = new List<string>();
        List<string> nightLines = new List<string>();

        foreach (var log in cachedLogs)
        {
            if (string.IsNullOrEmpty(log.executedAt)) continue;
            if (!System.DateTime.TryParse(log.executedAt, out System.DateTime dt)) continue;
            if (dt.Date != targetDate.Date) continue;

            string questTitle = GetQuestTitleById(log.questId);
            bool isFailed = string.Equals(log.result, "FAILED", System.StringComparison.OrdinalIgnoreCase);
            string statusLabel = isFailed ? "[失敗]" : "[完了]";
            string timeStr = dt.ToString("HH:mm");
            string line = $"・{timeStr} {questTitle}{statusLabel} (所要時間:{log.durationMinutes}分)";

            // クエストの doorType（quest_schedules）または timeZone から朝・昼・夜に振り分け
            QuestData q = cachedQuests.Find(item => item.questId == log.questId);
            string tz = "";
            if (q != null)
            {
                if (!string.IsNullOrEmpty(q.doorType)) tz = q.doorType.ToUpper();
                else if (!string.IsNullOrEmpty(q.timeZone)) tz = q.timeZone.ToUpper();
            }

            if (tz.Contains("MORNING") || tz.Contains("朝"))
            {
                morningLines.Add(line);
            }
            else if (tz.Contains("AFTERNOON") || tz.Contains("昼"))
            {
                afternoonLines.Add(line);
            }
            else if (tz.Contains("NIGHT") || tz.Contains("夜"))
            {
                nightLines.Add(line);
            }
            else
            {
                // doorType / timeZone 未設定時は実行時刻で自動振り分け
                if (dt.Hour < 12) morningLines.Add(line);
                else if (dt.Hour < 18) afternoonLines.Add(line);
                else nightLines.Add(line);
            }
        }

        if (detailMorningLogText != null)
            detailMorningLogText.text = morningLines.Count > 0 ? string.Join("\n", morningLines) : "・記録なし";

        if (detailAfternoonLogText != null)
            detailAfternoonLogText.text = afternoonLines.Count > 0 ? string.Join("\n", afternoonLines) : "・記録なし";

        if (detailNightLogText != null)
            detailNightLogText.text = nightLines.Count > 0 ? string.Join("\n", nightLines) : "・記録なし";

        if (detailNoteText != null)
            detailNoteText.text = "この日のメモ：";

        OpenDialog(parentLogDetailPanel);
    }

    // 編集画面のカレンダーで日付タップ時に呼ばれる
    public void OpenDailyQuestSelectForDate(System.DateTime targetDate)
    {
        selectedEditDate = targetDate.Date;
        selectedQuestIdForEdit = "";

        string[] weekDays = { "日", "月", "火", "水", "木", "金", "土" };
        string dayOfWeekStr = weekDays[(int)targetDate.DayOfWeek];
        if (dailySelectHeaderDateText != null)
        {
            dailySelectHeaderDateText.text = $"{targetDate.Month}月{targetDate.Day}日({dayOfWeekStr})のクエスト予定";
        }

        // 前回生成した動的 Toggle を削除
        foreach (var t in spawnedDailyToggles)
        {
            if (t != null) Destroy(t.gameObject);
        }
        spawnedDailyToggles.Clear();
        dailyToggleQuestMap.Clear();

        // 雛形 Toggle をすべて非表示化
        PrepareDailyArea(dailySelectMorningArea, dailySelectMorningToggleTemp, "■【あさの とびら】");
        PrepareDailyArea(dailySelectAfternoonArea, dailySelectAfternoonToggleTemp, "■【ひるの とびら】");
        PrepareDailyArea(dailySelectNightArea, dailySelectNightToggleTemp, "■【よるの とびら】");

        // 対象日に該当するスケジュールを抽出し、朝・昼・夜の各エリアに Toggle を生成
        foreach (var q in cachedScheduledQuests)
        {
            if (!IsQuestScheduledForDate(q, targetDate.Date)) continue;

            string tz = !string.IsNullOrEmpty(q.doorType) ? q.doorType.ToUpper() : "";
            if (tz.Contains("MORNING") || tz.Contains("朝"))
            {
                AddDailyQuestToggle(dailySelectMorningArea, dailySelectMorningToggleTemp, q);
            }
            else if (tz.Contains("AFTERNOON") || tz.Contains("昼"))
            {
                AddDailyQuestToggle(dailySelectAfternoonArea, dailySelectAfternoonToggleTemp, q);
            }
            else
            {
                AddDailyQuestToggle(dailySelectNightArea, dailySelectNightToggleTemp, q);
            }
        }

        OpenDialog(parentDailyQuestSelectPanel);

        // ★追加：UIのサイズとレイアウトを即座に強制再計算する（1回目の表示崩れ防止）
        Canvas.ForceUpdateCanvases();
        if (dailySelectMorningArea != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(dailySelectMorningArea.GetComponent<RectTransform>());
        if (dailySelectAfternoonArea != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(dailySelectAfternoonArea.GetComponent<RectTransform>());
        if (dailySelectNightArea != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(dailySelectNightArea.GetComponent<RectTransform>());

        // 朝・昼・夜の親（QuestSelectArea）も再計算する
        if (dailySelectMorningArea != null && dailySelectMorningArea.parent != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(dailySelectMorningArea.parent.GetComponent<RectTransform>());
    }

    private void PrepareDailyArea(Transform area, Toggle template, string doorTitle)
    {
        if (area == null) return;
        Transform doorTextTrans = area.Find("DoorNameText");
        if (doorTextTrans != null)
        {
            TMP_Text t = doorTextTrans.GetComponent<TMP_Text>();
            if (t != null) t.text = doorTitle;
        }
        foreach (Transform child in area)
        {
            Toggle tog = child.GetComponent<Toggle>();
            if (tog != null) tog.gameObject.SetActive(false);
        }
    }

    private void AddDailyQuestToggle(Transform area, Toggle template, QuestData q)
    {
        if (area == null || template == null) return;

        Toggle newToggle = Instantiate(template, area);
        newToggle.gameObject.SetActive(true);
        newToggle.isOn = false;

        // HorizontalBar の手前に配置してレイアウト順を保つ
        Transform bar = area.Find("HorizontalBar");
        if (bar != null)
        {
            newToggle.transform.SetSiblingIndex(bar.GetSiblingIndex());
        }

        // タイトル取得（APIの questName を最優先し、空ならマスターから引く）
        string title = !string.IsNullOrEmpty(q.questName) ? q.questName : GetQuestTitleById(q.questId);

        // Toggle 配下の全テキストコンポーネント（非アクティブ含む）を探して確実に書き換える
        TMP_Text[] labels = newToggle.GetComponentsInChildren<TMP_Text>(true);
        foreach (var lbl in labels)
        {
            lbl.text = title;
        }
        Text[] legacyLabels = newToggle.GetComponentsInChildren<Text>(true);
        foreach (var lbl in legacyLabels)
        {
            lbl.text = title;
        }

        string questId = q.questId;
        newToggle.onValueChanged.RemoveAllListeners();
        newToggle.onValueChanged.AddListener((isOn) =>
        {
            if (isOn)
            {
                selectedQuestIdForEdit = questId;
                foreach (var other in spawnedDailyToggles)
                {
                    if (other != null && other != newToggle) other.isOn = false;
                }
            }
            else if (selectedQuestIdForEdit == questId)
            {
                selectedQuestIdForEdit = "";
            }
        });

        spawnedDailyToggles.Add(newToggle);
        dailyToggleQuestMap[newToggle] = q;
    }

    // クエストの startDate / endDate / repeatRule から対象日に予定があるか判定
    private bool IsQuestScheduledForDate(QuestData q, System.DateTime date)
    {
        bool hasStart = System.DateTime.TryParse(q.startDate, out System.DateTime start);
        if (hasStart && date < start.Date) return false;

        if (System.DateTime.TryParse(q.endDate, out System.DateTime end))
        {
            if (date > end.Date) return false;
        }

        string rule = string.IsNullOrEmpty(q.repeatRule) ? "DAILY" : q.repeatRule.Trim().ToUpper();

        // 1. 毎日
        if (rule == "DAILY" || rule == "毎日")
        {
            return true;
        }

        // 2. なし（開始日当日のみ）
        if (rule == "NONE" || rule == "なし")
        {
            return hasStart && s_IsSameDate(start, date);
        }

        // 3. 毎週（開始日と同じ曜日）
        if (rule == "WEEKLY" || rule == "毎週")
        {
            return hasStart && start.DayOfWeek == date.DayOfWeek;
        }

        // 4. 毎月（開始日と同じ日付）
        if (rule == "MONTHLY" || rule == "毎月")
        {
            return hasStart && start.Day == date.Day;
        }

        // 5. 毎年（開始日と同じ月日）
        if (rule == "YEARLY" || rule == "毎年")
        {
            return hasStart && start.Month == date.Month && start.Day == date.Day;
        }

        // 6. 既存の曜日指定（例: "MON,WED,FRI" や "月,水,金"）
        string[] enDays = { "SUN", "MON", "TUE", "WED", "THU", "FRI", "SAT" };
        string[] jpDays = { "日", "月", "火", "水", "木", "金", "土" };
        int dow = (int)date.DayOfWeek;
        return rule.Contains(enDays[dow]) || rule.Contains(jpDays[dow]);
    }

    private bool s_IsSameDate(System.DateTime a, System.DateTime b)
    {
        return a.Year == b.Year && a.Month == b.Month && a.Day == b.Day;
    }

    // アイコン選択ドロップダウン（10種）の初期化とラベル変更
    private void SetupIconDropdown()
    {
        if (illustLabelText != null)
        {
            illustLabelText.text = "アイコン";
        }
        else if (illustDropdown != null && illustDropdown.transform.parent != null)
        {
            Transform labelTrans = illustDropdown.transform.parent.Find("IllustLabel");
            if (labelTrans != null)
            {
                TMP_Text lbl = labelTrans.GetComponent<TMP_Text>();
                if (lbl != null) lbl.text = "アイコン";
            }
        }

        if (illustDropdown == null) return;

        // 実際のアイコン10種（Icon_01.png 〜 Icon_10.png の順番と一致）
        string[] iconLabels = new string[]
        {
            "歯磨き",
            "風呂",
            "着替え",
            "掃除・片付け",
            "食事",
            "手洗い",
            "勉強",
            "外出",
            "睡眠",
            "汎用"
        };

        illustDropdown.ClearOptions();
        List<TMP_Dropdown.OptionData> options = new List<TMP_Dropdown.OptionData>();
        for (int i = 0; i < iconLabels.Length; i++)
        {
            options.Add(new TMP_Dropdown.OptionData(iconLabels[i]));
        }
        illustDropdown.AddOptions(options);
        illustDropdown.value = 0;
        illustDropdown.RefreshShownValue();
    }

    // UnityのButton.onClick用（引数なし）
    public void SetQuestFormCreateMode()
    {
        SetQuestFormCreateMode(null);
    }

    // 右側フォームを「クエスト新規作成」モードに初期化
    public void SetQuestFormCreateMode(System.DateTime? defaultDate = null)
    {
        editingScheduleId = "";
        selectedQuestIdForEdit = "";

        if (editAreaTitleText != null) editAreaTitleText.text = "クエスト新規作成";

        TMP_Text leftBtnText = leftActionButton != null ? leftActionButton.GetComponentInChildren<TMP_Text>() : null;
        if (leftBtnText != null) leftBtnText.text = "クリア";

        TMP_Text rightBtnText = rightActionButton != null ? rightActionButton.GetComponentInChildren<TMP_Text>() : null;
        if (rightBtnText != null) rightBtnText.text = "作成";

        if (questTitleInput != null) questTitleInput.text = "";
        if (questDescriptionInput != null) questDescriptionInput.text = "";
        if (timeLimitInput != null) timeLimitInput.text = "";
        if (repeatDropdown != null) repeatDropdown.value = 0;

        string dateStr = defaultDate.HasValue ? defaultDate.Value.ToString("yyyy-MM-dd") : System.DateTime.Today.ToString("yyyy-MM-dd");
        if (startDateInput != null) startDateInput.text = dateStr;
        if (endDateInput != null) endDateInput.text = dateStr;

        if (questTypeDropdown != null) questTypeDropdown.value = 0;
        if (illustDropdown != null) illustDropdown.value = 0;
        if (colorDropdown != null) colorDropdown.value = 0;
        if (rewardCoinsInput != null) rewardCoinsInput.text = "";
        if (rewardExpInput != null) rewardExpInput.text = "";
        if (extraRewardInput != null) extraRewardInput.text = "";
        if (notificationDropdown != null) notificationDropdown.value = 0;
        if (emergencyFlagToggle != null) emergencyFlagToggle.isOn = false;
        if (saveFeedbackText != null) saveFeedbackText.text = "";
    }

    // 左ボタン（「キャンセル」または「削除」）クリック時
    public void OnClickQuestFormLeftButton()
    {
        if (string.IsNullOrEmpty(editingScheduleId))
        {
            SetQuestFormCreateMode();
            return;
        }

        string url = $"http://localhost:8080/api/quests/scheduled/{editingScheduleId}";
        StartCoroutine(DeleteScheduledQuestCoroutine(url));
    }

    private System.Collections.IEnumerator DeleteScheduledQuestCoroutine(string url)
    {
        using (UnityEngine.Networking.UnityWebRequest req = UnityEngine.Networking.UnityWebRequest.Delete(url))
        {
            yield return req.SendWebRequest();
            if (req.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
            {
                Debug.Log("[保護者] スケジュール削除成功");
                SetQuestFormCreateMode();
                FetchQuestsAndLogs();
            }
            else
            {
                Debug.LogError($"[保護者] 削除エラー: {req.error}");
                if (saveFeedbackText != null) saveFeedbackText.text = "削除に失敗しました";
            }
        }
    }

    // 右ボタン（「作成」または「更新」）クリック時
    public void OnClickQuestFormRightButton()
    {
        if (questTitleInput == null || string.IsNullOrWhiteSpace(questTitleInput.text))
        {
            if (saveFeedbackText != null) saveFeedbackText.text = "クエスト名を入力してください";
            return;
        }

        int timeLimit = 10;
        if (timeLimitInput != null) int.TryParse(timeLimitInput.text, out timeLimit);

        int coins = 10;
        int exp = 20;
        if (rewardCoinsInput != null) int.TryParse(rewardCoinsInput.text, out coins);
        if (rewardExpInput != null) int.TryParse(rewardExpInput.text, out exp);

        string repeatText = (repeatDropdown != null && repeatDropdown.options.Count > 0)
            ? repeatDropdown.options[repeatDropdown.value].text : "なし";

        string typeText = (questTypeDropdown != null && questTypeDropdown.options.Count > 0)
            ? questTypeDropdown.options[questTypeDropdown.value].text : "";
        int typeIndex = questTypeDropdown != null ? questTypeDropdown.value : 0;

        string doorType = "朝";
        if (typeText.Contains("ひる") || typeText.Contains("昼") || typeIndex == 1)
        {
            doorType = "昼";
        }
        else if (typeText.Contains("よる") || typeText.Contains("夜") || typeIndex == 2)
        {
            doorType = "夜";
        }

        string illustFile = $"Icon_{(illustDropdown != null ? illustDropdown.value + 1 : 1):00}.png";
        string colorText = (colorDropdown != null && colorDropdown.options.Count > 0)
            ? colorDropdown.options[colorDropdown.value].text : "赤";
        string selectedColorCode = GetColorCodeFromName(colorText);

        string notifyText = (notificationDropdown != null && notificationDropdown.options.Count > 0)
            ? notificationDropdown.options[notificationDropdown.value].text : "なし";
        if (notifyText != "なし" && notifyText.Length == 5) notifyText += ":00"; // "07:30" -> "07:30:00"

        // ★修正点：editingScheduleId が空（＝新規作成モード）なら、questId も必ず空にして上書きを完全に防ぐ
        string sendQuestId = string.IsNullOrEmpty(editingScheduleId) ? "" : selectedQuestIdForEdit;

        ScheduledQuestSaveRequest req = new ScheduledQuestSaveRequest
        {
            userId = GetCurrentUserId(),
            questId = sendQuestId, // ★selectedQuestIdForEdit から変更
            scheduleId = editingScheduleId,
            questName = questTitleInput.text.Trim(),
            timeLimit = timeLimit,
            rewardCoins = coins,
            rewardExp = exp,
            extraReward = extraRewardInput != null ? extraRewardInput.text.Trim() : "",
            isUrgent = (emergencyFlagToggle != null && emergencyFlagToggle.isOn) ? 1 : 0,
            illustration = illustFile,
            color = selectedColorCode,
            doorType = doorType,
            repeatRule = repeatText,
            startDate = startDateInput != null ? startDateInput.text.Trim() : System.DateTime.Today.ToString("yyyy-MM-dd"),
            endDate = endDateInput != null ? endDateInput.text.Trim() : System.DateTime.Today.ToString("yyyy-MM-dd"),
            notifyTime = notifyText
        };

        string json = JsonUtility.ToJson(req);
        // ★確認用ログ：新規作成時に "questId":"" になっているか確認できます
        Debug.Log($"[保護者] 保存リクエスト送信: {json}");

        StartCoroutine(ApiClient.Instance.PostRequest(
            "/quests/scheduled",
            json,
            onSuccess: (responseJson) =>
            {
                Debug.Log("[保護者] スケジュール付きクエスト保存成功");
                SetQuestFormCreateMode();
                // カレンダーの3色ドットと一覧を即座に再取得して更新
                FetchQuestsAndLogs();
            },
            onError: (err) =>
            {
                Debug.LogError($"[保護者] 保存エラー: {err}");
                if (saveFeedbackText != null) saveFeedbackText.text = "保存に失敗しました";
            }
        ));
    }

    // ダイアログ内の各 Toggle と QuestData の紐付け管理
    private Dictionary<Toggle, QuestData> dailyToggleQuestMap = new Dictionary<Toggle, QuestData>();

    // ダイアログの「新規作成」ボタン押下時
    public void OnClickDailyDialogCreateButton()
    {
        if (parentDailyQuestSelectPanel != null) parentDailyQuestSelectPanel.SetActive(false);
        SetQuestFormCreateMode(selectedEditDate);
    }

    // ダイアログの「編集」ボタン押下時
    public void OnClickDailyDialogEditButton()
    {
        QuestData targetQuest = null;
        foreach (var pair in dailyToggleQuestMap)
        {
            if (pair.Key != null && pair.Key.gameObject.activeSelf && pair.Key.isOn)
            {
                targetQuest = pair.Value;
                break;
            }
        }

        if (targetQuest == null)
        {
            Debug.LogWarning("編集するクエストにチェックが入っていません");
            return;
        }

        if (parentDailyQuestSelectPanel != null) parentDailyQuestSelectPanel.SetActive(false);
        SetQuestFormEditMode(targetQuest);
    }

    // 右側フォームを「既存クエスト編集」モードにして値を反映
    public void SetQuestFormEditMode(QuestData q)
    {
        if (q == null) return;

        selectedQuestIdForEdit = q.questId;
        editingScheduleId = q.scheduleId;

        if (editAreaTitleText != null) editAreaTitleText.text = "既存クエスト編集";

        TMP_Text leftBtnText = leftActionButton != null ? leftActionButton.GetComponentInChildren<TMP_Text>() : null;
        if (leftBtnText != null) leftBtnText.text = "削除";

        TMP_Text rightBtnText = rightActionButton != null ? rightActionButton.GetComponentInChildren<TMP_Text>() : null;
        if (rightBtnText != null) rightBtnText.text = "更新";

        if (questTitleInput != null) questTitleInput.text = q.questName ?? "";
        if (timeLimitInput != null) timeLimitInput.text = q.timeLimit > 0 ? q.timeLimit.ToString() : "";
        if (startDateInput != null) startDateInput.text = q.startDate ?? "";
        if (endDateInput != null) endDateInput.text = q.endDate ?? "";
        if (rewardCoinsInput != null) rewardCoinsInput.text = q.rewardCoins.ToString();
        if (rewardExpInput != null) rewardExpInput.text = q.rewardExp.ToString();
        if (extraRewardInput != null) extraRewardInput.text = q.extraReward ?? "";
        if (emergencyFlagToggle != null) emergencyFlagToggle.isOn = (q.isUrgent == 1);
        if (saveFeedbackText != null) saveFeedbackText.text = "";

        // 繰り返し Dropdown の一致選択
        if (repeatDropdown != null && !string.IsNullOrEmpty(q.repeatRule))
        {
            for (int i = 0; i < repeatDropdown.options.Count; i++)
            {
                if (repeatDropdown.options[i].text == q.repeatRule)
                {
                    repeatDropdown.value = i;
                    break;
                }
            }
        }

        // クエストの種類（朝・昼・夜）Dropdown の一致選択
        if (questTypeDropdown != null)
        {
            int targetIdx = 0;
            if (q.doorType == "昼") targetIdx = 1;
            else if (q.doorType == "夜") targetIdx = 2;
            if (targetIdx < questTypeDropdown.options.Count) questTypeDropdown.value = targetIdx;
        }

        // アイコン（Icon_01.png 〜 Icon_10.png）Dropdown の一致選択
        if (illustDropdown != null)
        {
            int iconIdx = 0;
            if (!string.IsNullOrEmpty(q.illustration))
            {
                // "Icon_03.png" から数字部分 "03" を取り出してインデックス(2)に変換
                string numPart = q.illustration.Replace("Icon_", "").Replace(".png", "");
                if (int.TryParse(numPart, out int parsedNum) && parsedNum >= 1 && parsedNum <= 10)
                {
                    iconIdx = parsedNum - 1;
                }
            }
            illustDropdown.value = iconIdx;
            illustDropdown.RefreshShownValue();
        }

        // カラー Dropdown の一致選択（DBのカラーコードから色名を逆引きして一致させる）
        if (colorDropdown != null && !string.IsNullOrEmpty(q.color))
        {
            for (int i = 0; i < colorDropdown.options.Count; i++)
            {
                string optCode = GetColorCodeFromName(colorDropdown.options[i].text);
                if (string.Equals(optCode, q.color, System.StringComparison.OrdinalIgnoreCase))
                {
                    colorDropdown.value = i;
                    colorDropdown.RefreshShownValue();
                    break;
                }
            }
        }
    }

    // ドロップダウンの色名からカラーコードへ変換
    private string GetColorCodeFromName(string colorName)
    {
        if (string.IsNullOrEmpty(colorName)) return "#FF5733";

        if (colorName.Contains("赤") || colorName.Contains("レッド")) return "#FF5733";
        if (colorName.Contains("オレンジ") || colorName.Contains("橙")) return "#FF9800";
        if (colorName.Contains("黄") || colorName.Contains("イエロー")) return "#FFD700";
        if (colorName.Contains("黄緑") || colorName.Contains("ライム")) return "#8BC34A";
        if (colorName.Contains("緑") || colorName.Contains("グリーン")) return "#33FF57";
        if (colorName.Contains("水色") || colorName.Contains("シアン")) return "#00BCD4";
        if (colorName.Contains("青") || colorName.Contains("ブルー")) return "#33A1FF";
        if (colorName.Contains("紫") || colorName.Contains("パープル")) return "#A64DFF";
        if (colorName.Contains("ピンク") || colorName.Contains("桃")) return "#FF69B4";
        if (colorName.Contains("茶") || colorName.Contains("ブラウン")) return "#8D6E63";
        if (colorName.Contains("黒") || colorName.Contains("ブラック")) return "#333333";
        if (colorName.Contains("白") || colorName.Contains("ホワイト")) return "#FFFFFF";
        if (colorName.Contains("灰") || colorName.Contains("グレー")) return "#9E9E9E";

        return "#FF5733";
    }

    // クエスト一覧画面を開くときに呼ぶ（または FetchScheduledQuests 完了時にも更新）
    public void OpenQuestListPanel()
    {
        isQuestListDeleteMode = false;
        UpdateDeleteModeButtonVisual();
        ShowPanel(parentQuestListPanel);
        RenderQuestListTable();
    }

    // QuestTable に QuestRow を複製して一覧を描画
    public void RenderQuestListTable()
    {
        if (questListTableParent == null || questListRowTemplate == null) return;

        // 雛形自体は非表示にしておく
        questListRowTemplate.SetActive(false);

        // 前回生成した行を削除
        foreach (var row in spawnedQuestListRows)
        {
            if (row != null) Destroy(row);
        }
        spawnedQuestListRows.Clear();
        spawnedQuestListDeleteButtons.Clear();

        for (int i = 0; i < cachedScheduledQuests.Count; i++)
        {
            QuestData q = cachedScheduledQuests[i];
            GameObject rowObj = Instantiate(questListRowTemplate, questListTableParent);
            rowObj.SetActive(true);
            spawnedQuestListRows.Add(rowObj);

            // セルのテキスト反映
            SetCellText(rowObj.transform, "QuestNameCell", !string.IsNullOrEmpty(q.questName) ? q.questName : GetQuestTitleById(q.questId));
            SetCellText(rowObj.transform, "DoorTypeCell", FormatDoorDisplayName(q.doorType));
            SetCellText(rowObj.transform, "RepeatTypeCell", !string.IsNullOrEmpty(q.repeatRule) ? q.repeatRule : "なし");

            // 行の背景色を交互（白 / 淡い水色）に色分け
            Color rowColor = (i % 2 == 0) ? Color.white : new Color(0.82f, 0.91f, 1.0f, 1f);
            SetCellColor(rowObj.transform, "QuestNameCell", rowColor);
            SetCellColor(rowObj.transform, "DoorTypeCell", rowColor);
            SetCellColor(rowObj.transform, "RepeatTypeCell", rowColor);

            // 行全体クリック ➔ 編集画面（ParentQuestEditPanel）へ遷移してデータをセット
            Button rowBtn = rowObj.GetComponent<Button>();
            if (rowBtn != null)
            {
                QuestData targetQuest = q;
                rowBtn.onClick.RemoveAllListeners();
                rowBtn.onClick.AddListener(() =>
                {
                    if (isQuestListDeleteMode) return; // 削除モード中は編集に飛ばない
                    ShowPanel(parentQuestEditPanel);
                    SetQuestFormEditMode(targetQuest);
                });
            }

            // 右端のゴミ箱ボタン設定
            Transform delTrans = rowObj.transform.Find("QuestDeleteButton");
            if (delTrans != null)
            {
                Button delBtn = delTrans.GetComponent<Button>();
                if (delBtn != null)
                {
                    delBtn.gameObject.SetActive(isQuestListDeleteMode);
                    spawnedQuestListDeleteButtons.Add(delBtn);

                    string targetScheduleId = q.scheduleId;
                    delBtn.onClick.RemoveAllListeners();
                    delBtn.onClick.AddListener(() => OnClickDeleteQuestFromList(targetScheduleId));
                }
            }
        }
    }

    // 「一覧から削除」ボタン押下時（削除モード ON / OFF 切り替え）
    public void OnClickToggleQuestListDeleteMode()
    {
        isQuestListDeleteMode = !isQuestListDeleteMode;
        UpdateDeleteModeButtonVisual();

        foreach (var delBtn in spawnedQuestListDeleteButtons)
        {
            if (delBtn != null) delBtn.gameObject.SetActive(isQuestListDeleteMode);
        }
    }

    private void UpdateDeleteModeButtonVisual()
    {
        if (questListDeleteModeButton == null) return;
        Image img = questListDeleteModeButton.GetComponent<Image>();
        TMP_Text txt = questListDeleteModeButton.GetComponentInChildren<TMP_Text>();

        if (isQuestListDeleteMode)
        {
            // 削除モード中：白背景 ＋ 赤文字（モード中であることを強調）
            if (img != null) img.color = Color.white;
            if (txt != null)
            {
                txt.text = "削除完了";
                txt.color = new Color(0.78f, 0.15f, 0.15f, 1f);
            }
        }
        else
        {
            // 通常時：赤背景 ＋ 白文字
            if (img != null) img.color = new Color(0.78f, 0.05f, 0.05f, 1f);
            if (txt != null)
            {
                txt.text = "一覧から削除";
                txt.color = Color.white;
            }
        }
    }

    // ゴミ箱ボタン押下時（DBから削除して一覧を再描画）
    private void OnClickDeleteQuestFromList(string scheduleId)
    {
        if (string.IsNullOrEmpty(scheduleId)) return;
        string url = $"http://localhost:8080/api/quests/scheduled/{scheduleId}";
        StartCoroutine(DeleteQuestFromListCoroutine(url));
    }

    private System.Collections.IEnumerator DeleteQuestFromListCoroutine(string url)
    {
        using (UnityEngine.Networking.UnityWebRequest req = UnityEngine.Networking.UnityWebRequest.Delete(url))
        {
            yield return req.SendWebRequest();
            if (req.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
            {
                Debug.Log("[保護者] 一覧からスケジュール削除成功");
                FetchScheduledQuests(() =>
                {
                    RenderQuestListTable();
                    UpdateCalendarFromLogs();
                });
            }
            else
            {
                Debug.LogError($"[保護者] 一覧削除エラー: {req.error}");
            }
        }
    }

    private void SetCellText(Transform rowRoot, string cellName, string value)
    {
        Transform cell = rowRoot.Find(cellName);
        if (cell == null) return;
        TMP_Text tmp = cell.GetComponentInChildren<TMP_Text>(true);
        if (tmp != null) tmp.text = value;
    }

    private void SetCellColor(Transform rowRoot, string cellName, Color color)
    {
        Transform cell = rowRoot.Find(cellName);
        if (cell == null) return;
        Image img = cell.GetComponent<Image>();
        if (img != null) img.color = color;
    }

    private string FormatDoorDisplayName(string doorType)
    {
        if (string.IsNullOrEmpty(doorType)) return "あさの とびら";
        if (doorType.Contains("昼") || doorType.ToUpper().Contains("AFTERNOON")) return "ひるの とびら";
        if (doorType.Contains("夜") || doorType.ToUpper().Contains("NIGHT")) return "よるの とびら";
        return "あさの とびら";
    }

    // 「時間帯設定」ボタンから呼ばれる処理
    public void OpenTimeZoneSetPanel()
    {
        OpenDialog(parentTimeZoneSetPanel);
        FetchTimeZoneSettings();
    }

    // 現在の設定をサーバーから取得
    private void FetchTimeZoneSettings()
    {
        string userId = GetCurrentUserId();
        StartCoroutine(ApiClient.Instance.GetRequest(
            $"/settings?userId={userId}",
            onSuccess: (json) =>
            {
                TimeZoneResponse res = JsonUtility.FromJson<TimeZoneResponse>(json);
                if (res != null)
                {
                    if (morningStartInput != null) morningStartInput.text = FormatTimeStr(res.morningStart);
                    if (afternoonStartInput != null) afternoonStartInput.text = FormatTimeStr(res.afternoonStart);
                    if (nightStartInput != null) nightStartInput.text = FormatTimeStr(res.nightStart);
                }
            },
            onError: (err) => Debug.LogError($"[保護者] 時間帯取得エラー: {err}")
        ));
    }

    // 「変更（保存）」ボタン押下時
    public void OnClickSaveTimeZone()
    {
        if (morningStartInput == null || afternoonStartInput == null || nightStartInput == null) return;

        // 入力フォーマットのバリデーション（簡易的に HH:MM 形式に補正）
        string morning = NormalizeTimeInput(morningStartInput.text, "06:00");
        string afternoon = NormalizeTimeInput(afternoonStartInput.text, "12:00");
        string night = NormalizeTimeInput(nightStartInput.text, "18:00");

        TimeZoneSaveRequest req = new TimeZoneSaveRequest
        {
            userId = GetCurrentUserId(),
            morningStart = morning,
            afternoonStart = afternoon,
            nightStart = night
        };

        string json = JsonUtility.ToJson(req);
        StartCoroutine(ApiClient.Instance.PostRequest(
            "/settings/timezone",
            json,
            onSuccess: (resJson) =>
            {
                Debug.Log("[保護者] 時間帯設定の更新成功");
                CloseDialog(parentTimeZoneSetPanel);
            },
            onError: (err) => Debug.LogError($"[保護者] 時間帯更新エラー: {err}")
        ));
    }

    // "06:30:00" -> "06:30" 形式に整形
    private string FormatTimeStr(string rawTime)
    {
        if (string.IsNullOrEmpty(rawTime)) return "";
        if (rawTime.Length >= 5) return rawTime.Substring(0, 5);
        return rawTime;
    }

    // "6:30" -> "06:30" などの補正
    private string NormalizeTimeInput(string input, string defaultVal)
    {
        if (string.IsNullOrWhiteSpace(input)) return defaultVal;
        string t = input.Trim();
        if (t.Contains(":"))
        {
            string[] parts = t.Split(':');
            if (parts.Length >= 2)
            {
                if (int.TryParse(parts[0], out int h) && int.TryParse(parts[1], out int m))
                {
                    return $"{h:D2}:{m:D2}";
                }
            }
        }
        return defaultVal;
    }

    // データ受信用DTOクラス
    [System.Serializable]
    private class TimeZoneResponse
    {
        public string morningStart;
        public string afternoonStart;
        public string nightStart;
    }

    [System.Serializable]
    private class TimeZoneSaveRequest
    {
        public string userId;
        public string morningStart;
        public string afternoonStart;
        public string nightStart;
    }

    // ==========================================
    // JSON 変換用データクラス
    // ==========================================
    [System.Serializable]
    private class QuestListResponse
    {
        public List<QuestData> items;
    }

    [System.Serializable]
    public class QuestData
    {
        public string scheduleId;
        public string questId;
        public string userId;
        public string questName;
        public string title;
        public string description;
        public int timeLimit;
        public int rewardCoins;
        public int rewardExp;
        public string extraReward;
        public int isUrgent;
        public string timeZone;
        public string doorType;
        public string repeatRule;
        public string startDate;
        public string endDate;
        public string illustration;
        public string color;
    }

    [System.Serializable]
    private class QuestSaveRequest
    {
        public string userId;
        public string title;
        public int rewardCoins;
        public int rewardExp;
    }

    [System.Serializable]
    private class QuestLogListResponse
    {
        public List<QuestLogData> items;
    }

    [System.Serializable]
    private class QuestLogData
    {
        public string logId;
        public string userId;
        public string questId;
        public string executedAt;
        public int durationMinutes;
        public string result;
        public bool parentApprovalStatus;
    }

    [System.Serializable]
    private class ApproveRequest
    {
        public string logId;
        public string userId;
    }

    [System.Serializable]
    private class ScheduledQuestSaveRequest
    {
        public string userId;
        public string questId;
        public string scheduleId;
        public string questName;
        public int timeLimit;
        public int rewardCoins;
        public int rewardExp;
        public string extraReward;
        public int isUrgent;
        public string illustration;
        public string color;
        public string doorType;
        public string repeatRule;
        public string startDate;
        public string endDate;
        public string notifyTime;
    }
}