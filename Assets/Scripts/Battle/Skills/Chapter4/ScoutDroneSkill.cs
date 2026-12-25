using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 4章：偵察機（偵察機乗り・砲兵隊長。2026-11-02）
//   偵察機が飛んで、いちばん脅威の高い相手に印を付ける。duration 秒、印の相手は受けるダメージ +50%
//   敵が使うと、偵察機がプレイヤーに印を付け、その間プレイヤーは受けるダメージが増える。偵察機は飛んでいる間に武器で撃ち落とせる（プレイヤーの武器が触れると落ちる）
//   Lv3：時間+30%　Lv5：印の効き目 +75%
public class ScoutDroneSkill : SkillBase
{
    public override void CollectHighlights(List<Component> into)
    {
        Transform t = IsEnemyCast ? NearestOpponent() : HighestThreat();
        if (t != null) into.Add(t);
    }
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Summon;
    public override bool PlayerUsesDuration => true;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Point;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Rune;
    protected override Color SkillColor => new Color(1f, 0.35f, 0.3f, 0.9f);

    [Header("=== 偵察機 ===")]
    public Sprite droneSprite;
    public float droneSize = 0.6f;
    public float duration = 10f;
    public float takenBonus = 0.5f;
    public float flySpeed = 6f;
    public float searchRange = 9f;

    Transform HighestThreat()
    {
        Transform best = null; float bestScore = float.MinValue;
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || e.IsDeadNow || e.IsCharmed || e.isObjective) continue;
            float d = Vector2.Distance(CasterPosition, e.transform.position);
            if (d > searchRange) continue;
            float score = -d;
            EnemyProfile p = e.profile;
            if (p != null) score += Threat.Rank(p.enemyClass) * 100f;
            score += e.maxHP * 0.01f;
            if (score > bestScore) { bestScore = score; best = e.transform; }
        }
        return best;
    }

    protected override bool AIWantsToCast() => NearestOpponent(searchRange) != null;

    protected override void OnActivate()
    {
        Transform target = IsEnemyCast ? NearestOpponent(searchRange) : HighestThreat();
        if (target == null) return;
        float dur = duration * Dur(LevelData);
        float bonus = currentLevel >= 5 ? takenBonus * 1.5f : takenBonus;
        if (IsEnemyCast) bonus *= 0.6f;
        StartCoroutine(Fly(target, dur, bonus));
    }

    IEnumerator Fly(Transform target, float dur, float bonus)
    {
        GameObject go = new GameObject("ScoutDrone");
        go.transform.position = CasterPosition + Vector3.up * 0.6f;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = droneSprite;
        RenderLayers.Set(sr, "Effect"); sr.sortingOrder = 45;
        if (droneSprite != null) { float k = droneSize / Mathf.Max(0.01f, droneSprite.bounds.size.y); go.transform.localScale = new Vector3(k, k, 1f); }
        bool shot = false;
        while (target != null && !shot)
        {
            Vector3 goal = target.position + Vector3.up * 1.1f;
            go.transform.position = Vector3.MoveTowards(go.transform.position, goal, flySpeed * Time.deltaTime);
            go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 20f) * 4f);
            if (IsEnemyCast)
            {
                // プレイヤーの武器が触れると撃ち落とされる
                WeaponSlotManager slots = WeaponSlotManager.Instance;
                if (slots != null)
                    foreach (WeaponBase w in slots.ActiveWeapons)
                        if (w != null && w.gameObject.activeInHierarchy && Vector2.Distance(w.transform.position, go.transform.position) < 0.5f) { shot = true; break; }
                foreach (WeaponProjectile p in WeaponProjectile.Active)
                    if (p != null && !p.isEnemyProjectile && Vector2.Distance(p.transform.position, go.transform.position) < 0.4f) { shot = true; break; }
            }
            if (Vector2.Distance(go.transform.position, goal) < 0.05f) break;
            yield return null;
        }
        if (shot || target == null)
        {
            SkillParticles.Burst(go.transform.position, new Color(1f, 0.7f, 0.3f, 1f), 10, 2.5f, 0.4f, 0.1f, 2f);
            if (shot) BattleEvents.RaisePlayerBlocked(go.transform.position);
            Destroy(go);
            yield break;
        }
        // 印を付ける
        Component c = target.GetComponent<EnemyController>() != null ? (Component)target.GetComponent<EnemyController>() : target.GetComponent<PlayerController>();
        if (c != null) SkillStatus.Of(c).Add(dur, damageTaken: 1f + bonus);
        float t = 0f;
        while (t < dur && target != null)
        {
            t += Time.deltaTime;
            go.transform.position = target.position + Vector3.up * 1.1f + new Vector3(Mathf.Sin(t * 2f) * 0.25f, 0f, 0f);
            if (Time.frameCount % 6 == 0)
                SkillFx.Burst(target.position, 0.6f, 1.2f, new Color(1f, 0.3f, 0.3f, 0.35f), 0.3f);
            yield return null;
        }
        Destroy(go);
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("受けるダメージ", $"+{(level >= 5 ? takenBonus * 1.5f : takenBonus) * 100f:0}%"));
        o.Add(("続く", Sec(duration * Dur(lv))));
    }
}
