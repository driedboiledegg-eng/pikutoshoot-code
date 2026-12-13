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
//   ★ 2026-12-12 影はわかりにくかった（開発者「なんかわかりにくい」→ 案 a 写し身・「ボススキルなので派手に」）：
//     ため：画面が少し暗くなり、魔法陣が描かれる → 印から光の糸が武器へ 1 本ずつのび、武器が白く光をためる
//     → いっせいに止め・揺れ・魔法陣が白く弾け、本物から写し（すける水色・白いふち。写しは全部この色）がはがれ出て逆回り（裂け目の光の線・水色の輪）
//     → 終わりは写しが本物へ戻って重なり、ぱっと光って消える → 魔法陣が閉じる。
//     王子：印から光の糸が王子へ → 王子が白く光をためる → 止め・揺れ、王子の体から水色の写しがはがれ出て、残像を引いて横へすべって離れる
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
        DimOn();
        SkillParticles.Gather(CasterPosition + Vector3.up * 0.3f, color, 1f, duration, CasterTransform);
        return c;
    }
    protected override void OnChargeCancelled()
    {
        DimOff();
        if (circle != null) { SkillBreakFx.Shatter(circle.transform.position, color, 1.6f); Destroy(circle.gameObject); circle = null; }
    }
    protected override void OnDestroy() { KillCircle(); DimOff(); base.OnDestroy(); }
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

    // ━━━ 写し身の部品（2026-12-12）━━━
    public static readonly Color CopyColor = new Color(0.45f, 0.9f, 1f, 1f);    // 写しの色（すける水色）。本物と見分けるため、写しは全部この色
    public static readonly Color CopyGlow = new Color(0.55f, 0.92f, 1f, 1f);    // 写しの後ろの光

    // 画面を少し暗くする（ための間。写しが出る瞬間に戻す）
    object dimKey;
    void DimOn() { dimKey = dimKey ?? new object(); ScreenDim.Request(dimKey, new Color(0.03f, 0.05f, 0.16f), 0.32f); }
    void DimOff() { if (dimKey != null) ScreenDim.Release(dimKey); }

    // 止め：写しがはがれる瞬間だけ時間をほぼ止める（ふつうの時間で数える）
    IEnumerator HitStop(float realSeconds)
    {
        object key = new object();
        SlowMotion.Request(key, 0.08f);
        yield return new WaitForSecondsRealtime(realSeconds);
        SlowMotion.Release(key);
    }

    // 光の糸：魔法陣の印から相手（武器・王子）へ、ドットの細い光がのびて付いていく。done が立つと細くなって消える
    class Thread { public bool done; public bool reached; }
    Thread SpinThread(System.Func<Vector3> from, Transform to, float grow)
    {
        Thread th = new Thread();
        StartCoroutine(ThreadRun(th, from, to, grow));
        return th;
    }
    IEnumerator ThreadRun(Thread th, System.Func<Vector3> from, Transform to, float grow)
    {
        SpriteRenderer core = SkillFx.Make("CopyThread", SkillFx.Square, from(), 1f, SkillFx.A(Color.white, 0.95f), "Effect", 9);
        SpriteRenderer halo = SkillFx.Make("CopyThreadGlow", SkillFx.Glow, from(), 1f, SkillFx.A(CopyGlow, 0.5f), "Effect", 8);
        SpriteRenderer tip = SkillFx.Make("CopyThreadTip", SkillFx.Glow, from(), 0.5f, SkillFx.A(Color.white, 0.9f), "Effect", 10);
        Vector3 haloUnit = halo.transform.localScale;
        float t = 0f, out_ = 0f;
        while (out_ < 0.18f)
        {
            t += Time.deltaTime;
            if (th.done) out_ += Time.deltaTime;
            Vector3 a = from();
            Vector3 b = to != null ? to.position : a;
            float k = UiFx.OutCubic(Mathf.Clamp01(t / grow));
            if (k >= 1f && !th.reached)
            {
                th.reached = true;
                SkillFx.Burst(b, 0.1f, 0.8f, SkillFx.A(Color.white, 0.95f), 0.18f, SkillFx.Glow, "Effect", 11);
                SkillParticles.Burst(b, CopyGlow, 6, 1.8f, 0.25f, 0.08f);
            }
            Vector3 end = Vector3.Lerp(a, b, k);
            Vector3 d = end - a; float len = Mathf.Max(0.01f, d.magnitude);
            Quaternion r = Quaternion.FromToRotation(Vector3.up, d / len);
            float w = (th.done ? 1f - out_ / 0.18f : 1f) * (1f + 0.3f * Mathf.Sin(t * 30f));
            core.transform.position = a + d * 0.5f; core.transform.rotation = r;
            core.transform.localScale = new Vector3(2f / 32f * w, len, 1f);
            halo.transform.position = a + d * 0.5f; halo.transform.rotation = r;
            halo.transform.localScale = new Vector3(haloUnit.x * 0.35f * w, haloUnit.y * len, 1f);
            tip.transform.position = end;
            tip.color = SkillFx.A(Color.white, th.reached ? 0.5f * w : 0.95f);
            yield return null;
        }
        Destroy(core.gameObject); Destroy(halo.gameObject); Destroy(tip.gameObject);
    }

    // 本物が光をためる：白い光が脈打ちながら大きくなる（done で消える）
    IEnumerator Charge(Transform at, float size, float seconds)
    {
        if (at == null) yield break;
        SpriteRenderer g = SkillFx.Make("CopyCharge", SkillFx.Glow, at.position, 0.2f, SkillFx.A(Color.white, 0f), "Effect", 12);
        for (float t = 0f; t < seconds && at != null; t += Time.deltaTime)
        {
            float k = t / seconds;
            g.transform.position = at.position;
            SkillFx.SetDiameter(g, size * (0.3f + 0.7f * k) * (1f + 0.12f * Mathf.Sin(t * 40f)));
            g.color = SkillFx.A(Color.Lerp(CopyGlow, Color.white, k), 0.35f + 0.6f * k);
            yield return null;
        }
        Destroy(g.gameObject);
    }

    // はがれる瞬間：白い大きな光・水色の輪・裂け目の光の線（回る向きに沿って）・火花
    void SplitFlash(Vector3 at, Vector3 tangent, float size)
    {
        SkillFx.Burst(at, size * 0.3f, size * 1.6f, SkillFx.A(Color.white, 1f), 0.25f, SkillFx.Glow, "Effect", 21);
        SkillFx.Burst(at, size * 0.4f, size * 2.2f, SkillFx.A(CopyGlow, 0.95f), 0.35f, null, "Effect", 20);
        SkillParticles.Burst(at, Color.Lerp(CopyGlow, Color.white, 0.5f), 14, 3.5f, 0.4f, 0.1f);
        StartCoroutine(Tear(at, tangent, size));
    }
    IEnumerator Tear(Vector3 at, Vector3 tangent, float size)
    {
        if (tangent.sqrMagnitude < 0.0001f) tangent = Vector3.right;
        tangent.Normalize();
        SpriteRenderer l = SkillFx.Make("CopyTear", SkillFx.Square, at, 1f, SkillFx.A(Color.white, 1f), "Effect", 22);
        l.transform.rotation = Quaternion.FromToRotation(Vector3.up, new Vector3(-tangent.y, tangent.x, 0f));
        const float T = 0.28f;
        for (float t = 0f; t < T; t += Time.deltaTime)
        {
            float k = t / T;
            l.transform.localScale = new Vector3(3f / 32f * (1f - k), size * (0.8f + 1.4f * UiFx.OutCubic(k)), 1f);
            l.color = SkillFx.A(Color.Lerp(Color.white, CopyGlow, k), 1f - k * k);
            yield return null;
        }
        Destroy(l.gameObject);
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
            HoldCooldown(d + 0.04f * Count[I(currentLevel)] + 1.2f);
            StartCoroutine(PlayerPhantoms(pc.Player, d, damage));
            return;
        }
        DimOff();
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

    // ━━━ プレイヤー：写し身（2026-12-12。docs/SKILL_FX_PLAN.md「分身」）━━━
    //   魔法陣の印から光の糸が武器へ 1 本ずつのびる → 武器が白く光をためる → いっせいに止め・揺れ、
    //   本物から写し（すける水色・白いふち）がはがれ出て逆回り → 終わりは写しが本物へ戻って重なり、ぱっと光る
    IEnumerator PlayerPhantoms(PlayerController player, float d, float dashDamage)
    {
        WeaponSlotManager slots = WeaponSlotManager.Instance;
        if (slots == null) { DimOff(); yield break; }
        List<WeaponBase> originals = Originals();
        int n = originals.Count;
        if (n == 0) { DimOff(); if (circle != null) { circle.Close(0.4f); circle = null; } yield break; }
        SummonCircleFx fx = circle != null ? circle : MakeCircle(0.15f, n);
        circle = fx;
        fx.Flash(1f);
        fx.Ratchet(360f / Mathf.Max(1, fx.MarkCount));
        SkillFx.Burst(Feet(), 0.6f, 3.4f, SkillFx.A(CopyGlow, 0.8f), 0.4f);
        SkillParticles.Burst(CasterPosition + Vector3.up * 0.3f, CopyGlow, 24, 3.5f, 0.5f, 0.1f);
        CameraShake.Shake(0.06f, 0.12f);

        // ① 印から光の糸が武器へ 1 本ずつのびる。届いた武器は白く光をためる
        const float Grow = 0.14f, Gap = 0.04f;
        List<Thread> threads = new List<Thread>();
        for (int i = 0; i < n; i++)
        {
            WeaponBase w = originals[i];
            if (w == null) continue;
            int m = fx.MarkCount > 0 ? i % fx.MarkCount : 0;
            fx.LightMark(m);
            SummonCircleFx f = fx;
            threads.Add(SpinThread(() => f != null ? f.MarkPos(m) : CasterPosition, w.transform, Grow));
            float chargeFor = Grow + (n - 1 - i) * Gap + 0.28f;
            StartCoroutine(Charge(w.transform, 1.1f, chargeFor));
            yield return new WaitForSeconds(Gap);
        }
        yield return new WaitForSeconds(Grow + 0.28f);

        // ② いっせいに：止め・揺れ・魔法陣が白く弾け、本物から写しがはがれ出る
        DimOff();
        StartCoroutine(HitStop(0.07f));
        CameraShake.Shake(0.16f, 0.25f);
        fx.Flash(1f);
        SkillFx.Burst(Feet(), 0.8f, 5f, SkillFx.A(Color.white, 0.9f), 0.35f, SkillFx.Glow, "Effect", 4);
        SkillFx.Burst(Feet(), 1f, 6f, SkillFx.A(CopyGlow, 0.9f), 0.5f);
        foreach (Thread th in threads) th.done = true;
        List<PhantomWeapon> phantoms = new List<PhantomWeapon>();
        Vector3 center = CasterPosition;
        for (int i = 0; i < n; i++)
        {
            WeaponBase w = originals[i];
            if (w == null) continue;
            Vector3 r = w.transform.position - center;
            SplitFlash(w.transform.position, new Vector3(-r.y, r.x, 0f), 1f);
            WeaponBase p = slots.SpawnPhantom(w, phantomScale, d, CopyColor);
            if (p != null) { PhantomWeapon ph = p.GetComponent<PhantomWeapon>(); if (ph != null) { ph.MakeCopy(CopyGlow); phantoms.Add(ph); } }
        }
        if (currentLevel < 5)
        {
            // 写しが本物へ戻ってから魔法陣が閉じる
            StartCoroutine(Linger(fx, d, d + 0.35f));
            yield break;
        }
        StartCoroutine(Linger(fx, d, d + 0.15f));
        // Lv5 突進：最後の 1 秒で写しが止まって近い敵の方を向き、1 つずつ水色の尾を引いて突っ込む
        yield return new WaitForSeconds(Mathf.Max(0f, d - 1f));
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
        DimOff();
        yield return new WaitForSeconds(0.3f);
        if (circle != null) { circle.Close(0.5f); circle = null; }
    }

    // ━━━ 本物の分身を呼ぶ（敵）。2026-12-12 写し身 ━━━
    //   魔法陣の印から光の糸が王子へ → 王子が白く光をためる → 止め・揺れ、王子の体から写し（すける水色）がはがれ出て、
    //   残像を引いて横へすべって離れる。写しはそのまま水色のまま戦う
    IEnumerator CallClones()
    {
        EnemyController body = caster is EnemySkillCaster ec ? ec.Enemy : null;
        if (body == null) yield break;
        Bounds b = CasterBounds();
        float size = Mathf.Max(1f, Mathf.Max(b.size.x, b.size.y));
        float side = Mathf.Max(1.8f, Mathf.Max(b.size.x, b.size.y) + 0.6f);

        for (int n = 0; n < enemyClonePrefabs.Length; n++)
        {
            int i = MissingClone();
            if (i < 0 || !CasterAlive) yield break;
            // 1体目は画面の真ん中に近い側、2体目はその反対（それ以上は上）。★ 2026-12-11 王子が端にいると分身が画面の外に出ていた
            Camera cam = Camera.main;
            float inward = cam != null && CasterPosition.x > cam.transform.position.x ? -1f : 1f;
            Vector3 off = i == 0 ? new Vector3(side * inward, 0.2f) : i == 1 ? new Vector3(-side * inward, 0.2f) : new Vector3(0f, side);

            // ① 印から光の糸 → 王子が白く光をためる
            SummonCircleFx f = circle;
            int m = f != null && f.MarkCount > 0 ? n % f.MarkCount : 0;
            if (f != null) { f.LightMark(m); f.Flash(0.8f); }
            Thread th = SpinThread(() => f != null ? f.MarkPos(m) : CasterPosition, CasterTransform, 0.18f);
            StartCoroutine(Charge(CasterTransform, size * 1.3f, 0.5f));
            yield return new WaitForSeconds(0.5f);
            th.done = true;
            if (!CasterAlive) yield break;

            // ② 止め・揺れ・はがれ出る
            DimOff();
            StartCoroutine(HitStop(0.08f));
            CameraShake.Shake(0.18f, 0.28f);
            if (f != null) f.Flash(1f);
            Vector3 from = CasterPosition;
            SplitFlash(from + Vector3.up * b.extents.y * 0.3f, Vector3.up, size);
            SkillFx.Burst(Feet(), 1f, 5.5f, SkillFx.A(CopyGlow, 0.9f), 0.5f);

            GameObject obj = Instantiate(enemyClonePrefabs[i], from, Quaternion.identity);
            EnemyController e = obj.GetComponent<EnemyController>();
            if (e != null) { e.isSummoned = true; e.goldDrop = 0; }
            StartCoroutine(PeelOff(obj, from, from + off));
            RallyGlow.Attach(obj.transform, 9999f, SkillFx.A(CopyGlow, 0.4f), 1.3f);
            SummonTether.Bind(obj, body);
            clones[i] = obj;
            yield return new WaitForSeconds(0.35f);
        }
    }

    // 王子の体からはがれ出る：真っ白な写しが本体と重なって現れ、残像を引いて横へすべって離れ、水色に落ち着く。
    //   体は魔物化のシェーダーで濃淡を写しの色に置き換える（色を掛けるだけだと、赤い服が暗い紫になった）。持ち物など他の絵は水色を掛ける
    static readonly Color CopyShade = new Color(0.12f, 0.42f, 0.62f, 1f);
    static readonly Color CopyLight = new Color(0.78f, 0.98f, 1f, 1f);
    IEnumerator PeelOff(GameObject obj, Vector3 from, Vector3 to)
    {
        SpriteRenderer[] rs = obj != null ? obj.GetComponentsInChildren<SpriteRenderer>(true) : new SpriteRenderer[0];
        EnemyVisualController vis = obj != null ? obj.GetComponentInChildren<EnemyVisualController>() : null;
        const float T = 0.4f;
        float lastImg = -1f;
        for (float t = 0f; t < T && obj != null; t += Time.deltaTime)
        {
            float k = t / T;
            obj.transform.position = Vector3.Lerp(from, to, UiFx.OutCubic(k));
            if (vis != null) vis.SetCopyTone(CopyShade, CopyLight, CopyGlow, 1f - k * k);
            Tint(rs, Color.Lerp(Color.white, CopyColor, k * k), 0.9f);
            if (t - lastImg > 0.035f)
            {
                lastImg = t;
                foreach (SpriteRenderer sr in rs) if (sr != null && sr.enabled && sr.sprite != null) SkillFx.Afterimage(sr, 0.5f * (1f - k), 0.25f, CopyGlow);
            }
            yield return null;
        }
        if (vis != null) vis.SetCopyTone(CopyShade, CopyLight, CopyGlow, 0f);
        while (obj != null)
        {
            Tint(rs, CopyColor, 0.9f);
            yield return null;
        }
    }
    // 魔物化のシェーダーの体は白のまま（濃淡で色を出す）、それ以外の絵（持ち物など）は写しの色を掛ける
    static void Tint(SpriteRenderer[] rs, Color c, float alpha)
    {
        foreach (SpriteRenderer sr in rs)
        {
            if (sr == null || !sr.enabled) continue;
            bool toned = sr.sharedMaterial != null && sr.sharedMaterial.HasProperty("_Silhouette");
            Color col = toned ? Color.white : c;
            sr.color = new Color(col.r, col.g, col.b, Mathf.Min(alpha, sr.color.a > 0.01f ? alpha : sr.color.a));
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
