using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2章：分身（エルフの王子の分身。2026-10-28）
//   プレイヤーが使う（2026-10-29 作り直し）：使った瞬間、装備している武器それぞれの幻影が、その武器の所に現れる。
//                     幻影は元の武器と同じ動きの武器で、強さは半分・元の武器と逆回り・溜めはしない（WeaponSlotManager.SpawnPhantom）。
//                     （前は、武器の絵が後ろに浮いて光の矢を撃つだけで、使っているか分かりにくかった）
//   敵が使う：自分の写し（光の姿）を周りに出す。写しは本体といっしょに、同時に光の矢を放つ。
//             放つ前に、射線が細く光る（見てかわす）
//   ★ 2026-10-28：敵の分身の敵（enemyClonePrefabs）が入っていれば、光の写しの代わりに、本物の分身を呼ぶ
//     （王子：2026-10-29 から、HPが75%を切ったら、対の近衛剣を持った分身を呼ぶ。enemyCallBelowHP）。1種類につき1体まで。
//     分身は倒しても奪えず・お金も無く・Wave の撃破数に数えない。本体が倒れると消える
//   Lv3：時間+30%　Lv5：分身・写しが1つ増える
//   【仮】写しは攻撃を受けない（時間で消える）。「一撃で消える写し」は、写しに当たり判定を付ける時に足す
//   ★ 2026-11-14 作り直し（docs/CHAPTER2_SKILL_REDESIGN.md §10 型A）：幻影が付くのは装備の枠の先頭から 3/5/8/10/13 本（1 本に 1 つまで）。強さは元の 4 割。10/10/12/12/12 秒。
//     MP 40〜34・CT 24〜23（幻影が消えてから）。Lv5 突進：消える時、幻影が 1 つずつ近い敵へ突っ込む。足元は金色の文字の輪（六芒星と替えた）。写しは 0.08 秒おきに 1 本ずつ出て、くるっと向きを変えて逆回り
//   ★ 2026-12-11 演出の作り直し（開発者 案 a・鏡は武器ごと b。docs/SKILL_FX_PLAN.md「分身」）：召喚系の魔法陣（SummonCircleFx・文字の輪）が光のペンで描かれ、
//     外の輪の印が幻影を出す武器の数だけ灯る → 同じ日に鏡をやめて「逆光で生まれる影」（開発者「影を分身として出す」）：
//     魔法陣が白く強く光り（光の筋）、武器ごとに光と反対へ長い黒い影がのびる → 光が消えていくと影は縮んで武器へ寄り、残った影がそのまま幻影（黒・後ろからの光の縁）になって逆回りで加わる
//     → 幻影は残像を引き、魔法陣は薄く残る（残り時間で薄く）→ 幻影はかけらにほどけて魔法陣へ吸い込まれ、魔法陣が外から閉じる。
//     王子：足元に同じ魔法陣（橙寄り）→ 逆光で王子の影が分身の出る所までのびる → 影が地面から起き上がって分身（紫がかった黒）になる
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class SplitImageSkill : SkillBase
{
    protected override bool StunCancelsWindup => true;   // ★ 2026-11-14 2章 §0：予告の間にすくんだら取りやめ
    public override SkillChannel Channels => SkillChannel.Cast | SkillChannel.Summon | SkillChannel.Duration | (currentLevel >= 5 ? SkillChannel.Damage : SkillChannel.None);
    static readonly int[] Count = { 3, 5, 8, 10, 13 };
    static readonly float[] Dur2 = { 10f, 10f, 12f, 12f, 12f };
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Quiet;   // ★ 2026-12-11 自前の召喚の魔法陣（前は Mirror）
    protected override float PlayerChargeTime => 0.7f;   // ×1.3 ≒ 0.9 秒（魔法陣を描く）
    public override bool PlayerUsesDuration => false;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 0.8f;
    protected override MagicCircleTextures.Style? CastCircle => null;   // ★ 2026-12-11 自前の召喚の魔法陣（SummonCircleFx）
    protected override Color SkillColor => color;

    [Header("=== 分身 ===")]
    [Tooltip("続く時間（秒。レベルの durationMultiplier を掛ける）")]
    public float duration = 12f;   // ★ 2026-11-14 8→12（希少3 なのに荒熊の怒りと同じ働きだった）
    [Tooltip("撃つ間隔（秒）")]
    public float fireInterval = 1.1f;
    [Tooltip("届く距離")]
    public float range = 7f;
    [Tooltip("敵が使う時の写しの数（HPが半分を切ると+1）")]
    public int enemyCopies = 2;
    [Tooltip("射線が光ってから放つまで（秒。敵が使う時）")]
    public float warnTime = 0.45f;
    [Tooltip("（前の作り）プレイヤーの分身1本あたりのダメージの倍率。2026-10-29 から使わない")]
    public float playerDamageScale = 0.6f;
    [Tooltip("プレイヤーの武器の幻影の強さ（元の武器の何倍か。2026-11-14 0.5→0.4）")]
    public float phantomScale = 0.4f;
    public Color color = new Color(0.95f, 0.9f, 0.45f, 0.85f);
    [Tooltip("敵が使う時に呼ぶ分身（敵の Prefab）。入っていれば、光の写しの代わりにこの敵を1体ずつ呼ぶ（いる間は呼ばない）")]
    public GameObject[] enemyClonePrefabs;
    [Tooltip("敵が分身を呼ぶのは、自分のHPがこの割合を切ってから（1 なら初めから。2026-10-29：王子は戦いの途中で呼ぶ）")]
    [Range(0f, 1f)] public float enemyCallBelowHP = 1f;

    readonly List<GameObject> clones = new List<GameObject>();
    SummonCircleFx circle;

    // ━━━ ため：召喚の魔法陣を描く。印は幻影（分身）の数だけ、ペン先が通ると灯る ━━━
    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        SkillCastFx.Charge c = IsEnemyCast ? base.BeginChargeFx(duration) : null;
        KillCircle();
        int n = IsEnemyCast ? (CallsClones ? Mathf.Max(1, enemyClonePrefabs.Length) : enemyCopies) : Mathf.Max(1, Originals().Count);
        circle = MakeCircle(duration * 0.9f, n);
        StartCoroutine(LightMarks(circle));
        SkillParticles.Gather(CasterPosition + Vector3.up * 0.3f, color, 1f, duration, CasterTransform);
        return c;
    }
    protected override void OnChargeCancelled()
    {
        if (circle != null) { SkillBreakFx.Shatter(circle.transform.position, color, 1.6f); Destroy(circle.gameObject); circle = null; }
    }
    protected override void OnDestroy() { KillCircle(); base.OnDestroy(); }
    void KillCircle() { if (circle != null) Destroy(circle.gameObject); circle = null; }

    SummonCircleFx MakeCircle(float drawTime, int marks)
    {
        Color cc = IsEnemyCast ? SkillFx.WarnColor(color) : color;
        float[] ang = new float[Mathf.Clamp(marks, 1, 16)];
        for (int i = 0; i < ang.Length; i++) ang[i] = (i + 0.5f) * 360f / ang.Length;
        SummonCircleFx fx = SummonCircleFx.Spawn(Feet(), IsEnemyCast ? 2.8f : 2.3f, SkillFx.A(cc, 0.9f), MagicCircleTextures.Style.Rune, drawTime, ang);
        StartCoroutine(FollowCircle(fx));
        return fx;
    }
    Vector3 Feet() => CasterPosition + Vector3.down * 0.05f;
    IEnumerator FollowCircle(SummonCircleFx fx) { while (fx != null && CasterAlive) { fx.transform.position = Feet(); yield return null; } }
    IEnumerator LightMarks(SummonCircleFx fx)
    {
        HashSet<int> lit = new HashSet<int>();
        while (fx != null && lit.Count < fx.MarkCount)
        {
            for (int i = 0; i < fx.MarkCount; i++)
                if (!lit.Contains(i) && fx.PenPassed(i)) { lit.Add(i); fx.LightMark(i); }
            yield return null;
        }
    }
    // 魔法陣を薄く残して逆向きにゆっくり回し、残り時間に合わせて薄くする → 最後に閉じる
    IEnumerator Linger(SummonCircleFx fx, float d, float closeAt)
    {
        if (fx == null) yield break;
        fx.SpinTo(30f, 40f);
        float start = Time.time;
        while (fx != null && Time.time < start + closeAt)
        {
            float left = 1f - (Time.time - start) / Mathf.Max(0.1f, d);
            fx.Dim = Mathf.Lerp(0.18f, 0.45f, Mathf.Clamp01(left));
            yield return null;
        }
        if (fx != null) { fx.Dim = 0.8f; fx.Flash(0.6f); fx.Close(0.5f); }
        if (circle == fx) circle = null;
    }

    // 逆光：魔法陣が白く強く光り、光の筋が四方へのびてから、ゆっくり消えていく（影はこの光と反対へのびる）
    void Backlight(Transform at, float seconds) => StartCoroutine(BacklightRun(at, seconds));
    IEnumerator BacklightRun(Transform at, float seconds)
    {
        if (at == null) yield break;
        Vector3 c = at.position;
        SpriteRenderer core = SkillFx.Make("BackLight", SkillFx.Glow, c, 1f, SkillFx.A(Color.white, 0f), "Shadow", 18);
        SpriteRenderer halo = SkillFx.Make("BackHalo", SkillFx.Glow, c, 1f, SkillFx.A(color, 0f), "Shadow", 17);
        SpriteRenderer flash = SkillFx.Make("BackFlash", SkillFx.Glow, c + Vector3.up * 0.3f, 1f, SkillFx.A(Color.white, 0f), "Effect", 5);
        const int Rays = 12;
        SpriteRenderer[] rays = new SpriteRenderer[Rays];
        for (int i = 0; i < Rays; i++) rays[i] = SkillFx.Make("BackRay", SkillFx.Square, c, 1f, SkillFx.A(Color.Lerp(color, Color.white, 0.6f), 0f), "Shadow", 19);
        float spin = Random.Range(0f, 360f);
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            if (at != null) c = at.position;
            float k = t / seconds;
            float on = k < 0.12f ? k / 0.12f : 1f - UiFx.InOut((k - 0.3f) / 0.7f) * (k > 0.3f ? 1f : 0f);
            core.transform.position = c; halo.transform.position = c; flash.transform.position = c + Vector3.up * 0.3f;
            SkillFx.SetDiameter(core, 2.6f + 1.2f * on);
            SkillFx.SetDiameter(halo, 5.5f * (0.7f + 0.3f * on));
            SkillFx.SetDiameter(flash, 3f);
            core.color = SkillFx.A(Color.white, 0.9f * on);
            halo.color = SkillFx.A(color, 0.55f * on);
            flash.color = SkillFx.A(Color.white, k < 0.15f ? 0.7f * (1f - k / 0.15f) : 0f);   // 一瞬だけ手前も白く
            spin += 25f * Time.deltaTime;
            for (int i = 0; i < Rays; i++)
            {
                float ang = (spin + i * 360f / Rays) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Sin(ang), Mathf.Cos(ang), 0f);
                float len = (i % 2 == 0 ? 3.2f : 2.2f) * (0.4f + 0.6f * on);
                rays[i].transform.position = c + dir * len * 0.5f;
                rays[i].transform.rotation = Quaternion.FromToRotation(Vector3.up, dir);
                rays[i].transform.localScale = new Vector3(i % 2 == 0 ? 3f / 32f : 2f / 32f, len, 1f);
                rays[i].color = SkillFx.A(rays[i].color, 0.5f * on);
            }
            yield return null;
        }
        Destroy(core.gameObject); Destroy(halo.gameObject); Destroy(flash.gameObject);
        foreach (SpriteRenderer r in rays) if (r != null) Destroy(r.gameObject);
    }

    // 幻影を出す武器（装備の枠の先頭から順。1 本に 1 つまで）
    List<WeaponBase> Originals()
    {
        List<WeaponBase> list = new List<WeaponBase>();
        WeaponSlotManager slots = WeaponSlotManager.Instance;
        if (slots == null) return list;
        foreach (WeaponBase w in slots.ActiveWeapons)
            if (w != null && w.weaponData != null && !w.isPhantom && w.holdSource == null && w.gameObject.activeInHierarchy) list.Add(w);
        int n = Mathf.Min(list.Count, Count[I(currentLevel)] + Engrave.ExtraSummons);
        if (list.Count > n) list.RemoveRange(n, list.Count - n);
        return list;
    }
    bool CallsClones => IsEnemyCast && enemyClonePrefabs != null && enemyClonePrefabs.Length > 0;

    protected override bool AIWantsToCast()
    {
        if (CallsClones)
        {
            if (caster is EnemySkillCaster ec && ec.Enemy != null && ec.Enemy.HPRatio >= enemyCallBelowHP) return false;
            return MissingClone() >= 0 && NearestOpponent(range + 4f) != null;
        }
        return NearestOpponent(range + 2f) != null;
    }

    // まだいない分身の番号（全部いれば -1）
    int MissingClone()
    {
        while (clones.Count < enemyClonePrefabs.Length) clones.Add(null);
        for (int i = 0; i < enemyClonePrefabs.Length; i++)
            if (enemyClonePrefabs[i] != null && clones[i] == null) return i;
        return -1;
    }

    protected override void OnActivate()
    {
        SkillLevelData lv = LevelData;
        float d = (IsEnemyCast ? duration : Dur2[I(currentLevel)]) * Engrave.SummonLingerMul;   // ★ 2026-11-13 紋「居残り」
        float damage = lv != null ? CalculateDamage(lv) : 12f;
        int extra = 0;

        if (CallsClones) { StartCoroutine(CallClonesThenClose()); return; }

        List<Sprite> sprites = new List<Sprite>();
        if (IsEnemyCast && caster is EnemySkillCaster ec && ec.Enemy != null)
        {
            Sprite body = ec.Enemy.encyclopedia != null ? ec.Enemy.encyclopedia.icon : null;
            int n = enemyCopies + extra + (ec.Enemy.HPRatio < 0.5f ? 1 : 0);
            for (int i = 0; i < n; i++) sprites.Add(body);
        }
        else if (caster is PlayerSkillCaster pc && pc.Player != null)
        {
            // ★ 2026-11-14：装備の枠の先頭から表の本数だけ、武器の幻影が 1 本ずつ現れる（強さ 4 割・逆回り）。CT は幻影が消えてから
            HoldCooldown(d + 0.08f * Count[I(currentLevel)] + 0.5f);
            StartCoroutine(PlayerPhantoms(pc.Player, d, damage));
            return;
        }
        if (sprites.Count == 0) return;
        if (circle != null) { circle.Close(0.5f); circle = null; }

        SkillFx.Burst(CasterPosition, 0.4f, 3f, color, 0.5f);
        SkillParticles.Burst(CasterPosition + Vector3.up * 0.3f, color, 30, 4f, 0.6f, 0.14f);
        StartCoroutine(Run(sprites, d, damage));
    }

    IEnumerator Run(List<Sprite> sprites, float d, float damage)
    {
        List<SpriteRenderer> ghosts = new List<SpriteRenderer>();
        // ★ 2026-10-28：敵の写しは、本体と同じ大きさにして、本体に重ならない距離の輪に並べる
        Bounds body = CasterBounds();
        float ringR = IsEnemyCast ? Mathf.Max(1.6f, Mathf.Max(body.size.x, body.size.y) + 0.35f) : 0.9f;
        for (int i = 0; i < sprites.Count; i++)
        {
            GameObject g = new GameObject("SplitImage_Ghost");
            SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
            sr.sprite = sprites[i];
            sr.color = new Color(1f, 0.97f, 0.75f, 0.55f);
            RenderLayers.Set(sr, "Effect");   // ★ 2026-10-29 層を決める（前は決めておらず、地面などの下に隠れて見えにくかった）
            sr.sortingOrder = 50;
            if (!IsEnemyCast)
            {
                g.transform.localScale = Vector3.one * 0.5f * WeaponBase.SizeMultiplier;   // ★ 2026-10-29 大きく（0.38 → 0.5）
                // 分身の後ろに光（どこに分身がいるか分かるように）
                SpriteRenderer halo = SkillFx.Make("GhostHalo", SkillFx.Glow, g.transform.position, 0.9f, SkillFx.A(color, 0.55f), "Effect", 49, g.transform);
                halo.transform.localPosition = Vector3.zero;
            }
            else if (sr.sprite != null && body.size.y > 0.01f)
                g.transform.localScale = Vector3.one * (body.size.y / Mathf.Max(0.01f, sr.sprite.bounds.size.y));
            g.transform.position = CasterPosition;
            ghosts.Add(sr);
        }

        // ★ 2026-10-29：プレイヤーが使っている間は、プレイヤーの周りに金色の光の輪（使っていると分かるように）
        if (!IsEnemyCast && caster is PlayerSkillCaster pcAura && pcAura.Player != null)
            RallyGlow.Attach(pcAura.Player.transform, d, SkillFx.A(color, 0.7f), 1.6f);
        float end = Time.time + d, next = Time.time + 0.4f;
        while (Time.time < end && CasterAlive)
        {
            // 写し・分身は、使い手の後ろで扇のように並んで浮く
            Vector3 center = CasterPosition;
            for (int i = 0; i < ghosts.Count; i++)
            {
                if (ghosts[i] == null) continue;
                Vector3 off;
                if (IsEnemyCast)
                {
                    // 左下〜上〜右下の輪（本体の真上・左右。真ん中＝本体の位置には置かない）
                    float t = ghosts.Count == 1 ? 0f : i / (ghosts.Count - 1f);
                    float a = (ghosts.Count == 1 ? 180f : Mathf.Lerp(200f, -20f, t)) * Mathf.Deg2Rad;
                    off = new Vector3(Mathf.Cos(a) * ringR, Mathf.Sin(a) * ringR * 0.8f, 0f);
                }
                else
                {
                    float spread = ghosts.Count == 1 ? 0f : (i / (ghosts.Count - 1f) - 0.5f) * 2f;
                    off = new Vector3(spread * ringR, -0.6f - Mathf.Abs(spread) * 0.3f, 0f);
                }
                off.y += Mathf.Sin(Time.time * 3f + i) * 0.08f;
                ghosts[i].transform.position = Vector3.Lerp(ghosts[i].transform.position, center + off, 0.2f);
                ghosts[i].color = IsEnemyCast
                    ? new Color(1f, 0.97f, 0.75f, 0.45f + 0.15f * Mathf.Sin(Time.time * 5f + i))
                    : new Color(1f, 0.97f, 0.8f, 0.8f + 0.15f * Mathf.Sin(Time.time * 5f + i));   // ★ プレイヤーの分身は濃く
            }

            if (Time.time >= next)
            {
                next = Time.time + fireInterval;
                Transform target = NearestOpponent(range);
                if (target != null) StartCoroutine(Volley(ghosts, target, damage));
            }
            yield return null;
        }

        foreach (SpriteRenderer g in ghosts)
            if (g != null)
            {
                SkillParticles.Burst(g.transform.position, color, 10, 2f, 0.4f, 0.12f);
                Destroy(g.gameObject);
            }
    }

    // ━━━ プレイヤー：武器の幻影（2026-10-29。2026-11-14 作り直し §10）━━━
    IEnumerator PlayerPhantoms(PlayerController player, float d, float dashDamage)
    {
        WeaponSlotManager slots = WeaponSlotManager.Instance;
        if (slots == null) yield break;
        List<WeaponBase> originals = Originals();
        int n = originals.Count;
        if (n == 0) { if (circle != null) { circle.Close(0.4f); circle = null; } yield break; }
        SummonCircleFx fx = circle != null ? circle : MakeCircle(0.15f, n);
        circle = fx;
        fx.Flash(1f);
        fx.Ratchet(360f / Mathf.Max(1, fx.MarkCount));
        SkillParticles.Burst(CasterPosition + Vector3.up * 0.3f, color, 24, 3.5f, 0.5f, 0.1f);

        // ① 光の魔法陣が強く光る（逆光）→ 武器ごとに、光と反対の向きへ長い黒い影がのびる
        //   → 光が消えていくと影は縮んで武器の所へ寄り、残った影がそのまま幻影になって逆回りで戦いに加わる
        Color shade = new Color(0.07f, 0.05f, 0.12f, 1f);
        Color rimC = new Color(1f, 0.93f, 0.65f, 1f);
        Backlight(fx.transform, 0.95f);
        List<SpriteRenderer> ground = new List<SpriteRenderer>();
        List<Vector3> baseScale = new List<Vector3>();
        for (int i = 0; i < n; i++)
        {
            WeaponBase w = originals[i];
            SpriteRenderer wsr = w != null ? w.GetComponent<SpriteRenderer>() : null;
            SpriteRenderer g = SkillFx.Make("CastShadow", wsr != null && wsr.sprite != null ? wsr.sprite : SkillFx.Glow, w.transform.position, 1f, SkillFx.A(shade, 0f), "Shadow", 20);
            Vector3 bs = wsr != null ? wsr.transform.lossyScale : Vector3.one * 0.5f;
            g.transform.localScale = bs;
            ground.Add(g); baseScale.Add(bs);
            int m = fx.MarkCount > 0 ? i % fx.MarkCount : 0;
            fx.LightMark(m);
        }
        const float Grow = 0.16f, Hold = 0.3f, Shrink = 0.45f;
        for (float t = 0f; t < Grow + Hold + Shrink; t += Time.deltaTime)
        {
            float stretch = t < Grow ? UiFx.OutCubic(t / Grow) : t < Grow + Hold ? 1f : 1f - UiFx.InOut((t - Grow - Hold) / Shrink);
            float dark = Mathf.Clamp01(t / Grow);
            Vector3 c = fx != null ? fx.transform.position : CasterPosition;
            for (int i = 0; i < n; i++)
            {
                WeaponBase w = originals[i];
                SpriteRenderer g = ground[i];
                if (w == null || g == null) continue;
                Vector3 wp = w.transform.position;
                Vector3 dir = wp - c; dir.z = 0f;
                if (dir.sqrMagnitude < 0.0001f) dir = Vector3.up;
                dir.Normalize();
                float len = 1f + 2.2f * stretch;   // 光と反対へ、のびるほど長く
                g.transform.position = wp + dir * (len - 1f) * 0.5f * Mathf.Max(0.3f, baseScale[i].y);
                g.transform.rotation = Quaternion.FromToRotation(Vector3.up, dir);
                g.transform.localScale = new Vector3(baseScale[i].x * (1f + 0.15f * stretch), baseScale[i].y * len, 1f);
                g.color = SkillFx.A(shade, 0.82f * dark);
            }
            yield return null;
        }

        // ② 残った影がそのまま幻影になる（ぬるっと濃くなって回り出す）
        List<PhantomWeapon> phantoms = new List<PhantomWeapon>();
        for (int i = 0; i < n; i++)
        {
            WeaponBase w = originals[i];
            if (ground[i] != null) Destroy(ground[i].gameObject);
            if (w == null) continue;
            WeaponBase p = slots.SpawnPhantom(w, phantomScale, d, shade);
            if (p != null) { PhantomWeapon ph = p.GetComponent<PhantomWeapon>(); if (ph != null) { ph.sink = fx.transform; ph.MakeShadow(rimC); phantoms.Add(ph); } }
            yield return new WaitForSeconds(0.03f);
        }
        if (currentLevel < 5)
        {
            // 幻影が消えて（かけらが吸い込まれて）から魔法陣が閉じる
            StartCoroutine(Linger(fx, d, d + 0.4f));
            yield break;
        }
        StartCoroutine(Linger(fx, d, d + 0.15f));
        // Lv5 突進：最後の 1 秒で幻影が止まって近い敵の方を向き、1 つずつ金色の尾を引いて突っ込む
        yield return new WaitForSeconds(Mathf.Max(0f, d - 1f - 0.03f * n));
        phantoms.RemoveAll(p => p == null);
        if (fx != null) fx.Flash(1f);
        foreach (PhantomWeapon ph in phantoms) ph.Hold();
        for (int i = 0; i < phantoms.Count; i++)
        {
            PhantomWeapon ph = phantoms[i];
            if (ph == null) continue;
            Transform t = SkillTargeting.NearestOpponent(caster, ph.transform.position, 12f);
            Component target = t != null ? (Component)t.GetComponent<EnemyController>() : null;
            ph.Dash(target, dashDamage, caster, 0.2f);
            yield return new WaitForSeconds(0.08f);
        }
    }

    IEnumerator CallClonesThenClose()
    {
        yield return CallClones();
        yield return new WaitForSeconds(0.3f);
        if (circle != null) { circle.Close(0.5f); circle = null; }
    }

    // ━━━ 本物の分身を呼ぶ（敵）━━━
    //   本体の左右（本体に重ならない距離）に魔法陣が開き、そこから分身が現れる
    IEnumerator CallClones()
    {
        EnemyController body = caster is EnemySkillCaster ec ? ec.Enemy : null;
        if (body == null) yield break;
        Bounds b = CasterBounds();
        float side = Mathf.Max(1.8f, Mathf.Max(b.size.x, b.size.y) + 0.6f);
        SkillParticles.Burst(CasterPosition + Vector3.up * 0.3f, color, 30, 4f, 0.6f, 0.14f);

        for (int n = 0; n < enemyClonePrefabs.Length; n++)
        {
            int i = MissingClone();
            if (i < 0 || !CasterAlive) yield break;
            // 1体目は画面の真ん中に近い側、2体目はその反対（それ以上は上）。★ 2026-12-11 王子が端にいると分身が画面の外に出ていた
            Camera cam = Camera.main;
            float inward = cam != null && CasterPosition.x > cam.transform.position.x ? -1f : 1f;
            Vector3 off = i == 0 ? new Vector3(side * inward, 0.2f) : i == 1 ? new Vector3(-side * inward, 0.2f) : new Vector3(0f, side);
            Vector3 p = CasterPosition + off;
            // ★ 2026-12-11 足元の光の魔法陣が強く光り（逆光）、王子の黒い影が光と反対へ、分身の出る所までのびる
            //   → 光が消えていくが影は残り、影がそのまま起き上がって分身になる
            if (circle != null && circle.MarkCount > 0) { circle.LightMark(n % circle.MarkCount); circle.Flash(1f); }
            Backlight(circle != null ? circle.transform : CasterTransform, 1.0f);
            Vector3 from = CasterPosition + Vector3.down * 0.1f;
            Vector3 to = p + Vector3.down * 0.1f;
            Vector3 dir = to - from; float dist = Mathf.Max(0.5f, dir.magnitude); dir /= dist;
            float bw = Mathf.Clamp(b.size.x * 0.75f, 0.6f, 2f);
            SpriteRenderer shadowLine = SkillFx.Make("CastShadow", SkillFx.Glow, from, 1f, SkillFx.A(new Color(0.05f, 0.03f, 0.1f), 0f), "Shadow", 20);
            Vector3 unit = shadowLine.transform.localScale;
            shadowLine.transform.rotation = Quaternion.FromToRotation(Vector3.up, dir);
            for (float t = 0f; t < 0.3f; t += Time.deltaTime)
            {
                float k = UiFx.OutCubic(t / 0.3f);
                float len = Mathf.Lerp(0.4f, dist + bw * 0.6f, k);
                shadowLine.transform.position = from + dir * len * 0.5f;
                shadowLine.transform.localScale = new Vector3(unit.x * bw, unit.y * len, 1f);
                shadowLine.color = SkillFx.A(shadowLine.color, 0.85f * Mathf.Clamp01(t / 0.12f));
                yield return null;
            }
            yield return new WaitForSeconds(0.2f);
            if (!CasterAlive) { Destroy(shadowLine.gameObject); yield break; }

            GameObject obj = Instantiate(enemyClonePrefabs[i], p, Quaternion.identity);
            EnemyController e = obj.GetComponent<EnemyController>();
            if (e != null) { e.isSummoned = true; e.goldDrop = 0; }
            // 影の分身：のびた影が縮んで分身の足元に集まり、分身は地面に寝た黒い影から起き上がる
            StartCoroutine(RiseFromShadow(obj, shadowLine, to, unit, bw));
            RallyGlow.Attach(obj.transform, 9999f, SkillFx.A(color, 0.35f), 1.3f);   // 後ろからの光の縁
            SummonTether.Bind(obj, body);
            clones[i] = obj;
            yield return new WaitForSeconds(0.2f);
        }
    }

    public static readonly Color ShadowTint = new Color(0.22f, 0.17f, 0.3f, 0.95f);   // 影の分身の色（真っ黒だと見えないので、少し紫がかった黒）

    // 影から起き上がる：地面に寝た黒い影（縦につぶれた姿）が、ぬるっと起き上がって分身になる。のびた影は足元へ縮んで消える
    IEnumerator RiseFromShadow(GameObject obj, SpriteRenderer line, Vector3 foot, Vector3 unit, float bw)
    {
        SpriteRenderer[] rs = obj != null ? obj.GetComponentsInChildren<SpriteRenderer>(true) : new SpriteRenderer[0];
        Vector3 scale0 = obj != null ? obj.transform.localScale : Vector3.one;
        Vector3 lineFrom = line != null ? line.transform.position : foot;
        Vector3 lineScale = line != null ? line.transform.localScale : Vector3.one;
        const float T = 0.55f;
        for (float t = 0f; t < T && obj != null; t += Time.deltaTime)
        {
            float k = t / T;
            float up = UiFx.OutBack(Mathf.Clamp01(k * 1.1f));
            obj.transform.localScale = new Vector3(scale0.x * Mathf.Lerp(1.25f, 1f, k), scale0.y * Mathf.Max(0.08f, up), scale0.z);
            Color c = Color.Lerp(new Color(0.03f, 0.02f, 0.06f, 0.9f), ShadowTint, k * k);
            foreach (SpriteRenderer sr in rs) if (sr != null) sr.color = c;
            if (line != null)
            {
                line.transform.position = Vector3.Lerp(lineFrom, foot, UiFx.InOut(k));
                line.transform.localScale = new Vector3(lineScale.x, Mathf.Lerp(lineScale.y, unit.y * bw * 0.5f, UiFx.InOut(k)), 1f);
                line.color = SkillFx.A(line.color, 0.85f * (1f - k));
            }
            yield return null;
        }
        if (line != null) Destroy(line.gameObject);
        if (obj == null) yield break;
        obj.transform.localScale = scale0;
        // 影のままでいる（体の部品の色を毎フレーム戻す。部品の動きが色を変えても黒い影に見えるように）
        while (obj != null)
        {
            foreach (SpriteRenderer sr in rs) if (sr != null && sr.enabled) sr.color = new Color(ShadowTint.r, ShadowTint.g, ShadowTint.b, Mathf.Min(ShadowTint.a, sr.color.a));
            yield return null;
        }
    }

    // 使い手の絵の大きさ（敵：体の部品をまとめた大きさ。無ければ 1×1）
    Bounds CasterBounds()
    {
        Bounds b = new Bounds(CasterPosition, Vector3.one);
        if (caster is EnemySkillCaster ec && ec.Enemy != null)
        {
            bool first = true;
            foreach (SpriteRenderer r in ec.Enemy.GetComponentsInChildren<SpriteRenderer>())
            {
                if (r.sprite == null || !r.enabled) continue;
                if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
            }
        }
        return b;
    }

    // 写し・分身がいっせいに撃つ（敵が使う時は、射線が先に光る）
    IEnumerator Volley(List<SpriteRenderer> ghosts, Transform target, float damage)
    {
        if (IsEnemyCast)
        {
            foreach (SpriteRenderer g in ghosts)
                if (g != null) SkillFx.Beam(g.transform.position, target.position, SkillFx.A(color, 0.35f), warnTime, 0.06f);   // 細い射線
            yield return new WaitForSeconds(warnTime);
        }
        foreach (SpriteRenderer g in ghosts)
        {
            if (g == null || target == null) continue;
            Vector3 from = g.transform.position;
            Vector3 to = target.position;
            SkillFx.Beam(from, to + Vector3.up * 0.2f, color, 0.18f, 0.2f);
            SkillParticles.Burst(to + Vector3.up * 0.2f, color, 8, 2f, 0.3f, 0.1f);
            Component c = target.GetComponent<EnemyController>() as Component ?? target.GetComponent<PlayerController>();
            if (c != null) SkillEffects.Damage(caster, c, damage);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("幻影", $"装備の先頭から{Count[I(level)]}本の武器に（1本に1つ）"));
        o.Add(("強さ", "元の武器の" + Pct(phantomScale)));
        o.Add(("回り方", "元の武器と逆回り"));
        o.Add(("時間", Sec(Dur2[I(level)])));
        if (level >= 5) o.Add(("突進", "消える時、幻影が 1 つずつ近い敵へ突っ込む"));
        o.Add(("CT", "幻影が消えてから"));
    }
}
