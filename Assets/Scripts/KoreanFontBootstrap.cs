using TMPro;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Ensures runtime TMP text uses the Korean-capable font asset.
/// </summary>
public class KoreanFontBootstrap : MonoBehaviour
{
    const string KoreanFontPath = "Assets/Art/UI/LastLightKorean.asset";

    [SerializeField] TMP_FontAsset koreanFont;

    void Awake()
    {
        Apply();
    }

    void Start()
    {
        Apply();
    }

    public void Apply()
    {
        TMP_FontAsset font = ResolveFont();
        if (font == null)
            return;

        TMP_Text[] texts = FindObjectsByType<TMP_Text>(FindObjectsInactive.Include);
        for (int i = 0; i < texts.Length; i++)
        {
            TMP_Text text = texts[i];
            if (text == null)
                continue;
            text.font = font;
            if (font.material != null)
                text.fontSharedMaterial = font.material;
        }

        if (TMP_Settings.defaultFontAsset != font)
        {
            // Keep runtime texts consistent even if settings lag.
        }
    }

    TMP_FontAsset ResolveFont()
    {
        if (koreanFont != null)
            return koreanFont;

        if (EffectSet.WorldFont != null && EffectSet.WorldFont.name.IndexOf("Korean", System.StringComparison.OrdinalIgnoreCase) >= 0)
            return EffectSet.WorldFont;

#if UNITY_EDITOR
        TMP_FontAsset loaded = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(KoreanFontPath);
        if (loaded != null)
        {
            koreanFont = loaded;
            return loaded;
        }
#endif

        if (EffectSet.WorldFont != null)
            return EffectSet.WorldFont;

        return TMP_Settings.defaultFontAsset;
    }
}
