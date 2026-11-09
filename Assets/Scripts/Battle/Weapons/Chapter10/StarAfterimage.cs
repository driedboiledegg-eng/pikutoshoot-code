using System.Collections.Generic;
using UnityEngine;

// ★ 2026-11-09 星剣（10章・魔法・近）：斬った後、刃の残像（武器の絵を白く半透明に）がその場に afterimageSeconds 残り、残像の範囲に触れた敵にもう一度当たる（1体1回）
public class StarAfterimage : MonoBehaviour
{
    float until, life, radius, damage, breakRate;
    WeaponElement element;
    Vector3 center;
    SpriteRenderer sr;
    readonly HashSet<EnemyController> hit = new HashSet<EnemyController>();

    public static void Spawn(WeaponBase weapon, Vector3 center, float radius, float damage, float breakRate, WeaponElement element, List<EnemyController> alreadyHit, float seconds)
    {
        GameObject g = new GameObject("StarAfterimage");
        g.transform.position = weapon.transform.position;
        g.transform.rotation = weapon.transform.rotation;
        g.transform.localScale = weapon.transform.lossyScale;
        StarAfterimage a = g.AddComponent<StarAfterimage>();
        a.until = Time.time + seconds; a.life = seconds; a.radius = radius; a.damage = damage; a.breakRate = breakRate; a.element = element; a.center = center;
        foreach (EnemyController e in alreadyHit) if (e != null) a.hit.Add(e);
        a.sr = g.AddComponent<SpriteRenderer>();
        SpriteRenderer src = weapon.GetComponent<SpriteRenderer>();
        if (src != null) { a.sr.sprite = src.sprite; a.sr.flipX = src.flipX; a.sr.flipY = src.flipY; RenderLayers.Set(a.sr, RenderLayers.Get(src)); a.sr.sortingOrder = src.sortingOrder - 1; }
        a.sr.color = new Color(1f, 1f, 1f, 0.6f);
    }

    void Update()
    {
        float left = until - Time.time;
        if (left <= 0f) { Destroy(gameObject); return; }
        sr.color = new Color(0.9f, 0.95f, 1f, 0.6f * Mathf.Clamp01(left / life));
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || e.IsDeadNow || e.IsCharmed || hit.Contains(e)) continue;
            if (Vector2.Distance(e.transform.position, center) > radius) continue;
            hit.Add(e);
            e.TakeDamage(damage, breakRate, false, element);
            e.OnMeleeHit(e.transform.position - center, false, 0.6f);
            MeleeImpactEffect.PlaySlash(e.transform.position + new Vector3(0f, 0.15f, 0f), e.transform.position - center, element, false);
        }
    }
}
