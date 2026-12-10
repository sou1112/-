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
    [SerializeField][Range(0, 59)] private int testMinute = 0;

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
    [SerializeField] private GameObject[] levelObjects;       // Reberu (8), Reberu (7), Reberu (4) 等
    [SerializeField] private GameObject[] expObjects;         // Nextlevel (6), Nextlevel (5) 等
    [SerializeField] private GameObject[] expPercentObjects;  // パーセント専用テキストがある場合のみ登録（任意）
    [SerializeField] private GameObject[] coinsObjects;       // Koin (8), Koin (7), Koin (4) 等

    [Header("8. レベルアップ計算設定")]
    [SerializeField] private int expPerLevelMultiplier = 25; // レベル1あたりの必要経験値倍率（level × 25）
    [SerializeField] private TMP_Text housyuEarnedSummaryText;

    [Header("9. キャラクター変更（0:おとこのこ[CH001], 1:おんなのこ1[CH002], 2:おとこのこ2[CH003], 3:おんなのこ2[CH004]）")]
    [SerializeField] private Button selectBoy1Button;
    [SerializeField] private Button selectGirl1Button;
    [SerializeField] private Button selectBoy2Button;
    [SerializeField] private Button selectGirl2Button;
    [SerializeField] private Button confirmCharacterButton; // 「これにする！」ボタン

    [SerializeField] private Sprite[] characterSprites = new Sprite[4];
    [SerializeField] private Texture[] characterTextures = new Texture[4];

    [SerializeField] private Image[] targetCharacterImages;
    [SerializeField] private RawImage[] targetCharacterRawImages;

    [Header("9-2. おともキャラ連動表示（0〜3の各キャラに対応するおとも）")]
    [SerializeField] private Sprite[] companionSprites = new Sprite[4];
    [SerializeField] private Texture[] companionTextures = new Texture[4];
    [SerializeField] private Image[] targetCompanionImages;
    [SerializeField] private RawImage[] targetCompanionRawImages;

    [Header("9-3. いっしょにぼうけんするキャラ画面の名前表示テキスト（Kyaranamae / Otomonamae）")]
    [SerializeField] private GameObject mainCharacterNameObject;      // Kyaranamae
    [SerializeField] private GameObject companionCharacterNameObject; // Otomonamae
    [SerializeField] private string[] mainCharacterNames = { "おとこのこ", "おんなのこ1", "おとこのこ2", "おんなのこ2" };
    [SerializeField] private string[] companionCharacterNames = { "コラゴン", "サボリン", "モグ", "まじょっこ" };

    [SerializeField] private GameObject[] characterSelectionFrames = new GameObject[4];

    [Header("10. 着せ替え共通＆衣装1（かいぞく：300コイン）")]
    [SerializeField] private Button selectDefaultCostumeButton; // 左のボタン（Nomaru）
    [SerializeField] private Button confirmCostumeButton;       // 右下の決定/購入ボタン（Nomarubutton）
    [SerializeField] private GameObject costumeSpeechObject;    // 緑の吹き出し（Serifu）

    [SerializeField] private Button selectPirateCostumeButton;  // 衣装1ボタン（かいぞく）
    [SerializeField] private string pirateCostumeName = "かいぞく";
    [SerializeField] private int pirateCostumePrice = 300;
    [SerializeField] private GameObject pirateLockOverlay;      // 衣装1の暗幕＋鍵マーク親オブジェクト
    [SerializeField] private GameObject piratePriceTextObj;     // 衣装1の「300コイン」テキストオブジェクト
    [SerializeField] private Sprite[] pirateCharacterSprites = new Sprite[4];
    [SerializeField] private Texture[] pirateCharacterTextures = new Texture[4];

    [Header("10-2. 衣装2（おうさま・おひめさま：500コイン）")]
    [SerializeField] private Button selectCostume2Button;       // 衣装2ボタン（3つ目の服）
    [SerializeField] private string costume2Name = "おうさま・おひめさま";
    [SerializeField] private int costume2Price = 500;
    [SerializeField] private GameObject costume2LockOverlay;    // 衣装2の暗幕＋鍵マーク親オブジェクト
    [SerializeField] private GameObject costume2PriceTextObj;   // 衣装2の「500コイン」テキストオブジェクト
    [SerializeField] private Sprite[] costume2CharacterSprites = new Sprite[4];
    [SerializeField] private Texture[] costume2CharacterTextures = new Texture[4];

    [Header("10-3. 購入確認ダイアログ（「購入する？」ポップアップ）")]
    [SerializeField] private GameObject purchaseConfirmDialog;    // Kyarakuta-kounyuu（初期状態は非表示）
    [SerializeField] private GameObject purchaseConfirmMessageObj; // kakunin
    [SerializeField] private Button purchaseYesButton;             // kau
    [SerializeField] private Button purchaseNoButton;              // yameru

    private List<QuestData> allQuests = new List<QuestData>();
    private List<QuestData> activeDoorQuests = new List<QuestData>();
    private List<Button> spawnedButtons = new List<Button>();
    private QuestData currentSelectedQuest = null;
    private string currentDoorLabel = "朝";

    // DBから取得した朝・昼・夜の開始時刻（0時からの経過分数）
    private int morningStartMinutes = 6 * 60; // デフォルト 06:00
    private int dayStartMinutes = 12 * 60;    // デフォルト 12:00
    private int nightStartMinutes = 18 * 60;  // デフォルト 18:00
    private float doorRefreshTimer = 0f;

    // クリア済みクエストのキャッシュ（本日クリアしたスケジュールキー）
    private HashSet<string> clearedQuestKeysToday = new HashSet<string>();

    // DBから取得した現在のステータス（exp = つぎのレベルまでの残り経験値）
    private int currentLevel = 5;
    private int remainingExpToNextLevel = 200;
    private int currentCoins = 150;

    // キャラクター選択状態（0:CH001, 1:CH002, 2:CH003, 3:CH004）
    private static readonly string[] CharacterIdTable = { "CH001", "CH002", "CH003", "CH004" };
    private int confirmedCharacterIndex = 0;
    private int pendingCharacterIndex = 0;

    // 着せ替え状態（0:デフォルト, 1:かいぞく, 2:おうさま・おひめさま）※DB＋ローカルキャッシュにユーザー別保存
    private int confirmedCostumeIndex = 0;
    private int pendingCostumeIndex = 0;
    private bool isPirateCostumeOwned = false;
    private bool isCostume2Owned = false;
    private int pendingPurchaseCostumeIndex = -1;

    private float remainingSeconds = 0f;
    private float initialSeconds = 0f;
    private bool isTimerRunning = false;

    private string GetUserCharacterPrefKey() => $"SelectedCharacterIndex_{GetCurrentUserId()}";
    private string GetUserCostumePrefKey() => $"SelectedCostumeIndex_{GetCurrentUserId()}";
    private string GetUserPirateOwnedPrefKey() => $"OwnedPirateCostume_{GetCurrentUserId()}";
    private string GetUserCostume2OwnedPrefKey() => $"OwnedCostume2_{GetCurrentUserId()}";
    private string GetUserClearedQuestsPrefKey() => $"ClearedQuests_{GetCurrentUserId()}_{DateTime.Today:yyyyMMdd}";

    private string BuildQuestUniqueKey(QuestData q, string doorLabel)
    {
        if (q == null) return "";
        if (!string.IsNullOrWhiteSpace(q.scheduleId))
        {
            return $"SCH_{q.scheduleId.Trim()}";
        }
        string door = !string.IsNullOrWhiteSpace(q.GetDoorType()) ? q.GetDoorType().Trim() : doorLabel;
        return $"{door}_{q.GetId()}";
    }

    private void LoadClearedQuestsCache()
    {
        clearedQuestKeysToday.Clear();
        string raw = PlayerPrefs.GetString(GetUserClearedQuestsPrefKey(), "");
        if (string.IsNullOrEmpty(raw)) return;

        string[] parts = raw.Split('|');
        for (int i = 0; i < parts.Length; i++)
        {
            if (!string.IsNullOrWhiteSpace(parts[i]))
            {
                clearedQuestKeysToday.Add(parts[i].Trim());
            }
        }
    }

    private void SaveClearedQuestsCache()
    {
        string joined = string.Join("|", clearedQuestKeysToday);
        PlayerPrefs.SetString(GetUserClearedQuestsPrefKey(), joined);
        PlayerPrefs.Save();
    }

    private void MarkQuestAsCleared(QuestData q, string doorLabel)
    {
        if (q == null) return;
        q.isCleared = 1;
        string key = BuildQuestUniqueKey(q, doorLabel);
        if (!string.IsNullOrEmpty(key))
        {
            clearedQuestKeysToday.Add(key);
            SaveClearedQuestsCache();
        }
    }

    private bool IsQuestAlreadyCleared(QuestData q, string doorLabel)
    {
        if (q == null) return false;
        if (q.GetIsCleared()) return true;

        string key = BuildQuestUniqueKey(q, doorLabel);
        return !string.IsNullOrEmpty(key) && clearedQuestKeysToday.Contains(key);
    }

    private bool IsCostumeOwned(int costumeIndex)
    {
        if (costumeIndex == 0) return true;
        if (costumeIndex == 1) return isPirateCostumeOwned;
        if (costumeIndex == 2) return isCostume2Owned;
        return false;
    }

    private int GetCostumePrice(int costumeIndex)
    {
        if (costumeIndex == 1) return pirateCostumePrice;
        if (costumeIndex == 2) return costume2Price;
        return 0;
    }

    private string GetCostumeName(int costumeIndex)
    {
        if (costumeIndex == 1) return string.IsNullOrEmpty(pirateCostumeName) ? "かいぞく" : pirateCostumeName;
        if (costumeIndex == 2)
        {
            bool isBoy = (confirmedCharacterIndex == 0 || confirmedCharacterIndex == 2);
            return isBoy ? "おうさま" : "おひめさま";
        }
        return "いつものふく";
    }

    private void LoadLocalUserCostumeCache()
    {
        isPirateCostumeOwned = PlayerPrefs.GetInt(GetUserPirateOwnedPrefKey(), 0) == 1;
        isCostume2Owned = PlayerPrefs.GetInt(GetUserCostume2OwnedPrefKey(), 0) == 1;
        confirmedCostumeIndex = Mathf.Clamp(PlayerPrefs.GetInt(GetUserCostumePrefKey(), 0), 0, 2);
        if (!IsCostumeOwned(confirmedCostumeIndex))
        {
            confirmedCostumeIndex = 0;
        }
        pendingCostumeIndex = confirmedCostumeIndex;
    }

    private void SaveLocalUserCostumeCache()
    {
        PlayerPrefs.SetInt(GetUserCharacterPrefKey(), confirmedCharacterIndex);
        PlayerPrefs.SetInt(GetUserPirateOwnedPrefKey(), isPirateCostumeOwned ? 1 : 0);
        PlayerPrefs.SetInt(GetUserCostume2OwnedPrefKey(), isCostume2Owned ? 1 : 0);
        PlayerPrefs.SetInt(GetUserCostumePrefKey(), confirmedCostumeIndex);
        PlayerPrefs.Save();
    }

    private int CharacterIdToIndex(string characterId)
    {
        if (string.IsNullOrEmpty(characterId)) return 0;
        for (int i = 0; i < CharacterIdTable.Length; i++)
        {
            if (string.Equals(CharacterIdTable[i], characterId.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }
        return 0;
    }

    private string IndexToCharacterId(int index)
    {
        if (index >= 0 && index < CharacterIdTable.Length)
        {
            return CharacterIdTable[index];
        }
        return "CH001";
    }

    private void Start()
    {
        confirmedCharacterIndex = Mathf.Clamp(PlayerPrefs.GetInt(GetUserCharacterPrefKey(), 0), 0, CharacterIdTable.Length - 1);
        pendingCharacterIndex = confirmedCharacterIndex;
        LoadLocalUserCostumeCache();
        LoadClearedQuestsCache();

        if (purchaseConfirmDialog != null)
        {
            purchaseConfirmDialog.SetActive(false);
        }

        ShowPanel(Tobirasentaku);
        RefreshDoorButtons();
        BindCharacterButtons();
        BindCostumeButtons();
        ApplyCharacterVisual(confirmedCharacterIndex);
        UpdateCharacterSelectionFrames(pendingCharacterIndex);
        UpdateCostumeUI();

        if (childNameText != null && !string.IsNullOrEmpty(UserSession.ChildName))
        {
            childNameText.text = UserSession.ChildName;
        }

        UpdateTimerUI(defaultSeconds);
        UpdateStatusUI();
        FetchTimeZones();
        FetchUserStatus();
        FetchQuests();
    }

    private void Update()
    {
        // 扉選択画面表示中は1秒ごとに現在時刻とDB開始時刻を比較して扉ロックを更新
        if (Tobirasentaku != null && Tobirasentaku.activeSelf)
        {
            doorRefreshTimer += Time.deltaTime;
            if (doorRefreshTimer >= 1f)
            {
                doorRefreshTimer = 0f;
                RefreshDoorButtons();
            }
        }

        if (!isTimerRunning) return;

        remainingSeconds -= Time.deltaTime;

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

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            SaveLocalUserCostumeCache();
            SaveClearedQuestsCache();
        }
    }

    private void OnApplicationQuit()
    {
        SaveLocalUserCostumeCache();
        SaveClearedQuestsCache();
    }

    // ==========================================
    // キャラクター変更・おともキャラ連動反映処理
    // ==========================================
    private void BindCharacterButtons()
    {
        if (selectBoy1Button != null)
        {
            selectBoy1Button.onClick.RemoveAllListeners();
            selectBoy1Button.onClick.AddListener(() => OnSelectCharacter(0));
        }
        if (selectGirl1Button != null)
        {
            selectGirl1Button.onClick.RemoveAllListeners();
            selectGirl1Button.onClick.AddListener(() => OnSelectCharacter(1));
        }
        if (selectBoy2Button != null)
        {
            selectBoy2Button.onClick.RemoveAllListeners();
            selectBoy2Button.onClick.AddListener(() => OnSelectCharacter(2));
        }
        if (selectGirl2Button != null)
        {
            selectGirl2Button.onClick.RemoveAllListeners();
            selectGirl2Button.onClick.AddListener(() => OnSelectCharacter(3));
        }
        if (confirmCharacterButton != null)
        {
            confirmCharacterButton.onClick.RemoveAllListeners();
            confirmCharacterButton.onClick.AddListener(OnClickConfirmCharacter);
        }
    }

    public void OnSelectCharacter(int index)
    {
        if (index < 0 || index >= CharacterIdTable.Length) return;
        pendingCharacterIndex = index;
        UpdateCharacterSelectionFrames(pendingCharacterIndex);
    }

    private void UpdateCharacterSelectionFrames(int selectedIndex)
    {
        if (characterSelectionFrames == null) return;
        for (int i = 0; i < characterSelectionFrames.Length; i++)
        {
            if (characterSelectionFrames[i] != null)
            {
                characterSelectionFrames[i].SetActive(i == selectedIndex);
            }
        }
    }

    public void OnClickConfirmCharacter()
    {
        confirmedCharacterIndex = pendingCharacterIndex;
        SaveLocalUserCostumeCache();

        ApplyCharacterVisual(confirmedCharacterIndex);
        SaveUserStatusToDb();

        if (Kyarakutahyouzi != null)
        {
            ShowPanel(Kyarakutahyouzi);
        }
    }

    // ==========================================
    // 着せ替え（Lockマーク・価格表記・購入確認・DB保存）
    // ==========================================
    private void BindCostumeButtons()
    {
        if (selectDefaultCostumeButton != null)
        {
            selectDefaultCostumeButton.onClick.RemoveAllListeners();
            selectDefaultCostumeButton.onClick.AddListener(() => OnSelectCostume(0));
        }
        if (selectPirateCostumeButton != null)
        {
            selectPirateCostumeButton.onClick.RemoveAllListeners();
            selectPirateCostumeButton.onClick.AddListener(() => OnSelectCostume(1));
        }
        if (selectCostume2Button != null)
        {
            selectCostume2Button.onClick.RemoveAllListeners();
            selectCostume2Button.onClick.AddListener(() => OnSelectCostume(2));
        }
        if (confirmCostumeButton != null)
        {
            confirmCostumeButton.onClick.RemoveAllListeners();
            confirmCostumeButton.onClick.AddListener(OnClickConfirmCostume);
        }
        if (purchaseYesButton != null)
        {
            purchaseYesButton.onClick.RemoveAllListeners();
            purchaseYesButton.onClick.AddListener(OnClickConfirmPurchaseYes);
        }
        if (purchaseNoButton != null)
        {
            purchaseNoButton.onClick.RemoveAllListeners();
            purchaseNoButton.onClick.AddListener(OnClickConfirmPurchaseNo);
        }
    }

    public void OnSelectCostume(int costumeIndex)
    {
        pendingCostumeIndex = Mathf.Clamp(costumeIndex, 0, 2);

        if (IsCostumeOwned(pendingCostumeIndex))
        {
            confirmedCostumeIndex = pendingCostumeIndex;
            SaveLocalUserCostumeCache();
            ApplyCharacterVisual(confirmedCharacterIndex);
            UpdateCostumeUI();
            SaveUserStatusToDb();

            if (costumeSpeechObject != null)
            {
                string msg = pendingCostumeIndex == 0
                    ? "いつもの ふくに きがえたよ！"
                    : $"{GetCostumeName(pendingCostumeIndex)}の ふくに きがえたよ！";
                SetTextToObjects(new GameObject[] { costumeSpeechObject }, msg);
            }
            return;
        }

        ApplyCharacterVisualWithCostume(confirmedCharacterIndex, pendingCostumeIndex);
        UpdateCostumeUI();
        TryOpenPurchaseDialog(pendingCostumeIndex);
    }

    public void OnClickConfirmCostume()
    {
        if (!IsCostumeOwned(pendingCostumeIndex))
        {
            TryOpenPurchaseDialog(pendingCostumeIndex);
            return;
        }

        confirmedCostumeIndex = pendingCostumeIndex;
        SaveLocalUserCostumeCache();
        ApplyCharacterVisual(confirmedCharacterIndex);
        UpdateCostumeUI();
        SaveUserStatusToDb();
    }

    private void TryOpenPurchaseDialog(int costumeIndex)
    {
        int price = GetCostumePrice(costumeIndex);
        string cName = GetCostumeName(costumeIndex);

        if (currentCoins < price)
        {
            if (costumeSpeechObject != null)
            {
                SetTextToObjects(new GameObject[] { costumeSpeechObject }, $"コインが たりないよ！（{price}コイン ひつよう）");
            }
            return;
        }

        pendingPurchaseCostumeIndex = costumeIndex;

        if (purchaseConfirmDialog != null)
        {
            if (purchaseConfirmMessageObj != null)
            {
                SetTextToObjects(new GameObject[] { purchaseConfirmMessageObj }, $"{price}コインで\n{cName}の ふくを 購入する？");
            }
            purchaseConfirmDialog.SetActive(true);
        }
        else
        {
            OnClickConfirmPurchaseYes();
        }
    }

    public void OnClickConfirmPurchaseYes()
    {
        if (purchaseConfirmDialog != null)
        {
            purchaseConfirmDialog.SetActive(false);
        }

        int targetIndex = pendingPurchaseCostumeIndex > 0 ? pendingPurchaseCostumeIndex : pendingCostumeIndex;
        if (targetIndex <= 0 || IsCostumeOwned(targetIndex)) return;

        int price = GetCostumePrice(targetIndex);
        if (currentCoins < price)
        {
            if (costumeSpeechObject != null)
            {
                SetTextToObjects(new GameObject[] { costumeSpeechObject }, $"コインが たりないよ！（{price}コイン ひつよう）");
            }
            return;
        }

        currentCoins -= price;
        if (targetIndex == 1) isPirateCostumeOwned = true;
        if (targetIndex == 2) isCostume2Owned = true;

        confirmedCostumeIndex = targetIndex;
        pendingCostumeIndex = targetIndex;
        pendingPurchaseCostumeIndex = -1;

        SaveLocalUserCostumeCache();
        UpdateStatusUI();
        ApplyCharacterVisual(confirmedCharacterIndex);
        UpdateCostumeUI();

        SaveUserStatusToDb();

        if (costumeSpeechObject != null)
        {
            SetTextToObjects(new GameObject[] { costumeSpeechObject }, $"{GetCostumeName(targetIndex)}の ふくを ゲットしたよ！");
        }
    }

    public void OnClickConfirmPurchaseNo()
    {
        if (purchaseConfirmDialog != null)
        {
            purchaseConfirmDialog.SetActive(false);
        }

        pendingPurchaseCostumeIndex = -1;
        pendingCostumeIndex = confirmedCostumeIndex;
        ApplyCharacterVisual(confirmedCharacterIndex);
        UpdateCostumeUI();
    }

    private void UpdateCostumeUI()
    {
        if (pirateLockOverlay != null)
        {
            pirateLockOverlay.SetActive(!isPirateCostumeOwned);
        }
        if (piratePriceTextObj != null)
        {
            piratePriceTextObj.SetActive(!isPirateCostumeOwned);
            if (!isPirateCostumeOwned)
            {
                SetTextToObjects(new GameObject[] { piratePriceTextObj }, $"{pirateCostumePrice}コイン");
            }
        }

        if (costume2LockOverlay != null)
        {
            costume2LockOverlay.SetActive(!isCostume2Owned);
        }
        if (costume2PriceTextObj != null)
        {
            costume2PriceTextObj.SetActive(!isCostume2Owned);
            if (!isCostume2Owned)
            {
                SetTextToObjects(new GameObject[] { costume2PriceTextObj }, $"{costume2Price}コイン");
            }
        }

        if (confirmCostumeButton != null)
        {
            string label;
            if (!IsCostumeOwned(pendingCostumeIndex))
            {
                int price = GetCostumePrice(pendingCostumeIndex);
                label = currentCoins >= price
                    ? $"かう（{price}コイン）"
                    : $"コイン不足（{price}）";
            }
            else if (pendingCostumeIndex == confirmedCostumeIndex)
            {
                label = "きがえずみ";
            }
            else
            {
                label = "きがえる！";
            }
            SetTextToObjects(new GameObject[] { confirmCostumeButton.gameObject }, label);
        }

        if (costumeSpeechObject != null)
        {
            if (!IsCostumeOwned(pendingCostumeIndex))
            {
                int price = GetCostumePrice(pendingCostumeIndex);
                string cName = GetCostumeName(pendingCostumeIndex);
                SetTextToObjects(new GameObject[] { costumeSpeechObject },
                    currentCoins >= price
                        ? $"{cName}（{price}コイン）"
                        : $"コインが たりないよ！（{price}コイン）");
            }
            else
            {
                SetTextToObjects(new GameObject[] { costumeSpeechObject }, "すきな ふくを えらんでね");
            }
        }
    }

    private void ApplyCharacterVisual(int index)
    {
        ApplyCharacterVisualWithCostume(index, confirmedCostumeIndex);
    }

    private void ApplyCharacterVisualWithCostume(int index, int costumeIndex)
    {
        Sprite selectedSprite = (characterSprites != null && index < characterSprites.Length) ? characterSprites[index] : null;
        Texture selectedTexture = (characterTextures != null && index < characterTextures.Length) ? characterTextures[index] : null;

        if (costumeIndex == 1)
        {
            if (pirateCharacterSprites != null && index < pirateCharacterSprites.Length && pirateCharacterSprites[index] != null)
                selectedSprite = pirateCharacterSprites[index];
            if (pirateCharacterTextures != null && index < pirateCharacterTextures.Length && pirateCharacterTextures[index] != null)
                selectedTexture = pirateCharacterTextures[index];
        }
        else if (costumeIndex == 2)
        {
            if (costume2CharacterSprites != null && index < costume2CharacterSprites.Length && costume2CharacterSprites[index] != null)
                selectedSprite = costume2CharacterSprites[index];
            if (costume2CharacterTextures != null && index < costume2CharacterTextures.Length && costume2CharacterTextures[index] != null)
                selectedTexture = costume2CharacterTextures[index];
        }

        if (targetCharacterImages != null && selectedSprite != null)
        {
            for (int i = 0; i < targetCharacterImages.Length; i++)
            {
                if (targetCharacterImages[i] != null)
                {
                    targetCharacterImages[i].sprite = selectedSprite;
                }
            }
        }

        if (targetCharacterRawImages != null && selectedTexture != null)
        {
            for (int i = 0; i < targetCharacterRawImages.Length; i++)
            {
                if (targetCharacterRawImages[i] != null)
                {
                    targetCharacterRawImages[i].texture = selectedTexture;
                }
            }
        }

        if (targetCompanionImages != null && companionSprites != null && index < companionSprites.Length && companionSprites[index] != null)
        {
            for (int i = 0; i < targetCompanionImages.Length; i++)
            {
                if (targetCompanionImages[i] != null)
                {
                    targetCompanionImages[i].sprite = companionSprites[index];
                }
            }
        }

        if (targetCompanionRawImages != null && companionTextures != null && index < companionTextures.Length && companionTextures[index] != null)
        {
            for (int i = 0; i < targetCompanionRawImages.Length; i++)
            {
                if (targetCompanionRawImages[i] != null)
                {
                    targetCompanionRawImages[i].texture = companionTextures[index];
                }
            }
        }

        if (mainCharacterNameObject != null && mainCharacterNames != null && index >= 0 && index < mainCharacterNames.Length)
        {
            SetTextToObjects(new GameObject[] { mainCharacterNameObject }, mainCharacterNames[index]);
        }

        if (companionCharacterNameObject != null && companionCharacterNames != null && index >= 0 && index < companionCharacterNames.Length)
        {
            SetTextToObjects(new GameObject[] { companionCharacterNameObject }, companionCharacterNames[index]);
        }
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

        currentCoins += gainedCoins;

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
    // 扉選択の時間帯制御（DBの開始時刻と現在時刻を比較）
    // ==========================================
    public void FetchTimeZones()
    {
        if (ApiClient.Instance == null) return;

        string userId = GetCurrentUserId();
        StartCoroutine(ApiClient.Instance.GetRequest(
            $"/timezone?userId={userId}",
            onSuccess: (json) =>
            {
                TimeZoneResponse tz = JsonUtility.FromJson<TimeZoneResponse>(json);
                if (tz != null &&
                    ParseTimeToMinutes(tz.GetMorningStart(), out int mMin) &&
                    ParseTimeToMinutes(tz.GetDayStart(), out int dMin) &&
                    ParseTimeToMinutes(tz.GetNightStart(), out int nMin) &&
                    mMin < dMin && dMin < nMin)
                {
                    morningStartMinutes = mMin;
                    dayStartMinutes = dMin;
                    nightStartMinutes = nMin;
                    RefreshDoorButtons();
                }
            },
            onError: (err) => Debug.LogError($"[子供] 時間帯取得エラー: {err}")
        ));
    }

    private bool ParseTimeToMinutes(string raw, out int totalMinutes)
    {
        totalMinutes = 0;
        if (string.IsNullOrWhiteSpace(raw)) return false;

        string[] parts = raw.Trim().Replace("：", ":").Split(':');
        if (parts.Length < 2) return false;

        if (!int.TryParse(parts[0], out int h) || !int.TryParse(parts[1], out int m)) return false;
        if (h < 0 || h > 23 || m < 0 || m > 59) return false;

        totalMinutes = h * 60 + m;
        return true;
    }

    public void RefreshDoorButtons()
    {
        TimeSlot currentSlot = GetCurrentTimeSlot();
        SetDoorButtonState(hairuMorningButton, currentSlot == TimeSlot.Morning);
        SetDoorButtonState(hairuDayButton, currentSlot == TimeSlot.Day);
        SetDoorButtonState(hairuNightButton, currentSlot == TimeSlot.Night);
    }

    private TimeSlot GetCurrentTimeSlot()
    {
        int nowMinutes = overrideHourForTest
            ? (testHour * 60 + testMinute)
            : (DateTime.Now.Hour * 60 + DateTime.Now.Minute);

        if (nowMinutes >= morningStartMinutes && nowMinutes < dayStartMinutes)
        {
            return TimeSlot.Morning;
        }
        if (nowMinutes >= dayStartMinutes && nowMinutes < nightStartMinutes)
        {
            return TimeSlot.Day;
        }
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
    // スケジュール抽出とボタン生成（クリア済みクエストは除外）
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
            if (IsQuestAlreadyCleared(q, doorLabel))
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
        if (targetPanel == Tobirasentaku)
        {
            FetchTimeZones();
            RefreshDoorButtons();
        }
        if (targetPanel == Kuesutosentaku)
        {
            if (string.IsNullOrEmpty(currentDoorLabel)) currentDoorLabel = GetCurrentDoorLabel();
            ApplyQuestsToSelectScreen(currentDoorLabel);
        }
        if (targetPanel == Kyarakutajenkou)
        {
            pendingCharacterIndex = confirmedCharacterIndex;
            UpdateCharacterSelectionFrames(pendingCharacterIndex);
        }
        if (targetPanel == Kyarakutakisekae)
        {
            pendingCostumeIndex = confirmedCostumeIndex;
            UpdateCostumeUI();
        }

        if (Tobirasentaku != null) Tobirasentaku.SetActive(targetPanel == Tobirasentaku);
        if (Kuesutosentaku != null) Kuesutosentaku.SetActive(targetPanel == Kuesutosentaku);
        if (Kuesutozikkou != null) Kuesutozikkou.SetActive(targetPanel == Kuesutozikkou);
        if (Kuesutozikkouhousyu != null) Kuesutozikkouhousyu.SetActive(targetPanel == Kuesutozikkouhousyu);
        if (Kuesutozikkousippai != null) Kuesutozikkousippai.SetActive(targetPanel == Kuesutozikkousippai);
        if (Kyarakutahyouzi != null) Kyarakutahyouzi.SetActive(targetPanel == Kyarakutahyouzi);
        if (Kyarakutakisekae != null) Kyarakutakisekae.SetActive(targetPanel == Kyarakutakisekae);
        if (Kyarakutajenkou != null) Kyarakutajenkou.SetActive(targetPanel == Kyarakutajenkou);
        if (purchaseConfirmDialog != null) purchaseConfirmDialog.SetActive(false);

        ApplyCharacterVisual(confirmedCharacterIndex);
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
        // シーン遷移（タイトル戻り・ログアウト）前に現在のキャラ・衣装・クリア状態を確実に保存
        SaveLocalUserCostumeCache();
        SaveClearedQuestsCache();
        SaveUserStatusToDb();

        SceneManager.LoadScene(sceneName);
    }

    // ==========================================
    // API 通信（ステータス＆購入済み衣装の取得・保存 / クエスト取得 / ログ送信）
    // ==========================================
    private string GetCurrentUserId()
    {
        return string.IsNullOrEmpty(UserSession.UserId) ? "U001" : UserSession.UserId;
    }

    public void FetchUserStatus()
    {
        string userId = GetCurrentUserId();

        // 1. まずローカルキャッシュ（ユーザーID別）から確実に復元
        confirmedCharacterIndex = Mathf.Clamp(PlayerPrefs.GetInt(GetUserCharacterPrefKey(), 0), 0, CharacterIdTable.Length - 1);
        pendingCharacterIndex = confirmedCharacterIndex;
        LoadLocalUserCostumeCache();
        LoadClearedQuestsCache();

        ApplyCharacterVisual(confirmedCharacterIndex);
        UpdateCharacterSelectionFrames(pendingCharacterIndex);
        UpdateCostumeUI();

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

                    // キャラクター：DBに有効なIDがあれば反映、空ならローカル維持
                    string dbCharId = status.GetCharacterId();
                    if (!string.IsNullOrEmpty(dbCharId))
                    {
                        confirmedCharacterIndex = CharacterIdToIndex(dbCharId);
                        pendingCharacterIndex = confirmedCharacterIndex;
                        PlayerPrefs.SetInt(GetUserCharacterPrefKey(), confirmedCharacterIndex);
                        PlayerPrefs.Save();
                    }

                    // 購入済みフラグ：DBまたはローカルのどちらかでtrueなら所持扱い
                    isPirateCostumeOwned = status.GetIsPirateOwned() || isPirateCostumeOwned;
                    isCostume2Owned = status.GetIsCostume2Owned() || isCostume2Owned;

                    // 着用衣装：DBが未対応(0)の場合はローカルの選択衣装を維持し、DBにも再同期
                    int dbCostume = Mathf.Clamp(status.GetSelectedCostume(), 0, 2);
                    if (dbCostume > 0 && IsCostumeOwned(dbCostume))
                    {
                        confirmedCostumeIndex = dbCostume;
                    }
                    else if (!IsCostumeOwned(confirmedCostumeIndex))
                    {
                        confirmedCostumeIndex = 0;
                    }
                    pendingCostumeIndex = confirmedCostumeIndex;
                    SaveLocalUserCostumeCache();

                    UpdateStatusUI();
                    UpdateCostumeUI();
                    ApplyCharacterVisual(confirmedCharacterIndex);
                    UpdateCharacterSelectionFrames(pendingCharacterIndex);

                    // DB側とローカル側にズレがあれば最新状態をDBへ送信
                    if (dbCostume != confirmedCostumeIndex)
                    {
                        SaveUserStatusToDb();
                    }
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
            coins = currentCoins,
            characterId = IndexToCharacterId(confirmedCharacterIndex),
            isPirateOwned = isPirateCostumeOwned ? 1 : 0,
            isCostume2Owned = isCostume2Owned ? 1 : 0,
            selectedCostume = confirmedCostumeIndex
        };

        string json = JsonUtility.ToJson(req);
        StartCoroutine(ApiClient.Instance.PostRequest(
            "/status/update",
            json,
            onSuccess: (res) => Debug.Log($"[子供] DBステータス更新成功: Lv.{currentLevel}, コイン:{currentCoins}, キャラ:{req.characterId}, 海賊所持:{req.isPirateOwned}, 衣装2所持:{req.isCostume2Owned}, 着用:{req.selectedCostume}"),
            onError: (err) => Debug.LogWarning($"[子供] DBステータス更新スキップ/エラー: {err}")
        ));
    }

    // ==========================================
    // テスト用：DBとUnityローカルデータを初期状態へ一括リセット
    // ==========================================
    [ContextMenu("現在のユーザーデータを初期化（DB＋ローカル）")]
    public void ResetAllUserProgress()
    {
        currentLevel = 1;
        remainingExpToNextLevel = GetRequiredExpForLevel(1); // 25
        currentCoins = 300; // すぐ購入テストしたい場合は300（0にしたい場合は0に変更）

        confirmedCharacterIndex = 0; // CH001（おとこのこ1）
        pendingCharacterIndex = 0;

        isPirateCostumeOwned = false;
        isCostume2Owned = false;
        confirmedCostumeIndex = 0;   // デフォルト服
        pendingCostumeIndex = 0;
        pendingPurchaseCostumeIndex = -1;

        clearedQuestKeysToday.Clear();
        foreach (var q in allQuests)
        {
            if (q != null) q.isCleared = 0;
        }

        PlayerPrefs.DeleteKey(GetUserCharacterPrefKey());
        PlayerPrefs.DeleteKey(GetUserCostumePrefKey());
        PlayerPrefs.DeleteKey(GetUserPirateOwnedPrefKey());
        PlayerPrefs.DeleteKey(GetUserCostume2OwnedPrefKey());
        PlayerPrefs.DeleteKey(GetUserClearedQuestsPrefKey());
        PlayerPrefs.Save();

        if (purchaseConfirmDialog != null) purchaseConfirmDialog.SetActive(false);
        UpdateStatusUI();
        UpdateCostumeUI();
        ApplyCharacterVisual(confirmedCharacterIndex);
        UpdateCharacterSelectionFrames(pendingCharacterIndex);
        if (!string.IsNullOrEmpty(currentDoorLabel))
        {
            ApplyQuestsToSelectScreen(currentDoorLabel);
        }

        SaveUserStatusToDb();

        Debug.Log($"[子供] ユーザー({GetCurrentUserId()})のDBとローカルデータを初期化しました");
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

        // クリア済みとして記録し、次回クエスト選択一覧から除外する
        MarkQuestAsCleared(currentSelectedQuest, currentDoorLabel);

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
    private class TimeZoneResponse
    {
        public string morningStart;
        public string morning_start;
        public string dayStart;
        public string day_start;
        public string afternoonStart;
        public string afternoon_start;
        public string nightStart;
        public string night_start;

        public string GetMorningStart() => !string.IsNullOrEmpty(morningStart) ? morningStart : morning_start;
        public string GetDayStart() => !string.IsNullOrEmpty(dayStart) ? dayStart : (!string.IsNullOrEmpty(day_start) ? day_start : (!string.IsNullOrEmpty(afternoonStart) ? afternoonStart : afternoon_start));
        public string GetNightStart() => !string.IsNullOrEmpty(nightStart) ? nightStart : night_start;
    }

    [System.Serializable]
    private class UserStatusData
    {
        public string userId;
        public string characterId;
        public string character_id;
        public int level;
        public int exp;
        public int coins;
        public int isPirateOwned;
        public int is_pirate_owned;
        public int isCostume2Owned;
        public int is_costume2_owned;
        public int selectedCostume;
        public int selected_costume;

        public string GetCharacterId() => !string.IsNullOrEmpty(characterId) ? characterId : character_id;
        public bool GetIsPirateOwned() => isPirateOwned == 1 || is_pirate_owned == 1;
        public bool GetIsCostume2Owned() => isCostume2Owned == 1 || is_costume2_owned == 1;
        public int GetSelectedCostume() => selectedCostume > 0 ? selectedCostume : selected_costume;
    }

    [System.Serializable]
    private class UserStatusUpdateRequest
    {
        public string userId;
        public int level;
        public int exp;
        public int coins;
        public string characterId;
        public int isPirateOwned;
        public int isCostume2Owned;
        public int selectedCostume;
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
        public int isCleared;
        public int is_cleared;
        public string status;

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
        public bool GetIsCleared() => isCleared == 1 || is_cleared == 1 || string.Equals(status, "CLEAR", StringComparison.OrdinalIgnoreCase);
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