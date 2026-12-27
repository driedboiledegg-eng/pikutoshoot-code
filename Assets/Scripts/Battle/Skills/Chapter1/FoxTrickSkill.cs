using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 狐：化かし（2026-10-22。2026-11-14 作り直し：docs/CHAPTER1_SKILL_REDESIGN.md §4-1。2026-11-18：発動 → 自動）型B「弱いけど軽い」
//   プレイヤー（自動）：近く（1.6）に敵が 3 体以上いると自分で出る。分身は敵がいちばん少ない向きへ出す（狙いの帯は無い）
//   使い手の分身（おとり）を武器の輪のすぐ外（1.6）に出す。分身は敵を引き寄せ（3.5）、攻撃を何回か耐え、消える時に周りの敵をすくませる（ボスは半分）
//   Lv：分身 2/2/3/3/3、耐える 3/4/4/5/5、残る 5/5.5/5.5/6/6 秒、すくみ 0.6/0.6/0.8/0.8/1.0 秒。MP 14〜8・CT 14〜10（CT は分身が消えてから数える）
//   プレイヤーの演出：青白い文字の輪（縁に狐火）→ 分身の数だけ狐火が灯って結晶の周りを回る → 葉が 1 枚落ちて白い煙 → 狐火が 1 つずつ扇の先（敵の少ない向き）へ弧を描いて飛び、分身が体から横へすべり出てその場所へ（2026-11-14 急に現れないように）→ 着いた所で煙
//   ★ 2026-12-08 ほとんど出なかった：寄る範囲 1.6 → 2.6（武器の輪 1.5 の中まで敵が来ることが少ない）、3 秒の間に最大 HP の 12% 以上減った時も出る。
//     分身は「敵の少ない向き」（＝後ろで役に立たなかった）をやめ、「敵の多い向き」（前）へ出して、寄って来る敵を武器の輪のすぐ外で引き止める
//   ★ 2026-12-14 演出の作り直し（狐火で葉の魔法陣を描き、「ドロン」をはっきり）：
//     自分（自動）：足元に葉の魔法陣が描かれていく。縁の狐火 4 つが、描くペン先について回る（描き終わりで一周）→ 分身の数の狐火が灯る
//       → 葉が 1 枚、魔法陣の真ん中へ落ちる → ドロン（もこもこの白い煙の玉が輪に膨らんで散る・葉が舞い上がる・輪）→ 狐火が分身の場所へ飛び、そこでもドロンして分身が現れる（すべり出さない）
//     敵（狐）：ため 0.6→1.0 秒（×1.7 で約 1.7 秒）。足元に葉の魔法陣が描かれ、落ち葉が渦を巻く → 宙返り → 写しの場所それぞれでドロン
//   敵（狐）：魔法陣なし。身を低くして落ち葉が渦を巻く（0.6 秒）→ 宙返りして落ち葉と土煙（0.4 秒）→ 写しが飛び出す。写しはどの武器でも 1 撃で消える。本物が倒れる・すくむと写しも全部消える
public class FoxTrickSkill : AutoSkillBase
{
    public override SkillChannel Channels => SkillChannel.Cast | SkillChannel.Summon | SkillChannel.Status | SkillChannel.Duration | SkillChannel.Auto;
    protected override bool StunCancelsWindup => true;
    protected override bool EnemyUsesCircle => false;

    public override void CollectHighlights(List<Component> into) { }   // おとりを置くだけ

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Quiet;   // 狐火は自分で描く（柱・光の線なし）
    protected override float PlayerChargeTime => 0.75f;   // ★ 2026-12-14 0.6 → 0.75（×1.3 で約 1 秒。自動は魔法陣を描く時間を長めに）
    public override bool PlayerUsesDuration => false;   // 表の値をそのまま使う（倍率は使わない）

    // ★ 敵が使う時の「ため」とモーション
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Trick;
    protected override float DefaultEnemyWindup => 1.0f;   // ★ 2026-12-14 0.6 → 1.0（開発者「敵のためはもっと長く」）
    protected override MagicCircleTextures.Style? CastCircle => null;   // ★ 2026-12-14 葉の魔法陣は自分で描く（狐火がペン）
    protected override Color SkillColor => foxFire;

    [Header("=== 化かし ===")]
    [Tooltip("プレイヤー：この半径の中に、この数以上の敵がいると自分で出る")]
    public float autoRange = 2.6f;   // 2026-12-08 1.6 → 2.6
    public int autoEnemies = 3;
    [Tooltip("プレイヤー：この秒数の間に、最大 HP のこの割合以上減ると自分で出る")]
    public float hurtWindow = 3f;
    public float hurtRatio = 0.12f;
    [Tooltip("分身を出す距離（プレイヤー。武器の輪のすぐ外）")]
    public float playerSpawnDistance = 1.6f;
    [Tooltip("分身を出す距離（敵）")]
    public float enemySpawnDistance = 1.2f;
    [Tooltip("プレイヤーの分身が敵を引き寄せる半径")]
    public float attractRadius = 3.5f;
    [Tooltip("分身が消える時にすくませる半径")]
    public float stunRadius = 1.6f;
    [Tooltip("扇形に並べる時の、分身と分身の角度（度）")]
    public float fanStep = 45f;
    [Tooltip("狐火の色（青白い炎）")]
    public Color foxFire = new Color(0.6f, 0.88f, 1f, 0.95f);
    [Tooltip("葉の色")]
    public Color leafColor = new Color(0.55f, 0.8f, 0.35f, 1f);
    // 以前の値（Prefab に残っていても使わない）
    [HideInInspector] public int decoyCount = 2;
    [HideInInspector] public float lifetime = 5f;

    // ★ レベルの表（Up() を使わず直接）
    static readonly int[] Decoys = { 2, 2, 3, 3, 3 };
    static readonly int[] Endure = { 3, 4, 4, 5, 5 };
    static readonly float[] Life = { 5f, 5.5f, 5.5f, 6f, 6f };
    static readonly float[] StunSec = { 0.6f, 0.6f, 0.8f, 0.8f, 1.0f };
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;
    int PlayerDecoyCount => Decoys[I(currentLevel)] + (IsEnemyCast ? 0 : Engrave.ExtraSummons);   // 紋「増員」

    float[] FanOffsets(int count)
    {
        float[] a = new float[count];
        for (int i = 0; i < count; i++) a[i] = (i - (count - 1) * 0.5f) * fanStep;
        return a;
    }

    // ★ 2026-11-18 自動：近くに敵が 3 体以上・分身が残っていない・MP が足りる（敵は EnemySkillController が決める）
    //   ★ 2026-12-08 続けてダメージを受けた時（hurtWindow 秒で最大 HP の hurtRatio 以上）も出る
    protected override bool CheckCondition()
    {
        if (IsEnemyCast) return true;
        if (EffectLeft > 0f || !PlayerHasMP) return false;
        if (RecentHurt() >= hurtRatio) return true;
        return SkillEffects.OpponentsIn(caster, CasterPosition, AutoNear(autoRange)).Count >= autoEnemies;
    }

    // ─── ★ 2026-12-08 受けたダメージを数える（HP の割合が減った分を時刻つきで覚え、hurtWindow 秒より前は捨てる）───
    readonly Queue<(float time, float lost)> hurts = new Queue<(float time, float lost)>();
    float lastHpRatio = -1f;
    protected override void Update()
    {
        TrackHurt();
        base.Update();
    }
    void TrackHurt()
    {
        if (IsEnemyCast || !(caster is PlayerSkillCaster pc) || pc.Player == null) { lastHpRatio = -1f; return; }
        float r = pc.Player.HPRatio;
        if (lastHpRatio >= 0f && r < lastHpRatio - 0.0001f) hurts.Enqueue((Time.time, lastHpRatio - r));
        lastHpRatio = r;
        while (hurts.Count > 0 && Time.time - hurts.Peek().time > hurtWindow) hurts.Dequeue();
    }
    float RecentHurt()
    {
        float sum = 0f;
        foreach (var h in hurts) sum += h.lost;
        return sum;
    }

    // ★ 2026-12-08 敵がいちばん多い向き（前）。12 方向を比べ、分身を出す所の近くに敵が多いほど良い（画面の外は選ばない）。敵がいなければ上
    Vector2 CrowdedDirection()
    {
        Vector3 pos = CasterPosition;
        List<Component> foes = SkillEffects.OpponentsIn(caster, pos, 6f);
        Vector2 best = Vector2.up;
        float bestScore = 0.0001f;
        for (int i = 0; i < 12; i++)
        {
            float a = (90f + i * 30f) * Mathf.Deg2Rad;
            Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            Vector3 at = pos + (Vector3)(d * playerSpawnDistance);
            if (!SkillEffects.OnScreen(at, -0.04f)) continue;
            float score = 0f;
            foreach (Component f in foes)
                if (f != null) score += 1f / (0.4f + Vector2.Distance(at, f.transform.position));
            if (score > bestScore + 0.001f) { bestScore = score; best = d; }
        }
        return best;
    }

    // ─── ため：プレイヤーは狐火が 1 つずつ灯って結晶の周りを回る。敵は足元で落ち葉が渦を巻く ───
    readonly List<SpriteRenderer> fires = new List<SpriteRenderer>();
    Coroutine chargeFx;
    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        SkillCastFx.Charge c = base.BeginChargeFx(duration);
        ClearFires();
        // ★ 2026-12-14 足元に葉の魔法陣が描かれていく（ためのほとんどをかけて）
        if (leafCircle != null) leafCircle.Close();
        leafCircle = null;
        if (!BodyOnly) leafCircle = MagicCircleFx.Spawn(CasterPosition, IsEnemyCast ? 1.8f : 2.0f, SkillFx.A(IsEnemyCast ? LeafBrown(0) : foxFire, 0.85f), MagicCircleTextures.Style.Leaf, duration + 1.2f, CasterTransform, buildTime: duration * 0.85f);
        chargeFx = StartCoroutine(IsEnemyCast ? EnemyLeaves(duration) : PlayerFires(duration));
        return c;
    }
    MagicCircleFx leafCircle;
    protected override void OnChargeCancelled()
    {
        if (chargeFx != null) StopCoroutine(chargeFx);
        if (IsEnemyCast) WildDots.Clear(CasterTransform);
        ClearFires();
        if (leafCircle != null) { leafCircle.Close(); leafCircle = null; }
    }
    void ClearFires() { foreach (SpriteRenderer f in fires) if (f != null) Destroy(f.gameObject); fires.Clear(); }

    IEnumerator PlayerFires(float duration)
    {
        int n = PlayerDecoyCount;
        float lightFrom = duration * 0.4f, lightGap = (duration * 0.55f) / Mathf.Max(1, n);
        float t = 0f;
        // 魔法陣の縁の狐火（4 つ）
        for (int i = 0; i < 4; i++) fires.Add(SkillFx.Make("RimFire", SkillFx.Glow, CasterPosition, 0.18f, SkillFx.A(foxFire, 0f), "Effect", 7));
        while (t < duration + 0.5f)
        {
            t += Time.deltaTime;
            Vector3 p = CasterPosition;
            for (int i = 0; i < 4 && i < fires.Count; i++)
            {
                // ★ 2026-12-14 葉の魔法陣を描くペン先について回る（下から左右へ芽吹く描き方に合わせ、2 つずつ左右へ）
                float draw = Mathf.Clamp01(t / (duration * 0.85f));
                float side = i % 2 == 0 ? 1f : -1f;
                float a = (-90f + side * (draw * 180f) * (i < 2 ? 1f : 0.55f)) * Mathf.Deg2Rad;
                fires[i].transform.position = p + new Vector3(Mathf.Cos(a) * 0.95f, Mathf.Sin(a) * 0.95f, 0f);
                if (Random.value < 0.4f && draw < 1f) SkillParticles.Burst(fires[i].transform.position, foxFire, 1, 0.4f, 0.25f, 0.05f);
                fires[i].color = SkillFx.A(foxFire, 0.7f * Mathf.Clamp01(t / 0.25f) * (0.8f + 0.2f * Mathf.Sin(t * 20f + i)));
                SkillFx.SetDiameter(fires[i], 0.16f + 0.05f * Mathf.Sin(t * 15f + i * 2f));
            }
            // 分身の数だけ、結晶の周りを回る狐火が 1 つずつ灯る
            int lit = Mathf.Clamp(Mathf.FloorToInt((t - lightFrom) / lightGap) + 1, 0, n);
            while (fires.Count - 4 < lit)
            {
                SpriteRenderer f = SkillFx.Make("FoxFire", SkillFx.Glow, p + Vector3.up * 0.4f, 0.3f, foxFire, "Effect", 13);
                fires.Add(f);
                SkillParticles.Burst(f.transform.position, foxFire, 6, 1.2f, 0.3f, 0.07f);
            }
            for (int i = 4; i < fires.Count; i++)
            {
                int k = i - 4;
                float a = (k * 360f / Mathf.Max(1, n) + t * 240f) * Mathf.Deg2Rad;
                fires[i].transform.position = p + new Vector3(Mathf.Cos(a) * 0.55f, 0.45f + Mathf.Sin(a) * 0.22f, 0f);
                SkillFx.SetDiameter(fires[i], 0.26f + 0.06f * Mathf.Sin(t * 18f + k * 2f));
                fires[i].color = SkillFx.A(Color.Lerp(foxFire, Color.white, 0.3f + 0.3f * Mathf.Sin(t * 12f + k)), 0.95f);
            }
            yield return null;
        }
    }

    protected override bool BodyOnly => IsEnemyCast && DrawnCaster != null;
    // ★ 2026-12-26 コードで描く狐：しっぽが巻き上げた落ち葉が渦になって、体を隠していく
    const int SwirlLeaves = 74;
    IEnumerator LeafSwirl(float duration)
    {
        float t = 0f; int made = 0;
        while (made < SwirlLeaves)
        {
            t += Time.deltaTime; int want = Mathf.FloorToInt(SwirlLeaves * Mathf.Pow(Mathf.Clamp01(t / (duration * 0.95f)), 1.3f));
            for (; made < want; made++) WildDots.Swirl(CasterTransform, made, SwirlLeaves, duration + 1f - t);
            yield return null;
        }
    }
    IEnumerator EnemyLeaves(float duration)
    {
        if (BodyOnly) { yield return LeafSwirl(duration); yield break; }
        Vector3 p = CasterPosition;
        for (int i = 0; i < 6; i++) fires.Add(SkillFx.Make("Leaf", SkillFx.Glow, p, 0.12f, SkillFx.A(LeafBrown(i), 0f), "Effect", 6));
        float t = 0f;
        while (t < duration + 0.2f)
        {
            t += Time.deltaTime;
            p = CasterPosition;
            for (int i = 0; i < fires.Count; i++)
            {
                float a = (i * 60f + t * 400f) * Mathf.Deg2Rad;
                float r = 0.25f + 0.35f * Mathf.Clamp01(t / duration);
                fires[i].transform.position = p + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.45f - 0.15f + 0.25f * Mathf.Clamp01(t / duration), 0f);
                fires[i].transform.localRotation = Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + 90f);
                float native = fires[i].sprite.bounds.size.x;
                fires[i].transform.localScale = new Vector3(0.16f / native, 0.08f / native, 1f);
                fires[i].color = SkillFx.A(LeafBrown(i), 0.9f * Mathf.Clamp01(t / 0.2f));
            }
            yield return null;
        }
    }
    static Color LeafBrown(int i) => i % 2 == 0 ? new Color(0.75f, 0.5f, 0.2f, 1f) : new Color(0.85f, 0.65f, 0.25f, 1f);

    protected override void OnActivate()
    {
        int level = currentLevel;
        float life = Life[I(level)] * Engrave.SummonLingerMul;   // 紋「居残り」
        int endure = Endure[I(level)];
        float stun = StunSec[I(level)];
        if (IsEnemyCast)
        {
            if (chargeFx != null) StopCoroutine(chargeFx);
            StartCoroutine(EnemyFlip(life, endure));
            return;
        }
        HoldCooldown(life + 1.0f);   // ★ 分身が消えてから CT（§1-8）
        if (chargeFx != null) StopCoroutine(chargeFx);
        StartCoroutine(PlayerRelease(life, endure, stun));
    }

    // 葉が 1 枚落ちて煙 → 狐火が 1 つずつ扇の先へ → 着いた所で煙 → 分身
    IEnumerator PlayerRelease(float life, int endure, float stun)
    {
        Vector3 pos = CasterPosition;
        int count = PlayerDecoyCount;
        Vector2 d = CrowdedDirection();   // ★ 2026-12-08 敵の多い向き（前）へ
        hurts.Clear();
        // 葉っぱ：結晶の上 1.2 からひらりと落ちて、触れた瞬間に白い煙
        SpriteRenderer leaf = SkillFx.Make("Leaf", SkillFx.Glow, pos + Vector3.up * 1.3f, 0.2f, leafColor, "Effect", 13);
        for (float t = 0f; t < 0.3f; t += Time.deltaTime)
        {
            float k = t / 0.3f;
            leaf.transform.position = CasterPosition + new Vector3(Mathf.Sin(k * Mathf.PI * 2f) * 0.12f, Mathf.Lerp(1.3f, 0.55f, k), 0f);
            leaf.transform.localRotation = Quaternion.Euler(0f, 0f, 30f + Mathf.Sin(k * 9f) * 35f);
            float native = leaf.sprite.bounds.size.x;
            leaf.transform.localScale = new Vector3(0.22f / native, 0.11f / native, 1f);
            yield return null;
        }
        Destroy(leaf.gameObject);
        Doron(CasterPosition + Vector3.up * 0.3f, 1.5f, foxFire);
        if (leafCircle != null) { leafCircle.Flash(); leafCircle.Close(); leafCircle = null; }
        // 狐火が 1 つずつ（0.1 秒おき）扇の先へ弧を描いて飛ぶ
        float[] offs = FanOffsets(count);
        List<SpriteRenderer> flying = new List<SpriteRenderer>();
        for (int i = 4; i < fires.Count; i++) flying.Add(fires[i]);
        fires.RemoveRange(4, fires.Count - 4);
        while (flying.Count < count) flying.Add(SkillFx.Make("FoxFire", SkillFx.Glow, CasterPosition + Vector3.up * 0.4f, 0.3f, foxFire, "Effect", 13));
        for (int i = 0; i < count; i++)
        {
            Vector3 to = pos + (Vector3)(SkillAimPreview.Rotate(d, offs[i]) * playerSpawnDistance);
            StartCoroutine(FlyFire(flying[i], to, life, endure, stun));
            // 分身は本体からすべり出て、狐火が着く所へ（0.35 秒）
            StartCoroutine(PopDecoy(to, 0.3f, life, endure, stun));   // 狐火が着いた所でドロンして現れる
            yield return new WaitForSeconds(0.1f);
        }
        ClearFires();
    }

    IEnumerator FlyFire(SpriteRenderer fire, Vector3 to, float life, int endure, float stun)
    {
        Vector3 from = fire.transform.position;
        Vector3 ctrl = (from + to) * 0.5f + Vector3.up * 0.7f;
        const float T = 0.3f;
        for (float t = 0f; t < T; t += Time.deltaTime)
        {
            float k = t / T;
            Vector3 p = (1f - k) * (1f - k) * from + 2f * (1f - k) * k * ctrl + k * k * to;
            fire.transform.position = p;
            if (Random.value < 0.6f) SkillFx.Afterimage(fire, 0.35f, 0.15f);
            yield return null;
        }
        Destroy(fire.gameObject);
    }

    IEnumerator PopDecoy(Vector3 to, float after, float life, int endure, float stun)
    {
        yield return new WaitForSeconds(after);
        Doron(to + Vector3.up * 0.25f, 1.2f, foxFire);
        SkillDecoy.Spawn(caster, to, life, attractRadius, 0f, endure, stun, stunRadius, foxFire, leafColor, from: to);
    }

    // ★ 2026-12-14 ドロン：もこもこの白い煙の玉が輪に膨らんで散り、葉が 2 枚舞い上がる。白い閃き・輪・小さな揺れ
    void Doron(Vector3 pos, float size, Color tint)
    {
        StartCoroutine(DoronRun(pos, size, tint));
    }
    IEnumerator DoronRun(Vector3 pos, float size, Color tint)
    {
        SkillFx.Burst(pos, 0.2f, size * 0.9f, SkillFx.A(Color.white, 0.95f), 0.12f, SkillFx.Glow, "Effect", 14);
        SkillFx.Burst(pos, 0.3f, size * 1.6f, SkillFx.A(tint, 0.8f), 0.35f, null, "Effect", 12);
        SkillParticles.Burst(pos, new Color(0.95f, 0.95f, 1f, 0.8f), 12, 2f * size, 0.5f, 0.12f, -0.3f);
        CameraShake.Shake(0.03f, 0.08f);
        const int N = 8;
        SpriteRenderer[] puffs = new SpriteRenderer[N];
        Vector3[] dir = new Vector3[N];
        float[] sz = new float[N];
        for (int i = 0; i < N; i++)
        {
            float a = (i * 360f / N + Random.Range(-15f, 15f)) * Mathf.Deg2Rad;
            dir[i] = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.7f, 0f);
            sz[i] = size * Random.Range(0.6f, 0.8f);
            puffs[i] = SkillFx.Make("DoronPuff", SkillFx.Glow, pos, sz[i] * 0.3f, new Color(1f, 1f, 1f, 0.95f), "Effect", 13);
            Destroy(puffs[i].gameObject, 0.7f);
        }
        SpriteRenderer core = SkillFx.Make("DoronCore", SkillFx.Glow, pos, size * 0.5f, new Color(1f, 1f, 1f, 1f), "Effect", 14);
        Destroy(core.gameObject, 0.7f);
        // 葉が 2 枚、くるくる舞い上がる
        SpriteRenderer[] leaves = new SpriteRenderer[2];
        for (int i = 0; i < 2; i++) { leaves[i] = SkillFx.Make("DoronLeaf", SkillFx.Glow, pos, 0.2f, leafColor, "Effect", 15); Destroy(leaves[i].gameObject, 0.7f); }
        const float T = 0.6f;
        for (float t = 0f; t < T; t += Time.deltaTime)
        {
            float k = t / T;
            float grow = 1f - (1f - Mathf.Min(1f, k * 2.5f)) * (1f - Mathf.Min(1f, k * 2.5f));   // ぽんと膨らむ
            for (int i = 0; i < N; i++)
            {
                if (puffs[i] == null) continue;
                puffs[i].transform.position = pos + dir[i] * size * 0.38f * grow + Vector3.up * 0.25f * k;
                SkillFx.SetDiameter(puffs[i], sz[i] * (0.3f + 0.9f * grow));
                puffs[i].color = new Color(1f, 1f, 1f, 1f - k * k * k);
            }
            if (core != null) { SkillFx.SetDiameter(core, size * (0.5f + 0.5f * grow)); core.color = new Color(1f, 1f, 1f, 0.9f * (1f - k)); }
            for (int i = 0; i < 2; i++)
            {
                if (leaves[i] == null) continue;
                float side = i == 0 ? -1f : 1f;
                leaves[i].transform.position = pos + new Vector3(side * 0.35f * k + Mathf.Sin(k * 12f) * 0.06f, 0.9f * k, 0f);
                leaves[i].transform.localRotation = Quaternion.Euler(0f, 0f, t * 720f * side);
                float native = leaves[i].sprite.bounds.size.x;
                leaves[i].transform.localScale = new Vector3(0.22f / native, 0.11f / native, 1f);
                leaves[i].color = SkillFx.A(leafColor, 1f - k * k);
            }
            yield return null;
        }
        foreach (SpriteRenderer r in puffs) if (r != null) Destroy(r.gameObject);
        if (core != null) Destroy(core.gameObject);
        foreach (SpriteRenderer r in leaves) if (r != null) Destroy(r.gameObject);
    }

    // ─── 敵（狐）：宙返りして落ち葉と土煙が広がり、写しが飛び出す ───
    IEnumerator EnemyFlip(float life, int endure)
    {
        EnemyController enemy = caster is EnemySkillCaster ec ? ec.Enemy : null;
        if (enemy == null) yield break;
        bool wild = BodyOnly;
        enemy.PauseMovement(wild ? 0.4f + SkillDecoy.EmergeTime + SkillDecoy.TiltTime : 0.5f);   // 弾けた後、写しと一緒に首をかしげてから駆ける
        Transform body = enemy.transform;
        bool drawn = CodeFigureView.For(enemy) != null;   // ★ 2026-12-26 コードで描く狐は、描く側で跳んで回る（HP バーまで回ってしまうため、体は動かさない）
        for (float t = 0f; t < 0.4f && enemy != null; t += Time.deltaTime)
        {
            float k = t / 0.4f;
            if (!drawn) body.rotation = Quaternion.Euler(0f, 0f, 360f * k);
            if (!drawn) body.position += Vector3.up * (Mathf.Cos(k * Mathf.PI) * 2.2f * Time.deltaTime);   // 少し浮いて降りる
            // 落ち葉が広がる
            if (fires.Count > 0)
                for (int i = 0; i < fires.Count; i++)
                {
                    if (fires[i] == null) continue;
                    float a = (i * 60f + t * 300f) * Mathf.Deg2Rad;
                    float r = 0.6f + 1.4f * k;
                    fires[i].transform.position = body.position + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.5f, 0f);
                    fires[i].color = SkillFx.A(fires[i].color, 0.9f * (1f - k));
                }
            yield return null;
        }
        if (enemy == null) { ClearFires(); yield break; }
        body.rotation = Quaternion.identity;
        ClearFires();
        if (leafCircle != null) { leafCircle.Flash(); leafCircle.Close(); leafCircle = null; }
        Vector3 pos = body.position;
        if (wild) { WildDots.Clear(body); WildDots.Burst(WildDots.Kind.Leaf, pos + Vector3.up * 0.1f, 22, 3.4f, 0.8f, 0.3f); }
        else { SkillParticles.Burst(pos, new Color(0.7f, 0.6f, 0.45f, 0.8f), 18, 3f, 0.5f, 0.2f, -0.2f); SkillFx.Burst(pos, 0.4f, 2.4f, new Color(0.85f, 0.7f, 0.4f, 0.5f), 0.4f); }
        int count = Decoys[I(currentLevel)];
        float start = Random.Range(0f, 360f);
        for (int i = 0; i < count; i++)
        {
            float a = (start + 360f / count * i) * Mathf.Deg2Rad;
            Vector3 p = pos + new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * enemySpawnDistance;
            if (!wild) Doron(p + Vector3.up * 0.25f, 1.1f, LeafBrown(0));   // ★ 2026-12-14 写しの場所でドロン
            SkillDecoy.Spawn(caster, p, life, attractRadius, enemy.moveSpeed, 1, 0f, 0f, foxFire, leafColor, from: wild ? pos : p);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        o.Add(("出る時", $"半径{autoRange:0.#}に敵が{autoEnemies}体以上"));
        o.Add(("または", $"{hurtWindow:0.#}秒で最大HPの{hurtRatio * 100f:0}%を受けた"));
        o.Add(("分身", $"{Decoys[i]}体（敵の多い向き・{playerSpawnDistance:0.#}先）"));
        o.Add(("耐える", $"{Endure[i]}回"));
        o.Add(("残る", Sec(Life[i])));
        o.Add(("引き寄せ", $"半径{attractRadius:0.#}"));
        o.Add(("消える時", $"周りがすくむ {Sec(StunSec[i])}（ボス半分）"));
    }
}
