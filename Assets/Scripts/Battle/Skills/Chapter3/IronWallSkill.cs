using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 3章：鉄壁（古参の盾持ち。2026-11-16 作り直し：docs/CHAPTER3_SKILL_REDESIGN.md §4）常時・型B「近接の一撃を受け止めて押し返す」
//   「構え」が残っている時に近接の攻撃を受けると、盾で受け止めてダメージが減る。殴った敵は約 2.0（武器の輪の外）まで押し返されてすくむ。
//   中ボス・ボスは押し返されず、すくみ半分。構えは 1 つずつ戻る。遠距離の弾とスキルには効かない。返すダメージは無い。
//   Lv：構え 1/1/2/2/2、戻る時間 6/5.5/5.5/5/5 秒、受けるダメージ ×0.5/0.5/0.5/0.4/0.4、すくみ 1.0/1.2/1.2/1.2/1.2 秒。Lv5 ぶつけ：押し返された敵が別の敵にぶつかると、その敵も 0.5 秒すくむ
//   演出：結晶の横に鉄色の六角の盾の紋（構えの数）→ 殴られる瞬間に紋が殴られた側へ動いて六角の盾の壁に広がる（文字の輪）→ 重い金属音・火花・ヒットストップ、壁が前へ押し出され敵がすべる
//         → 壁が六角のかけらに割れる → 戻る：六角の線が少しずつ描かれ、描き終わると一度光って紋が浮かぶ
//   敵（古参の盾持ち）：横に盾の紋（構えがある時だけ）。構えがある時にプレイヤーの近接の武器が当たると、その一撃は半分、その武器は 0.6 秒はじかれて止まる。構えは 7 秒で戻る
public class IronWallSkill : SkillBase
{
    public override SkillChannel Channels => SkillChannel.Buff | SkillChannel.Status;
    public override bool IsPassive => true;
    protected override Color SkillColor => color;

    [Header("=== 鉄壁 ===")]
    [Tooltip("押し返す先（結晶からの距離。武器の輪の外）")]
    public float pushTo = 2.0f;
    [Tooltip("Lv5 ぶつけ：ぶつかったと見なす距離と、すくみの秒数")]
    public float bumpRadius = 0.45f;
    public float bumpStun = 0.5f;
    [Tooltip("敵（古参の盾持ち）：受けるダメージ・武器が止まる秒数・構えが戻る秒数")]
    public float enemyTaken = 0.5f;
    public float enemyFreeze = 0.6f;
    public float enemyRegen = 7f;
    public Color color = new Color(0.75f, 0.82f, 0.9f, 0.85f);

    static readonly int[] Stances = { 1, 1, 2, 2, 2 };
    static readonly float[] Regen = { 6f, 5.5f, 5.5f, 5f, 5f };
    static readonly float[] TakenMul = { 0.5f, 0.5f, 0.5f, 0.4f, 0.4f };
    static readonly float[] StunSec = { 1.0f, 1.2f, 1.2f, 1.2f, 1.2f };
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;

    int MaxStances => IsEnemyCast ? 1 : Stances[I(currentLevel)];
    float RegenTime => IsEnemyCast ? enemyRegen : Regen[I(currentLevel)];

    Component Self => caster is EnemySkillCaster ec ? (Component)ec.Enemy : caster is PlayerSkillCaster pc ? pc.Player : null;
    SkillStatus st;
    SkillStatus.IncomingFilter filter;
    int stances = -1;
    float regen;          // 次の構えが戻るまでの進み（0〜1）
    float flashUntil;

    // 紋（構えの枠ごと）：六角の辺 6 本＋中の紋
    class Mark { public SpriteRenderer core; public SpriteRenderer[] edges = new SpriteRenderer[6]; public Vector3 pos; public float busyUntil; }
    readonly List<Mark> marks = new List<Mark>();

    protected override void Update()
    {
        base.Update();
        if (!CasterAlive) { ShowMarks(false); return; }
        Component self = Self;
        if (self == null) return;
        if (stances < 0) stances = MaxStances;
        if (st == null)
        {
            st = SkillStatus.Of(self);
            filter = Catch;
            st.AddFilter(filter);
        }
        if (stances < MaxStances)
        {
            regen += Time.deltaTime / Mathf.Max(0.1f, RegenTime);
            if (regen >= 1f)
            {
                regen = 0f; stances++;
                flashUntil = Time.time + 0.25f;
                Vector3 mp = MarkPos(stances - 1);
                SkillFx.Burst(mp, 0.15f, 0.7f, SkillFx.A(Color.white, 0.9f), 0.25f, SkillFx.Glow, "Effect", 13);
                if (!IsEnemyCast) Sound.PlayFirst("iron_wall_ready", Sound.Block, 0.35f);
            }
        }
        else regen = 0f;
        DrawMarks();
    }

    // ─── 受け止め（受けるダメージの関所）───
    float Catch(float damage, bool pierce)
    {
        if (pierce || damage <= 0f || stances <= 0 || !CasterAlive) return damage;
        if (HitContext.kind != HitContext.Kind.Melee) return damage;   // 弾とスキルには効かない
        stances--;
        Vector3 pos = CasterPosition;
        Component self0 = Self;
        if (IsEnemyCast)
        {
            // 敵：その一撃は半分、その武器ははじかれて止まる（ダメージは返さない）
            WeaponBase w = HitContext.weapon;
            Vector3 from = w != null ? w.transform.position : (PlayerController.Current != null ? PlayerController.Current.transform.position : pos + Vector3.down);
            if (w != null) w.Freeze(enemyFreeze);
            EnemyPartsVisual pv = (self0 != null) ? self0.GetComponent<EnemyPartsVisual>() : null;   // ★ 2026-12-23 腰を落として踏ん張る
            if (pv != null) pv.PlaySkillPose(EnemyPartsVisual.SkillPose.Brace, 0.35f, from);
            StartCoroutine(WallFx(pos, Dir(from - pos), 0.9f, false));
            return damage * enemyTaken;
        }
        EnemyController e = HitContext.attacker as EnemyController;
        Vector3 ep = e != null ? e.transform.position : pos + Vector3.up;
        Vector3 dir = Dir(ep - pos);
        StartCoroutine(WallFx(pos, dir, 1.3f, true));
        if (e != null && !e.IsDeadNow)
        {
            bool big = SkillEffects.IsElite(e) || SkillEffects.IsBoss(e);
            float sec = StunSec[I(currentLevel)];
            SkillEffects.Stun(caster, e, big && !SkillEffects.IsBoss(e) ? sec * 0.5f : sec);   // ボスは共通の入口で半分になる
            if (!big) StartCoroutine(Slide(e, dir));
        }
        MoveMarkToward(stances, pos + dir * 0.45f);
        return damage * TakenMul[I(currentLevel)];
    }

    static Vector3 Dir(Vector3 v) { v.z = 0f; return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.up; }

    // 殴った敵が地面をすべって、結晶から pushTo の所まで飛ばされる。Lv5：途中で別の敵にぶつかると、その敵もすくむ
    IEnumerator Slide(EnemyController e, Vector3 dir)
    {
        yield return new WaitForSeconds(0.1f);   // 盾の壁が広がってから押し出す
        if (e == null || e.IsDeadNow || !CasterAlive) yield break;
        Vector3 center = CasterPosition;
        Vector3 start = e.transform.position;
        float d = Vector2.Distance(center, start);
        if (d >= pushTo) yield break;
        Vector3 goal = center + dir * pushTo; goal.z = start.z;
        List<EnemyController> bumped = new List<EnemyController>();
        const float time = 0.22f;
        float t = 0f, nextDust = 0f;
        while (t < time && e != null && !e.IsDeadNow)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / time);
            k = 1f - (1f - k) * (1f - k);   // 初めが速く、止まり際がゆっくり
            e.transform.position = Vector3.Lerp(start, goal, k);
            if (t >= nextDust)
            {
                nextDust = t + 0.04f;
                SkillParticles.Burst(e.transform.position + Vector3.down * 0.15f, new Color(0.8f, 0.78f, 0.72f, 0.7f), 2, 0.8f, 0.35f, 0.1f, 0f);
            }
            if (currentLevel >= 5)
            {
                Vector3 p = e.transform.position;
                for (int i = EnemyController.Active.Count - 1; i >= 0; i--)
                {
                    EnemyController o = EnemyController.Active[i];
                    if (o == null || o == e || o.IsDeadNow || bumped.Contains(o)) continue;
                    if (Vector2.Distance(p, o.transform.position) > bumpRadius) continue;
                    bumped.Add(o);
                    SkillEffects.Stun(caster, o, bumpStun);
                    Vector3 mid = (p + o.transform.position) * 0.5f;
                    SkillFx.Burst(mid, 0.2f, 0.9f, SkillFx.A(color, 0.9f), 0.2f, null, "Effect", 12);
                    SkillParticles.Burst(mid, Color.white, 6, 2.5f, 0.3f, 0.08f, 0f);
                    Sound.Play(Sound.EnemyHit, 0.5f);
                }
            }
            yield return null;
        }
    }

    // 盾の壁：広がる（0〜0.1 秒）→ 金属音・火花・ヒットストップ、前へ押し出す（0.1〜0.3 秒）→ 六角のかけらに割れる
    IEnumerator WallFx(Vector3 origin, Vector3 dir, float size, bool pushOut)
    {
        Vector3 at = origin + dir * 0.45f + Vector3.up * 0.25f;
        float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        SpriteRenderer wall = SkillFx.Make("IronWall", MagicCircleTextures.Get(MagicCircleTextures.Style.Hex, MagicCircleTextures.Layer.Middle), at, 0.2f, SkillFx.A(color, 0.6f), "Effect", 12);
        SpriteRenderer rune = SkillFx.Make("IronWallRune", MagicCircleTextures.Get(MagicCircleTextures.Style.Rune, MagicCircleTextures.Layer.Outer), at, 0.2f, SkillFx.A(Color.white, 0.85f), "Effect", 13);
        SpriteRenderer glow = SkillFx.Make("IronWallGlow", SkillFx.Glow, at, 0.2f, SkillFx.A(color, 0.35f), "Effect", 11);
        float t = 0f;
        while (t < 0.1f)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / 0.1f);
            float dia = Mathf.Lerp(0.2f, size, 1f - (1f - k) * (1f - k));
            Place(wall, at, dia, ang); Place(rune, at, dia * 0.8f, ang + k * 60f); Place(glow, at, dia * 1.3f, 0f);
            yield return null;
        }
        // 受け止めた
        Sound.PlayFirst("iron_wall", Sound.Block, 1f);
        Sound.Play(Sound.EnemyHitCrit, 0.55f);
        Vector3 hit = at + dir * 0.3f;
        SkillParticles.Burst(hit, new Color(1f, 0.9f, 0.6f), 16, 5f, 0.3f, 0.09f, 0f);
        SkillParticles.Burst(hit, Color.white, 8, 3f, 0.25f, 0.07f, 0f);
        SkillFx.Burst(hit, 0.2f, size * 1.1f, SkillFx.A(Color.white, 0.9f), 0.15f, null, "Effect", 14);
        CameraShake.Shake(0.08f, 0.14f);
        if (!IsEnemyCast)
        {
            PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
            if (crystal != null) crystal.Shake(0.05f, 0.12f);
        }
        if (wall != null) wall.color = SkillFx.A(Color.white, 0.95f);
        yield return HitStop(0.06f);
        t = 0f;
        float reach = pushOut ? 0.5f : 0.15f;
        while (t < 0.2f)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / 0.2f);
            Vector3 p = at + dir * reach * (1f - (1f - k) * (1f - k));
            if (wall != null) wall.color = SkillFx.A(Color.Lerp(Color.white, color, k), 0.75f);
            Place(wall, p, size * (1f + 0.1f * k), ang); Place(rune, p, size * 0.8f, ang + 60f + k * 40f); Place(glow, p, size * 1.4f, 0f);
            yield return null;
        }
        Vector3 end = at + dir * reach;
        SkillBreakFx.Shatter(end, color, size);
        SkillParticles.Burst(end, color, 10, 2.2f, 0.4f, 0.11f, 0.6f);
        if (wall != null) Destroy(wall.gameObject);
        if (rune != null) Destroy(rune.gameObject);
        if (glow != null) Destroy(glow.gameObject);
    }

    static void Place(SpriteRenderer sr, Vector3 pos, float diameter, float angle)
    {
        if (sr == null) return;
        sr.transform.position = pos;
        sr.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        SkillFx.SetDiameter(sr, diameter);
    }

    IEnumerator HitStop(float seconds)
    {
        object stop = new object();
        SlowMotion.Request(stop, 0.05f);
        yield return new WaitForSecondsRealtime(seconds);
        SlowMotion.Release(stop);
    }

    // ─── 紋 ───
    Vector3 MarkPos(int slot)
    {
        Vector3 c = CasterPosition;
        float bob = 0.04f * Mathf.Sin(Time.time * 1.6f + slot * 2.1f);
        float sway = 0.05f * Mathf.Sin(Time.time * 0.9f + slot * 1.3f);
        if (IsEnemyCast) return c + new Vector3(0.48f + sway, 0.45f + bob, 0f);
        return c + new Vector3((slot % 2 == 0 ? 0.6f : -0.6f) + sway, 0.55f + bob, 0f);
    }

    // 殴られた瞬間：使った紋が殴られた側へすっと動く（少しの間だけ）
    void MoveMarkToward(int slot, Vector3 to)
    {
        if (slot < 0 || slot >= marks.Count) return;
        marks[slot].pos = to;
        marks[slot].busyUntil = Time.time + 0.12f;
    }

    void ShowMarks(bool on)
    {
        foreach (Mark m in marks)
        {
            if (m.core != null) m.core.enabled = on;
            foreach (SpriteRenderer e in m.edges) if (e != null) e.enabled = on;
        }
    }

    void DrawMarks()
    {
        int max = MaxStances;
        while (marks.Count < max)
        {
            Mark m = new Mark();
            m.pos = MarkPos(marks.Count);
            m.core = SkillFx.Make("IronWallMark", MagicCircleTextures.Get(MagicCircleTextures.Style.Hex, MagicCircleTextures.Layer.Core), m.pos, 0.2f, SkillFx.A(color, 0f), "Effect", 11);
            for (int i = 0; i < 6; i++) m.edges[i] = SkillFx.Make("IronWallEdge", SkillFx.Glow, m.pos, 0.05f, SkillFx.A(color, 0f), "Effect", 11);
            marks.Add(m);
        }
        const float r = 0.15f;                                  // 六角の大きさ（中心から角まで）
        float side = r;                                         // 正六角形の辺の長さ＝外接円の半径
        float apothem = r * 0.866f;
        bool flash = Time.time < flashUntil;
        for (int s = 0; s < marks.Count; s++)
        {
            Mark m = marks[s];
            bool held = s < stances;
            bool drawing = s == stances && s < max && !IsEnemyCast;   // 敵は構えがある時だけ見せる
            float progress = held ? 1f : drawing ? regen : 0f;
            if (Time.time >= m.busyUntil) m.pos = Vector3.Lerp(m.pos, MarkPos(s), 1f - Mathf.Exp(-12f * Time.deltaTime));
            float a = held ? 0.85f : 0.6f;
            if (m.core != null)
            {
                m.core.enabled = held;
                m.core.transform.position = m.pos;
                m.core.transform.rotation = Quaternion.Euler(0f, 0f, Time.time * 20f);
                m.core.color = flash && s == stances - 1 ? SkillFx.A(Color.white, 1f) : SkillFx.A(color, a);
                SkillFx.SetDiameter(m.core, flash && s == stances - 1 ? 0.3f : 0.22f);
            }
            for (int i = 0; i < 6; i++)
            {
                SpriteRenderer e = m.edges[i];
                if (e == null) continue;
                float part = Mathf.Clamp01(progress * 6f - i);   // この辺がどこまで描けたか
                e.enabled = part > 0.01f;
                if (!e.enabled) continue;
                float mid = (90f - 60f * i) * Mathf.Deg2Rad;     // 上の辺から時計回りに描く
                Vector3 n = new Vector3(Mathf.Cos(mid), Mathf.Sin(mid), 0f);
                Vector3 along = new Vector3(n.y, -n.x, 0f);
                float len = side * part;
                e.transform.position = m.pos + n * apothem + along * (len - side) * 0.5f;
                e.transform.rotation = Quaternion.Euler(0f, 0f, mid * Mathf.Rad2Deg);
                float native = e.sprite.bounds.size.x;
                e.transform.localScale = new Vector3(0.035f / native, Mathf.Max(0.01f, len) / native, 1f);
                e.color = flash && s == stances - 1 ? SkillFx.A(Color.white, 1f) : SkillFx.A(color, a);
            }
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (st != null && filter != null) st.RemoveFilter(filter);
        foreach (Mark m in marks)
        {
            if (m.core != null) Destroy(m.core.gameObject);
            foreach (SpriteRenderer e in m.edges) if (e != null) Destroy(e.gameObject);
        }
        marks.Clear();
    }

    protected override void OnActivate() { }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        o.Add(("発動", "常に（構えがある時に近接の攻撃を受けた時）"));
        o.Add(("構え", $"{Stances[i]}つ（{Sec(Regen[i])}で1つ戻る）"));
        o.Add(("受けるダメージ", Mul(TakenMul[i])));
        o.Add(("押し返し", $"武器の輪の外へ。すくみ {Sec(StunSec[i])}（中ボス・ボスは押されず、すくみ半分）"));
        if (level >= 5) o.Add(("ぶつけ", $"押し返された敵が別の敵にぶつかると、その敵も {Sec(bumpStun)} すくむ"));
    }

    public override bool Preview(SkillLevelData lv, int level, float maxHP, out Outcome o)
    {
        o = Neutral; o.taken = TakenMul[I(level)]; return true;
    }
}
