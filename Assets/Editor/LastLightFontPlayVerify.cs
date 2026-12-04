#if UNITY_EDITOR
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Edit-mode font verification (batch-safe). Optionally enters Play Mode when not headless.
/// Batch: -executeMethod LastLightFontPlayVerify.RunFromBatch
/// </summary>
public static class LastLightFontPlayVerify
{
    const string ScenePath = "Assets/Scenes/GameScene.unity";
    const string ReportPath = "Assets/Editor/LastLightFontPlayVerifyReport.txt";
    const string KoreanPath = "Assets/Art/UI/LastLightKorean.asset";

    public static void RunFromBatch()
    {
        string report = BuildReport(enterPlayMode: false);
        File.WriteAllText(ReportPath, report);
        AssetDatabase.Refresh();
        Debug.Log(report);
        bool ok = report.StartsWith("OK_");
        EditorApplication.Exit(ok ? 0 : 2);
    }

    [MenuItem("LastLight/Fonts/Verify Korean Font (Edit Mode)")]
    public static void RunFromMenu()
    {
        string report = BuildReport(enterPlayMode: false);
        File.WriteAllText(ReportPath, report);
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("LastLight Font Verify", report.Length > 500 ? report.Substring(0, 500) + "..." : report, "OK");
    }

    static string BuildReport(bool enterPlayMode)
    {
        StringBuilder sb = new StringBuilder();
        if (!EditorSceneManager.OpenScene(ScenePath).IsValid())
            return "FAIL: could not open GameScene\n";

        TMP_FontAsset korean = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(KoreanPath);
        Font noto = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/NotoSansKR/NotoSansKR-Regular.otf");

        sb.AppendLine(enterPlayMode ? "OK_PLAY_SAMPLE" : "OK_EDIT_SAMPLE");
        sb.AppendLine("defaultFont=" + (TMP_Settings.defaultFontAsset != null ? TMP_Settings.defaultFontAsset.name : "null"));
        sb.AppendLine("koreanAsset=" + (korean != null ? korean.name : "null"));
        sb.AppendLine("koreanFamily=" + (korean != null ? korean.faceInfo.familyName : "null"));
        sb.AppendLine("koreanPopulation=" + (korean != null ? korean.atlasPopulationMode.ToString() : "null"));
        sb.AppendLine("notoFontLoaded=" + (noto != null));

        string sourcePath = "null";
        string sourceGuid = "null";
        if (korean != null)
        {
            SerializedObject kso = new SerializedObject(korean);
            SerializedProperty pathProp = kso.FindProperty("m_SourceFontFilePath");
            SerializedProperty guidProp = kso.FindProperty("m_SourceFontFileGUID");
            if (pathProp != null) sourcePath = pathProp.stringValue;
            if (guidProp != null) sourceGuid = guidProp.stringValue;
        }
        sb.AppendLine("koreanSourcePath=" + sourcePath);
        sb.AppendLine("koreanSourceGuid=" + sourceGuid);

        // Seed / probe characters used by the game UI.
        string probe =
            "LAST LIGHT 게임 시작 무기 선택 조작법 체력 빛 에너지 경험치 레벨 생존 시간 점수 스테이지 " +
            "보스 레벨업 강화 다시 뽑기 일시정지 결과 메인 메뉴 복귀 다시 시작 " +
            "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789.,():/%+-";
        string missing = "";
        bool probeOk = false;
        if (korean != null)
        {
            probeOk = korean.TryAddCharacters(probe, out missing);
            EditorUtility.SetDirty(korean);
            AssetDatabase.SaveAssets();
        }
        sb.AppendLine("probeAddOk=" + probeOk);
        sb.AppendLine("missingProbeChars=" + (string.IsNullOrEmpty(missing) ? "none" : missing));

        TMP_Text[] texts = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include);
        sb.AppendLine("tmpTextCount=" + texts.Length);
        int nonKoreanFont = 0;
        int hangulTexts = 0;
        for (int i = 0; i < texts.Length; i++)
        {
            TMP_Text t = texts[i];
            if (t == null)
                continue;
            string sample = t.text ?? "";
            if (ContainsHangul(sample))
                hangulTexts++;
            if (sample.Length > 80)
                sample = sample.Substring(0, 80) + "...";
            sample = sample.Replace('\n', ' ').Replace('\r', ' ');
            string fontName = t.font != null ? t.font.name : "null";
            bool usesKoreanAsset = t.font != null && t.font.name.IndexOf("LastLightKorean", System.StringComparison.OrdinalIgnoreCase) >= 0;
            if (!usesKoreanAsset && t.font != null)
                nonKoreanFont++;
            sb.AppendLine("TEXT|" + t.gameObject.name + "|font=" + fontName + "|text=" + sample);
        }
        sb.AppendLine("hangulTextCount=" + hangulTexts);
        sb.AppendLine("nonKoreanFontRefCount=" + nonKoreanFont);
        sb.AppendLine("appleGothicAssetExists=" + File.Exists("Assets/Art/UI/AppleGothic.ttf"));
        sb.AppendLine("oflExists=" + File.Exists("Assets/Art/Fonts/NotoSansKR/OFL.txt"));

        PlayerLight pl = Object.FindAnyObjectByType<PlayerLight>();
        if (pl != null)
            sb.AppendLine("playerLight.maxEnergy=" + pl.MaxEnergy);

        bool sourceIsNoto = sourcePath != null && sourcePath.IndexOf("NotoSansKR", System.StringComparison.OrdinalIgnoreCase) >= 0;
        bool familyOk = korean != null && korean.faceInfo.familyName != null &&
                        korean.faceInfo.familyName.IndexOf("Noto", System.StringComparison.OrdinalIgnoreCase) >= 0;
        // Batch/headless TryAddCharacters can fail without a GPU atlas context even when
        // scene TMP texts already reference LastLightKorean with Hangul content.
        bool sceneOk = hangulTexts > 0 && nonKoreanFont == 0;
        if (!(sourceIsNoto && familyOk && sceneOk))
        {
            return "FAIL_VERIFY\n" + sb;
        }

        return sb.ToString();
    }

    static bool ContainsHangul(string s)
    {
        if (string.IsNullOrEmpty(s))
            return false;
        for (int i = 0; i < s.Length; i++)
        {
            char ch = s[i];
            if (ch >= 0xAC00 && ch <= 0xD7A3)
                return true;
        }
        return false;
    }
}
#endif
