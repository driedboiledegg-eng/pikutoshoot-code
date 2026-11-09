using System.Collections.Generic;
using UnityEngine;

// ★ 2026-11-08 鉱石の杖：外れた弾が地面で結晶の柱になって数秒残り、触れた敵にダメージ。
//   絵は WeaponData.placedSprites[0]。弾が敵に当たらずに消える時（WeaponProjectile）から置く
public class CrystalPillar : MonoBehaviour
{
    float until, damage, tick;
    WeaponElement element;
    SpriteRenderer sr;
    const float Radius = 0.6f, Tick = 0.5f;

    public static void Place(Vector3 pos, WeaponData data, float damage, WeaponElement element, Vector3 scale)
    {
        if (data == null) return;
        GameObject g = new GameObject("CrystalPillar");
        g.transform.position = new Vector3(pos.x, pos.y, 0f);
        g.transform.localScale = scale;
        CrystalPillar c = g.AddComponent<CrystalPillar>();
        c.until = Time.time + data.missPlaceSeconds;
        c.damage = Mathf.Max(1f, damage * data.missPlaceDamageRate);
        c.element = element;
        c.sr = g.AddComponent<SpriteRenderer>();
        c.sr.sprite = data.placedSprites != null && data.placedSprites.Length > 0 ? data.placedSprites[0] : data.projectileSprite;
        c.sr.sortingLayerName = "Effect"; c.sr.sortingOrder = 2;
        SkillParticles.Burst(pos, new Color(0.5f, 0.95f, 0.85f, 0.9f), 6, 1.5f, 0.25f, 0.07f);
    }

    void Update()
    {
        float left = until - Time.time;
        if (left < 0.4f) sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(left / 0.4f));
        if ((tick -= Time.deltaTime) <= 0f)
        {
            tick = Tick;
            List<EnemyController> hit = new List<EnemyController>();
            foreach (EnemyController e in EnemyController.Active)
                if (e != null && !e.IsDeadNow && !e.IsCharmed && Vector2.Distance(e.transform.position, transform.position) <= Radius) hit.Add(e);
            foreach (EnemyController e in hit) e.TakeDamage(damage, 0f, false, element);
        }
        if (left <= 0f) Destroy(gameObject);
    }
}
