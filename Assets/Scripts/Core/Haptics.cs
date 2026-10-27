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
    [DllImport("__Internal")] static extern void _PikutoHapticHoldStart(float intensity, float sharpness);
    [DllImport("__Internal")] static extern void _PikutoHapticHoldStop();
    [DllImport("__Internal")] static extern void _PikutoHapticBurst(float duration);
#endif

    public static bool IsHolding => holding;

    // ★ 2026-10-25：いちばん強い振動を短く（震え続けている時に放った時など）。iPhone 8 より前は「重い」1回
    public static void Burst(float duration = 0.35f)
    {
        if (!GameSettings.Vibration) return;
#if UNITY_IOS && !UNITY_EDITOR
        _PikutoHapticBurst(duration);
#endif
    }

    // ★ 2026-10-25：震え続ける（全部の武器の溜めが満タンの間）。何度呼んでもよい（変わった時だけ始める・止める）
    static bool holding;
    public static void SetHold(bool on)
    {
        if (on && !GameSettings.Vibration) on = false;
        if (on == holding) return;
        holding = on;
#if UNITY_IOS && !UNITY_EDITOR
        if (on) _PikutoHapticHoldStart(0.55f, 0.35f);
        else _PikutoHapticHoldStop();
#endif
    }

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
