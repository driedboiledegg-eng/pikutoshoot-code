using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 3章：大落盤（鉱山の親方。2026-10-30。2026-11-16 作り直し：docs/CHAPTER3_SKILL_REDESIGN.md §8）ドラッグ・型A「片側をふさぐ岩の壁」
//   効き目：ドラッグで向きを決める。結晶から半径 2.0 の所に、その向きを中心に弧の形で岩を並べて落とす（0.25 秒おき・岩 1 つは半径 0.55・すき間なし）
//           下にいた敵はダメージ＋気絶（中ボス・ボスは半分）で壁の外側へ。落ちた岩は壁として残る（RockWall：敵は通れない・敵の弾を止める・自分の弾は通る）
//           CT は壁が全部消えてから数える
//   Lv：岩 3/3/4/4/6、ダメージ＝狼の HP の 6/7/7/8/8 割、気絶 1.0/1.0/1.0/1.2/1.2、耐久 3/3/4/4/5、壁 4/4/5/5/6 秒、MP 40〜34、CT 22〜20
//       Lv5 崩れ落ち：岩が砕ける時（時間切れ・耐久切れとも）、外側の近く（半径 0.8）の敵に 5 割＋0.4 秒ひるみ
//   演出（プレイヤー）：狙う間は岩の影の弧 → 結晶がゆっくり回って沈み、魂の火が土の茶色まじりの紫 → 足元から弧へ岩の文字の帯・落とす所の上に逆さの魔法陣
//                     → 魔法陣が 1 つずつひび割れて砂 → 端から順にドン、ドン、ドン
//   敵（鉱山の親方・魔法陣あり）：戦鎚を掲げる。プレイヤーの足元と左右 2 か所に赤い印と逆さの魔法陣。足元の岩＝ダメージ＋気絶ですぐ砕ける。
//       左右の岩＝6 秒残る壁（プレイヤーの弾を止め、親方の側の弾は通す。プレイヤーの弾 3 発で砕ける）。予告の間にすくむと取りやめ
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class GreatCaveInSkill : DragSkillBase
{
    public override SkillChannel Channels => SkillChannel.Cast | SkillChannel.Damage | SkillChannel.Status | SkillChannel.Duration;
    protected override bool StunCancelsWindup => true;
    public override bool PlayerUsesRange => false;
    public override bool PlayerUsesDuration => true;

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Quiet;
    protected override float PlayerChargeTime => 0.6f;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Heave;   // ★ 2026-12-23 天井へ突き上げる
    protected override float DefaultEnemyWindup => 1.0f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => color;

    [Header("=== 大落盤 ===")]
    [Tooltip("結晶からの距離（武器の輪の外）・岩 1 つの半径・岩を落とす間隔")]
    public float ringRadius = 2.0f;
    public float rockRadius = 0.55f;
    public float interval = 0.25f;
    [Tooltip("Lv5 崩れ落ち：半径・ダメージ（岩のダメージに掛ける。5 割 ÷ 8 割）・ひるみの秒")]
    public float crumbleRadius = 0.8f;
    public float crumbleRatio = 0.625f;
    public float crumbleStun = 0.4f;
    [Header("=== 敵（鉱山の親方）===")]
    [Tooltip("使う距離・岩の半径・左右の岩までの距離・気絶の秒・壁が残る秒・壁の耐久（プレイヤーの弾の数）")]
    public float range = 7f;
    public float enemyRadius = 0.9f;
    public float enemySide = 1.8f;
    public float enemyStun = 1.5f;
    public float enemyWallSeconds = 6f;
    public int enemyWallHits = 3;
    public Sprite rockSprite;
    public Sprite wallSprite;
    public Color color = new Color(0.85f, 0.6f, 0.4f, 0.9f);

    static readonly int[] Count = { 3, 3, 4, 4, 6 };
    static readonly float[] StunSec = { 1.0f, 1.0f, 1.0f, 1.2f, 1.2f };
    static readonly int[] Durability = { 3, 3, 4, 4, 5 };
    static readonly float[] Life = { 4f, 4f, 5f, 5f, 6f };
    static readonly Color Earth = new Color(0.7f, 0.58f, 0.45f, 0.9f);
    static readonly Color EarthPurple = new Color(0.62f, 0.42f, 0.62f, 1f);
    static readonly Color Warn = new Color(1f, 0.35f, 0.2f, 1f);
    const float CrackTime = 0.2f, DropTime = 0.14f;
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;

    // 隣の岩との角度（すき間なく並ぶ）
    float StepDeg => 2f * Mathf.Asin(Mathf.Clamp01(rockRadius / Mathf.Max(0.01f, ringRadius))) * Mathf.Rad2Deg;

    // 落とす所 1 つ分
    class Spot
    {
        public Vector3 at, outward, sky;
        public float radius;
        public bool wall;
        public MagicCircleFx circle;
        public SpriteRenderer shadow, mark;
    }
    readonly List<Spot> spots = new List<Spot>();
    readonly List<RockWall> walls = new List<RockWall>();
    int wallsLeft;
    bool allFallen;
    float crumbleDamage;
    object moodKey;
    Coroutine windupRoutine;

    EnemyController Self => caster is EnemySkillCaster ec ? ec.Enemy : null;

    // 弧に並ぶ岩の場所（端から順）
    void ArcPoints(Vector3 center, Vector2 dir, int n, List<Vector3> at, List<Vector3> outward)
    {
        at.Clear(); outward.Clear();
        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.up;
        float mid = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, step = StepDeg;
        for (int i = 0; i < n; i++)
        {
            float a = (mid + (i - (n - 1) * 0.5f) * step) * Mathf.Deg2Rad;
            Vector3 o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            Vector3 p = center + o * ringRadius; p.z = 0f;
            at.Add(p); outward.Add(o);
        }
    }
    static readonly List<Vector3> tmpAt = new List<Vector3>(), tmpOut = new List<Vector3>();

    // ─── 狙う間：指の向きに、岩の影の並び（弧）が地面にうっすら ───
    readonly List<SpriteRenderer> preview = new List<SpriteRenderer>();
    Vector2 previewDir = Vector2.up;

    public override void ShowAimPreview(bool on)
    {
        if (!on || !CasterAlive) { ClearPreview(); base.ShowAimPreview(false); return; }
        ClearPreview();
        int n = Count[I(currentLevel)];
        for (int i = 0; i < n; i++)
        {
            preview.Add(SkillFx.Make("CaveInAimShadow", SkillFx.Glow, CasterPosition, rockRadius * 2f, new Color(0f, 0f, 0f, 0.3f), "Shadow", 4));
            preview.Add(SkillFx.Make("CaveInAimEdge", SkillFx.Ring, CasterPosition, rockRadius * 2f, SkillFx.A(color, 0.45f), "Shadow", 5));
        }
        PlacePreview();
    }
    public override void UpdateAimPreview(Vector2 screenDirection)
    {
        if (screenDirection.sqrMagnitude > 4f) previewDir = screenDirection.normalized;
        PlacePreview();
    }
    void PlacePreview()
    {
        if (preview.Count == 0 || !CasterAlive) return;
        ArcPoints(CasterPosition, previewDir, preview.Count / 2, tmpAt, tmpOut);
        for (int i = 0; i < tmpAt.Count; i++)
        {
            if (preview[i * 2] != null) preview[i * 2].transform.position = tmpAt[i] + Vector3.down * 0.08f;
            if (preview[i * 2 + 1] != null) preview[i * 2 + 1].transform.position = tmpAt[i];
        }
    }
    void ClearPreview()
    {
        foreach (SpriteRenderer sr in preview) if (sr != null) Destroy(sr.gameObject);
        preview.Clear();
    }

    protected override void OnDragEnded(Vector2 direction)
    {
        if (direction.sqrMagnitude > 0.0001f) previewDir = direction.normalized;
        ClearPreview();
    }
    protected override void OnDragCancelled() => ClearPreview();

    public override void CollectHighlights(List<Component> into)
    {
        if (!CasterAlive) return;
        ArcPoints(CasterPosition, previewDir, Count[I(currentLevel)], tmpAt, tmpOut);
        foreach (Vector3 p in tmpAt)
            foreach (Component c in SkillEffects.OpponentsIn(caster, p, rockRadius))
                if (!into.Contains(c)) into.Add(c);
    }

    protected override bool AIWantsToCast() => NearestOpponent(range * 1.3f) != null;

    // ─── ため ───
    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        SkillCastFx.Charge c = base.BeginChargeFx(duration);
        ClearSpots();
        if (IsEnemyCast) { PlanEnemy(); windupRoutine = StartCoroutine(EnemyWarn(duration)); }
        else { PlanPlayer(); windupRoutine = StartCoroutine(PlayerPrepare(duration)); }
        return c;
    }

    protected override void OnChargeCancelled()
    {
        if (windupRoutine != null) { StopCoroutine(windupRoutine); windupRoutine = null; }
        ClearSpots();
        ClearMood();
    }

    void ClearSpots()
    {
        foreach (Spot s in spots) ClearSpot(s);
        spots.Clear();
    }
    static void ClearSpot(Spot s)
    {
        if (s.circle != null) s.circle.Close();
        if (s.shadow != null) Destroy(s.shadow.gameObject);
        if (s.mark != null) Destroy(s.mark.gameObject);
        s.circle = null; s.shadow = null; s.mark = null;
    }
    void ClearMood()
    {
        PlayerSlimeVisual v = PlayerSlimeVisual.Current;
        if (v != null && moodKey != null) { v.ClearMood(moodKey); v.Lift = 0f; }
        moodKey = null;
    }
    protected override void OnDestroy()
    {
        ClearPreview();
        ClearSpots();
        ClearMood();
        base.OnDestroy();
    }

    // 落とす所の真上の宙
    static Vector3 SkyOver(Vector3 at, float height)
    {
        float y = at.y + height;
        Camera cam = Camera.main;
        if (cam != null)
        {
            float top = cam.ViewportToWorldPoint(new Vector3(0.5f, 0.92f, Mathf.Abs(cam.transform.position.z))).y;
            y = Mathf.Max(at.y + 1.2f, Mathf.Min(y, top));
        }
        return new Vector3(at.x, y, 0f);
    }

    Spot MakeSpot(Vector3 at, Vector3 outward, float r, bool wall, bool red)
    {
        Spot s = new Spot { at = at, outward = outward, radius = r, wall = wall, sky = SkyOver(at, 2.6f) };
        s.shadow = SkillFx.Make("CaveInShadow", SkillFx.Glow, at + Vector3.down * 0.08f, r * 0.8f, new Color(0f, 0f, 0f, 0f), "Shadow", 4);
        s.mark = SkillFx.Make("CaveInMark", SkillFx.Ring, at, r * 2f, SkillFx.A(red ? Warn : color, 0f), "Shadow", 5);
        return s;
    }
    static void SetShadow(Spot s, float k)
    {
        if (s.shadow == null) return;
        float native = Mathf.Max(0.01f, s.shadow.sprite.bounds.size.x);
        float d = s.radius * 2f * (0.45f + 0.55f * k) / native;
        s.shadow.transform.localScale = new Vector3(d, d * 0.5f, 1f);
        s.shadow.color = new Color(0f, 0f, 0f, 0.12f + 0.5f * k);
    }
    void OpenCircle(Spot s, float seconds, bool red)
    {
        Color c = red ? Color.Lerp(Warn, color, 0.35f) : Color.Lerp(color, Color.white, 0.2f);
        s.circle = MagicCircleFx.Spawn(s.sky, s.radius * 2.4f, SkillFx.A(c, 0.95f), MagicCircleTextures.Style.Rune, seconds, null, "Effect", 40, unfold: 0.18f);
        if (s.circle != null) s.circle.transform.rotation = Quaternion.Euler(0f, 0f, 180f);
    }

    // ─── プレイヤー ───
    void PlanPlayer()
    {
        Vector2 dir = fireDirection.sqrMagnitude > 0.0001f ? fireDirection.normalized : previewDir;
        ArcPoints(CasterPosition, dir, Count[I(currentLevel)], tmpAt, tmpOut);
        for (int i = 0; i < tmpAt.Count; i++) spots.Add(MakeSpot(tmpAt[i], tmpOut[i], rockRadius, true, false));
    }

    // 0〜0.6 秒：結晶の回転がゆっくりになって沈み、魂の火が土の茶色まじりの紫に。足元から弧に沿って岩の文字の帯がのび、真上の宙に逆さの魔法陣が並んで開く
    IEnumerator PlayerPrepare(float d)
    {
        PlayerSlimeVisual v = PlayerSlimeVisual.Current;
        if (v != null)
        {
            moodKey = new object();
            v.SetMood(moodKey, new PlayerSlimeVisual.Mood { flame = EarthPurple, flameBlend = 0.85f, spinMul = 0.3f });
            v.Shake(0.02f, d);
        }
        Sound.PlayFirst("skill_charge", Sound.SkillCast, 0.6f);
        Vector3 feet = CasterPosition; feet.z = 0f;
        int n = spots.Count;
        Sprite glyph = MagicCircleTextures.Get(MagicCircleTextures.Style.Rune, MagicCircleTextures.Layer.Core);
        float total = d + CrackTime + n * interval + 0.3f;
        Vector3 midDir = n > 0 ? (spots[0].outward + spots[n - 1].outward).normalized : Vector3.up;
        if (midDir.sqrMagnitude < 0.01f) midDir = n > 0 ? spots[n / 2].outward : Vector3.up;   // 半円：両端が打ち消し合う
        float bandOut = d * 0.3f, bandArc = d * 0.35f, nextGlyph = 0f;
        int outGlyphs = 0, opened = 0;
        float step = StepDeg, half = (n - 1) * 0.5f * step + step * 0.5f;
        float midDeg = Mathf.Atan2(midDir.y, midDir.x) * Mathf.Rad2Deg;
        float arcDone = 0f;
        for (float t = 0f; t < d; t += Time.deltaTime)
        {
            float k = t / d;
            if (v != null) v.Lift = -0.12f * Mathf.SmoothStep(0f, 1f, k);
            // 帯：足元 → 弧の真ん中
            if (t < bandOut)
            {
                if (t >= nextGlyph && outGlyphs < 5)
                {
                    nextGlyph = t + bandOut / 5f;
                    outGlyphs++;
                    Vector3 p = feet + midDir * (ringRadius * outGlyphs / 5f);
                    SkillFx.Burst(p, 0.2f, 0.38f, SkillFx.A(color, 0.8f), total - t, glyph, "Shadow", 5);
                }
            }
            // 帯：弧に沿って両端へ
            else if (t < bandOut + bandArc)
            {
                float reach = half * (t - bandOut) / bandArc;
                while (arcDone <= reach)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        if (arcDone <= 0f && side > 0) continue;
                        float a = (midDeg + side * arcDone) * Mathf.Deg2Rad;
                        Vector3 p = feet + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * ringRadius;
                        SkillFx.Burst(p, 0.2f, 0.38f, SkillFx.A(color, 0.8f), total - t, glyph, "Shadow", 5);
                        SkillParticles.Burst(p, Earth, 1, 0.5f, 0.35f, 0.06f, 2f);
                    }
                    arcDone += 11f;
                }
            }
            // 逆さの魔法陣が端から並んで開く（0.4d〜0.9d）
            while (opened < n && k >= 0.4f + 0.5f * opened / Mathf.Max(1, n))
            {
                OpenCircle(spots[opened], d - t + CrackTime + opened * interval + 0.15f, false);
                opened++;
            }
            for (int i = 0; i < n; i++)
            {
                SetShadow(spots[i], k * 0.45f);
                if (spots[i].mark != null) spots[i].mark.color = SkillFx.A(color, 0.25f + 0.3f * k);
            }
            yield return null;
        }
        while (opened < n) { OpenCircle(spots[opened], CrackTime + opened * interval + 0.15f, false); opened++; }
        windupRoutine = null;
    }

    protected override void OnActivate()
    {
        if (windupRoutine != null) { StopCoroutine(windupRoutine); windupRoutine = null; }
        SkillLevelData lv = LevelData;
        float damage = lv != null ? CalculateDamage(lv) : 29f;
        if (IsEnemyCast)
        {
            if (spots.Count == 0) PlanEnemy();
            if (spots.Count == 0) return;
            StartCoroutine(EnemyFall(damage));
            return;
        }
        int i = I(currentLevel);
        if (spots.Count == 0) PlanPlayer();
        foreach (Spot s in spots) if (s.circle == null) OpenCircle(s, CrackTime + spots.Count * interval + 0.15f, false);
        float life = Life[i] * Engrave.DurationMul;
        crumbleDamage = currentLevel >= 5 ? damage * crumbleRatio : 0f;
        walls.Clear();
        wallsLeft = spots.Count;
        allFallen = false;
        HoldCooldown(CrackTime + (spots.Count - 1) * interval + DropTime + life + 0.2f);
        StartCoroutine(PlayerFall(new List<Spot>(spots), damage, StunSec[i], Durability[i], life));
        spots.Clear();
    }

    // 0.6 秒〜：魔法陣が 1 つずつひび割れて砂がこぼれ、影が濃くなる → 端から順にドン、ドン、ドン
    IEnumerator PlayerFall(List<Spot> list, float damage, float stun, int durability, float life)
    {
        for (int i = 0; i < list.Count; i++)
        {
            StartCoroutine(PlayerRock(list[i], i, damage, stun, durability, life));
            if (i < list.Count - 1) yield return new WaitForSeconds(interval);
        }
        yield return new WaitForSeconds(CrackTime + DropTime + 0.05f);
        ClearMood();
        allFallen = true;
        if (wallsLeft <= 0) EndEffectNow();
    }

    IEnumerator PlayerRock(Spot s, int index, float damage, float stun, int durability, float life)
    {
        yield return Crack(s, false);
        yield return Drop(s.sky, s.at, s.radius, DropTime);
        ClearSpot(s);
        Impact(s.at, s.radius, 0.16f);
        StartCoroutine(HitStop(0.04f));
        Vector3 center = s.at - s.outward * ringRadius;
        foreach (Component c in SkillEffects.OpponentsIn(caster, s.at, s.radius))
        {
            SkillEffects.Damage(caster, c, damage);
            // 中ボスは半分（ボスは Stun の中で半分になる）
            SkillEffects.Stun(caster, c, SkillEffects.IsElite(c) && !SkillEffects.IsBoss(c) ? stun * 0.5f : stun);
            // 壁の外側へ押し出す
            if (c is EnemyController e && !e.IsDeadNow && !e.isObjective)
            {
                Vector3 p = e.transform.position;
                Vector3 dir = new Vector3(p.x - center.x, p.y - center.y, 0f);
                dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : s.outward;
                Vector3 to = center + dir * (ringRadius + s.radius + 0.3f); to.z = p.z;
                if (SkillEffects.OnScreen(to, -0.02f)) e.transform.position = to;
            }
        }
        RockWall w = RockWall.Spawn(s.at, s.outward, s.radius, durability, life, false, wallSprite != null ? wallSprite : rockSprite, currentLevel >= 5, WallGone);
        walls.Add(w);
        if (walls.Count >= 2 && walls[walls.Count - 2] != null) walls[walls.Count - 2].LinkTo(w);
    }

    // 壁が 1 つ消えた：Lv5 は崩れ落ち。全部消えたら CT を数え始める
    void WallGone(RockWall w, bool timedOut)
    {
        if (this == null) return;
        wallsLeft--;
        if (crumbleDamage > 0f && w != null)
        {
            Vector3 at = w.Center + w.Outward * w.Radius;
            foreach (Component c in SkillEffects.OpponentsIn(caster, at, crumbleRadius))
            {
                SkillEffects.Damage(caster, c, crumbleDamage);
                SkillEffects.Stun(caster, c, crumbleStun);
                SkillParticles.Burst(SkillEffects.PosOf(c), Earth, 5, 1.8f, 0.3f, 0.08f, 3f);
            }
        }
        if (wallsLeft <= 0 && allFallen) EndEffectNow();
    }

    // ─── 敵（鉱山の親方）───
    void PlanEnemy()
    {
        Transform t = NearestOpponent(float.MaxValue);
        if (t == null) return;
        Vector3 foot = t.position; foot.z = 0f;
        spots.Add(MakeSpot(foot, Vector3.up, enemyRadius, false, true));
        spots.Add(MakeSpot(foot + Vector3.left * enemySide, Vector3.left, enemyRadius, true, true));
        spots.Add(MakeSpot(foot + Vector3.right * enemySide, Vector3.right, enemyRadius, true, true));
    }

    // 予告：プレイヤーの足元と左右 2 か所に赤い印と逆さの魔法陣・濃くなる影
    IEnumerator EnemyWarn(float d)
    {
        EnemyController self = Self;
        foreach (Spot s in spots) OpenCircle(s, d + CrackTime + spots.Count * interval + 0.2f, true);
        for (float t = 0f; t < d && self != null && !self.IsDeadNow; t += Time.deltaTime)
        {
            float k = t / d;
            foreach (Spot s in spots)
            {
                SetShadow(s, k * 0.7f);
                if (s.mark != null) s.mark.color = SkillFx.A(Warn, 0.45f + 0.3f * Mathf.Sin(t * (10f + 20f * k)));
            }
            yield return null;
        }
        windupRoutine = null;
    }

    IEnumerator EnemyFall(float damage)
    {
        List<Spot> list = new List<Spot>(spots);
        spots.Clear();
        for (int i = 0; i < list.Count; i++)
        {
            StartCoroutine(EnemyRock(list[i], damage));
            if (i < list.Count - 1) yield return new WaitForSeconds(interval);
        }
    }

    IEnumerator EnemyRock(Spot s, float damage)
    {
        if (s.circle == null) OpenCircle(s, CrackTime + 0.2f, true);
        yield return Crack(s, true);
        SpriteRenderer rock = null;
        yield return Drop(s.sky, s.at, s.radius, DropTime, r => rock = r, !s.wall);
        ClearSpot(s);
        Impact(s.at, s.radius, s.wall ? 0.12f : 0.2f);
        if (!s.wall)
        {
            // 足元の岩：ダメージ＋気絶（武器が遅くなる）。落ちたらすぐ砕ける
            foreach (Component c in SkillEffects.OpponentsIn(caster, s.at, s.radius))
            {
                SkillEffects.Damage(caster, c, damage);
                SkillEffects.Stun(caster, c, enemyStun);
            }
            yield break;
        }
        // 左右の岩：残る壁（プレイヤーの弾を止める）
        RockWall.Spawn(s.at, s.outward, s.radius, enemyWallHits, enemyWallSeconds, true, wallSprite != null ? wallSprite : rockSprite, false, null);
    }

    // ─── 岩 ───
    // 魔法陣がひび割れて砂がこぼれ、影が濃くなる
    IEnumerator Crack(Spot s, bool red)
    {
        Sound.PlayFirst("rock_crack", Sound.EnemyHit, 0.45f, null, 0.05f);
        int cracks = 0;
        float from = red ? 0.7f : 0.45f;
        for (float t = 0f; t < CrackTime; t += Time.deltaTime)
        {
            float k = t / CrackTime;
            SetShadow(s, Mathf.Lerp(from, 1f, k));
            if (s.mark != null) s.mark.color = SkillFx.A(red ? Warn : color, 0.55f + 0.35f * k);
            if (cracks < 4 && k >= cracks * 0.22f)
            {
                cracks++;
                float a = Random.Range(0f, Mathf.PI * 2f);
                Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                SkillFx.Beam(s.sky + d * (s.radius * 0.15f), s.sky + d * (s.radius * 1.05f), SkillFx.A(Color.white, 0.9f), CrackTime - t + 0.08f, 0.05f);
            }
            if (Random.value < 0.8f)
                SkillParticles.Burst(s.sky + new Vector3(Random.Range(-s.radius, s.radius) * 0.7f, 0f, 0f), Earth, 1, 0.3f, 0.5f, Random.Range(0.04f, 0.09f), 9f);
            yield return null;
        }
        if (s.circle != null) { s.circle.Close(); s.circle = null; }
        SkillBreakFx.Shatter(s.sky, red ? Color.Lerp(Warn, color, 0.4f) : color, s.radius * 2.4f);
        SkillParticles.Burst(s.sky, Color.Lerp(color, Color.white, 0.4f), 8, 1.4f, 0.7f, 0.07f, 3f);
    }

    // 岩が落ちる（crumble：落ちたらその場で崩れる。壁になる岩は RockWall が同じ所に現れるので、落ちた岩は消す）
    IEnumerator Drop(Vector3 from, Vector3 to, float r, float seconds, System.Action<SpriteRenderer> made = null, bool crumble = false)
    {
        SpriteRenderer rock = SkillFx.Make("Rock", rockSprite != null ? rockSprite : SkillFx.Glow, from, r * 2.1f,
            rockSprite != null ? Color.white : Earth, "Effect", 50);
        SkillFx.SetLongestSide(rock, r * 2.1f);
        made?.Invoke(rock);
        for (float t = 0f; t < seconds && rock != null; t += Time.deltaTime)
        {
            float k = Mathf.Clamp01(t / seconds);
            rock.transform.position = Vector3.Lerp(from, to, k * k);
            SkillFx.Afterimage(rock, 0.3f, 0.12f, Earth);
            yield return null;
        }
        if (rock == null) yield break;
        if (crumble) { rock.transform.position = to; StartCoroutine(Crumble(rock)); }
        else Destroy(rock.gameObject);
    }

    IEnumerator HitStop(float seconds)
    {
        object stop = new object();
        SlowMotion.Request(stop, 0.05f);
        yield return new WaitForSecondsRealtime(seconds);
        SlowMotion.Release(stop);
    }

    // 当たり：ドン・土ぼこり・揺れ・衝撃の輪
    void Impact(Vector3 at, float r, float shake)
    {
        CameraShake.Shake(shake, 0.2f);
        Sound.PlayFirst("rockfall", Sound.EnemyHit, 0.95f, null, 0.05f);
        SkillParticles.Burst(at, Earth, 22, 3.4f, 0.6f, 0.14f, 5f);
        SkillParticles.Burst(at + Vector3.down * 0.1f, new Color(0.85f, 0.78f, 0.68f, 0.7f), 12, 1.5f, 0.9f, 0.22f, -0.4f);
        SkillFx.Burst(at, r * 0.5f, r * 3f, SkillFx.A(color, 0.7f), 0.35f, SkillFx.Ring, "Shadow", 6);
        SkillFx.Burst(at, r * 0.4f, r * 2f, SkillFx.A(Color.white, 0.55f), 0.18f);
    }

    IEnumerator Crumble(SpriteRenderer rock)
    {
        Vector3 scale = rock.transform.localScale;
        Color c0 = rock.color;
        for (float t = 0f; t < 0.35f && rock != null; t += Time.deltaTime)
        {
            float k = t / 0.35f;
            rock.transform.localScale = new Vector3(scale.x * (1f + 0.25f * k), scale.y * (1f - 0.5f * k), 1f);
            rock.color = SkillFx.A(c0, 1f - k);
            if (Random.value < 0.5f) SkillParticles.Burst(rock.transform.position + (Vector3)Random.insideUnitCircle * 0.4f, Earth, 1, 1.2f, 0.4f, 0.1f, 5f);
            yield return null;
        }
        if (rock != null) Destroy(rock.gameObject);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        int n = Count[i];
        o.Add(("岩", $"{n}つを弧に並べて落とす（結晶から{ringRadius:0.#}・約{n * StepDeg:0}°）"));
        o.Add(("気絶", $"{Sec(StunSec[i])}（中ボス・ボスは半分）。壁の外側へ押し出す"));
        o.Add(("壁", $"耐久{Durability[i]}・最長{Sec(Life[i])}。敵と敵の弾を止める（自分の弾は通る）"));
        if (level >= 5) o.Add(("崩れ落ち", $"岩が砕ける時、外側の近く（半径{crumbleRadius:0.#}）の敵にダメージと{Sec(crumbleStun)}のひるみ"));
        o.Add(("CT", "壁が全部消えてから"));
    }
}
