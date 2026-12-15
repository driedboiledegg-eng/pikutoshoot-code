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
//   ★ 2026-12-10 作り直し：空から降る矢の雨・円の範囲・瞳の魔法陣（下の「作り直し」の欄。扇と光の弓はやめた）
public class VolleySkill : DragSkillBase
{
    public override SkillChannel Channels => SkillChannel.Cast | SkillChannel.Damage | SkillChannel.Status | SkillChannel.Range | SkillChannel.Duration;
    protected override bool StunCancelsWindup => true;

    public override void CollectHighlights(List<Component> into)
    {
        if (aimRing == null || !aimRing.gameObject.activeSelf) return;
        foreach (Component t in SkillEffects.OpponentsIn(caster, aimRing.transform.position, AreaRadius(currentLevel))) into.Add(t);
    }

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Quiet;
    protected override float PlayerChargeTime => 1.0f;   // 2026-12-10 0.5 → 1.0（×1.3 ≒ 1.3 秒。足元の瞳の魔法陣が外 → 瞳 → まぶたの順に描かれる間）
    public override bool PlayerUsesRange => false;
    public override bool PlayerUsesDuration => false;
    public enum Mode { HomingLight, Fan }   // 以前の値（Prefab に残っていても使わない。今は Fan だけ）

    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Volley;   // 2026-12-10 弓を空へ掲げる
    protected override float DefaultEnemyWindup => 0.8f;
    protected override MagicCircleTextures.Style? CastCircle => null;   // 2026-12-10 自前の瞳の魔法陣（攻撃系）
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


    // ━━━ ★ 2026-12-10 作り直し：空から降る矢の雨（開発者 案 b）━━━
    //   範囲は扇 → 円（開発者「扇形である必要はないので円形に」）。指を置いた所に円（光矢の雨と同じ狙い方。円は画面の中だけ）
    //   魔法陣は瞳（開発者「狙いを定めるので瞳を意識した魔法陣」。攻撃系＝大きく薄く出て、回りを速めながら縮み、瞳孔が絞られる → 一点につぶれて弾ける）
    //   ため：結晶から光の矢を空へ射ち上げる（空に消える）。狙う円に瞳の魔法陣が大きく薄く出て、縮みながら狙いを定める
    //   放つ：瞳が一点につぶれて弾けた瞬間、矢がまっすぐ雨のように降る。2 波目からは瞳が素早く縮み直して、つぶれるたびに降る
    //   矢の原：刺さった矢が光の線でつながる。円の中の敵は遅い。終わると矢が 1 本ずつ粒に
    //   敵（浅瀬の弓長・ボス）：弓を空へ掲げて矢を射ち上げ、自分の足元にも瞳、プレイヤーの周りの瞳が縮む。降る矢は多く、揺れも大きい（派手に）
    [Tooltip("円の半径（Lv5 は 1.25 倍）")]
    public float areaRadius = 0.85f;   // 2026-12-10 1.2 → 0.85（矢を減らして真ん中に重ねる）
    [Tooltip("円の中心を、画面の端からどれだけ内側に置くか")]
    public float screenInset = 0.9f;
    [HideInInspector] public int extraArrows = 5, enemyExtraArrows = 9;   // 以前の値（2026-12-10 から使わない）

    float AreaRadius(int level) => areaRadius * (level >= 5 ? 1.25f : 1f) * (IsEnemyCast ? 1.1f : Engrave.RangeMul);
    Vector3 aimWorld;
    bool aimed;
    SpriteRenderer aimRing;
    EyeCircleFx eye;

    Vector2 AimDir()
    {
        if (fireDirection.sqrMagnitude > 0.0001f) return fireDirection.normalized;
        Transform t = NearestOpponent();
        return t != null ? (Vector2)(t.position - CasterPosition).normalized : Vector2.up;
    }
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
            aimRing = SkillFx.Make("VolleyAim", SkillFx.Ring, CasterPosition, AreaRadius(currentLevel) * 2f, SkillFx.A(color, 0.85f), "Effect", 40);
            aimRing.transform.SetParent(transform, true);
        }
        SkillFx.SetDiameter(aimRing, AreaRadius(currentLevel) * 2f);
        return aimRing;
    }
    protected override void OnDragStarted(Vector2 screenPos) { SpriteRenderer r = Ring(); r.gameObject.SetActive(true); r.transform.position = Clamp(ScreenToWorld(screenPos)); }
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
    protected override void OnDragCancelled() { if (aimRing != null) aimRing.gameObject.SetActive(false); ShowAimPreview(false); }
    public override void ShowAimPreview(bool on) { base.ShowAimPreview(false); }
    public override void UpdateAimPreview(Vector2 screenDirection) { }   // 帯は出さない（円だけ）
    protected override void CopyAimFrom(SkillBase other)
    {
        base.CopyAimFrom(other);
        if (other is VolleySkill d && d.aimed) { aimWorld = d.aimWorld; aimed = true; d.aimed = false; }
    }
    // 敵：プレイヤーの足元に円
    //   画面に収める処理はしない（プレイヤーは画面の下の方にいるので、収めると円が上へずれて当たらなかった）
    protected override void AimAtWorld(Vector3 worldPos, Vector2 direction) { worldPos.z = 0f; aimWorld = worldPos; aimed = true; }
    protected override bool AIWantsToCast() => NearestOpponent(7f) != null;   // 円は画面のどこにでも置けるので、遠くからでも使う（弓長は距離を取る敵）

    Vector3 Center()
    {
        if (aimed) return aimWorld;
        if (IsEnemyCast) { Transform t = NearestOpponent(); if (t != null) return new Vector3(t.position.x, t.position.y, 0f); }
        return Clamp(CasterPosition + (Vector3)(AimDir() * 3f));
    }

    // ─── ため：空へ射ち上げ、使い手の足元に瞳の魔法陣（外 → 瞳 → まぶたの順に描かれる）、落ちる範囲に予告 ───
    //   2026-12-10 開発者「プレイヤー・弓長を中心に魔法陣を展開」「予告エフェクトは攻撃範囲（矢が落ちる範囲）に」
    Coroutine chargeFx;
    SkillRangeMark areaWarn;
    const float FirstCycle = 0.3f, NextCycle = 0.5f;
    Color AreaColor => IsEnemyCast ? SkillFx.WarnColor(color) : color;
    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        SkillCastFx.Charge c = IsEnemyCast ? base.BeginChargeFx(duration) : null;
        Vector3 center = Center();
        aimWorld = center; aimed = true;
        if (eye != null) Destroy(eye.gameObject);
        eye = EyeCircleFx.Spawn(CasterPosition + Vector3.down * 0.1f, IsEnemyCast ? 2.8f : 2.6f, SkillFx.A(AreaColor, 0.9f), duration * 0.8f, CasterTransform);
        if (areaWarn != null) areaWarn.Close();
        areaWarn = SkillFx.WarnRing(center, AreaRadius(currentLevel), SkillFx.A(AreaColor, 0.85f), duration + FirstCycle);
        // ★ 2026-12-15 浅瀬の弓長（部品に分けた姿）：矢筒から矢を抜き、真上へ引き絞って星を射ち上げる芝居（もとの登場の芝居）。空で星が弾けた所で降り始める
        //   開発者「この登場の動き、スキル発動の動きに使えますか？」
        starAct = null;
        if (IsEnemyCast && CasterTransform != null)
            starAct = BossEntranceAct.BeginSkill(CasterTransform.GetComponent<EnemyController>(), BossEntranceActKind.StarShot, duration);
        if (starAct == null) chargeFx = StartCoroutine(ShootUp(duration));
        return c;
    }
    BossEntranceAct starAct;
    protected override void OnChargeCancelled()
    {
        if (starAct != null) { Destroy(starAct); starAct = null; }
        if (chargeFx != null) StopCoroutine(chargeFx);
        if (eye != null) { SkillBreakFx.Shatter(eye.transform.position, color); eye.Close(0.15f); eye = null; }
        if (areaWarn != null) { areaWarn.Close(); areaWarn = null; }
        aimed = false;
    }

    // 光の矢を空へ射ち上げる（画面の上へ消える）。ための前半に 1 本ずつ
    IEnumerator ShootUp(float d)
    {
        int n = IsEnemyCast ? 7 : arrowsPerWave;
        for (int i = 0; i < n && CasterAlive; i++)
        {
            Vector3 from = CasterPosition + new Vector3(Random.Range(-0.25f, 0.25f), 0.3f, 0f);
            Vector3 up = from + new Vector3(Random.Range(-0.4f, 0.4f), 6f, 0f);
            StartCoroutine(Arrow(from, Vector3.Lerp(from, up, 0.5f), () => up, 0.32f, 0.12f, 0.9f, null));
            SkillParticles.Burst(from, color, 3, 1f, 0.2f, 0.06f);
            if (i == 0) Sound.Play(Sound.MeleeSwing, 0.4f);
            for (float w = 0f; w < d * 0.5f / n; w += Time.deltaTime) yield return null;
        }
    }

    protected override void OnActivate()
    {
        if (chargeFx != null) StopCoroutine(chargeFx);
        SkillLevelData lv = LevelData;
        float damage = lv != null ? CalculateDamage(lv) : 14f;
        int i = I(currentLevel);
        Vector3 center = Center();
        aimed = false;
        if (IsEnemyCast)
        {
            StartCoroutine(Rain(center, enemyWaves, damage, enemyField, enemyHinder, 0f, true));
            return;
        }
        float field = Field[i] * Engrave.DurationMul;   // 紋「長持ち」
        HoldCooldown(FirstCycle + (Waves[i] - 1) * (NextCycle + 0.3f) + 1.5f + field);
        StartCoroutine(Rain(center, Waves[i], damage, field, Slow[i], Flinch[i], false));
    }

    // 波ごと：まぶたが回って重なる → まばたき → 開眼の瞬間に降る。落ちる範囲に予告（満ちる輪）
    //   2026-12-10 開発者「本数を減らして重ねる。最後の矢は巨大にしてカッコよく。他の矢は今より小さく」
    //   ふつうの波：小さな矢 3 本（＋敵は見た目だけ 2 本）が真ん中の近く（半径の 55%）に重なって刺さる。最後の波：巨大な矢 1 本（範囲全部に 2.5 倍）＋小さな矢 2 本
    IEnumerator Rain(Vector3 center, int waves, float damage, float fieldTime, float slow, float flinch, bool enemy)
    {
        float r = AreaRadius(currentLevel);
        List<GameObject> stuck = new List<GameObject>();
        List<Vector3> spots = new List<Vector3>();
        EnemyController self = caster is EnemySkillCaster ec ? ec.Enemy : null;
        if (eye == null) eye = EyeCircleFx.Spawn(CasterPosition + Vector3.down * 0.1f, enemy ? 2.8f : 2.6f, SkillFx.A(AreaColor, 0.9f), 0.25f, CasterTransform);
        for (int w = 0; w < waves; w++)
        {
            // 射っている途中で弓長がすくむ・倒れる：残りの波は来ない
            if (enemy && (self == null || self.IsDeadNow || (self.Status != null && self.Status.Stunned))) break;
            if (!CasterAlive || eye == null) break;
            float cycle = w == 0 ? FirstCycle : NextCycle;
            if (w > 0) { if (areaWarn != null) areaWarn.Close(); areaWarn = SkillFx.WarnRing(center, r, SkillFx.A(AreaColor, 0.85f), cycle + 0.15f); }
            bool open = false;
            eye.Cycle(cycle, () => open = true);
            for (float t = 0f; t < cycle + 0.6f && !open; t += Time.deltaTime) yield return null;
            if (areaWarn != null) { areaWarn.Close(); areaWarn = null; }
            bool last = w == waves - 1;
            CameraShake.Shake(enemy ? 0.08f : 0.05f, 0.15f);
            if (last)
            {
                StartCoroutine(FallArrow(center, 0.06f, 2, damage * 2.5f, r, 3.2f, stuck, spots));
                for (int a = 0; a < 2; a++) StartCoroutine(FallArrow(center + (Vector3)(Random.insideUnitCircle * r * 0.55f), Random.Range(0f, 0.05f), 1, damage, hitRadius, 0.5f, stuck, spots));
            }
            else
            {
                int n = 3 + (enemy ? 2 : 0);
                for (int a = 0; a < n; a++)
                {
                    // 敵：1 本は真ん中（プレイヤー）の近くに
                    Vector2 off = enemy && a == 0 ? Random.insideUnitCircle * r * 0.15f : Random.insideUnitCircle * r * 0.55f;
                    StartCoroutine(FallArrow(center + new Vector3(off.x, off.y, 0f), Random.Range(0f, 0.08f), a < 3 ? 1 : 0, damage, hitRadius, 0.5f, stuck, spots));
                }
            }
            for (float t = 0f; t < waveGap * 0.4f; t += Time.deltaTime) yield return null;
        }
        if (areaWarn != null) { areaWarn.Close(); areaWarn = null; }
        yield return new WaitForSeconds(0.45f);
        if (eye != null) { eye.Close(0.5f); eye = null; }
        if (spots.Count > 0) StartCoroutine(FieldRoutine(center, r, fieldTime, slow, flinch, stuck, spots, enemy));
    }

    // 1 本の矢が空からまっすぐ降って刺さる。hurt：0＝見た目だけ・1＝刺さった所・2＝巨大な矢（範囲 hitR の全部）。size：矢の長さ
    IEnumerator FallArrow(Vector3 land, float delay, int hurt, float damage, float hitR, float size, List<GameObject> stuck, List<Vector3> spots)
    {
        for (float t = 0f; t < delay; t += Time.deltaTime) yield return null;
        bool giant = hurt == 2;
        Vector3 start = land + new Vector3(0f, giant ? 6f : 4.5f, 0f);
        yield return Arrow(start, Vector3.Lerp(start, land, 0.5f), () => land, giant ? 0.3f : 0.16f, giant ? 0.5f : 0.08f, size, () =>
        {
            if (giant)
            {
                // 巨大な矢：地面が割れるように光の輪が 2 重に広がり、土と光が噴き上がる
                SkillFx.Burst(land, 0.3f, hitR * 2.6f, SkillFx.A(Color.white, 0.95f), 0.3f, null, "Effect", 15);
                SkillFx.Burst(land, 0.3f, hitR * 2.1f, SkillFx.A(color, 0.85f), 0.4f, null, "Shadow", 5);
                SkillFx.Burst(land, hitR, hitR * 2.4f, SkillFx.A(color, 0.6f), 0.35f, SkillFx.Glow, "Effect", 14);
                SkillParticles.Burst(land, color, 34, 4.5f, 0.6f, 0.1f, -1.5f);
                CameraShake.Shake(0.16f, 0.28f);
            }
            else
            {
                SkillParticles.Burst(land, color, 3, 1.2f, 0.25f, 0.08f);
                SkillFx.Burst(land, 0.15f, hurt == 1 ? hitR * 2f : 0.4f, SkillFx.A(color, hurt == 1 ? 0.6f : 0.35f), 0.2f, SkillFx.Glow);
            }
            if (hurt > 0)
                foreach (Component t in SkillEffects.OpponentsIn(caster, land, hitR))
                    SkillEffects.Damage(caster, t, damage);
            stuck.Add(StuckArrow(land, giant ? 2.6f : 0.5f));
            spots.Add(land);
        });
    }

    // ★ 矢の原：円の中にいる相手（後から入った相手も）を遅くする。初めて入った敵はひるむ（足に小さな光）。矢どうしは光の線でつながり、中の敵の足元に矢の影。終わりに 1 本ずつ粒に
    IEnumerator FieldRoutine(Vector3 center, float r, float d, float slow, float flinch, List<GameObject> stuck, List<Vector3> spots, bool enemy)
    {
        object key = new object();
        HashSet<Component> entered = new HashSet<Component>();
        List<SpriteRenderer> net = new List<SpriteRenderer>();
        // 網：近い矢どうしをつなぐ金色の細い線
        for (int i = 0; i < spots.Count; i++)
            for (int j = i + 1; j < spots.Count; j++)
            {
                if (Vector2.Distance(spots[i], spots[j]) > 0.9f) continue;
                SpriteRenderer l = SkillFx.Make("ArrowNet", SkillFx.Glow, (spots[i] + spots[j]) * 0.5f, 0.1f, SkillFx.A(color, 0.3f), "Shadow", 3);
                Vector3 dd = spots[j] - spots[i];
                l.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dd.y, dd.x) * Mathf.Rad2Deg);
                float native = l.sprite.bounds.size.x;
                l.transform.localScale = new Vector3(dd.magnitude / native, 0.035f / native, 1f);
                net.Add(l);
            }
        // 円のふち：地面に薄い光の輪（矢の原の広さ）
        SpriteRenderer edge = SkillFx.Make("VolleyField", SkillFx.Ring, center, r * 2f, SkillFx.A(color, 0.35f), "Shadow", 3);
        Dictionary<Component, SpriteRenderer> shadows = new Dictionary<Component, SpriteRenderer>();
        float end = Time.time + d;
        while (Time.time < end)
        {
            List<Component> inside = new List<Component>();
            foreach (Component t in SkillEffects.OpponentsIn(caster, center, r))
            {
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
            float fade = left < 1f ? left : 1f;
            foreach (SpriteRenderer l in net) if (l != null) l.color = SkillFx.A(color, (0.25f + 0.1f * Mathf.Sin(Time.time * 4f)) * fade);
            if (edge != null) edge.color = SkillFx.A(color, (0.25f + 0.08f * Mathf.Sin(Time.time * 3f)) * fade);
            yield return new WaitForSeconds(0.1f);
        }
        if (edge != null) Destroy(edge.gameObject);
        foreach (var kv in shadows) if (kv.Value != null) Destroy(kv.Value.gameObject);
        foreach (SpriteRenderer l in net) if (l != null) Destroy(l.gameObject);
        foreach (GameObject g in stuck)
        {
            if (g == null) continue;
            SkillParticles.Burst(g.transform.position, color, 2, 0.8f, 0.3f, 0.06f);
            Destroy(g);
            yield return new WaitForSeconds(0.03f);
        }
    }

    // 地面に刺さった矢（先端を下にして少し傾け、淡い光）
    GameObject StuckArrow(Vector3 land, float size = 0.9f)
    {
        GameObject obj = new GameObject("StuckArrow");
        obj.transform.position = land + Vector3.up * size * 0.45f;
        obj.transform.rotation = Quaternion.Euler(0f, 0f, 180f + Random.Range(-18f, 18f));
        GameObject headObj = new GameObject("Head");
        headObj.transform.SetParent(obj.transform, false);
        SpriteRenderer sr = headObj.AddComponent<SpriteRenderer>();
        sr.sprite = arrowSprite != null ? arrowSprite : ArrowSprite;
        sr.color = arrowSprite != null ? new Color(1f, 1f, 1f, 0.9f) : SkillFx.A(Color.Lerp(color, Color.white, 0.2f), 0.85f);
        RenderLayers.Set(sr, "Effect");
        sr.sortingOrder = 4;
        SkillFx.SetLongestSide(sr, size);
        SpriteRenderer glow = SkillFx.Make("StuckGlow", SkillFx.Glow, obj.transform.position, size * 0.65f, SkillFx.A(color, 0.3f), "Shadow", 3, obj.transform);
        glow.transform.localPosition = new Vector3(0f, size * 0.45f, 0f);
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
        SkillFx.SetLongestSide(head, Mathf.Max(0.3f, length * 1.3f));
        SpriteRenderer halo = SkillFx.Make("ArrowHalo", SkillFx.Glow, start, Mathf.Max(0.4f, length * 0.8f), SkillFx.A(color, arrowSprite != null ? 0.35f : 0.55f), "Effect", 11, obj.transform);
        halo.transform.localPosition = new Vector3(0f, length * 0.17f, 0f);
        TrailRenderer trail = obj.AddComponent<TrailRenderer>();
        trail.time = length > 1.5f ? 0.25f : 0.14f;
        trail.minVertexDistance = 0.02f;
        trail.widthCurve = new AnimationCurve(new Keyframe(0f, Mathf.Max(0.06f, width * 0.8f)), new Keyframe(1f, 0f));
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
        o.Add(("円", $"半径{areaRadius * (level >= 5 ? 1.25f : 1f):0.#}（指を置いた所）"));
        o.Add(("矢", $"{Waves[i]}波 × {arrowsPerWave}本（刺さった所の半径{hitRadius:0.#}に当たる）"));
        o.Add(("矢の原", $"{Sec(Field[i])}残り、中の敵は速さ{Mul(Slow[i])}（後から入った敵にも）"));
        o.Add(("入った時", $"{Sec(Flinch[i])}ひるむ"));
        o.Add(("CT", "矢の原が消えてから"));
    }
}
