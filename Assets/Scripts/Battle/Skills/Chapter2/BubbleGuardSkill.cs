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
    protected override float PlayerChargeTime => 0.85f;   // 2026-12-10 0.3 → 0.85（×1.3 ≒ 1.1 秒。前半で魔法陣が組み上がり、後半で小さな泡が 6 つ付く）
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Bubble;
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
        // ★ 2026-12-15 3.5 → 6（実機で蛙がずっと使わなかった。HP が少なく、武器の輪の外 3.5 まで寄る前に倒れていた）
        return (st == null || st.Shield <= 0f) && NearestOpponent(6f) != null;
    }

    // ─── 小さな泡（粒）───
    //   2026-12-10 開発者「泡っぽく見えない。規則正しすぎる・動かない。なんとか守られている、弾けているのを分かりやすく」
    //   → 大きさ・場所をばらばらに、表面をゆっくり漂わせ、ぷるぷる揺らす。殴られた方の粒から割れる
    const int PlayerBeads = 6, EnemyBeads = 5;
    class Bead
    {
        public SpriteRenderer ring, core;
        public Vector3 at;
        public float punch, size, ang, rf, spd, ph;
    }
    readonly List<Bead> beads = new List<Bead>();
    SpriteRenderer chargeRing;
    GuardCircleFx guardCircle;   // ★ 2026-12-10 発動前の魔法陣（守り系：一瞬で出て模様がカチッとはまる・回らない・発動で縁が立つ）
    Coroutine gathering;

    Bead MakeBead(Vector3 p, float ang)
    {
        Bead b = new Bead { at = p, punch = 1f, ang = ang, size = Random.Range(0.17f, 0.32f), rf = Random.Range(0.36f, 0.47f),
                            spd = Random.Range(8f, 22f) * (Random.value < 0.5f ? -1f : 1f), ph = Random.value * 6f };
        b.ring = SkillFx.Make("BubbleBead", SkillFx.Ring, p, b.size, SkillFx.A(Color.Lerp(color, Color.white, 0.55f), 0.95f), "Effect", 7);
        b.core = SkillFx.Make("BubbleBeadCore", SkillFx.Glow, p, b.size, SkillFx.A(color, 0.4f), "Effect", 6);
        beads.Add(b);
        return b;
    }
    void PlaceBead(Bead b, Vector3 p, float alpha)
    {
        b.at = p;
        b.punch = Mathf.MoveTowards(b.punch, 0f, Time.deltaTime * 6f);
        float wob = 1f + 0.08f * Mathf.Sin(Time.time * 7f + b.ph);   // ぷるぷる
        float d = b.size * wob * (1f + 0.5f * b.punch);
        b.ring.transform.position = p; b.core.transform.position = p;
        SkillFx.SetDiameter(b.ring, d); SkillFx.SetDiameter(b.core, d * 0.9f);
        // 少しつぶれる（縦横の揺れをずらす）
        Vector3 ls = b.ring.transform.localScale;
        b.ring.transform.localScale = new Vector3(ls.x * (1f + 0.07f * Mathf.Sin(Time.time * 5f + b.ph)), ls.y * (1f - 0.07f * Mathf.Sin(Time.time * 5f + b.ph)), 1f);
        b.ring.color = SkillFx.A(Color.Lerp(Color.Lerp(color, Color.white, 0.55f), Color.white, b.punch), 0.95f * alpha);
        b.core.color = SkillFx.A(color, 0.4f * alpha);
    }
    // 小さな泡が割れる：白く弾けて、しずくが散る
    void PopBead(Bead b)
    {
        if (b == null) return;
        SkillFx.Burst(b.at, b.size * 0.6f, b.size * 2.2f, SkillFx.A(Color.white, 0.95f), 0.16f, null, "Effect", 8);
        SkillParticles.Burst(b.at, color, 6, 1.6f, 0.3f, 0.06f, -0.8f);
        if (b.ring != null) Destroy(b.ring.gameObject);
        if (b.core != null) Destroy(b.core.gameObject);
        beads.Remove(b);
    }
    void ClearBeads(bool pop)
    {
        foreach (Bead b in beads.ToArray()) { if (pop) PopBead(b); else { if (b.ring != null) Destroy(b.ring.gameObject); if (b.core != null) Destroy(b.core.gameObject); } }
        beads.Clear();
        if (chargeRing != null) { Destroy(chargeRing.gameObject); chargeRing = null; }
        if (guardCircle != null) { guardCircle.Close(0.15f); guardCircle = null; }
    }
    // 足元の輪の上（地面なので横長）
    static Vector3 RingAt(Vector3 c, float angDeg, float r) { float a = angDeg * Mathf.Deg2Rad; return c + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.5f, 0f); }
    // 大きな泡の表面（sx・sy はゆがんだ泡の幅と高さ）
    static Vector3 OnSurface(Vector3 c, Bead b, float sx, float sy) { float a = b.ang * Mathf.Deg2Rad; return c + new Vector3(Mathf.Cos(a) * sx * b.rf, Mathf.Sin(a) * sy * b.rf, 0f); }
    // 粒の角度：おおよそ散らばるが、等間隔にはしない
    static float[] ScatterAngles(int n) { float[] a = new float[n]; float s = Random.value * 360f; for (int i = 0; i < n; i++) a[i] = s + i * 360f / n + Random.Range(-22f, 22f); return a; }

    // ─── ため（プレイヤー）：回らない水の輪が一瞬で出て、小さな泡がぽこぽこ湧いて輪に付く ───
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
        // ★ 2026-12-10 順番（開発者「泡の生成と魔法陣の開始が同時だと見にくい。最初に魔法陣、完成したら泡に」）：
        //   前半 45%：魔法陣だけ（一瞬で出て、模様がカチッとはまる）→ 完成したら水の輪が出て、後半で小さな泡が湧いて付く
        float circleT = d * 0.45f;
        guardCircle = GuardCircleFx.Spawn(Feet(), R * 2f * 0.95f, SkillFx.A(color, 0.85f), MagicCircleTextures.Style.Rune, circleT * 0.9f);
        guardCircle.Follow(CasterTransform, Vector3.down * 0.15f);
        for (float t = 0f; t < circleT && guardCircle != null; t += Time.deltaTime) yield return null;
        d -= circleT;
        chargeRing = SkillFx.Make("BubbleRing", SkillFx.Ring, Feet(), 1.7f, SkillFx.A(Color.white, 1f), "Shadow", 4);
        int n = PlayerBeads;
        float[] angs = ScatterAngles(n);
        float[] when = new float[n];
        for (int i = 0; i < n; i++) when[i] = 0.06f + (d * 0.85f - 0.06f) * i / (n - 1) + Random.Range(-0.02f, 0.02f);
        int made = 0;
        for (float t = 0f; t < d && chargeRing != null; t += Time.deltaTime)
        {
            // 輪：一瞬で出て（少し大きく出てすぐ収まる）、そのまま回らない。水面のように縁がゆらぐ
            float k = Mathf.Clamp01(t / 0.07f);
            SkillFx.SetDiameter(chargeRing, R * 2f * Mathf.Lerp(1.15f, 1f, k) * (1f + 0.02f * Mathf.Sin(t * 14f)));
            chargeRing.transform.position = Feet();
            chargeRing.color = SkillFx.A(Color.Lerp(Color.white, color, k), 0.85f);
            // 小さな泡が湧いて「ぷちっ」と付く（大きさも間もばらばら）
            while (made < n && t >= when[made])
            {
                Bead b = MakeBead(RingAt(Feet(), angs[made], R), angs[made]);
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
            for (int i = 0; i < beads.Count; i++)
                PlaceBead(beads[i], RingAt(Feet(), beads[i].ang, R) + new Vector3(0f, 0.03f * Mathf.Sin(t * 9f + beads[i].ph), 0f), 1f);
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

    // 大きな泡の見た目（膜・中・光の映り込み・虹）
    class Film { public SpriteRenderer fill, rim, shine, reflect, sheen; }
    Film MakeFilm(Vector3 pos)
    {
        return new Film
        {
            fill = SkillFx.Make("Bubble", SkillFx.Glow, pos, 0.1f, SkillFx.A(color, 0f), "Effect", 3),
            rim = SkillFx.Make("BubbleRim", SkillFx.Ring, pos, 0.1f, SkillFx.A(Color.white, 0f), "Effect", 4),
            reflect = SkillFx.Make("BubbleReflect", SkillFx.Glow, pos, 0.1f, SkillFx.A(Color.white, 0f), "Effect", 6),
            shine = SkillFx.Make("BubbleShine", SkillFx.Glow, pos, 0.1f, SkillFx.A(Color.white, 0f), "Effect", 6),
            sheen = SkillFx.Make("BubbleSheen", SkillFx.Glow, pos, 0.3f, SkillFx.A(Color.white, 0f), "Effect", 5),
        };
    }
    // sx・sy：泡の幅・高さ（ゆがむ）。a：濃さ（守りの残り）。age：虹と映り込みの動き
    void PlaceFilm(Film f, Vector3 c, float sx, float sy, float a, float age, float tint)
    {
        SkillFx.SetDiameter(f.fill, 1f); f.fill.transform.localScale = Vector3.Scale(f.fill.transform.localScale, new Vector3(sx, sy, 1f));
        SkillFx.SetDiameter(f.rim, 1f); f.rim.transform.localScale = Vector3.Scale(f.rim.transform.localScale, new Vector3(sx * 0.95f, sy * 0.95f, 1f));
        f.fill.transform.position = c; f.rim.transform.position = c;
        f.fill.color = SkillFx.A(color, Mathf.Lerp(0.05f, 0.13f, a));   // 中は薄く（自機が見えるように）
        f.rim.color = SkillFx.A(Color.Lerp(Color.Lerp(color, Color.white, 0.5f), Color.white, tint), Mathf.Lerp(0.3f, 0.8f, a));
        // 左上の映り込み：小さな光を 2 つ（大と小）。輪にすると二重の輪に見えたのでやめた
        f.reflect.transform.position = c + new Vector3(-sx * 0.12f, sy * 0.34f, 0f);
        SkillFx.SetDiameter(f.reflect, Mathf.Min(sx, sy) * 0.1f);
        f.reflect.color = SkillFx.A(Color.white, 0.7f * Mathf.Lerp(0.5f, 1f, a));
        f.shine.transform.position = c + new Vector3(-sx * 0.22f, sy * 0.24f, 0f);
        SkillFx.SetDiameter(f.shine, Mathf.Min(sx, sy) * 0.22f);
        f.shine.color = SkillFx.A(Color.white, 0.85f * Mathf.Lerp(0.5f, 1f, a));
        // 表面をすべる虹色の光
        float sa = age * 2.2f;
        f.sheen.transform.position = c + new Vector3(Mathf.Cos(sa) * sx * 0.33f, Mathf.Sin(sa) * sy * 0.28f + sy * 0.08f, 0f);
        SkillFx.SetDiameter(f.sheen, Mathf.Min(sx, sy) * 0.32f);
        f.sheen.color = SkillFx.A(Color.HSVToRGB(Mathf.Repeat(age * 0.4f, 1f), 0.5f, 1f), 0.55f * Mathf.Lerp(0.4f, 1f, a));
    }
    void DestroyFilm(Film f)
    {
        foreach (SpriteRenderer sr in new[] { f.fill, f.rim, f.reflect, f.shine, f.sheen }) if (sr != null) Destroy(sr.gameObject);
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
        Film film = MakeFilm(pos);

        // ── 張る ──
        //   自分：輪の上の小さな泡がせり上がって表面へ。大きな泡は足元から上へふくらんで閉じる（ぷるんと揺れて落ち着く）
        //   蛙：口（頭の先）から泡を吹き出し、ふくらみながら体を包む
        Vector3 feet = SkillEffects.PosOf(self) + Vector3.down * 0.15f;
        Vector3 mouth = SkillEffects.PosOf(self) + Vector3.up * 0.45f;
        if (IsEnemyCast) mouth = CodeFigureView.MuzzleOf(self as EnemyController, mouth);   // ★ 2026-12-25 コードで描く蛙は、描いた口から
        if (IsEnemyCast || beads.Count != n)
        {
            ClearBeads(false);
            float[] angs = ScatterAngles(n);
            for (int i = 0; i < n; i++) MakeBead(IsEnemyCast ? mouth : RingAt(feet, angs[i], 0.75f), angs[i]);
        }
        Vector3[] start = new Vector3[beads.Count];
        for (int i = 0; i < beads.Count; i++) start[i] = beads[i].at;
        Vector3 from = IsEnemyCast ? mouth : feet;
        if (guardCircle != null) { guardCircle.RaiseWall(0.4f); guardCircle = null; }   // 発動：魔法陣の縁が立ち上がって壁に → 泡になる
        const float Rise = 0.36f;
        for (float t = 0f; t < Rise; t += Time.deltaTime)
        {
            float k = t / Rise, e = UiFx.OutBack(k);
            pos = SkillEffects.PosOf(self) + Vector3.up * 0.3f;
            Vector3 c = Vector3.LerpUnclamped(from, pos, Mathf.Min(1f, UiFx.OutCubic(k)));
            float grow = size * Mathf.LerpUnclamped(IsEnemyCast ? 0.15f : 0.3f, 1f, e);
            // ふくらむ時は縦に伸びてから横へ（ぷるん）
            float sx = grow * (1f - 0.12f * Mathf.Sin(k * Mathf.PI)), sy = grow * (1f + 0.12f * Mathf.Sin(k * Mathf.PI));
            PlaceFilm(film, c, sx, sy, k, t, 0f);
            if (chargeRing != null) chargeRing.color = SkillFx.A(color, 0.85f * (1f - k));
            for (int i = 0; i < beads.Count; i++)
            {
                float bk = Mathf.Clamp01((k - 0.08f * i) / Mathf.Max(0.2f, 1f - 0.08f * (n - 1)));
                Vector3 arc = Vector3.up * 0.25f * Mathf.Sin(bk * Mathf.PI);
                PlaceBead(beads[i], Vector3.Lerp(start[i], OnSurface(c, beads[i], sx, sy), UiFx.InOut(bk)) + arc, 1f);
            }
            if (IsEnemyCast && Random.value < 0.5f) SkillParticles.Burst(mouth, color, 2, 0.8f, 0.3f, 0.06f, -0.4f);
            yield return null;
        }
        if (chargeRing != null) { Destroy(chargeRing.gameObject); chargeRing = null; }

        // ── 守る間 ──
        //   膜はいつもぷるぷる揺れる。殴られると、殴られた方がへこんで（反対へ少しずれる）波紋が走り、そこに近い粒が割れる
        //   守りが減るほど膜は薄く小さく、虹も弱くなる。下から小さな泡がときどき湧いて昇る
        float t0 = Time.time, lastShield = amount, dent = 0f, fizz = 0f;
        Vector3 dentDir = Vector3.up;
        while (!broken && Time.time - t0 < lifetime && self != null && CasterAlive)
        {
            float age = Time.time - t0;
            float left = lifetime - age;
            float ratio = Mathf.Clamp01(st.Shield / Mathf.Max(1f, amount));
            pos = SkillEffects.PosOf(self) + Vector3.up * 0.3f;
            if (st.Shield < lastShield - 0.01f)
            {
                // 殴られた：一番近い相手の方から
                Transform hitter = NearestOpponent(3f);
                dentDir = hitter != null ? (hitter.position - pos).normalized : (Vector3)Random.insideUnitCircle.normalized;
                dent = 1f;
                SkillFx.Burst(pos + dentDir * size * 0.42f, 0.15f, 0.7f, SkillFx.A(Color.white, 0.9f), 0.18f, null, "Effect", 8);
                SkillFx.Burst(pos, size * 0.85f, size * 1.35f, SkillFx.A(Color.white, 0.45f), 0.28f, null, "Effect", 5);
                SkillParticles.Burst(pos + dentDir * size * 0.45f, color, 4, 1.2f, 0.25f, 0.05f, -0.6f);
            }
            lastShield = st.Shield;
            int want = Mathf.CeilToInt(ratio * n - 0.001f);
            while (beads.Count > Mathf.Max(0, want))
            {
                // 殴られた方に一番近い粒から割れる
                Bead pick = beads[0]; float best = -9f;
                foreach (Bead b in beads) { float dot = Vector3.Dot((b.at - pos).normalized, dentDir); if (dot > best) { best = dot; pick = b; } }
                PopBead(pick);
            }
            dent = Mathf.MoveTowards(dent, 0f, Time.deltaTime * 3.5f);
            float dk = Mathf.Sin(dent * Mathf.PI * 0.5f);
            // ぷるぷる（縦横を互い違いに）。残り 1 秒は細かく震える
            float wob = 0.05f * Mathf.Sin(age * 6.5f) + (left < 1f ? 0.03f * Mathf.Sin(age * 55f) : 0f);
            float baseD = size * Mathf.Lerp(0.72f, 1f, ratio);
            float sx = baseD * (1f + wob - 0.2f * dk * Mathf.Abs(dentDir.x));
            float sy = baseD * (1f - wob - 0.2f * dk * Mathf.Abs(dentDir.y));
            Vector3 c = pos - dentDir * 0.08f * dk + (left < 1f ? (Vector3)(Random.insideUnitCircle * 0.025f) : Vector3.zero);
            PlaceFilm(film, c, sx, sy, ratio, age, dk * 0.6f);
            // 粒：表面をゆっくり漂う（ばらばらの速さ・向き）
            foreach (Bead b in beads)
            {
                b.ang += b.spd * Time.deltaTime;
                PlaceBead(b, OnSurface(c, b, sx, sy) + new Vector3(0f, 0.02f * Mathf.Sin(age * 3f + b.ph), 0f), 1f);
            }
            // 下から小さな泡が湧いて昇る
            if ((fizz -= Time.deltaTime) <= 0f)
            {
                fizz = Random.Range(0.18f, 0.4f);
                StartCoroutine(Fizz(c + new Vector3(Random.Range(-0.25f, 0.25f) * sx, -sy * 0.38f, 0f)));
            }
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
        // 弾ける：ぷくっとふくらんで縦横に震え → 膜が破れて、小さな泡になって飛び散る → 水の波 → 押し戻す
        pos = self != null ? SkillEffects.PosOf(self) + Vector3.up * 0.3f : pos;
        for (float t = 0f; t < 0.1f; t += Time.deltaTime)
        {
            float k = t / 0.1f;
            float d = size * (1f + 0.3f * k);
            PlaceFilm(film, pos, d * (1f + 0.08f * Mathf.Sin(k * 40f)), d * (1f - 0.08f * Mathf.Sin(k * 40f)), 1f, t, k);
            yield return null;
        }
        DestroyFilm(film);
        for (int i = 0; i < 12; i++)
        {
            float a = i / 12f * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
            Vector3 dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            StartCoroutine(Droplet(pos + dir * size * 0.5f, dir * Random.Range(1.6f, 3.2f), Random.Range(0.1f, 0.22f)));
        }
        Pop(self, pos, radius, dmg, stun);
        active = false;
    }

    // 下から湧いて昇る小さな泡
    IEnumerator Fizz(Vector3 at)
    {
        SpriteRenderer r = SkillFx.Make("BubbleFizz", SkillFx.Ring, at, 0.1f, SkillFx.A(Color.Lerp(color, Color.white, 0.6f), 0.8f), "Effect", 7);
        float life = Random.Range(0.4f, 0.7f), sway = Random.value * 6f;
        for (float t = 0f; t < life && r != null; t += Time.deltaTime)
        {
            float k = t / life;
            r.transform.position = at + new Vector3(0.04f * Mathf.Sin(t * 12f + sway), 0.45f * k, 0f);
            SkillFx.SetDiameter(r, Mathf.Lerp(0.08f, 0.14f, k));
            r.color = SkillFx.A(r.color, 0.8f * (1f - k * k));
            yield return null;
        }
        if (r != null) Destroy(r.gameObject);
    }

    // 弾けて飛ぶ小さな泡：外へ飛んで落ちながら、最後にぷちっと割れる
    IEnumerator Droplet(Vector3 at, Vector3 v, float size)
    {
        SpriteRenderer r = SkillFx.Make("BubbleDrop", SkillFx.Ring, at, size, SkillFx.A(Color.Lerp(color, Color.white, 0.6f), 0.95f), "Effect", 9);
        float life = Random.Range(0.3f, 0.5f);
        Vector3 p = at;
        for (float t = 0f; t < life && r != null; t += Time.deltaTime)
        {
            v.y -= 6f * Time.deltaTime;
            v *= 1f - 2.5f * Time.deltaTime;
            p += v * Time.deltaTime;
            r.transform.position = p;
            yield return null;
        }
        if (r != null)
        {
            SkillFx.Burst(p, size * 0.5f, size * 1.8f, SkillFx.A(Color.white, 0.8f), 0.12f, null, "Effect", 9);
            Destroy(r.gameObject);
        }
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
