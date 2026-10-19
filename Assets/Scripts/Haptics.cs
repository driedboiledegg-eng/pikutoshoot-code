using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 手に伝わる振動（iPhone の Taptic Engine）
//
// 軽い・中くらい・重い の3段階。溜めが満タンになった時・解放した時・解放の一撃が当たった時などに使う。
// 設定画面の「振動：オフ」なら鳴らさない。iPhone 以外（エディタ・Android・Windows）では何もしない。
// iOS 側の処理は Assets/Plugins/iOS/Haptics.mm
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Haptics
{
#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void _PikutoHaptic(int style);
#endif

    public static void Light() => Play(0);
    public static void Medium() => Play(1);
    public static void Heavy() => Play(2);

    static void Play(int style)
    {
        if (!GameSettings.Vibration) return;
#if UNITY_IOS && !UNITY_EDITOR
        _PikutoHaptic(style);
#endif
    }
}
