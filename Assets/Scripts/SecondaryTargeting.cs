using System.Collections.Generic;
using UnityEngine;

public static class SecondaryTargeting
{
    static readonly List<EnemyHealth> Living = new List<EnemyHealth>(64);

    public static EnemyHealth Nearest(EnemySpawner spawner, Vector2 origin, float radius, EnemyHealth except)
    {
        if (spawner == null)
            return null;

        spawner.CopyLiving(Living);
        float limit = radius * radius;
        EnemyHealth best = null;
        float bestDistance = limit;
        for (int i = 0; i < Living.Count; i++)
        {
            EnemyHealth health = Living[i];
            if (health == null || health == except || health.IsDefeated)
                continue;

            float distance = ((Vector2)health.transform.position - origin).sqrMagnitude;
            if (distance > bestDistance)
                continue;

            bestDistance = distance;
            best = health;
        }

        return best;
    }

    public static int Collect(EnemySpawner spawner, List<EnemyHealth> destination)
    {
        destination.Clear();
        if (spawner == null)
            return 0;

        spawner.CopyLiving(Living);
        for (int i = 0; i < Living.Count; i++)
        {
            if (Living[i] != null && !Living[i].IsDefeated)
                destination.Add(Living[i]);
        }

        return destination.Count;
    }
}
