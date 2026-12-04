#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// Rebuilds LastLightKorean TMP Font Asset from Noto Sans KR while preserving asset GUID/path.
/// Menu: LastLight/Fonts/Rebuild Korean From NotoSansKR
/// Batch: -executeMethod RebuildLastLightKoreanFont.RebuildFromBatch
/// </summary>
public static class RebuildLastLightKoreanFont
{
    const string KoreanFontAssetPath = "Assets/Art/UI/LastLightKorean.asset";
    const string NotoFontPath = "Assets/Art/Fonts/NotoSansKR/NotoSansKR-Regular.otf";
    const string AppleGothicPath = "Assets/Art/UI/AppleGothic.ttf";
    const string StatusPath = "Assets/Editor/LastLightFontRebuildStatus.txt";

    [MenuItem("LastLight/Fonts/Rebuild Korean From NotoSansKR")]
    public static void RebuildFromMenu()
    {
        string result = RebuildInternal(deleteAppleGothic: false);
        EditorUtility.DisplayDialog("LastLight Font Rebuild", result, "OK");
    }

    [MenuItem("LastLight/Fonts/Rebuild Korean And Remove AppleGothic")]
    public static void RebuildAndRemoveAppleGothic()
    {
        string result = RebuildInternal(deleteAppleGothic: true);
        EditorUtility.DisplayDialog("LastLight Font Rebuild", result, "OK");
    }

    public static void RebuildFromBatch()
    {
        string result = RebuildInternal(deleteAppleGothic: false);
        File.WriteAllText(StatusPath, result + "\n");
        AssetDatabase.Refresh();
        if (!result.StartsWith("OK"))
        {
            Debug.LogError(result);
            EditorApplication.Exit(1);
            return;
        }

        Debug.Log(result);
        EditorApplication.Exit(0);
    }

    public static void RebuildAndRemoveFromBatch()
    {
        string result = RebuildInternal(deleteAppleGothic: true);
        File.WriteAllText(StatusPath, result + "\n");
        AssetDatabase.Refresh();
        if (!result.StartsWith("OK"))
        {
            Debug.LogError(result);
            EditorApplication.Exit(1);
            return;
        }

        Debug.Log(result);
        EditorApplication.Exit(0);
    }

    public static void DeleteAppleGothicFromBatch()
    {
        AssetDatabase.Refresh();
        TMP_FontAsset korean = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(KoreanFontAssetPath);
        if (korean == null)
        {
            File.WriteAllText(StatusPath, "FAIL: LastLightKorean missing; refuse AppleGothic delete\n");
            EditorApplication.Exit(1);
            return;
        }

        SerializedObject so = new SerializedObject(korean);
        SerializedProperty pathProp = so.FindProperty("m_SourceFontFilePath");
        string sourcePath = pathProp != null ? pathProp.stringValue : "";
        if (sourcePath == null || sourcePath.IndexOf("NotoSansKR", System.StringComparison.OrdinalIgnoreCase) < 0)
        {
            File.WriteAllText(StatusPath, "FAIL: LastLightKorean still not on NotoSansKR; refuse delete. source=" + sourcePath + "\n");
            EditorApplication.Exit(1);
            return;
        }

        if (AssetDatabase.LoadMainAssetAtPath(AppleGothicPath) == null && !File.Exists(AppleGothicPath))
        {
            File.WriteAllText(StatusPath, "OK: AppleGothic already absent\n");
            EditorApplication.Exit(0);
            return;
        }

        if (!AssetDatabase.DeleteAsset(AppleGothicPath))
        {
            // Fallback file delete if AssetDatabase path fails
            try
            {
                if (File.Exists(AppleGothicPath))
                    File.Delete(AppleGothicPath);
                if (File.Exists(AppleGothicPath + ".meta"))
                    File.Delete(AppleGothicPath + ".meta");
            }
            catch (System.Exception ex)
            {
                File.WriteAllText(StatusPath, "FAIL: delete AppleGothic: " + ex.Message + "\n");
                EditorApplication.Exit(1);
                return;
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        bool remains = File.Exists(AppleGothicPath);
        string msg = remains ? "FAIL: AppleGothic file still present" : "OK: AppleGothic deleted; Noto source=" + sourcePath;
        File.WriteAllText(StatusPath, msg + "\n");
        Debug.Log(msg);
        EditorApplication.Exit(remains ? 1 : 0);
    }

    static string RebuildInternal(bool deleteAppleGothic)
    {
        AssetDatabase.Refresh();

        Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(NotoFontPath);
        if (sourceFont == null)
            return "FAIL: Noto Sans KR font missing at " + NotoFontPath;

        string notoGuid = AssetDatabase.AssetPathToGUID(NotoFontPath);
        if (string.IsNullOrEmpty(notoGuid))
            return "FAIL: Noto Sans KR GUID missing";

        TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(KoreanFontAssetPath);
        if (existing == null)
            return "FAIL: LastLightKorean.asset missing at " + KoreanFontAssetPath;

        string preservedGuid = AssetDatabase.AssetPathToGUID(KoreanFontAssetPath);

        // Create a temporary Dynamic font asset from Noto, then copy settings onto the preserved asset path.
        TMP_FontAsset created = TMP_FontAsset.CreateFontAsset(
            sourceFont,
            90,
            9,
            GlyphRenderMode.SDFAA,
            1024,
            1024,
            AtlasPopulationMode.Dynamic,
            true);

        if (created == null)
            return "FAIL: TMP_FontAsset.CreateFontAsset returned null";

        created.name = "LastLightKorean";
        created.atlasPopulationMode = AtlasPopulationMode.Dynamic;
        created.isMultiAtlasTexturesEnabled = true;

        // Replace file contents of existing asset while keeping .meta GUID.
        // Destroy old sub-assets first.
        Object[] oldSubs = AssetDatabase.LoadAllAssetsAtPath(KoreanFontAssetPath);
        for (int i = 0; i < oldSubs.Length; i++)
        {
            Object sub = oldSubs[i];
            if (sub == null || sub == existing)
                continue;
            Object.DestroyImmediate(sub, true);
        }

        EditorUtility.CopySerialized(created, existing);
        existing.name = "LastLightKorean";

        // Ensure material / atlas textures are stored as sub-assets of LastLightKorean.
        Material mat = existing.material;
        if (mat != null)
        {
            mat.name = "LastLightKorean Atlas Material";
            if (AssetDatabase.GetAssetPath(mat) != KoreanFontAssetPath)
                AssetDatabase.AddObjectToAsset(mat, existing);
        }

        if (existing.atlasTextures != null)
        {
            for (int i = 0; i < existing.atlasTextures.Length; i++)
            {
                Texture2D atlas = existing.atlasTextures[i];
                if (atlas == null)
                    continue;
                atlas.name = "LastLightKorean Atlas";
                if (AssetDatabase.GetAssetPath(atlas) != KoreanFontAssetPath)
                    AssetDatabase.AddObjectToAsset(atlas, existing);
            }
        }

        // Explicit source font wiring for Dynamic population.
        SerializedObject so = new SerializedObject(existing);
        SerializedProperty sourceFile = so.FindProperty("m_SourceFontFile");
        if (sourceFile != null)
            sourceFile.objectReferenceValue = sourceFont;
        SerializedProperty sourceGuid = so.FindProperty("m_SourceFontFileGUID");
        if (sourceGuid != null)
            sourceGuid.stringValue = notoGuid;
        SerializedProperty sourcePath = so.FindProperty("m_SourceFontFilePath");
        if (sourcePath != null)
            sourcePath.stringValue = NotoFontPath;
        SerializedProperty editorRef = so.FindProperty("m_SourceFontFile_EditorRef");
        if (editorRef != null)
            editorRef.objectReferenceValue = sourceFont;
        SerializedProperty clearDyn = so.FindProperty("m_ClearDynamicDataOnBuild");
        if (clearDyn != null)
            clearDyn.boolValue = false;
        so.ApplyModifiedPropertiesWithoutUndo();

        existing.ReadFontAssetDefinition();
        EditorUtility.SetDirty(existing);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(KoreanFontAssetPath, ImportAssetOptions.ForceUpdate);

        // Destroy temporary created object (not yet an asset).
        Object.DestroyImmediate(created);

        string afterGuid = AssetDatabase.AssetPathToGUID(KoreanFontAssetPath);
        if (afterGuid != preservedGuid)
            return "FAIL: GUID changed from " + preservedGuid + " to " + afterGuid;

        TMP_FontAsset verify = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(KoreanFontAssetPath);
        if (verify == null)
            return "FAIL: reload verify failed";

        // Seed a few glyphs so Editor/Play Mode shows Korean immediately.
        string seed =
            "LAST LIGHT 게임 시작 무기 선택 조작법 체력 빛 에너지 경험치 레벨 생존 시간 점수 스테이지 " +
            "보스 레벨업 강화 다시 뽑기 일시정지 결과 메인 메뉴 복귀 다시 시작 " +
            "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789.,():/%+- ";
        verify.TryAddCharacters(seed, out string missing);
        EditorUtility.SetDirty(verify);
        AssetDatabase.SaveAssets();

        // Point TMP Settings default font at preserved asset (already GUID-based).
        TMP_Settings settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(
            "Assets/TextMesh Pro/Resources/TMP Settings.asset");
        if (settings == null)
            settings = Resources.Load<TMP_Settings>("TMP Settings");
        if (settings != null)
        {
            SerializedObject settingsSo = new SerializedObject(settings);
            SerializedProperty defaultFont = settingsSo.FindProperty("m_defaultFontAsset");
            if (defaultFont != null)
            {
                defaultFont.objectReferenceValue = verify;
                settingsSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(settings);
                AssetDatabase.SaveAssets();
            }
        }

        string removeMsg = "AppleGothic kept (verify first)";
        if (deleteAppleGothic)
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(AppleGothicPath) != null)
            {
                if (!AssetDatabase.DeleteAsset(AppleGothicPath))
                    return "FAIL: rebuilt font OK but AppleGothic delete failed";
                removeMsg = "AppleGothic deleted";
            }
            else
            {
                removeMsg = "AppleGothic already absent";
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        return "OK: LastLightKorean rebuilt from Noto Sans KR | GUID=" + afterGuid +
               " | source=" + NotoFontPath +
               " | missingSeedChars=" + (string.IsNullOrEmpty(missing) ? "none" : missing) +
               " | " + removeMsg;
    }
}
#endif
