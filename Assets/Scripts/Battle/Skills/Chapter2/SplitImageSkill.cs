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
//     外の輪の印が幻影を出す武器の数だけ灯る → 武器ごとに小さな光の鏡（LightMirrorFx）が一度に立ち、光の帯が走って、鏡から幻影が抜け出る（鏡は割れる）
//     → 幻影は残像を引き、魔法陣は薄く残って逆向きに回る（残り時間で薄く）→ 幻影は光のかけらにほどけて魔法陣へ吸い込まれ、魔法陣が外から閉じる。
//     王子：足元に同じ魔法陣（橙寄り）→ 分身が現れる所に体の大きさの鏡 → 鏡から分身が浮かび出る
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
        RallyGlow.Attach(player.transform, d, SkillFx.A(color, 0.5f), 1.6f);

        // ① 武器ごとに小さな光の鏡が一度に立つ（印から光が伸びる）
        float size = 0.55f * Mathf.Max(0.8f, WeaponBase.SizeMultiplier);
        List<LightMirrorFx> mirrors = new List<LightMirrorFx>();
        for (int i = 0; i < n; i++)
        {
            WeaponBase w = originals[i];
            Vector3 at = w.transform.position + Vector3.down * size * 0.6f;
            mirrors.Add(LightMirrorFx.Spawn(at, size * 0.75f, size * 1.2f, color, w.transform, "Weapon", -5));
            int m = fx.MarkCount > 0 ? i % fx.MarkCount : 0;
            fx.LightMark(m);
            SkillFx.Beam(fx.MarkCount > 0 ? fx.MarkPos(m) : CasterPosition, w.transform.position, SkillFx.A(color, 0.55f), 0.25f, 0.06f);
            yield return new WaitForSeconds(0.025f);
        }
        yield return new WaitForSeconds(0.14f);

        // ② 光の帯が鏡をなで、鏡から幻影が抜け出る（鏡は割れる）
        Color tint = new Color(1f, 0.93f, 0.6f, 1f);
        List<PhantomWeapon> phantoms = new List<PhantomWeapon>();
        for (int i = 0; i < n; i++) if (mirrors[i] != null) mirrors[i].Shine();
        yield return new WaitForSeconds(0.12f);
        for (int i = 0; i < n; i++)
        {
            WeaponBase w = originals[i];
            if (mirrors[i] != null) mirrors[i].Break();
            if (w == null) continue;
            WeaponBase p = slots.SpawnPhantom(w, phantomScale, d, tint);
            if (p != null) { PhantomWeapon ph = p.GetComponent<PhantomWeapon>(); if (ph != null) { ph.sink = fx.transform; phantoms.Add(ph); } }
            yield return new WaitForSeconds(0.05f);
        }
        if (currentLevel < 5)
        {
            // 幻影が消えて（かけらが吸い込まれて）から魔法陣が閉じる
            StartCoroutine(Linger(fx, d, d + 0.4f));
            yield break;
        }
        StartCoroutine(Linger(fx, d, d + 0.15f));
        // Lv5 突進：最後の 1 秒で幻影が止まって近い敵の方を向き、1 つずつ金色の尾を引いて突っ込む
        yield return new WaitForSeconds(Mathf.Max(0f, d - 1f - 0.05f * n));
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
            // ★ 2026-12-11 分身が現れる所に、体の大きさの光の鏡が立つ（足元の魔法陣の印から光が伸びる）
            float mw = Mathf.Clamp(b.size.x * 0.9f, 0.8f, 2.4f), mh = Mathf.Clamp(b.size.y * 1.05f, 1.1f, 3f);
            LightMirrorFx mirror = LightMirrorFx.Spawn(p + Vector3.down * mh * 0.35f, mw, mh, color, null, "Enemy", -5);
            if (circle != null && circle.MarkCount > 0) { int m = n % circle.MarkCount; circle.LightMark(m); circle.Flash(0.6f); SkillFx.Beam(circle.MarkPos(m), mirror.Center, SkillFx.A(color, 0.55f), 0.35f, 0.08f); }
            else SkillFx.Beam(CasterPosition, mirror.Center, SkillFx.A(color, 0.5f), 0.35f, 0.08f);
            SkillParticles.Gather(mirror.Center, color, 0.9f, 0.35f);
            yield return new WaitForSeconds(0.22f);
            if (mirror != null) mirror.Shine();
            yield return new WaitForSeconds(0.2f);
            if (!CasterAlive) { if (mirror != null) mirror.Fade(0.2f); yield break; }

            GameObject obj = Instantiate(enemyClonePrefabs[i], p, Quaternion.identity);
            EnemyController e = obj.GetComponent<EnemyController>();
            if (e != null) { e.isSummoned = true; e.goldDrop = 0; }
            // 光の分身と分かるよう、少し金色に透けて光る（鏡から浮かび出る：透明から濃くなる）
            StartCoroutine(EmergeFromMirror(obj));
            if (mirror != null) mirror.Fade(0.35f);
            RallyGlow.Attach(obj.transform, 9999f, SkillFx.A(color, 0.6f), 1.3f);
            SummonTether.Bind(obj, body);
            clones[i] = obj;
            SkillParticles.Burst(p + Vector3.up * 0.2f, color, 20, 3f, 0.5f, 0.15f);
            yield return new WaitForSeconds(0.2f);
        }
    }

    // 鏡から浮かび出る：金色に透けた姿が、白く光ってから落ち着く
    IEnumerator EmergeFromMirror(GameObject obj)
    {
        SpriteRenderer[] rs = obj != null ? obj.GetComponentsInChildren<SpriteRenderer>(true) : new SpriteRenderer[0];
        for (float t = 0f; t < 0.35f && obj != null; t += Time.deltaTime)
        {
            float k = t / 0.35f;
            foreach (SpriteRenderer sr in rs)
                if (sr != null) sr.color = Color.Lerp(new Color(1f, 1f, 1f, 0f), new Color(1f, 0.95f, 0.75f, 0.85f), k * k);
            yield return null;
        }
        foreach (SpriteRenderer sr in rs) if (sr != null) sr.color = new Color(1f, 0.95f, 0.75f, 0.85f);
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
