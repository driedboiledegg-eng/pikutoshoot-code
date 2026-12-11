using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// ★ 占い師：星降り（2026-10-22「星読みの火」。2026-11-14 作り直し：docs/CHAPTER1_SKILL_REDESIGN.md §4-2）型A「強いが重い」
//   押すと画面の中の敵に小さな星が次々と降り（落ちる瞬間の敵の位置＝外れない）、最後に大きな星が一番敵が固まった所に落ちる（Lv5 は 2 番目にも）。
//   敵がいなければ画面の中のどこかに降る。CT は最後の星が落ちてから数える
//   Lv：小さな星 8/8/12/12/12（狼の HP の 2〜2.6 割・半径 0.8。2026-11-14 強すぎたので 3〜4 割から弱体化）、大きな星 1/1/1/1/2（小さな星の 3 倍・半径 1.5〜1.7・ひるみ 0.5 秒）。MP 30〜22・CT 16〜15
//   プレイヤーの演出：画面が少し暗く青紫に → 足元から星の粒 → 画面の幅いっぱいの星の魔法陣 → 画面の上に星が灯って星座になる → 星が 1 つずつ尾を引いて落ちる
//                     → 星座の真ん中に光が集まり大きな星 → 太い尾を引いて落ちる → 画面が一瞬白く → 衝撃の輪と火柱 → 魔法陣が閉じて暗さが戻る
//   敵（占い師・魔法陣あり）：空を指さし、頭の上に星の魔法陣（0.8 秒）→ プレイヤーの周りに小さな星が 4 個、0.4 秒おきに降る（0.6 秒前に光る）。大きな星は無し。
//                            詠唱中にすくむ・倒れると、残りの星は降らない
public class StarFireSkill : SkillBase
{
    public override SkillChannel Channels => SkillChannel.Cast | SkillChannel.Damage | SkillChannel.Status | SkillChannel.Range;
    protected override bool StunCancelsWindup => true;

    public override void CollectHighlights(List<Component> into)
    {
        foreach (Component c in SkillEffects.OpponentsIn(caster, CasterPosition, 20f))
            if (SkillEffects.OnScreen(SkillEffects.PosOf(c))) into.Add(c);
    }

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Star;
    protected override float PlayerChargeTime => 1.5f;
    public override bool PlayerUsesRange => false;

    // ★ 敵が使う時の「ため」とモーション
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Point;
    protected override float DefaultEnemyWindup => 0.8f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Star;
    protected override Color SkillColor => markColor;

    [Header("=== 星降り ===")]
    [Tooltip("小さな星の半径")]
    public float smallRadius = 0.8f;
    [Tooltip("小さな星が落ちる間隔（秒）")]
    public float smallGap = 0.2f;
    [Tooltip("大きな星が当たった時のひるみ（秒）")]
    public float bigStun = 0.5f;
    [Tooltip("敵（占い師）：降る星の数・間隔・光ってから落ちるまで")]
    public int enemyStars = 4;
    public float enemyGap = 0.4f;
    public float enemyWarn = 0.6f;
    [Tooltip("星の色")]
    public Color markColor = new Color(0.75f, 0.45f, 1f, 0.85f);
    public Color fireColor = new Color(1f, 0.5f, 0.15f, 0.95f);
    // 以前の値（Prefab に残っていても使わない）
    [HideInInspector] public int markCount = 3;
    [HideInInspector] public float delay = 1.2f;
    [HideInInspector] public float radius = 0.9f;
    [HideInInspector] public Sprite markSprite;

    // ★ レベルの表
    static readonly int[] Small = { 8, 8, 12, 12, 12 };
    static readonly int[] Big = { 1, 1, 1, 1, 2 };
    static readonly float[] BigRadius = { 1.5f, 1.5f, 1.7f, 1.7f, 1.7f };
    static readonly float[] BigMul = { 3f, 3f, 3f, 3f, 3f };   // 大きな星のダメージ ＝ 小さな星 × これ（2026-11-14 弱体化：小 2〜2.6 割・大 6〜8 割）
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;

    protected override bool AIWantsToCast() => NearestOpponent(9f) != null;

    // ─── ため（プレイヤー）：暗くなり、星の粒が昇り、大きな魔法陣、星座 ───
    readonly List<SpriteRenderer> stars = new List<SpriteRenderer>();
    readonly List<SpriteRenderer> lines = new List<SpriteRenderer>();
    MagicCircleFx bigCircle;
    Coroutine chargeFx;
    object dimKey;

    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        if (IsEnemyCast)
        {
            // 頭の上に星の魔法陣（足元の魔法陣は共通の PlayEnemyWindup）
            MagicCircleFx.Spawn(CasterPosition + Vector3.up * 1.1f, 1.1f, SkillFx.A(markColor, 0.9f), MagicCircleTextures.Style.Star, duration + 0.3f, CasterTransform, "Shadow", 9, 0.3f);   // ★ 2026-12-11 体の後ろ（魔法陣で体が隠れないように）
            return base.BeginChargeFx(duration);
        }
        SkillCastFx.Look look = CastLook();
        look.circle = MagicCircleTextures.Style.Star;
        look.circleSize = 0.01f;   // 共通の小さな魔法陣は出さず、自分で大きな物を出す
        SkillCastFx.Charge c = SkillCastFx.Begin(look, CasterTransform, CasterPosition, duration);
        chargeFx = StartCoroutine(PlayerCharge(duration));
        return c;
    }

    IEnumerator PlayerCharge(float duration)
    {
        dimKey = new object();
        ScreenDim.Request(dimKey, new Color(0.12f, 0.05f, 0.3f), 0.36f);   // 2026-11-15 0.22 → 0.36（もっと暗く）
        float t = 0f;
        float k = duration / 1.5f;
        // 0〜0.4：足元から星の粒が昇る
        while (t < 0.4f * k)
        {
            t += Time.deltaTime;
            if (Random.value < 0.5f)
                SkillParticles.Burst(CasterPosition + new Vector3(Random.Range(-0.6f, 0.6f), -0.2f, 0f), Color.Lerp(markColor, Color.white, 0.5f), 1, 0.3f, 0.7f, 0.08f, -0.9f);
            yield return null;
        }
        // 0.4〜1.0：画面の幅いっぱいの星の魔法陣
        bigCircle = MagicCircleFx.Spawn(CasterPosition, 4f, SkillFx.A(markColor, 0.8f), MagicCircleTextures.Style.Star, 99f, CasterTransform, unfold: 0.5f * k);
        while (t < 1.0f * k) { t += Time.deltaTime; yield return null; }
        // 1.0〜1.5：画面の上に星が 1 つずつ灯り、光の線でつながって星座になる
        int n = Small[I(currentLevel)];
        Vector3[] pts = ConstellationPoints(n);
        for (int i = 0; i < n; i++)
        {
            SpriteRenderer s = SkillFx.Make("ConstStar", SkillFx.Glow, pts[i], 0.2f, SkillFx.A(Color.white, 0f), "Effect", 14);
            stars.Add(s);
            SkillParticles.Burst(pts[i], markColor, 3, 0.6f, 0.3f, 0.06f);
            if (i > 0)
            {
                SpriteRenderer l = SkillFx.Make("ConstLine", SkillFx.Glow, (pts[i - 1] + pts[i]) * 0.5f, 0.1f, SkillFx.A(markColor, 0f), "Effect", 13);
                Vector3 d = pts[i] - pts[i - 1];
                l.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                float native = l.sprite.bounds.size.x;
                l.transform.localScale = new Vector3(d.magnitude / native, 0.05f / native, 1f);
                lines.Add(l);
            }
            float until = t + (0.5f * k) / n;
            while (t < until) { t += Time.deltaTime; TwinkleStars(t); yield return null; }
        }
        while (true) { t += Time.deltaTime; TwinkleStars(t); yield return null; }
    }

    void TwinkleStars(float t)
    {
        Camera cam = Camera.main;
        for (int i = 0; i < stars.Count; i++)
        {
            SpriteRenderer s = stars[i];
            if (s == null) continue;
            s.color = SkillFx.A(Color.Lerp(Color.white, markColor, 0.3f), 0.7f + 0.3f * Mathf.Sin(t * 9f + i * 1.7f));
            SkillFx.SetDiameter(s, 0.18f + 0.06f * Mathf.Sin(t * 12f + i));
        }
        foreach (SpriteRenderer l in lines) if (l != null) l.color = SkillFx.A(markColor, 0.45f + 0.15f * Mathf.Sin(t * 6f));
    }

    // 画面の上のほう（結晶の上 2.6〜3.6）に、左右にジグザグに並ぶ星座
    Vector3[] ConstellationPoints(int n)
    {
        Vector3 c = CasterPosition;
        Vector3[] p = new Vector3[n];
        float w = 1.8f;
        for (int i = 0; i < n; i++)
        {
            float x = Mathf.Lerp(-w, w, n > 1 ? (float)i / (n - 1) : 0.5f);
            float y = 3.0f + ((i % 2 == 0) ? 0.45f : -0.25f) + 0.2f * Mathf.Sin(i * 1.3f);
            p[i] = c + new Vector3(x, y, 0f);
        }
        return p;
    }

    protected override void OnChargeCancelled() => CleanupCharge(true);
    void CleanupCharge(bool cancel)
    {
        if (chargeFx != null) { StopCoroutine(chargeFx); chargeFx = null; }
        if (cancel)
        {
            foreach (SpriteRenderer s in stars) if (s != null) Destroy(s.gameObject);
            stars.Clear();
            foreach (SpriteRenderer l in lines) if (l != null) Destroy(l.gameObject);
            lines.Clear();
            if (bigCircle != null) { bigCircle.Close(); bigCircle = null; }
            if (dimKey != null) { ScreenDim.Release(dimKey); dimKey = null; }
        }
    }

    protected override void OnActivate()
    {
        SkillLevelData lv = LevelData;
        float small = lv != null ? CalculateDamage(lv) : 20f;
        if (IsEnemyCast) { StartCoroutine(EnemyStars(small)); return; }
        int i = I(currentLevel);
        int n = Small[i];
        float total = n * smallGap + 0.5f + 0.75f + (Big[i] - 1) * 0.4f + 0.6f;   // 2026-11-14 大きな星の予告 0.45 → 0.75
        HoldCooldown(total);   // ★ 最後の星が落ちてから CT
        CleanupCharge(false);
        StartCoroutine(PlayerStars(small, small * BigMul[i], n, Big[i], BigRadius[i]));
    }

    // 画面の中の敵（近い順）。いなければ null
    List<Component> OnScreenEnemies()
    {
        List<Component> all = SkillEffects.OpponentsIn(caster, CasterPosition, 20f);
        all.RemoveAll(c => !SkillEffects.OnScreen(SkillEffects.PosOf(c), 0.02f) || (c is EnemyController e && e.IsDeadNow));
        Vector3 from = CasterPosition;
        all.Sort((a, b) => Vector2.Distance(from, SkillEffects.PosOf(a)).CompareTo(Vector2.Distance(from, SkillEffects.PosOf(b))));
        return all;
    }

    Vector3 RandomOnScreen()
    {
        Camera cam = Camera.main;
        if (cam == null) return CasterPosition + (Vector3)(Random.insideUnitCircle * 2f);
        Vector3 v = cam.ViewportToWorldPoint(new Vector3(Random.Range(0.15f, 0.85f), Random.Range(0.35f, 0.9f), 0f));
        return new Vector3(v.x, v.y, 0f);
    }

    // 一番敵が固まっている所（半径 r の中の敵の数が多い敵の位置。rank：0 で 1 番、1 で 2 番目）
    Vector3 DensestSpot(List<Component> enemies, float r, int rank, out Component anchor)
    {
        anchor = null;
        if (enemies.Count == 0) return RandomOnScreen();
        List<(Component c, int n)> scored = new List<(Component, int)>();
        foreach (Component c in enemies)
        {
            int n = 0;
            Vector3 p = SkillEffects.PosOf(c);
            foreach (Component o in enemies) if (Vector2.Distance(p, SkillEffects.PosOf(o)) <= r) n++;
            scored.Add((c, n));
        }
        scored.Sort((a, b) => b.n.CompareTo(a.n));
        // 2 番目：1 番目の星の範囲に入っていない敵の中から
        if (rank > 0)
        {
            Vector3 first = SkillEffects.PosOf(scored[0].c);
            foreach (var s in scored)
                if (Vector2.Distance(first, SkillEffects.PosOf(s.c)) > r) { anchor = s.c; return SkillEffects.PosOf(s.c); }
            anchor = scored[Mathf.Min(rank, scored.Count - 1)].c;
            return SkillEffects.PosOf(anchor);
        }
        anchor = scored[0].c;
        return SkillEffects.PosOf(anchor);
    }

    IEnumerator PlayerStars(float small, float big, int n, int bigCount, float bigR)
    {
        // 星座の星が 1 つずつ尾を引いて落ちる
        for (int i = 0; i < n; i++)
        {
            List<Component> enemies = OnScreenEnemies();
            Component target = enemies.Count > 0 ? enemies[i % enemies.Count] : null;
            if (enemies.Count > 1 && Random.value < 0.5f) target = enemies[Random.Range(0, enemies.Count)];
            Vector3 fallback = RandomOnScreen();
            FallingStar.Drop(caster, target, fallback, smallRadius, small, 0f, false, 0f, markColor, 0.6f, 0.45f);
            if (i < stars.Count && stars[i] != null)
            {
                SkillFx.Burst(stars[i].transform.position, 0.2f, 0.7f, SkillFx.A(Color.white, 0.8f), 0.2f, SkillFx.Glow, "Effect", 14);
                Destroy(stars[i].gameObject); stars[i] = null;
            }
            if (i > 0 && i - 1 < lines.Count && lines[i - 1] != null) { Destroy(lines[i - 1].gameObject); lines[i - 1] = null; }
            yield return new WaitForSeconds(smallGap);
        }
        foreach (SpriteRenderer l in lines) if (l != null) Destroy(l.gameObject);
        lines.Clear(); stars.Clear();

        // 星座の真ん中に光が集まり、大きな星が生まれる（暗さが一段深まり、落ちる所に大きな光の円）
        Vector3 center = CasterPosition + Vector3.up * 3.1f;
        if (dimKey != null) ScreenDim.Request(dimKey, new Color(0.08f, 0.03f, 0.24f), 0.48f);   // 2026-11-15 0.3 → 0.48
        SkillParticles.Gather(center, Color.Lerp(markColor, Color.white, 0.4f), 1.6f, 0.5f);
        SpriteRenderer bigStar = SkillFx.Make("BigStar", SkillFx.Glow, center, 0.1f, Color.white, "Effect", 14);
        for (float t = 0f; t < 0.5f; t += Time.deltaTime)
        {
            if (bigStar != null) SkillFx.SetDiameter(bigStar, 0.1f + 0.7f * (t / 0.5f));
            yield return null;
        }
        if (bigStar != null) Destroy(bigStar.gameObject);
        for (int b = 0; b < bigCount; b++)
        {
            List<Component> enemies = OnScreenEnemies();
            Vector3 spot = DensestSpot(enemies, bigR, b, out Component anchor);
            FallingStar.Drop(caster, anchor, spot, bigR, big, bigStun, true, 0f, markColor, 0.75f, 0.55f, onLand: p =>
            {
                // 画面が一瞬白く
                SkillFx.Burst(p, 6f, 7f, SkillFx.A(Color.white, 0.45f), 0.15f, SkillFx.Glow, "Effect", 15);
            });
            yield return new WaitForSeconds(b + 1 < bigCount ? 0.4f : 0.5f);
        }
        // 魔法陣が閉じ、暗さが戻る
        if (bigCircle != null) { bigCircle.Close(); bigCircle = null; }
        if (dimKey != null) { ScreenDim.Release(dimKey); dimKey = null; }
    }

    // ─── 敵（占い師）：プレイヤーの周りに小さな星が 0.4 秒おきに降る。詠唱中にすくむ・倒れると残りは降らない ───
    IEnumerator EnemyStars(float damage)
    {
        EnemyController self = caster is EnemySkillCaster ec ? ec.Enemy : null;
        if (self == null) yield break;
        EnemyPartsVisual parts = self.GetComponent<EnemyPartsVisual>();
        float total = enemyStars * enemyGap + enemyWarn;
        self.PauseMovement(total);
        Transform player = NearestOpponent();
        if (parts != null) parts.PlaySkillPose(EnemyPartsVisual.SkillPose.Point, total, player != null ? player.position + Vector3.up * 4f : self.transform.position + Vector3.up * 4f);
        MagicCircleFx head = MagicCircleFx.Spawn(self.transform.position + Vector3.up * 1.1f, 1.1f, SkillFx.A(markColor, 0.9f), MagicCircleTextures.Style.Star, total + 0.2f, self.transform, "Shadow", 9, 0.2f);   // ★ 2026-12-11 体の後ろ
        for (int i = 0; i < enemyStars; i++)
        {
            if (self == null || self.IsDeadNow || (self.Status != null && self.Status.Stunned)) { if (head != null) head.Close(); yield break; }
            Transform p = NearestOpponent();
            Vector3 spot = (p != null ? p.position : self.transform.position + Vector3.down * 2f) + (Vector3)(Random.insideUnitCircle.normalized * Random.Range(0.3f, 1.1f));
            FallingStar.Drop(caster, null, spot, smallRadius, damage, 0f, false, 0f, markColor, enemyWarn, 0.45f);
            SkillFx.Burst(self.transform.position + Vector3.up * 1.1f, 0.3f, 1.2f, SkillFx.A(markColor, 0.7f), 0.25f, SkillFx.Glow, "Effect", 10);
            yield return new WaitForSeconds(enemyGap);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        float small = lv != null ? lv.baseDamage : 0f;
        o.Add(("小さな星", $"{Small[i]}個・半径{smallRadius:0.#}"));
        o.Add(("大きな星", $"{Big[i]}個・半径{BigRadius[i]:0.#}・ダメージ{Mul(BigMul[i])}・ひるみ{Sec(bigStun)}"));
        o.Add(("狙い", "画面の中の敵（落ちる瞬間の位置）"));
        o.Add(("CT", "最後の星が落ちてから"));
    }
}
