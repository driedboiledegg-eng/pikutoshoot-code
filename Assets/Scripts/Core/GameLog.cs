using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ログの重さ対策（2026-10-26）
//   ・Debug.Log は文字列を作り、呼び出し元をたどって記録するので重い。実機では毎回の攻撃・命中で何十回も出ていた
//   ・開発用でないビルド（実機の通常のビルド）では、ふつうのログを止める（警告・エラーは残す）
//   ・GameLog.Verbose は、攻撃・命中・状態の切り替えなど毎回出るログ用。
//     Player Settings の Scripting Define Symbols に PIKUTO_VERBOSE を入れた時だけ、呼び出しごとコードに残る
//     （入れていなければ、文字列を作る処理ごと消える）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class GameLog
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Setup()
    {
        if (!Debug.isDebugBuild) Debug.unityLogger.filterLogType = LogType.Warning;
    }

    [System.Diagnostics.Conditional("PIKUTO_VERBOSE")]
    public static void Verbose(object message) => Debug.Log(message);
}
