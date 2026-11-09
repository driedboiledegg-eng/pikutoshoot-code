using System.Collections.Generic;
using UnityEngine;

// ★ 2026-11-09 瘴気の呪玉（7章）：当たった所に瘴気の雲を残す。雲の中の敵は1秒ごとに最大HPの割合を失う（ボスにも効く）。
//   同じ敵には雲1つ分しか効かない（重なっても時間が延びるだけ）。絵は WeaponData.placedSprites（ゆらぎのコマ）
public class MiasmaCloud : MonoBehaviour
{
    static readonly Dictionary<EnemyController, float> lastTick = new Dictionary<EnemyController, float>();
    WeaponData data;
    WeaponElement element;
    float until, tick, frameTimer;
    int frame;
    SpriteRenderer sr;

    public static void Place(Vector3 pos, WeaponData data, WeaponElement element, Vector3 scale)
    {
        if (data == null) return;
        GameObject g = new GameObject("MiasmaCloud");
        g.transform.position = new Vector3(pos.x, pos.y, 0f);
        MiasmaCloud m = g.AddComponent<MiasmaCloud>();
        m.data = data; m.element = element; m.until = Time.time + data.miasmaSeconds;
        m.sr = g.AddComponent<SpriteRenderer>();
        Sprite s = data.placedSprites != null && data.placedSprites.Length > 0 ? data.placedSprites[0] : null;
        m.sr.sprite = s; m.sr.sortingLayerName = "Effect"; m.sr.sortingOrder = 2;
        m.sr.color = new Color(1f, 1f, 1f, 0.8f);
        if (s != null)
        {
            float k = data.miasmaRadius * 2f / Mathf.Max(0.01f, s.bounds.size.x);
            g.transform.localScale = new Vector3(k, k, 1f);
        }
    }

    void Update()
    {
        if (data.placedSprites != null && data.placedSprites.Length > 1 && (frameTimer += Time.deltaTime) > 0.25f)
        {
            frameTimer = 0f; frame = (frame + 1) % data.placedSprites.Length; sr.sprite = data.placedSprites[frame];
        }
        float left = until - Time.time;
        if (left < 0.5f) sr.color = new Color(1f, 1f, 1f, 0.8f * Mathf.Clamp01(left / 0.5f));
        if ((tick -= Time.deltaTime) <= 0f)
        {
            tick = 1f;
            foreach (EnemyController e in EnemyController.Active)
            {
                if (e == null || e.IsDeadNow || e.IsCharmed || e.isObjective) continue;
                if (Vector2.Distance(e.transform.position, transform.position) > data.miasmaRadius) continue;
                if (lastTick.TryGetValue(e, out float t) && Time.time - t < 0.9f) continue;   // 同じ敵には雲1つ分だけ
                lastTick[e] = Time.time;
                e.TakeDamage(Mathf.Max(1f, e.maxHP * data.miasmaRate), 1f, false, element);
            }
        }
        if (left <= 0f) Destroy(gameObject);
    }
}
