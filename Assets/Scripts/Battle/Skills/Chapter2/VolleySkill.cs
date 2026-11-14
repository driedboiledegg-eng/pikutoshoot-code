using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2章：矢の一斉射（2026-10-28）2つの撃ち方
//   HomingLight（光矢の雨）：すぐに、近い相手から順に光の矢が1本ずつ追いかけて当たる（遅れて降る星読みの火とちがう）
//                           Lv3：+2本　Lv5：+2本
//   Fan（矢雨）　　　　　：いちばん近い相手の方向へ、扇の形にすぐ矢が降る。当たった相手は遅くなる
//                           Lv3：扇+20°　Lv5：遅くなる時間+1秒
//   敵が使う時は、矢が降る前に光る予告（warn 秒）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class VolleySkill : SkillBase
{
    public override SkillChannel Channels => SkillChannel.Damage | (slowMultiplier > 0f && slowMultiplier < 1f ? SkillChannel.Status : SkillChannel.None);   // ★ 2026-11-13 紋の経路

    // ★ 2026-10-31 選んでいる間に白く点滅させる相手（SkillTargetHighlight）
    public override void CollectHighlights(System.Collections.Generic.List<Component> into)
    {
        float r = LeveledRadius(range);
        if (mode == Mode.HomingLight) { into.AddRange(NearestOpponents(r, ArrowCount(currentLevel))); return; }
        // 矢雨：いちばん近い相手の方向の扇に入る相手
        Transform first = NearestOpponent(r);
        if (first == null) return;
        Vector3 from = CasterPosition;
        Vector2 dir = (first.position - from).normalized;
        float half = FanAngle(currentLevel) * 0.5f;
        foreach (Component t in SkillEffects.OpponentsIn(caster, from, r))
            if (Vector2.Angle(dir, t.transform.position - from) <= half) into.Add(t);
    }

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Volley;   // ★ 2026-10-28 ための演出
    public override bool PlayerUsesRange => true;      // 強化の画面に「範囲」を出す
    public enum Mode { HomingLight, Fan }

    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Point;
    protected override float DefaultEnemyWindup => 0.7f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Star;
    protected override Color SkillColor => color;

    [Header("=== 一斉射 ===")]
    public Mode mode = Mode.HomingLight;
    [Tooltip("光矢の雨：矢の数")]
    public int arrows = 5;
    [Tooltip("届く距離（レベルの rangeMultiplier を掛ける）")]
    public float range = 7f;
    [Tooltip("矢雨：扇の角度（度）")]
    public float fanAngle = 70f;
    [Tooltip("矢雨：遅くする倍率と時間")]
    public float slowMultiplier = 0.6f;
    public float slowDuration = 2f;
    [Tooltip("敵が使う時の予告（秒）")]
    public float warn = 0.5f;
    public Color color = new Color(1f, 0.95f, 0.65f, 0.9f);

    protected override bool AIWantsToCast() => NearestOpponent(LeveledRadius(range)) != null;

    protected override void OnActivate()
    {
        SkillLevelData lv = LevelData;
        float damage = lv != null ? CalculateDamage(lv) : 15f;
        if (mode == Mode.HomingLight) StartCoroutine(Homing(damage));
        else StartCoroutine(Fan(damage));
    }

    int ArrowCount(int level) => arrows + (level >= 3 ? 2 : 0) + (level >= 5 ? 2 : 0);
    float FanAngle(int level) => fanAngle + (level >= 3 ? 20f : 0f);
    float SlowTime(int level) => slowDuration + (level >= 5 ? 1f : 0f);

    // ★ 2026-10-29：前は細い光の線が一瞬出るだけで分かりにくかった。光の矢（光る筋）が実際に飛んで、当たった所で弾けるようにした
    //   光矢の雨：使い手から光の矢が1本ずつ弧を描いて飛び出し、近い相手から順に追いかけて刺さる
    //   矢雨　　：狙った方向の扇の地面が光り、空から扇の中へ矢がたくさん降り注ぐ（当たった相手は遅くなる）
    IEnumerator Homing(float damage)
    {
        float r = LeveledRadius(range);
        List<Component> targets = SkillEffects.OpponentsIn(caster, CasterPosition, r);
        Vector3 from = CasterPosition;
        targets.Sort((a, b) => Vector2.Distance(from, a.transform.position).CompareTo(Vector2.Distance(from, b.transform.position)));
        int n = ArrowCount(currentLevel);
        if (targets.Count == 0) yield break;
        SkillFx.Burst(from, 0.3f, 1.6f, SkillFx.A(color, 0.7f), 0.3f, SkillFx.Ring);
        for (int i = 0; i < n; i++)
        {
            Component t = targets[i % targets.Count];   // 相手が少なければ、近い相手にもう一度
            if (t == null) continue;
            if (IsEnemyCast) { SkillFx.Burst(t.transform.position, warn, 1.2f, SkillFx.A(color, 0.4f), warn); yield return new WaitForSeconds(warn * 0.5f); }
            if (t == null) continue;
            // 使い手の周りから、左右に開いて飛び出し、弧を描いて相手へ
            float side = (i % 2 == 0 ? 1f : -1f) * (1f + 0.3f * (i / 2));
            Vector3 start = CasterPosition + new Vector3(side * 0.3f, 0.3f, 0f);
            Vector3 bend = start + new Vector3(side * 1.4f, 1.8f, 0f);
            Component target = t;
            StartCoroutine(Arrow(start, bend, () => target != null ? target.transform.position + Vector3.up * 0.2f : (Vector3?)null, 0.32f, 0.22f, 0.9f, () =>
            {
                if (target == null) return;
                Vector3 tp = target.transform.position + Vector3.up * 0.2f;
                SkillFx.Burst(tp, 0.25f, 1.1f, color, 0.3f, SkillFx.Glow);
                SkillParticles.Burst(tp, color, 10, 2.5f, 0.3f, 0.1f);
                SkillEffects.Damage(caster, target, damage);
            }));
            yield return new WaitForSeconds(0.09f);
        }
    }

    IEnumerator Fan(float damage)
    {
        float r = LeveledRadius(range);
        Transform first = NearestOpponent(r);
        if (first == null) yield break;
        Vector3 from = CasterPosition;
        Vector2 dir = (first.position - from).normalized;
        float half = FanAngle(currentLevel) * 0.5f;

        // 扇の地面が光る（敵が使う時は予告として長く）
        float show = IsEnemyCast ? warn : 0.35f;
        for (int i = -3; i <= 3; i++)
        {
            Vector2 d = Quaternion.Euler(0f, 0f, half * i / 3f) * dir;
            SkillFx.Beam(from, from + (Vector3)(d * r), SkillFx.A(color, IsEnemyCast ? 0.45f : 0.6f), show, 0.45f);   // ★ 2026-10-29 太く（細いと見えなかった）
        }
        if (IsEnemyCast) yield return new WaitForSeconds(warn);

        // 空から扇の中へ矢が降り注ぐ（見た目の矢。当たりは扇の中の相手全員）
        int rain = 14;
        for (int i = 0; i < rain; i++)
        {
            float ang = Random.Range(-half, half);
            float dist = Random.Range(r * 0.25f, r);
            Vector3 land = from + (Vector3)((Vector2)(Quaternion.Euler(0f, 0f, ang) * dir) * dist);
            Vector3 sky = land + new Vector3(0.6f, 3.2f, 0f);
            StartCoroutine(Arrow(sky, Vector3.Lerp(sky, land, 0.5f), () => land, 0.2f, 0.12f, 0.7f, () =>
            {
                SkillParticles.Burst(land, color, 3, 1.2f, 0.25f, 0.08f);
                SkillFx.Burst(land, 0.15f, 0.5f, SkillFx.A(color, 0.6f), 0.2f, SkillFx.Glow);
            }));
            if (i % 3 == 2) yield return new WaitForSeconds(0.03f);
        }
        yield return new WaitForSeconds(0.2f);
        foreach (Component t in SkillEffects.OpponentsIn(caster, from, r))
        {
            Vector2 to = t.transform.position - from;
            if (Vector2.Angle(dir, to) > half) continue;
            Vector3 tp = t.transform.position;
            SkillEffects.Damage(caster, t, damage);
            SkillEffects.Slow(caster, t, slowMultiplier, SlowTime(currentLevel));
            SkillFx.Burst(tp, 0.25f, 1.2f, color, 0.3f, SkillFx.Glow);
            SkillParticles.Burst(tp, color, 8, 2f, 0.3f, 0.1f);
        }
    }

    // 光の矢：ドット絵の矢が、start → bend を通る弧で目標へ飛ぶ。進む向きを向き、後ろに光の尾、周りにぼんやりした光。着いたら onHit
    // ★ 2026-10-29：前は大きなぼかしの光（Glow）を細く縮めて矢にしていたので、ほとんど透明で見えなかった。小さなドット絵の矢を作って使う
    IEnumerator Arrow(Vector3 start, Vector3 bend, System.Func<Vector3?> end, float time, float width, float length, System.Action onHit)
    {
        GameObject obj = new GameObject("LightArrow");
        obj.transform.position = start;
        SpriteRenderer head = obj.AddComponent<SpriteRenderer>();
        head.sprite = ArrowSprite;
        head.color = Color.Lerp(color, Color.white, 0.35f);
        RenderLayers.Set(head, "Effect");
        head.sortingOrder = 12;
        float scale = Mathf.Max(0.8f, length * 1.6f);
        obj.transform.localScale = Vector3.one * scale;
        SpriteRenderer halo = SkillFx.Make("ArrowHalo", SkillFx.Glow, start, 0.7f, SkillFx.A(color, 0.55f), "Effect", 11, obj.transform);
        halo.transform.localPosition = new Vector3(0f, 0.15f, 0f);
        TrailRenderer trail = obj.AddComponent<TrailRenderer>();
        trail.time = 0.14f;
        trail.minVertexDistance = 0.02f;
        trail.widthCurve = new AnimationCurve(new Keyframe(0f, Mathf.Max(0.12f, width * 0.8f)), new Keyframe(1f, 0f));
        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null) trail.material = new Material(shader);
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(color, 1f) },
                  new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
        trail.colorGradient = g;
        RenderLayers.Set(trail, "Effect");
        trail.sortingOrder = 10;

        Vector3 last = start, goal = end() ?? start;
        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            Vector3? e = end();
            if (e != null) goal = e.Value;
            float k = Mathf.Clamp01(t / time);
            Vector3 p = (1 - k) * (1 - k) * start + 2 * (1 - k) * k * bend + k * k * goal;
            Vector3 v = p - last;
            if (v.sqrMagnitude > 0.000001f)
                obj.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg - 90f);   // 矢の先（絵の上）を進む向きへ
            obj.transform.position = p;
            last = p;
            yield return null;
        }
        Destroy(obj);
        onHit?.Invoke();
    }

    // ドット絵の矢（上が先端。白で作り、色は SpriteRenderer で付ける）
    static Sprite arrowSprite;
    public static Sprite ArrowSprite   // ★ 2026-11-14 光矢の雨（LightArrowRainSkill）も使う
    {
        get
        {
            if (arrowSprite != null) return arrowSprite;
            string[] rows =
            {
                "...#...",
                "..###..",
                ".#####.",
                "#######",
                "...#...",
                "...#...",
                "...#...",
                "...#...",
                "...#...",
                "...#...",
                "...#...",
                "...#...",
                "...#...",
                "..#.#..",
                ".#.#.#.",
                "#..#..#",
                ".#.#.#.",
                "#..#..#",
            };
            int w = rows[0].Length, h = rows.Length;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, h - 1 - y, rows[y][x] == '#' ? Color.white : new Color(1f, 1f, 1f, 0f));
            tex.Apply();
            arrowSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
            arrowSprite.name = "LightArrow";
            return arrowSprite;
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("届く", $"{range * Rng(lv):0.#}以内"));
        if (mode == Mode.HomingLight)
        {
            o.Add(("矢", $"{ArrowCount(level)}本（近い相手から順に追いかける）"));
            o.Add(("降るまで", "すぐ"));
        }
        else
        {
            o.Add(("扇", $"{FanAngle(level):0}°（いちばん近い相手の方向）"));
            o.Add(("遅くする", $"{Mul(slowMultiplier)}・{Sec(SlowTime(level))}"));
        }
    }
}
