using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-27 獣使いクルトの動きに付ける、葉・草の波・闇の目・音（docs/CHAPTER1_REWORK.md §37）
//   光の輪・魔法陣・音符は使わない。笛の音は、草が伏せる波と、森の闇にともる獣の目で見せる
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class TamerFx
{
    // 近づく気配に気づく・笛を握りしめる
    public static void Hear(CodeFigureView who) { WildDots.Burst(WildDots.Kind.Leaf, who.PictureCenter + Vector3.up * 0.6f, 5, 0.9f, 0.8f, 0.3f); }
    public static void Grip(CodeFigureView who) { Sound.Play(Sound.EnemyWindup, 0.4f, null, 0.05f); WildDots.Burst(WildDots.Kind.Leaf, who.PictureCenter + Vector3.up * 0.3f, 2, 0.5f, 0.6f, 0.2f); }
    // 笛の短い 1 節・長い一音
    public static void Note(CodeFigureView who, int i) { Sound.PlayFirst(Sound.EnemySkill, Sound.SkillCast, 0.35f + 0.05f * i, null, 0.03f); WildDots.Burst(WildDots.Kind.Leaf, who.FluteTip, 4 + i, 1.1f, 0.7f, 0.1f); }
    public static void Long(CodeFigureView who)
    {
        Sound.PlayFirst(Sound.EnemySkill, Sound.SkillCast, 0.6f, null, 0.03f);   // 力まない：画面は揺らさない
        WildDots.Burst(WildDots.Kind.Leaf, who.FluteTip, 6, 1.2f, 1.2f, 0.15f); WildDots.Burst(WildDots.Kind.Leaf, who.PictureCenter, 8, 1.4f, 1.4f, 0.6f);
    }
    // 崩された：笛が外れ、葉が散る
    public static void Choke(CodeFigureView who) { Sound.PlayFirst(Sound.HitCombined, Sound.EnemyHitCrit, 0.8f, null, 0.05f); CameraShake.Shake(0.1f, 0.16f); WildDots.Burst(WildDots.Kind.Leaf, who.FluteTip, 14, 2.2f, 0.9f, 0.2f); }
    // ページから葉がはがれる
    public static void Page(Vector3 at) => WildDots.Burst(WildDots.Kind.Leaf, at, 2, 0.9f, 0.45f, 0.1f);
    // 獣が代わりに受けた
    public static void Shielded(Vector3 at) => WildDots.Burst(WildDots.Kind.Leaf, at, 6, 1.5f, 0.6f, 0.2f);

    // 獣が出て来る闇：spot と同じ側の、画面の端の少し内側（上の HP の帯より下）
    public static Vector3 Edge(Vector3 spot, float side)
    {
        Camera cam = Camera.main; if (cam == null) return spot + Vector3.right * side * 2f;
        float half = cam.orthographicSize * cam.aspect, top = cam.transform.position.y + cam.orthographicSize * 0.62f, low = cam.transform.position.y - cam.orthographicSize * 0.5f;
        return new Vector3(cam.transform.position.x + side * (half - 0.38f), Mathf.Clamp(spot.y + 0.35f, low, top), 0f);
    }
}
