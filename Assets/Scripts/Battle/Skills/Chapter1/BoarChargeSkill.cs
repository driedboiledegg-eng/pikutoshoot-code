using System.Collections.Generic;
using UnityEngine;
using System.Collections;

// ★ 猪：幻猪の突進（2026-10-22。2026-11-14 作り直し）
//   型：「弱いけど軽い」。役は「一直線に止める」（ダメージはおまけ）
//   プレイヤーが使う：狙った方向へ幻の猪を走らせる。通った敵にダメージ＋すくませる（はじき飛ばさない。プレイヤーは動かない）
//     ため 0.9 秒：獣の魔法陣 → 狙う側の縁が光る → 幻の猪が地面からせり上がる → 前足で地面をかく・頭を下げる・目が光る → 走り出す
//   敵が使う：猪本体が、かがんで地面をかき（0.8 秒）→ 赤い帯と足元の赤い輪で予告（1 秒。向きはここで決める）→ 突っ込む。
//     当たったら跳ね返って 1 秒ふらつく（反撃の時間）。予告の間に倒す・すくませると取りやめ（敵のスキルはプレイヤーの武器では防げない）
//   Lv3：幻猪 2 頭（±12 度）／敵は突進の距離 +30%　Lv5：2 回までためられる（SkillBase のストック。MaxStocks）
public class BoarChargeSkill : DragSkillBase
{
    public override SkillChannel Channels => SkillChannel.Damage | SkillChannel.Status | SkillChannel.Range;   // ★ 2026-11-13 紋の経路（2026-11-14 Range を足す）
    protected override bool StunCancelsWindup => true;   // ★ 2026-11-14 §1-6 予告の間にすくんだら取りやめ
    protected override bool EnemyUsesCircle => false;    // ★ 2026-11-14 §1-4 動物は魔法陣を出さない

    // ★ 2026-10-31 選んでいる間に白く点滅させる相手（SkillTargetHighlight）
    public override void CollectHighlights(System.Collections.Generic.List<Component> into)
    {
        // 狙っている向き（指でなぞった帯）。無ければ近い相手の方。Lv3からは左右に2頭
        Vector2 d;
        if (!AimPreviewDirection(out d))
        {
            Transform t = NearestOpponent();
            d = t != null ? (Vector2)(t.position - CasterPosition) : Vector2.up;
        }
        d.Normalize();
        float len = LeveledRadius(distance);
        Vector2[] lanes = Lanes(d);
        Vector2 o = CasterPosition;
        foreach (Component c in SkillEffects.OpponentsIn(caster, CasterPosition, len + hitRadius + 0.5f))
        {
            Vector2 p = (Vector2)c.transform.position - o;
            foreach (Vector2 l in lanes)
            {
                float along = Vector2.Dot(p, l);
                if (along < -hitRadius || along > len + hitRadius) continue;
                if (Mathf.Abs(l.x * p.y - l.y * p.x) <= hitRadius + 0.45f) { into.Add(c); break; }
            }
        }
    }

    // ★ 2026-11-14 ための演出：共通の魔法陣を獣の魔法陣にし（Emerge 側の魔法陣は出さない）、光の柱・光の線は出さない
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Beast;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Beast;
    public override bool PlayerUsesRange => true;      // 強化の画面に「範囲」を出す

    // ★ 敵が使う時の「ため」とモーション
    protected override float DefaultEnemyWindup => 0f;  // 自分で予告する／ためは無し
    [Header("=== 幻猪の突進 ===")]
    [Tooltip("幻の猪の絵（猪の組み上げた姿）")]
    public Sprite phantomSprite;
    [Tooltip("幻の猪の大きさ（ワールド単位の幅。魔法陣の縁に収まるくらい）")]
    public float phantomSize = 1.0f;
    [Tooltip("走る速さ")]
    public float speed = 11f;
    [Tooltip("走る距離（レベルの rangeMultiplier を掛ける）")]
    public float distance = 8f;
    [Tooltip("当たり判定の半径")]
    public float hitRadius = 0.6f;
    // ★ 2026-11-13 通った敵をすくませる秒数（Lv1-2 1.2、Lv3-4 1.5、Lv5 1.8。ボスは半分）。「一直線に止める」役
    static float StunFor(int level) => level >= 5 ? 1.8f : level >= 3 ? 1.5f : 1.2f;
    static int Boars(int level) => level >= 3 ? 2 : 1;
    protected override int MaxStocks => !IsEnemyCast && currentLevel >= 5 ? 2 : 1;   // ★ 2026-11-14 Lv5：2 回までためられる
    public Color phantomColor = new Color(1f, 0.6f, 0.3f, 0.75f);

    [Header("=== 敵が使う時（猪本体が突っ込む） ===")]
    [Tooltip("かがんで地面をかく時間（秒）")]
    public float chargeWindup = 0.8f;
    [Tooltip("赤い予告の時間（秒）。向きはこの始めに決める")]
    public float warnDuration = 1.0f;
    [Tooltip("突っ込む距離")]
    public float enemyDistance = 5f;
    [Tooltip("突っ込む速さ")]
    public float enemySpeed = 9f;
    [Tooltip("プレイヤーに当たった後、ふらつく秒数（反撃の時間）")]
    public float staggerTime = 1f;

    // ━━━ プレイヤーのため（0.9 秒）━━━
    protected override float PlayerChargeTime => 0.9f;
    protected override Vector2 CastAim => fireDirection.sqrMagnitude > 0.0001f ? fireDirection : base.CastAim;
    readonly List<SkillCastFx.Emerging> emergings = new List<SkillCastFx.Emerging>();
    Coroutine windup;

    static Vector2[] LanesOf(Vector2 d, int level) => level >= 3 ? new[] { Rotate(d, 12f), Rotate(d, -12f) } : new[] { d };
    Vector2[] Lanes(Vector2 d) => LanesOf(d, currentLevel);
    Vector2 AimDir => fireDirection.sqrMagnitude > 0.0001f ? fireDirection.normalized : Vector2.up;

    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        SkillCastFx.Charge c = base.BeginChargeFx(duration);
        if (!IsEnemyCast)
        {
            if (windup != null) StopCoroutine(windup);
            windup = StartCoroutine(PlayerWindup(duration));
        }
        return c;
    }
    protected override void OnChargeCancelled()
    {
        if (windup != null) { StopCoroutine(windup); windup = null; }
        foreach (var e in emergings) if (e != null) e.Vanish();
        emergings.Clear();
    }

    // 狙いが上ならプレイヤーの後ろ（Player 層・体より下の順）、それ以外は手前（Effect 層。武器より手前）
    void SortingFor(Vector2 d, out string layer, out int order)
    {
        if (d.y > 0.2f && CasterTransform != null)
        {
            int min = int.MaxValue;
            foreach (SpriteRenderer r in CasterTransform.GetComponentsInChildren<SpriteRenderer>())
                if (r != null && r.enabled && RenderLayers.GetName(r) == "Player") min = Mathf.Min(min, r.sortingOrder);
            layer = "Player";
            order = (min == int.MaxValue ? 1 : min) - 1;
            return;
        }
        layer = "Effect";
        order = 4;
    }

    // 猪の足元の位置：魔法陣（使い手）の中心から狙う向きへ 0.5
    Vector3 FeetOf(Vector2 lane) => CasterPosition + Vector3.down * 0.25f + (Vector3)(lane * 0.5f);

    IEnumerator PlayerWindup(float duration)
    {
        float k = duration / 0.9f;   // 便利「即応」でためが短い時も、段階の割合は同じ
        Vector2 d = AimDir;
        Vector2[] lanes = Lanes(d);
        SortingFor(d, out string layer, out int order);
        emergings.Clear();

        // 1. 0〜0.25 秒：獣の魔法陣が開く（共通のため）
        yield return new WaitForSeconds(0.25f * k);
        if (!CasterAlive) yield break;

        // 2. 狙う向きの側の縁が強く光り、土ぼこりが立つ
        Vector3 edge = CasterPosition + (Vector3)(d * 0.9f);
        SpriteRenderer glow = SkillFx.Make("BoarEdge_Auto", SkillFx.Glow, edge, 1f, SkillFx.A(Color.Lerp(phantomColor, Color.white, 0.4f), 0.9f), "Shadow", 5);
        glow.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 90f);
        float native = glow.sprite != null ? glow.sprite.bounds.size.x : 1f;
        glow.transform.localScale = new Vector3(1.3f / native, 0.35f / native, 1f);
        SkillBeamFade f = glow.gameObject.AddComponent<SkillBeamFade>();
        f.duration = 0.4f * k;
        SkillParticles.Burst(edge, new Color(0.7f, 0.6f, 0.45f, 0.8f), 10, 2f, 0.5f, 0.17f, -0.2f);

        // 3. 0.25〜0.55 秒：その縁から、幻の猪が狙う向きを向いて地面からせり上がる（Lv3 は 2 頭並んで）
        foreach (Vector2 lane in lanes)
        {
            // ★ 2026-11-14 出る所に小さな獣の魔法陣が先に開く（獣使いの笛の呼び方と同じ。大きく現れて縮む）
            MagicCircleFx.Spawn(FeetOf(lane), phantomSize * 1.3f, SkillFx.A(SkillColor, 0.9f), MagicCircleTextures.Style.Beast, 0.3f * k + 0.5f, null, "Shadow", 3, 0.15f, 2f);
            SkillCastFx.Emerging e = SkillCastFx.Emerge(phantomSprite, FeetOf(lane), phantomSize, phantomColor, 0.3f * k, lane.x < 0f,
                circle: null, reveal: SkillCastFx.Emerging.Reveal.Rise, jitter: false, layer: layer, order: order);
            if (e != null) emergings.Add(e);
        }
        yield return new WaitForSeconds(0.3f * k);

        // 4. 0.55〜0.9 秒（一拍）：前足で地面をかく（0.6・0.75）→ 頭を少し下げる（0.8）→ 目のあたりがきらっと光る（0.85）
        yield return new WaitForSeconds(0.05f * k);
        yield return Paw(lanes, 0.05f * k);
        yield return new WaitForSeconds(0.10f * k);
        yield return Paw(lanes, 0.05f * k);
        // 頭を下げる（前へ少し傾ける）
        float tilt = 0f;
        while (tilt < 0.05f * k)
        {
            tilt += Time.deltaTime;
            float a = Mathf.Lerp(0f, 6f, Mathf.Clamp01(tilt / (0.05f * k)));
            for (int i = 0; i < emergings.Count; i++)
            {
                SkillCastFx.Emerging e = emergings[i];
                if (e == null || e.Image == null) continue;
                e.Image.transform.localRotation = Quaternion.Euler(0f, 0f, e.Image.flipX ? a : -a);
            }
            yield return null;
        }
        // 目のあたりに白い光
        foreach (SkillCastFx.Emerging e in emergings)
        {
            if (e == null || e.Image == null) continue;
            Bounds b = e.Image.bounds;
            float side = e.Image.flipX ? -1f : 1f;
            Vector3 eye = b.center + new Vector3(side * b.size.x * 0.3f, b.size.y * 0.15f, 0f);
            SkillFx.Burst(eye, 0.05f, 0.32f, SkillFx.A(Color.white, 0.95f), 0.15f, SkillFx.Glow, "Effect", 13);
        }
        windup = null;
    }

    // 前足で地面をかく：体が少し上下し、前に土ぼこり
    IEnumerator Paw(Vector2[] lanes, float dur)
    {
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float y = Mathf.Sin(Mathf.Clamp01(t / dur) * Mathf.PI) * 0.04f;
            foreach (SkillCastFx.Emerging e in emergings)
                if (e != null && e.Body != null) e.Body.localPosition = new Vector3(0f, y, 0f);
            yield return null;
        }
        for (int i = 0; i < emergings.Count && i < lanes.Length; i++)
        {
            SkillCastFx.Emerging e = emergings[i];
            if (e == null) continue;
            if (e.Body != null) e.Body.localPosition = Vector3.zero;
            Vector3 front = FeetOf(lanes[i]) + (Vector3)(lanes[i] * phantomSize * 0.35f);
            SkillParticles.Burst(front, new Color(0.7f, 0.6f, 0.45f, 0.8f), 5, 1.6f, 0.4f, 0.16f, -0.2f);
            SkillFx.Burst(front, 0.15f, 0.5f, new Color(0.7f, 0.6f, 0.45f, 0.6f), 0.3f, SkillFx.Glow, "Shadow", 4);
        }
    }

    // 敵が使う時：プレイヤーが突進の届く所にいる時だけ
    protected override bool AIWantsToCast() => NearestOpponent(enemyDistance * 1.2f) != null;

    // ─── ★ 狙いの補助（2026-10-23）：選んでいる間、幻の猪が走る帯（届く所まで）を出す。指でなぞると向きが変わる ───
    public override void ShowAimPreview(bool on)
    {
        if (!on || !CasterAlive) { base.ShowAimPreview(false); return; }
        Transform t = NearestOpponent();
        Vector2 d = t != null ? (Vector2)(t.position - CasterPosition) : Vector2.up;
        // ★ 2026-11-13 Lv3 からは2頭（±12度）なので、帯も2本
        AimPreview.ShowLane(CasterTransform, d, LeveledRadius(distance), hitRadius * 2f,
            angleOffsets: currentLevel >= 3 ? new[] { 12f, -12f } : null);
    }

    public override void UpdateAimPreview(Vector2 screenDirection)
    {
        if (screenDirection.sqrMagnitude > 4f) AimPreview.SetDirection(screenDirection);
    }

    protected override void OnActivate()
    {
        SkillLevelData lv = LevelData;
        float damage = lv != null ? CalculateDamage(lv) : 20f;
        float range = lv != null ? lv.rangeMultiplier : 1f;
        Vector2 dir = AimDir;

        if (IsEnemyCast)
        {
            StartCoroutine(EnemyCharge(damage, enemyDistance * range * (currentLevel >= 3 ? 1.3f : 1f)));
            return;
        }

        float len = distance * range;
        if (windup != null) { StopCoroutine(windup); windup = null; }
        Vector2[] lanes = Lanes(dir);
        SortingFor(dir, out string layer, out int order);
        PhantomBoar.Run run = new PhantomBoar.Run();
        for (int i = 0; i < lanes.Length; i++)
        {
            // せり上がった猪をそのまま走らせる（光らせず、同じ位置・同じ向きで引き継ぐ）
            SpriteRenderer body = i < emergings.Count && emergings[i] != null ? emergings[i].Handoff() : null;
            Launch(lanes[i], damage, len, body, run, layer, order);
        }
        emergings.Clear();
    }

    static Vector2 Rotate(Vector2 v, float deg)
    {
        float r = deg * Mathf.Deg2Rad;
        return new Vector2(v.x * Mathf.Cos(r) - v.y * Mathf.Sin(r), v.x * Mathf.Sin(r) + v.y * Mathf.Cos(r));
    }

    void Launch(Vector2 dir, float damage, float len, SpriteRenderer body, PhantomBoar.Run run, string layer, int order)
    {
        GameObject obj = new GameObject("PhantomBoar_Auto");
        obj.transform.position = body != null ? body.transform.position : FeetOf(dir) + Vector3.up * (phantomSize * 0.3f);
        PhantomBoar boar = obj.AddComponent<PhantomBoar>();
        boar.Setup(caster, dir, speed, len, hitRadius, damage, body, phantomSprite, phantomSize, phantomColor,
            StunFor(currentLevel), run, layer, order);
    }

    // ━━━ 敵：猪本体が、かがんで地面をかき → 赤い予告 → 突っ込む ━━━
    static readonly Color Dust = new Color(0.7f, 0.6f, 0.45f, 0.7f);
    static readonly Color Warn = new Color(1f, 0.25f, 0.2f, 0.7f);
    float bandWobble;
    protected override void OnWindupExtended(float seconds) { base.OnWindupExtended(seconds); bandWobble = 0.3f; }
    static bool StunnedNow(EnemyController e) => e != null && e.Status != null && e.Status.Stunned;

    IEnumerator EnemyCharge(float damage, float len)
    {
        if (!(caster is EnemySkillCaster ec) || ec.Enemy == null) yield break;
        EnemyController enemy = ec.Enemy;
        float dashTime = len / Mathf.Max(0.1f, enemySpeed);
        enemy.PauseMovement(chargeWindup + warnDuration + dashTime + 0.3f);

        // 1. 身をかがめて足で地面をかく
        EnemyPartsVisual parts = enemy.GetComponent<EnemyPartsVisual>();
        Transform aimAt = NearestOpponent();
        if (parts != null)
            parts.PlaySkillPose(EnemyPartsVisual.SkillPose.Crouch, chargeWindup + warnDuration,
                aimAt != null ? aimAt.position : enemy.transform.position);
        windupParts = parts;
        float t = 0f;
        BeginWindup(chargeWindup);   // ★ 2026-11-14 黒羽の群れなどで外から延ばせる（DelayWindup）
        while (WindupRunning)
        {
            if (enemy == null) { EndWindup(); yield break; }
            if (StunnedNow(enemy)) { EndWindup(); CancelCharge(enemy, parts); yield break; }   // すくんだら取りやめ
            if (Random.value < 0.15f)
                SkillParticles.Burst(enemy.transform.position + Vector3.down * 0.3f, Dust, 4, 1.5f, 0.5f, 0.18f, -0.2f);
            if (Random.value < 0.5f)
                SkillFx.Burst(enemy.transform.position + (Vector3)(Random.insideUnitCircle * 0.3f) + Vector3.down * 0.3f,
                    0.2f, 0.7f, Dust, 0.4f, SkillFx.Glow, "Shadow", 4);
            t += Time.deltaTime;
            yield return null;
        }

        // 2. 赤い予告：向きはここで決めて、取り直さない
        Transform target = NearestOpponent();
        if (enemy == null) yield break;
        Vector2 dir = target != null ? ((Vector2)(target.position - enemy.transform.position)).normalized : Vector2.down;
        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.down;
        SpriteRenderer band = SkillFx.Make("BoarWarn_Auto", SkillFx.Glow, enemy.transform.position, 1f, Warn, "Shadow", 3);
        band.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        float bandNative = band.sprite != null ? band.sprite.bounds.size.x : 1f;
        SpriteRenderer ring = target != null
            ? SkillFx.Make("BoarWarnRing_Auto", SkillFx.Ring, target.position + Vector3.down * 0.3f, 1.1f, Warn, "Shadow", 3)
            : null;
        t = 0f;
        BeginWindup(warnDuration);
        while (WindupRunning)
        {
            if (enemy == null) { EndWindup(); Clean(band, ring); yield break; }
            if (StunnedNow(enemy)) { EndWindup(); Clean(band, ring); CancelCharge(enemy, parts); yield break; }
            t += Time.deltaTime;
            // 帯：猪からプレイヤーへ伸びながら点滅。妨害された時は一瞬ぶれて縮み、また伸びる
            float grow = Mathf.Clamp01(t / 0.3f);
            if (bandWobble > 0f) { bandWobble -= Time.deltaTime; grow *= 1f - 0.35f * Mathf.Sin(Mathf.Clamp01(bandWobble / 0.3f) * Mathf.PI); }
            float blink = 0.45f + 0.4f * Mathf.Abs(Mathf.Sin(t * 10f));
            float L = len * grow;
            band.transform.position = enemy.transform.position + (Vector3)(dir * L * 0.5f) + (bandWobble > 0f ? (Vector3)(Random.insideUnitCircle * 0.06f) : Vector3.zero);
            band.transform.localScale = new Vector3(Mathf.Max(0.01f, L) / bandNative, 0.55f / bandNative, 1f);
            band.color = SkillFx.A(Warn, Warn.a * blink);
            if (ring != null)
            {
                if (target != null) ring.transform.position = target.position + Vector3.down * 0.3f;
                SkillFx.SetDiameter(ring, 1.1f + 0.15f * Mathf.Sin(t * 10f));
                ring.color = SkillFx.A(Warn, Warn.a * blink);
            }
            yield return null;
        }
        Clean(band, ring);

        // 3. 突進（距離・速さは今のまま）
        bool hit = false;
        t = 0f;
        while (t < dashTime)
        {
            if (enemy == null) yield break;
            enemy.transform.position += (Vector3)(dir * enemySpeed * Time.deltaTime);
            if (Random.value < 0.6f)
                SkillFx.Burst(enemy.transform.position + Vector3.down * 0.3f, 0.2f, 0.6f, Dust, 0.3f, SkillFx.Glow, "Shadow", 4);
            foreach (Component c in SkillEffects.OpponentsIn(caster, enemy.transform.position, hitRadius + 0.2f))
            {
                // 4. プレイヤーに当たった：少し跳ね返って 1 秒ふらつく（反撃の時間）
                SkillEffects.Damage(caster, c, damage);
                hit = true;
                yield return Recoil(enemy, -dir, staggerTime);
                break;
            }
            if (hit) break;
            t += Time.deltaTime;
            yield return null;
        }
        if (!hit && enemy != null) SkillParticles.Burst(enemy.transform.position, Dust, 12, 2f, 0.5f, 0.2f);
    }

    // 当たった後：少し跳ね返り、ふらつく（SkillStatus のすくみ → 頭の上に星）
    IEnumerator Recoil(EnemyController enemy, Vector2 back, float stagger)
    {
        if (enemy == null) yield break;
        enemy.PauseMovement(stagger + 0.3f);
        SkillStatus.Of(enemy).Stun(stagger);
        Vector3 p = enemy.transform.position;
        SkillFx.Burst(p + Vector3.up * 0.2f, 0.3f, 1.1f, SkillFx.A(Color.white, 0.8f), 0.2f, SkillFx.Ring);
        float t = 0f, dur = 0.15f, dist = 0.5f;
        while (t < dur)
        {
            if (enemy == null) yield break;
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / dur);
            enemy.transform.position = p + (Vector3)(back * dist * (1f - (1f - k) * (1f - k)));
            yield return null;
        }
    }

    void CancelCharge(EnemyController enemy, EnemyPartsVisual parts)
    {
        if (enemy == null) return;
        enemy.PauseMovement(0f);
        if (parts != null) parts.PlaySkillPose(EnemyPartsVisual.SkillPose.None, 0.1f, enemy.transform.position);
        SkillParticles.Burst(enemy.transform.position + Vector3.down * 0.3f, Dust, 8, 1.5f, 0.4f, 0.16f, -0.2f);
    }

    static void Clean(SpriteRenderer band, SpriteRenderer ring)
    {
        if (band != null) Destroy(band.gameObject);
        if (ring != null) Destroy(ring.gameObject);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("幻猪", $"{Boars(level)}頭"));
        o.Add(("距離", $"{distance * Rng(lv):0.#}"));
        o.Add(("すくむ", Sec(StunFor(level))));
        if (level >= 5) o.Add(("Lv5", "2回までためられる"));
    }
}
