using System.Collections.Generic;
using UnityEngine;

// ★ 2026-11-09 彗星の杖（10章・魔法・遠）：弾の通り道に尾の一片を残す。一片は trailSeconds で薄くなって消え、触れている敵に0.3秒ごとにダメージ。絵は WeaponData.placedSprites[0]
public class CometTrail : MonoBehaviour
{
    float until, life, tick, timer;
    WeaponElement element;
    SpriteRenderer sr;
    readonly Dictionary<EnemyController, float> next = new Dictionary<EnemyController, float>();

    public static void Drop(Vector3 pos, WeaponData d, float tickDamage, WeaponElement element, Vector3 scale)
    {
        GameObject g = new GameObject("CometTrail");
        g.transform.position = pos;
        g.transform.localScale = scale;
        g.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        CometTrail c = g.AddComponent<CometTrail>();
        c.life = d.trailSeconds; c.until = Time.time + d.trailSeconds; c.tick = tickDamage; c.element = element;
        c.sr = g.AddComponent<SpriteRenderer>();
        c.sr.sprite = d.placedSprites != null && d.placedSprites.Length > 0 ? d.placedSprites[0] : d.projectileSprite;
        c.sr.sortingLayerName = "Effect"; c.sr.sortingOrder = 1;
    }

    void Update()
    {
        float left = until - Time.time;
        if (left <= 0f) { Destroy(gameObject); return; }
        sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(left / life) * 0.9f);
        transform.localScale *= 1f - 0.4f * Time.deltaTime;
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || e.IsDeadNow || e.IsCharmed) continue;
            if (Vector2.Distance(e.transform.position, transform.position) > 0.4f) continue;
            if (next.TryGetValue(e, out float t) && Time.time < t) continue;
            next[e] = Time.time + 0.3f;
            e.TakeDamage(tick, 0f, false, element);
            SkillParticles.Burst(e.transform.position, new Color(0.7f, 0.85f, 1f, 0.9f), 2, 1.5f, 0.2f, 0.05f);
        }
    }
}
