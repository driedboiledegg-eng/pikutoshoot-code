using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ゲームを 60fps で動かす
//
// スマホ（iOS・Android）は、何も指定しないと 30fps になり、動きがカクカクする。
// 起動時に、どのシーンから始めても自動で設定する（シーンに置く必要はない）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class FrameRateSetup
{
    public const int TargetFrameRate = 60;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Apply()
    {
        // vSyncCount が 0 でないと、targetFrameRate が無視される環境がある
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = TargetFrameRate;
    }
}
