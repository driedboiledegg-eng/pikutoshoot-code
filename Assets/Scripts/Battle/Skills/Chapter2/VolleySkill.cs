using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 2章：矢雨（浅瀬の弓長。2026-10-28。2026-11-14 作り直し：docs/CHAPTER2_SKILL_REDESIGN.md §5）ドラッグ・型A「敷く矢の原」
//   役：場に残る（遅くする・後から来た敵にも効く）＋面ダメージ（浅く）。ドラッグで向きを決める。扇 70°（Lv5 100°）、届く距離 2.2
//   矢を波で射る：1 波 5 本を 0.4 秒おき（3〜4 波）。刺さった所の近く（半径 0.5）の敵にダメージ（狼の HP の 2〜2.6 割）。刺さった矢が矢の原になって残り（5〜6 秒）、中の敵は遅い（0.6 倍、Lv5 0.5 倍）。
//   初めて入った敵は足に矢が刺さってひるむ（0.3 秒、Lv5 0.5 秒）。CT は矢の原が消えてから。MP 30〜24・CT 15〜14。コスト 12
//   演出：狙う向きの結晶の手前に金色の半月（弓）の魔法陣、光の弦が引き絞られる → 弧に沿って矢が 5 本並んで震える → 弦が鳴る音の輪 → 山なりに飛んで刺さる → 次の波。
//         矢の原：刺さった矢が淡く光り、矢どうしが金色の光の線で網のようにつながる。中の敵の足元に矢の影、初めて入った敵は足に小さな光。終わると矢が 1 本ずつ粒に
//   敵（浅瀬の弓長・魔法陣あり）：弓を空へ構える（0.8 秒）と星の魔法陣、扇の地面が光る → 3 波。矢の原は 3 秒、プレイヤーが中にいる間は武器の攻撃の速さ 0.8 倍。射っている途中で弓長がすくむ・倒れると残りの波は来ない
public class VolleySkill : DragSkillBase
{
    public override SkillChannel Channels => SkillChannel.Cast | SkillChannel.Damage | SkillChannel.Status | SkillChannel.Range | SkillChannel.Duration;
    protected override bool StunCancelsWindup => true;

    public override void CollectHighlights(List<Component> into)
    {
        Vector2 dir = AimDir();
        float half = FanAngle(currentLevel) * 0.5f;
        foreach (Component t in SkillEffects.OpponentsIn(caster, CasterPosition, reach))
            if (Vector2.Angle(dir, t.transform.position - CasterPosition) <= half) into.Add(t);
    }

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Quiet;
    protected override float PlayerChargeTime => 0.5f;
    public override bool PlayerUsesRange => false;
    public override bool PlayerUsesDuration => false;
    public enum Mode { HomingLight, Fan }   // 以前の値（Prefab に残っていても使わない。今は Fan だけ）

    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Point;
    protected override float DefaultEnemyWindup => 0.8f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Star;
    protected override Color SkillColor => color;

    [Header("=== 矢雨 ===")]
    [Tooltip("届く距離（画面に収める）")]
    public float reach = 2.2f;
    [Tooltip("1 波の矢の本数と、波の間隔（秒）")]
    public int arrowsPerWave = 5;
    public float waveGap = 0.4f;
    [Tooltip("刺さった所の近くの敵に当たる半径")]
    public float hitRadius = 0.5f;
    [Tooltip("敵（弓長）：波の数・矢の原の秒数・中のプレイヤーの武器の速さ")]
    public int enemyWaves = 3;
    public float enemyField = 3f;
    public float enemyHinder = 0.8f;
    [Tooltip("矢の絵（上が先端。無ければコードで描いた矢）")]
    public Sprite arrowSprite;
    public Color color = new Color(1f, 0.9f, 0.5f, 0.9f);
    // 以前の値（Prefab に残っていても使わない）
    [HideInInspector] public Mode mode = Mode.Fan;
    [HideInInspector] public int arrows = 5;
    [HideInInspector] public float range = 7f;
    [HideInInspector] public float fanAngle = 70f;
    [HideInInspector] public float slowMultiplier = 1f;
    [HideInInspector] public float slowDuration = 2f;
    [HideInInspector] public float fieldDuration = 4f;
    [HideInInspector] public float fieldSlow = 0.7f;
    [HideInInspector] public float warn = 0.5f;

    static readonly int[] Waves = { 3, 3, 4, 4, 4 };
    static readonly float[] Field = { 5f, 5f, 6f, 6f, 6f };
    static readonly float[] Slow = { 0.6f, 0.6f, 0.6f, 0.6f, 0.5f };
    static readonly float[] Flinch = { 0.3f, 0.3f, 0.3f, 0.3f, 0.5f };
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;
    float FanAngle(int level) => level >= 5 ? 100f : 70f;

    Vector2 AimDir()
    {
        if (fireDirection.sqrMagnitude > 0.0001f) return fireDirection.normalized;
        Transform t = NearestOpponent();
        return t != null ? (Vector2)(t.position - CasterPosition).normalized : Vector2.up;
    }

    // ★ 狙う：扇の帯（画面に収まる長さ）
    public override void ShowAimPreview(bool on)
    {
        if (!on || !CasterAlive) { base.ShowAimPreview(false); return; }
        float half = FanAngle(currentLevel) * 0.5f;
        AimPreview.ShowLane(CasterTransform, AimDir(), reach, 0.3f, endCircle: false, angleOffsets: new[] { -half, -half * 0.5f, 0f, half * 0.5f, half });
    }
    public override void UpdateAimPreview(Vector2 screenDirection)
    {
        if (screenDirection.sqrMagnitude > 4f) AimPreview.SetDirection(screenDirection);
    }
    protected override bool AIWantsToCast() => NearestOpponent(reach + 1f) != null;

    // ─── ため：プレイヤーは光の弓（半月の魔法陣）が引き絞られる。敵は扇の地面が光る ───
    SpriteRenderer bowArc, bowString;
    Coroutine chargeFx;
    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        SkillCastFx.Charge c = base.BeginChargeFx(duration);
        if (IsEnemyCast) { chargeFx = StartCoroutine(EnemyFanGlow(duration)); return c; }
        chargeFx = StartCoroutine(DrawBow(duration));
        return c;
    }
    protected override void OnChargeCancelled() { if (chargeFx != null) StopCoroutine(chargeFx); ClearBow(); }
    void ClearBow()
    {
        if (bowArc != null) Destroy(bowArc.gameObject);
        if (bowString != null) Destroy(bowString.gameObject);
        bowArc = null; bowString = null;
    }
    Vector3 BowPos(Vector2 dir) => CasterPosition + (Vector3)(dir * 0.8f) + Vector3.up * 0.2f;

    IEnumerator DrawBow(float d)
    {
        Vector2 dir = AimDir();
        Sprite arc = MagicCircleTextures.Get(MagicCircleTextures.Style.Rune, MagicCircleTextures.Layer.Outer);
        bowArc = SkillFx.Make("LightBow", arc, BowPos(dir), 0.1f, SkillFx.A(color, 0f), "Effect", 12);
        bowString = SkillFx.Make("BowString", SkillFx.Glow, BowPos(dir), 0.1f, SkillFx.A(Color.white, 0f), "Effect", 13);
        // 半月：魔法陣の外の輪を窓で半分だけ見せる
        GameObject m = new GameObject("BowMask");
        m.transform.SetParent(bowArc.transform, false);
        SpriteMask mask = m.AddComponent<SpriteMask>();
        mask.sprite = SkillFx.Square;
        // 親の絵は 1 単位＝直径。前半分（local +y）だけを見せる窓
        m.transform.localPosition = new Vector3(0f, 0.3f, 0f);
        m.transform.localScale = new Vector3(1.2f, 0.6f, 1f);
        bowArc.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
        for (float t = 0f; ; t += Time.deltaTime)
        {
            float k = Mathf.Clamp01(t / Mathf.Max(0.1f, d));
            dir = AimDir();
            Vector3 p = BowPos(dir);
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            if (bowArc == null) yield break;
            bowArc.transform.position = p;
            bowArc.transform.rotation = Quaternion.Euler(0f, 0f, ang);
            SkillFx.SetDiameter(bowArc, 1.3f);
            bowArc.color = SkillFx.A(color, 0.9f * Mathf.Clamp01(t * 5f));
            // 弦：引き絞られる（結晶側へ下がる）
            float pull = 0.1f + 0.35f * k;
            Vector3 mid = p - (Vector3)(dir * pull);
            bowString.transform.position = mid;
            bowString.transform.rotation = Quaternion.Euler(0f, 0f, ang);
            float native = bowString.sprite.bounds.size.x;
            bowString.transform.localScale = new Vector3(1.2f / native, 0.04f / native, 1f);
            bowString.color = SkillFx.A(Color.white, 0.8f * Mathf.Clamp01(t * 5f));
            yield return null;
        }
    }

    IEnumerator EnemyFanGlow(float d)
    {
        Vector3 from = CasterPosition;
        Transform t = NearestOpponent();
        Vector2 dir = t != null ? (Vector2)(t.position - from).normalized : Vector2.down;
        float half = FanAngle(currentLevel) * 0.5f;
        for (float e = 0f; e < d; e += 0.25f)
        {
            for (int i = -3; i <= 3; i++)
            {
                Vector2 dd = Quaternion.Euler(0f, 0f, half * i / 3f) * dir;
                SkillFx.Beam(from, from + (Vector3)(dd * reach), SkillFx.A(color, 0.4f), 0.3f, 0.35f);
            }
            yield return new WaitForSeconds(0.25f);
        }
    }

    protected override void OnActivate()
    {
        if (chargeFx != null) StopCoroutine(chargeFx);
        SkillLevelData lv = LevelData;
        float damage = lv != null ? CalculateDamage(lv) : 14f;
        int i = I(currentLevel);
        Vector2 dir = AimDir();
        if (IsEnemyCast)
        {
            Transform t = NearestOpponent();
            dir = t != null ? (Vector2)(t.position - CasterPosition).normalized : Vector2.down;
            StartCoroutine(Rain(dir, 70f * 0.5f, enemyWaves, damage, enemyField, enemyHinder, 0f, true));
            return;
        }
        float field = Field[i] * Engrave.DurationMul;   // 紋「長持ち」
        HoldCooldown(Waves[i] * waveGap + 0.5f + field);
        StartCoroutine(Rain(dir, FanAngle(currentLevel) * 0.5f, Waves[i], damage, field, Slow[i], Flinch[i], false));
    }

    IEnumerator Rain(Vector2 dir, float half, int waves, float damage, float fieldTime, float slow, float flinch, bool enemy)
    {
        Vector3 from = CasterPosition;
        float r = reach * (enemy ? 1f : Engrave.RangeMul);
        List<GameObject> stuck = new List<GameObject>();
        List<Vector3> spots = new List<Vector3>();
        EnemyController self = caster is EnemySkillCaster ec ? ec.Enemy : null;
        for (int w = 0; w < waves; w++)
        {
            // 射っている途中で弓長がすくむ・倒れる：残りの波は来ない
            if (enemy && (self == null || self.IsDeadNow || (self.Status != null && self.Status.Stunned))) break;
            if (!CasterAlive) break;
            from = CasterPosition;
            // 弓の弧に沿って矢が 1 本ずつ形になって並び、震える（0.06 秒おき）
            List<SpriteRenderer> nocked = new List<SpriteRenderer>();
            if (!enemy)
            {
                for (int i = 0; i < arrowsPerWave; i++)
                {
                    float a = Mathf.Lerp(-half, half, arrowsPerWave > 1 ? (float)i / (arrowsPerWave - 1) : 0.5f);
                    Vector2 d = Quaternion.Euler(0f, 0f, a * 0.5f) * dir;
                    SpriteRenderer sr = SkillFx.Make("Nocked", arrowSprite != null ? arrowSprite : ArrowSprite, BowPos(dir) + (Vector3)(d * 0.25f), 0.1f, Color.Lerp(color, Color.white, 0.4f), "Effect", 13);
                    sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f);
                    SkillFx.SetLongestSide(sr, 0.55f);
                    nocked.Add(sr);
                    SkillParticles.Burst(sr.transform.position, color, 3, 0.8f, 0.2f, 0.06f);
                    yield return new WaitForSeconds(0.06f);
                }
                float sh = 0f;
                for (float t = 0f; t < 0.1f; t += Time.deltaTime)
                {
                    sh += Time.deltaTime;
                    foreach (SpriteRenderer n in nocked) if (n != null) n.transform.position += (Vector3)(Random.insideUnitCircle * 0.01f);
                    yield return null;
                }
                // 弦が鳴る音の輪
                SkillFx.Burst(BowPos(dir), 0.3f, 1.4f, SkillFx.A(Color.white, 0.7f), 0.2f, null, "Effect", 12);
                if (bowString != null) StartCoroutine(StringSnap());
            }
            // 5 本が山なりに飛んで刺さる。★ 2026-11-14 波ごとにだんだん遠くを狙う（近 → 中 → 遠）
            float bandMin = r * Mathf.Lerp(0.2f, 0.85f, (float)w / waves), bandMax = r * Mathf.Lerp(0.2f, 0.85f, (float)(w + 1) / waves) + r * 0.15f;
            for (int i = 0; i < arrowsPerWave; i++)
            {
                float a = Mathf.Lerp(-half, half, arrowsPerWave > 1 ? (float)i / (arrowsPerWave - 1) : 0.5f) + Random.Range(-6f, 6f);
                float dist = Random.Range(bandMin, bandMax);
                Vector3 land = from + (Vector3)((Vector2)(Quaternion.Euler(0f, 0f, a) * dir) * dist);
                Vector3 start = i < nocked.Count && nocked[i] != null ? nocked[i].transform.position : from + Vector3.up * 0.5f;
                if (i < nocked.Count && nocked[i] != null) Destroy(nocked[i].gameObject);
                Vector3 bend = Vector3.Lerp(start, land, 0.5f) + Vector3.up * (1.0f + dist * 0.4f);
                StartCoroutine(Arrow(start, bend, () => land, 0.25f + dist * 0.04f, 0.12f, 0.9f, () =>
                {
                    SkillParticles.Burst(land, color, 3, 1.2f, 0.25f, 0.08f);
                    SkillFx.Burst(land, 0.15f, hitRadius * 2f, SkillFx.A(color, 0.6f), 0.2f, SkillFx.Glow);
                    foreach (Component t in SkillEffects.OpponentsIn(caster, land, hitRadius))
                        SkillEffects.Damage(caster, t, damage);
                    stuck.Add(StuckArrow(land));
                    spots.Add(land);
                }));
            }
            yield return new WaitForSeconds(Mathf.Max(0.1f, waveGap - (enemy ? 0f : arrowsPerWave * 0.06f + 0.1f)));
        }
        ClearBow();
        yield return new WaitForSeconds(0.35f);
        if (spots.Count > 0) StartCoroutine(FieldRoutine(from, dir, half, r, fieldTime, slow, flinch, stuck, spots, enemy));
    }

    IEnumerator StringSnap()
    {
        for (float t = 0f; t < 0.15f && bowString != null; t += Time.deltaTime)
        {
            float k = t / 0.15f;
            bowString.transform.position += (Vector3)(AimDir() * (0.35f * Time.deltaTime / 0.15f)) * (1f - k);
            yield return null;
        }
    }

    // ★ 矢の原：扇の中にいる相手（後から入った相手も）を遅くする。初めて入った敵はひるむ（足に小さな光）。矢どうしは光の線でつながり、中の敵の足元に矢の影。終わりに 1 本ずつ粒に
    IEnumerator FieldRoutine(Vector3 from, Vector2 dir, float half, float r, float d, float slow, float flinch, List<GameObject> stuck, List<Vector3> spots, bool enemy)
    {
        object key = new object();
        HashSet<Component> entered = new HashSet<Component>();
        List<SpriteRenderer> net = new List<SpriteRenderer>();
        // 網：近い矢どうしをつなぐ金色の細い線
        for (int i = 0; i < spots.Count; i++)
            for (int j = i + 1; j < spots.Count; j++)
            {
                if (Vector2.Distance(spots[i], spots[j]) > 1.1f) continue;
                SpriteRenderer l = SkillFx.Make("ArrowNet", SkillFx.Glow, (spots[i] + spots[j]) * 0.5f, 0.1f, SkillFx.A(color, 0.3f), "Shadow", 3);
                Vector3 dd = spots[j] - spots[i];
                l.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dd.y, dd.x) * Mathf.Rad2Deg);
                float native = l.sprite.bounds.size.x;
                l.transform.localScale = new Vector3(dd.magnitude / native, 0.035f / native, 1f);
                net.Add(l);
            }
        Dictionary<Component, SpriteRenderer> shadows = new Dictionary<Component, SpriteRenderer>();
        float end = Time.time + d;
        while (Time.time < end)
        {
            List<Component> inside = new List<Component>();
            foreach (Component t in SkillEffects.OpponentsIn(caster, from, r))
            {
                if (Vector2.Angle(dir, t.transform.position - from) > half) continue;
                inside.Add(t);
                if (enemy) SkillStatus.Of(t).Keep(key, 0.3f, speed: slow);   // プレイヤー：武器の攻撃の速さ 0.8 倍
                else
                {
                    SkillStatus.Of(t).Keep(key, 0.3f, speed: slow);
                    if (entered.Add(t) && flinch > 0f)
                    {
                        SkillEffects.Stun(caster, t, flinch);
                        Vector3 foot = SkillEffects.PosOf(t) + Vector3.down * 0.2f;
                        SkillFx.Burst(foot, 0.1f, 0.5f, SkillFx.A(Color.white, 0.9f), 0.2f, SkillFx.Glow, "Effect", 10);
                        SkillParticles.Burst(foot, color, 4, 1f, 0.3f, 0.06f);
                    }
                }
                if (!shadows.ContainsKey(t))
                    shadows[t] = SkillFx.Make("ArrowShadow", arrowSprite != null ? arrowSprite : ArrowSprite, t.transform.position, 0.1f, new Color(0f, 0f, 0f, 0.35f), "Shadow", 4);
            }
            foreach (var kv in new List<KeyValuePair<Component, SpriteRenderer>>(shadows))
            {
                if (kv.Value == null) { shadows.Remove(kv.Key); continue; }
                if (kv.Key == null || !inside.Contains(kv.Key)) { Destroy(kv.Value.gameObject); shadows.Remove(kv.Key); continue; }
                kv.Value.transform.position = kv.Key.transform.position + new Vector3(0.15f * Mathf.Sin(Time.time * 3f), -0.25f, 0f);
                kv.Value.transform.rotation = Quaternion.Euler(0f, 0f, 160f + 15f * Mathf.Sin(Time.time * 2f));
                SkillFx.SetLongestSide(kv.Value, 0.5f);
            }
            float a = 0.2f + 0.15f * Mathf.Sin(Time.time * 5f);
            foreach (GameObject g in stuck)
            {
                if (g == null) continue;
                Transform gl = g.transform.Find("StuckGlow");
                if (gl != null) gl.GetComponent<SpriteRenderer>().color = SkillFx.A(color, a);
            }
            float left = end - Time.time;
            foreach (SpriteRenderer l in net) if (l != null) l.color = SkillFx.A(color, (0.25f + 0.1f * Mathf.Sin(Time.time * 4f)) * (left < 1f ? left : 1f));
            yield return new WaitForSeconds(0.1f);
        }
        foreach (var kv in shadows) if (kv.Value != null) Destroy(kv.Value.gameObject);
        foreach (SpriteRenderer l in net) if (l != null) Destroy(l.gameObject);
        foreach (GameObject g in stuck)
        {
            if (g == null) continue;
            SkillParticles.Burst(g.transform.position, color, 2, 0.8f, 0.3f, 0.06f);
            Destroy(g);
            yield return new WaitForSeconds(0.04f);
        }
    }

    // 地面に刺さった矢（先端を下にして少し傾け、淡い光）
    GameObject StuckArrow(Vector3 land)
    {
        GameObject obj = new GameObject("StuckArrow");
        obj.transform.position = land + Vector3.up * 0.4f;
        obj.transform.rotation = Quaternion.Euler(0f, 0f, 180f + Random.Range(-18f, 18f));
        GameObject headObj = new GameObject("Head");
        headObj.transform.SetParent(obj.transform, false);
        SpriteRenderer sr = headObj.AddComponent<SpriteRenderer>();
        sr.sprite = arrowSprite != null ? arrowSprite : ArrowSprite;
        sr.color = arrowSprite != null ? new Color(1f, 1f, 1f, 0.9f) : SkillFx.A(Color.Lerp(color, Color.white, 0.2f), 0.85f);
        RenderLayers.Set(sr, "Effect");
        sr.sortingOrder = 4;
        SkillFx.SetLongestSide(sr, 0.9f);
        SpriteRenderer glow = SkillFx.Make("StuckGlow", SkillFx.Glow, obj.transform.position, 0.6f, SkillFx.A(color, 0.3f), "Shadow", 3, obj.transform);
        glow.transform.localPosition = new Vector3(0f, 0.4f, 0f);
        return obj;
    }

    // 光の矢：start → bend を通る弧で目標へ飛ぶ。進む向きを向き、後ろに光の尾
    IEnumerator Arrow(Vector3 start, Vector3 bend, System.Func<Vector3?> end, float time, float width, float length, System.Action onHit)
    {
        GameObject obj = new GameObject("LightArrow");
        obj.transform.position = start;
        GameObject headObj = new GameObject("Head");
        headObj.transform.SetParent(obj.transform, false);
        SpriteRenderer head = headObj.AddComponent<SpriteRenderer>();
        head.sprite = arrowSprite != null ? arrowSprite : ArrowSprite;
        head.color = arrowSprite != null ? Color.white : Color.Lerp(color, Color.white, 0.35f);
        RenderLayers.Set(head, "Effect");
        head.sortingOrder = 12;
        SkillFx.SetLongestSide(head, Mathf.Max(0.6f, length * 1.3f));
        SpriteRenderer halo = SkillFx.Make("ArrowHalo", SkillFx.Glow, start, 0.7f, SkillFx.A(color, arrowSprite != null ? 0.35f : 0.55f), "Effect", 11, obj.transform);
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
                obj.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg - 90f);
            obj.transform.position = p;
            last = p;
            yield return null;
        }
        Destroy(obj);
        onHit?.Invoke();
    }

    // ドット絵の矢（上が先端。白で作り、色は SpriteRenderer で付ける）
    static Sprite generatedArrow;
    public static Sprite ArrowSprite   // ★ 光矢の雨（LightArrowRainSkill）も使う（絵が無い時の代わり）
    {
        get
        {
            if (generatedArrow != null) return generatedArrow;
            string[] rows =
            {
                "...#...", "..###..", ".#####.", "#######", "...#...", "...#...", "...#...", "...#...", "...#...",
                "...#...", "...#...", "...#...", "...#...", "..#.#..", ".#.#.#.", "#..#..#", ".#.#.#.", "#..#..#",
            };
            int w = rows[0].Length, h = rows.Length;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, h - 1 - y, rows[y][x] == '#' ? Color.white : new Color(1f, 1f, 1f, 0f));
            tex.Apply();
            generatedArrow = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
            generatedArrow.name = "LightArrow";
            return generatedArrow;
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        o.Add(("扇", $"{FanAngle(level):0}°・{reach:0.#}先まで（ドラッグで向き）"));
        o.Add(("矢", $"{Waves[i]}波 × {arrowsPerWave}本（刺さった所の半径{hitRadius:0.#}に当たる）"));
        o.Add(("矢の原", $"{Sec(Field[i])}残り、中の敵は速さ{Mul(Slow[i])}（後から入った敵にも）"));
        o.Add(("入った時", $"{Sec(Flinch[i])}ひるむ"));
        o.Add(("CT", "矢の原が消えてから"));
    }
}
