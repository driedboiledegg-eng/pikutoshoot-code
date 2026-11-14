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
public class CrowFlockSkill : AutoSkillBase
{
    public override SkillChannel Channels => SkillChannel.Damage | SkillChannel.Status | SkillChannel.Auto;   // ★ 2026-11-14 紋の経路

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Shade;   // ★ 2026-11-14 影の魔法（柱・光の線なし）

    // ★ 敵が使う時の「ため」とモーション
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Spread;
    protected override float DefaultEnemyWindup => 0.8f;   // 2026-11-14 0.6 → 0.8（集まる鴉を含めて予告 約 1.4 秒）
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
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
                CrowPeck c = CrowPeck.SpawnGather(caster, CasterTransform, crowSprite, crowSize * 0.9f, Mathf.Max(0.2f, duration * 0.5f), 360f * i / n, CrowPrefab);
                gathered.Add(c);
            }
        }
        else
        {
            for (int i = 0; i < 3; i++)
                SkillParticles.Burst(CasterPosition + (Vector3)(Random.insideUnitCircle * 0.5f), new Color(0.16f, 0.12f, 0.22f, 0.95f), 1, 0.6f, 0.7f, 0.16f, -0.6f);
        }
        return lastCharge;
    }
    protected override void OnChargeCancelled()
    {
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

        // ★ 2026-11-14 発動した瞬間に大きな文字の輪の魔法陣（大きく現れて縮む）。最後の鴉が離れたら閉じる
        float lastLaunch = (count - 1) * FormGap + OrbitTime + (count - 1) * LaunchGap + 0.2f;
        circle = MagicCircleFx.Spawn(CasterPosition, 2.4f, SkillFx.A(SkillColor, 0.9f), MagicCircleTextures.Style.Rune, lastLaunch + 0.8f, CasterTransform, unfold: 0.3f, shrinkFrom: 2.2f);
        StartCoroutine(CloseCircle(lastLaunch));

        float radius = level >= 3 ? 0.6f : 0.45f;
        float formEnd = (count - 1) * FormGap + 0.15f;
        for (int i = 0; i < count; i++)
        {
            CrowPeck crow = CrowPeck.Spawn(caster, CasterTransform, crowSprite, crowSize,
                formAt: i * FormGap, launchAt: formEnd + OrbitTime + i * LaunchGap, orbitRadius: radius, startAngle: 360f * i / count, prefab: CrowPrefab);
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

    IEnumerator CloseCircle(float after)
    {
        yield return new WaitForSeconds(after);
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
