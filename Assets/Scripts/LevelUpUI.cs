using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LevelUpUI : MonoBehaviour
{
    [SerializeField] GameObject panel;
    [SerializeField] TMP_Text[] titles;
    [SerializeField] TMP_Text[] descriptions;
    [SerializeField] TMP_Text[] changes;
    [SerializeField] Button[] selectButtons;
    [SerializeField] Image[] icons;
    [SerializeField] GameObject[] cards;
    [SerializeField] Button refreshButton;
    [SerializeField] TMP_Text refreshLabel;
    [SerializeField] Sprite placeholderIcon;

    UpgradeOffer[] offers;
    bool selecting;
    int refreshesLeft;

    void OnEnable()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.StateChanged -= OnStateChanged;
            GameManager.Instance.StateChanged += OnStateChanged;
        }

        WireButtons();
        Apply(GameManager.Instance != null ? GameManager.Instance.State : GameState.Ready);
    }

    void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.StateChanged -= OnStateChanged;
            GameManager.Instance.StateChanged += OnStateChanged;
        }

        Apply(GameManager.Instance != null ? GameManager.Instance.State : GameState.Ready);
    }

    void OnDisable()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.StateChanged -= OnStateChanged;
        UnwireButtons();
    }

    void WireButtons()
    {
        if (selectButtons == null)
            return;

        for (int i = 0; i < selectButtons.Length; i++)
        {
            int index = i;
            Button button = selectButtons[i];
            if (button == null)
                continue;

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => Select(index));
        }

        if (refreshButton != null)
        {
            refreshButton.onClick.RemoveAllListeners();
            refreshButton.onClick.AddListener(RefreshOffers);
        }
    }

    void UnwireButtons()
    {
        if (selectButtons == null)
            return;

        for (int i = 0; i < selectButtons.Length; i++)
        {
            if (selectButtons[i] != null)
                selectButtons[i].onClick.RemoveAllListeners();
        }

        if (refreshButton != null)
            refreshButton.onClick.RemoveAllListeners();
    }

    void OnStateChanged(GameState state)
    {
        Apply(state);
    }

    void Apply(GameState state)
    {
        if (state == GameState.LevelUp)
            ShowOffers();
        else
            Hide();
    }

    public void ShowOffers()
    {
        if (UpgradeManager.Instance == null)
            return;

        UpgradeManager.Instance.BeginChoice();
        bool reward = GameManager.Instance != null && GameManager.Instance.RewardChoicePending && StageManager.Instance != null;
        offers = reward ? StageManager.Instance.BuildRewards() : UpgradeManager.Instance.RollOffers();
        selecting = true;
        refreshesLeft = reward ? 0 : 1;
        PresentOffers();
    }

    void PresentOffers()
    {
        int count = offers != null ? offers.Length : 0;
        int slots = titles != null ? titles.Length : 0;
        if (selectButtons != null && selectButtons.Length > slots)
            slots = selectButtons.Length;

        for (int i = 0; i < slots; i++)
        {
            bool show = i < count;
            if (cards != null && i < cards.Length && cards[i] != null)
                cards[i].SetActive(show);
            if (!show)
                continue;

            if (titles != null && i < titles.Length && titles[i] != null)
                titles[i].text = offers[i].Title;
            if (descriptions != null && i < descriptions.Length && descriptions[i] != null)
                descriptions[i].text = offers[i].Description;
            if (changes != null && i < changes.Length && changes[i] != null)
                changes[i].text = offers[i].ChangeText;
            if (selectButtons != null && i < selectButtons.Length && selectButtons[i] != null)
                selectButtons[i].interactable = true;
            ApplyIcon(i, offers[i]);
        }

        if (refreshLabel != null)
            refreshLabel.text = refreshesLeft > 0 ? "다시 뽑기" : "다시 뽑기 사용됨";
        if (refreshButton != null)
            refreshButton.interactable = refreshesLeft > 0 && count > 0;

        if (panel != null)
            panel.SetActive(true);
    }

    void ApplyIcon(int index, UpgradeOffer offer)
    {
        if (icons == null || index >= icons.Length || icons[index] == null)
            return;

        bool real = offer.Icon != null;
        icons[index].sprite = real ? offer.Icon : placeholderIcon;
        icons[index].color = real ? Color.white : new Color(0.45f, 0.5f, 0.58f, 1f);
        icons[index].enabled = icons[index].sprite != null;
        icons[index].preserveAspect = true;
    }

    public void RefreshOffers()
    {
        if (!selecting || refreshesLeft <= 0 || offers == null)
            return;

        if (GameManager.Instance == null || GameManager.Instance.State != GameState.LevelUp)
            return;

        if (UpgradeManager.Instance == null)
            return;

        refreshesLeft--;
        UpgradeManager.Instance.BeginChoice();
        offers = UpgradeManager.Instance.RollOffers();
        PresentOffers();
    }

    public void Hide()
    {
        selecting = false;
        if (panel != null)
            panel.SetActive(false);
    }

    public void Select(int index)
    {
        if (!selecting || offers == null || index < 0 || index >= offers.Length)
            return;

        if (GameManager.Instance == null || GameManager.Instance.State != GameState.LevelUp)
            return;

        selecting = false;
        SetButtonsInteractable(false);

        bool reward = GameManager.Instance.RewardChoicePending;
        bool applied = UpgradeManager.Instance != null && UpgradeManager.Instance.TryApply(offers[index]);
        if (!applied)
            return;

        if (reward)
            GameManager.Instance.ClearRewardFlag();
        else if (PlayerExperience.Instance != null)
            PlayerExperience.Instance.ConsumePendingLevelUp();

        if (PlayerExperience.Instance != null && PlayerExperience.Instance.PendingLevelUps > 0)
        {
            ShowOffers();
            return;
        }

        GameManager.Instance.CompleteLevelUp();
        if (reward && StageManager.Instance != null)
            StageManager.Instance.AdvanceAfterReward();
    }

    void SetButtonsInteractable(bool interactable)
    {
        if (selectButtons == null)
            return;

        for (int i = 0; i < selectButtons.Length; i++)
        {
            if (selectButtons[i] != null)
                selectButtons[i].interactable = interactable;
        }
    }
}
