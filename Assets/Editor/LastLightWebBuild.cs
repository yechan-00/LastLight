#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Batch Web (WebGL) build for Last Light. Does not alter gameplay.
/// -executeMethod LastLightWebBuild.BuildFromBatch
/// </summary>
public static class LastLightWebBuild
{
    const string OutputDir = "Builds/Web";
    const string StatusPath = "Assets/Editor/LastLightWebBuildStatus.txt";

    [MenuItem("LastLight/Build/Web (Release)")]
    public static void BuildFromMenu()
    {
        string msg = BuildInternal();
        EditorUtility.DisplayDialog("LastLight Web Build", msg, "OK");
    }

    public static void BuildFromBatch()
    {
        string msg = BuildInternal();
        File.WriteAllText(StatusPath, msg + "\n");
        bool ok = msg.StartsWith("OK", StringComparison.Ordinal);
        Debug.Log(msg);
        EditorApplication.Exit(ok ? 0 : 1);
    }

    static string BuildInternal()
    {
        StringBuilder sb = new StringBuilder();
        DateTime start = DateTime.Now;
        sb.AppendLine("startUtc=" + DateTime.UtcNow.ToString("o"));

        // Ensure GameScene is in build settings and enabled.
        EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
        bool hasGame = false;
        for (int i = 0; i < scenes.Length; i++)
        {
            if (scenes[i].path == "Assets/Scenes/GameScene.unity")
            {
                scenes[i].enabled = true;
                hasGame = true;
            }
        }

        if (!hasGame)
        {
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(scenes);
            list.Add(new EditorBuildSettingsScene("Assets/Scenes/GameScene.unity", true));
            EditorBuildSettings.scenes = list.ToArray();
        }
        else
        {
            EditorBuildSettings.scenes = scenes;
        }

        string absOut = Path.GetFullPath(OutputDir);
        Directory.CreateDirectory(absOut);

        // Switch to WebGL if needed.
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
        {
            bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(
                BuildTargetGroup.WebGL, BuildTarget.WebGL);
            if (!switched && EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            {
                return "FAIL: could not switch active build target to WebGL";
            }
        }

        // Apply publishing-friendly settings (also mirrored in ProjectSettings.asset).
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;

        BuildPlayerOptions opts = new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/GameScene.unity" },
            locationPathName = absOut,
            target = BuildTarget.WebGL,
            options = BuildOptions.None // Release: no Development Build
        };

        BuildReport report = BuildPipeline.BuildPlayer(opts);
        BuildSummary summary = report.summary;
        DateTime end = DateTime.Now;

        sb.AppendLine("endUtc=" + DateTime.UtcNow.ToString("o"));
        sb.AppendLine("durationSec=" + (end - start).TotalSeconds.ToString("F1"));
        sb.AppendLine("result=" + summary.result);
        sb.AppendLine("totalErrors=" + summary.totalErrors);
        sb.AppendLine("totalWarnings=" + summary.totalWarnings);
        sb.AppendLine("totalSizeBytes=" + summary.totalSize);
        sb.AppendLine("outputPath=" + absOut);
        sb.AppendLine("platform=" + summary.platform);
        sb.AppendLine("compression=" + PlayerSettings.WebGL.compressionFormat);
        sb.AppendLine("decompressionFallback=" + PlayerSettings.WebGL.decompressionFallback);
        sb.AppendLine("productName=" + PlayerSettings.productName);
        sb.AppendLine("indexExists=" + File.Exists(Path.Combine(absOut, "index.html")));

        if (summary.result == BuildResult.Succeeded)
            return "OK\n" + sb;
        return "FAIL\n" + sb;
    }
}
#endif
