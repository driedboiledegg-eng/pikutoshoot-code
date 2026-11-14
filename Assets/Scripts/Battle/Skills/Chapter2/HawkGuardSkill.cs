using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2章：鷹の呼び声（2026-11-14 作り直し：弱らせる鷹）
//   プレイヤーが使う：護衛の鷹を呼ぶ。鷹はいちばん近い相手（ボスがいればボス）に取り付いて旋回し、
//                     ときどきつつき（小さなダメージ）、取り付いている間その相手は受けるダメージが増える（赤い印）。
//                     相手が倒れたら次の相手へ。2章に無かった「弱らせる」役
//                     （前は「近づく敵の弾を落とす」だったが、近接だけの面では何もしなかった）
//   敵（鷹匠）が使う：鷹（敵）を呼ぶ（変えていない）
//   Lv3：時間+30%　Lv5：鷹が2羽・受けるダメージ +30%
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class HawkGuardSkill : SkillBase
{
    protected override bool StunCancelsWindup => true;   // ★ 2026-11-14 2章 §0：予告の間にすくんだら取りやめ
    public override SkillChannel Channels => SkillChannel.Summon | SkillChannel.Damage | SkillChannel.Status;   // ★ 2026-11-13 紋の経路（2026-11-14 つつく・弱らせる）

    public override void CollectHighlights(System.Collections.Generic.List<Component> into)
    {
        foreach (Component c in PickTargets(Count(currentLevel))) into.Add(c);
    }

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Wind;   // ★ 2026-10-28 ための演出
    public override bool PlayerUsesDuration => true;   // 強化の画面に「持続」を出す
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 0.7f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Beast;
    protected override Color SkillColor => color;

    [Header("=== 鷹の呼び声 ===")]
    [Tooltip("プレイヤー：鷹が飛ぶ時間（秒。レベルの durationMultiplier を掛ける）")]
    public float duration = 10f;
    [Tooltip("プレイヤー：相手を探す距離")]
    public float range = 7f;
    [Tooltip("プレイヤー：つつく間隔（秒）。ダメージはレベルの値（baseDamage ＋ 攻撃×参照率）")]
    public float peckInterval = 0.6f;
    [Tooltip("プレイヤー：取り付いている相手が受けるダメージの倍率（Lv5 は +0.1）")]
    public float markTaken = 1.2f;
    public Sprite hawkSprite;
    [Tooltip("敵が使う時に呼ぶ鷹（敵の Prefab）と、同時にいられる数")]
    public GameObject hawkEnemy;
    public int maxSummoned = 3;
    public Color color = new Color(1f, 0.88f, 0.4f, 0.9f);
    public Color markColor = new Color(1f, 0.3f, 0.25f, 0.9f);

    readonly List<GameObject> summoned = new List<GameObject>();

    float Duration(SkillLevelData lv, int level) => duration * Dur(lv) * (level >= 3 ? 1.3f : 1f) * Engrave.SummonLingerMul;   // ★ 2026-11-13 紋「居残り」
    int Count(int level) => (level >= 5 ? 2 : 1) + (IsEnemyCast ? 0 : Engrave.ExtraSummons);   // ★ 紋「増員」
    float Taken(int level) => markTaken + (level >= 5 ? 0.1f : 0f);

    // ★ 2026-10-28：自動のスキル（プレイヤーが使う時は、相手が近くに来たら自分で呼ぶ）
    public override bool IsAuto => true;
    protected override bool CheckCondition() => IsEnemyCast || NearestOpponent(LeveledRadius(range) * Engrave.AutoNearMul) != null;

    protected override bool AIWantsToCast()
    {
        summoned.RemoveAll(g => g == null);
        return summoned.Count < maxSummoned;
    }

    // ★ 2026-10-28：ためている間、鷹が魔法陣から現れる（放つ時に本物の動きへ入れ替わる）
    SkillCastFx.Emerging emerging;
    protected override SkillCastFx.Charge BeginChargeFx(float duration)
    {
        SkillCastFx.Charge c = base.BeginChargeFx(duration);
        if (!IsEnemyCast && hawkSprite != null)
            emerging = SkillCastFx.Emerge(hawkSprite, CasterPosition + new Vector3(0.7f, -0.2f, 0f), 0.85f, Color.white, duration * 0.9f, false,
                MagicCircleTextures.Style.Rune);
        return c;
    }
    protected override void OnChargeCancelled() { if (emerging != null) emerging.Vanish(); }

    protected override void OnActivate()
    {
        if (emerging != null) { emerging.Vanish(); emerging = null; }
        if (IsEnemyCast)
        {
            if (hawkEnemy == null) return;
            Vector3 p = CasterPosition + new Vector3(Random.Range(-1.5f, 1.5f), 1.5f);
            MagicCircleFx.Spawn(p, 1.4f, color, MagicCircleTextures.Style.Beast, 0.8f, unfold: 0.3f);
            GameObject obj = Instantiate(hawkEnemy, p, Quaternion.identity);
            EnemyController e = obj.GetComponent<EnemyController>();
            if (e != null) { e.isSummoned = true; e.goldDrop = 0; }
            summoned.Add(obj);
            return;
        }
        float damage = LevelData != null ? CalculateDamage(LevelData) : 0f;
        int n = Count(currentLevel);
        for (int i = 0; i < n; i++)
            StartCoroutine(Hunt(Duration(LevelData, currentLevel), i, n, damage, Taken(currentLevel)));
    }

    // 取り付く相手：ボスがいればボス、無ければ近い順。2羽なら別の相手（相手が1体なら同じ相手）
    List<Component> PickTargets(int count)
    {
        List<Component> list = SkillEffects.OpponentsIn(caster, CasterPosition, LeveledRadius(range));
        Vector3 from = CasterPosition;
        list.Sort((a, b) =>
        {
            bool ba = SkillEffects.IsBoss(a), bb = SkillEffects.IsBoss(b);
            if (ba != bb) return ba ? -1 : 1;
            return Vector2.Distance(from, a.transform.position).CompareTo(Vector2.Distance(from, b.transform.position));
        });
        if (list.Count > count) list.RemoveRange(count, list.Count - count);
        return list;
    }
    Component PickTarget(int index, int count)
    {
        List<Component> list = PickTargets(count);
        return list.Count == 0 ? null : list[index % list.Count];
    }
    static bool Gone(Component c) => c == null || (c is EnemyController e && e.IsDeadNow);

    IEnumerator Hunt(float d, int index, int count, float damage, float taken)
    {
        SpriteRenderer sr = new GameObject("GuardHawk").AddComponent<SpriteRenderer>();
        sr.sprite = hawkSprite; RenderLayers.Set(sr, "Effect"); sr.sortingOrder = 55; sr.transform.localScale = Vector3.one * 0.9f;   // ★ 2026-10-29 層を決める
        SpriteRenderer mark = SkillFx.Make("HawkMark", SkillFx.Ring, CasterPosition, 1.1f, markColor, "Effect", 50);
        mark.enabled = false;
        object key = new object();   // この鷹の印（SkillStatus.Keep の鍵）
        Component target = null;
        float end = Time.time + d, next = 0f, retry = 0f, phase = index * Mathf.PI;
        while (Time.time < end && CasterAlive)
        {
            if (Gone(target))
            {
                target = null;
                if (Time.time >= retry) { target = PickTarget(index, count); retry = Time.time + 0.3f; }
            }
            float a = Time.time * 2.6f + phase;
            if (target == null)
            {
                // 相手がいない間は使い手の周りを飛ぶ
                Vector3 c = CasterPosition;
                sr.transform.position = Vector3.Lerp(sr.transform.position, c + new Vector3(Mathf.Cos(a) * 1.3f, Mathf.Sin(a) * 1.0f + 0.4f), 0.2f);
                mark.enabled = false;
            }
            else
            {
                Vector3 tp = target.transform.position;
                Vector3 want = tp + new Vector3(Mathf.Cos(a) * 0.9f, Mathf.Sin(a) * 0.5f + 0.7f);
                sr.transform.position = Vector3.Lerp(sr.transform.position, want, 0.25f);
                sr.flipX = Mathf.Cos(a + 0.3f) < Mathf.Cos(a);
                mark.enabled = true;
                mark.transform.position = tp + Vector3.up * 0.1f;
                mark.color = SkillFx.A(markColor, 0.6f + 0.3f * Mathf.Sin(Time.time * 8f));
                SkillStatus.Of(target).Keep(key, 0.5f, damageTaken: taken);   // 取り付いている間、受けるダメージが増える
                if (Time.time >= next)
                {
                    next = Time.time + peckInterval;
                    SkillFx.Beam(sr.transform.position, tp + Vector3.up * 0.3f, color, 0.12f, 0.1f);
                    SkillParticles.Burst(tp + Vector3.up * 0.3f, color, 5, 1.8f, 0.25f, 0.08f);
                    if (damage > 0f) SkillEffects.Damage(caster, target, damage);
                }
            }
            yield return null;
        }
        SkillParticles.Burst(sr.transform.position, color, 12, 2f, 0.4f, 0.12f);
        Destroy(sr.gameObject);
        Destroy(mark.gameObject);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("護衛", $"鷹{Count(level)}羽が相手に取り付く（ボスがいればボス、無ければ近い相手）"));
        o.Add(("弱らせる", $"取り付いた相手の受けるダメージ {Mul(Taken(level))}"));
        o.Add(("つつく", $"{Sec(peckInterval)}ごと"));
        o.Add(("探す", $"{range * Rng(lv):0.#}以内"));
        o.Add(("時間", Sec(Duration(lv, level))));
    }
}
