using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2章：鷹の呼び声（2026-10-28 作り直し）
//   プレイヤーが使う：護衛の鷹を呼ぶ。しばらく周りを飛び、近づく敵の弾を落とす（攻撃はしない。守りの仲間）
//   敵（鷹匠）が使う：鷹（敵）を呼ぶ
//   Lv3：時間+30%　Lv5：鷹が2羽
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class HawkGuardSkill : SkillBase
{
    public override SkillChannel Channels => SkillChannel.Summon;   // ★ 2026-11-13 紋の経路

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Wind;   // ★ 2026-10-28 ための演出
    public override bool PlayerUsesDuration => true;   // 強化の画面に「持続」を出す
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 0.7f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Beast;
    protected override Color SkillColor => color;

    [Header("=== 鷹の呼び声 ===")]
    [Tooltip("プレイヤー：鷹が飛ぶ時間（秒。レベルの durationMultiplier を掛ける）")]
    public float duration = 10f;
    [Tooltip("プレイヤー：弾を落とす間隔（秒）と、届く半径")]
    public float interval = 0.45f;
    public float guardRadius = 2.6f;
    public Sprite hawkSprite;
    [Tooltip("敵が使う時に呼ぶ鷹（敵の Prefab）と、同時にいられる数")]
    public GameObject hawkEnemy;
    public int maxSummoned = 3;
    public Color color = new Color(1f, 0.88f, 0.4f, 0.9f);

    readonly List<GameObject> summoned = new List<GameObject>();

    float Duration(SkillLevelData lv, int level) => duration * Dur(lv) * (level >= 3 ? 1.3f : 1f) * Engrave.SummonLingerMul;   // ★ 2026-11-13 紋「居残り」
    int Count(int level) => level >= 5 ? 2 : 1;

    // ★ 2026-10-28：自動のスキル（プレイヤーが使う時は、相手が近くに来たら自分で呼ぶ）
    public override bool IsAuto => true;
    protected override bool CheckCondition() => IsEnemyCast || NearestOpponent(6f) != null;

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
        for (int i = 0; i < Count(currentLevel); i++)
            StartCoroutine(Guard(Duration(LevelData, currentLevel), i * Mathf.PI));
    }

    IEnumerator Guard(float d, float phase)
    {
        SpriteRenderer sr = new GameObject("GuardHawk").AddComponent<SpriteRenderer>();
        sr.sprite = hawkSprite; RenderLayers.Set(sr, "Effect"); sr.sortingOrder = 55; sr.transform.localScale = Vector3.one * 0.9f;   // ★ 2026-10-29 層を決める
        float end = Time.time + d, next = 0f;
        while (Time.time < end && CasterAlive)
        {
            Vector3 c = CasterPosition;
            float a = Time.time * 2.2f + phase;
            sr.transform.position = c + new Vector3(Mathf.Cos(a) * 1.3f, Mathf.Sin(a) * 1.0f + 0.4f);
            if (Time.time >= next)
            {
                WeaponProjectile hit = null; float best = guardRadius;
                foreach (WeaponProjectile p in WeaponProjectile.Active)
                {
                    if (p == null || !p.isEnemyProjectile) continue;
                    float dist = Vector2.Distance(c, p.transform.position);
                    if (dist < best) { best = dist; hit = p; }
                }
                if (hit != null)
                {
                    next = Time.time + interval;
                    SkillFx.Beam(sr.transform.position, hit.transform.position, color, 0.15f, 0.12f);
                    ProjectileFall.Drop(hit, sr.transform.position);
                }
            }
            yield return null;
        }
        SkillParticles.Burst(sr.transform.position, color, 12, 2f, 0.4f, 0.12f);
        Destroy(sr.gameObject);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("護衛", $"鷹{Count(level)}羽が周りを飛ぶ"));
        o.Add(("弾を落とす", $"半径{guardRadius:0.#}・{Sec(interval)}に1つ"));
        o.Add(("時間", Sec(Duration(lv, level))));
    }
}
