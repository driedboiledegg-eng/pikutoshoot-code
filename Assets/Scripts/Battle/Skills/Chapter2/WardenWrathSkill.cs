using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 2章：大樹の怒り（守り人。2026-11-14 作り直し：docs/CHAPTER2_SKILL_REDESIGN.md §8）常時・型C「節目で根が噴き出す」
//   役：止める（縛る）。HP が節目（50%・25%。Lv3 から 75% も）を越えて減った瞬間に、結晶の周りから根が噴き出して周りの敵を縛る＋少しダメージ。
//   回復して節目より上に戻ればまた効く（10 秒は間を空ける）。ボス格は縛る時間が半分。今の「HP が減るほど攻撃 up」はやめた
//   Lv：縛る 2/2.5/2.5/2.5/2.5 秒、半径 1.8/1.8/1.8/2.2/2.2、根のダメージ＝狼の HP の 2/2/2/3/3 割。Lv5 根が 4 秒残り、触れた敵も縛る。コスト 10
//   演出：画面の縁が赤く光る → 結晶の面が樹皮のような茶色に一瞬 → 年輪のような茶と緑の文字の輪 → 地面が割れて太い根がうねりながら外へ（土と葉・小さな揺れ）→ 届いた敵の足に巻き付く（根の輪） → 時間が来ると土に戻る
//   ★ 2026-12-12 演出の作り直し（開発者 案 a「年輪が刻まれる」）：足元に年輪が内から 1 本ずつ刻まれて魔法陣になる（TreeRingCircleFx。0.3 秒）
//     → 白く光って揺れ、敵の方へ地割れ → 割れ目から太い根（ドットの樹皮）が敵へうねって噴き出し、体にぐるぐる巻き付く（止め・土と葉）。ほかの割れ目からも短い根が噴いて沈む
//     → 縛りが解けると根は土に崩れる。Lv5：根がとげの垣根の輪になって残る。守り人：予告の間に年輪がゆっくり刻まれる（範囲の円も）
//   敵（守り人・魔法陣あり）：HP が節目を越えるとよろめいて杖を突き立てる（0.6 秒）。年輪の魔法陣と根の範囲の円 → 根が噴き出す（半径 1.8）。中のプレイヤーは武器の公転が 2 秒半分。突き立てている間にすくむと出ない
public class WardenWrathSkill : SkillBase
{
    public override SkillChannel Channels => SkillChannel.Status | SkillChannel.Damage | (currentLevel >= 5 ? SkillChannel.Duration : SkillChannel.None);
    public override bool IsPassive => true;
    protected override MagicCircleTextures.Style? CastCircle => null;   // ★ 2026-12-12 自前の年輪の魔法陣（TreeRingCircleFx）
    protected override Color SkillColor => color;

    [Header("=== 大樹の怒り ===")]
    [Tooltip("同じ節目がもう一度効くまでの間（秒）")]
    public float lineCooldown = 10f;
    [Tooltip("Lv5：根が残る秒数")]
    public float lingerRoots = 4f;
    [Tooltip("敵（守り人）：根の半径・プレイヤーの公転が半分になる秒・予告")]
    public float enemyRadius = 1.8f;
    public float enemyBind = 2f;
    public float enemyWindupSec = 0.6f;
    public Color color = new Color(0.55f, 0.4f, 0.2f, 0.95f);
    public Color leafColor = new Color(0.5f, 0.8f, 0.35f, 0.9f);

    static readonly float[] BindSec = { 2f, 2.5f, 2.5f, 2.5f, 2.5f };
    static readonly float[] Radius = { 1.8f, 1.8f, 1.8f, 2.2f, 2.2f };
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;
    float[] Lines => currentLevel >= 3 ? new[] { 0.75f, 0.5f, 0.25f } : new[] { 0.5f, 0.25f };

    Component Self => caster is EnemySkillCaster ec ? (Component)ec.Enemy : caster is PlayerSkillCaster pc ? pc.Player : null;
    float lastRatio = 1f;
    readonly Dictionary<float, float> readyAt = new Dictionary<float, float>();
    bool busy;

    protected override void Update()
    {
        base.Update();
        if (!CasterAlive) return;
        Component self = Self;
        if (self == null) return;
        float ratio = self is EnemyController e ? e.HPRatio : self is PlayerController p ? p.HPRatio : 1f;
        if (!busy)
            foreach (float line in Lines)
            {
                if (!(lastRatio > line && ratio <= line)) continue;
                readyAt.TryGetValue(line, out float ready);
                if (Time.time < ready) continue;
                readyAt[line] = Time.time + lineCooldown;
                StartCoroutine(IsEnemyCast ? EnemyRoots(self as EnemyController) : PlayerRoots(self));
                break;
            }
        lastRatio = ratio;
    }

    // ━━━ 年輪が刻まれる（2026-12-12。docs/SKILL_FX_PLAN.md「大樹の怒り」）━━━
    //   画面の縁が赤く・結晶が樹皮色に → 足元に年輪が内から 1 本ずつ刻まれる（0.3 秒）→ 白く光って揺れ、敵の方へ地割れが走る
    //   → 割れ目から太い根が敵へうねって噴き出し、体にぐるぐる巻き付く（止め・揺れ・土と葉）。ほかの割れ目からも短い根が噴いて沈む
    //   → 縛りが解けると根は土に崩れる。Lv5：根がとげの垣根の輪になって残り、触れた敵も縛る
    static readonly Color Bark = new Color(0.32f, 0.21f, 0.12f, 1f);
    static readonly Color BarkHi = new Color(0.62f, 0.46f, 0.26f, 1f);
    static readonly Color RingGold = new Color(0.85f, 0.65f, 0.3f, 1f);
    const float Px = 1f / 32f;

    IEnumerator PlayerRoots(Component self)
    {
        busy = true;
        int i = I(currentLevel);
        LowHPWarning.Threshold();
        PlayerSlimeVisual crystal = PlayerSlimeVisual.Current;
        object key = new object();
        if (crystal != null) crystal.SetMood(key, new PlayerSlimeVisual.Mood { facet = new Color(0.55f, 0.38f, 0.2f), facetBlend = 1f, edge = new Color(0.7f, 0.5f, 0.3f) });
        float r = Radius[i] * Engrave.RangeMul;
        float bind = BindSec[i];
        SkillLevelData lv = LevelData;
        float dmg = lv != null ? CalculateDamage(lv) : 14f;
        yield return Erupt(CasterPosition, r, 0.3f, bind, dmg, RingGold, currentLevel >= 5, false, null);
        if (crystal != null) crystal.ClearMood(key);
        busy = false;
    }

    // 年輪を刻む → 割れる → 根が噴き出す。warnFor：敵の予告の秒（その間に刻む。すくんだら取りやめ）
    IEnumerator Erupt(Vector3 pos, float r, float build, float bind, float dmg, Color ringC, bool fence, bool enemy, EnemyController self)
    {
        TreeRingCircleFx ring = TreeRingCircleFx.Spawn(pos, r * 2f * 0.9f, ringC, build, 5);
        SkillRangeMark mark = enemy ? SkillFx.WarnRing(pos, r, SkillFx.A(leafColor, 0.9f), build, self != null ? self.transform : null) : null;
        SkillParticles.Gather(pos, ringC, r * 0.8f, build);
        for (float t = 0f; t < build; t += Time.deltaTime)
        {
            if (enemy && (self == null || self.IsDeadNow || (self.Status != null && self.Status.Stunned)))
            {
                if (ring != null) ring.Close(0.3f);
                if (mark != null) mark.Close();
                yield break;
            }
            if (ring != null) ring.transform.position = CasterPosition;
            yield return null;
        }
        pos = CasterPosition;
        if (ring != null) ring.transform.position = pos;

        // 割れる：白く光って揺れ、敵の方へ地割れ（敵がいない向きにも何本か）
        List<Component> targets = new List<Component>(SkillEffects.OpponentsIn(caster, pos, r));
        ring.Flash(1f);
        CameraShake.Shake(enemy ? 0.08f : 0.12f, 0.22f);
        SkillParticles.Burst(pos + Vector3.down * 0.1f, new Color(0.45f, 0.32f, 0.18f, 0.9f), 22, 3f, 0.6f, 0.16f, -0.3f);
        SkillFx.Burst(pos, r * 0.6f, r * 2.4f, SkillFx.A(ringC, 0.8f), 0.35f);
        List<float> dirs = new List<float>();
        foreach (Component c in targets) { Vector3 d = SkillEffects.PosOf(c) - pos; dirs.Add(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg); }
        int extra = Mathf.Max(3, 6 - dirs.Count);
        float off = Random.Range(0f, 360f);
        List<float> deco = new List<float>();
        for (int k = 0; k < extra; k++) deco.Add(off + k * 360f / extra + Random.Range(-15f, 15f));
        foreach (float a in dirs) ring.Crack(a, 1.1f);
        foreach (float a in deco) ring.Crack(a, 0.8f);
        yield return new WaitForSeconds(0.06f);

        // 根が噴き出す：敵へは巻き付く根、ほかは短く噴いて沈む
        bool stopped = false;
        foreach (float a in deco) StartCoroutine(ShortRoot(pos, a, r * Random.Range(0.55f, 0.8f)));
        for (int k = 0; k < targets.Count; k++)
        {
            Component c = targets[k];
            if (c == null) continue;
            StartCoroutine(GrabRoot(pos, c, bind, dmg, k == 0 && !stopped));
            stopped = true;
        }
        SkillParticles.Burst(pos, leafColor, 14, 2.6f, 0.8f, 0.1f, -0.2f);

        float hold = Mathf.Max(0.6f, bind);
        if (fence)
        {
            // Lv5：とげの垣根の輪が残り、触れた敵も縛る
            yield return new WaitForSeconds(0.25f);
            HashSet<Component> bound = new HashSet<Component>(targets);
            StartCoroutine(Fence(pos, r, lingerRoots));
            float end = Time.time + lingerRoots;
            while (Time.time < end && CasterAlive)
            {
                if (ring != null) ring.Dim = 0.45f;
                foreach (Component c in SkillEffects.OpponentsIn(caster, pos, r))
                    if (bound.Add(c)) StartCoroutine(GrabRoot(pos, c, bind, dmg * 0f, false, true));
                yield return null;
            }
            hold = 0.3f;
        }
        else
        {
            for (float t = 0f; t < hold; t += Time.deltaTime) { if (ring != null) ring.Dim = Mathf.Lerp(1f, 0.35f, t / hold); yield return null; }
            hold = 0f;
        }
        if (ring != null) ring.Close(0.5f);
    }

    // 根の帯（ドットの太い線）：点の列を、樹皮の色の棒と明るい上の線でつなぐ。grow（0〜1）までを出す
    class RootLine
    {
        public readonly List<SpriteRenderer> bars = new List<SpriteRenderer>();
        public readonly List<SpriteRenderer> his = new List<SpriteRenderer>();
        public void Destroy() { foreach (SpriteRenderer b in bars) if (b != null) Object.Destroy(b.gameObject); foreach (SpriteRenderer b in his) if (b != null) Object.Destroy(b.gameObject); }
    }
    RootLine MakeRoot(int segs, string layer, int order)
    {
        RootLine l = new RootLine();
        for (int i = 0; i < segs; i++)
        {
            l.bars.Add(SkillFx.Make("Root", SkillFx.Square, Vector3.zero, 1f, SkillFx.A(Bark, 0f), layer, order));
            l.his.Add(SkillFx.Make("RootHi", SkillFx.Square, Vector3.zero, 1f, SkillFx.A(BarkHi, 0f), layer, order + 1));
        }
        return l;
    }
    // pts を太さ w0 → w1（ドット）でつなぐ。shown：出す節の割合。alpha：濃さ。back：奥の節（巻き付きの裏側）は暗く
    static void DrawRoot(RootLine l, Vector3[] pts, float shown, float w0, float w1, float alpha, System.Func<int, bool> back = null)
    {
        int segs = l.bars.Count;
        float upto = shown * segs;
        for (int i = 0; i < segs; i++)
        {
            SpriteRenderer b = l.bars[i], h = l.his[i];
            if (b == null) continue;
            float vis = Mathf.Clamp01(upto - i);
            if (vis <= 0f) { b.color = SkillFx.A(Bark, 0f); h.color = SkillFx.A(BarkHi, 0f); continue; }
            Vector3 a = pts[i], c = Vector3.Lerp(pts[i], pts[i + 1], vis);
            Vector3 d = c - a; float len = Mathf.Max(Px, d.magnitude);
            float w = Mathf.Lerp(w0, w1, (i + 0.5f) / segs) * Px;
            Quaternion rot = Quaternion.FromToRotation(Vector3.up, d / len);
            b.transform.position = (a + c) * 0.5f; b.transform.rotation = rot; b.transform.localScale = new Vector3(w, len + w * 0.6f, 1f);
            Vector3 up = rot * Vector3.right * w * 0.25f;
            h.transform.position = (a + c) * 0.5f + up + Vector3.up * w * 0.15f; h.transform.rotation = rot; h.transform.localScale = new Vector3(Mathf.Max(Px, w * 0.35f), len, 1f);
            bool isBack = back != null && back(i);
            b.color = SkillFx.A(isBack ? Color.Lerp(Bark, Color.black, 0.45f) : Bark, alpha);
            h.color = SkillFx.A(BarkHi, isBack ? 0f : alpha);
        }
    }
    // 割れ目から敵へうねる道（地面の上。少し反らせる）
    static Vector3[] Path(Vector3 from, Vector3 to, int segs, float bend, float seed)
    {
        Vector3[] p = new Vector3[segs + 1];
        Vector3 d = to - from; Vector3 side = new Vector3(-d.y, d.x, 0f).normalized;
        for (int i = 0; i <= segs; i++)
        {
            float k = i / (float)segs;
            p[i] = from + d * k + side * (Mathf.Sin(k * Mathf.PI) * bend + Mathf.Sin(k * 9f + seed) * 0.06f * (1f - k));
        }
        return p;
    }

    // 敵へ噴き出して巻き付く根。first：最初の 1 本で止めを入れる。quiet：Lv5 の垣根で触れた時（ダメージなし・小さく）
    IEnumerator GrabRoot(Vector3 center, Component target, float bind, float dmg, bool first, bool quiet = false)
    {
        if (target == null) yield break;
        Vector3 tp = SkillEffects.PosOf(target);
        Vector3 dir = (tp - center); dir.z = 0f;
        Vector3 from = quiet ? tp - dir.normalized * 0.6f : center + dir.normalized * 0.25f;
        const int Segs = 9;
        float seed = Random.Range(0f, 6f);
        Vector3[] path = Path(from, tp + Vector3.down * 0.15f, Segs, Random.Range(-0.25f, 0.25f), seed);
        RootLine root = MakeRoot(Segs, "Shadow", 22);
        // 噴き出す（0.16 秒）：先から土と葉
        const float Grow = 0.16f;
        for (float t = 0f; t < Grow; t += Time.deltaTime)
        {
            float k = UiFx.OutCubic(t / Grow);
            if (target != null) { tp = SkillEffects.PosOf(target); path = Path(from, tp + Vector3.down * 0.15f, Segs, 0.15f * Mathf.Sin(seed), seed); }
            DrawRoot(root, path, k, quiet ? 4f : 6f, 3f, 1f);
            if (Random.value < 0.5f) SkillParticles.Burst(Vector3.Lerp(from, tp, k), new Color(0.45f, 0.32f, 0.18f, 0.8f), 1, 1.2f, 0.35f, 0.1f, -0.3f);
            yield return null;
        }
        if (target == null) { root.Destroy(); yield break; }
        // 当たり：縛る・ダメージ・止め・土と葉の輪
        tp = SkillEffects.PosOf(target);
        SkillEffects.Bind(caster, target, bind);
        if (dmg > 0f) SkillEffects.Damage(caster, target, dmg);
        SkillParticles.Burst(tp + Vector3.down * 0.15f, new Color(0.45f, 0.32f, 0.18f, 0.9f), quiet ? 6 : 12, 2.2f, 0.45f, 0.13f, -0.3f);
        SkillParticles.Burst(tp, leafColor, quiet ? 4 : 8, 2f, 0.6f, 0.09f, -0.2f);
        if (!quiet) SkillFx.Burst(tp + Vector3.down * 0.15f, 0.3f, 1.4f, SkillFx.A(BarkHi, 0.8f), 0.25f);
        if (first) StartCoroutine(HitStop(0.06f));

        // 巻き付く：体の周りをぐるぐる 2 周半、下から上へ（0.22 秒）。裏側は暗く
        Bounds b = BodyBounds(target);
        float rx = Mathf.Clamp(b.extents.x * 0.8f, 0.18f, 0.45f), rise = Mathf.Clamp(b.size.y * 0.6f, 0.25f, 0.9f);
        const int CoilSegs = 22;
        RootLine coil = MakeRoot(CoilSegs, "Effect", 30);
        Vector3[] cp = new Vector3[CoilSegs + 1];
        float spin0 = Random.Range(0f, 6.28f);
        System.Func<int, bool> back = s => Mathf.Sin(spin0 + (s + 0.5f) / CoilSegs * Mathf.PI * 5f) > 0f;
        float coilT = 0.22f, end = Time.time + Mathf.Max(0.4f, bind);
        float t0 = Time.time;
        while (Time.time < end && target != null)
        {
            Vector3 foot = new Vector3(SkillEffects.PosOf(target).x, b.min.y + (SkillEffects.PosOf(target).y - b.center.y) + b.size.y * 0.1f, 0f);
            for (int s = 0; s <= CoilSegs; s++)
            {
                float k = s / (float)CoilSegs;
                float a = spin0 + k * Mathf.PI * 5f;
                float shrink = 1f - 0.25f * k;
                cp[s] = foot + new Vector3(Mathf.Cos(a) * rx * shrink, Mathf.Sin(a) * rx * 0.3f * shrink + k * rise, 0f);
            }
            float shown = Mathf.Clamp01((Time.time - t0) / coilT);
            // 縛っている間、ときどききしむ（少し締まる）
            DrawRoot(coil, cp, UiFx.OutCubic(shown), 3f, 2f, 1f, back);
            DrawRoot(root, path, 1f, quiet ? 4f : 6f, 3f, 1f);
            yield return null;
        }
        // 解ける：土に崩れる
        Vector3 last = target != null ? SkillEffects.PosOf(target) : tp;
        SkillParticles.Burst(last, new Color(0.45f, 0.32f, 0.18f, 0.85f), 10, 1.4f, 0.5f, 0.12f, -0.4f);
        for (float t = 0f; t < 0.3f; t += Time.deltaTime)
        {
            float a = 1f - t / 0.3f;
            DrawRoot(coil, cp, 1f, 3f, 2f, a, back);
            DrawRoot(root, path, 1f, 6f * a, 3f * a, a);
            yield return null;
        }
        coil.Destroy(); root.Destroy();
    }

    // 敵のいない割れ目から短い根が噴いて、少し揺れてから沈む
    IEnumerator ShortRoot(Vector3 center, float deg, float len)
    {
        float a = deg * Mathf.Deg2Rad;
        Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
        Vector3 from = center + d * 0.25f, to = from + d * len + Vector3.up * 0.25f;
        const int Segs = 5;
        float seed = Random.Range(0f, 6f);
        RootLine root = MakeRoot(Segs, "Shadow", 21);
        const float T = 0.65f;
        for (float t = 0f; t < T; t += Time.deltaTime)
        {
            float k = t / T;
            float grow = k < 0.25f ? UiFx.OutBack(k / 0.25f) : k < 0.6f ? 1f : 1f - UiFx.InOut((k - 0.6f) / 0.4f);
            Vector3[] p = Path(from, to + Vector3.right * Mathf.Sin(t * 12f + seed) * 0.05f, Segs, 0.12f, seed);
            DrawRoot(root, p, Mathf.Clamp01(grow), 5f, 2f, 1f);
            yield return null;
        }
        SkillParticles.Burst(from, new Color(0.45f, 0.32f, 0.18f, 0.8f), 4, 1f, 0.4f, 0.1f, -0.3f);
        root.Destroy();
    }

    // Lv5：とげの垣根の輪（根の輪に、外向きのとげ）。時間が来ると土に崩れる
    IEnumerator Fence(Vector3 center, float r, float seconds)
    {
        const int Segs = 28;
        RootLine ringRoot = MakeRoot(Segs, "Shadow", 20);
        List<SpriteRenderer> thorns = new List<SpriteRenderer>();
        Vector3[] p = new Vector3[Segs + 1];
        float ph = Random.Range(0f, 6.28f);
        for (int s = 0; s <= Segs; s++)
        {
            float a = s / (float)Segs * Mathf.PI * 2f;
            float rr = r * (0.95f + 0.04f * Mathf.Sin(a * 5f + ph));
            p[s] = center + new Vector3(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr, 0f);
            if (s < Segs && s % 2 == 0)
            {
                SpriteRenderer th = SkillFx.Make("Thorn", SkillFx.Square, p[s] + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.08f, 1f, SkillFx.A(BarkHi, 0f), "Shadow", 22);
                th.transform.rotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg - 90f + 25f);
                th.transform.localScale = new Vector3(2f * Px, 6f * Px, 1f);
                thorns.Add(th);
            }
        }
        float end = Time.time + seconds, t0 = Time.time;
        while (Time.time < end && CasterAlive)
        {
            float shown = Mathf.Clamp01((Time.time - t0) / 0.3f);
            float left = end - Time.time;
            float a = left < 0.5f ? left / 0.5f : 1f;
            DrawRoot(ringRoot, p, shown, 5f, 5f, a);
            for (int k = 0; k < thorns.Count; k++) if (thorns[k] != null) thorns[k].color = SkillFx.A(BarkHi, a * (shown * thorns.Count > k ? 1f : 0f));
            yield return null;
        }
        SkillParticles.Burst(center, new Color(0.45f, 0.32f, 0.18f, 0.8f), 18, 1.6f, 0.5f, 0.14f, -0.2f);
        ringRoot.Destroy();
        foreach (SpriteRenderer th in thorns) if (th != null) Destroy(th.gameObject);
    }

    // 体の大きさ（体の絵だけ。HP の棒・持ち物・影は入れない）
    static Bounds BodyBounds(Component c)
    {
        EnemyVisualController v = c.GetComponentInChildren<EnemyVisualController>();
        if (v != null && v.MainBody != null && v.MainBody.sprite != null) return v.MainBody.bounds;
        PlayerSlimeVisual p = c.GetComponentInChildren<PlayerSlimeVisual>();
        SpriteRenderer psr = p != null ? p.GetComponent<SpriteRenderer>() : null;
        if (psr != null && psr.sprite != null) return psr.bounds;
        return new Bounds(SkillEffects.PosOf(c), new Vector3(0.6f, 0.8f, 0f));
    }

    IEnumerator HitStop(float realSeconds)
    {
        object k = new object();
        SlowMotion.Request(k, 0.08f);
        yield return new WaitForSecondsRealtime(realSeconds);
        SlowMotion.Release(k);
    }

    // 敵（守り人）：よろめいて杖を突き立てる（0.6 秒）。その間に年輪がゆっくり刻まれ、範囲の円 → 割れて根 → プレイヤーの公転が半分
    IEnumerator EnemyRoots(EnemyController self)
    {
        if (self == null) yield break;
        busy = true;
        Vector3 pos = self.transform.position;
        self.PauseMovement(enemyWindupSec + 0.6f);
        EnemyPartsVisual parts = self.GetComponent<EnemyPartsVisual>();
        if (parts != null) parts.PlaySkillPose(EnemyPartsVisual.SkillPose.Point, enemyWindupSec + 0.3f, pos + Vector3.down * 2f);
        float dmg = LevelData != null ? CalculateDamage(LevelData) * 0.5f : 5f;
        yield return Erupt(pos, enemyRadius, enemyWindupSec, enemyBind, dmg, SkillFx.WarnColor(RingGold), false, true, self);
        busy = false;
    }

    protected override void OnActivate() { }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        o.Add(("発動", "常に：HPが節目（" + (level >= 3 ? "75%・50%・25%" : "50%・25%") + "）を越えて減った時"));
        o.Add(("縛る", $"半径{Radius[i]:0.#}の敵を{Sec(BindSec[i])}（ボス格は半分。縛られた敵は動けないが攻撃はする）"));
        o.Add(("根のダメージ", lv != null ? $"{lv.baseDamage:0}＋攻撃×{lv.attackReferenceRate:0.##}" : "—"));
        if (level >= 5) o.Add(("Lv5", $"根が{Sec(lingerRoots)}残り、触れた敵も縛る"));
    }
}
