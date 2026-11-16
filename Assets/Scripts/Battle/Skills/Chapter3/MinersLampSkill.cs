using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 3章：坑夫の灯（坑道の案内人。2026-11-16 作り直し：docs/CHAPTER3_SKILL_REDESIGN.md §6）常時・型B「倒した敵の魂を灯が集めて MP にする」
//   結晶の周りを光の灯が回る。灯の輪の中で敵が倒れると、その魂を灯が吸って MP が戻る。1 秒に戻るのは敵 2 体分まで。
//   Lv：輪の半径 2.0/2.0/2.0/2.4/2.4、1 体で戻る MP 1.5/2/2/2.5/3、Lv3 大きな魂（中ボス・ボス・スキルを持つ敵は MP 8）、
//       Lv5 灯が満ちる（輪の中で 8 体倒すごとに、次に使うスキルの MP が半分）
//   演出：暖かい黄色の灯と、地面のうすい輪 → 青白い魂の火が弧を描いて灯へ → 灯が揺らぎ、結晶へ細い光。魂の火が飛ぶのは 1 秒に 4 つまで
//   敵（坑道の案内人）：手元の灯と、足元の照らされた円（半径 3）。円の中で仲間が倒れると、円の中の仲間が最大 HP の 5% 回復
//   今までの「会心率 +10%」はやめた
public class MinersLampSkill : SkillBase
{
    public override bool IsPassive => true;
    public override SkillChannel Channels => SkillChannel.Heal;

    [Header("=== 坑夫の灯 ===")]
    [Tooltip("1 秒に MP が戻るのは、敵この体数分まで（大きな魂は別）")]
    public int killsPerSecond = 2;
    [Tooltip("Lv3 大きな魂：中ボス・ボス・スキルを持つ敵を倒した時に戻る MP")]
    public float bigSoulMp = 8f;
    [Tooltip("Lv5 灯が満ちる：輪の中でこの体数を倒すごとに、次のスキルの MP がこの倍率")]
    public int fullKills = 8;
    public float fullCostMul = 0.5f;
    [Tooltip("魂の火が飛ぶのは 1 秒にこの数まで（MP は数え続ける）")]
    public int soulsPerSecond = 4;
    [Tooltip("敵（坑道の案内人）：照らす円の半径と、仲間が倒れた時の回復（最大 HP の割合）")]
    public float enemyRadius = 3f;
    public float enemyHealRatio = 0.05f;
    public Color color = new Color(1f, 0.85f, 0.4f, 0.9f);

    static readonly float[] Radius = { 2.0f, 2.0f, 2.0f, 2.4f, 2.4f };
    static readonly float[] MpPerKill = { 1.5f, 2f, 2f, 2.5f, 3f };
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;
    static readonly Color SoulColor = new Color(0.7f, 0.9f, 1f, 0.95f);

    Component Self => caster is EnemySkillCaster ec ? (Component)ec.Enemy : caster is PlayerSkillCaster pc ? pc.Player : null;
    float RingRadius => IsEnemyCast ? enemyRadius : Radius[I(currentLevel)] * Engrave.RangeMul;

    SpriteRenderer lamp, lampGlow, ring, rune;
    float angle, flare, big;                 // 灯の位置・揺らぎ・大きく燃える残り
    readonly List<float> mpTimes = new List<float>();
    readonly List<float> soulTimes = new List<float>();
    int filled;                              // Lv5：輪の中で倒した数
    bool full;                               // Lv5：灯が満ちている（次のスキルの MP が半分）
    bool hooked;

    protected override void OnActivate() { }

    void Hook()
    {
        if (hooked) return;
        hooked = true;
        EnemyController.AnyDied += OnEnemyDied;
        if (!IsEnemyCast) PlayerSkillCaster.DiscountUsed += OnDiscountUsed;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (hooked)
        {
            EnemyController.AnyDied -= OnEnemyDied;
            if (!IsEnemyCast) { PlayerSkillCaster.DiscountUsed -= OnDiscountUsed; if (full) PlayerSkillCaster.NextCostMul = 1f; }
        }
        foreach (SpriteRenderer sr in new[] { lamp, lampGlow, ring, rune }) if (sr != null) Destroy(sr.gameObject);
    }

    Vector3 LampPos()
    {
        Vector3 c = CasterPosition;
        if (IsEnemyCast) return c + new Vector3(0.32f, 0.55f + 0.03f * Mathf.Sin(Time.time * 3.1f), 0f);
        return c + new Vector3(Mathf.Cos(angle) * 0.6f, 0.5f + Mathf.Sin(angle) * 0.22f, 0f);
    }

    protected override void Update()
    {
        base.Update();
        Component self = Self;
        if (self == null || caster == null) return;
        Hook();
        float r = RingRadius;
        if (lamp == null)
        {
            Vector3 p = CasterPosition;
            lampGlow = SkillFx.Make("LampGlow", SkillFx.Glow, p, 0.5f, SkillFx.A(color, 0.35f), "Effect", 10);
            lamp = SkillFx.Make("Lamp", SkillFx.Glow, p, 0.16f, new Color(1f, 0.95f, 0.75f, 1f), "Effect", 11);
            ring = SkillFx.Make("LampRing", SkillFx.Ring, p, r * 2f, SkillFx.A(color, IsEnemyCast ? 0.3f : 0.14f), "Shadow", 2);
            if (IsEnemyCast)
                rune = SkillFx.Make("LampRune", MagicCircleTextures.Get(MagicCircleTextures.Style.Rune, MagicCircleTextures.Layer.Outer), p, r * 2f, SkillFx.A(color, 0.4f), "Shadow", 3);
        }
        angle += Time.deltaTime * 0.9f;
        flare = Mathf.MoveTowards(flare, 0f, Time.deltaTime * 3f);
        big = Mathf.Max(0f, big - Time.deltaTime);
        Vector3 lp = LampPos();
        float flick = 1f + 0.08f * Mathf.Sin(Time.time * 9f) + 0.05f * Mathf.Sin(Time.time * 14.3f);
        float grow = 1f + 0.6f * flare + (big > 0f ? 0.8f : 0f) + (full ? 0.7f : 0f);
        lamp.transform.position = lp;
        lampGlow.transform.position = lp;
        SkillFx.SetDiameter(lamp, 0.16f * flick * grow);
        SkillFx.SetDiameter(lampGlow, 0.5f * flick * grow);
        lamp.color = full ? Color.white : new Color(1f, 0.95f, 0.75f, 1f);
        lampGlow.color = full ? new Color(1f, 1f, 0.9f, 0.55f) : SkillFx.A(color, 0.35f + 0.25f * flare);
        ring.transform.position = CasterPosition;
        SkillFx.SetDiameter(ring, r * 2f);
        if (rune != null)
        {
            rune.transform.position = CasterPosition;
            rune.transform.Rotate(0f, 0f, 12f * Time.deltaTime);
            SkillFx.SetDiameter(rune, r * 2f);
        }
        if (full && Random.value < Time.deltaTime * 8f)
            SkillParticles.Burst(lp, Color.white, 1, 0.6f, 0.5f, 0.07f, -0.8f);
    }

    static int Recent(List<float> times, float window)
    {
        while (times.Count > 0 && Time.time - times[0] > window) times.RemoveAt(0);
        return times.Count;
    }

    void OnEnemyDied(EnemyController dead)
    {
        if (dead == null || caster == null || Self == null) return;
        Vector3 at = dead.transform.position;
        if (((Vector2)(at - CasterPosition)).sqrMagnitude > RingRadius * RingRadius) return;
        if (IsEnemyCast) { EnemyHeal(dead, at); return; }

        PlayerController p = Self as PlayerController;
        if (p == null) return;
        bool isBig = currentLevel >= 3 && (SkillEffects.IsElite(dead) || HasSkill(dead));
        float mp = 0f;
        if (isBig) mp = bigSoulMp;                                        // 大きな魂は、1 秒の上限に数えない
        else if (Recent(mpTimes, 1f) < killsPerSecond) { mpTimes.Add(Time.time); mp = MpPerKill[I(currentLevel)]; }

        if (currentLevel >= 5 && !full && ++filled >= fullKills)
        {
            filled = 0; full = true;
            PlayerSkillCaster.NextCostMul = fullCostMul;
            SkillFx.Burst(LampPos(), 0.2f, 1.2f, new Color(1f, 1f, 0.9f, 0.8f), 0.35f, SkillFx.Glow, "Effect", 12);
            Sound.PlayFirst("lamp_full", Sound.ChargeFull, 0.6f);
        }
        if (mp <= 0f) return;
        if (isBig || Recent(soulTimes, 1f) < soulsPerSecond)
        {
            soulTimes.Add(Time.time);
            StartCoroutine(Soul(p, at + Vector3.up * 0.3f, mp, isBig));
        }
        else p.RecoverMPInstant(mp);
    }

    static bool HasSkill(EnemyController e)
    {
        EnemySkillController sc = e.GetComponent<EnemySkillController>();
        if (sc == null || sc.skillSlots == null) return false;
        foreach (EnemySkillSlot s in sc.skillSlots) if (s != null && s.skillData != null) return true;
        return false;
    }

    // 魂の火：ふわりと浮き、弧を描いて灯へ吸い込まれる → 灯が揺らぎ、結晶へ細い光
    IEnumerator Soul(PlayerController p, Vector3 from, float mp, bool isBig)
    {
        float size = isBig ? 0.42f : 0.2f;
        SpriteRenderer soul = SkillFx.Make("LampSoul", SkillFx.Glow, from, size, SoulColor, "Effect", 12);
        SpriteRenderer halo = SkillFx.Make("LampSoulHalo", SkillFx.Glow, from, size * 2.2f, SkillFx.A(SoulColor, 0.3f), "Effect", 11);
        // 浮く
        float rise = isBig ? 0.35f : 0.18f, t = 0f;
        while (t < rise)
        {
            t += Time.deltaTime;
            Vector3 q = from + Vector3.up * 0.25f * Mathf.SmoothStep(0f, 1f, t / rise);
            soul.transform.position = halo.transform.position = q;
            yield return null;
        }
        Vector3 start = from + Vector3.up * 0.25f;
        Vector2 side = Vector2.Perpendicular((Vector2)(LampPos() - start)).normalized * (Random.value < 0.5f ? 0.6f : -0.6f);
        float fly = isBig ? 0.85f : 0.4f; t = 0f;
        float nextTrail = 0f;
        while (t < fly && p != null)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / fly), e = k * k;
            Vector3 q = Vector3.Lerp(start, LampPos(), e) + (Vector3)(side * Mathf.Sin(k * Mathf.PI));
            soul.transform.position = halo.transform.position = q;
            SkillFx.SetDiameter(soul, size * (1f - 0.5f * e));
            if (t >= nextTrail) { nextTrail = t + 0.04f; SkillFx.Burst(q, size * 0.7f, 0.02f, SkillFx.A(SoulColor, 0.5f), 0.25f, SkillFx.Glow, "Effect", 10); }
            yield return null;
        }
        Destroy(soul.gameObject); Destroy(halo.gameObject);
        if (p == null) yield break;
        // 灯が「ぽっ」と揺らぐ → MP：灯から結晶へ細い光、魂の火が一瞬明るく
        Vector3 lp = LampPos();
        flare = 1f;
        if (isBig)
        {
            big = 0.9f;
            SkillFx.Burst(lp, 0.2f, 1.3f, SkillFx.A(color, 0.8f), 0.4f, SkillFx.Glow, "Effect", 12);
            SkillParticles.Burst(lp, color, 14, 1.8f, 0.6f, 0.1f, -1f);
        }
        else SkillFx.Burst(lp, 0.1f, 0.5f, SkillFx.A(color, 0.7f), 0.2f, SkillFx.Glow, "Effect", 12);
        Sound.PlayFirst("lamp_soul", Sound.Pickup, isBig ? 0.5f : 0.25f, null, 0.08f);
        SkillFx.Beam(lp, CasterPosition + Vector3.up * 0.45f, SkillFx.A(isBig ? Color.white : color, 0.8f), 0.18f, isBig ? 0.09f : 0.04f);
        p.RecoverMPInstant(mp);
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        if (crystal != null) crystal.FlashCrystal(isBig ? 0.5f : 0.2f);
    }

    // Lv5：灯の火が結晶へ流れ込む
    void OnDiscountUsed()
    {
        if (!full) return;
        full = false;
        Vector3 lp = LampPos(), c = CasterPosition + Vector3.up * 0.45f;
        SkillFx.Beam(lp, c, new Color(1f, 1f, 0.9f, 0.95f), 0.3f, 0.12f);
        SkillFx.Burst(c, 0.2f, 1.1f, new Color(1f, 1f, 0.85f, 0.7f), 0.3f, SkillFx.Glow, "Effect", 12);
        SkillParticles.Burst(c, Color.white, 12, 2f, 0.4f, 0.09f, 0f);
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        if (crystal != null) { crystal.FlashCrystal(0.6f); crystal.Swell(0.5f); }
    }

    // 敵（坑道の案内人）：円の中で仲間が倒れると、円の中の仲間が最大 HP の 5% 回復（光の筋）
    void EnemyHeal(EnemyController dead, Vector3 at)
    {
        EnemyController me = Self as EnemyController;
        if (me == null || dead == me || me.IsDeadNow) return;
        Vector3 lp = LampPos();
        flare = 1f;
        SkillFx.Beam(at + Vector3.up * 0.3f, lp, SkillFx.A(SoulColor, 0.8f), 0.25f, 0.05f);
        SkillFx.Burst(lp, 0.15f, 0.8f, SkillFx.A(color, 0.8f), 0.3f, SkillFx.Glow, "Effect", 12);
        Sound.PlayFirst("lamp_soul", Sound.EnemySkill, 0.35f, null, 0.2f);
        foreach (Component a in SkillEffects.AlliesIn(caster, CasterPosition, enemyRadius))
        {
            EnemyController e = a as EnemyController;
            if (e == null || e == dead || e.IsDeadNow) continue;
            SkillEffects.Heal(caster, e, e.maxHP * enemyHealRatio);
            Vector3 q = e.transform.position + Vector3.up * 0.4f;
            SkillFx.Beam(lp, q, SkillFx.A(color, 0.7f), 0.3f, 0.04f);
            SkillParticles.Burst(q, color, 5, 1f, 0.5f, 0.08f, -0.8f);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        o.Add(("灯の輪", $"半径 {Radius[i]:0.#}"));
        o.Add(("輪の中で敵が倒れると", $"MP +{MpPerKill[i]:0.#}（1秒に {killsPerSecond} 体分まで）"));
        if (level >= 3) o.Add(("大きな魂", $"中ボス・ボス・スキルを持つ敵は MP +{bigSoulMp:0.#}"));
        if (level >= 5) o.Add(("灯が満ちる", $"輪の中で {fullKills} 体倒すごとに、次に使うスキルの MP が半分"));
    }
}
