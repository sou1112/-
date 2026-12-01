using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SettingPanelController : MonoBehaviour
{
    [Header("1. タップのおと（SE）ボタン [0:なし, 1:ちいさい, 2:ふつう, 3:おおきい]")]
    [SerializeField] private Button[] seButtons; // 配列サイズ4（0:なし, 1:ちいさい, 2:ふつう, 3:おおきい の順）

    [Header("2. おんがく（BGM）ボタン [0:なし, 1:ちいさい, 2:ふつう, 3:おおきい]")]
    [SerializeField] private Button[] bgmButtons; // 配列サイズ4（0:なし, 1:ちいさい, 2:ふつう, 3:おおきい の順）

    [Header("3. つうち（通知）ボタン")]
    [SerializeField] private Button notifyOnButton;
    [SerializeField] private Button notifyOffButton;

    [Header("4. よみあげ（TTS）ボタン")]
    [SerializeField] private Button ttsOnButton;
    [SerializeField] private Button ttsOffButton;

    [Header("選択状態の見た目色（設計書SRK-05準拠）")]
    [SerializeField] private Color seActiveColor = new Color(0.25f, 0.65f, 0.25f, 1f);     // 緑
    [SerializeField] private Color bgmActiveColor = new Color(0.90f, 0.10f, 0.10f, 1f);    // 赤
    [SerializeField] private Color notifyActiveColor = new Color(0.95f, 0.90f, 0.10f, 1f); // 黄
    [SerializeField] private Color ttsActiveColor = new Color(0.85f, 0.85f, 0.85f, 1f);    // グレー強調
    [SerializeField] private Color inactiveBgColor = Color.white;
    [SerializeField] private Color activeTextColor = Color.white;
    [SerializeField] private Color inactiveTextColor = Color.black;

    [Header("音声再生用（任意・あれば割り当て）")]
    [SerializeField] private AudioSource bgmAudioSource;
    [SerializeField] private AudioSource seAudioSource;
    [SerializeField] private AudioClip tapSeClip;

    // 現在の設定値（DBのsettingsテーブル初期値と同じデフォルト）
    private int currentSeVolume = 2;          // 0:OFF, 1:小, 2:中, 3:大
    private int currentBgmVolume = 2;         // 0:OFF, 1:小, 2:中, 3:大
    private bool isNotificationEnabled = true;
    private bool isTtsEnabled = true;

    // 他スクリプト（ChildSceneなど）から現在の設定を参照するためのプロパティ
    public static int SeVolume => PlayerPrefs.GetInt("SET_SE_VOLUME", 2);
    public static int BgmVolume => PlayerPrefs.GetInt("SET_BGM_VOLUME", 2);
    public static bool NotificationEnabled => PlayerPrefs.GetInt("SET_NOTIFY", 1) == 1;
    public static bool TtsEnabled => PlayerPrefs.GetInt("SET_TTS", 1) == 1;

    private void Start()
    {
        SetupButtonListeners();
        LoadLocalSettings();
        RefreshAllVisuals();
        ApplyAudioVolumes();
    }

    // SettingPanel がアクティブになった瞬間にDBから最新設定を取得
    private void OnEnable()
    {
        LoadLocalSettings();
        RefreshAllVisuals();

        if (!string.IsNullOrEmpty(UserSession.UserId) && ApiClient.Instance != null)
        {
            FetchSettingsFromServer(UserSession.UserId);
        }
    }

    private void SetupButtonListeners()
    {
        if (seButtons != null)
        {
            for (int i = 0; i < seButtons.Length; i++)
            {
                int level = i;
                if (seButtons[i] != null)
                {
                    seButtons[i].onClick.AddListener(() => OnSelectSeVolume(level));
                }
            }
        }

        if (bgmButtons != null)
        {
            for (int i = 0; i < bgmButtons.Length; i++)
            {
                int level = i;
                if (bgmButtons[i] != null)
                {
                    bgmButtons[i].onClick.AddListener(() => OnSelectBgmVolume(level));
                }
            }
        }

        if (notifyOnButton != null) notifyOnButton.onClick.AddListener(() => OnSelectNotification(true));
        if (notifyOffButton != null) notifyOffButton.onClick.AddListener(() => OnSelectNotification(false));

        if (ttsOnButton != null) ttsOnButton.onClick.AddListener(() => OnSelectTts(true));
        if (ttsOffButton != null) ttsOffButton.onClick.AddListener(() => OnSelectTts(false));
    }

    // ==========================================
    // 各ボタン押下時の処理
    // ==========================================
    public void OnSelectSeVolume(int level)
    {
        currentSeVolume = Mathf.Clamp(level, 0, 3);
        ApplyAudioVolumes();
        PlayTestTapSe();
        RefreshAllVisuals();
        SaveSettings();
    }

    public void OnSelectBgmVolume(int level)
    {
        currentBgmVolume = Mathf.Clamp(level, 0, 3);
        ApplyAudioVolumes();
        PlayTestTapSe();
        RefreshAllVisuals();
        SaveSettings();
    }

    public void OnSelectNotification(bool enabled)
    {
        isNotificationEnabled = enabled;
        PlayTestTapSe();
        RefreshAllVisuals();
        SaveSettings();
    }

    public void OnSelectTts(bool enabled)
    {
        isTtsEnabled = enabled;
        PlayTestTapSe();
        RefreshAllVisuals();
        SaveSettings();
    }

    // ==========================================
    // UIの選択色更新（ラジオボタン風表示）
    // ==========================================
    private void RefreshAllVisuals()
    {
        UpdateVolumeGroupVisual(seButtons, currentSeVolume, seActiveColor, true);
        UpdateVolumeGroupVisual(bgmButtons, currentBgmVolume, bgmActiveColor, true);
        UpdateTogglePairVisual(notifyOnButton, notifyOffButton, isNotificationEnabled, notifyActiveColor, false);
        UpdateTogglePairVisual(ttsOnButton, ttsOffButton, isTtsEnabled, ttsActiveColor, false);
    }

    private void UpdateVolumeGroupVisual(Button[] buttons, int selectedIndex, Color activeColor, bool useWhiteText)
    {
        if (buttons == null) return;
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] == null) continue;
            bool isSelected = (i == selectedIndex);

            Image bg = buttons[i].GetComponent<Image>();
            if (bg != null) bg.color = isSelected ? activeColor : inactiveBgColor;

            TMP_Text label = buttons[i].GetComponentInChildren<TMP_Text>();
            if (label != null) label.color = (isSelected && useWhiteText) ? activeTextColor : inactiveTextColor;
        }
    }

    private void UpdateTogglePairVisual(Button onBtn, Button offBtn, bool isOn, Color activeColor, bool useWhiteText)
    {
        if (onBtn != null)
        {
            Image bg = onBtn.GetComponent<Image>();
            if (bg != null) bg.color = isOn ? activeColor : inactiveBgColor;

            TMP_Text label = onBtn.GetComponentInChildren<TMP_Text>();
            if (label != null) label.color = (isOn && useWhiteText) ? activeTextColor : inactiveTextColor;
        }

        if (offBtn != null)
        {
            Image bg = offBtn.GetComponent<Image>();
            if (bg != null) bg.color = !isOn ? activeColor : inactiveBgColor;

            TMP_Text label = offBtn.GetComponentInChildren<TMP_Text>();
            if (label != null) label.color = (!isOn && useWhiteText) ? activeTextColor : inactiveTextColor;
        }
    }

    // ==========================================
    // 音量の実反映
    // ==========================================
    private void ApplyAudioVolumes()
    {
        // 0 -> 0.0f, 1 -> 0.33f, 2 -> 0.66f, 3 -> 1.0f
        float seNormalized = currentSeVolume / 3f;
        float bgmNormalized = currentBgmVolume / 3f;

        if (seAudioSource != null) seAudioSource.volume = seNormalized;
        if (bgmAudioSource != null) bgmAudioSource.volume = bgmNormalized;
    }

    private void PlayTestTapSe()
    {
        if (seAudioSource != null && tapSeClip != null && currentSeVolume > 0)
        {
            seAudioSource.PlayOneShot(tapSeClip);
        }
    }

    // ==========================================
    // 保存・読み込み（ローカル + DB同期）
    // ==========================================
    private void LoadLocalSettings()
    {
        currentSeVolume = PlayerPrefs.GetInt("SET_SE_VOLUME", 2);
        currentBgmVolume = PlayerPrefs.GetInt("SET_BGM_VOLUME", 2);
        isNotificationEnabled = PlayerPrefs.GetInt("SET_NOTIFY", 1) == 1;
        isTtsEnabled = PlayerPrefs.GetInt("SET_TTS", 1) == 1;
    }

    private void SaveSettings()
    {
        // 1. 端末ローカルに即時保存
        PlayerPrefs.SetInt("SET_SE_VOLUME", currentSeVolume);
        PlayerPrefs.SetInt("SET_BGM_VOLUME", currentBgmVolume);
        PlayerPrefs.SetInt("SET_NOTIFY", isNotificationEnabled ? 1 : 0);
        PlayerPrefs.SetInt("SET_TTS", isTtsEnabled ? 1 : 0);
        PlayerPrefs.Save();

        // 2. ログイン中ならSpring Bootサーバーへも送信
        if (!string.IsNullOrEmpty(UserSession.UserId) && ApiClient.Instance != null)
        {
            UserSettingPayload payload = new UserSettingPayload
            {
                userId = UserSession.UserId,
                bgmVolume = currentBgmVolume,
                seVolume = currentSeVolume,
                notificationEnabled = isNotificationEnabled,
                ttsEnabled = isTtsEnabled
            };

            string json = JsonUtility.ToJson(payload);
            StartCoroutine(ApiClient.Instance.PostRequest(
                "/settings",
                json,
                onSuccess: (res) => Debug.Log("[設定] サーバー同期完了"),
                onError: (err) => Debug.LogWarning($"[設定] ローカル保存済み（サーバー未対応またはオフライン: {err}）")
            ));
        }
    }

    private void FetchSettingsFromServer(string userId)
    {
        StartCoroutine(ApiClient.Instance.GetRequest(
            $"/settings?userId={userId}",
            onSuccess: (json) =>
            {
                UserSettingPayload data = JsonUtility.FromJson<UserSettingPayload>(json);
                if (data != null)
                {
                    currentBgmVolume = Mathf.Clamp(data.bgmVolume, 0, 3);
                    currentSeVolume = Mathf.Clamp(data.seVolume, 0, 3);
                    isNotificationEnabled = data.notificationEnabled;
                    isTtsEnabled = data.ttsEnabled;

                    PlayerPrefs.SetInt("SET_SE_VOLUME", currentSeVolume);
                    PlayerPrefs.SetInt("SET_BGM_VOLUME", currentBgmVolume);
                    PlayerPrefs.SetInt("SET_NOTIFY", isNotificationEnabled ? 1 : 0);
                    PlayerPrefs.SetInt("SET_TTS", isTtsEnabled ? 1 : 0);
                    PlayerPrefs.Save();

                    RefreshAllVisuals();
                    ApplyAudioVolumes();
                }
            },
            onError: (err) => { /* サーバー未実装時はローカル設定のまま動作 */ }
        ));
    }

    [Serializable]
    private class UserSettingPayload
    {
        public string userId;
        public int bgmVolume;
        public int seVolume;
        public bool notificationEnabled;
        public bool ttsEnabled;
    }
}