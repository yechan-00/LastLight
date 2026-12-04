using UnityEditor;
using UnityEngine;

public static class WireFx
{
    public static string Main()
    {
        if (EditorApplication.isPlaying)
            return "playing";

        var set = Object.FindAnyObjectByType<EffectSet>();
        if (set == null)
            return "no effect set";

        var so = new SerializedObject(set);
        so.FindProperty("trailSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Effects/ProjectileTrail/Frame_06.png");
        so.FindProperty("worldFont").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        so.ApplyModifiedPropertiesWithoutUndo();

        string styles = SetStyle("Assets/Prefabs/Enemy_Normal.prefab", 0)
            + " " + SetStyle("Assets/Prefabs/Enemy_Fast.prefab", 1)
            + " " + SetStyle("Assets/Prefabs/Enemy_Tank.prefab", 2)
            + " " + SetStyle("Assets/Prefabs/Enemy_Ranged.prefab", 3);

        EditorSceneManagerMark();
        return "trail=" + (set.TrailSprite != null ? set.TrailSprite.name : "null")
            + " font=" + (EffectSet.WorldFont != null ? EffectSet.WorldFont.name : "null")
            + " " + styles;
    }

    static string SetStyle(string path, int value)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        var health = root.GetComponent<EnemyHealth>();
        var so = new SerializedObject(health);
        var prop = so.FindProperty("deathStyle");
        int beforeHp = so.FindProperty("maxHealth").intValue;
        prop.intValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
        int afterHp = so.FindProperty("maxHealth").intValue;
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
        return System.IO.Path.GetFileNameWithoutExtension(path) + "=" + value + " hp" + beforeHp + "/" + afterHp;
    }

    static void EditorSceneManagerMark()
    {
        var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
    }
}
