using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 2章：泡の守り（蛙。2026-11-14 作り直し：docs/CHAPTER2_SKILL_REDESIGN.md §1）自動・型B「押し戻す泡」
//   役：守り（薄い）＋押し戻す。発動：1.2 マス以内に敵が 2 体以上。泡（シールド）を張り、割れた時に弾けて半径の中の敵を武器の輪（1.5）まで押し戻す。
//   8 秒たっても割れなければ自分から弾ける。CT は泡が消えてから数える。Lv3 から弾けで小さなダメージ（狼の HP の 2 割）、Lv5 で押された敵が 0.5 秒すくむ（ボス半分）
//   Lv：泡 15/18/18/21/21%、弾けの半径 1.6/1.6/2.0/2.0/2.0、MP 12〜8、CT 14〜11。コスト 5
//   演出：水色の文字の輪と波紋 → 魔法陣から水の粒が昇って結晶を包む泡（表面を虹色の光がすべる）→ ぷるぷる揺れ、殴られると波紋が走って縮む → 残り 1 秒は震える → 弾ける：ふくらむ → ぱんっ → 水しぶきの輪 → 押し戻す → 小さな揺れ
//   敵（蛙）：魔法陣なし。のどをふくらませて震わせる（0.6 秒）→ 自分を包む泡（最大 HP の 25%）。割れると弾け、半径 1.6 にプレイヤーがいれば武器の攻撃が 0.6 秒とても遅くなる
public class BubbleGuardSkill : AutoSkillBase
{
    public override SkillChannel Channels => SkillChannel.Cast | SkillChannel.Buff | SkillChannel.Status | SkillChannel.Auto | (currentLevel >= 3 ? SkillChannel.Damage : SkillChannel.None);
    protected override bool StunCancelsWindup => true;

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Quiet;
    protected override float PlayerChargeTime => 0.3f;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Puff;
    protected override float DefaultEnemyWindup => 0.6f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => color;

    [Header("=== 泡の守り ===")]
    [Tooltip("発動：この距離に敵が triggerCount 体以上")]
    public float triggerRange = 1.2f;
    public int triggerCount = 2;
    [Tooltip("泡が割れなくても弾ける秒数")]
    public float lifetime = 8f;
    [Tooltip("押し戻す先（武器の輪）")]
    public float pushTo = 1.5f;
    [Tooltip("Lv5：押された敵がすくむ秒")]
    public float popStun = 0.5f;
    [Tooltip("敵（蛙）：泡の大きさ（最大HP比）・弾けの半径・プレイヤーの武器が遅くなる秒")]
    public float enemyShield = 0.25f;
    public float enemyPopRadius = 1.6f;
    public float enemyHinder = 0.6f;
    public Color color = new Color(0.5f, 0.85f, 1f, 0.85f);

    static readonly float[] Shield = { 0.15f, 0.18f, 0.18f, 0.21f, 0.21f };
    static readonly float[] Radius = { 1.6f, 1.6f, 2.0f, 2.0f, 2.0f };
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;

    Component Self => caster is EnemySkillCaster ec ? (Component)ec.Enemy : caster is PlayerSkillCaster pc ? pc.Player : null;
    bool active;

    protected override bool CheckCondition()
    {
        if (active) return false;
        if (IsEnemyCast) return true;
        return SkillEffects.OpponentsIn(caster, CasterPosition, AutoNear(triggerRange)).Count >= triggerCount;
    }
    protected override bool AIWantsToCast()
    {
        if (active) return false;
        SkillStatus st = Self != null ? SkillStatus.Find(Self) : null;
        return (st == null || st.Shield <= 0f) && NearestOpponent(3.5f) != null;
    }

    // ─── ため（プレイヤー）：波紋が外へ ───
    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        SkillCastFx.Charge c = base.BeginChargeFx(duration);
        if (!IsEnemyCast) StartCoroutine(Ripples(duration));
        return c;
    }
    IEnumerator Ripples(float d)
    {
        for (int i = 0; i < 3; i++)
        {
            SkillFx.Burst(CasterPosition + Vector3.down * 0.15f, 0.4f, 2.2f, SkillFx.A(color, 0.55f), 0.45f, null, "Shadow", 4);
            yield return new WaitForSeconds(d / 3f);
        }
    }

    protected override void OnActivate()
    {
        Component self = Self;
        if (self == null) return;
        int i = I(currentLevel);
        float ratio = IsEnemyCast ? enemyShield : Shield[i] * Engrave.ShieldMul;   // 紋「厚み」
        float maxHP = self is EnemyController e ? e.maxHP : self is PlayerController p ? p.MaxHP : 100f;
        float radius = IsEnemyCast ? enemyPopRadius : Radius[i] * Engrave.RangeMul;
        SkillLevelData lv = LevelData;
        float dmg = !IsEnemyCast && currentLevel >= 3 && lv != null ? CalculateDamage(lv) : 0f;
        float stun = !IsEnemyCast && currentLevel >= 5 ? popStun : 0f;
        if (!IsEnemyCast) HoldCooldown(lifetime + 0.5f);
        StartCoroutine(Bubble(self, maxHP * ratio, radius, dmg, stun));
    }

    IEnumerator Bubble(Component self, float amount, float radius, float dmg, float stun)
    {
        active = true;
        SkillStatus st = SkillStatus.Of(self);
        st.SetShield(amount, lifetime + 0.5f);
        bool broken = false;
        System.Action onBreak = () => broken = true;
        st.OnShieldBroken += onBreak;

        // 魔法陣から水の粒が昇り、結晶を下から包む泡になる
        Vector3 pos = SkillEffects.PosOf(self) + Vector3.up * 0.3f;
        float size = IsEnemyCast ? 1.3f : 1.5f;
        SpriteRenderer bubble = SkillFx.Make("Bubble", SkillFx.Glow, pos, 0.1f, SkillFx.A(color, 0f), "Effect", 3);
        SpriteRenderer rim = SkillFx.Make("BubbleRim", SkillFx.Ring, pos, 0.1f, SkillFx.A(Color.white, 0f), "Effect", 4);
        SpriteRenderer sheen = SkillFx.Make("BubbleSheen", SkillFx.Glow, pos, 0.3f, SkillFx.A(Color.white, 0f), "Effect", 5);
        for (float t = 0f; t < 0.3f; t += Time.deltaTime)
        {
            float k = t / 0.3f;
            pos = SkillEffects.PosOf(self) + Vector3.up * 0.3f;
            if (Random.value < 0.7f) SkillParticles.Burst(SkillEffects.PosOf(self) + new Vector3(Random.Range(-0.5f, 0.5f), -0.2f, 0f), color, 2, 0.6f, 0.4f, 0.07f, -0.8f);
            float grow = size * Mathf.Lerp(0.3f, 1f, k);
            bubble.transform.position = pos + Vector3.up * (0.3f * (1f - k) - 0.3f * (1f - k));
            SkillFx.SetDiameter(bubble, grow); SkillFx.SetDiameter(rim, grow * 0.95f);
            bubble.color = SkillFx.A(color, 0.22f * k); rim.color = SkillFx.A(Color.Lerp(color, Color.white, 0.5f), 0.7f * k);
            yield return null;
        }

        float t0 = Time.time, lastShield = amount, ripple = 0f;
        while (!broken && Time.time - t0 < lifetime && self != null && CasterAlive)
        {
            float age = Time.time - t0;
            float left = lifetime - age;
            float ratio = Mathf.Clamp01(st.Shield / Mathf.Max(1f, amount));
            if (st.Shield < lastShield - 0.01f) { ripple = 1f; SkillFx.Burst(pos, size * 0.8f, size * 1.4f, SkillFx.A(Color.white, 0.6f), 0.3f, null, "Effect", 5); }
            lastShield = st.Shield;
            ripple = Mathf.MoveTowards(ripple, 0f, Time.deltaTime * 2f);
            pos = SkillEffects.PosOf(self) + Vector3.up * 0.3f;
            // ぷるぷる。殴られると縮んで薄く。残り 1 秒は震える
            float jiggle = 1f + 0.04f * Mathf.Sin(age * 9f) + 0.08f * ripple * Mathf.Sin(age * 40f) + (left < 1f ? 0.03f * Mathf.Sin(age * 60f) : 0f);
            float d = size * Mathf.Lerp(0.7f, 1f, ratio) * jiggle;
            Vector3 wob = left < 1f ? (Vector3)(Random.insideUnitCircle * 0.03f) : Vector3.zero;
            bubble.transform.position = pos + wob; rim.transform.position = pos + wob;
            SkillFx.SetDiameter(bubble, d); SkillFx.SetDiameter(rim, d * 0.95f);
            bubble.color = SkillFx.A(color, Mathf.Lerp(0.1f, 0.25f, ratio));
            rim.color = SkillFx.A(Color.Lerp(color, Color.white, 0.5f), Mathf.Lerp(0.35f, 0.75f, ratio));
            // 表面をすべる虹色の光
            float sa = age * 2.5f;
            sheen.transform.position = pos + new Vector3(Mathf.Cos(sa) * d * 0.35f, Mathf.Sin(sa) * d * 0.3f + d * 0.1f, 0f);
            SkillFx.SetDiameter(sheen, d * 0.3f);
            sheen.color = SkillFx.A(Color.HSVToRGB(Mathf.Repeat(age * 0.4f, 1f), 0.45f, 1f), 0.6f);
            yield return null;
        }
        st.OnShieldBroken -= onBreak;
        st.ClearShield();
        // 弾ける：一瞬ふくらむ → ぱんっ → 水しぶきの輪が半径まで → 押し戻す
        pos = self != null ? SkillEffects.PosOf(self) + Vector3.up * 0.3f : pos;
        for (float t = 0f; t < 0.08f; t += Time.deltaTime)
        {
            float d = size * (1f + 0.35f * (t / 0.08f));
            if (bubble != null) { SkillFx.SetDiameter(bubble, d); SkillFx.SetDiameter(rim, d * 0.95f); }
            yield return null;
        }
        if (bubble != null) Destroy(bubble.gameObject);
        if (rim != null) Destroy(rim.gameObject);
        if (sheen != null) Destroy(sheen.gameObject);
        Pop(self, pos, radius, dmg, stun);
        active = false;
    }

    void Pop(Component self, Vector3 pos, float radius, float dmg, float stun)
    {
        SkillFx.Burst(pos, 0.6f, radius * 2f, SkillFx.A(Color.Lerp(color, Color.white, 0.4f), 0.9f), 0.35f, null, "Effect", 11);
        SkillFx.Burst(pos, 0.4f, radius * 1.4f, SkillFx.A(color, 0.5f), 0.3f, SkillFx.Glow, "Effect", 10);
        SkillParticles.Burst(pos, color, 30, 4f, 0.6f, 0.12f, -0.6f);
        CameraShake.Shake(IsEnemyCast ? 0.04f : 0.06f, 0.12f);
        Vector3 center = self != null ? SkillEffects.PosOf(self) : pos;
        foreach (Component t in SkillEffects.OpponentsIn(caster, center, radius))
        {
            Vector3 tp = SkillEffects.PosOf(t);
            float dist = Vector2.Distance(center, tp);
            if (IsEnemyCast)
            {
                SkillEffects.Stun(caster, t, enemyHinder);   // プレイヤー：武器の攻撃がとても遅くなる
                continue;
            }
            if (dist < pushTo) SkillEffects.Push(t, tp - center, Mathf.Clamp((pushTo - dist) * 2.5f, 0.5f, 1.8f));
            if (dmg > 0f) SkillEffects.Damage(caster, t, dmg);
            if (stun > 0f) SkillEffects.Stun(caster, t, stun);
            SkillParticles.Burst(tp + Vector3.up * 0.3f, color, 8, 2f, 0.4f, 0.1f, -0.4f);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        o.Add(("出る時", $"{triggerRange:0.#}以内に敵が{triggerCount}体以上"));
        o.Add(("泡", $"最大HPの{Pct(Shield[i])}（{Sec(lifetime)}で自分から弾ける）"));
        o.Add(("弾け", $"半径{Radius[i]:0.#}の敵を{pushTo:0.#}まで押し戻す"));
        if (level >= 3) o.Add(("Lv3", "弾けで小さなダメージ"));
        if (level >= 5) o.Add(("Lv5", $"押された敵が{Sec(popStun)}すくむ（ボス半分）"));
        o.Add(("CT", "泡が消えてから"));
    }

    public override bool Preview(SkillLevelData lv, int level, float maxHP, out Outcome o)
    {
        o = Neutral; o.duration = lifetime; return true;
    }
}
