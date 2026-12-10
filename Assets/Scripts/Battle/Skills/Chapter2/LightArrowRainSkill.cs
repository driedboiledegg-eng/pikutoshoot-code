using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2章：光矢の雨（2026-11-14 作り直し。エルフの魔術師＝ボスのスキル。前は VolleySkill の「近い相手から順に追尾」）
//   プレイヤーが使う：ドラッグで小さな範囲の円の場所を決めて離す
//     → 円の中にいた相手に赤い丸の印（5体より多ければ、円の中心に近い順に矢の数まで）
//     → 使い手の足元に大きな二重の魔法陣（外は縮みながら、内は広がりながら現れる）
//     → 外の輪と内の輪の間（ベアリングの玉の位置）に小さな魔法陣が 1 つずつゆっくり開き、光が集まって光の矢がゆっくり生まれる
//     → 全部そろったら、小さな魔法陣と矢がいっしょに使い手の周りを公転する。矢はその場で回って相手を探す
//     → 飛ぶ番の矢は止まって相手を向き、一拍おいて曲射で飛んで刺さる（小さな魔法陣は閉じる）。最後の 1 本は大きめ
//        相手が矢より少なければ同じ相手に重ねて当たる
//   敵（魔術師）が使う：プレイヤーの足元に円。印が出てから矢が飛ぶまで（魔法陣〜公転）が予告
//   ★ 2026-11-14 2 回目：矢の絵を木葉の弓の光の矢（arrowSprite）に、生成から発射までをゆっくり・魔法陣を大きく
//   Lv3：+2本　Lv5：+2本・円の半径 +30%
//   ★ 2026-11-14 3 回目（docs/CHAPTER2_SKILL_REDESIGN.md §9 型A「狙った少数を深く刺す」）：円は画面の中にしか置けない（端から 0.5 内側まで）。矢 5/5/7/7/9 本、1 本＝狼の HP の 5〜6 割、
//     円の半径 1.4（Lv5 1.8）、MP 35〜29・CT 14〜13（最後の矢が刺さってから）。敵の番は矢が生まれている間〜公転の間にすくむ・倒れると、飛んでいない矢は散る。敵の 1 本は半分
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class LightArrowRainSkill : DragSkillBase
{
    protected override bool StunCancelsWindup => true;   // ★ 2026-11-14 2章 §0：予告の間にすくんだら取りやめ
    public override SkillChannel Channels => SkillChannel.Cast | SkillChannel.Damage | SkillChannel.Range;   // ★ 紋の経路
    public override bool PlayerUsesDuration => false;
    static readonly int[] ArrowTable = { 5, 5, 7, 7, 9 };
    [Tooltip("円の中心を置ける範囲：画面の端からこの距離（マス）内側まで")]
    public float screenInset = 0.5f;
    [Tooltip("敵（魔術師）の 1 本のダメージの倍率（プレイヤーに全部重なるので抑える）")]
    public float enemyDamageScale = 0.5f;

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
    public override float PreviewRadius => 0f;   // 置ける範囲は画面の中（円だけ出す）

    [Header("=== 光矢の雨 ===")]
    [Tooltip("矢の数（Lv3 +2、Lv5 +2）")]
    public int arrows = 5;
    [Tooltip("円を置ける距離（レベルの rangeMultiplier を掛ける）")]
    public float range = 7f;
    [Tooltip("範囲の円の半径（Lv5 は +30%）")]
    public float markRadius = 1.4f;
    [Tooltip("矢の絵（上が先端。無ければコードで描いた矢）")]
    public Sprite arrowSprite;
    [Tooltip("足元の大きな魔法陣の直径（外側。内側はその 55%）")]
    public float bigCircle = 3.6f;
    [Tooltip("二重の魔法陣が現れるのにかける秒")]
    public float circleIn = 0.7f;
    [Tooltip("小さな魔法陣を 1 つ開くごとの間隔（秒）と、光が集まって矢ができるまでの秒")]
    public float perArrow = 0.32f;
    public float gather = 0.6f;
    [Tooltip("そろった矢が使い手の周りを公転する秒と、1 本ずつ飛ぶ間隔（秒）")]
    public float orbit = 1.0f;
    public float fireGap = 0.22f;
    [Tooltip("飛ぶ前に止まって相手を向いている秒")]
    public float aimPause = 0.15f;
    public Color color = new Color(1f, 0.97f, 0.7f, 0.9f);
    public Color markColor = new Color(1f, 0.25f, 0.2f, 0.9f);

    Vector3 aimWorld;
    bool aimed;
    SpriteRenderer aimRing;   // ドラッグ中の範囲の円

    int ArrowCount(int level) => ArrowTable[Mathf.Clamp(level, 1, 5) - 1];
    float RingRadius => bigCircle * 0.5f * 0.775f;   // 小さな魔法陣は外の輪（1.0）と内の輪（0.55）の間（ベアリングの玉）
    float Lead(int level) => circleIn + perArrow * ArrowCount(level) + gather + orbit;   // 印が付いてから最初の矢が飛ぶまで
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
    // ★ 2026-11-14 円は画面の中にしか置けない（中心が画面の端から screenInset 内側まで）
    Vector3 Clamp(Vector3 w)
    {
        Camera cam = Camera.main;
        w.z = 0f;
        if (cam == null) return w;
        float h = cam.orthographicSize, wd = h * cam.aspect;
        Vector3 c = cam.transform.position;
        w.x = Mathf.Clamp(w.x, c.x - wd + screenInset, c.x + wd - screenInset);
        w.y = Mathf.Clamp(w.y, c.y - h + screenInset, c.y + h - screenInset);
        return w;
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
    // ★ 2026-11-15 重ねて装備した時、待ち時間の間は重ねた方が動く。狙った円の場所をそのまま写す
    protected override void CopyAimFrom(SkillBase other)
    {
        base.CopyAimFrom(other);
        if (other is LightArrowRainSkill d && d.aimed) { aimWorld = d.aimWorld; aimed = true; d.aimed = false; }
    }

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
        float damage = (LevelData != null ? CalculateDamage(LevelData) : 15f) * (IsEnemyCast ? enemyDamageScale : 1f);
        Vector3 center = aimed ? aimWorld : Clamp(CasterPosition + (Vector3)(fireDirection * 3f));
        aimed = false;
        if (!IsEnemyCast) HoldCooldown(Lead(currentLevel) + fireGap * ArrowCount(currentLevel) * 1.5f + 0.5f + aimPause * ArrowCount(currentLevel));   // ★ 最後の矢が刺さってから CT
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

    class ArrowObj
    {
        public Transform slot;          // 輪の上を動く台（小さな魔法陣と矢が乗る）
        public MagicCircleFx circle;    // 小さな魔法陣（台に付いていく）
        public Transform root;          // 矢（飛ぶ時に台から外れる）
        public SpriteRenderer head, halo; public TrailRenderer trail;
        public float angle; public bool launched, aiming;
    }

    IEnumerator Rain(Vector3 center, float damage)
    {
        int n = ArrowCount(currentLevel);
        float mr = MarkRadius(currentLevel);
        Vector3 from = CasterPosition;
        float lead = Lead(currentLevel);

        // ① 範囲の円が光り、中の相手に赤い印（印は相手に付いていく）
        SkillFx.Burst(center, mr * 2f, mr * 2.3f, SkillFx.A(color, 0.6f), 0.5f, SkillFx.Ring);
        List<Component> targets = Inside(center, n);
        List<SpriteRenderer> marks = new List<SpriteRenderer>();
        foreach (Component t in targets)
            marks.Add(SkillFx.Make("LightArrowMark", SkillFx.TargetRing, t.transform.position + Vector3.up * 0.1f, 1.0f, markColor, "Effect", 50));
        bool done = false;
        StartCoroutine(FollowMarks(marks, targets, () => done));

        // ② 足元に大きな二重の魔法陣：外は縮みながら、内は広がりながら現れる
        float life = lead + fireGap * n + 1.2f;
        MagicCircleFx outer = MagicCircleFx.Spawn(from, bigCircle, color, MagicCircleTextures.Style.Star, life, CasterTransform, "Shadow", 2, circleIn);
        MagicCircleFx inner = MagicCircleFx.Spawn(from, bigCircle * 0.55f, SkillFx.A(Color.Lerp(color, Color.white, 0.3f), color.a), MagicCircleTextures.Style.Rune, life, CasterTransform, "Shadow", 5, circleIn);
        StartCoroutine(ScaleIn(outer.transform, 1.4f, circleIn));
        StartCoroutine(ScaleIn(inner.transform, 0.5f, circleIn));
        yield return new WaitForSeconds(circleIn);

        // ③ 外の輪の上に小さな魔法陣を 1 つずつ開き、光が集まって矢がゆっくり生まれる
        List<ArrowObj> arrowObjs = new List<ArrowObj>();
        EnemyController self = caster is EnemySkillCaster ecs ? ecs.Enemy : null;
        bool EnemyDown() => IsEnemyCast && (self == null || self.IsDeadNow || (self.Status != null && self.Status.Stunned));
        for (int i = 0; i < n; i++)
        {
            // ★ 2026-11-14 敵：矢が生まれている間にすくむ・倒れると、まだ飛んでいない矢は散って消える
            if (EnemyDown())
            {
                done = true;
                foreach (ArrowObj a0 in arrowObjs) { if (a0.root != null) SkillParticles.Burst(a0.root.position, color, 8, 1.8f, 0.3f, 0.08f); Scrap(a0); }
                foreach (SpriteRenderer m in marks) if (m != null) Destroy(m.gameObject);
                if (outer != null) outer.Close(); if (inner != null) inner.Close();
                yield break;
            }
            float ang = 90f + 360f * i / n;
            ArrowObj a = MakeArrow(ArrowPos(ang), ang, i == n - 1 ? 1.3f : 1f);
            a.angle = ang;
            a.slot = new GameObject("ArrowSlot").transform;
            a.slot.position = a.root.position;
            a.root.SetParent(a.slot, true);
            a.circle = MagicCircleFx.Spawn(a.slot.position, 0.7f, color, MagicCircleTextures.Style.Rune, life - circleIn - perArrow * i, a.slot, "Shadow", 9, 0.3f);   // 大きな魔法陣（2・5）より上
            arrowObjs.Add(a);
            SkillParticles.Gather(a.slot.position, color, 0.9f, gather);
            StartCoroutine(FormArrow(a, gather));
            yield return new WaitForSeconds(perArrow);
        }
        yield return new WaitForSeconds(gather * 0.8f);

        // ④ そろった矢が使い手の周りを公転する（飛んだ矢は抜ける）
        StartCoroutine(Orbit(arrowObjs, () => done));
        for (float t = 0f; t < orbit; t += Time.deltaTime)
        {
            if (EnemyDown()) break;   // ★ 公転の間にすくむ・倒れると散る
            yield return null;
        }

        // 相手がいなければ（敵の番で取りやめになった時も）、矢は散って消える
        targets.RemoveAll(Gone);
        if (targets.Count == 0 || EnemyDown())
        {
            done = true;
            foreach (ArrowObj a in arrowObjs) { if (a.root != null) SkillParticles.Burst(a.root.position, color, 8, 1.8f, 0.3f, 0.08f); Scrap(a); }
            foreach (SpriteRenderer m in marks) if (m != null) Destroy(m.gameObject);
            yield break;
        }

        // ⑤ 印が点滅 → 1 本ずつ曲射で飛ぶ
        foreach (SpriteRenderer m in marks) if (m != null) StartCoroutine(Blink(m));
        yield return new WaitForSeconds(0.2f);
        for (int i = 0; i < arrowObjs.Count; i++)
        {
            ArrowObj a = arrowObjs[i];
            if (a.root == null) continue;
            Component target = targets[i % targets.Count];
            if (Gone(target)) { a.launched = true; Scrap(a); continue; }
            bool last = i == arrowObjs.Count - 1;
            // ピタッと止まって相手を向き、一拍おいて飛ぶ
            a.aiming = true;
            Vector2 look = target.transform.position - a.root.position;
            if (look.sqrMagnitude > 0.0001f) a.root.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(look.y, look.x) * Mathf.Rad2Deg - 90f);
            SkillFx.Burst(a.root.position, 0.3f, 0.9f, Color.white, 0.15f, SkillFx.Glow);
            yield return new WaitForSeconds(aimPause);
            if (a.root == null) continue;
            a.launched = true;
            a.root.SetParent(null, true);
            if (a.circle != null) a.circle.Close();
            if (a.slot != null) Destroy(a.slot.gameObject, 0.5f);
            Vector3 start = a.root.position;
            Vector3 tp0 = target.transform.position;
            Vector3 bend = Vector3.Lerp(start, tp0, 0.45f) + Vector3.up * (2.8f + 0.4f * (i % 3)) + Vector3.right * ((i % 2 == 0 ? 1f : -1f) * 0.7f);
            int idx = i;
            StartCoroutine(Fly(a, bend, () => Gone(target) ? (Vector3?)null : target.transform.position + Vector3.up * 0.2f, last ? 0.5f : 0.42f, () =>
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
            yield return new WaitForSeconds(last ? fireGap * 1.5f : fireGap);
        }
        done = true;
        yield return new WaitForSeconds(1f);
        foreach (SpriteRenderer m in marks) if (m != null) Destroy(m.gameObject);
        foreach (ArrowObj a in arrowObjs) if (!a.launched) Scrap(a);
    }

    // 矢と台と小さな魔法陣を片づける
    void Scrap(ArrowObj a)
    {
        if (a.circle != null) a.circle.Close();
        if (a.root != null) Destroy(a.root.gameObject);
        if (a.slot != null) Destroy(a.slot.gameObject, 0.5f);
    }

    // 輪の上の位置（大きな魔法陣は真円なので、こちらも真円）
    Vector3 ArrowPos(float angleDeg)
    {
        float r = Mathf.Deg2Rad * angleDeg;
        return CasterPosition + new Vector3(Mathf.Cos(r) * RingRadius, Mathf.Sin(r) * RingRadius, 0f);
    }

    // 魔法陣を from 倍の大きさから 1 倍へ（外は縮む、内は広がる）
    IEnumerator ScaleIn(Transform t, float fromScale, float time)
    {
        float t0 = Time.time;
        while (t != null && Time.time - t0 < time)
        {
            float k = Mathf.SmoothStep(0f, 1f, (Time.time - t0) / time);
            t.localScale = Vector3.one * Mathf.Lerp(fromScale, 1f, k);
            yield return null;
        }
        if (t != null) t.localScale = Vector3.one;
    }

    // 印は相手に付いていく
    IEnumerator FollowMarks(List<SpriteRenderer> marks, List<Component> targets, System.Func<bool> until)
    {
        while (!until())
        {
            for (int i = 0; i < marks.Count && i < targets.Count; i++)
                if (marks[i] != null && !Gone(targets[i])) marks[i].transform.position = targets[i].transform.position + Vector3.up * 0.1f;
            yield return null;
        }
    }

    // 光が集まって矢がゆっくり現れる（薄く小さく → はっきり）
    IEnumerator FormArrow(ArrowObj a, float time)
    {
        float t0 = Time.time;
        Vector3 full = a.head.transform.localScale;
        while (a.root != null && Time.time - t0 < time)
        {
            float k = Mathf.SmoothStep(0f, 1f, (Time.time - t0) / time);
            a.head.color = SkillFx.A(Color.Lerp(color, Color.white, 0.35f), k);
            a.head.transform.localScale = full * Mathf.Lerp(0.4f, 1f, k);
            a.halo.color = SkillFx.A(color, 0.6f * k);
            yield return null;
        }
        if (a.root != null)
        {
            a.head.color = Color.Lerp(color, Color.white, 0.35f);
            a.head.transform.localScale = full;
            SkillFx.Burst(a.root.position, 0.2f, 0.9f, Color.white, 0.2f, SkillFx.Glow);
        }
    }

    // まだ飛んでいない矢が、小さな魔法陣（台）ごと使い手の周りを公転する。矢はその場で回って相手を探す。
    // 飛ぶ番になった矢（aiming）は止まる
    IEnumerator Orbit(List<ArrowObj> arrowObjs, System.Func<bool> until)
    {
        const float Speed = 70f, Search = 300f;   // 公転・探す回転（度／秒）
        while (!until())
        {
            bool any = false;
            foreach (ArrowObj a in arrowObjs)
            {
                if (a.launched || a.aiming || a.root == null || a.slot == null) continue;
                any = true;
                a.angle += Speed * Time.deltaTime;
                a.slot.position = ArrowPos(a.angle);
                a.root.Rotate(0f, 0f, Search * Time.deltaTime);
            }
            if (!any) yield break;
            yield return null;
        }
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

    // 光の矢（絵は arrowSprite。無ければコードで描いた矢）：根元（向きを持つ）＋ 絵 ＋ ぼんやりした光 ＋ 光の尾
    ArrowObj MakeArrow(Vector3 pos, float angleDeg, float scale)
    {
        ArrowObj a = new ArrowObj();
        GameObject root = new GameObject("LightArrow");
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);   // 外向き（公転が始まると進む向きへ）
        a.root = root.transform;
        GameObject headObj = new GameObject("Head");
        headObj.transform.SetParent(root.transform, false);
        a.head = headObj.AddComponent<SpriteRenderer>();
        a.head.sprite = arrowSprite != null ? arrowSprite : VolleySkill.ArrowSprite;
        a.head.color = SkillFx.A(color, 0f);
        RenderLayers.Set(a.head, "Effect");
        a.head.sortingOrder = 12;
        SkillFx.SetLongestSide(a.head, 1.4f * scale);
        a.halo = SkillFx.Make("ArrowHalo", SkillFx.Glow, pos, 0.9f * scale, SkillFx.A(color, 0f), "Effect", 11, root.transform);
        a.halo.transform.localPosition = new Vector3(0f, 0.1f, 0f);
        a.trail = root.AddComponent<TrailRenderer>();
        a.trail.time = 0.18f;
        a.trail.minVertexDistance = 0.02f;
        a.trail.widthCurve = new AnimationCurve(new Keyframe(0f, 0.2f * scale), new Keyframe(1f, 0f));
        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null) a.trail.material = new Material(shader);
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(color, 1f) },
                  new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
        a.trail.colorGradient = g;
        a.trail.emitting = false;   // 飛ぶまで尾は出さない
        RenderLayers.Set(a.trail, "Effect");
        a.trail.sortingOrder = 10;
        return a;
    }

    // start → bend を通る弧で目標へ。進む向きを向く。着いたら onHit
    IEnumerator Fly(ArrowObj a, Vector3 bend, System.Func<Vector3?> end, float time, System.Action onHit)
    {
        Transform obj = a.root;
        if (a.trail != null) { a.trail.Clear(); a.trail.emitting = true; }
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
        o.Add(("置ける所", "画面の中（ドラッグで円の場所を決める）"));
        o.Add(("範囲の円", $"半径{markRadius * (level >= 5 ? 1.3f : 1f):0.#}"));
        o.Add(("矢", $"{ArrowCount(level)}本（円の中心に近い相手から順。相手が少なければ重ねて当たる）"));
        o.Add(("飛ぶまで", $"{Sec(Lead(level))}（魔法陣 → 矢が 1 本ずつ生まれる → 公転 → 1 本ずつ飛ぶ）"));
        o.Add(("CT", "最後の矢が刺さってから"));
    }
}
