using UnityEngine;
using UnityEngine.InputSystem;

public class WeaponAim : MonoBehaviour
{
    const float ReferenceWidth = 55f / 48f;

    [SerializeField] Transform firePoint;
    [SerializeField] SpriteRenderer weaponRenderer;
    [SerializeField] Vector2 handOffset = new Vector2(0.32f, -0.08f);
    [SerializeField] float recoilDuration = 0.07f;
    [SerializeField] float recoilReturnDuration = 0.12f;
    [SerializeField] float moveBobAmount = 0.018f;
    [SerializeField] float sortUpThreshold = 0.42f;
    [SerializeField] float sortDownThreshold = 0.22f;
    [SerializeField] float bodyKickDistance = 0.018f;
    [SerializeField] float bodyKickDuration = 0.07f;
    [SerializeField] float bodyKickReturn = 0.1f;

    Camera mainCamera;
    Rigidbody2D body;
    Transform playerVisual;
    Vector2 gripOffset;
    Vector2 muzzleOffset;
    float aimRotationOffset;
    float recoilDistance = 0.08f;
    float weaponVisualScale = 1f;
    float weaponScale = 1f;
    float recoilTime = -1f;
    float bodyKickTime = -1f;
    float bodyKickStrength = 1f;
    float facingSide = 1f;
    float bobPhase;
    bool usingOffsets;
    bool placed;
    bool weaponBehind;
    Vector3 restLocal;
    Vector3 visualRestLocal;

    public Vector2 AimDirection { get; private set; }
    public bool HasAim { get; private set; }
    public float Recoil01 { get; private set; }
    public Vector2 HandOffset => handOffset;
    public float FacingSide => facingSide;

    void Awake()
    {
        mainCamera = Camera.main;
        if (transform.parent != null)
        {
            body = transform.parent.GetComponent<Rigidbody2D>();
            Transform visual = transform.parent.Find("Visual");
            if (visual != null)
            {
                playerVisual = visual;
                visualRestLocal = visual.localPosition;
            }
        }

        if (weaponRenderer == null)
            weaponRenderer = GetComponentInChildren<SpriteRenderer>();
        if (!placed)
            Place();
    }

    void Update()
    {
        if (!GameManager.GameplayActive)
        {
            HoldWhilePaused();
            return;
        }

        AimNow();
        AdvanceRecoil();
        AdvanceBodyKick();
    }

    public void ApplyWeapon(WeaponDefinition weapon)
    {
        ResetPresentation();
        if (weapon == null)
            return;

        if (weapon.weaponSprite != null)
            SetWeaponSprite(weapon.weaponSprite);

        gripOffset = weapon.gripOffset;
        muzzleOffset = weapon.muzzleOffset;
        aimRotationOffset = weapon.aimRotationOffset;
        recoilDistance = weapon.recoilDistance > 0.001f ? weapon.recoilDistance : 0.08f;
        weaponVisualScale = weapon.weaponVisualScale > 0.01f ? weapon.weaponVisualScale : 1f;
        usingOffsets = gripOffset.sqrMagnitude > 0.000001f || muzzleOffset.sqrMagnitude > 0.000001f;
        placed = true;
        RefreshWeaponScale();
        Place();
    }

    public void SetWeaponSprite(Sprite sprite)
    {
        if (weaponRenderer == null || sprite == null)
            return;

        weaponRenderer.sprite = sprite;
        RefreshWeaponScale();
        placed = true;
        Place();
    }

    public void Kick()
    {
        recoilTime = 0f;
        Recoil01 = 0f;
        ApplyRecoilPose();
        KickBody();
    }

    public void KickBody(float strength = -1f)
    {
        if (playerVisual == null)
            return;

        bodyKickStrength = strength > 0f ? strength : BodyKickForRecoil(recoilDistance);
        bodyKickTime = 0f;
        ApplyBodyKickPose();
    }

    public void ResetPresentation()
    {
        recoilTime = -1f;
        Recoil01 = 0f;
        bodyKickTime = -1f;
        ClearMuzzleFlash();
        ApplyRecoilPose();
        if (playerVisual != null)
            playerVisual.localPosition = visualRestLocal;
    }

    public void AimNow()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;
        if (mainCamera == null)
            return;

        Mouse mouse = Mouse.current;
        if (mouse == null)
            return;

        Vector2 origin = transform.parent != null ? (Vector2)transform.parent.position : (Vector2)transform.position;
        Vector2 mouseWorld = ScreenToWorld(mouse.position.ReadValue());
        Vector2 direction = mouseWorld - origin;
        AimAt(direction);
    }

    public void AimAt(Vector2 direction)
    {
        if (direction.sqrMagnitude <= 0.0001f)
            return;

        direction.Normalize();
        AimDirection = direction;
        HasAim = true;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        if (angle < 0f)
            angle += 360f;

        int sector = Mathf.RoundToInt(angle / 45f) % 8;
        if (sector != 2 && sector != 6)
            facingSide = sector >= 3 && sector <= 5 ? -1f : 1f;

        bool flip = direction.x < 0f;
        float correction = flip ? -aimRotationOffset : aimRotationOffset;
        float size = Mathf.Abs(transform.localScale.x);
        if (size < 0.01f)
            size = 1f;

        transform.localRotation = Quaternion.Euler(0f, 0f, angle + correction);
        transform.localScale = new Vector3(size, size, 1f);

        float bob = 0f;
        if (body != null && body.linearVelocity.sqrMagnitude > 0.05f && moveBobAmount > 0.0001f)
        {
            bobPhase += Time.deltaTime * 9.5f;
            bob = Mathf.Sin(bobPhase) * moveBobAmount;
        }
        else
            bobPhase = 0f;

        transform.localPosition = new Vector3(handOffset.x * facingSide, handOffset.y + bob, 0f);

        if (weaponRenderer != null)
            weaponRenderer.flipY = flip;

        ApplySorting(direction);
        Place();
        ApplyRecoilPose();
    }

    void RefreshWeaponScale()
    {
        if (weaponRenderer == null || weaponRenderer.sprite == null)
            return;

        float width = weaponRenderer.sprite.bounds.size.x;
        float fit = width > 0.01f ? ReferenceWidth / width : 1f;
        weaponScale = fit * (weaponVisualScale > 0.01f ? weaponVisualScale : 1f);
        weaponRenderer.transform.localScale = new Vector3(weaponScale, weaponScale, 1f);
    }

    void Place()
    {
        if (weaponRenderer == null)
            return;

        bool flip = weaponRenderer.flipY;
        if (usingOffsets)
        {
            Vector2 grip = gripOffset * weaponScale;
            Vector2 muzzle = muzzleOffset * weaponScale;
            restLocal = flip
                ? new Vector3(-grip.x, grip.y, 0f)
                : new Vector3(-grip.x, -grip.y, 0f);
            if (firePoint != null)
            {
                firePoint.localPosition = flip
                    ? new Vector3(muzzle.x - grip.x, grip.y - muzzle.y, 0f)
                    : new Vector3(muzzle.x - grip.x, muzzle.y - grip.y, 0f);
            }
        }
        else if (weaponRenderer.sprite != null)
        {
            float halfWidth = weaponRenderer.sprite.bounds.extents.x * weaponScale;
            restLocal = new Vector3(halfWidth, 0f, 0f);
            if (firePoint != null)
                firePoint.localPosition = new Vector3(halfWidth * 2f, 0f, 0f);
        }

        if (recoilTime < 0f)
            weaponRenderer.transform.localPosition = restLocal;
    }

    void AdvanceRecoil()
    {
        if (recoilTime < 0f)
            return;

        recoilTime += Time.deltaTime;
        float kick = recoilDuration > 0.01f ? recoilDuration : 0.07f;
        float back = recoilReturnDuration > 0.01f ? recoilReturnDuration : 0.12f;
        if (recoilTime < kick)
            Recoil01 = recoilTime / kick;
        else if (recoilTime < kick + back)
            Recoil01 = 1f - (recoilTime - kick) / back;
        else
        {
            recoilTime = -1f;
            Recoil01 = 0f;
        }

        ApplyRecoilPose();
    }

    void AdvanceBodyKick()
    {
        if (bodyKickTime < 0f || playerVisual == null)
            return;

        bodyKickTime += Time.deltaTime;
        float kick = bodyKickDuration > 0.01f ? bodyKickDuration : 0.07f;
        float back = bodyKickReturn > 0.01f ? bodyKickReturn : 0.1f;
        float amount;
        if (bodyKickTime < kick)
            amount = bodyKickTime / kick;
        else if (bodyKickTime < kick + back)
            amount = 1f - (bodyKickTime - kick) / back;
        else
        {
            bodyKickTime = -1f;
            amount = 0f;
        }

        ApplyBodyKickPose(amount);
    }

    void ApplyRecoilPose()
    {
        if (weaponRenderer == null)
            return;

        Vector3 offset = Vector3.zero;
        if (Recoil01 > 0.001f && firePoint != null)
        {
            Vector2 barrel = firePoint.localPosition;
            if (barrel.sqrMagnitude > 0.0001f)
            {
                float pivot = Mathf.Abs(transform.localScale.x);
                if (pivot < 0.01f)
                    pivot = 1f;
                offset = -(Vector3)(barrel.normalized * (recoilDistance / pivot) * Recoil01);
            }
        }

        weaponRenderer.transform.localPosition = restLocal + offset;
    }

    void ApplyBodyKickPose(float amount = -1f)
    {
        if (playerVisual == null)
            return;

        if (amount < 0f)
        {
            if (bodyKickTime < 0f)
            {
                playerVisual.localPosition = visualRestLocal;
                return;
            }

            float kick = bodyKickDuration > 0.01f ? bodyKickDuration : 0.07f;
            float back = bodyKickReturn > 0.01f ? bodyKickReturn : 0.1f;
            if (bodyKickTime < kick)
                amount = bodyKickTime / kick;
            else if (bodyKickTime < kick + back)
                amount = 1f - (bodyKickTime - kick) / back;
            else
                amount = 0f;
        }

        if (amount <= 0.001f || !HasAim)
        {
            playerVisual.localPosition = visualRestLocal;
            return;
        }

        Vector2 kickDir = -AimDirection * (bodyKickDistance * bodyKickStrength * amount);
        playerVisual.localPosition = visualRestLocal + new Vector3(kickDir.x, kickDir.y, 0f);
    }

    static float BodyKickForRecoil(float distance)
    {
        if (distance >= 0.12f)
            return 1f;
        if (distance >= 0.09f)
            return 0.85f;
        if (distance >= 0.05f)
            return 0.55f;
        if (distance >= 0.035f)
            return 0.35f;
        return 0.15f;
    }

    void ApplySorting(Vector2 direction)
    {
        if (weaponRenderer == null)
            return;

        if (weaponBehind)
        {
            if (direction.y < sortDownThreshold)
                weaponBehind = false;
        }
        else if (direction.y > sortUpThreshold)
            weaponBehind = true;

        if (weaponBehind)
        {
            weaponRenderer.sortingLayerName = "Characters";
            weaponRenderer.sortingOrder = -2;
        }
        else
        {
            weaponRenderer.sortingLayerName = "Weapons";
            weaponRenderer.sortingOrder = 1;
        }
    }

    void HoldWhilePaused()
    {
        if (GameManager.Instance == null)
            return;

        GameState state = GameManager.Instance.State;
        if (state == GameState.Paused || state == GameState.LevelUp)
            return;

        if (recoilTime < 0f && bodyKickTime < 0f)
            return;

        recoilTime = -1f;
        Recoil01 = 0f;
        bodyKickTime = -1f;
        ApplyRecoilPose();
        if (playerVisual != null)
            playerVisual.localPosition = visualRestLocal;
    }

    void ClearMuzzleFlash()
    {
        if (firePoint == null)
            return;

        for (int i = firePoint.childCount - 1; i >= 0; i--)
            Destroy(firePoint.GetChild(i).gameObject);
    }

    Vector2 ScreenToWorld(Vector2 screenPosition)
    {
        float depth = Mathf.Abs(mainCamera.transform.position.z - transform.position.z);
        Vector3 world = mainCamera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, depth));
        return world;
    }
}
