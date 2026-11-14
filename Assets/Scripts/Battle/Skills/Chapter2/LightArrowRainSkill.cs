using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2章：光矢の雨（2026-11-14 作り直し。エルフの魔術師＝ボスのスキル。前は VolleySkill の「近い相手から順に追尾」）
//   プレイヤーが使う：ドラッグで小さな範囲の円の場所を決めて離す
//     → 円の中にいた相手に赤い丸の印（5体より多ければ、円の中心に近い順に矢の数まで）
//     → 使い手の足元に回る魔法陣。その円周に小さな魔法陣が開き、光の矢が生まれ、その場で回って相手を探す
//     → 印が点滅し、矢が曲射で印の相手へ飛んで刺さる。最後の 1 本は大きめ。相手が矢より少なければ同じ相手に重ねて当たる
//   敵（魔術師）が使う：プレイヤーの足元に円。印が出てから矢が飛ぶまでが予告（warn）
//   Lv3：+2本　Lv5：+2本・円の半径 +30%
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class LightArrowRainSkill : DragSkillBase
{
    public override SkillChannel Channels => SkillChannel.Damage;   // ★ 紋の経路

    // ★ 選んでいる間に白く点滅させる相手：ドラッグ中は円の中、それ以外は近い相手
    public override void CollectHighlights(List<Component> into)
    {
        if (aimRing != null && aimRing.gameObject.activeSelf) { into.AddRange(Inside(aimRing.transform.position, ArrowCount(currentLevel))); return; }
        into.AddRange(NearestOpponents(LeveledRadius(range), ArrowCount(currentLevel)));
    }

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Volley;
    public override bool PlayerUsesRange => true;      // 強化の画面に「範囲」を出す
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Point;
    protected override float DefaultEnemyWindup => 0.7f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Star;
    protected override Color SkillColor => color;
    protected override float PlayerChargeTime => 0.3f;
    public override float PreviewRadius => LeveledRadius(range);   // ドラッグ中：円を置ける距離を薄く出す

    [Header("=== 光矢の雨 ===")]
    [Tooltip("矢の数（Lv3 +2、Lv5 +2）")]
    public int arrows = 5;
    [Tooltip("円を置ける距離（レベルの rangeMultiplier を掛ける）")]
    public float range = 7f;
    [Tooltip("範囲の円の半径（Lv5 は +30%）")]
    public float markRadius = 1.4f;
    [Tooltip("矢がその場で回って相手を探す時間（秒）")]
    public float spin = 0.7f;
    [Tooltip("小さな魔法陣が並ぶ半径（使い手の足元の魔法陣の円周）")]
    public float ringRadius = 1.1f;
    [Tooltip("敵が使う時：印が出てから矢が飛ぶまで（秒）")]
    public float warn = 0.7f;
    public Color color = new Color(1f, 0.97f, 0.7f, 0.9f);
    public Color markColor = new Color(1f, 0.25f, 0.2f, 0.9f);

    Vector3 aimWorld;
    bool aimed;
    SpriteRenderer aimRing;   // ドラッグ中の範囲の円

    int ArrowCount(int level) => arrows + (level >= 3 ? 2 : 0) + (level >= 5 ? 2 : 0);
    float MarkRadius(int level) => markRadius * (level >= 5 ? 1.3f : 1f) * (IsEnemyCast ? 1f : Engrave.RangeMul);   // ★ 紋「広がり」

    protected override bool AIWantsToCast() => NearestOpponent(LeveledRadius(range)) != null;

    // ━━━ ドラッグ：円の場所を決める ━━━
    Vector3 ScreenToWorld(Vector2 screenPos)
    {
        Camera cam = Camera.main;
        if (cam == null) return CasterPosition;
        Vector3 w = cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, Mathf.Abs(cam.transform.position.z)));
        w.z = 0f;
        return w;
    }
    // 使い手から range より遠くには置けない
    Vector3 Clamp(Vector3 w)
    {
        Vector3 c = CasterPosition;
        Vector3 d = w - c; d.z = 0f;
        float r = LeveledRadius(range);
        if (d.magnitude > r) d = d.normalized * r;
        return c + d;
    }
    SpriteRenderer Ring()
    {
        if (aimRing == null)
        {
            aimRing = SkillFx.Make("LightArrowAim", SkillFx.Ring, CasterPosition, MarkRadius(currentLevel) * 2f, SkillFx.A(color, 0.85f), "Effect", 40);
            aimRing.transform.SetParent(transform, true);
        }
        SkillFx.SetDiameter(aimRing, MarkRadius(currentLevel) * 2f);
        return aimRing;
    }
    protected override void OnDragStarted(Vector2 screenPos)
    {
        SpriteRenderer r = Ring();
        r.gameObject.SetActive(true);
        r.transform.position = Clamp(ScreenToWorld(screenPos));
    }
    protected override void OnDragging(Vector2 currentPos)
    {
        SpriteRenderer r = Ring();
        r.transform.position = Clamp(ScreenToWorld(currentPos));
        r.color = SkillFx.A(color, 0.7f + 0.25f * Mathf.Sin(Time.time * 10f));
    }
    protected override void OnDragEnded(Vector2 direction)
    {
        aimWorld = aimRing != null && aimRing.gameObject.activeSelf ? aimRing.transform.position : Clamp(ScreenToWorld(dragEndPos));
        aimed = true;
        if (aimRing != null) aimRing.gameObject.SetActive(false);
    }
    protected override void OnDragCancelled()
    {
        if (aimRing != null) aimRing.gameObject.SetActive(false);
        ShowAimPreview(false);
    }
    public override void UpdateAimPreview(Vector2 screenDirection) { }   // 帯は出さない（円だけ）

    // 敵が使う：相手（プレイヤー）の足元に円
    protected override void AimAtWorld(Vector3 worldPos, Vector2 direction)
    {
        worldPos.z = 0f;
        aimWorld = Clamp(worldPos);
        aimed = true;
    }

    // ━━━ 発動 ━━━
    protected override void OnActivate()
    {
        if (aimRing != null) aimRing.gameObject.SetActive(false);
        ShowAimPreview(false);
        float damage = LevelData != null ? CalculateDamage(LevelData) : 15f;
        Vector3 center = aimed ? aimWorld : Clamp(CasterPosition + (Vector3)(fireDirection * 3f));
        aimed = false;
        StartCoroutine(Rain(center, damage));
    }

    List<Component> Inside(Vector3 center, int count)
    {
        List<Component> list = SkillEffects.OpponentsIn(caster, center, MarkRadius(currentLevel));
        list.Sort((a, b) => Vector2.Distance(center, a.transform.position).CompareTo(Vector2.Distance(center, b.transform.position)));
        if (list.Count > count) list.RemoveRange(count, list.Count - count);
        return list;
    }
    static bool Gone(Component c) => c == null || (c is EnemyController e && e.IsDeadNow);

    IEnumerator Rain(Vector3 center, float damage)
    {
        int n = ArrowCount(currentLevel);
        float mr = MarkRadius(currentLevel);
        Vector3 from = CasterPosition;

        // ① 範囲の円が光り、中の相手に赤い印
        SkillFx.Burst(center, mr * 2f, mr * 2.3f, SkillFx.A(color, 0.6f), 0.5f, SkillFx.Ring);
        List<Component> targets = Inside(center, n);
        List<SpriteRenderer> marks = new List<SpriteRenderer>();
        foreach (Component t in targets)
        {
            SpriteRenderer m = SkillFx.Make("LightArrowMark", SkillFx.Ring, t.transform.position + Vector3.up * 0.1f, 1.0f, markColor, "Effect", 50);
            marks.Add(m);
        }

        // ② 足元に回る魔法陣、円周に小さな魔法陣と矢
        float wait = spin + (IsEnemyCast ? warn : 0f);
        MagicCircleFx.Spawn(from, 2.6f, color, MagicCircleTextures.Style.Star, wait + 0.6f, CasterTransform, "Shadow", 2, 0.25f);
        List<Transform> arrowObjs = new List<Transform>();
        for (int i = 0; i < n; i++)
        {
            float ang = (90f + 360f * i / n) * Mathf.Deg2Rad;
            Vector3 p = from + new Vector3(Mathf.Cos(ang) * ringRadius, Mathf.Sin(ang) * ringRadius * 0.6f + 0.1f, 0f);
            MagicCircleFx.Spawn(p, 0.55f, color, MagicCircleTextures.Style.Rune, wait + 0.2f, null, "Effect", 11, 0.2f);
            arrowObjs.Add(MakeArrow(p, i == n - 1 ? 1.3f : 1f));
        }
        SkillParticles.Gather(from, color, 1.6f, wait);

        // ③ その場で回って相手を探す（印は相手に付いていく）
        float t0 = Time.time;
        while (Time.time - t0 < wait)
        {
            float k = (Time.time - t0) / wait;
            foreach (Transform a in arrowObjs) if (a != null) a.Rotate(0f, 0f, (420f + 600f * k) * Time.deltaTime);
            for (int i = 0; i < marks.Count; i++)
                if (marks[i] != null && !Gone(targets[i])) marks[i].transform.position = targets[i].transform.position + Vector3.up * 0.1f;
            yield return null;
        }

        // 相手がいなければ、矢は散って消える
        targets.RemoveAll(Gone);
        if (targets.Count == 0)
        {
            foreach (Transform a in arrowObjs) if (a != null) { SkillParticles.Burst(a.position, color, 8, 1.8f, 0.3f, 0.08f); Destroy(a.gameObject); }
            foreach (SpriteRenderer m in marks) if (m != null) Destroy(m.gameObject);
            yield break;
        }

        // ④ 印が点滅 → 矢が曲射で飛ぶ
        foreach (SpriteRenderer m in marks) if (m != null) StartCoroutine(Blink(m));
        yield return new WaitForSeconds(0.25f);
        for (int i = 0; i < arrowObjs.Count; i++)
        {
            Transform a = arrowObjs[i];
            if (a == null) continue;
            Component target = targets[i % targets.Count];
            if (Gone(target)) { Destroy(a.gameObject); continue; }
            bool last = i == arrowObjs.Count - 1;
            Vector3 start = a.position;
            Vector3 tp0 = target.transform.position;
            Vector3 bend = Vector3.Lerp(start, tp0, 0.45f) + Vector3.up * (2.6f + 0.4f * (i % 3)) + Vector3.right * ((i % 2 == 0 ? 1f : -1f) * 0.6f);
            int idx = i;
            StartCoroutine(Fly(a, bend, () => Gone(target) ? (Vector3?)null : target.transform.position + Vector3.up * 0.2f, last ? 0.42f : 0.36f, () =>
            {
                if (idx < marks.Count && marks[idx] != null) Destroy(marks[idx].gameObject);
                if (Gone(target)) return;
                Vector3 tp = target.transform.position + Vector3.up * 0.2f;
                SkillFx.Burst(tp, 0.25f, last ? 1.8f : 1.2f, Color.white, last ? 0.35f : 0.25f, SkillFx.Glow);
                SkillFx.Burst(tp, 0.3f, last ? 2.2f : 1.4f, SkillFx.A(color, 0.8f), 0.3f, SkillFx.Ring);
                SkillParticles.Burst(tp, color, last ? 18 : 10, 2.8f, 0.3f, 0.1f);
                CameraShake.Shake(last ? 0.12f : 0.05f, 0.15f);
                SkillEffects.Damage(caster, target, damage);
            }));
            yield return new WaitForSeconds(last ? 0.16f : 0.08f);
        }
        yield return new WaitForSeconds(1f);
        foreach (SpriteRenderer m in marks) if (m != null) Destroy(m.gameObject);
    }

    IEnumerator Blink(SpriteRenderer m)
    {
        for (int i = 0; i < 4 && m != null; i++)
        {
            m.color = i % 2 == 0 ? Color.white : markColor;
            SkillFx.SetDiameter(m, i % 2 == 0 ? 1.25f : 1.0f);
            yield return new WaitForSeconds(0.06f);
        }
    }

    // 光の矢（ドット絵・光の尾・ぼんやりした光）。VolleySkill と同じ絵
    Transform MakeArrow(Vector3 pos, float scale)
    {
        GameObject obj = new GameObject("LightArrow");
        obj.transform.position = pos;
        SpriteRenderer head = obj.AddComponent<SpriteRenderer>();
        head.sprite = VolleySkill.ArrowSprite;
        head.color = Color.Lerp(color, Color.white, 0.35f);
        RenderLayers.Set(head, "Effect");
        head.sortingOrder = 12;
        obj.transform.localScale = Vector3.one * 1.5f * scale;
        SpriteRenderer halo = SkillFx.Make("ArrowHalo", SkillFx.Glow, pos, 0.8f * scale, SkillFx.A(color, 0.55f), "Effect", 11, obj.transform);
        halo.transform.localPosition = new Vector3(0f, 0.15f, 0f);
        halo.transform.localScale /= Mathf.Max(0.01f, 1.5f * scale);
        TrailRenderer trail = obj.AddComponent<TrailRenderer>();
        trail.time = 0.16f;
        trail.minVertexDistance = 0.02f;
        trail.widthCurve = new AnimationCurve(new Keyframe(0f, 0.18f * scale), new Keyframe(1f, 0f));
        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null) trail.material = new Material(shader);
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(color, 1f) },
                  new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
        trail.colorGradient = g;
        trail.emitting = false;   // 回っている間は尾を出さない
        RenderLayers.Set(trail, "Effect");
        trail.sortingOrder = 10;
        return obj.transform;
    }

    // start → bend を通る弧で目標へ。進む向きを向く。着いたら onHit
    IEnumerator Fly(Transform obj, Vector3 bend, System.Func<Vector3?> end, float time, System.Action onHit)
    {
        TrailRenderer trail = obj.GetComponent<TrailRenderer>();
        if (trail != null) { trail.Clear(); trail.emitting = true; }
        Vector3 start = obj.position, last = start, goal = end() ?? start;
        float t = 0f;
        while (t < time && obj != null)
        {
            t += Time.deltaTime;
            Vector3? e = end();
            if (e != null) goal = e.Value;
            float k = Mathf.Clamp01(t / time);
            Vector3 p = (1 - k) * (1 - k) * start + 2 * (1 - k) * k * bend + k * k * goal;
            Vector3 v = p - last;
            if (v.sqrMagnitude > 0.000001f)
                obj.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg - 90f);
            obj.position = p;
            last = p;
            yield return null;
        }
        if (obj != null) Destroy(obj.gameObject);
        onHit?.Invoke();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (aimRing != null) Destroy(aimRing.gameObject);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("置ける距離", $"{range * Rng(lv):0.#}以内（ドラッグで円の場所を決める）"));
        o.Add(("範囲の円", $"半径{markRadius * (level >= 5 ? 1.3f : 1f):0.#}"));
        o.Add(("矢", $"{ArrowCount(level)}本（円の中心に近い相手から順。相手が少なければ重ねて当たる）"));
        o.Add(("飛ぶまで", $"{Sec(spin)}（その場で回って探す）"));
    }
}
