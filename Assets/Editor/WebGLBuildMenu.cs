using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-11-05 WebGL のビルド（itch.io に置く成果物URL用）
//   メニュー Tools → WebGL をビルド（itch.io 用の zip まで）
//   ・Player の設定を入れる：縦 540×960、Gzip ＋ 展開の代替（itch.io で確実に動く）、データのキャッシュ
//   ・PIKUTO_RELEASE を WebGL にだけ付ける（DebugPanel が出なくなる。スマホのビルドは今まで通り）
//   ・Build Settings に入っているシーンを Build/WebGL に出し、中身を Build/WebGL.zip にまとめる
//   ・itch.io：Create new project → Kind: HTML → zip を上げて「This file will be played in the browser」
//     → Viewport 540×960・Mobile friendly → Visibility: Restricted（パスワード）
//   Build/ は .gitignore で無視される
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class WebGLBuildMenu
{
    const string OutDir = "Build/WebGL";
    const string ZipPath = "Build/WebGL.zip";
    const string ReleaseDefine = "PIKUTO_RELEASE";

    [MenuItem("Tools/WebGL をビルド（itch.io 用の zip まで）")]
    public static void Build()
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
        {
            EditorUtility.DisplayDialog("WebGL", "WebGL Build Support が入っていません。Unity Hub（または installer）で WebGL モジュールを入れてください。", "OK");
            return;
        }

        ApplySettings();

        string[] scenes = System.Array.ConvertAll(
            System.Array.FindAll(EditorBuildSettings.scenes, s => s.enabled), s => s.path);
        if (scenes.Length == 0)
        {
            EditorUtility.DisplayDialog("WebGL", "Build Settings にシーンが入っていません。", "OK");
            return;
        }

        if (Directory.Exists(OutDir)) Directory.Delete(OutDir, true);
        Directory.CreateDirectory(OutDir);

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = OutDir,
            target = BuildTarget.WebGL,
            options = BuildOptions.None,
        };
        var report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            Debug.LogError($"WebGL のビルドに失敗：{report.summary.result}（エラー {report.summary.totalErrors} 件）");
            return;
        }

        if (File.Exists(ZipPath)) File.Delete(ZipPath);
        ZipFile.CreateFromDirectory(OutDir, ZipPath, System.IO.Compression.CompressionLevel.Optimal, includeBaseDirectory: false);
        Debug.Log($"WebGL をビルドした：{OutDir}（{report.summary.totalSize / 1024 / 1024} MB）→ {ZipPath}。itch.io に zip を上げる");
        EditorUtility.RevealInFinder(Path.GetFullPath(ZipPath));
    }

    [MenuItem("Tools/WebGL の設定だけ入れる（ビルドしない）")]
    public static void ApplySettings()
    {
        // 画面：縦長（スマホと同じ比率）
        PlayerSettings.defaultWebScreenWidth = 540;
        PlayerSettings.defaultWebScreenHeight = 960;
        PlayerSettings.runInBackground = true;

        // 配布：Gzip ＋ 展開の代替（サーバーの設定に頼らない）。データのキャッシュで2回目から速く
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;

        // デバッグの画面を出さない（WebGL だけ。DebugPanel.Enabled）
        NamedBuildTarget t = NamedBuildTarget.WebGL;
        string defines = PlayerSettings.GetScriptingDefineSymbols(t);
        if (!defines.Split(';').Contains(ReleaseDefine))
            PlayerSettings.SetScriptingDefineSymbols(t, string.IsNullOrEmpty(defines) ? ReleaseDefine : defines + ";" + ReleaseDefine);

        AssetDatabase.SaveAssets();
        Debug.Log("WebGL の設定を入れた：540×960・Gzip＋展開の代替・データのキャッシュ・PIKUTO_RELEASE");
    }

    static bool Contains(this string[] a, string s)
    {
        foreach (string x in a) if (x.Trim() == s) return true;
        return false;
    }
}
