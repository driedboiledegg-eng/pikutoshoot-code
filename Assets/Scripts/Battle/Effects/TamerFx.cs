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
    // HP 2/3：のけぞって面にひびが入る・片手で獣を止める・一歩前へ出る
    public static void Hurt(CodeFigureView who) { Sound.PlayFirst(Sound.HitCombined, Sound.EnemyHitCrit, 0.75f, null, 0.05f); CameraShake.Shake(0.1f, 0.18f); Haptics.Medium(); WildDots.Burst(WildDots.Kind.Leaf, who.PictureCenter + Vector3.up * 0.7f, 10, 1.7f, 0.9f, 0.25f); Chips(who.CrackAt, 4, 1.1f); }
    public static void Halt(CodeFigureView who) { Sound.Play(Sound.EnemyWindup, 0.35f, null, 0.05f); }
    public static void Step(CodeFigureView who) { Sound.Play(Sound.MeleeSwing, 0.4f, null, 0.05f, 0.03f); WildDots.Kick(who.Feet, Vector2.up * 0.4f, 8, 1.2f, 0.9f); WildDots.Burst(WildDots.Kind.Leaf, who.Feet + Vector3.up * 0.1f, 5, 1f, 0.8f, 0.4f); }
    // 半魔の目覚め：糸が 1 本切れる・面が割れて角が伸びる・紫の息（割れ目と角の先だけ）
    static readonly Color Violet = new Color(0.60f, 0.38f, 0.84f, 1f);
    public static void Thread(CodeFigureView who, int k)
    {
        Sound.PlayFirst(Sound.HitCombined, Sound.EnemyHitCrit, 0.4f + 0.12f * k, null, 0.05f); CameraShake.Shake(0.05f + 0.03f * k, 0.13f); Haptics.Light();
        Vector3 at = who.SeamAt(k); EmberDots.Burst(at, 7, 1.1f); WildDots.Burst(WildDots.Kind.Straw, at, 3, 1.1f, 0.6f, 0.08f); Haze(who, 1 + k);
    }
    public static void Break(CodeFigureView who)
    {
        Sound.Play(Sound.GateSlam, 0.7f, null, 0.08f, 0f); Sound.Play(Sound.EnemySkill, 0.7f, null, 0.05f, 0.04f); CameraShake.Shake(0.18f, 0.35f); Haptics.Medium();
        Chips(who.CrackAt, 14, 2.2f); WildDots.Burst(WildDots.Kind.Leaf, who.PictureCenter + Vector3.up * 0.4f, 20, 2.4f, 1.2f, 0.4f); WildDots.Wave(who.Feet + Vector3.up * 0.04f, 40, 1.8f); Haze(who, 6);
        GrassWaveFx g = GrassWaveFx.Spawn(who.Feet, 4.2f); g.Beat(2.2f, 3.6f);
    }
    public static void Haze(CodeFigureView who, int n) { Vector2 back = new Vector2(-0.35f * who.FacingX, 0.8f); WildDots.Breath(who.CrackAt, back, n, Violet); if (n > 2) WildDots.Breath(who.HornAt, new Vector2(0f, 0.6f), 2, Violet); }
    static void Chips(Vector3 at, int n, float speed) => WildDots.Kick(at, Vector2.up * 0.3f, n, speed, 1f);
    // 倒れる：息を入れても音は出ず、葉が 1 枚ゆれるだけ・笛が落ちる・座りこむ
    public static void Silent(CodeFigureView who) => WildDots.Burst(WildDots.Kind.Leaf, who.FluteTip, 1, 0.35f, 1.6f, 0.02f);
    public static void Sit(CodeFigureView who) { Sound.Play(Sound.GateSlam, 0.3f, null, 0.08f, 0f); WildDots.Kick(who.Feet, Vector2.up * 0.3f, 10, 1.1f, 1.2f); WildDots.Burst(WildDots.Kind.Leaf, who.Feet + Vector3.up * 0.4f, 9, 1f, 1.3f, 0.5f); }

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
