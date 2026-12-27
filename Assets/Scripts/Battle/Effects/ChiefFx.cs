using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-27 村長ガレスとルチアの動きに付ける、土・火の粉・音（docs/CHAPTER1_REWORK.md §36）
//   光の輪・ぼんやりした光・白い点滅は使わない。敵と同じ細かさのドットだけ
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class ChiefFx
{
    // 登場：指が石畳をつかむ → 剣を引きずる → 天へ掲げる
    public static void Grip(CodeFigureView who)
    {
        Sound.Play(Sound.EnemyWindup, 0.45f, null, 0.05f);
        WildDots.Kick(who.Feet + new Vector3(0.8f * who.FacingX, 0.1f, 0f), Vector2.up * 0.4f, 8, 1.2f, 0.8f);
    }
    public static void Scrape(CodeFigureView who) => WildDots.Kick(who.Feet + new Vector3(Random.Range(0.9f, 1.3f) * who.FacingX, 0.04f, 0f), new Vector2(-0.4f * who.FacingX, 0.4f), 3, 1.1f, 0.5f);
    public static void Hoist(CodeFigureView who)
    {
        Sound.Play(Sound.MeleeSwing, 0.9f, null, 0.05f, 0.02f); Sound.Play(Sound.GateSlam, 0.6f, null, 0.05f, 0f);
        CameraShake.Shake(0.16f, 0.24f); Haptics.Medium();
        WildDots.Wave(who.Feet + Vector3.up * 0.04f, 52, 2.3f); WildDots.Kick(who.Feet, Vector2.up * 0.8f, 18, 2.2f, 1.2f);
    }
    // ルチア：翅が開く・灯が剣に届く
    public static void Open(CodeFigureView who) { Sound.PlayFirst(Sound.SkillCast, Sound.EnemySkill, 0.7f, null, 0.05f); CameraShake.Shake(0.05f, 0.12f); Haptics.Light(); }
    public static void Lit(CodeFigureView who)
    {
        Sound.Play(Sound.Release, 0.7f, null, 0.05f, 0.02f); CameraShake.Shake(0.09f, 0.18f); Haptics.Medium();
        Sparks(who.SwordTip, 14, 2f);
    }
    // 踏み出す瞬間・走っている間・止められた時
    public static void Dash(CodeFigureView who, bool iai)
    {
        Sound.Play(Sound.MeleeSwing, iai ? 0.8f : 0.5f, null, 0.05f, 0.03f);
        WildDots.Kick(who.Feet, Vector2.up * 0.5f, iai ? 20 : 10, iai ? 2.4f : 1.7f, 1f);
        if (iai) { WildDots.Wave(who.Feet, 34, 1.4f); CameraShake.Shake(0.08f, 0.14f); }
    }
    public static void Drag(CodeFigureView who, bool iai) => WildDots.Kick(who.Feet + new Vector3(Random.Range(-0.5f, 0.5f), 0.03f, 0f), Vector2.up * 0.4f, iai ? 3 : 1, 1.1f, 0.7f);
    public static void Choke(CodeFigureView who)
    {
        Sound.PlayFirst(Sound.HitCombined, Sound.EnemyHitCrit, 0.8f, null, 0.05f); CameraShake.Shake(0.1f, 0.16f);
        WildDots.Kick(who.Feet + Vector3.up * 1.2f, Vector2.up * 0.3f, 16, 2.2f, 1.1f);
    }
    // 号令を放つ：掲げた剣先から火の粉が散り、足元の石畳へ伝わる
    public static void Call(CodeFigureView who)
    {
        Sound.Play(Sound.GateSlam, 0.75f, null, 0.1f, 0f); CameraShake.Shake(0.15f, 0.26f); Haptics.Medium();
        Sparks(who.SwordTip, 22, 2.8f); WildDots.Wave(who.Feet + Vector3.up * 0.04f, 60, 2.6f);
    }
    // 傷み・倒れる所：よろめく・上着がずり落ちる・剣を突き立てる・立ち上がる・崩れ落ちる・ルチアの火が消える
    public static void Hurt(CodeFigureView who, bool strong)
    {
        Sound.PlayFirst(Sound.HitCombined, Sound.EnemyHitCrit, strong ? 1f : 0.8f, null, 0.05f); CameraShake.Shake(strong ? 0.18f : 0.12f, strong ? 0.28f : 0.2f); Haptics.Medium();
        WildDots.Kick(who.Feet, Vector2.up * 0.6f, strong ? 18 : 10, 1.9f, 1.1f);
    }
    public static void Slip(CodeFigureView who) => Sound.Play(Sound.EnemyWindup, 0.4f, null, 0.08f);
    public static void Plant(CodeFigureView who)
    {
        Sound.Play(Sound.GateSlam, 0.65f, null, 0.08f, 0f); CameraShake.Shake(0.12f, 0.18f); Haptics.Medium();
        Vector3 at = who.PlantedSword; at.y = who.Feet.y + 0.03f; WildDots.Kick(at, Vector2.up * 0.6f, 12, 1.7f, 0.9f); WildDots.Wave(at, 24, 1.1f);
    }
    public static void Rise(CodeFigureView who, bool strong) { Sound.Play(Sound.MeleeSwing, 0.6f, null, 0.05f, 0.03f); WildDots.Wave(who.Feet + Vector3.up * 0.04f, strong ? 34 : 18, strong ? 1.6f : 1.1f); }
    public static void Slump(CodeFigureView who) { Sound.Play(Sound.GateSlam, 0.4f, null, 0.08f, 0f); CameraShake.Shake(0.08f, 0.2f); WildDots.Wave(who.Feet + Vector3.up * 0.04f, 40, 1.5f); WildDots.Kick(who.Feet, Vector2.up * 0.4f, 14, 1.4f, 1.1f); }
    public static void GoOut(CodeFigureView who) { Sound.Play(Sound.Release, 0.35f, null, 0.05f, 0.05f); EmberDots.Burst(who.Muzzle, 12, 0.9f); }
    static void Sparks(Vector3 at, int n, float speed) => EmberDots.Burst(at, n, speed);
}
