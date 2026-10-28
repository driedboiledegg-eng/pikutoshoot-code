using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2章：強化・回復・守りのスキル（2026-10-28。値はスキルの Prefab と Chapter2SkillsMenu で決める）
//   1つの仕組みで、次の組み合わせを受け持つ：
//     強化：攻撃（power）・速さ（speed）・受けるダメージ（damageTaken）・はじかれない
//     回復：すぐ回復（instantHealRatio ＋ レベルの回復量）・少しずつ回復（regen）
//     守り：攻撃を1回防ぐ「よけ」（guardCharges）
//   かける相手：自分／周りの味方（敵が使うと周りの敵）／いちばん傷ついた味方
//   使う物：鷹の目・風の加護・樹皮の構え・小さな灯・さえずり・森駆け・癒しの雫・頬袋・若葉の祝福・
//           葉の守り・泡の守り・角の結界・樹の帳
//   Lv3：時間+30%　Lv5：効き目がもう一段強い（倍率の分を1.3倍）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class BlessingSkill : SkillBase
{
    public enum Target { Self, Allies, WoundedAlly }

    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 0.7f;
    protected override MagicCircleTextures.Style? CastCircle => circle;
    protected override Color SkillColor => color;

    [Header("=== かける相手 ===")]
    public Target target = Target.Self;
    [Tooltip("周りの味方にかける時の半径（レベルの rangeMultiplier を掛ける）")]
    public float radius = 3f;
    [Tooltip("敵が使う時、傷ついた仲間を探す距離")]
    public float allySearchRadius = 6f;

    [Header("=== 強化 ===")]
    [Tooltip("続く時間（秒。レベルの durationMultiplier を掛ける）")]
    public float duration = 8f;
    public float power = 1f;
    public float speed = 1f;
    public float damageTaken = 1f;
    public bool knockbackImmune;

    [Header("=== 回復 ===")]
    [Tooltip("すぐ回復する量（最大HPの割合）。レベルの回復量（baseHeal）も足す")]
    public float instantHealRatio;
    [Tooltip("毎秒、最大HPのこの割合を回復する")]
    public float regen;
    [Tooltip("少しずつ回復する合計の上限（最大HPの割合。0で上限なし）")]
    public float regenCap;

    [Header("=== 守り ===")]
    [Tooltip("攻撃を1回防ぐ「よけ」を、この数まで持たせる（0で無し）")]
    public int guardCharges;

    [Header("=== 見た目 ===")]
    public MagicCircleTextures.Style circle = MagicCircleTextures.Style.Rune;
    public Color color = new Color(0.55f, 0.95f, 0.5f, 0.85f);

    public override float PreviewRadius => target == Target.Allies ? LeveledRadius(radius) : 0f;

    // 敵が使う時：回復は、傷ついた仲間がいる時だけ
    protected override bool AIWantsToCast()
    {
        if (instantHealRatio <= 0f && regen <= 0f) return true;
        foreach (Component c in Targets()) if (HPRatio(c) < 0.85f) return true;
        return false;
    }

    protected override void OnActivate()
    {
        SkillLevelData lv = LevelData;
        float d = duration * (lv != null ? lv.durationMultiplier : 1f) * (currentLevel >= 3 ? 1.3f : 1f);
        float boost = currentLevel >= 5 ? 1.3f : 1f;
        float Up(float m) => m == 1f ? 1f : 1f + (m - 1f) * boost;
        float flatHeal = lv != null ? CalculateHeal(lv) : 0f;

        Vector3 from = CasterPosition;
        MagicCircleFx.Spawn(from, 1.6f, SkillFx.A(color, 0.7f), circle, 0.8f, unfold: 0.25f);
        SkillParticles.Burst(from + Vector3.up * 0.3f, color, 24, 3f, 0.6f, 0.14f);

        foreach (Component c in Targets())
        {
            Vector3 p = SkillEffects.PosOf(c);
            SkillStatus s = SkillStatus.Of(c);
            bool hasBuff = power != 1f || speed != 1f || damageTaken != 1f || knockbackImmune || regen > 0f;
            if (hasBuff)
                s.Add(d, speed: Up(speed), power: Up(power), damageTaken: damageTaken == 1f ? 1f : Mathf.Max(0.2f, 1f - (1f - damageTaken) * boost),
                      knockbackImmune: knockbackImmune, regen: regen * boost, regenCap: regenCap);
            float heal = instantHealRatio * MaxHP(c) + (instantHealRatio > 0f || regen > 0f ? flatHeal : 0f);
            if (heal > 0f) SkillEffects.Heal(c, heal);
            for (int i = 0; i < guardCharges; i++) s.AddDodge(guardCharges);

            if (Vector2.Distance(p, from) > 0.3f) SkillFx.Beam(from + Vector3.up * 0.4f, p + Vector3.up * 0.3f, color, 0.3f, 0.25f);
            SkillFx.Burst(p, 0.3f, 1.6f, SkillFx.A(color, 0.7f), 0.45f);
            SkillParticles.Burst(p + Vector3.up * 0.3f, color, 12, 2f, 0.5f, 0.12f);
        }
    }

    // かける相手
    List<Component> Targets()
    {
        List<Component> list = new List<Component>();
        Component self = Self;
        switch (target)
        {
            case Target.Self:
                if (self != null) list.Add(self);
                break;
            case Target.Allies:
                list.AddRange(SkillEffects.AlliesIn(caster, CasterPosition, LeveledRadius(radius)));
                if (self != null && !list.Contains(self)) list.Add(self);
                break;
            case Target.WoundedAlly:
                Component best = self;
                if (IsEnemyCast)
                {
                    float bestRatio = self != null ? HPRatio(self) : 1f;
                    foreach (Component c in SkillEffects.AlliesIn(caster, CasterPosition, allySearchRadius))
                    {
                        float r = HPRatio(c);
                        if (r < bestRatio - 0.001f || best == self) { bestRatio = r; best = c; }
                    }
                }
                if (best != null) list.Add(best);
                break;
        }
        return list;
    }

    Component Self => caster is EnemySkillCaster ec ? (Component)ec.Enemy
                    : caster is PlayerSkillCaster pc ? pc.Player : null;

    static float HPRatio(Component c) =>
        c is EnemyController e ? e.HPRatio : c is PlayerController p ? p.HPRatio : 1f;

    static float MaxHP(Component c) =>
        c is EnemyController e ? e.maxHP : c is PlayerController p ? p.MaxHP : 100f;

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        float boost = level >= 5 ? 1.3f : 1f;
        float Up(float m) => m == 1f ? 1f : 1f + (m - 1f) * boost;
        o.Add(("かける相手", target == Target.Self ? "自分" : target == Target.Allies ? $"周りの味方（半径{radius * Rng(lv):0.#}）" : "いちばん傷ついた味方"));
        if (power != 1f) o.Add(("攻撃", Mul(Up(power))));
        if (speed != 1f) o.Add(("速さ", Mul(Up(speed))));
        if (damageTaken != 1f) o.Add(("受けるダメージ", "-" + Pct(Mathf.Min(0.8f, (1f - damageTaken) * boost))));
        if (knockbackImmune) o.Add(("ほか", "はじかれない"));
        if (instantHealRatio > 0f) o.Add(("すぐ回復", "最大HPの" + Pct(instantHealRatio)));
        if (regen > 0f) o.Add(("持続回復", $"毎秒{Pct(regen * boost)}" + (regenCap > 0f ? $"（合計{Pct(regenCap)}まで）" : "")));
        if (regen > 0f)
        {
            float d = duration * Dur(lv) * (level >= 3 ? 1.3f : 1f);
            float total = regen * boost * d; if (regenCap > 0f) total = Mathf.Min(total, regenCap);
            o.Add(("持続回復の合計", "最大HPの" + Pct(total)));
        }
        if (guardCharges > 0) o.Add(("守り", $"攻撃を{guardCharges}回防ぐ"));
        if (power != 1f || speed != 1f || damageTaken != 1f || regen > 0f) o.Add(("時間", Sec(duration * Dur(lv) * (level >= 3 ? 1.3f : 1f))));
    }

    public override bool Preview(SkillLevelData lv, int level, float maxHP, out Outcome o)
    {
        o = Neutral;
        float boost = level >= 5 ? 1.3f : 1f;
        float Up(float m) => m == 1f ? 1f : 1f + (m - 1f) * boost;
        float d = duration * Dur(lv) * (level >= 3 ? 1.3f : 1f);
        o.power = Up(power); o.speed = Up(speed);
        o.taken = damageTaken == 1f ? 1f : Mathf.Max(0.2f, 1f - (1f - damageTaken) * boost);
        o.duration = d;
        o.guard = guardCharges;
        float flat = lv != null ? lv.baseHeal + maxHP * lv.hpReferenceRate : 0f;
        float instant = instantHealRatio * maxHP + (instantHealRatio > 0f || regen > 0f ? flat : 0f);
        float over = regen * boost * d;
        if (regenCap > 0f) over = Mathf.Min(over, regenCap);
        o.heal = instant + over * maxHP;
        return true;
    }
}
