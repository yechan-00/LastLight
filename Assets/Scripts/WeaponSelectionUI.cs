using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WeaponSelectionUI : MonoBehaviour
{
    [SerializeField] WeaponManager weapons;

    GameObject panel;
    bool built;

    void Start()
    {
        if (weapons == null)
        {
            GameObject player = GameObject.Find("Player");
            if (player != null)
                weapons = player.GetComponent<WeaponManager>();
        }

        EnsureButtons();
    }

    public void Open()
    {
        if (GameManager.Instance != null && GameManager.Instance.State == GameState.Playing)
            GameManager.Instance.PauseGame();

        EnsurePanel();
        Refresh();
        panel.SetActive(true);
        panel.transform.SetAsLastSibling();
    }

    public void Close()
    {
        if (panel != null)
            panel.SetActive(false);
    }

    void EnsureButtons()
    {
        AddButton(FindNamed("MainMenuPanel"), "WeaponMenuButton", "무기", new Vector2(0f, -266f));
        AddButton(FindNamed("PausePanel"), "WeaponPauseButton", "무기", new Vector2(0f, -212f));
    }

    void AddButton(GameObject parent, string name, string label, Vector2 position)
    {
        if (parent == null || parent.transform.Find(name) != null)
            return;

        GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent.transform, false);
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(220f, 42f);
        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.12f, 0.2f, 0.28f, 1f);
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(Open);

        GameObject textObject = new GameObject("Label", typeof(RectTransform));
        textObject.transform.SetParent(buttonObject.transform, false);
        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.text = label;
        text.fontSize = 22;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(0.45f, 0.9f, 0.86f, 1f);
        text.raycastTarget = false;
        Stretch(text.rectTransform);
        CopyFont(text);
    }

    void EnsurePanel()
    {
        if (built && panel != null)
            return;

        Transform parent = transform;
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas != null)
            parent = canvas.transform;

        panel = new GameObject("WeaponSelectPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panel.transform.SetParent(parent, false);
        Stretch(panel.GetComponent<RectTransform>());
        Image dim = panel.GetComponent<Image>();
        dim.color = new Color(0.04f, 0.06f, 0.1f, 0.94f);
        dim.raycastTarget = true;

        GameObject card = new GameObject("Card", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        card.transform.SetParent(panel.transform, false);
        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.sizeDelta = new Vector2(760f, 640f);
        card.GetComponent<Image>().color = new Color(0.08f, 0.12f, 0.18f, 1f);

        CreateLabel(card.transform, "Title", "무기 선택", 32, new Color(0.91f, 0.77f, 0.42f, 1f), new Vector2(0f, -18f), new Vector2(700f, 42f), new Vector2(0.5f, 1f));
        CreateButton(card.transform, "Close", "닫기", new Vector2(0f, 18f), Close);

        WeaponDefinition[] list = weapons != null ? weapons.Weapons : null;
        int count = list != null ? list.Length : 0;
        for (int i = 0; i < count; i++)
        {
            if (list[i] == null)
                continue;
            CreateRow(card.transform, list[i], i);
        }

        built = true;
        panel.SetActive(false);
    }

    void CreateRow(Transform parent, WeaponDefinition weapon, int index)
    {
        GameObject row = new GameObject(weapon.id.ToString(), typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        row.transform.SetParent(parent, false);
        RectTransform rect = row.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -70f - index * 88f);
        rect.sizeDelta = new Vector2(700f, 80f);
        Image image = row.GetComponent<Image>();
        image.color = new Color(0.11f, 0.16f, 0.24f, 1f);
        Button button = row.GetComponent<Button>();
        button.targetGraphic = image;
        WeaponId id = weapon.id;
        button.onClick.AddListener(() => Choose(id));

        GameObject iconObject = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        iconObject.transform.SetParent(row.transform, false);
        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0f, 0.5f);
        iconRect.anchorMax = new Vector2(0f, 0.5f);
        iconRect.anchoredPosition = new Vector2(42f, 0f);
        iconRect.sizeDelta = new Vector2(64f, 36f);
        Image icon = iconObject.GetComponent<Image>();
        icon.sprite = weapon.weaponSprite;
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        string body = weapon.displayName + "\n" + weapon.attackStyle
            + "    DMG " + weapon.damage
            + "    RATE " + weapon.fireInterval.ToString("0.00") + "s"
            + "\n" + weapon.abilityText;
        TextMeshProUGUI text = CreateLabel(row.transform, "Info", body, 16, new Color(0.78f, 0.9f, 0.92f, 1f), new Vector2(78f, 0f), new Vector2(560f, 72f), new Vector2(0f, 0.5f));
        text.alignment = TextAlignmentOptions.MidlineLeft;
    }

    void Choose(WeaponId id)
    {
        if (weapons != null)
            weapons.Equip(id);
        Close();
    }

    void Refresh()
    {
    }

    TextMeshProUGUI CreateLabel(Transform parent, string name, string value, float size, Color color, Vector2 position, Vector2 dimensions, Vector2 anchor)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform));
        textObject.transform.SetParent(parent, false);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = dimensions;
        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        CopyFont(text);
        return text;
    }

    void CreateButton(Transform parent, string name, string label, Vector2 position, UnityEngine.Events.UnityAction action)
    {
        GameObject buttonObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(180f, 40f);
        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.15f, 0.28f, 0.32f, 1f);
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        TextMeshProUGUI text = CreateLabel(buttonObject.transform, "Label", label, 20, new Color(0.91f, 0.77f, 0.42f, 1f), Vector2.zero, new Vector2(180f, 40f), new Vector2(0.5f, 0.5f));
        text.rectTransform.pivot = new Vector2(0.5f, 0.5f);
    }

    static GameObject FindNamed(string name)
    {
        Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].name == name && all[i].gameObject.scene.IsValid())
                return all[i].gameObject;
        }

        return null;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    static void CopyFont(TMP_Text text)
    {
        GameObject health = GameObject.Find("HealthText");
        TMP_Text sample = health != null ? health.GetComponent<TMP_Text>() : null;
        if (sample != null && sample.font != null)
            text.font = sample.font;
    }
}
