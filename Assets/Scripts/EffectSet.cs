using TMPro;
using UnityEngine;

public class EffectSet : MonoBehaviour
{
    public static EffectSet Instance { get; private set; }

    public static Material LitMaterial => Instance != null ? Instance.litMaterial : null;
    public static TMP_FontAsset WorldFont => Instance != null ? Instance.worldFont : null;

    [SerializeField] Material litMaterial;
    [SerializeField] TMP_FontAsset worldFont;
    [SerializeField] Sprite trailSprite;
    [SerializeField] Sprite[] muzzleFrames;
    [SerializeField] Sprite[] hitFrames;
    [SerializeField] Sprite[] deathFrames;
    [SerializeField] Sprite[] pickupFrames;
    [SerializeField] Sprite[] levelUpFrames;
    [SerializeField] Sprite[] warningFrames;
    [SerializeField] Sprite[] lightAuraFrames;
    [SerializeField] Sprite[] explosionFrames;

    public Sprite TrailSprite => trailSprite;
    public Sprite[] MuzzleFrames => muzzleFrames;
    public Sprite[] HitFrames => hitFrames;
    public Sprite[] DeathFrames => deathFrames;
    public Sprite[] PickupFrames => pickupFrames;
    public Sprite[] LevelUpFrames => levelUpFrames;
    public Sprite[] WarningFrames => warningFrames;
    public Sprite[] LightAuraFrames => lightAuraFrames;
    public Sprite[] ExplosionFrames => explosionFrames;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
