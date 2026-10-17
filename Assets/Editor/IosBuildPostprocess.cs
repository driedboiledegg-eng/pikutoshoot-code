using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;
#if UNITY_IOS
using UnityEditor.iOS.Xcode;
#endif

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ iOS ビルドの書き出し後に、Xcode プロジェクトを新しい macOS・iOS 向けに直す
//
// ① IL2CPP の準備スクリプト（FixIl2CppScript）
// Unity 2023.2 が書き出すスクリプトは
//   ln -sF "$PROJECT_DIR/Il2CppOutputProject" ".../buildstate"
// で buildstate フォルダの中にリンクを作るつもりだが、新しい macOS の ln -F は
// 「フォルダを消してリンクに置き換える」ので、buildstate 自体が Libraries へのリンクになり、
// il2cpp が見つからずにビルドが失敗する（Command PhaseScriptExecution failed）。
// リンク先の名前まで書いた形（ln -sfn ".../buildstate/Il2CppOutputProject"）に置き換える。
// 前回の失敗で buildstate がリンクのまま残っていても動くよう、先に消す一行も足す。
//
// ② Info.plist にシーンの設定を足す（AddSceneManifest）
// iOS 27 は、シーン（UIScene）の仕組みを使わないアプリを起動直後に止める。
// シーンを受け持つ側は Assets/Plugins/iOS/UnitySceneSupport.mm。
// Unity をシーン対応の版に上げたら、②と UnitySceneSupport.mm は消す。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class IosBuildPostprocess
{
    const string BuildState = "\\\"$CONFIGURATION_TEMP_DIR/artifacts/arm64/buildstate\\\"";

    [PostProcessBuild]
    static void OnPostprocessBuild(BuildTarget target, string pathToBuiltProject)
    {
        if (target != BuildTarget.iOS) return;

        FixIl2CppScript(pathToBuiltProject);
        AddSceneManifest(pathToBuiltProject);
    }

    static void FixIl2CppScript(string pathToBuiltProject)
    {
        string pbxPath = Path.Combine(pathToBuiltProject, "Unity-iPhone.xcodeproj", "project.pbxproj");
        if (!File.Exists(pbxPath)) return;

        string text = File.ReadAllText(pbxPath);
        string fixedText = FixLinks(text);
        if (fixedText == text)
        {
            if (!text.Contains("ln -sfn"))
                Debug.LogWarning("iOS：IL2CPP の準備スクリプトが見つからず、直せませんでした（Unity の版が変わった可能性）");
            return;
        }
        File.WriteAllText(pbxPath, fixedText);
        Debug.Log("iOS：Xcode プロジェクトの IL2CPP の準備スクリプトを、新しい macOS 向けに直しました");
    }

    static void AddSceneManifest(string pathToBuiltProject)
    {
#if UNITY_IOS
        string plistPath = Path.Combine(pathToBuiltProject, "Info.plist");
        if (!File.Exists(plistPath)) return;

        PlistDocument plist = new PlistDocument();
        plist.ReadFromFile(plistPath);
        PlistElementDict root = plist.root;
        if (root["UIApplicationSceneManifest"] != null) return;

        PlistElementDict manifest = root.CreateDict("UIApplicationSceneManifest");
        manifest.SetBoolean("UIApplicationSupportsMultipleScenes", false);
        PlistElementArray roles = manifest.CreateDict("UISceneConfigurations")
            .CreateArray("UIWindowSceneSessionRoleApplication");
        PlistElementDict config = roles.AddDict();
        config.SetString("UISceneConfigurationName", "Default Configuration");
        config.SetString("UISceneDelegateClassName", "UnitySceneDelegate");

        plist.WriteToFile(plistPath);
        Debug.Log("iOS：Info.plist にシーンの設定を足しました（iOS 27 で起動直後に落ちないように）");
#endif
    }

    static string FixLinks(string text)
    {
        string mkdir = "mkdir -p \\\"$CONFIGURATION_TEMP_DIR/artifacts/arm64/buildstate/\\\"";
        string oldIl2Cpp = "ln -sF \\\"$PROJECT_DIR/Il2CppOutputProject\\\" " + BuildState;
        string oldLibraries = "ln -sF \\\"$PROJECT_DIR/Libraries\\\" " + BuildState;
        if (!text.Contains(oldIl2Cpp) || !text.Contains(oldLibraries)) return text;

        string buildStateDir = "\\\"$CONFIGURATION_TEMP_DIR/artifacts/arm64/buildstate";
        return text
            .Replace(mkdir, "if [ -L " + BuildState + " ]; then rm " + BuildState + "; fi\\n" + mkdir)
            .Replace(oldIl2Cpp, "ln -sfn \\\"$PROJECT_DIR/Il2CppOutputProject\\\" " + buildStateDir + "/Il2CppOutputProject\\\"")
            .Replace(oldLibraries, "ln -sfn \\\"$PROJECT_DIR/Libraries\\\" " + buildStateDir + "/Libraries\\\"");
    }
}
