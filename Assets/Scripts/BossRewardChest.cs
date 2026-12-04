using UnityEngine;

public class BossRewardChest : MonoBehaviour
{
    public static bool Pending { get; private set; }

    public static bool Spawn(Vector3 position)
    {
        if (Pending || PickupService.Instance == null)
            return false;

        PickupItem chest = PickupService.Instance.SpawnBossChest(position);
        if (chest == null)
            return false;

        Pending = true;
        return true;
    }

    public static bool Claim()
    {
        if (!Pending)
            return false;

        Pending = false;
        return true;
    }

    public static void Clear()
    {
        Pending = false;
    }
}
