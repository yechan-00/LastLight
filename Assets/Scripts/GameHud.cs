using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameHud : MonoBehaviour
{
    [SerializeField] Image healthFill;
    [SerializeField] TMP_Text healthText;
    [SerializeField] TMP_Text timerText;
    [SerializeField] TMP_Text scoreText;
    [SerializeField] TMP_Text levelText;
    [SerializeField] TMP_Text experienceText;
    [SerializeField] Image experienceFill;
    [SerializeField] TMP_Text waveText;
    [SerializeField] GameObject waveAnnouncement;
    [SerializeField] TMP_Text waveAnnouncementTitle;
    [SerializeField] TMP_Text waveAnnouncementSubtitle;
    [SerializeField] float announcementDuration = 1.5f;
    [SerializeField] Image lightFill;
    [SerializeField] TMP_Text lightText;

    GameManager bound;
    PlayerExperience experience;
    PlayerLight playerLight;
    EnemySpawner waves;
    CanvasGroup canvasGroup;
    float announcementRemaining;
    Image[] secondaryFrames;
    Image[] secondaryIcons;
    TMP_Text[] secondaryLabels;

    void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }

    void OnEnable()
    {
        SecondaryWeaponManager.LoadoutChanged -= RefreshSecondary;
        SecondaryWeaponManager.LoadoutChanged += RefreshSecondary;
        Bind();
        RefreshSecondary();
    }

    void Start()
    {
        Bind();
    }

    void OnDisable()
    {
        SecondaryWeaponManager.LoadoutChanged -= RefreshSecondary;
        Unbind();
    }

    void Bind()
    {
        GameManager manager = GameManager.Instance;
        if (manager == null)
            return;

        if (bound == manager)
        {
            Refresh();
            return;
        }

        Unbind();
        bound = manager;
        bound.PlayerHealthChanged += OnHealthChanged;
        bound.RemainingTimeChanged += OnTimeChanged;
        bound.ScoreChanged += OnScoreChanged;
        bound.StateChanged += OnStateChanged;
        BindExperience();
        BindLight();
        BindWaves();
        Refresh();
    }

    void Update()
    {
        if (waveAnnouncement == null || !waveAnnouncement.activeSelf)
            return;

        if (!GameManager.GameplayActive)
            return;

        announcementRemaining -= Time.deltaTime;
        if (announcementRemaining <= 0f)
            waveAnnouncement.SetActive(false);
    }

    void Unbind()
    {
        if (bound == null)
            return;

        bound.PlayerHealthChanged -= OnHealthChanged;
        bound.RemainingTimeChanged -= OnTimeChanged;
        bound.ScoreChanged -= OnScoreChanged;
        bound.StateChanged -= OnStateChanged;
        bound = null;
        UnbindExperience();
        UnbindLight();
        UnbindWaves();
    }

    void BindExperience()
    {
        PlayerExperience next = PlayerExperience.Instance;
        if (next == null)
        {
            GameObject player = GameObject.Find("Player");
            if (player != null)
                next = player.GetComponent<PlayerExperience>();
        }

        if (next == null || experience == next)
            return;

        UnbindExperience();
        experience = next;
        experience.ExperienceChanged += OnExperienceChanged;
        ShowExperience();
    }

    void UnbindExperience()
    {
        if (experience == null)
            return;

        experience.ExperienceChanged -= OnExperienceChanged;
        experience = null;
    }

    void BindLight()
    {
        PlayerLight next = PlayerLight.Instance;
        if (next == null)
        {
            GameObject player = GameObject.Find("Player");
            if (player != null)
                next = player.GetComponent<PlayerLight>();
        }

        if (next == null || playerLight == next)
        {
            if (playerLight != null)
                ShowLight(playerLight.DisplayedEnergy, Mathf.RoundToInt(playerLight.MaxEnergy));
            return;
        }

        UnbindLight();
        playerLight = next;
        playerLight.LightChanged += OnLightChanged;
        ShowLight(playerLight.DisplayedEnergy, Mathf.RoundToInt(playerLight.MaxEnergy));
    }

    void UnbindLight()
    {
        if (playerLight == null)
            return;

        playerLight.LightChanged -= OnLightChanged;
        playerLight = null;
    }

    void OnLightChanged(int current, int max)
    {
        ShowLight(current, max);
    }

    void ShowLight(int current, int max)
    {
        if (lightFill != null)
            lightFill.fillAmount = max <= 0 ? 0f : Mathf.Clamp01((float)current / max);

        if (lightText == null)
            return;

        string label = "빛 " + current + " / " + max;
        if (lightText.text != label)
            lightText.text = label;
    }

    void OnExperienceChanged(int level, int current, int required)
    {
        ShowExperience(level, current, required);
    }

    void OnStateChanged(GameState state)
    {
        Refresh();
        ApplyVisibility(state);
        if (state == GameState.Victory || state == GameState.Defeat)
            HideAnnouncement();
    }

    void OnHealthChanged(int current, int max)
    {
        ShowHealth(current, max);
    }

    void OnTimeChanged(float remaining)
    {
        ShowTime(remaining);
    }

    void OnScoreChanged(int score)
    {
        ShowScore(score);
    }

    void Refresh()
    {
        if (bound == null)
            return;

        ShowHealth(bound.PlayerCurrentHealth, bound.PlayerMaxHealth);
        ShowTime(bound.SurvivalTime);
        ShowScore(bound.Score);
        ShowExperience();
        if (playerLight != null)
            ShowLight(playerLight.DisplayedEnergy, Mathf.RoundToInt(playerLight.MaxEnergy));
        ShowWaveLabel(waves != null ? waves.CurrentWave : 1);
        ApplyVisibility(bound.State);
        RefreshSecondary();
    }

    void BindWaves()
    {
        EnemySpawner next = FindAnyObjectByType<EnemySpawner>();
        if (next == null || waves == next)
        {
            ShowWaveLabel(waves != null ? waves.CurrentWave : 1);
            return;
        }

        UnbindWaves();
        waves = next;
        waves.WaveChanged += OnWaveChanged;
        ShowWaveLabel(waves.CurrentWave);
    }

    void UnbindWaves()
    {
        if (waves == null)
            return;

        waves.WaveChanged -= OnWaveChanged;
        waves = null;
    }

    void OnWaveChanged(int wave, bool announce)
    {
        ShowWaveLabel(wave);
        if (!announce)
        {
            HideAnnouncement();
            return;
        }

        string label = StageWave(wave);
        if (waveAnnouncementTitle != null)
            waveAnnouncementTitle.text = label;
        if (waveAnnouncementSubtitle != null)
            waveAnnouncementSubtitle.text = "새로운 적이 다가옵니다";

        announcementRemaining = announcementDuration;
        if (waveAnnouncement != null)
            waveAnnouncement.SetActive(true);
    }

    void ShowWaveLabel(int wave)
    {
        string label = StageWave(wave);
        if (waveText != null && waveText.text != label)
            waveText.text = label;
    }

    string StageWave(int wave)
    {
        string stage = StageManager.Instance != null ? StageManager.Instance.StageLabel + "   " : "";
        return stage + "웨이브 " + wave;
    }

    void HideAnnouncement()
    {
        announcementRemaining = 0f;
        if (waveAnnouncement != null)
            waveAnnouncement.SetActive(false);
    }

    void ApplyVisibility(GameState state)
    {
        if (canvasGroup == null)
            return;

        bool show = state == GameState.Playing || state == GameState.Paused || state == GameState.LevelUp;
        canvasGroup.alpha = show ? 1f : 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }

    void ShowHealth(int current, int max)
    {
        if (healthFill != null)
            healthFill.fillAmount = max <= 0 ? 0f : Mathf.Clamp01((float)current / max);

        if (healthText != null)
            healthText.text = "체력 " + current + " / " + max;
    }

    void ShowTime(float remaining)
    {
        if (timerText == null)
            return;

        int total = Mathf.FloorToInt(Mathf.Max(0f, remaining));
        int minutes = total / 60;
        int seconds = total % 60;
        timerText.text = minutes.ToString("00") + ":" + seconds.ToString("00");
    }

    void ShowScore(int score)
    {
        if (scoreText != null)
            scoreText.text = "점수 " + score.ToString("000000");
    }

    void ShowExperience()
    {
        if (experience == null)
            BindExperience();
        if (experience == null)
            return;

        ShowExperience(experience.Level, experience.CurrentExp, experience.RequiredExp);
    }

    void ShowExperience(int level, int current, int required)
    {
        string levelLabel = "레벨 " + level.ToString("00");
        string expLabel = "경험치 " + current + " / " + required;
        if (levelText != null && levelText.text != levelLabel)
            levelText.text = levelLabel;
        if (experienceText != null && experienceText.text != expLabel)
            experienceText.text = expLabel;
        if (experienceFill != null)
            experienceFill.fillAmount = required <= 0 ? 0f : Mathf.Clamp01((float)current / required);
    }

    void RefreshSecondary()
    {
        EnsureSecondarySlots();
        SecondaryWeaponManager manager = SecondaryWeaponManager.Instance;
        for (int i = 0; i < 2; i++)
        {
            bool filled = manager != null && manager.SlotFilled(i);
            if (secondaryFrames != null && secondaryFrames[i] != null)
                secondaryFrames[i].color = filled ? new Color(0.1f, 0.16f, 0.22f, 0.92f) : new Color(0.05f, 0.07f, 0.1f, 0.82f);
            if (secondaryIcons != null && secondaryIcons[i] != null)
            {
                secondaryIcons[i].sprite = filled ? manager.SlotIcon(i) : null;
                secondaryIcons[i].enabled = secondaryIcons[i].sprite != null;
            }

            if (secondaryLabels == null || secondaryLabels[i] == null)
                continue;

            string label = filled ? manager.SlotName(i) + " Lv." + manager.SlotLevel(i) : "비어 있음";
            string status = filled ? manager.SlotStatus(i) : "";
            if (!string.IsNullOrEmpty(status))
                label += "\n" + status;
            secondaryLabels[i].fontSize = string.IsNullOrEmpty(status) ? 16f : 13f;
            if (secondaryLabels[i].text != label)
                secondaryLabels[i].text = label;
        }
    }

    void EnsureSecondarySlots()
    {
        if (secondaryFrames != null)
            return;

        secondaryFrames = new Image[2];
        secondaryIcons = new Image[2];
        secondaryLabels = new TMP_Text[2];
        for (int i = 0; i < 2; i++)
        {
            GameObject slot = new GameObject("SecondarySlot" + (i + 1), typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
            slot.transform.SetParent(transform, false);
            RectTransform rect = slot.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(i == 0 ? -96f : 96f, 22f);
            rect.sizeDelta = new Vector2(176f, 58f);
            Image frame = slot.GetComponent<Image>();
            frame.raycastTarget = false;
            Outline outline = slot.GetComponent<Outline>();
            outline.effectColor = new Color(0.32f, 0.5f, 0.56f, 0.9f);
            outline.effectDistance = new Vector2(2f, -2f);
            secondaryFrames[i] = frame;

            GameObject iconObject = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconObject.transform.SetParent(slot.transform, false);
            RectTransform iconRect = iconObject.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0f, 0.5f);
            iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.anchoredPosition = new Vector2(8f, 0f);
            iconRect.sizeDelta = new Vector2(48f, 48f);
            Image icon = iconObject.GetComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            secondaryIcons[i] = icon;

            GameObject labelObject = new GameObject("Label", typeof(RectTransform));
            labelObject.transform.SetParent(slot.transform, false);
            RectTransform labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = new Vector2(0f, 0f);
            labelRect.anchorMax = new Vector2(1f, 1f);
            labelRect.offsetMin = new Vector2(62f, 4f);
            labelRect.offsetMax = new Vector2(-8f, -4f);
            TextMeshProUGUI label = labelObject.AddComponent<TextMeshProUGUI>();
            label.fontSize = 16;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.color = new Color(0.78f, 0.9f, 0.92f, 1f);
            label.raycastTarget = false;
            if (healthText != null && healthText.font != null)
                label.font = healthText.font;
            secondaryLabels[i] = label;
        }
    }
}
