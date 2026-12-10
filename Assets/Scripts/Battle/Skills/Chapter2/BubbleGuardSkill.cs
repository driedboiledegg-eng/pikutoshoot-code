using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 2章：泡の守り（蛙。2026-11-14 作り直し：docs/CHAPTER2_SKILL_REDESIGN.md §1）自動・型B「押し戻す泡」
//   役：守り（薄い）＋押し戻す。発動：1.2 マス以内に敵が 2 体以上。泡（シールド）を張り、割れた時に弾けて半径の中の敵を武器の輪（1.5）まで押し戻す。
//   8 秒たっても割れなければ自分から弾ける。CT は泡が消えてから数える。Lv3 から弾けで小さなダメージ（狼の HP の 2 割）、Lv5 で押された敵が 0.5 秒すくむ（ボス半分）
//   Lv：泡 15/18/18/21/21%、弾けの半径 1.6/1.6/2.0/2.0/2.0、MP 12〜8、CT 14〜11。コスト 5
//   演出：水色の文字の輪と波紋 → 魔法陣から水の粒が昇って結晶を包む泡（表面を虹色の光がすべる）→ ぷるぷる揺れ、殴られると波紋が走って縮む → 残り 1 秒は震える → 弾ける：ふくらむ → ぱんっ → 水しぶきの輪 → 押し戻す → 小さな揺れ
//   敵（蛙）：魔法陣なし。のどをふくらませて震わせる（0.6 秒）→ 自分を包む泡（最大 HP の 25%）。割れると弾け、半径 1.6 にプレイヤーがいれば武器の攻撃が 0.6 秒とても遅くなる
//   ★ 2026-12-10 作り直し（開発者 案 a。守り系の決まり docs/MAGIC_CIRCLE_PLAN.md：一瞬で出て欠片がはまる・回らない・破れたら割れる）
//     ため：足元に回らない水の輪が一瞬で出て、輪の上に小さな泡が 1 つずつ「ぷちっ」とはまる。全部はまった瞬間がため終わり（前の光の波紋の代わり）
//     張る：はまった小さな泡が輪の縁からせり上がり、大きな泡を下から包んで閉じる。小さな泡は大きな泡の表面に残る
//     守る間：表面の小さな泡の数＝守りの残り。殴られて守りが減るたびに 1 つずつ割れる
//     割れる：最後の 1 つが割れると大きな泡が「ぱんっ」と弾け、水の波が地面を走って押し戻す範囲を見せる
//     敵（蛙）：のどをふくらませ、口から泡を吹いて自分を包む（小さな泡は 5 つ）
public class BubbleGuardSkill : AutoSkillBase
{
    public override SkillChannel Channels => SkillChannel.Cast | SkillChannel.Buff | SkillChannel.Status | SkillChannel.Auto | (currentLevel >= 3 ? SkillChannel.Damage : SkillChannel.None);
    protected override bool StunCancelsWindup => true;

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Quiet;
    protected override float PlayerChargeTime => 0.55f;   // 2026-12-10 0.3 → 0.55（×1.3 ≒ 0.7 秒。小さな泡が 6 つはまる間）
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Puff;
    protected override float DefaultEnemyWindup => 0.6f;
    protected override MagicCircleTextures.Style? CastCircle => null;   // 2026-12-10 回る魔法陣はやめ、回らない水の輪（守り系）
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

    // ─── 小さな泡（粒）───
    const int PlayerBeads = 6, EnemyBeads = 5;
    class Bead { public SpriteRenderer ring, core; public Vector3 at; public float punch; }
    readonly List<Bead> beads = new List<Bead>();
    SpriteRenderer chargeRing;
    Coroutine gathering;

    Bead MakeBead(Vector3 p)
    {
        Bead b = new Bead { at = p, punch = 1f };
        b.ring = SkillFx.Make("BubbleBead", SkillFx.Ring, p, 0.27f, SkillFx.A(Color.Lerp(color, Color.white, 0.55f), 0.95f), "Effect", 7);
        b.core = SkillFx.Make("BubbleBeadCore", SkillFx.Glow, p, 0.2f, SkillFx.A(color, 0.45f), "Effect", 6);
        beads.Add(b);
        return b;
    }
    void PlaceBead(Bead b, Vector3 p, float size, float alpha)
    {
        b.at = p;
        b.punch = Mathf.MoveTowards(b.punch, 0f, Time.deltaTime * 6f);
        float d = size * (1f + 0.5f * b.punch);
        b.ring.transform.position = p; b.core.transform.position = p;
        SkillFx.SetDiameter(b.ring, d); SkillFx.SetDiameter(b.core, d * 0.9f);
        b.ring.color = SkillFx.A(Color.Lerp(Color.Lerp(color, Color.white, 0.55f), Color.white, b.punch), 0.95f * alpha);
        b.core.color = SkillFx.A(color, 0.45f * alpha);
    }
    // 小さな泡が割れる：白く小さく弾けて、しずくが散る
    void PopBead(Bead b)
    {
        if (b == null) return;
        SkillFx.Burst(b.at, 0.15f, 0.5f, SkillFx.A(Color.white, 0.9f), 0.16f, null, "Effect", 8);
        SkillParticles.Burst(b.at, color, 5, 1.4f, 0.3f, 0.06f, -0.6f);
        if (b.ring != null) Destroy(b.ring.gameObject);
        if (b.core != null) Destroy(b.core.gameObject);
        beads.Remove(b);
    }
    void ClearBeads(bool pop)
    {
        foreach (Bead b in beads.ToArray()) { if (pop) PopBead(b); else { if (b.ring != null) Destroy(b.ring.gameObject); if (b.core != null) Destroy(b.core.gameObject); } }
        beads.Clear();
        if (chargeRing != null) { Destroy(chargeRing.gameObject); chargeRing = null; }
    }
    // 足元の輪の上の、i 番目の場所（地面なので横長）
    static Vector3 RingSlot(Vector3 c, int i, int n, float r) { float a = (90f - i * 360f / n) * Mathf.Deg2Rad; return c + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.5f, 0f); }
    // 大きな泡の表面の、i 番目の場所
    static Vector3 SurfaceSlot(Vector3 c, int i, int n, float d) { float a = (90f - (i + 0.5f) * 360f / n) * Mathf.Deg2Rad; return c + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * d * 0.44f; }

    // ─── ため（プレイヤー）：回らない水の輪が一瞬で出て、小さな泡が 1 つずつはまる ───
    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        if (IsEnemyCast) return base.BeginChargeFx(duration);
        gathering = StartCoroutine(Gather(duration));
        return null;
    }
    IEnumerator Gather(float d)
    {
        ClearBeads(false);
        Vector3 Feet() => CasterPosition + Vector3.down * 0.15f;
        const float R = 0.75f;
        chargeRing = SkillFx.Make("BubbleRing", SkillFx.Ring, Feet(), 1.7f, SkillFx.A(Color.white, 1f), "Shadow", 4);
        int n = PlayerBeads;
        float fill = d * 0.8f;
        int made = 0;
        for (float t = 0f; t < d && chargeRing != null; t += Time.deltaTime)
        {
            // 輪：一瞬で出て（少し大きく出てすぐ収まる）、そのまま回らない
            float k = Mathf.Clamp01(t / 0.07f);
            SkillFx.SetDiameter(chargeRing, R * 2f * Mathf.Lerp(1.15f, 1f, k));
            chargeRing.transform.position = Feet();
            chargeRing.color = SkillFx.A(Color.Lerp(Color.white, color, k), 0.85f);
            // 小さな泡が 1 つずつ「ぷちっ」とはまる
            while (made < n && t >= 0.08f + (fill - 0.08f) * made / (n - 1))
            {
                Bead b = MakeBead(RingSlot(Feet(), made, n, R));
                SkillParticles.Burst(b.at, color, 3, 0.8f, 0.25f, 0.05f, -0.5f);
                made++;
                if (made == n)
                {
                    // ため終わり：輪が白く光って、小さな泡もそろって光る
                    SkillFx.Burst(Feet(), R * 1.6f, R * 2.4f, SkillFx.A(Color.white, 0.8f), 0.2f, null, "Shadow", 5);
                    foreach (Bead bb in beads) bb.punch = 1f;
                    Sound.Play(Sound.ChargeFull, 0.45f);
                }
            }
            for (int i = 0; i < beads.Count; i++) PlaceBead(beads[i], RingSlot(Feet(), i, n, R), 0.27f, 1f);
            yield return null;
        }
        gathering = null;
    }

    protected override void OnChargeCancelled()
    {
        if (gathering != null) { StopCoroutine(gathering); gathering = null; }
        ClearBeads(true);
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
        if (gathering != null) { StopCoroutine(gathering); gathering = null; }

        Vector3 pos = SkillEffects.PosOf(self) + Vector3.up * 0.3f;
        float size = IsEnemyCast ? 1.3f : 1.5f;
        int n = IsEnemyCast ? EnemyBeads : PlayerBeads;
        SpriteRenderer bubble = SkillFx.Make("Bubble", SkillFx.Glow, pos, 0.1f, SkillFx.A(color, 0f), "Effect", 3);
        SpriteRenderer rim = SkillFx.Make("BubbleRim", SkillFx.Ring, pos, 0.1f, SkillFx.A(Color.white, 0f), "Effect", 4);
        SpriteRenderer sheen = SkillFx.Make("BubbleSheen", SkillFx.Glow, pos, 0.3f, SkillFx.A(Color.white, 0f), "Effect", 5);

        // ── 張る ──
        //   自分：輪の上の小さな泡がせり上がって表面へ。大きな泡は足元から上へふくらんで閉じる
        //   蛙：口（頭の先）から泡を吹き出し、ふくらみながら体を包む。小さな泡は吹き出しながら表面に付く
        Vector3 feet = SkillEffects.PosOf(self) + Vector3.down * 0.15f;
        Vector3 mouth = SkillEffects.PosOf(self) + Vector3.up * 0.45f;
        Vector3[] start = new Vector3[n];
        if (!IsEnemyCast && beads.Count == n) for (int i = 0; i < n; i++) start[i] = beads[i].at;
        else { ClearBeads(false); for (int i = 0; i < n; i++) { start[i] = IsEnemyCast ? mouth : RingSlot(feet, i, n, 0.75f); MakeBead(start[i]); } }
        Vector3 from = IsEnemyCast ? mouth : feet;
        const float Rise = 0.32f;
        for (float t = 0f; t < Rise; t += Time.deltaTime)
        {
            float k = t / Rise, e = UiFx.OutCubic(k);
            pos = SkillEffects.PosOf(self) + Vector3.up * 0.3f;
            Vector3 c = Vector3.Lerp(from, pos, e);
            float grow = size * Mathf.Lerp(IsEnemyCast ? 0.15f : 0.3f, 1f, e);
            bubble.transform.position = c; rim.transform.position = c;
            SkillFx.SetDiameter(bubble, grow); SkillFx.SetDiameter(rim, grow * 0.95f);
            bubble.color = SkillFx.A(color, 0.22f * k); rim.color = SkillFx.A(Color.Lerp(color, Color.white, 0.5f), 0.75f * k);
            if (chargeRing != null) chargeRing.color = SkillFx.A(color, 0.85f * (1f - k));
            for (int i = 0; i < beads.Count && i < n; i++)
            {
                // 少しずつずらして、下の方から順に上がる
                float bk = Mathf.Clamp01((k - 0.08f * i) / Mathf.Max(0.2f, 1f - 0.08f * (n - 1)));
                Vector3 goal = SurfaceSlot(c, i, n, grow);
                Vector3 arc = Vector3.up * 0.25f * Mathf.Sin(bk * Mathf.PI);
                PlaceBead(beads[i], Vector3.Lerp(start[i], goal, UiFx.InOut(bk)) + arc, 0.27f, 1f);
            }
            if (IsEnemyCast && Random.value < 0.5f) SkillParticles.Burst(mouth, color, 2, 0.8f, 0.3f, 0.06f, -0.4f);
            yield return null;
        }
        if (chargeRing != null) { Destroy(chargeRing.gameObject); chargeRing = null; }
        SkillFx.Burst(pos, size * 0.9f, size * 1.15f, SkillFx.A(Color.white, 0.5f), 0.18f, null, "Effect", 5);   // 閉じた

        // ── 守る間：表面の小さな泡の数＝守りの残り。減るたびに 1 つずつ割れる ──
        float t0 = Time.time, lastShield = amount, ripple = 0f;
        while (!broken && Time.time - t0 < lifetime && self != null && CasterAlive)
        {
            float age = Time.time - t0;
            float left = lifetime - age;
            float ratio = Mathf.Clamp01(st.Shield / Mathf.Max(1f, amount));
            if (st.Shield < lastShield - 0.01f) { ripple = 1f; SkillFx.Burst(pos, size * 0.8f, size * 1.4f, SkillFx.A(Color.white, 0.6f), 0.3f, null, "Effect", 5); }
            lastShield = st.Shield;
            int want = Mathf.CeilToInt(ratio * n - 0.001f);
            while (beads.Count > Mathf.Max(0, want)) PopBead(beads[beads.Count - 1]);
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
            // 小さな泡：表面に付いたまま、ゆらゆら（回らない）
            for (int i = 0; i < beads.Count; i++)
            {
                Vector3 bob = new Vector3(0f, 0.025f * Mathf.Sin(age * 3f + i * 1.3f), 0f) + (left < 1f ? (Vector3)(Random.insideUnitCircle * 0.02f) : Vector3.zero);
                PlaceBead(beads[i], SurfaceSlot(pos + wob, i, n, d) + bob, 0.27f, 1f);
            }
            // 表面をすべる虹色の光
            float sa = age * 2.5f;
            sheen.transform.position = pos + new Vector3(Mathf.Cos(sa) * d * 0.35f, Mathf.Sin(sa) * d * 0.3f + d * 0.1f, 0f);
            SkillFx.SetDiameter(sheen, d * 0.3f);
            sheen.color = SkillFx.A(Color.HSVToRGB(Mathf.Repeat(age * 0.4f, 1f), 0.45f, 1f), 0.6f);
            yield return null;
        }
        // 残った小さな泡を、続けて割っていく
        while (beads.Count > 0)
        {
            PopBead(beads[beads.Count - 1]);
            for (float w = 0f; w < 0.035f; w += Time.deltaTime) yield return null;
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
        // ★ 2026-12-10 水の波が地面を走って、押し戻す範囲を見せる（2 重の波）
        Vector3 ground = (self != null ? SkillEffects.PosOf(self) : pos) + Vector3.down * 0.15f;
        SkillFx.Burst(ground, 0.5f, radius * 2f, SkillFx.A(Color.Lerp(color, Color.white, 0.3f), 0.85f), 0.4f, null, "Shadow", 5);
        StartCoroutine(SecondWave(ground, radius));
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

    IEnumerator SecondWave(Vector3 at, float radius)
    {
        for (float w = 0f; w < 0.1f; w += Time.deltaTime) yield return null;
        SkillFx.Burst(at, 0.4f, radius * 1.7f, SkillFx.A(color, 0.55f), 0.4f, null, "Shadow", 5);
    }

    protected override void OnDestroy()
    {
        ClearBeads(false);
        base.OnDestroy();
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
