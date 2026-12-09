using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 狼：群猟（2026-11-18。遠吠えを作り直して改名。docs/CHAPTER1_SKILL_REDESIGN.md §4-3）常時・MP も CT も使わない
//   プレイヤー：武器が当たった敵に「爪の印」が付く（2 秒。当たるたびに延びる）。前に当てたのと別の武器が当たると印が 1 つ増える。
//     印 1 つにつき、その敵が受けるダメージが増える。Lv：1 つあたり +5/6/6/7/8%、印の上限 2/2/3/3/3（2026-12-08 下げた）。
//     Lv5：印が上限の敵を倒すと、いちばん近い敵へ印が 2 つ移る。何個付けても働くのは 1 つだけ（Lv がいちばん高い物）
//     演出：結晶の後ろに薄い月の輪がいつも出ている。敵の頭の上に青白い爪の跡（3 本の線）が印の数だけ並ぶ。
//           印が上限になった瞬間、狼の頭の影が上下からかみつく（牙の光・小さな揺れ）。Lv5 は狼の影が次の敵へ走る
//   敵（狼・雪狼・港の番犬）：魔法陣なし。範囲（3.0）の中の仲間（自分も入る）が、前とは別の者として続けて（3 秒以内に）プレイヤーに攻撃を当てると「連携」が 1 つたまる（上限 3）。
//     たまるたびに、自分と範囲の中の仲間の攻撃力が 1 つにつき +10%（4 秒。当たるたびに延びる）。3 秒あくと連携は 0 に戻る
//     演出：連携がたまった瞬間、狼が短く吠える構え → 狼から仲間へ青白い光の筋 → 仲間の体が青白く光る（§1-10 の強化の見せ方）
public class PackHuntSkill : SkillBase
{
    public override SkillChannel Channels => SkillChannel.Buff | SkillChannel.Status;
    public override bool IsPassive => true;
    protected override bool EnemyUsesCircle => false;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Howl;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => color;

    [Header("=== 群猟（プレイヤー）===")]
    [Tooltip("爪の印が残る秒数（当たるたびに延びる）")]
    public float markSeconds = 2f;
    [Tooltip("Lv5：印が上限の敵を倒した時、近くの敵へ移る印の数と、探す半径")]
    public int passMarks = 2;
    public float passRadius = 4f;
    [Header("=== 群猟（敵の狼）===")]
    [Tooltip("仲間を数える範囲")]
    public float packRadius = 3f;
    [Tooltip("続けて当てたと数える間（秒）")]
    public float chainWindow = 3f;
    [Tooltip("連携 1 つにつき増える攻撃力・上限・続く秒数")]
    public float powerPerStack = 0.1f;
    public int maxStacks = 3;
    public float buffSeconds = 4f;
    public Color color = new Color(0.65f, 0.8f, 1f, 0.9f);

    static readonly float[] PerMark = { 0.05f, 0.06f, 0.06f, 0.07f, 0.08f };
    static readonly int[] MarkCap = { 2, 2, 3, 3, 3 };   // ★ 2026-12-08 3/3/4/4/4 → 2/2/3/3/3（最大が強すぎた。Lv1 +10%・Lv5 +24%）
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;

    static readonly object MarkKey = new object();    // 敵に付く「受けるダメージ増」（1 体に 1 つ）
    static readonly object PackKey = new object();    // 敵の仲間に付く「攻撃力アップ」（何匹の狼からでも 1 つ）

    protected override void OnActivate() { }

    // ─────────── プレイヤー ───────────
    class Marked
    {
        public int count;
        public float until;
        public WeaponData last;
        public readonly List<SpriteRenderer> lines = new List<SpriteRenderer>();
        public int shown;
    }
    readonly Dictionary<EnemyController, Marked> marked = new Dictionary<EnemyController, Marked>();
    readonly List<EnemyController> gone = new List<EnemyController>();
    bool hookedPlayer, hookedEnemy;
    SpriteRenderer moonRing;

    bool IsPrimary
    {
        get
        {
            PackHuntSkill best = null;
            foreach (SkillBase b in PlayerSkills)
                if (b is PackHuntSkill h && h != null && (best == null || h.currentLevel > best.currentLevel)) best = h;
            return best == this;
        }
    }

    protected override void Update()
    {
        base.Update();
        if (caster == null) return;
        if (IsEnemyCast)
        {
            if (!hookedEnemy) { hookedEnemy = true; PlayerController.HitByEnemy += OnPlayerHit; }
            return;
        }
        if (!hookedPlayer)
        {
            hookedPlayer = true;
            BattleEvents.EnemyHitByPlayer += OnWeaponHit;
            EnemyController.AnyDied += OnEnemyDied;
        }
        UpdateMoon();
        UpdateMarks();
    }

    // 結晶の後ろの薄い月の輪（常時の印）
    void UpdateMoon()
    {
        bool want = CasterAlive && IsPrimary;
        if (!want) { if (moonRing != null) { Destroy(moonRing.gameObject); moonRing = null; } return; }
        if (moonRing == null)
            moonRing = SkillFx.Make("PackMoon", SkillFx.Ring, CasterPosition, 1.25f, SkillFx.A(color, 0f), "Effect", 1);
        moonRing.transform.position = CasterPosition + Vector3.up * 0.38f;
        moonRing.color = SkillFx.A(Color.Lerp(color, Color.white, 0.3f), 0.2f + 0.06f * Mathf.Sin(Time.time * 1.6f));
    }

    void OnWeaponHit(WeaponData source, EnemyController enemy)
    {
        if (!CasterAlive || !IsPrimary || enemy == null || enemy.IsDeadNow || enemy.isObjective) return;
        int cap = MarkCap[I(currentLevel)];
        if (!marked.TryGetValue(enemy, out Marked m)) { m = new Marked(); marked[enemy] = m; }
        if (m.count <= 0 || Time.time >= m.until) { m.count = 1; }
        else if (source != m.last && m.count < cap)
        {
            m.count++;
            if (m.count >= cap) Bite(enemy);
        }
        m.last = source;
        Apply(enemy, m);
    }

    void Apply(EnemyController enemy, Marked m)
    {
        m.until = Time.time + markSeconds;
        SkillStatus.Of(enemy).Keep(MarkKey, markSeconds, damageTaken: 1f + PerMark[I(currentLevel)] * m.count);
    }

    // 印の見た目：敵の頭の上に爪の跡（3 本の線）が印の数だけ並ぶ
    void UpdateMarks()
    {
        gone.Clear();
        foreach (KeyValuePair<EnemyController, Marked> kv in marked)
        {
            EnemyController e = kv.Key;
            Marked m = kv.Value;
            if (e == null || e.IsDeadNow || Time.time >= m.until) { gone.Add(e); continue; }
            if (m.shown != m.count)
            {
                while (m.lines.Count < m.count * 3)
                    m.lines.Add(SkillFx.Make("ClawMark", SkillFx.Glow, e.transform.position, 0.1f, SkillFx.A(color, 0f), "Effect", 14));
                if (m.count > m.shown)
                    SkillParticles.Burst(MarkPos(e, m.count - 1, m.count), Color.Lerp(color, Color.white, 0.5f), 5, 1.4f, 0.25f, 0.05f);
                m.shown = m.count;
            }
            float fade = Mathf.Clamp01((m.until - Time.time) / 0.4f);
            for (int i = 0; i < m.lines.Count; i++)
            {
                SpriteRenderer l = m.lines[i];
                if (l == null) continue;
                int mark = i / 3, line = i % 3;
                bool on = mark < m.count;
                Vector3 p = MarkPos(e, mark, m.count) + new Vector3((line - 1) * 0.055f, (line - 1) * -0.012f, 0f);
                l.transform.position = p;
                l.transform.rotation = Quaternion.Euler(0f, 0f, -22f);
                float native = l.sprite.bounds.size.x;
                l.transform.localScale = new Vector3(0.035f / native, 0.2f / native, 1f);
                l.color = SkillFx.A(Color.Lerp(color, Color.white, 0.45f), on ? 0.95f * fade : 0f);
            }
        }
        foreach (EnemyController e in gone)
        {
            if (marked.TryGetValue(e, out Marked m)) Clear(m);
            marked.Remove(e);
        }
    }
    static Vector3 MarkPos(EnemyController e, int index, int count) =>
        e.transform.position + new Vector3((index - (count - 1) * 0.5f) * 0.24f, 0.62f, 0f);
    static void Clear(Marked m)
    {
        foreach (SpriteRenderer l in m.lines) if (l != null) Destroy(l.gameObject);
        m.lines.Clear();
    }

    // 印が上限になった瞬間：狼の頭の影が上下からかみつく
    void Bite(EnemyController enemy)
    {
        StartCoroutine(BiteFx(enemy));
        CameraShake.Shake(0.05f, 0.12f);
        Sound.Play(Sound.SkillAuto, 0.6f);
    }
    IEnumerator BiteFx(EnemyController enemy)
    {
        Color shadow = new Color(0.12f, 0.18f, 0.35f, 0.75f);
        SpriteRenderer up = SkillFx.Make("PackJawUp", SkillFx.Glow, enemy.transform.position, 0.9f, shadow, "Effect", 12);
        SpriteRenderer down = SkillFx.Make("PackJawDown", SkillFx.Glow, enemy.transform.position, 0.9f, shadow, "Effect", 12);
        const float T = 0.14f;
        Vector3 pos = enemy.transform.position;
        for (float t = 0f; t < T; t += Time.deltaTime)
        {
            if (enemy != null) pos = enemy.transform.position;
            float k = t / T;
            float gap = Mathf.Lerp(0.75f, 0.08f, k * k);
            Jaw(up, pos + Vector3.up * (0.1f + gap), k);
            Jaw(down, pos + Vector3.up * (0.1f - gap), k);
            yield return null;
        }
        Destroy(up.gameObject); Destroy(down.gameObject);
        // かみ合った瞬間：牙の光と青白い輪
        Color fang = Color.Lerp(color, Color.white, 0.7f);
        for (int i = -2; i <= 2; i++)
        {
            Vector3 c = pos + new Vector3(i * 0.13f, 0.1f, 0f);
            SkillFx.Beam(c + Vector3.up * 0.22f, c + Vector3.down * 0.02f, fang, 0.18f, 0.07f);
            SkillFx.Beam(c + new Vector3(0.065f, -0.22f, 0f), c + new Vector3(0.065f, 0.02f, 0f), fang, 0.18f, 0.07f);
        }
        SkillFx.Burst(pos + Vector3.up * 0.1f, 0.3f, 1.5f, SkillFx.A(color, 0.8f), 0.25f);
        SkillParticles.Burst(pos + Vector3.up * 0.1f, fang, 10, 2.4f, 0.35f, 0.07f);
    }
    static void Jaw(SpriteRenderer sr, Vector3 pos, float k)
    {
        if (sr == null) return;
        sr.transform.position = pos;
        float native = sr.sprite.bounds.size.x;
        sr.transform.localScale = new Vector3(0.95f / native, 0.4f / native, 1f);
        Color c = sr.color; c.a = 0.75f * Mathf.Clamp01(k * 3f); sr.color = c;
    }

    // Lv5：印が上限の敵を倒すと、いちばん近い敵へ印が移る
    void OnEnemyDied(EnemyController dead)
    {
        if (dead == null || !marked.TryGetValue(dead, out Marked m)) return;
        int cap = MarkCap[I(currentLevel)];
        bool full = m.count >= cap && Time.time < m.until;
        WeaponData last = m.last;
        Clear(m);
        marked.Remove(dead);
        if (!full || currentLevel < 5 || !CasterAlive || !IsPrimary) return;
        Vector3 from = dead.transform.position;
        EnemyController next = null;
        float best = float.MaxValue;
        foreach (Component c in SkillEffects.OpponentsIn(caster, from, passRadius))
        {
            EnemyController e = c as EnemyController;
            if (e == null || e == dead || e.IsDeadNow || e.isObjective) continue;
            float d = (e.transform.position - from).sqrMagnitude;
            if (d < best) { best = d; next = e; }
        }
        if (next != null) StartCoroutine(PassFx(from, next, last));
    }
    // 狼の影が次の敵へ走る → 着いたら印が付く
    IEnumerator PassFx(Vector3 from, EnemyController to, WeaponData last)
    {
        SpriteRenderer wolf = SkillFx.Make("PackShadow", SkillFx.Glow, from, 0.5f, new Color(0.15f, 0.22f, 0.42f, 0.85f), "Effect", 12);
        const float T = 0.22f;
        for (float t = 0f; t < T && to != null; t += Time.deltaTime)
        {
            float k = t / T;
            Vector3 p = Vector3.Lerp(from, to.transform.position, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.25f;
            wolf.transform.position = p;
            Vector3 dir = to.transform.position - from;
            wolf.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            float native = wolf.sprite.bounds.size.x;
            wolf.transform.localScale = new Vector3(0.6f / native, 0.26f / native, 1f);
            SkillFx.Afterimage(wolf, 0.4f, 0.18f, color);
            yield return null;
        }
        Destroy(wolf.gameObject);
        if (to == null || to.IsDeadNow || !CasterAlive) yield break;
        int cap = MarkCap[I(currentLevel)];
        if (!marked.TryGetValue(to, out Marked m)) { m = new Marked(); marked[to] = m; }
        int before = Time.time < m.until ? m.count : 0;
        m.count = Mathf.Min(cap, Mathf.Max(before, passMarks));
        if (m.last == null) m.last = last;
        Apply(to, m);
        SkillFx.Burst(to.transform.position + Vector3.up * 0.2f, 0.3f, 1.2f, SkillFx.A(color, 0.8f), 0.25f);
        SkillParticles.Burst(to.transform.position + Vector3.up * 0.2f, Color.Lerp(color, Color.white, 0.5f), 8, 2f, 0.3f, 0.06f);
    }

    // ─────────── 敵（狼）───────────
    EnemyController lastHitter;
    float lastHitTime = -99f;
    int stacks;

    void OnPlayerHit(EnemyController attacker)
    {
        EnemyController me = caster is EnemySkillCaster ec ? ec.Enemy : null;
        if (me == null || me.IsDeadNow || attacker == null) return;
        if (attacker != me && (attacker.transform.position - me.transform.position).sqrMagnitude > packRadius * packRadius) return;
        bool chained = Time.time - lastHitTime <= chainWindow;
        if (!chained) stacks = 0;
        bool gained = false;
        if (chained && lastHitter != null && attacker != lastHitter && stacks < maxStacks) { stacks++; gained = true; }
        lastHitter = attacker;
        lastHitTime = Time.time;
        if (stacks <= 0) return;
        // 自分と範囲の中の仲間の攻撃力を上げる（当たるたびに延びる）
        List<Component> pack = SkillEffects.AlliesIn(caster, me.transform.position, packRadius);
        if (!pack.Contains(me)) pack.Add(me);
        float power = 1f + powerPerStack * stacks;
        Vector3 from = me.transform.position + Vector3.up * 0.3f;
        foreach (Component c in pack)
        {
            EnemyController ally = c as EnemyController;
            if (ally == null || ally.IsDeadNow) continue;
            SkillStatus.Of(ally).Keep(PackKey, buffSeconds, power: power, color: color);
            if (!gained) continue;
            Vector3 to = ally.transform.position + Vector3.up * 0.25f;
            if (ally != me) SkillFx.Beam(from, to, SkillFx.A(color, 0.8f), 0.25f, 0.1f);
            SkillFx.Burst(to, 0.3f, 0.9f + 0.15f * stacks, SkillFx.A(color, 0.7f), 0.3f, SkillFx.Glow);
        }
        if (!gained) return;
        EnemyPartsVisual parts = me.GetComponent<EnemyPartsVisual>();
        if (parts != null) parts.PlaySkillPose(EnemyPartsVisual.SkillPose.Howl, 0.35f, from + Vector3.up * 3f);
        SkillFx.Burst(from, 0.4f, 1.2f + 0.5f * stacks, SkillFx.A(color, 0.6f), 0.35f);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (hookedPlayer) { BattleEvents.EnemyHitByPlayer -= OnWeaponHit; EnemyController.AnyDied -= OnEnemyDied; }
        if (hookedEnemy) PlayerController.HitByEnemy -= OnPlayerHit;
        foreach (Marked m in marked.Values) Clear(m);
        marked.Clear();
        if (moonRing != null) Destroy(moonRing.gameObject);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        o.Add(("爪の印", $"武器が当たった敵に付く（{Sec(markSeconds)}・当たるたびに延びる）"));
        o.Add(("増える時", "前と別の武器が当たる"));
        o.Add(("印1つにつき", "敵が受けるダメージ +" + Pct(PerMark[i])));
        o.Add(("印の上限", $"{MarkCap[i]}つ（最大 +{Pct(PerMark[i] * MarkCap[i])}）"));
        if (level >= 5) o.Add(("Lv5", $"印が上限の敵を倒すと、近くの敵へ印が{passMarks}つ移る"));
    }

    public override bool Preview(SkillLevelData lv, int level, float maxHP, out Outcome o)
    {
        o = Neutral;
        int i = I(level);
        o.power = 1f + PerMark[i] * MarkCap[i];
        return true;
    }
}
