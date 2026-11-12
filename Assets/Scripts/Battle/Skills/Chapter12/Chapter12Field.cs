using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 12章（空島）の仕組み（2026-11-02）：ラスボス「勇者の子孫＋精霊」の2形態
//   第1形態：精霊（partner）が子孫に守りの膜を張る（受けるダメージ×0.05）。精霊に当てると膜が割れ、rearm 秒後に張り直す
//   第2形態：精霊のHPが0になるか子孫のHPが半分を切ると、精霊が光になって剣に変わる。子孫の近接の武器が封印の精霊剣になり、封印の一閃を使い始める
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Chapter12Field
{
    public static bool Phase2 { get; private set; }
    public static void EnterPhase2()
    {
        Phase2 = true;   // 呼ぶ側（GuardianMembrane.ToPhase2）が1回の戦いで1回だけ呼ぶ
        Sound.StartPhase2Bgm();   // 第2形態の曲（bgm_boss_ch12_s3_p2「継がれし剣」）へ2秒で切り替える
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() => Phase2 = false;
}
