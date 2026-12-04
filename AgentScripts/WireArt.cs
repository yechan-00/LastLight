using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class WireArt
{
    public static string Main()
    {
        if (EditorApplication.isPlaying)
            return "blocked: play mode";

        AssetDatabase.Refresh();
        int imported = ConfigureTextures();
        AssetDatabase.SaveAssets();

        string pickups = WirePickups();
        string effects = WireEffects();
        string icons = WireIcons();
        string refresh = WireRefresh();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
        return "imported=" + imported + "\n" + pickups + "\n" + effects + "\n" + icons + "\n" + refresh;
    }

    static int ConfigureTextures()
    {
        string[] folders =
        {
            "Assets/Art/Pickups",
            "Assets/Art/UpgradeIcons",
            "Assets/Art/Effects/MuzzleFlash",
            "Assets/Art/Effects/ProjectileTrail",
            "Assets/Art/Effects/HitImpact",
            "Assets/Art/Effects/Explosion",
            "Assets/Art/Effects/EnemyDeath",
            "Assets/Art/Effects/PickupCollect",
            "Assets/Art/Effects/LevelUp",
            "Assets/Art/Effects/LightAura",
            "Assets/Art/Effects/Warning",
            "Assets/Art/Effects/SpecialAbility"
        };

        var paths = new List<string>();
        foreach (string folder in folders)
        {
            string abs = Path.Combine(Application.dataPath, folder.Substring("Assets/".Length));
            if (!Directory.Exists(abs))
                continue;
            foreach (string file in Directory.GetFiles(abs, "*.png"))
                paths.Add(folder + "/" + Path.GetFileName(file));
        }

        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string path in paths)
            {
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                    continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.spritePixelsToUnits = 48f;
                var standalone = importer.GetDefaultPlatformTextureSettings();
                standalone.textureCompression = TextureImporterCompression.Uncompressed;
                standalone.crunchedCompression = false;
                importer.SetPlatformTextureSettings(standalone);
                EditorUtility.SetDirty(importer);
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        foreach (string path in paths)
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

        int retuned = 0;
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string path in paths)
            {
                if (!path.Contains("/Pickups/"))
                    continue;
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (tex == null || importer == null)
                    continue;
                string name = Path.GetFileNameWithoutExtension(path);
                float target = 0.42f;
                if (name.StartsWith("Exp")) target = 0.4f;
                else if (name == "Heart") target = 0.5f;
                else if (name == "Lantern") target = 0.58f;
                else if (name == "Magnet") target = 0.5f;
                else if (name == "BossChest") target = 1.05f;
                importer.spritePixelsToUnits = Mathf.Max(1f, tex.height / target);
                retuned++;
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        foreach (string path in paths)
        {
            if (path.Contains("/Pickups/"))
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }

        return paths.Count;
    }

    static Sprite LoadSprite(string path)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Sprite[] LoadFrames(string folder)
    {
        string abs = Path.Combine(Application.dataPath, folder.Substring("Assets/".Length));
        return Directory.GetFiles(abs, "Frame_*.png")
            .OrderBy(path => path)
            .Select(path => folder + "/" + Path.GetFileName(path))
            .Select(LoadSprite)
            .Where(sprite => sprite != null)
            .ToArray();
    }

    static Material LitMaterial()
    {
        GameObject player = GameObject.Find("Player");
        if (player == null)
            return null;
        SpriteRenderer renderer = player.GetComponent<SpriteRenderer>();
        return renderer != null ? renderer.sharedMaterial : null;
    }

    static string WirePickups()
    {
        Sprite basic = LoadSprite("Assets/Art/Pickups/ExpBasic.png");
        Sprite gold = LoadSprite("Assets/Art/Pickups/ExpGold.png");
        var map = new Dictionary<string, string>
        {
            { "Assets/Prefabs/Pickups/Pickup_ExpBasic.prefab", "Assets/Art/Pickups/ExpBasic.png" },
            { "Assets/Prefabs/Pickups/Pickup_ExpGold.prefab", "Assets/Art/Pickups/ExpGold.png" },
            { "Assets/Prefabs/Pickups/Pickup_Heart.prefab", "Assets/Art/Pickups/Heart.png" },
            { "Assets/Prefabs/Pickups/Pickup_Lantern.prefab", "Assets/Art/Pickups/Lantern.png" },
            { "Assets/Prefabs/Pickups/Pickup_Magnet.prefab", "Assets/Art/Pickups/Magnet.png" },
            { "Assets/Prefabs/Pickups/Pickup_BossChest.prefab", "Assets/Art/Pickups/BossChest.png" }
        };
        Material lit = LitMaterial();
        var lines = new List<string>();
        foreach (var pair in map)
        {
            Sprite sprite = LoadSprite(pair.Value);
            GameObject prefab = PrefabUtility.LoadPrefabContents(pair.Key);
            SpriteRenderer renderer = prefab.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = Color.white;
            if (lit != null)
                renderer.sharedMaterial = lit;
            renderer.sortingLayerName = "Effects";
            renderer.sortingOrder = 4;
            prefab.transform.localScale = Vector3.one;
            PickupItem item = prefab.GetComponent<PickupItem>();
            SerializedObject so = new SerializedObject(item);
            so.FindProperty("basicExperienceSprite").objectReferenceValue = basic;
            so.FindProperty("goldExperienceSprite").objectReferenceValue = gold;
            so.FindProperty("goldVisual").boolValue = pair.Key.Contains("ExpGold");
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(prefab, pair.Key);
            PrefabUtility.UnloadPrefabContents(prefab);
            float height = sprite.rect.height / sprite.pixelsPerUnit;
            lines.Add(Path.GetFileName(pair.Key) + " sprite=" + sprite.name + " h=" + height.ToString("0.00") + " ppu=" + sprite.pixelsPerUnit.ToString("0"));
        }
        return string.Join(" | ", lines);
    }

    static void AssignFrames(SerializedObject so, string property, Sprite[] frames)
    {
        SerializedProperty prop = so.FindProperty(property);
        prop.arraySize = frames.Length;
        for (int i = 0; i < frames.Length; i++)
            prop.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
    }

    static string WireEffects()
    {
        EffectSet set = Object.FindAnyObjectByType<EffectSet>();
        if (set == null)
        {
            GameObject go = new GameObject("EffectSet");
            set = go.AddComponent<EffectSet>();
        }

        SerializedObject so = new SerializedObject(set);
        so.FindProperty("litMaterial").objectReferenceValue = LitMaterial();
        AssignFrames(so, "muzzleFrames", LoadFrames("Assets/Art/Effects/MuzzleFlash"));
        AssignFrames(so, "hitFrames", LoadFrames("Assets/Art/Effects/HitImpact"));
        AssignFrames(so, "deathFrames", LoadFrames("Assets/Art/Effects/EnemyDeath"));
        AssignFrames(so, "pickupFrames", LoadFrames("Assets/Art/Effects/PickupCollect"));
        AssignFrames(so, "levelUpFrames", LoadFrames("Assets/Art/Effects/LevelUp"));
        AssignFrames(so, "warningFrames", LoadFrames("Assets/Art/Effects/Warning"));
        so.ApplyModifiedPropertiesWithoutUndo();

        CreatePrepared("Assets/Prefabs/Effects/FX_Explosion.prefab", LoadFrames("Assets/Art/Effects/Explosion"), 14f);
        CreatePrepared("Assets/Prefabs/Effects/FX_LightAura.prefab", LoadFrames("Assets/Art/Effects/LightAura"), 12f);
        CreatePrepared("Assets/Prefabs/Effects/FX_SpecialSlashRed.prefab", new[] { LoadSprite("Assets/Art/Effects/SpecialAbility/SlashRed.png") }, 1f);
        CreatePrepared("Assets/Prefabs/Effects/FX_SpecialSlashBlue.prefab", new[] { LoadSprite("Assets/Art/Effects/SpecialAbility/SlashBlue.png") }, 1f);
        CreatePrepared("Assets/Prefabs/Effects/FX_SpecialAbility.prefab", new[] { LoadSprite("Assets/Art/Effects/SpecialAbility/AbilityCircle.png") }, 1f);

        return "muzzle=" + set.MuzzleFrames.Length
            + " hit=" + set.HitFrames.Length
            + " death=" + set.DeathFrames.Length
            + " pickup=" + set.PickupFrames.Length
            + " level=" + set.LevelUpFrames.Length
            + " warning=" + set.WarningFrames.Length;
    }

    static void CreatePrepared(string path, Sprite[] frames, float fps)
    {
        if (frames == null || frames.Length == 0 || frames[0] == null)
            return;
        Directory.CreateDirectory(Path.Combine(Application.dataPath, "Prefabs/Effects"));
        GameObject go = new GameObject(Path.GetFileNameWithoutExtension(path));
        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = frames[0];
        renderer.sortingLayerName = "Effects";
        renderer.sortingOrder = 8;
        Material lit = LitMaterial();
        if (lit != null)
            renderer.sharedMaterial = lit;
        PreparedEffect prepared = go.AddComponent<PreparedEffect>();
        SerializedObject so = new SerializedObject(prepared);
        AssignFrames(so, "frames", frames);
        so.FindProperty("framesPerSecond").floatValue = fps;
        so.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
    }

    static string WireIcons()
    {
        UpgradeManager manager = Object.FindAnyObjectByType<UpgradeManager>();
        if (manager == null)
            return "no upgrade manager";
        SerializedObject so = new SerializedObject(manager);
        so.FindProperty("powerIcon").objectReferenceValue = LoadSprite("Assets/Art/UpgradeIcons/Power.png");
        so.FindProperty("swiftIcon").objectReferenceValue = LoadSprite("Assets/Art/UpgradeIcons/MoveSpeed.png");
        so.FindProperty("rapidIcon").objectReferenceValue = LoadSprite("Assets/Art/UpgradeIcons/RapidFire.png");
        so.FindProperty("vitalityIcon").objectReferenceValue = LoadSprite("Assets/Art/UpgradeIcons/Vitality.png");
        so.FindProperty("criticalIcon").objectReferenceValue = LoadSprite("Assets/Art/UpgradeIcons/Critical.png");
        so.FindProperty("armorIcon").objectReferenceValue = LoadSprite("Assets/Art/UpgradeIcons/Armor.png");
        so.FindProperty("bulletSpeedIcon").objectReferenceValue = LoadSprite("Assets/Art/UpgradeIcons/Projectile.png");
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(manager);
        return "icons wired";
    }

    static string WireRefresh()
    {
        Transform button = null;
        foreach (Transform transform in Resources.FindObjectsOfTypeAll<Transform>())
        {
            if (transform != null && transform.name == "RefreshButton" && transform.gameObject.scene.IsValid())
            {
                button = transform;
                break;
            }
        }
        if (button == null)
            return "refresh button missing";

        Transform icon = button.Find("RefreshIcon");
        if (icon == null)
        {
            GameObject child = new GameObject("RefreshIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            child.transform.SetParent(button, false);
            icon = child.transform;
        }

        RectTransform rect = icon.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(10f, 0f);
        rect.sizeDelta = new Vector2(36f, 36f);
        Image image = icon.GetComponent<Image>();
        image.sprite = LoadSprite("Assets/Art/UpgradeIcons/Reroll.png");
        image.color = Color.white;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return "refresh icon " + (image.sprite != null ? image.sprite.name : "null");
    }
}
