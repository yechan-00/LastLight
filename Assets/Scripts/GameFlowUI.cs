using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class GameFlowUI : MonoBehaviour
{
    const string VolumeKey = "MasterVolume";
    const string FullscreenKey = "Fullscreen";

    [SerializeField] GameObject menuBackground;
    [SerializeField] GameObject mainMenuPanel;
    [SerializeField] GameObject howToPlayPanel;
    [SerializeField] GameObject settingsPanel;
    [SerializeField] GameObject pausePanel;
    [SerializeField] GameObject resultPanel;

    [SerializeField] Button playButton;
    [SerializeField] Button howToPlayButton;
    [SerializeField] Button settingsButton;
    [SerializeField] Button quitButton;
    [SerializeField] Button howToPlayBackButton;
    [SerializeField] Button settingsBackButton;
    [SerializeField] Button resumeButton;
    [SerializeField] Button pauseRestartButton;
    [SerializeField] Button pauseMenuButton;
    [SerializeField] Button resultRestartButton;
    [SerializeField] Button resultMenuButton;

    [SerializeField] Slider volumeSlider;
    [SerializeField] Toggle fullscreenToggle;
    [SerializeField] TMP_Text resultTitle;
    [SerializeField] Image resultBanner;
    [SerializeField] Sprite victoryBanner;
    [SerializeField] Sprite defeatBanner;
    [SerializeField] TMP_Text survivalText;
    [SerializeField] TMP_Text scoreText;
    [SerializeField] TMP_Text defeatedText;

    GameManager bound;
    bool showHowToPlay;
    bool showSettings;


    void EnsureKoreanFont()
    {
        KoreanFontBootstrap bootstrap = GetComponent<KoreanFontBootstrap>();
        if (bootstrap == null)
            bootstrap = gameObject.AddComponent<KoreanFontBootstrap>();
        bootstrap.Apply();
    }

    void OnEnable()
    {
        EnsureKoreanFont();
        Bind();
        WireButtons();
        LoadSettings();
    }

    void Start()
    {
        EnsureKoreanFont();
        Bind();
        WireButtons();
        LoadSettings();
        ApplyState();
    }

    void OnDisable()
    {
        Unbind();
        UnwireButtons();
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame)
            return;

        if (bound == null)
            return;

        if (bound.State == GameState.Playing)
            bound.PauseGame();
        else if (bound.State == GameState.Paused)
            bound.ResumeGame();
    }

    public void ShowHowToPlay()
    {
        if (bound == null || bound.State != GameState.Ready)
            return;

        showHowToPlay = true;
        showSettings = false;
        ApplyState();
    }

    public void ShowSettings()
    {
        if (bound == null || bound.State != GameState.Ready)
            return;

        showSettings = true;
        showHowToPlay = false;
        ApplyState();
    }

    public void BackToMainMenuPanels()
    {
        showHowToPlay = false;
        showSettings = false;
        ApplyState();
    }

    public void OnPlay()
    {
        if (bound == null)
            return;

        showHowToPlay = false;
        showSettings = false;
        bound.StartGame();
    }

    public void OnResume()
    {
        if (bound != null)
            bound.ResumeGame();
    }

    public void OnRestart()
    {
        showHowToPlay = false;
        showSettings = false;
        if (bound != null)
            bound.RestartGame();
    }

    public void OnMainMenu()
    {
        showHowToPlay = false;
        showSettings = false;
        if (bound != null)
            bound.ReturnToMainMenu();
    }

    public void OnQuit()
    {
        if (Application.isEditor)
            return;

        Application.Quit();
    }

    public void OnVolumeChanged(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat(VolumeKey, value);
        PlayerPrefs.Save();
    }

    public void OnFullscreenChanged(bool value)
    {
        Screen.fullScreen = value;
        PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0);
        PlayerPrefs.Save();
    }

    void Bind()
    {
        GameManager manager = GameManager.Instance;
        if (manager == null || bound == manager)
            return;

        Unbind();
        bound = manager;
        bound.StateChanged += OnStateChanged;
    }

    void Unbind()
    {
        if (bound == null)
            return;

        bound.StateChanged -= OnStateChanged;
        bound = null;
    }

    void WireButtons()
    {
        Wire(playButton, OnPlay);
        Wire(howToPlayButton, ShowHowToPlay);
        Wire(settingsButton, ShowSettings);
        Wire(quitButton, OnQuit);
        Wire(howToPlayBackButton, BackToMainMenuPanels);
        Wire(settingsBackButton, BackToMainMenuPanels);
        Wire(resumeButton, OnResume);
        Wire(pauseRestartButton, OnRestart);
        Wire(pauseMenuButton, OnMainMenu);
        Wire(resultRestartButton, OnRestart);
        Wire(resultMenuButton, OnMainMenu);

        if (volumeSlider != null)
        {
            volumeSlider.onValueChanged.RemoveListener(OnVolumeChanged);
            volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        }

        if (fullscreenToggle != null)
        {
            fullscreenToggle.onValueChanged.RemoveListener(OnFullscreenChanged);
            fullscreenToggle.onValueChanged.AddListener(OnFullscreenChanged);
        }
    }

    void UnwireButtons()
    {
        Unwire(playButton, OnPlay);
        Unwire(howToPlayButton, ShowHowToPlay);
        Unwire(settingsButton, ShowSettings);
        Unwire(quitButton, OnQuit);
        Unwire(howToPlayBackButton, BackToMainMenuPanels);
        Unwire(settingsBackButton, BackToMainMenuPanels);
        Unwire(resumeButton, OnResume);
        Unwire(pauseRestartButton, OnRestart);
        Unwire(pauseMenuButton, OnMainMenu);
        Unwire(resultRestartButton, OnRestart);
        Unwire(resultMenuButton, OnMainMenu);

        if (volumeSlider != null)
            volumeSlider.onValueChanged.RemoveListener(OnVolumeChanged);

        if (fullscreenToggle != null)
            fullscreenToggle.onValueChanged.RemoveListener(OnFullscreenChanged);
    }

    static void Wire(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null)
            return;

        button.onClick.RemoveListener(action);
        button.onClick.AddListener(action);
    }

    static void Unwire(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null)
            return;

        button.onClick.RemoveListener(action);
    }

    void LoadSettings()
    {
        float volume = PlayerPrefs.GetFloat(VolumeKey, 1f);
        AudioListener.volume = volume;
        if (volumeSlider != null)
            volumeSlider.SetValueWithoutNotify(volume);

        if (!PlayerPrefs.HasKey(FullscreenKey))
        {
            if (fullscreenToggle != null)
                fullscreenToggle.SetIsOnWithoutNotify(Screen.fullScreen);
            return;
        }

        bool fullscreen = PlayerPrefs.GetInt(FullscreenKey) == 1;
        Screen.fullScreen = fullscreen;
        if (fullscreenToggle != null)
            fullscreenToggle.SetIsOnWithoutNotify(fullscreen);
    }

    void OnStateChanged(GameState state)
    {
        if (state != GameState.Ready)
        {
            showHowToPlay = false;
            showSettings = false;
        }

        ApplyState();
    }

    void ApplyState()
    {
        GameState state = bound != null ? bound.State : GameState.Ready;
        bool menu = state == GameState.Ready;
        bool paused = state == GameState.Paused;
        bool result = state == GameState.Victory || state == GameState.Defeat;

        SetActive(menuBackground, menu || paused || result);
        SetActive(mainMenuPanel, menu && !showHowToPlay && !showSettings);
        SetActive(howToPlayPanel, menu && showHowToPlay);
        SetActive(settingsPanel, menu && showSettings);
        SetActive(pausePanel, paused);
        SetActive(resultPanel, result);

        if (!result)
            return;

        bool victory = state == GameState.Victory;
        bool showBanner = resultBanner != null && (victory ? victoryBanner : defeatBanner) != null;
        if (resultBanner != null)
        {
            resultBanner.gameObject.SetActive(showBanner);
            if (showBanner)
            {
                resultBanner.sprite = victory ? victoryBanner : defeatBanner;
                resultBanner.color = Color.white;
                resultBanner.preserveAspect = true;
            }
        }

        if (resultTitle != null)
        {
            resultTitle.gameObject.SetActive(!showBanner);
            resultTitle.text = victory ? "승리" : "패배";
            resultTitle.color = victory
                ? new Color(0.906f, 0.773f, 0.420f, 1f)
                : new Color(0.910f, 0.357f, 0.396f, 1f);
        }

        if (bound == null)
            return;

        if (survivalText != null)
        {
            survivalText.text = "생존 시간\n" + FormatTime(bound.SurvivalTime)
                + "\n최고 기록\n" + FormatTime(bound.BestSurvivalTime);
        }
        if (scoreText != null)
            scoreText.text = "점수\n" + bound.Score.ToString("000000");
        if (defeatedText != null)
            defeatedText.text = "처치\n" + bound.EnemiesDefeated;
    }

    static string FormatTime(float seconds)
    {
        int total = Mathf.FloorToInt(Mathf.Max(0f, seconds));
        return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
    }

    static void SetActive(GameObject target, bool active)
    {
        if (target != null && target.activeSelf != active)
            target.SetActive(active);
    }
}
