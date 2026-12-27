using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// ★ 鴉：黒羽の群れ（2026-10-22。2026-11-14 作り直し）自動で発動
//   型：「弱いけど軽い」。役：敵のスキルの予告（ため）を邪魔して延ばす ＋ 遅くする（受けるダメージ up はやめた：2章の鷹の呼び声と被る）
//   発動：画面の中の敵が予告を始めた時、または敵が 2.8 マス以内（武器の輪のすぐ外）に来た時。画面の外の敵には反応しない
//   狙い：1 羽目＝画面の中で予告中の敵（近い方）、いなければ近い敵。残りは近い敵から 1 羽ずつ（少なければ同じ相手に何羽も）
//   「延ばす」が効くのは 1 羽目が予告中の敵に当たった時だけ（雑魚 1.0〜1.5 秒、ボス格 0.5〜0.75 秒）
//   プレイヤーが使う：魔法で影から作った鴉（紫の文字の輪の魔法陣 → 粒が集まって鴉になる → 頭の上で半周 → 1 羽ずつ紫の尾を引いて急降下）
//   敵（鴉）が使う：翼を広げて鳴く（0.8 秒）→ 画面の外から小さな鴉が集まって頭の上を回る → 1 羽ずつプレイヤーへ。
//     届くと、プレイヤーがため中なら ため +0.5 秒、でなければ武器の攻撃の速さ 0.8 倍・3 秒（SkillStatus の速さ）。
//     対処：予告（約 1.4 秒）の間に鴉本体を倒す・すくませると、小さな鴉は飛んでこない（飛んでいる物も消える）
// ★ 2026-12-14 演出の作り直し（影の溜まりと黒い羽）：
//   自分（自動）：ため 0.3 秒の間に、足元に影の溜まりが広がって文字の輪が描かれ、紫の目がいくつも瞬き、黒い羽が舞い上がる →
//     発動すると溜まりから羽が渦を巻いて飛び出し、頭の上で集まって鴉になる（前の「大きな文字の輪がぱっと出て縮む」はやめた）→ 最後の鴉が飛ぶと溜まりは沈む
//   敵（鴉）：ため 0.8 → 1.2 秒（×1.7 で約 2 秒）。翼を広げ、3 回鳴く（くちばしから黒紫の声の輪・羽が散る）。集まる鴉は今まで通り
public class CrowFlockSkill : AutoSkillBase
{
    public override SkillChannel Channels => SkillChannel.Damage | SkillChannel.Status | SkillChannel.Auto;   // ★ 2026-11-14 紋の経路

    protected override SkillCastFx.Motif CastMotif => IsEnemyCast ? SkillCastFx.Motif.Shade : SkillCastFx.Motif.Quiet;   // ★ 2026-12-14 自分は影の溜まりを自分で描く   // ★ 2026-11-14 影の魔法（柱・光の線なし）

    // ★ 敵が使う時の「ため」とモーション
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Caw;
    protected override float PlayerChargeTime => 0.75f;   // ★ 2026-12-14 0.3 → 0.75（×1.3 で約 1 秒。自動は魔法陣を描く時間を長めに）
    protected override float DefaultEnemyWindup => 1.2f;   // ★ 2026-12-14 0.8 → 1.2（3 回鳴く）   // 2026-11-14 0.6 → 0.8（集まる鴉を含めて予告 約 1.4 秒）
    protected override MagicCircleTextures.Style? CastCircle => IsEnemyCast ? MagicCircleTextures.Style.Rune : (MagicCircleTextures.Style?)null;
    protected override Color SkillColor => new Color(0.55f, 0.35f, 0.8f, 0.9f);

    [Header("=== 黒羽の群れ ===")]
    [Tooltip("この距離に相手が来ると飛び出す（武器の輪のすぐ外）")]
    public float triggerRange = 2.8f;
    [Tooltip("予告中の敵を探す距離（画面の中だけ）")]
    public float watchRange = 9f;
    [Tooltip("小さな鴉の絵（鴉の組み上げた姿）")]
    public Sprite crowSprite;
    public float crowSize = 0.5f;

    [Header("=== 敵（鴉）が使う時 ===")]
    [Tooltip("集まる鴉の数")]
    public int enemyCrows = 3;
    [Tooltip("プレイヤーのためを延ばす秒数")]
    public float enemyChargeDelay = 0.5f;
    [Tooltip("武器の攻撃の速さの倍率と秒数")]
    public float enemyHinderMul = 0.8f;
    public float enemyHinderTime = 3f;

    // ★ 2026-11-14 レベルの値（【仮】。Up() を使わず直接）
    static readonly float[] SlowMul = { 0.5f, 0.5f, 0.5f, 0.45f, 0.45f };
    static readonly float[] SlowDur = { 3f, 3.5f, 3.5f, 4f, 4f };
    static readonly float[] DelayNormal = { 1f, 1f, 1.25f, 1.25f, 1.5f };
    static readonly float[] DelayElite = { 0.5f, 0.5f, 0.6f, 0.6f, 0.75f };
    static int I(int level) => Mathf.Clamp(level, 1, 5) - 1;
    static int Crows(int level) => level >= 3 ? 5 : 3;

    const float FormGap = 0.15f, OrbitTime = 0.35f, LaunchGap = 0.2f;

    // ★ 2026-11-14 敵：予告の間にすくんだら取りやめ（集まった鴉は消える）
    protected override bool StunCancelsWindup => true;
    bool EnemyDown => caster is EnemySkillCaster ec && (ec.Enemy == null || (ec.Enemy.Status != null && ec.Enemy.Status.Stunned));

    SkillCastFx.Charge lastCharge;
    MagicCircleFx circle;
    // ★ 2026-11-14 小さな鴉の姿：このスキルを持つ敵（鴉）の組み上げた絵（翼が羽ばたく）。無ければ 1 枚絵（crowSprite）
    GameObject CrowPrefab => SkillMimicGhost.OwnerPrefab(skillData);
    readonly List<CrowPeck> gathered = new List<CrowPeck>();   // 敵：集まっている鴉

    // ─── 発動の条件：画面の中の敵が予告を始めた／2.8 以内に来た ───
    protected override bool CheckCondition()
    {
        Vector3 pos = CasterPosition;
        float near = AutoNear(triggerRange);   // ★ 2026-11-13 紋「気配」
        foreach (Component c in SkillEffects.OpponentsIn(caster, pos, Mathf.Max(near, watchRange)))
        {
            Vector3 p = SkillEffects.PosOf(c);
            if (!SkillEffects.OnScreen(p)) continue;
            if (Vector2.Distance(pos, p) <= near) return true;
            if (SkillEffects.IsWindingUp(c)) return true;
        }
        return false;
    }

    // ─── ため：プレイヤーは黒い羽が舞い上がる。敵は画面の外から鴉が集まる ───
    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        lastCharge = base.BeginChargeFx(duration);
        if (IsEnemyCast)
        {
            gathered.Clear();
            int n = Mathf.Max(1, enemyCrows);
            for (int i = 0; i < n; i++)
            {
                CrowPeck c = CrowPeck.SpawnGather(caster, CasterTransform, crowSprite, crowSize * 0.9f, BodyOnly ? duration * CawAt[Mathf.Min(i, CawAt.Length - 1)] + 0.15f : Mathf.Max(0.2f, duration * 0.5f), 360f * i / n, CrowPrefab);
                gathered.Add(c);
            }
        }
        else
        {
            StopPool();
            poolRun = StartCoroutine(ShadowPool(duration));
        }
        if (IsEnemyCast) StartCoroutine(EnemyCaw(duration));
        return lastCharge;
    }

    // ─── ★ 2026-12-14 自分：足元の影の溜まり（広がる・文字の輪が描かれる・紫の目が瞬く・羽が舞い上がる）───
    static readonly Color PoolColor = new Color(0.08f, 0.04f, 0.14f, 0.8f);
    static readonly Color EyeColor = new Color(0.85f, 0.55f, 1f, 1f);
    static readonly Color FeatherColor = new Color(0.16f, 0.12f, 0.22f, 0.95f);
    Coroutine poolRun;
    SpriteRenderer pool;
    bool poolSink;
    float poolHold;
    Vector3 PoolPos => CasterPosition + Vector3.down * 0.15f;
    void StopPool()
    {
        if (poolRun != null) StopCoroutine(poolRun);
        poolRun = null;
        if (pool != null) Destroy(pool.gameObject);
        if (circle != null) { circle.Close(); circle = null; }
        poolSink = false;
    }
    IEnumerator ShadowPool(float charge)
    {
        poolSink = false; poolHold = 99f;
        pool = SkillFx.Make("CrowPool", SkillFx.Glow, PoolPos, 0.2f, PoolColor, "Shadow", 1);
        float native = pool.sprite.bounds.size.x;
        circle = MagicCircleFx.Spawn(PoolPos, 1.9f, SkillFx.A(SkillColor, 0.8f), MagicCircleTextures.Style.Rune, 99f, CasterTransform, "Shadow", 2, buildTime: Mathf.Max(0.2f, charge * 0.9f));
        float t = 0f, nextEye = 0f, nextFeather = 0f, sinkT = 0f;
        while (true)
        {
            t += Time.deltaTime;
            if (pool == null) yield break;
            float grow = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / Mathf.Max(0.15f, charge)), 3f);
            float w = 2.0f * grow;
            if (poolSink) { sinkT += Time.deltaTime; w *= 1f - Mathf.Clamp01(sinkT / 0.5f); if (sinkT >= 0.5f) break; }
            pool.transform.position = PoolPos;
            pool.transform.localScale = new Vector3(Mathf.Max(0.01f, w) / native, Mathf.Max(0.01f, w * 0.42f) / native, 1f);
            pool.color = SkillFx.A(PoolColor, 0.8f * (0.85f + 0.15f * Mathf.Sin(t * 9f)));
            if (!poolSink && t >= nextEye)   // 溜まりの中で紫の目が瞬く（これから出る鴉）
            {
                nextEye = t + Random.Range(0.06f, 0.12f);
                Vector2 r = Random.insideUnitCircle; Vector3 e = PoolPos + new Vector3(r.x * w * 0.4f, r.y * w * 0.15f, 0f);
                SkillFx.Burst(e, 0.05f, 0.12f, EyeColor, 0.18f, SkillFx.Glow, "Effect", 3);
                SkillFx.Burst(e + Vector3.right * 0.08f, 0.05f, 0.12f, EyeColor, 0.18f, SkillFx.Glow, "Effect", 3);
            }
            if (!poolSink && t >= nextFeather)   // 黒い羽が舞い上がる
            {
                nextFeather = t + 0.05f;
                SkillParticles.Burst(PoolPos + new Vector3(Random.Range(-0.5f, 0.5f) * w, 0f, 0f), FeatherColor, 1, 0.7f, 0.7f, 0.15f, -0.8f);
            }
            if (!poolSink && t >= poolHold) { poolSink = true; if (circle != null) { circle.Close(); circle = null; } }
            yield return null;
        }
        if (pool != null) Destroy(pool.gameObject);
        pool = null; poolRun = null;
    }

    // ─── ★ 2026-12-14 敵：3 回鳴く（くちばしから黒紫の声の輪・羽が散る）───
    static readonly float[] CawAt = { 0.15f, 0.5f, 0.82f };
    protected override bool BodyOnly => IsEnemyCast && DrawnCaster != null;
    IEnumerator EnemyCaw(float duration)
    {
        float[] at = CawAt;
        float t = 0f; int k = 0;
        while (k < at.Length && t < duration)
        {
            t += Time.deltaTime;
            if (EnemyDown) yield break;
            if (t >= duration * at[k])
            {
                Transform tr = CasterTransform; if (tr == null) yield break;
                Collider2D col = tr.GetComponent<Collider2D>();
                Vector3 head = tr.position + Vector3.up * (col != null ? col.bounds.max.y - tr.position.y : 0.6f);
                float big = 1f + 0.35f * k;
                if (BodyOnly) { WildDots.Burst(WildDots.Kind.Feather, DrawnCaster.PictureCenter, 3 + k, 1.5f + 0.3f * k, 0.9f, 0.3f); CameraShake.Shake(0.015f * (k + 1), 0.06f); k++; continue; }   // 1 回鳴くたびに羽が散り、小さな鴉が 1 羽着く
                SkillFx.Burst(head, 0.2f, 1.4f * big, new Color(0.25f, 0.1f, 0.35f, 0.85f), 0.35f, null, "Effect", 6);
                SkillFx.Burst(head, 0.2f, 0.9f * big, new Color(0.6f, 0.35f, 0.85f, 0.7f), 0.25f, null, "Effect", 6);
                SkillParticles.Burst(head, FeatherColor, 4 + 2 * k, 1.6f, 0.7f, 0.14f, 0.5f);
                CameraShake.Shake(0.015f * (k + 1), 0.06f);
                k++;
            }
            yield return null;
        }
    }

    protected override void OnChargeCancelled()
    {
        StopPool();
        foreach (CrowPeck c in gathered) if (c != null) c.Dissolve();
        gathered.Clear();
    }

    protected override void OnActivate()
    {
        SkillLevelData lv = LevelData;
        float damage = lv != null ? CalculateDamage(lv) : 5f;
        Component target = Body(NearestOpponent());

        if (IsEnemyCast)
        {
            StartCoroutine(ReleaseCrows(target, damage));
            return;
        }

        int level = currentLevel;
        int count = Crows(level);
        List<Component> targets = PickTargets(count);
        if (targets.Count == 0) { OnChargeCancelled(); return; }

        // ★ 2026-12-14 影の溜まりは、最後の鴉が飛ぶまで残って沈む（前の大きな文字の輪はやめた）
        float formEndAll = (count - 1) * FormGap + 0.28f;
        float lastLaunch = formEndAll + OrbitTime + (count - 1) * LaunchGap + 0.2f;
        if (poolRun == null) poolRun = StartCoroutine(ShadowPool(0.15f));
        StartCoroutine(SinkPoolLater(lastLaunch));
        SkillFx.Burst(PoolPos, 0.4f, 2.2f, SkillFx.A(SkillColor, 0.8f), 0.3f, null, "Effect", 4);
        SkillParticles.Burst(PoolPos, FeatherColor, 12, 2.2f, 0.7f, 0.16f, -0.6f);

        float radius = level >= 3 ? 0.6f : 0.45f;
        float formEnd = formEndAll;
        for (int i = 0; i < count; i++)
        {
            CrowPeck crow = CrowPeck.Spawn(caster, CasterTransform, crowSprite, crowSize,
                formAt: i * FormGap, launchAt: formEnd + OrbitTime + i * LaunchGap, orbitRadius: radius, startAngle: 360f * i / count, prefab: CrowPrefab);
            crow.formFrom = PoolPos;
            crow.Assign(targets[i % targets.Count], damage, SlowMul[I(level)], SlowDur[I(level)],
                DelayNormal[I(level)], DelayElite[I(level)], first: i == 0);
        }
    }

    // 1 羽目：画面の中で予告中の敵（近い方）。いなければ近い敵。残りは近い敵から
    List<Component> PickTargets(int count)
    {
        Vector3 from = CasterPosition;
        List<Component> all = SkillEffects.OpponentsIn(caster, from, watchRange);
        all.RemoveAll(c => !SkillEffects.OnScreen(SkillEffects.PosOf(c), 0.1f));
        all.Sort((a, b) => Vector2.Distance(from, SkillEffects.PosOf(a)).CompareTo(Vector2.Distance(from, SkillEffects.PosOf(b))));
        List<Component> picked = new List<Component>();
        Component winding = null;
        foreach (Component c in all) if (SkillEffects.IsWindingUp(c)) { winding = c; break; }
        if (winding != null) { picked.Add(winding); all.Remove(winding); }
        foreach (Component c in all) { if (picked.Count >= count) break; picked.Add(c); }
        return picked;
    }

    static Component Body(Transform t)
    {
        if (t == null) return null;
        Component c = t.GetComponent<PlayerController>();
        return c != null ? c : t.GetComponent<EnemyController>();
    }

    IEnumerator SinkPoolLater(float after)
    {
        yield return new WaitForSeconds(after);
        poolSink = true;
        if (circle != null) { circle.Close(); circle = null; }
    }

    // 敵：集まった鴉を 1 羽ずつ放つ（集まっていなければその場で作る）
    IEnumerator ReleaseCrows(Component target, float damage)
    {
        if (gathered.Count == 0 && CasterTransform != null)
            for (int i = 0; i < Mathf.Max(1, enemyCrows); i++)
                gathered.Add(CrowPeck.SpawnGather(caster, CasterTransform, crowSprite, crowSize * 0.9f, 0.2f, 360f * i / enemyCrows, CrowPrefab));
        List<CrowPeck> crows = new List<CrowPeck>(gathered);
        gathered.Clear();
        bool wild = BodyOnly;
        if (wild)   // 翼を打ち下ろすのが合図。放った後は、低い所で休む
        {
            WildDots.Burst(WildDots.Kind.Feather, DrawnCaster.PictureCenter, 9, 2.6f, 0.9f, 0.3f);
            EnemyController me = ((EnemySkillCaster)caster).Enemy; me.PauseMovement(CrowFigure.RestTime);
            if (me.TryGetComponent(out EnemyNaturalAttack bite)) bite.Rest(CrowFigure.RestTime);
        }
        foreach (CrowPeck c in crows)
        {
            // 放っている途中で鴉本体が倒れた・すくんだ：残りも飛んでいる物も消える
            if (EnemyDown) { foreach (CrowPeck x in crows) if (x != null) x.Dissolve(); yield break; }
            if (c != null)
            {
                Component tc = Body(NearestOpponent()) ?? target;
                c.Release(tc, damage, enemyHinderMul, enemyHinderTime, enemyChargeDelay);
            }
            yield return new WaitForSeconds(LaunchGap);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        int i = I(level);
        o.Add(("鴉", $"{Crows(level)}羽"));
        o.Add(("出る時", $"敵が予告を始めた時／{triggerRange:0.#}以内に来た時（画面の中）"));
        o.Add(("遅くする", $"{Mul(SlowMul[i])}・{Sec(SlowDur[i])}"));
        o.Add(("予告を延ばす", $"{Sec(DelayNormal[i])}（ボス格 {Sec(DelayElite[i])}）"));
    }
}
