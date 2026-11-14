using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 朝露の祈り（2026-10-29 作り替え。樹の巫女）
//   自分を中心に魔法陣を広げ、しばらく結界を張る（その場に残る。使い手が動いても付いていかない）
//   ・結界の中の相手はすくむ（敵：足が止まる。プレイヤー：武器の攻撃がとても遅くなる）
//   ・結界の中の味方（自分も）は、受けるダメージが減り（防御が上がる）、初めて入った時に最大HPの50%のシールドが付く
//   Lv3：時間+30%　Lv5：シールドと守りが1.3倍
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class DewSanctuarySkill : SkillBase
{
    protected override bool StunCancelsWindup => true;   // ★ 2026-11-14 2章 §0：予告の間にすくんだら取りやめ
    public override SkillChannel Channels => SkillChannel.Status | SkillChannel.Buff;   // ★ 2026-11-13 紋の経路

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Holy;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 0.9f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Holy;
    protected override Color SkillColor => color;
    public override bool PlayerUsesRange => true;
    public override bool PlayerUsesDuration => true;
    public override float PreviewRadius => LeveledRadius(radius);

    [Header("=== 結界 ===")]
    [Tooltip("結界の半径（レベルの rangeMultiplier を掛ける）")]
    public float radius = 3.2f;
    [Tooltip("続く時間（秒。レベルの durationMultiplier を掛ける）")]
    public float duration = 5f;
    [Tooltip("結界の中の味方が受けるダメージの倍率（0.7＝−30%）")]
    public float damageTaken = 0.7f;
    [Tooltip("初めて結界に入った味方に付くシールド（最大HPの割合）")]
    public float shieldRatio = 0.5f;
    [Tooltip("敵が使う時：相手がこの距離（結界の半径に足す）まで来たら使う")]
    public float enemyCastMargin = 1.5f;
    public Color color = new Color(0.55f, 0.9f, 1f, 0.85f);

    float Boost(int level) => level >= 5 ? 1.3f : 1f;
    float Length(SkillLevelData lv, int level) => duration * Dur(lv) * (level >= 3 ? 1.3f : 1f);

    protected override bool AIWantsToCast()
    {
        if (!CasterAlive) return false;
        return NearestOpponent(LeveledRadius(radius) + enemyCastMargin) != null || caster.HPRatio < 0.6f;
    }

    protected override void OnActivate()
    {
        SkillLevelData lv = LevelData;
        float r = LeveledRadius(radius);
        float d = Length(lv, currentLevel);
        StartCoroutine(Run(CasterPosition, r, d, Boost(currentLevel)));
    }

    System.Collections.IEnumerator Run(Vector3 center, float r, float d, float boost)
    {
        MagicCircleFx circleFx = MagicCircleFx.Spawn(center, r * 2f, SkillFx.A(color, 0.75f), MagicCircleTextures.Style.Holy, d, null, "Shadow", 2, 0.35f);
        SkillFx.Burst(center, 0.5f, r * 2f, color, 0.6f);
        SkillParticles.Burst(center + Vector3.up * 0.3f, color, 40, 4f, 0.8f, 0.14f);

        float taken = Mathf.Max(0.2f, 1f - (1f - damageTaken) * boost);
        HashSet<Component> shielded = new HashSet<Component>();
        float end = Time.time + d, fx = 0f;
        while (Time.time < end)
        {
            // 相手：すくむ
            foreach (Component t in SkillEffects.OpponentsIn(caster, center, r))
                SkillEffects.Stun(caster, t, 0.35f);

            // 味方（自分も）：守りが上がる。初めて入った時にシールド
            List<Component> allies = new List<Component>(SkillEffects.AlliesIn(caster, center, r));
            Component self = Self;
            if (self != null && CasterAlive && !allies.Contains(self) && Vector2.Distance(SkillEffects.PosOf(self), center) <= r) allies.Add(self);
            foreach (Component a in allies)
            {
                if (a == null) continue;
                SkillStatus s = SkillStatus.Of(a);
                s.Add(0.35f, damageTaken: taken);
                if (shielded.Add(a))
                {
                    s.AddShield(MaxHP(a) * shieldRatio * boost * Engrave.ShieldMul, Mathf.Max(0.5f, end - Time.time) + 3f);   // ★ 2026-11-13 紋「厚み」
                    SkillFx.Burst(SkillEffects.PosOf(a), 0.3f, 1.6f, SkillFx.A(color, 0.7f), 0.4f);
                }
            }

            if ((fx -= 0.25f) <= 0f)
            {
                fx = 1f;
                SkillFx.Burst(center, 0.3f, r * 2f, SkillFx.A(color, 0.3f), 0.4f);
            }
            yield return new WaitForSeconds(0.25f);
        }
        if (circleFx != null) circleFx.Close();
    }

    Component Self => caster is EnemySkillCaster ec ? (Component)ec.Enemy
                    : caster is PlayerSkillCaster pc ? pc.Player : null;

    static float MaxHP(Component c) =>
        c is EnemyController e ? e.maxHP : c is PlayerController p ? p.MaxHP : 100f;

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        float boost = Boost(level);
        o.Add(("結界", $"自分の周り 半径{radius * Rng(lv):0.#}（その場に残る）"));
        o.Add(("時間", Sec(Length(lv, level))));
        o.Add(("中の相手", "すくむ（敵は足が止まる）"));
        o.Add(("中の味方", "受けるダメージ -" + Pct(Mathf.Min(0.8f, (1f - damageTaken) * boost))));
        o.Add(("シールド", $"初めて入った時、最大HPの{Pct(shieldRatio * boost)}"));
    }

    public override bool Preview(SkillLevelData lv, int level, float maxHP, out Outcome o)
    {
        o = Neutral;
        float boost = Boost(level);
        o.taken = Mathf.Max(0.2f, 1f - (1f - damageTaken) * boost);
        o.duration = Length(lv, level);
        return true;
    }
}
