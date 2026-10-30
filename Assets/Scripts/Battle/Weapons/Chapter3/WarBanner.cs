using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 3章：王家の戦旗（2026-10-30）
//   突いた所に旗を立てる。立っている間、足元に金色の輪が広がる
//   プレイヤーの旗：輪の中を回る（輪の中で攻撃する）武器の攻撃が上がる（WeaponBase が PlayerBoost を掛ける）
//   敵の旗：輪の中の仲間の攻撃が上がる
//   1本の武器が立てられる旗は1本だけ（新しく立てると、前の旗は消える）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class WarBanner : MonoBehaviour
{
    static readonly List<WarBanner> active = new List<WarBanner>();
    static readonly Color Gold = new Color(1f, 0.85f, 0.4f, 0.8f);

    float radius, power, until, born, pulse;
    bool forPlayer;
    SpriteRenderer sr;
    MagicCircleFx circle;
    object owner;

    public static void Plant(object owner, Vector3 pos, float seconds, float radius, float power, Sprite sprite, Vector3 scale, bool forPlayer)
    {
        pos.z = 0f;
        foreach (WarBanner old in new List<WarBanner>(active))
            if (old != null && old.owner == owner) old.Fold();
        GameObject go = new GameObject("WarBanner");
        go.transform.position = pos;
        WarBanner b = go.AddComponent<WarBanner>();
        b.owner = owner; b.radius = radius; b.power = power; b.forPlayer = forPlayer;
        b.until = Time.time + seconds; b.born = Time.time;
        b.sr = go.AddComponent<SpriteRenderer>();
        b.sr.sprite = sprite;
        RenderLayers.Set(b.sr, "Enemy");
        go.transform.localScale = scale;
        b.circle = MagicCircleFx.Spawn(pos, radius * 2f, forPlayer ? Gold : new Color(1f, 0.4f, 0.3f, 0.7f),
            MagicCircleTextures.Style.Star, seconds, unfold: 0.3f);
        SkillParticles.Burst(pos, Gold, 16, 2.5f, 0.5f, 0.12f, 3f);
        CameraShake.Shake(0.06f, 0.12f);
        active.Add(b);
    }

    // プレイヤーの武器が pos で攻撃する時の倍率（旗の輪の中なら上がる。重ならない）
    public static float PlayerBoost(Vector3 pos)
    {
        float best = 1f;
        foreach (WarBanner b in active)
            if (b != null && b.forPlayer && Vector2.Distance(pos, b.transform.position) <= b.radius) best = Mathf.Max(best, b.power);
        return best;
    }

    void OnDestroy()
    {
        active.Remove(this);
        if (circle != null) Destroy(circle.gameObject);
    }

    void Fold()
    {
        until = Mathf.Min(until, Time.time + 0.2f);
    }

    void Update()
    {
        float left = until - Time.time;
        // 立てた時：上から突き刺さる
        float k = Mathf.Clamp01((Time.time - born) / 0.15f);
        if (sr != null)
        {
            sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(left / 0.3f));
            transform.localPosition = transform.position;
        }
        if (k < 1f) return;
        if (!forPlayer && (pulse -= Time.deltaTime) <= 0f)
        {
            pulse = 0.5f;
            foreach (EnemyController e in EnemyController.Active)
                if (e != null && !e.IsDeadNow && Vector2.Distance(e.transform.position, transform.position) <= radius)
                    SkillStatus.Of(e).Keep(this, 0.8f, power: power);
        }
        if (left <= 0f) Destroy(gameObject);
    }
}
