using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class MenuButtonView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] Image background;
    [SerializeField] TMP_Text label;

    static readonly Color NormalBackground = new Color(0.106f, 0.149f, 0.208f, 1f);
    static readonly Color HoverBackground = new Color(0.263f, 0.851f, 0.784f, 1f);
    static readonly Color PressedBackground = new Color(0.16f, 0.55f, 0.51f, 1f);
    static readonly Color NormalLabel = new Color(0.263f, 0.851f, 0.784f, 1f);
    static readonly Color ActiveLabel = new Color(0.063f, 0.082f, 0.133f, 1f);

    bool hovered;
    bool pressed;

    void Awake()
    {
        Apply();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hovered = true;
        Apply();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
        pressed = false;
        Apply();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        pressed = true;
        Apply();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        pressed = false;
        Apply();
    }

    void Apply()
    {
        if (background != null)
            background.color = pressed ? PressedBackground : hovered ? HoverBackground : NormalBackground;

        if (label != null)
            label.color = hovered || pressed ? ActiveLabel : NormalLabel;
    }
}
