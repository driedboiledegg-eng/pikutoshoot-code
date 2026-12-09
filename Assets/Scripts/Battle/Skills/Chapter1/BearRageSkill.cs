using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 熊：荒熊の怒り（2026-10-22。2026-11-14 作り直し：docs/CHAPTER1_SKILL_REDESIGN.md §4-4）型C「強くて軽いがリスクあり」
//   見返り：攻撃力の倍率。怒っている間に攻撃を受けるたび、攻撃力がさらに上がる（上限あり）。怒っている間はすくみ・遅さが効かない
//   リスク：最大 HP の 20% を払う（全レベル同じ）。MP 0、コスト 8。CT は怒りが終わってから数える
//   Lv：攻撃 ×1.2/1.25/1.25/1.3/1.3、殴られるたび +3%（Lv5 +4%）、上限 +15/15/20/20/30%、時間 8/8/9/9/10 秒、CT 22〜20
//   プレイヤーの演出：HP のバーが赤く光って減る → 結晶から赤い光のしずくが昇って頭の上で集まり、結晶の後ろに大きな半透明の熊の霊（目が赤い）→ 吠える：赤い衝撃の輪・爪痕 3 本・揺れ
//                     → 熊の霊が結晶に飛び込む → 怒っている間は魂の火が赤く燃え、面の境目の線も赤く、武器に赤い火の粉の尾。殴られるたびに火がぼっと大きくなり、爪痕の印が 1 本ずつ増える → 終わると湯気のようにほどける
//   敵（熊）：魔法陣なし。HP が半分を切ると後ろ足で立って胸を叩き吠える（0.9 秒）。8 秒、攻撃 ×1.3・はじかれない。体が赤く熱を帯びて湯気
public class BearRageSkill : SkillBase
{
    public override SkillChannel Channels => SkillChannel.Cast | SkillChannel.Buff | SkillChannel.Duration;
    protected override bool StunCancelsWindup => true;
    protected override bool EnemyUsesCircle => false;

    public override void CollectHighlights(List<Component> into) { AddPlayerWeapons(into); }

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Rage;
    protected override float PlayerChargeTime => 0.7f;
    public override bool PlayerUsesDuration => false;

    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Rage;
    protected override float DefaultEnemyWindup => 0.9f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Beast;
    protected override Color SkillColor => color;

    [Header("=== 荒熊の怒り ===")]
    [Tooltip("敵（熊）：続く時間と攻撃の倍率")]
    public float enemyDuration = 8f;
    public float enemyPower = 1.3f;
    public Color color = new Color(1f, 0.15f, 0.1f, 0.85f);
    // 以前の値（Prefab に残っていても使わない）
    [HideInInspector] public float duration = 8f;
    [HideInInspector] public float powerMultiplier = 1.3f;
    [HideInInspector] public float hpCostLv3 = 0.12f;

    const float EnemyExtraHpCost = 0.08f;   // ★ 2026-12-08 敵の熊だけ足す（hpCostRatio 0.12 ＋ これ ＝ 前の 0.2）
    static readonly float[] Power = { 1.2f, 1.25f, 1.25f, 1.3f, 1.3f };
    static readonly float[] PerHit = { 0.03f, 0.03f, 0.03f, 0.03f, 0.04f };
    static readonly float[] Cap = { 0.15f, 0.15f, 0.2f, 0.2f, 0.3f };
    static readonly float[] Dur = { 8f, 8f, 9f, 9f, 10f };
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;

    // 怒っている間
    float rageUntil, stacked;
    object rageKey;
    PlayerController hooked;
    readonly List<SpriteRenderer> clawMarks = new List<SpriteRenderer>();
    Coroutine rageRoutine;

    // ─── ため（プレイヤー）：HP のバーが赤く光り、赤い光のしずくが昇って集まり、熊の霊が浮かぶ ───
    GameObject spirit;
    readonly List<SpriteRenderer> spiritExtras = new List<SpriteRenderer>();
    Coroutine chargeFx;
    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        SkillCastFx.Charge c = base.BeginChargeFx(duration);
        if (!IsEnemyCast) chargeFx = StartCoroutine(PlayerCharge(duration));
        return c;
    }
    protected override void OnChargeCancelled() { if (chargeFx != null) StopCoroutine(chargeFx); ClearSpirit(); }
    void ClearSpirit()
    {
        if (spirit != null) Destroy(spirit);
        spirit = null;
        foreach (SpriteRenderer s in spiritExtras) if (s != null) Destroy(s.gameObject);
        spiritExtras.Clear();
    }

    IEnumerator PlayerCharge(float duration)
    {
        HPBarUI.FlashHp(new Color(1f, 0.2f, 0.15f), 0.4f);
        float k = duration / 0.7f;
        // 0〜0.3：赤い光のしずくが結晶から抜け出して昇る
        List<SpriteRenderer> drops = new List<SpriteRenderer>();
        for (int i = 0; i < 7; i++)
        {
            SpriteRenderer d = SkillFx.Make("BloodDrop", SkillFx.Glow, CasterPosition, 0.12f, SkillFx.A(color, 0.95f), "Effect", 13);
            drops.Add(d);
        }
        float t = 0f;
        Vector3 gather = CasterPosition + new Vector3(0f, 1.5f, 0f);
        while (t < 0.7f * k)
        {
            t += Time.deltaTime;
            float p = t / (0.7f * k);
            for (int i = 0; i < drops.Count; i++)
            {
                if (drops[i] == null) continue;
                float start = i * 0.04f;
                float q = Mathf.Clamp01((p - start) / (1f - start));
                Vector3 from = CasterPosition + new Vector3(Mathf.Sin(i * 1.7f) * 0.25f, 0.1f, 0f);
                // 前半は昇り、後半は頭の上に集まる
                Vector3 mid = from + new Vector3(Mathf.Sin(i * 2.3f) * 0.6f, 0.9f, 0f);
                Vector3 pos = q < 0.45f ? Vector3.Lerp(from, mid, q / 0.45f) : Vector3.Lerp(mid, gather, (q - 0.45f) / 0.55f);
                drops[i].transform.position = pos;
                drops[i].color = SkillFx.A(color, 0.95f * Mathf.Clamp01(q * 4f));
                float native = drops[i].sprite.bounds.size.x;
                drops[i].transform.localScale = new Vector3(0.1f / native, 0.18f / native, 1f);
            }
            // 0.3〜0.7：結晶の後ろに大きな半透明の熊の霊
            if (p > 0.4f && spirit == null)
            {
                GameObject prefab = SkillMimicGhost.OwnerPrefab(skillData);
                if (prefab != null)
                {
                    spirit = EnemyVisualClone.Create(prefab, CasterPosition + Vector3.up * 1.1f);
                    spirit.transform.localScale = Vector3.one * 2.6f;
                    StartCoroutine(TintSpirit());
                }
            }
            yield return null;
        }
        foreach (SpriteRenderer d in drops) if (d != null) Destroy(d.gameObject);
    }

    IEnumerator TintSpirit()
    {
        yield return null; yield return null; yield return null;
        float t = 0f;
        // 目：赤く光る 2 点
        for (int i = 0; i < 2; i++) spiritExtras.Add(SkillFx.Make("SpiritEye", SkillFx.Glow, CasterPosition, 0.14f, new Color(1f, 0.2f, 0.15f, 1f), "Effect", 1));
        while (spirit != null)
        {
            t += Time.deltaTime;
            Vector3 p = CasterPosition + new Vector3(0f, 1.0f + 0.05f * Mathf.Sin(t * 4f), 0f);
            spirit.transform.position = p;
            float a = Mathf.Clamp01(t / 0.25f) * 0.55f;
            EnemyVisualClone.Tint(spirit, new Color(1f, 0.3f, 0.25f, a));
            foreach (SpriteRenderer sr in spirit.GetComponentsInChildren<SpriteRenderer>()) { RenderLayers.Set(sr, "Player"); sr.sortingOrder = -2; }
            for (int i = 0; i < spiritExtras.Count; i++)
                if (spiritExtras[i] != null)
                {
                    spiritExtras[i].transform.position = p + new Vector3((i == 0 ? -0.22f : 0.22f), 0.85f, 0f);
                    spiritExtras[i].color = new Color(1f, 0.2f, 0.15f, Mathf.Clamp01(t / 0.3f) * (0.8f + 0.2f * Mathf.Sin(t * 12f)));
                }
            yield return null;
        }
    }

    protected override void OnActivate()
    {
        if (!CasterAlive) return;
        // ★ 2026-12-08 プレイヤーの払う HP を 20% → 12% にした。敵の熊は 1 章の難しさを変えないよう、残りの 8% を足して 20% のまま
        if (IsEnemyCast) { if (caster != null) caster.PayHP(caster.MaxHP * EnemyExtraHpCost); EnemyRage(); return; }
        int i = I(currentLevel);
        float d = Dur[i];
        HoldCooldown(d);
        if (rageRoutine != null) StopCoroutine(rageRoutine);
        rageRoutine = StartCoroutine(PlayerRage(d, Power[i], PerHit[i], Cap[i]));
    }

    IEnumerator PlayerRage(float d, float power, float perHit, float cap)
    {
        PlayerController self = caster is PlayerSkillCaster pc ? pc.Player : null;
        if (self == null) yield break;
        Vector3 pos = CasterPosition;
        // 熊の霊が吠える：赤い衝撃の輪 → 爪痕 3 本 → 揺れ
        SkillFx.Burst(pos + Vector3.up * 0.5f, 0.5f, 3.2f, SkillFx.A(color, 0.9f), 0.45f, null, "Effect", 11);
        SkillFx.Burst(pos + Vector3.up * 0.5f, 0.8f, 2.4f, SkillFx.A(color, 0.6f), 0.35f, SkillFx.Glow, "Effect", 10);
        ClawMarks(pos + Vector3.up * 0.6f, 0.45f, 1.1f);
        CameraShake.Shake(0.16f, 0.3f);
        SkillParticles.Burst(pos + Vector3.up * 0.4f, color, 30, 5f, 0.7f, 0.18f, -0.4f);
        yield return new WaitForSeconds(0.2f);
        // 熊の霊が結晶に飛び込んで消える
        if (spirit != null)
        {
            Vector3 from = spirit.transform.position;
            for (float t = 0f; t < 0.2f && spirit != null; t += Time.deltaTime)
            {
                float k = t / 0.2f;
                spirit.transform.position = Vector3.Lerp(from, CasterPosition, k * k);
                spirit.transform.localScale = Vector3.one * Mathf.Lerp(2.6f, 0.3f, k);
                yield return null;
            }
        }
        ClearSpirit();
        if (PlayerSlimeVisual.Current != null) { PlayerSlimeVisual.Current.FlashCrystal(0.9f); PlayerSlimeVisual.Current.Swell(1f); }

        // 怒る：攻撃の倍率・はじかれない・すくみと遅さが効かない。殴られるたびに上乗せ
        rageKey = new object();
        stacked = 0f;
        rageUntil = Time.time + d;
        SkillStatus st = SkillStatus.Of(self);
        st.ClearStun();
        Apply(st, power);
        hooked = self;
        self.OnDamaged += OnHit;
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        if (crystal != null) crystal.SetMood(rageKey, new PlayerSlimeVisual.Mood { flame = new Color(1f, 0.25f, 0.15f), flameBlend = 0.85f, edge = new Color(1f, 0.35f, 0.3f), flameHeightMul = 1.15f });

        float lastUntil = rageUntil;
        while (Time.time < rageUntil && CasterAlive)
        {
            float left = rageUntil - Time.time;
            if (Mathf.Abs(lastUntil - rageUntil) > 0.01f) { lastUntil = rageUntil; }
            // 終わる前に火を少し落ち着かせる
            if (crystal != null && left < 0.6f) crystal.GetMood(rageKey).flameBlend = 0.85f * Mathf.Clamp01(left / 0.6f);
            yield return null;
        }
        EndRage();
    }

    void Apply(SkillStatus st, float basePower)
    {
        float left = Mathf.Max(0.05f, rageUntil - Time.time);
        st.Keep(rageKey, left, power: basePower + stacked, knockbackImmune: true, color: color, stunImmune: true);
    }

    // 殴られた：上乗せが溜まる（上限まで）。赤い火がぼっと大きくなり、結晶の横に爪痕の印が 1 本増える
    void OnHit()
    {
        if (hooked == null || rageKey == null || Time.time >= rageUntil) return;
        int i = I(currentLevel);
        if (stacked >= Cap[i] - 0.0001f) return;
        stacked = Mathf.Min(Cap[i], stacked + PerHit[i]);
        Apply(SkillStatus.Of(hooked), Power[i]);
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        if (crystal != null) crystal.Swell(0.9f);
        SkillFx.Burst(CasterPosition + Vector3.up * 0.3f, 0.6f, 1.6f, SkillFx.A(color, 0.6f), 0.25f, SkillFx.Glow, "Effect", 10);
        int n = clawMarks.Count;
        SpriteRenderer m = SkillFx.Make("ClawStack", SkillFx.Glow, CasterPosition, 0.1f, SkillFx.A(color, 0.9f), "Effect", 12);
        clawMarks.Add(m);
        StartCoroutine(HoldClaw(m, n));
    }

    IEnumerator HoldClaw(SpriteRenderer m, int index)
    {
        while (m != null && rageKey != null && Time.time < rageUntil)
        {
            float side = index % 2 == 0 ? 1f : -1f;
            int row = index / 2;
            Vector3 p = CasterPosition + new Vector3(side * (0.62f + 0.05f * row), 0.25f + row * 0.16f, 0f);
            m.transform.position = p;
            m.transform.rotation = Quaternion.Euler(0f, 0f, side * -35f);
            float native = m.sprite.bounds.size.x;
            m.transform.localScale = new Vector3(0.22f / native, 0.05f / native, 1f);
            m.color = SkillFx.A(color, 0.75f + 0.2f * Mathf.Sin(Time.time * 8f + index));
            yield return null;
        }
        if (m != null) Destroy(m.gameObject);
    }

    void ClawMarks(Vector3 at, float gap, float len)
    {
        for (int i = -1; i <= 1; i++)
        {
            Vector3 a = at + new Vector3(i * gap - len * 0.35f, len * 0.4f + i * 0.05f, 0f);
            Vector3 b = a + new Vector3(len * 0.7f, -len * 0.8f, 0f);
            SkillFx.Beam(a, b, SkillFx.A(color, 0.95f), 0.4f, 0.09f);
        }
    }

    void EndRage()
    {
        if (hooked != null) { hooked.OnDamaged -= OnHit; SkillStatus st = SkillStatus.Find(hooked); if (st != null && rageKey != null) st.Drop(rageKey); }
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        if (crystal != null && rageKey != null) crystal.ClearMood(rageKey);
        // 赤い火が湯気のようにほどける
        if (CasterAlive) SkillParticles.Burst(CasterPosition + Vector3.up * 0.5f, SkillFx.A(color, 0.6f), 16, 0.8f, 1f, 0.2f, -0.5f);
        rageKey = null; hooked = null; stacked = 0f;
        foreach (SpriteRenderer m in clawMarks) if (m != null) Destroy(m.gameObject);
        clawMarks.Clear();
    }

    protected override void OnDestroy() { base.OnDestroy(); if (rageKey != null) EndRage(); ClearSpirit(); }

    // ─── 敵（熊）：立って胸を叩いた後、8 秒 攻撃 ×1.3・はじかれない。体が赤く熱を帯びて湯気（SkillStatusVisual の縁取り・昇る粒） ───
    void EnemyRage()
    {
        EnemyController self = caster is EnemySkillCaster ec ? ec.Enemy : null;
        if (self == null) return;
        SkillStatus.Of(self).Add(enemyDuration, power: enemyPower, knockbackImmune: true, color: color);
        Vector3 pos = CasterPosition;
        SkillFx.Burst(pos, 0.5f, 3f, color, 0.5f);
        SkillFx.Burst(pos, 0.8f, 2.2f, SkillFx.A(color, 0.6f), 0.35f, SkillFx.Glow);
        SkillParticles.Burst(pos + Vector3.up * 0.4f, color, 30, 4f, 0.8f, 0.2f, -0.5f);
        CameraShake.Shake(0.1f, 0.3f);
        EnemyVisualController v = self.GetComponent<EnemyVisualController>();
        if (v != null) v.Flash(0.2f);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        o.Add(("払うHP", "最大HPの" + Pct(hpCostRatio)));
        o.Add(("攻撃", Mul(Power[i])));
        o.Add(("殴られるたび", $"+{Pct(PerHit[i])}（上限 +{Pct(Cap[i])}）"));
        o.Add(("時間", Sec(Dur[i])));
        o.Add(("ほか", "すくみ・遅さが効かない"));
    }

    public override bool Preview(SkillLevelData lv, int level, float maxHP, out Outcome o)
    {
        o = Neutral;
        int i = I(level);
        o.power = Power[i];
        o.duration = Dur[i];
        o.heal = -hpCostRatio * maxHP;   // 払うHP（マイナスの回復）
        return true;
    }
}
