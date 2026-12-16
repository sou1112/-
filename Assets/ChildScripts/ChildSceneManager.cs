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

    [System.Serializable]
    public class QuestGifEntry
    {
        [Tooltip("判定するクエスト名キーワードやクエストID（カンマ区切りで複数指定可 例: はみがき,歯磨き,Q002）")]
        public string keywords;
        [Tooltip("一致したときに再生するGIF（拡張子を .bytes に変えたファイル）")]
        public TextAsset gifBytesFile;
    }

    [System.Serializable]
    public class QuestColorStyleEntry
    {
        [Tooltip("判別用の名前・キー（例: 赤, オレンジ, 黄色, 黄緑, みどり, 水色, 青, 紫, ピンク）")]
        public string colorName;
        [Tooltip("DBのcolor値（例: #FF5733）")]
        public string hexCode;
        [Tooltip("ボタンの背景色（インスペクターで自由に色味を調整可能）")]
        public Color buttonColor = Color.white;
        [Tooltip("この色のときだけボタン背景画像を差し替える場合に使用（未設定なら上のButton Colorで着色）")]
        public Sprite customButtonSprite;
        [Tooltip("ボタン内テキストの文字色")]
        public Color textColor = new Color(0.15f, 0.15f, 0.15f, 1f);
    }

    [System.Serializable]
    public class QuestIconEntry
    {
        [Tooltip("判別用ラベル（例: 1. はみがき）")]
        public string label;
        [Tooltip("DBのillustration値（例: Icon_01.png）")]
        public string illustrationKey;
        [Tooltip("Assets/images/QuestIcons/ 内の対応Sprite")]
        public Sprite iconSprite;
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

    [Header("2. Tobirasentaku：朝昼夜の扉ボタン＆settingsテーブル連携")]
    [SerializeField] private string settingsEndpoint = "/settings"; // settingsテーブル取得APIパス
    [SerializeField] private Button hairuMorningButton;
    [SerializeField] private Button hairuDayButton;
    [SerializeField] private Button hairuNightButton;
    [SerializeField] private float lockedButtonAlpha = 0.45f;
    [SerializeField] private bool overrideHourForTest = false;
    [SerializeField][Range(0, 23)] private int testHour = 8;
    [SerializeField][Range(0, 59)] private int testMinute = 0;

    [Header("3. Kuesutosentaku：ボタン自動生成＆色・見た目カスタマイズ")]
    [SerializeField] private Transform questButtonContainer;
    [SerializeField] private Button questButtonPrefab;
    [SerializeField] private bool overrideButtonColorFromDb = true; // falseにするとDBの色を上書きせずプレハブの見た目をそのまま使う
    [SerializeField]
    private List<QuestColorStyleEntry> questColorStyles = new List<QuestColorStyleEntry>
    {
        new QuestColorStyleEntry { colorName = "赤",       hexCode = "#FF5733", buttonColor = new Color(1.00f, 0.34f, 0.20f) },
        new QuestColorStyleEntry { colorName = "オレンジ", hexCode = "#FF9800", buttonColor = new Color(1.00f, 0.60f, 0.00f) },
        new QuestColorStyleEntry { colorName = "黄色",     hexCode = "#FFEB3B", buttonColor = new Color(1.00f, 0.92f, 0.23f) },
        new QuestColorStyleEntry { colorName = "黄緑",     hexCode = "#8BC34A", buttonColor = new Color(0.55f, 0.76f, 0.29f) },
        new QuestColorStyleEntry { colorName = "みどり",   hexCode = "#4CAF50", buttonColor = new Color(0.30f, 0.69f, 0.31f) },
        new QuestColorStyleEntry { colorName = "水色",     hexCode = "#33A1FF", buttonColor = new Color(0.20f, 0.63f, 1.00f) },
        new QuestColorStyleEntry { colorName = "青",       hexCode = "#2196F3", buttonColor = new Color(0.13f, 0.59f, 0.95f) },
        new QuestColorStyleEntry { colorName = "紫",       hexCode = "#9C27B0", buttonColor = new Color(0.61f, 0.15f, 0.69f) },
        new QuestColorStyleEntry { colorName = "ピンク",   hexCode = "#FF69B4", buttonColor = new Color(1.00f, 0.41f, 0.71f) }
    };

    [Header("3-2. Kuesutosentaku：クエストアイコン設定（DBの illustration 連携）")]
    [SerializeField] private string questIconChildObjectName = "QuestIcon"; // ボタンプレハブ内のアイコン用Imageオブジェクト名
    [SerializeField] private Image selectedQuestDetailIconImage;             // クエスト実行画面にも同じアイコンを出す場合（任意）
    [SerializeField]
    private List<QuestIconEntry> questIconStyles = new List<QuestIconEntry>
    {
        new QuestIconEntry { label = "1. はみがき",     illustrationKey = "Icon_01.png" },
        new QuestIconEntry { label = "2. お風呂",       illustrationKey = "Icon_02.png" },
        new QuestIconEntry { label = "3. 着替え",       illustrationKey = "Icon_03.png" },
        new QuestIconEntry { label = "4. 掃除・片付け", illustrationKey = "Icon_04.png" },
        new QuestIconEntry { label = "5. ごはん",       illustrationKey = "Icon_05.png" },
        new QuestIconEntry { label = "6. 手洗い",       illustrationKey = "Icon_06.png" },
        new QuestIconEntry { label = "7. 勉強",         illustrationKey = "Icon_07.png" },
        new QuestIconEntry { label = "8. おでかけ",     illustrationKey = "Icon_08.png" },
        new QuestIconEntry { label = "9. 寝る",         illustrationKey = "Icon_09.png" },
        new QuestIconEntry { label = "10. 汎用",        illustrationKey = "Icon_10.png" }
    };

    [Header("3-3. 緊急クエスト通知（扉別に is_urgent = 1 のとき表示・クリアで非表示）")]
    [SerializeField] private GameObject morningUrgentBadge;         // あさのとびら専用「きんきゅうクエストはっせい！」
    [SerializeField] private GameObject dayUrgentBadge;             // ひるのとびら専用「きんきゅうクエストはっせい！」
    [SerializeField] private GameObject nightUrgentBadge;           // よるのとびら専用「きんきゅうクエストはっせい！」
    [SerializeField] private GameObject[] urgentQuestBannerObjects; // 現在選択中の扉に緊急クエストがあるとき表示する通知枠（扉専用バッジと重複させない）
    [SerializeField] private string urgentQuestMessage = "きんきゅうクエストはっせい！";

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

    [Header("10-3. 衣装3（一年生：レベル50以上 かつ 9999コイン絶対条件・全キャラ共通）")]
    [SerializeField] private Button selectCostume3Button;       // 衣装3ボタン（一年生）
    [SerializeField] private string costume3Name = "一年生";
    [SerializeField] private int costume3RequiredLevel = 50;    // 絶対条件：レベル50以上
    [SerializeField] private int costume3Price = 9999;          // 絶対条件：9999コイン
    [SerializeField] private GameObject costume3LockOverlay;    // 衣装3の暗幕＋鍵マーク親オブジェクト
    [SerializeField] private GameObject costume3PriceTextObj;   // 衣装3の条件表示テキストオブジェクト
    [SerializeField] private Sprite costume3SharedSprite;         // どのキャラを選んでいても表示する共通Sprite
    [SerializeField] private Texture costume3SharedTexture;       // どのキャラを選んでいても表示する共通Texture

    [Header("10-4. 購入確認ダイアログ（「購入する？」ポップアップ）")]
    [SerializeField] private GameObject purchaseConfirmDialog;    // Kyarakuta-kounyuu（初期状態は非表示）
    [SerializeField] private GameObject purchaseConfirmMessageObj; // kakunin
    [SerializeField] private Button purchaseYesButton;             // kau
    [SerializeField] private Button purchaseNoButton;              // yameru

    [Header("11. クエスト実行画面のGIF再生（インスペクターの＋で自由に追加可能）")]
    [SerializeField] private GifPlayerUI questActionGifPlayer;     // RawImageに付けたGifPlayerUIコンポーネント
    [SerializeField] private GameObject questActionGifDisplayObj;   // GIF表示用のRawImageオブジェクト
    [SerializeField]
    private List<QuestGifEntry> questActionGifs = new List<QuestGifEntry>
    {
        new QuestGifEntry { keywords = "はみがき,歯磨き,歯みがき,Q002" },
        new QuestGifEntry { keywords = "おふろ,お風呂,ふろ,風呂,Q003" }
    };
    [SerializeField] private TextAsset defaultQuestGifBytes;        // 上記のどれにも当てはまらない場合のGIF（.bytes）

    private List<QuestData> allQuests = new List<QuestData>();
    private List<QuestData> activeDoorQuests = new List<QuestData>();
    private List<Button> spawnedButtons = new List<Button>();
    private readonly Dictionary<string, string> questMasterColors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> questMasterIllustrations = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, int> questMasterUrgentFlags = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    private QuestData currentSelectedQuest = null;
    private string currentDoorLabel = "朝";

    // settingsテーブルから取得した朝・昼・夜の開始時刻（0時からの経過分数）
    private int morningStartMinutes = 6 * 60; // 06:00:00
    private int dayStartMinutes = 12 * 60;    // 12:00:00
    private int nightStartMinutes = 16 * 60;  // 16:00:00
    private float doorRefreshTimer = 0f;

    // クリア済みクエストのキャッシュ（本日クリアしたスケジュールキー）
    private HashSet<string> clearedQuestKeysToday = new HashSet<string>();
    // 単発クエスト（「なし」）用の恒久クリア済みキー（一度クリアしたら翌日以降も復活しない）
    private HashSet<string> clearedOneTimeQuestKeys = new HashSet<string>();

    // DBから取得した現在のステータス（exp = つぎのレベルまでの残り経験値）
    private int currentLevel = 5;
    private int remainingExpToNextLevel = 200;
    private int currentCoins = 150;

    // キャラクター選択状態（0:CH001, 1:CH002, 2:CH003, 3:CH004）
    private static readonly string[] CharacterIdTable = { "CH001", "CH002", "CH003", "CH004" };
    private int confirmedCharacterIndex = 0;
    private int pendingCharacterIndex = 0;

    // 着せ替え状態（0:デフォルト, 1:かいぞく, 2:おうさま・おひめさま, 3:一年生）※DB＋ローカルキャッシュにユーザー別保存
    private int confirmedCostumeIndex = 0;
    private int pendingCostumeIndex = 0;
    private bool isPirateCostumeOwned = false;
    private bool isCostume2Owned = false;
    private bool isCostume3Owned = false;
    private int pendingPurchaseCostumeIndex = -1;

    private float remainingSeconds = 0f;
    private float initialSeconds = 0f;
    private bool isTimerRunning = false;

    private string GetUserCharacterPrefKey() => $"SelectedCharacterIndex_{GetCurrentUserId()}";
    private string GetUserCostumePrefKey() => $"SelectedCostumeIndex_{GetCurrentUserId()}";
    private string GetUserPirateOwnedPrefKey() => $"OwnedPirateCostume_{GetCurrentUserId()}";
    private string GetUserCostume2OwnedPrefKey() => $"OwnedCostume2_{GetCurrentUserId()}";
    private string GetUserCostume3OwnedPrefKey() => $"OwnedCostume3_{GetCurrentUserId()}";
    private string GetUserClearedQuestsPrefKey() => $"ClearedQuests_{GetCurrentUserId()}_{DateTime.Today:yyyyMMdd}";
    private string GetUserOneTimeClearedQuestsPrefKey() => $"ClearedOneTimeQuests_{GetCurrentUserId()}";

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

    private bool IsOneTimeQuest(QuestData q)
    {
        if (q == null) return false;
        string rule = q.GetRepeatRule();
        if (string.IsNullOrWhiteSpace(rule)) return true;
        string normalized = rule.Trim().ToUpper();
        return normalized == "なし" || normalized == "NONE" || normalized == "ONCE";
    }

    private void LoadClearedQuestsCache()
    {
        clearedQuestKeysToday.Clear();
        string raw = PlayerPrefs.GetString(GetUserClearedQuestsPrefKey(), "");
        if (!string.IsNullOrEmpty(raw))
        {
            string[] parts = raw.Split('|');
            for (int i = 0; i < parts.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(parts[i]))
                {
                    clearedQuestKeysToday.Add(parts[i].Trim());
                }
            }
        }

        clearedOneTimeQuestKeys.Clear();
        string oneTimeRaw = PlayerPrefs.GetString(GetUserOneTimeClearedQuestsPrefKey(), "");
        if (!string.IsNullOrEmpty(oneTimeRaw))
        {
            string[] parts = oneTimeRaw.Split('|');
            for (int i = 0; i < parts.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(parts[i]))
                {
                    clearedOneTimeQuestKeys.Add(parts[i].Trim());
                }
            }
        }
    }

    private void SaveClearedQuestsCache()
    {
        PlayerPrefs.SetString(GetUserClearedQuestsPrefKey(), string.Join("|", clearedQuestKeysToday));
        PlayerPrefs.SetString(GetUserOneTimeClearedQuestsPrefKey(), string.Join("|", clearedOneTimeQuestKeys));
        PlayerPrefs.Save();
    }

    private void MarkQuestAsCleared(QuestData q, string doorLabel)
    {
        if (q == null) return;
        q.isCleared = 1;
        string key = BuildQuestUniqueKey(q, doorLabel);
        if (!string.IsNullOrEmpty(key))
        {
            if (IsOneTimeQuest(q))
            {
                clearedOneTimeQuestKeys.Add(key);
            }
            else
            {
                clearedQuestKeysToday.Add(key);
            }
            SaveClearedQuestsCache();
        }
        UpdateUrgentQuestNoticeUI();
    }

    private bool IsQuestAlreadyCleared(QuestData q, string doorLabel)
    {
        if (q == null) return false;
        if (q.GetIsCleared()) return true;

        string key = BuildQuestUniqueKey(q, doorLabel);
        if (string.IsNullOrEmpty(key)) return false;

        if (IsOneTimeQuest(q))
        {
            return clearedOneTimeQuestKeys.Contains(key);
        }
        return clearedQuestKeysToday.Contains(key);
    }

    private bool IsQuestUrgent(QuestData q)
    {
        if (q == null) return false;
        if (q.GetIsUrgent() == 1) return true;

        string id = q.GetId();
        if (!string.IsNullOrWhiteSpace(id) &&
            questMasterUrgentFlags.TryGetValue(id.Trim(), out int masterUrgent))
        {
            return masterUrgent == 1;
        }
        return false;
    }

    private bool HasActiveUnclearedUrgentQuest(string targetDoorLabel = null)
    {
        if (allQuests == null || allQuests.Count == 0) return false;
        DateTime today = DateTime.Today;
        string checkDoor = !string.IsNullOrWhiteSpace(targetDoorLabel)
            ? targetDoorLabel
            : (!string.IsNullOrWhiteSpace(currentDoorLabel) ? currentDoorLabel : GetCurrentDoorLabel());

        for (int i = 0; i < allQuests.Count; i++)
        {
            QuestData q = allQuests[i];
            if (!IsQuestUrgent(q)) continue;

            // 指定された扉（朝/昼/夜）と一致しない緊急クエストは表示対象外にする
            string dType = q.GetDoorType();
            if (!string.IsNullOrWhiteSpace(dType) && !IsMatchingDoor(dType, checkDoor)) continue;

            if (!IsWithinDateRange(q.GetStartDate(), q.GetEndDate(), today)) continue;
            if (!IsMatchingRepeatRule(q.GetRepeatRule(), today)) continue;

            string door = !string.IsNullOrWhiteSpace(dType) ? dType.Trim() : checkDoor;
            if (IsQuestAlreadyCleared(q, door)) continue;

            return true;
        }
        return false;
    }

    private void UpdateUrgentQuestNoticeUI()
    {
        string msg = string.IsNullOrWhiteSpace(urgentQuestMessage) ? "きんきゅうクエストはっせい！" : urgentQuestMessage;

        bool hasMorningUrgent = HasActiveUnclearedUrgentQuest("朝");
        bool hasDayUrgent = HasActiveUnclearedUrgentQuest("昼");
        bool hasNightUrgent = HasActiveUnclearedUrgentQuest("夜");

        if (morningUrgentBadge != null)
        {
            if (hasMorningUrgent) SetTextToObjects(new GameObject[] { morningUrgentBadge }, msg);
            morningUrgentBadge.SetActive(hasMorningUrgent);
        }
        if (dayUrgentBadge != null)
        {
            if (hasDayUrgent) SetTextToObjects(new GameObject[] { dayUrgentBadge }, msg);
            dayUrgentBadge.SetActive(hasDayUrgent);
        }
        if (nightUrgentBadge != null)
        {
            if (hasNightUrgent) SetTextToObjects(new GameObject[] { nightUrgentBadge }, msg);
            nightUrgentBadge.SetActive(hasNightUrgent);
        }

        if (urgentQuestBannerObjects == null || urgentQuestBannerObjects.Length == 0) return;

        string targetDoor = !string.IsNullOrWhiteSpace(currentDoorLabel) ? currentDoorLabel : GetCurrentDoorLabel();
        bool hasUrgentInCurrentDoor = HasActiveUnclearedUrgentQuest(targetDoor);

        if (hasUrgentInCurrentDoor)
        {
            SetTextToObjects(urgentQuestBannerObjects, msg);
        }

        for (int i = 0; i < urgentQuestBannerObjects.Length; i++)
        {
            if (urgentQuestBannerObjects[i] != null)
            {
                urgentQuestBannerObjects[i].SetActive(hasUrgentInCurrentDoor);
            }
        }
    }

    private bool IsCostumeOwned(int costumeIndex)
    {
        if (costumeIndex == 0) return true;
        if (costumeIndex == 1) return isPirateCostumeOwned;
        if (costumeIndex == 2) return isCostume2Owned;
        if (costumeIndex == 3) return isCostume3Owned;
        return false;
    }

    private int GetCostumePrice(int costumeIndex)
    {
        if (costumeIndex == 1) return pirateCostumePrice;
        if (costumeIndex == 2) return costume2Price;
        if (costumeIndex == 3) return Mathf.Max(9999, costume3Price);
        return 0;
    }

    private int GetCostumeRequiredLevel(int costumeIndex)
    {
        if (costumeIndex == 3) return Mathf.Max(50, costume3RequiredLevel);
        return 1;
    }

    private bool MeetsCostumePurchaseRequirements(int costumeIndex, out string failMessage)
    {
        int reqLevel = GetCostumeRequiredLevel(costumeIndex);
        int price = GetCostumePrice(costumeIndex);

        if (currentLevel < reqLevel)
        {
            int diff = reqLevel - currentLevel;
            failMessage = $"Lv.{reqLevel}以上が ひつようだよ！（あと{diff}レベル）";
            return false;
        }
        if (currentCoins < price)
        {
            failMessage = $"コインが たりないよ！（{price}コイン ひつよう）";
            return false;
        }

        failMessage = "";
        return true;
    }

    private string GetCostumeName(int costumeIndex)
    {
        if (costumeIndex == 1) return string.IsNullOrEmpty(pirateCostumeName) ? "かいぞく" : pirateCostumeName;
        if (costumeIndex == 2)
        {
            bool isBoy = (confirmedCharacterIndex == 0 || confirmedCharacterIndex == 2);
            return isBoy ? "おうさま" : "おひめさま";
        }
        if (costumeIndex == 3) return string.IsNullOrEmpty(costume3Name) ? "一年生" : costume3Name;
        return "いつものふく";
    }

    private void LoadLocalUserCostumeCache()
    {
        isPirateCostumeOwned = PlayerPrefs.GetInt(GetUserPirateOwnedPrefKey(), 0) == 1;
        isCostume2Owned = PlayerPrefs.GetInt(GetUserCostume2OwnedPrefKey(), 0) == 1;
        isCostume3Owned = PlayerPrefs.GetInt(GetUserCostume3OwnedPrefKey(), 0) == 1;
        confirmedCostumeIndex = Mathf.Clamp(PlayerPrefs.GetInt(GetUserCostumePrefKey(), 0), 0, 3);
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
        PlayerPrefs.SetInt(GetUserCostume3OwnedPrefKey(), isCostume3Owned ? 1 : 0);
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
        StopQuestActionGif();
        UpdateUrgentQuestNoticeUI();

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
    // 着せ替え（未購入時は着せ替えない・一年生はLv.50以上＆9999コイン絶対条件）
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
        if (selectCostume3Button != null)
        {
            selectCostume3Button.onClick.RemoveAllListeners();
            selectCostume3Button.onClick.AddListener(() => OnSelectCostume(3));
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
        pendingCostumeIndex = Mathf.Clamp(costumeIndex, 0, 3);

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
                    : $"{GetCostumeName(pendingCostumeIndex)}に きがえたよ！";
                SetTextToObjects(new GameObject[] { costumeSpeechObject }, msg);
            }
            return;
        }

        ApplyCharacterVisual(confirmedCharacterIndex);
        UpdateCostumeUI();
        TryOpenPurchaseDialog(pendingCostumeIndex);
    }

    public void OnClickConfirmCostume()
    {
        if (!IsCostumeOwned(pendingCostumeIndex))
        {
            ApplyCharacterVisual(confirmedCharacterIndex);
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
        if (!MeetsCostumePurchaseRequirements(costumeIndex, out string failMessage))
        {
            if (costumeSpeechObject != null)
            {
                SetTextToObjects(new GameObject[] { costumeSpeechObject }, failMessage);
            }
            return;
        }

        int price = GetCostumePrice(costumeIndex);
        string cName = GetCostumeName(costumeIndex);
        pendingPurchaseCostumeIndex = costumeIndex;

        if (purchaseConfirmDialog != null)
        {
            if (purchaseConfirmMessageObj != null)
            {
                string reqNote = costumeIndex == 3 ? $"（Lv.{GetCostumeRequiredLevel(3)}達成！）\n" : "";
                SetTextToObjects(new GameObject[] { purchaseConfirmMessageObj }, $"{reqNote}{price}コインで\n{cName}を 購入する？");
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

        if (!MeetsCostumePurchaseRequirements(targetIndex, out string failMessage))
        {
            if (costumeSpeechObject != null)
            {
                SetTextToObjects(new GameObject[] { costumeSpeechObject }, failMessage);
            }
            return;
        }

        int price = GetCostumePrice(targetIndex);
        currentCoins -= price;
        if (targetIndex == 1) isPirateCostumeOwned = true;
        if (targetIndex == 2) isCostume2Owned = true;
        if (targetIndex == 3) isCostume3Owned = true;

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
            SetTextToObjects(new GameObject[] { costumeSpeechObject }, $"{GetCostumeName(targetIndex)}を ゲットしたよ！");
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

        int c3ReqLevel = GetCostumeRequiredLevel(3);
        int c3Price = GetCostumePrice(3);
        if (costume3LockOverlay != null)
        {
            costume3LockOverlay.SetActive(!isCostume3Owned);
        }
        if (costume3PriceTextObj != null)
        {
            costume3PriceTextObj.SetActive(!isCostume3Owned);
            if (!isCostume3Owned)
            {
                SetTextToObjects(new GameObject[] { costume3PriceTextObj }, $"Lv.{c3ReqLevel}・{c3Price}コイン");
            }
        }

        if (confirmCostumeButton != null)
        {
            string label;
            if (!IsCostumeOwned(pendingCostumeIndex))
            {
                int reqLevel = GetCostumeRequiredLevel(pendingCostumeIndex);
                int price = GetCostumePrice(pendingCostumeIndex);
                if (currentLevel < reqLevel)
                {
                    label = $"Lv.{reqLevel}ひつよう";
                }
                else if (currentCoins < price)
                {
                    label = $"コイン不足（{price}）";
                }
                else
                {
                    label = $"かう（{price}コイン）";
                }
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
                if (!MeetsCostumePurchaseRequirements(pendingCostumeIndex, out string failMessage))
                {
                    SetTextToObjects(new GameObject[] { costumeSpeechObject }, failMessage);
                }
                else
                {
                    int price = GetCostumePrice(pendingCostumeIndex);
                    string cName = GetCostumeName(pendingCostumeIndex);
                    SetTextToObjects(new GameObject[] { costumeSpeechObject }, $"{cName}（{price}コイン）");
                }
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
        else if (costumeIndex == 3)
        {
            if (costume3SharedSprite != null)
                selectedSprite = costume3SharedSprite;
            if (costume3SharedTexture != null)
                selectedTexture = costume3SharedTexture;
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
        SetTextToObjects(expObjects, $" {remainingExpToNextLevel}");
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
    // 扉選択の時間帯制御（settingsテーブルの morning_start / afternoon_start / night_start 連携）
    // ==========================================
    public void FetchTimeZones()
    {
        if (ApiClient.Instance == null) return;

        string userId = GetCurrentUserId();
        string endpoint = string.IsNullOrWhiteSpace(settingsEndpoint) ? "/settings" : settingsEndpoint.Trim();
        string separator = endpoint.Contains("?") ? "&" : "?";

        StartCoroutine(ApiClient.Instance.GetRequest(
            $"{endpoint}{separator}userId={userId}",
            onSuccess: (json) =>
            {
                string trimmed = json.Trim();
                if (trimmed.StartsWith("["))
                {
                    trimmed = trimmed.TrimStart('[').TrimEnd(']').Trim();
                }

                SettingsResponse settings = JsonUtility.FromJson<SettingsResponse>(trimmed);
                if (settings != null &&
                    ParseTimeToMinutes(settings.GetMorningStart(), out int mMin) &&
                    ParseTimeToMinutes(settings.GetAfternoonStart(), out int dMin) &&
                    ParseTimeToMinutes(settings.GetNightStart(), out int nMin) &&
                    mMin < dMin && dMin < nMin)
                {
                    morningStartMinutes = mMin;
                    dayStartMinutes = dMin;
                    nightStartMinutes = nMin;
                    RefreshDoorButtons();
                }
            },
            onError: (err) => Debug.LogWarning($"[子供] settings時間帯取得エラー（デフォルト値を使用）: {err}")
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
    // DBの color（9色）＆ illustration（アイコン画像）の解決とボタン適用
    // ==========================================
    private string NormalizeQuestColorHex(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        string v = raw.Trim();

        switch (v.ToLower())
        {
            case "0": case "赤": case "あか": case "red": return "#FF5733";
            case "1": case "オレンジ": case "おれんじ": case "orange": return "#FF9800";
            case "2": case "黄色": case "きいろ": case "yellow": return "#FFEB3B";
            case "3": case "黄緑": case "きみどり": case "yellowgreen": case "lime": return "#8BC34A";
            case "4": case "みどり": case "緑": case "green": return "#4CAF50";
            case "5": case "水色": case "みずいろ": case "skyblue": case "cyan": return "#33A1FF";
            case "6": case "青": case "あお": case "blue": return "#2196F3";
            case "7": case "紫": case "むらさき": case "purple": return "#9C27B0";
            case "8": case "ピンク": case "ぴんく": case "pink": return "#FF69B4";
        }

        if (!v.StartsWith("#") && (v.Length == 6 || v.Length == 8))
        {
            v = "#" + v;
        }
        return v;
    }

    private QuestColorStyleEntry FindMatchingColorStyle(string raw, string normalizedHex)
    {
        if (questColorStyles == null) return null;

        for (int i = 0; i < questColorStyles.Count; i++)
        {
            QuestColorStyleEntry entry = questColorStyles[i];
            if (entry == null) continue;

            if (!string.IsNullOrWhiteSpace(entry.colorName) &&
                string.Equals(entry.colorName.Trim(), raw, StringComparison.OrdinalIgnoreCase))
            {
                return entry;
            }

            if (!string.IsNullOrWhiteSpace(entry.hexCode))
            {
                string entryHex = entry.hexCode.Trim();
                if (!entryHex.StartsWith("#")) entryHex = "#" + entryHex;
                if (string.Equals(entryHex, normalizedHex, StringComparison.OrdinalIgnoreCase))
                {
                    return entry;
                }
            }
        }
        return null;
    }

    private Sprite ResolveQuestIconSprite(QuestData q)
    {
        if (q == null || questIconStyles == null || questIconStyles.Count == 0) return null;

        string rawIllust = q.GetIllustration();
        if (string.IsNullOrWhiteSpace(rawIllust) && !string.IsNullOrWhiteSpace(q.GetId()) &&
            questMasterIllustrations.TryGetValue(q.GetId().Trim(), out string masterIllust))
        {
            rawIllust = masterIllust;
        }

        if (!string.IsNullOrWhiteSpace(rawIllust) &&
            !string.Equals(rawIllust.Trim(), "NULL", StringComparison.OrdinalIgnoreCase))
        {
            string key = rawIllust.Trim();

            for (int i = 0; i < questIconStyles.Count; i++)
            {
                QuestIconEntry entry = questIconStyles[i];
                if (entry == null || string.IsNullOrWhiteSpace(entry.illustrationKey)) continue;

                string entryKey = entry.illustrationKey.Trim();
                string entryNoExt = System.IO.Path.GetFileNameWithoutExtension(entryKey);
                string keyNoExt = System.IO.Path.GetFileNameWithoutExtension(key);

                if (string.Equals(entryKey, key, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(entryNoExt, keyNoExt, StringComparison.OrdinalIgnoreCase))
                {
                    return entry.iconSprite;
                }
            }

            string digits = "";
            for (int i = 0; i < key.Length; i++)
            {
                if (char.IsDigit(key[i])) digits += key[i];
            }
            if (int.TryParse(digits, out int iconNumber) && iconNumber >= 1)
            {
                int idx = Mathf.Clamp(iconNumber - 1, 0, questIconStyles.Count - 1);
                return questIconStyles[idx]?.iconSprite;
            }
        }

        string qName = q.GetName() ?? "";
        int fallbackIdx = -1;
        if (qName.Contains("はみがき") || qName.Contains("歯磨き") || qName.Contains("歯みがき")) fallbackIdx = 0;
        else if (qName.Contains("ふろ") || qName.Contains("風呂")) fallbackIdx = 1;
        else if (qName.Contains("きがえ") || qName.Contains("着替え")) fallbackIdx = 2;
        else if (qName.Contains("そうじ") || qName.Contains("掃除") || qName.Contains("片付")) fallbackIdx = 3;
        else if (qName.Contains("ごはん") || qName.Contains("食事")) fallbackIdx = 4;
        else if (qName.Contains("てあらい") || qName.Contains("手洗い")) fallbackIdx = 5;
        else if (qName.Contains("べんきょう") || qName.Contains("勉強")) fallbackIdx = 6;
        else if (qName.Contains("おでかけ") || qName.Contains("外出")) fallbackIdx = 7;
        else if (qName.Contains("ねる") || qName.Contains("寝る") || qName.Contains("睡眠")) fallbackIdx = 8;

        if (fallbackIdx >= 0 && fallbackIdx < questIconStyles.Count)
        {
            return questIconStyles[fallbackIdx]?.iconSprite;
        }

        return null;
    }

    private Image FindQuestIconTargetImage(Button btn)
    {
        if (btn == null) return null;

        string targetName = string.IsNullOrWhiteSpace(questIconChildObjectName) ? "QuestIcon" : questIconChildObjectName.Trim();
        Image[] images = btn.GetComponentsInChildren<Image>(true);

        for (int i = 0; i < images.Length; i++)
        {
            if (images[i].gameObject == btn.gameObject) continue;
            if (string.Equals(images[i].gameObject.name, targetName, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(images[i].gameObject.name, "Icon", StringComparison.OrdinalIgnoreCase))
            {
                return images[i];
            }
        }

        for (int i = 0; i < images.Length; i++)
        {
            if (images[i].gameObject != btn.gameObject)
            {
                return images[i];
            }
        }

        return null;
    }

    private void ApplyQuestButtonVisualStyle(Button btn, QuestData q)
    {
        if (btn == null || q == null) return;

        Sprite iconSprite = ResolveQuestIconSprite(q);
        Image iconImg = FindQuestIconTargetImage(btn);
        if (iconImg != null)
        {
            if (iconSprite != null)
            {
                iconImg.sprite = iconSprite;
                iconImg.gameObject.SetActive(true);
            }
            else
            {
                iconImg.gameObject.SetActive(false);
            }
        }

        if (!overrideButtonColorFromDb) return;

        string rawColor = q.GetButtonColor();
        if (string.IsNullOrWhiteSpace(rawColor) && !string.IsNullOrWhiteSpace(q.GetId()) &&
            questMasterColors.TryGetValue(q.GetId().Trim(), out string masterHex))
        {
            rawColor = masterHex;
        }
        if (string.IsNullOrWhiteSpace(rawColor) && !string.IsNullOrWhiteSpace(q.GetId()))
        {
            rawColor = PlayerPrefs.GetString($"QuestBtnColor_{q.GetId().Trim()}", "");
        }
        if (string.IsNullOrWhiteSpace(rawColor) && !string.IsNullOrWhiteSpace(q.GetName()))
        {
            rawColor = PlayerPrefs.GetString($"QuestBtnColor_{q.GetName().Trim()}", "");
        }

        if (string.IsNullOrWhiteSpace(rawColor) ||
            string.Equals(rawColor.Trim(), "NULL", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string normalizedHex = NormalizeQuestColorHex(rawColor);
        QuestColorStyleEntry matchedStyle = FindMatchingColorStyle(rawColor.Trim(), normalizedHex);

        Color targetColor;
        Sprite customSprite = null;
        Color? customTextColor = null;

        if (matchedStyle != null)
        {
            targetColor = matchedStyle.buttonColor;
            customSprite = matchedStyle.customButtonSprite;
            customTextColor = matchedStyle.textColor;
        }
        else if (!ColorUtility.TryParseHtmlString(normalizedHex, out targetColor))
        {
            return;
        }

        Image btnImage = btn.targetGraphic as Image ?? btn.GetComponent<Image>();
        if (btnImage != null)
        {
            if (customSprite != null)
            {
                btnImage.sprite = customSprite;
            }
            btnImage.color = targetColor;
        }

        ColorBlock cb = btn.colors;
        cb.normalColor = targetColor;
        cb.highlightedColor = Color.Lerp(targetColor, Color.white, 0.15f);
        cb.pressedColor = Color.Lerp(targetColor, Color.black, 0.15f);
        cb.selectedColor = targetColor;
        btn.colors = cb;

        if (customTextColor.HasValue)
        {
            TMP_Text tmp = btn.GetComponentInChildren<TMP_Text>(true);
            if (tmp != null) tmp.color = customTextColor.Value;
        }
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

        UpdateUrgentQuestNoticeUI();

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

            ApplyQuestButtonVisualStyle(newBtn, q);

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

                ApplyQuestButtonVisualStyle(btn, q);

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
        if (normalized == "なし" || normalized == "NONE" || normalized == "ONCE" ||
            normalized == "毎日" || normalized == "DAILY" || normalized == "EVERYDAY")
        {
            return true;
        }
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
        if (targetPanel != Kuesutozikkou)
        {
            isTimerRunning = false;
            StopQuestActionGif();
        }
        if (targetPanel == Tobirasentaku)
        {
            FetchTimeZones();
            RefreshDoorButtons();
            UpdateUrgentQuestNoticeUI();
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

        confirmedCharacterIndex = Mathf.Clamp(PlayerPrefs.GetInt(GetUserCharacterPrefKey(), 0), 0, CharacterIdTable.Length - 1);
        pendingCharacterIndex = confirmedCharacterIndex;
        LoadLocalUserCostumeCache();
        LoadClearedQuestsCache();

        ApplyCharacterVisual(confirmedCharacterIndex);
        UpdateCharacterSelectionFrames(pendingCharacterIndex);
        UpdateCostumeUI();
        UpdateUrgentQuestNoticeUI();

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

                    string dbCharId = status.GetCharacterId();
                    if (!string.IsNullOrEmpty(dbCharId))
                    {
                        confirmedCharacterIndex = CharacterIdToIndex(dbCharId);
                        pendingCharacterIndex = confirmedCharacterIndex;
                        PlayerPrefs.SetInt(GetUserCharacterPrefKey(), confirmedCharacterIndex);
                        PlayerPrefs.Save();
                    }

                    isPirateCostumeOwned = status.GetIsPirateOwned() || isPirateCostumeOwned;
                    isCostume2Owned = status.GetIsCostume2Owned() || isCostume2Owned;
                    isCostume3Owned = status.GetIsCostume3Owned() || isCostume3Owned;

                    int dbCostume = Mathf.Clamp(status.GetSelectedCostume(), 0, 3);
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
            isCostume3Owned = isCostume3Owned ? 1 : 0,
            selectedCostume = confirmedCostumeIndex
        };

        string json = JsonUtility.ToJson(req);
        StartCoroutine(ApiClient.Instance.PostRequest(
            "/status/update",
            json,
            onSuccess: (res) => Debug.Log($"[子供] DBステータス更新成功: Lv.{currentLevel}, コイン:{currentCoins}, キャラ:{req.characterId}, 海賊:{req.isPirateOwned}, 衣装2:{req.isCostume2Owned}, 一年生:{req.isCostume3Owned}, 着用:{req.selectedCostume}"),
            onError: (err) => Debug.LogWarning($"[子供] DBステータス更新スキップ/エラー: {err}")
        ));
    }

    [ContextMenu("現在のユーザーデータを初期化（DB＋ローカル）")]
    public void ResetAllUserProgress()
    {
        currentLevel = 1;
        remainingExpToNextLevel = GetRequiredExpForLevel(1);
        currentCoins = 300;

        confirmedCharacterIndex = 0;
        pendingCharacterIndex = 0;

        isPirateCostumeOwned = false;
        isCostume2Owned = false;
        isCostume3Owned = false;
        confirmedCostumeIndex = 0;
        pendingCostumeIndex = 0;
        pendingPurchaseCostumeIndex = -1;

        clearedQuestKeysToday.Clear();
        clearedOneTimeQuestKeys.Clear();
        foreach (var q in allQuests)
        {
            if (q != null) q.isCleared = 0;
        }

        PlayerPrefs.DeleteKey(GetUserCharacterPrefKey());
        PlayerPrefs.DeleteKey(GetUserCostumePrefKey());
        PlayerPrefs.DeleteKey(GetUserPirateOwnedPrefKey());
        PlayerPrefs.DeleteKey(GetUserCostume2OwnedPrefKey());
        PlayerPrefs.DeleteKey(GetUserCostume3OwnedPrefKey());
        PlayerPrefs.DeleteKey(GetUserClearedQuestsPrefKey());
        PlayerPrefs.DeleteKey(GetUserOneTimeClearedQuestsPrefKey());
        PlayerPrefs.Save();

        if (purchaseConfirmDialog != null) purchaseConfirmDialog.SetActive(false);
        UpdateStatusUI();
        UpdateCostumeUI();
        ApplyCharacterVisual(confirmedCharacterIndex);
        UpdateCharacterSelectionFrames(pendingCharacterIndex);
        UpdateUrgentQuestNoticeUI();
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

                if (allQuests.Count == 0)
                {
                    SetFallbackQuests();
                }
                else
                {
                    ApplyQuestsToSelectScreen(currentDoorLabel);
                    FetchQuestMasterDataIfNeeded(userId);
                }
            },
            onError: (err) =>
            {
                Debug.LogError($"[子供] クエスト取得エラー: {err}");
                SetFallbackQuests();
            }
        ));
    }

    private void FetchQuestMasterDataIfNeeded(string userId)
    {
        if (ApiClient.Instance == null) return;

        StartCoroutine(ApiClient.Instance.GetRequest(
            $"/quests?userId={userId}",
            onSuccess: (json) =>
            {
                string trimmed = json.Trim();
                string parseTarget = trimmed.StartsWith("[") ? "{\"items\":" + trimmed + "}" : trimmed;
                QuestListResponse res = JsonUtility.FromJson<QuestListResponse>(parseTarget);
                if (res == null || res.items == null) return;

                bool updated = false;
                for (int i = 0; i < res.items.Count; i++)
                {
                    string id = res.items[i].GetId();
                    if (string.IsNullOrWhiteSpace(id)) continue;
                    string key = id.Trim();

                    string hex = res.items[i].GetButtonColor();
                    if (!string.IsNullOrWhiteSpace(hex))
                    {
                        questMasterColors[key] = hex.Trim();
                        updated = true;
                    }

                    string illust = res.items[i].GetIllustration();
                    if (!string.IsNullOrWhiteSpace(illust))
                    {
                        questMasterIllustrations[key] = illust.Trim();
                        updated = true;
                    }

                    int urgent = res.items[i].GetIsUrgent();
                    if (urgent == 1)
                    {
                        questMasterUrgentFlags[key] = 1;
                        updated = true;
                    }
                }

                if (updated)
                {
                    ApplyQuestsToSelectScreen(currentDoorLabel);
                }
            },
            onError: (err) => { }
        ));
    }

    private void SetFallbackQuests()
    {
        allQuests = new List<QuestData>
        {
            new QuestData { quest_id = "Q001", quest_name = "朝の掃除", time_limit = 30, reward_coins = 100, reward_exp = 50, extra_reward = "服", is_urgent = 0, door_type = "朝", repeat_rule = "MON,WED,FRI", start_date = "2026-11-01", end_date = "2026-12-31", color = "#FF5733", illustration = "Icon_04.png" },
            new QuestData { quest_id = "Q003", quest_name = "おふろ", time_limit = 20, reward_coins = 50, reward_exp = 30, extra_reward = "", is_urgent = 0, door_type = "昼", repeat_rule = "毎日", start_date = "2026-12-02", end_date = "2026-12-10", color = "#33A1FF", illustration = "Icon_02.png" },
            new QuestData { quest_id = "Q001", quest_name = "朝の掃除", time_limit = 30, reward_coins = 100, reward_exp = 50, extra_reward = "服", is_urgent = 0, door_type = "昼", repeat_rule = "毎日", start_date = "2026-12-02", end_date = "2026-12-10", color = "#FF5733", illustration = "Icon_04.png" },
            new QuestData { quest_id = "Q002", quest_name = "はみがき", time_limit = 5, reward_coins = 20, reward_exp = 10, extra_reward = "", is_urgent = 0, door_type = "夜", repeat_rule = "毎日", start_date = "2026-11-01", end_date = "2026-12-31", color = "#33A1FF", illustration = "Icon_01.png" }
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
            string urgentTag = IsQuestUrgent(currentSelectedQuest) ? "【緊急】" : "";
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

        if (selectedQuestDetailIconImage != null)
        {
            Sprite detailIcon = ResolveQuestIconSprite(currentSelectedQuest);
            if (detailIcon != null)
            {
                selectedQuestDetailIconImage.sprite = detailIcon;
                selectedQuestDetailIconImage.gameObject.SetActive(true);
            }
            else
            {
                selectedQuestDetailIconImage.gameObject.SetActive(false);
            }
        }

        int timeLimit = currentSelectedQuest.GetTimeLimit();
        initialSeconds = timeLimit > 0 ? timeLimit * timeLimitMultiplier : defaultSeconds;
        remainingSeconds = initialSeconds;
        UpdateTimerUI(remainingSeconds);

        PlayQuestActionGifForQuest(currentSelectedQuest);
    }

    private void PlayQuestActionGifForQuest(QuestData quest)
    {
        if (quest == null || questActionGifPlayer == null)
        {
            StopQuestActionGif();
            return;
        }

        string qName = quest.GetName() ?? "";
        string qId = quest.GetId() ?? "";
        TextAsset targetGifBytes = null;

        if (questActionGifs != null)
        {
            for (int i = 0; i < questActionGifs.Count; i++)
            {
                QuestGifEntry entry = questActionGifs[i];
                if (entry == null || entry.gifBytesFile == null || string.IsNullOrWhiteSpace(entry.keywords))
                    continue;

                string[] keys = entry.keywords.Split(new char[] { ',', '、' }, StringSplitOptions.RemoveEmptyEntries);
                for (int k = 0; k < keys.Length; k++)
                {
                    string kw = keys[k].Trim();
                    if (string.IsNullOrEmpty(kw)) continue;

                    if (qName.Contains(kw) || string.Equals(qId, kw, StringComparison.OrdinalIgnoreCase))
                    {
                        targetGifBytes = entry.gifBytesFile;
                        break;
                    }
                }
                if (targetGifBytes != null) break;
            }
        }

        if (targetGifBytes == null)
        {
            targetGifBytes = defaultQuestGifBytes;
        }

        if (targetGifBytes != null)
        {
            if (questActionGifDisplayObj != null)
                questActionGifDisplayObj.SetActive(true);
            else
                questActionGifPlayer.gameObject.SetActive(true);

            questActionGifPlayer.SetGif(targetGifBytes);
        }
        else
        {
            StopQuestActionGif();
        }
    }

    private void StopQuestActionGif()
    {
        if (questActionGifDisplayObj != null)
        {
            questActionGifDisplayObj.SetActive(false);
        }
        else if (questActionGifPlayer != null)
        {
            questActionGifPlayer.gameObject.SetActive(false);
        }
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
    private class SettingsResponse
    {
        public string user_id;
        public string userId;
        public string morning_start;
        public string morningStart;
        public string afternoon_start;
        public string afternoonStart;
        public string day_start;
        public string dayStart;
        public string night_start;
        public string nightStart;

        public string GetMorningStart() => !string.IsNullOrEmpty(morning_start) ? morning_start : morningStart;
        public string GetAfternoonStart()
        {
            if (!string.IsNullOrEmpty(afternoon_start)) return afternoon_start;
            if (!string.IsNullOrEmpty(afternoonStart)) return afternoonStart;
            if (!string.IsNullOrEmpty(day_start)) return day_start;
            return dayStart;
        }
        public string GetNightStart() => !string.IsNullOrEmpty(night_start) ? night_start : nightStart;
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
        public int isCostume3Owned;
        public int is_costume3_owned;
        public int selectedCostume;
        public int selected_costume;

        public string GetCharacterId() => !string.IsNullOrEmpty(characterId) ? characterId : character_id;
        public bool GetIsPirateOwned() => isPirateOwned == 1 || is_pirate_owned == 1;
        public bool GetIsCostume2Owned() => isCostume2Owned == 1 || is_costume2_owned == 1;
        public bool GetIsCostume3Owned() => isCostume3Owned == 1 || is_costume3_owned == 1;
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
        public int isCostume3Owned;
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
        public string color;
        public string buttonColor;
        public string button_color;
        public string illustration;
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
        public string GetButtonColor()
        {
            if (!string.IsNullOrEmpty(color)) return color;
            if (!string.IsNullOrEmpty(buttonColor)) return buttonColor;
            return button_color;
        }
        public string GetIllustration() => illustration;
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