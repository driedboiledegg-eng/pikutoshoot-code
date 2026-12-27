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
// ★ 2026-12-14 演出の見直し（見えにくかった物を、はっきりしたドットの棒で描き直す。効き目は前のまま）：
//   ぼんやりした光の絵（Glow）を細く伸ばした爪の跡・あご・影は、ほとんど見えていなかった（荒熊・祈りの灯と同じ）。
//   爪の印：濃い紺の縁取りの上に青白い爪の線 3 本。付く時は上から一瞬で引かれる（裂く）。
//   上限：上あご・下あご（紺の弧と白い牙 4 本ずつ）が上下からかみ合う → 白く光る・粒・小さな揺れ。
//   Lv5：紺の狼の影が足あとを残して次の敵へ走る。敵（狼）：仲間へ伸びる光の筋を、はっきりした棒に
// ★ 2026-12-14 その 2（開発者「かなり高頻度で発動するスキルなので、演出は控える」「群猟のアイコンを、デバフとして相手に表示」
//   「最初にその敵に付与される時のみ、狼の顔（熊と同じ感じ）が敵に重なるように表示」）：
//   頭の上の爪の印と、上限のかみつきはやめた。印が付いている間は、敵の状態の印の列に群猟のアイコンが出る（StatusIcons の PackMark。
//   受けるダメージが増える印は、群猟の分だけなら出さない）。その敵に初めて印が付いた時だけ、狼の顔の紋（WolfCrestFx）が敵に重なって一瞬出る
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
        public readonly List<SpriteRenderer> lines = new List<SpriteRenderer>();   // ★ 2026-12-14 1 本につき 2 枚（縁取り・芯）
        public readonly List<float> born = new List<float>();                      // 印ごとの付いた時刻（裂く動き）
        public int shown;
    }
    readonly Dictionary<EnemyController, Marked> marked = new Dictionary<EnemyController, Marked>();
    readonly List<EnemyController> gone = new List<EnemyController>();
    bool hookedPlayer, hookedEnemy;
    readonly HashSet<EnemyController> seen = new HashSet<EnemyController>();   // ★ 2026-12-14 狼の顔を出した敵（初めての時だけ）
    // ★ 2026-12-14 状態の印（StatusIcons）用：印が付いているか・群猟の分の受けるダメージの倍率・アイコン
    static PackHuntSkill primary;
    public static Sprite IconSprite => primary != null && primary.skillData != null ? primary.skillData.iconSprite : null;
    public static bool IsMarked(EnemyController e) => primary != null && e != null && primary.marked.TryGetValue(e, out Marked m) && m.count > 0 && Time.time < m.until;
    // ★ 2026-12-15 朝露の祈り（敵の巫女）が印を洗い流す
    public static void ClearMark(EnemyController e)
    {
        if (primary == null || e == null || !primary.marked.TryGetValue(e, out Marked m)) return;
        Clear(m);
        primary.marked.Remove(e);
    }
    public static float MarkMul(EnemyController e) => IsMarked(e) ? 1f + PerMark[I(primary.currentLevel)] * primary.marked[e].count : 1f;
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
        if (IsPrimary) primary = this; else if (primary == this) primary = null;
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
        else if (source != m.last && m.count < cap) m.count++;   // ★ 2026-12-14 上限のかみつきはやめた（高頻度なので）
        if (seen.Add(enemy)) ShowCrest(enemy);   // 初めて印が付いた時だけ、狼の顔
        m.last = source;
        Apply(enemy, m);
    }

    void Apply(EnemyController enemy, Marked m)
    {
        m.until = Time.time + markSeconds;
        SkillStatus.Of(enemy).Keep(MarkKey, markSeconds, damageTaken: 1f + PerMark[I(currentLevel)] * m.count);
    }

    // ★ 2026-12-14 初めて印が付いた敵に、狼の顔の紋を重ねる
    void ShowCrest(EnemyController enemy)
    {
        Collider2D col = enemy.GetComponent<Collider2D>();
        float h = col != null ? col.bounds.size.y : 0.8f;
        float size = Mathf.Clamp(h * 1.15f, 0.8f, 1.8f);
        Vector3 off = col != null ? col.bounds.center - enemy.transform.position : Vector3.up * 0.3f;
        WolfCrestFx.Spawn(enemy.transform, off, size, color);
    }

    // 印の見た目：★ 2026-12-14 頭の上の爪の印はやめ、状態の印の列のアイコンにした（ここは時間切れの片付けだけ）
    void UpdateMarks()
    {
        gone.Clear();
        foreach (KeyValuePair<EnemyController, Marked> kv in marked)
        {
            EnemyController e = kv.Key;
            Marked m = kv.Value;
            if (e == null || e.IsDeadNow || Time.time >= m.until) { gone.Add(e); continue; }
            if (false)
            {
                while (m.lines.Count < m.count * 6)
                {
                    bool edge = m.lines.Count % 2 == 0;
                    m.lines.Add(SkillFx.Make(edge ? "ClawEdge" : "ClawMark", SkillFx.Square, e.transform.position, 0.1f, SkillFx.A(edge ? ClawEdge : color, 0f), "Effect", edge ? 14 : 15));
                }
                while (m.born.Count < m.count) m.born.Add(Time.time);
                if (m.count > m.shown)
                    SkillParticles.Burst(MarkPos(e, m.count - 1, m.count), Color.Lerp(color, Color.white, 0.5f), 5, 1.4f, 0.25f, 0.05f);
                m.shown = m.count;
            }
            float fade = Mathf.Clamp01((m.until - Time.time) / 0.4f);
            if (m.lines.Count == 0) continue;
            for (int i = 0; i < m.lines.Count; i++)
            {
                SpriteRenderer l = m.lines[i];
                if (l == null) continue;
                bool edge = i % 2 == 0;
                int j = i / 2, mark = j / 3, line = j % 3;
                bool on = mark < m.count;
                float since = mark < m.born.Count ? Time.time - m.born[mark] : 1f;
                float draw = Mathf.Clamp01((since - line * 0.025f) / 0.07f);   // 上から一瞬で引かれる（3 本ずれて）
                float len = 0.26f * draw;
                Vector3 top = MarkPos(e, mark, m.count) + new Vector3((line - 1) * 0.075f + 0.05f, 0.13f, 0f);
                Vector3 dir = Quaternion.Euler(0f, 0f, -22f) * Vector3.down;
                l.transform.position = top + dir * (len * 0.5f);
                l.transform.rotation = Quaternion.Euler(0f, 0f, -22f);
                float native = l.sprite.bounds.size.x;
                float w = edge ? 0.085f : 0.045f;
                l.transform.localScale = new Vector3(w / native, Mathf.Max(0.001f, len + (edge ? 0.04f : 0f)) / native, 1f);
                Color c = edge ? ClawEdge : Color.Lerp(color, Color.white, since < 0.12f ? 0.9f : 0.45f);
                l.color = SkillFx.A(c, on ? (edge ? 0.85f : 1f) * fade : 0f);
            }
        }
        foreach (EnemyController e in gone)
        {
            if (marked.TryGetValue(e, out Marked m)) Clear(m);
            marked.Remove(e);
        }
    }
    static Vector3 MarkPos(EnemyController e, int index, int count) =>
        e.transform.position + new Vector3((index - (count - 1) * 0.5f) * 0.34f, 0.66f, 0f);
    static readonly Color ClawEdge = new Color(0.08f, 0.1f, 0.25f, 1f);
    static readonly Color JawColor = new Color(0.1f, 0.14f, 0.32f, 0.95f);
    static void Clear(Marked m)
    {
        foreach (SpriteRenderer l in m.lines) if (l != null) Destroy(l.gameObject);
        m.lines.Clear();
        m.born.Clear();
        m.shown = 0;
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
        // ★ 2026-12-14 上あご・下あご：紺の弧（棒）と白い牙 4 本ずつ（ひし形）が、上下からかみ合う
        List<SpriteRenderer> up = Jaw(true), down = Jaw(false);
        const float T = 0.16f;
        Vector3 pos = enemy.transform.position;
        for (float t = 0f; t < T + 0.12f; t += Time.deltaTime)
        {
            if (enemy != null) pos = enemy.transform.position;
            float k = Mathf.Clamp01(t / T);
            float gap = Mathf.Lerp(0.7f, 0.02f, k * k);
            float a = t < 0.05f ? t / 0.05f : t > T ? 1f - (t - T) / 0.12f : 1f;
            PlaceJaw(up, pos + Vector3.up * (0.15f + gap), true, a);
            PlaceJaw(down, pos + Vector3.up * (0.15f - gap), false, a);
            yield return null;
        }
        foreach (SpriteRenderer r in up) if (r != null) Destroy(r.gameObject);
        foreach (SpriteRenderer r in down) if (r != null) Destroy(r.gameObject);
        // かみ合った瞬間：白く光る・青白い輪・粒
        Color fang = Color.Lerp(color, Color.white, 0.7f);
        SkillFx.Burst(pos + Vector3.up * 0.15f, 0.3f, 1.0f, SkillFx.A(Color.white, 0.9f), 0.15f, SkillFx.Glow, "Effect", 13);
        SkillFx.Burst(pos + Vector3.up * 0.15f, 0.3f, 1.5f, SkillFx.A(color, 0.8f), 0.25f);
        SkillParticles.Burst(pos + Vector3.up * 0.15f, fang, 12, 2.6f, 0.35f, 0.08f);
    }
    List<SpriteRenderer> Jaw(bool upper)
    {
        List<SpriteRenderer> r = new List<SpriteRenderer>();
        r.Add(SkillFx.Make("PackJaw", SkillFx.Square, Vector3.zero, 0.1f, JawColor, "Effect", 12));
        for (int i = 0; i < 4; i++) r.Add(SkillFx.Make("PackFang", SkillFx.Square, Vector3.zero, 0.1f, Color.white, "Effect", 13));
        return r;
    }
    static void PlaceJaw(List<SpriteRenderer> r, Vector3 c, bool upper, float a)
    {
        float native = r[0].sprite.bounds.size.x;
        float sgn = upper ? 1f : -1f;
        // あごの弧：少し曲げた 1 本の棒（端が下がる）
        r[0].transform.position = c + Vector3.up * sgn * 0.08f;
        r[0].transform.localScale = new Vector3(0.95f / native, 0.13f / native, 1f);
        r[0].transform.rotation = Quaternion.identity;
        r[0].color = SkillFx.A(JawColor, 0.95f * a);
        for (int i = 0; i < 4; i++)
        {
            SpriteRenderer f = r[i + 1];
            float x = (i - 1.5f) * 0.22f;
            f.transform.position = c + new Vector3(x, sgn * (0.0f - Mathf.Abs(x) * 0.15f), 0f);
            f.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
            f.transform.localScale = new Vector3(0.12f / native, 0.12f / native, 1f);
            f.color = SkillFx.A(Color.white, a);
        }
    }

    // Lv5：印が上限の敵を倒すと、いちばん近い敵へ印が移る
    void OnEnemyDied(EnemyController dead)
    {
        if (dead != null) seen.Remove(dead);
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
        SpriteRenderer wolf = SkillFx.Make("PackShadow", SkillFx.Square, from, 0.5f, JawColor, "Effect", 12);   // ★ 2026-12-14 Glow → はっきりした紺の影
        float paw = 0f; int pawN = 0;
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
            paw += Time.deltaTime;
            if (paw >= 0.04f)   // 足あと（左右交互の小さな四角）
            {
                paw = 0f; pawN++;
                Vector3 side = Vector3.Cross(dir.normalized, Vector3.forward) * (pawN % 2 == 0 ? 0.07f : -0.07f);
                SpriteRenderer pr = SkillFx.Make("PackPaw", SkillFx.Square, p + side + Vector3.down * 0.12f, 0.07f, SkillFx.A(color, 0.9f), "Shadow", 3);
                Destroy(pr.gameObject, 0.6f);
            }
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
            CodeFigureView drawn = CodeFigureView.For(ally); if (drawn != null) drawn.Bristle(stacks / (float)maxStacks, buffSeconds);   // ★ 2026-12-26 毛が逆立ち、低く走る
            if (!gained || CodeFigureView.For(me) != null) continue;
            Vector3 to = ally.transform.position + Vector3.up * 0.25f;
            if (ally != me) StartCoroutine(Link(from, to));   // ★ 2026-12-14 細い光の筋は見えなかったので、はっきりした棒に
            SkillFx.Burst(to, 0.3f, 0.9f + 0.15f * stacks, SkillFx.A(color, 0.7f), 0.3f, SkillFx.Glow);
        }
        if (!gained) return;
        if (CodeFigureView.For(me) != null) { StartCoroutine(Chorus(me, attacker, pack)); return; }
        EnemyPartsVisual parts = me.GetComponent<EnemyPartsVisual>();
        if (parts != null) parts.PlaySkillPose(EnemyPartsVisual.SkillPose.Howl, 0.35f, from + Vector3.up * 3f);
        SkillFx.Burst(from, 0.4f, 1.2f + 0.5f * stacks, SkillFx.A(color, 0.6f), 0.35f);
    }

    // ★ 2026-12-26 コードで描く狼：光の線の代わりに、1 頭ずつ順に空へ吠え返す（かんだ狼は、跳びのいてから最後に）。口から白い息
    const float EchoGap = 0.28f;
    IEnumerator Chorus(EnemyController me, EnemyController attacker, List<Component> pack)
    {
        int rank = 0, id = me.GetInstanceID();
        foreach (Component c in pack)
            if (c is EnemyController e && e != null && e != me && CodeFigureView.For(e) != null && (me == attacker || (e != attacker && e.GetInstanceID() < id))) rank++;
        yield return new WaitForSeconds(0.1f + EchoGap * rank);
        for (float t = 0f; t < 0.6f && me != null && !me.CalmProwl; t += Time.deltaTime) yield return null;   // 跳び込む・かむ・跳びのく間は待つ
        if (me == null || me.IsDeadNow || !me.CalmProwl || (me.Status != null && me.Status.Stunned)) yield break;
        CodeFigureView v = CodeFigureView.For(me); EnemyPartsVisual parts = me.GetComponent<EnemyPartsVisual>();
        if (v == null || parts == null) yield break;
        me.PauseMovement(WolfFigure.HowlTime * 0.85f);
        parts.PlaySkillPose(EnemyPartsVisual.SkillPose.Howl, 0.35f, me.transform.position + Vector3.up * 3f);
        yield return new WaitForSeconds(0.2f);
        for (int i = 0; i < 3 && me != null && !me.IsDeadNow; i++) { WildDots.Breath(v.Muzzle, new Vector2(v.FacingX * 0.5f, 0.85f), 4); yield return new WaitForSeconds(0.13f); }
    }

    IEnumerator Link(Vector3 a, Vector3 b)
    {
        SpriteRenderer edge = SkillFx.Make("PackLinkEdge", SkillFx.Square, (a + b) * 0.5f, 0.1f, ClawEdge, "Effect", 9);
        SpriteRenderer core = SkillFx.Make("PackLink", SkillFx.Square, (a + b) * 0.5f, 0.1f, Color.Lerp(color, Color.white, 0.4f), "Effect", 10);
        Vector3 d = b - a;
        float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, native = core.sprite.bounds.size.x;
        const float T = 0.35f;
        for (float t = 0f; t < T; t += Time.deltaTime)
        {
            float k = t / T, grow = Mathf.Clamp01(t / 0.08f);
            Vector3 mid = a + d * (grow * 0.5f);
            foreach (SpriteRenderer r in new[] { edge, core })
            {
                r.transform.position = mid;
                r.transform.rotation = Quaternion.Euler(0f, 0f, ang);
                float w = r == edge ? 0.1f : 0.05f;
                r.transform.localScale = new Vector3(d.magnitude * grow / native, w / native, 1f);
            }
            float al = 1f - k * k;
            edge.color = SkillFx.A(ClawEdge, 0.8f * al); core.color = SkillFx.A(Color.Lerp(color, Color.white, 0.4f), al);
            yield return null;
        }
        Destroy(edge.gameObject); Destroy(core.gameObject);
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
