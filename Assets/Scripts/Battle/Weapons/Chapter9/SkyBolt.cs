using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 2026-11-09 雷鹿の角杖（9章・魔法・遠）：弾は上空へ撃ち上がり、敵が一番固まっている所に予告の輪を出し、skyBoltDelay 秒後にその半径へ落雷（範囲）。
//   敵を狙わず群れを狙う（刻印の狙いは効かない）。絵：弾＝projectileSprite、落雷＝placedSprites[0]（縦長）、予告の輪＝placedSprites[1]
public class SkyBolt : MonoBehaviour
{
    static readonly Color Spark = new Color(0.75f, 0.9f, 1f, 1f);

    public static void Cast(Vector3 from, Vector3 aimed, WeaponData d, float damage, WeaponElement element, Vector3 scale, bool critical)
    {
        if (d == null) return;
        GameObject g = new GameObject("SkyBolt");
        g.transform.position = from;
        g.AddComponent<SkyBolt>().StartCoroutine(g.GetComponent<SkyBolt>().Run(from, aimed, d, damage, element, scale, critical));
    }

    // 敵が一番固まっている所（半径 r の中に何体いるか。同じ数なら狙っていた所に近い方）
    static Vector3 Densest(Vector3 aimed, float r)
    {
        Vector3 best = aimed; int bestN = -1; float bestD = float.MaxValue;
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || e.IsDeadNow || e.IsCharmed) continue;
            int n = 0;
            foreach (EnemyController o in EnemyController.Active)
                if (o != null && !o.IsDeadNow && !o.IsCharmed && Vector2.Distance(o.transform.position, e.transform.position) <= r) n++;
            float dist = Vector2.Distance(e.transform.position, aimed);
            if (n > bestN || (n == bestN && dist < bestD)) { bestN = n; bestD = dist; best = e.transform.position; }
        }
        return best;
    }

    IEnumerator Run(Vector3 from, Vector3 aimed, WeaponData d, float damage, WeaponElement element, Vector3 scale, bool critical)
    {
        Sound.PlayFirst(Sound.RangedShot, Sound.Throw, 0.7f);
        // 弾が上空へ（絵だけ。0.35秒で消える）
        SpriteRenderer orb = null;
        if (d.projectileSprite != null)
        {
            GameObject o = new GameObject("Orb");
            o.transform.position = from; o.transform.localScale = scale * d.projectileSpriteScale;
            orb = o.AddComponent<SpriteRenderer>(); orb.sprite = d.projectileSprite; orb.sortingLayerName = "Effect"; orb.sortingOrder = 2;
        }
        float t = 0f;
        while (t < 0.35f)
        {
            t += Time.deltaTime;
            if (orb != null) { orb.transform.position += Vector3.up * (9f * Time.deltaTime); orb.color = new Color(1f, 1f, 1f, 1f - t / 0.35f); }
            yield return null;
        }
        if (orb != null) Destroy(orb.gameObject);

        // 予告の輪
        Vector3 at = Densest(aimed, d.skyBoltRadius);
        Sprite warnS = d.placedSprites != null && d.placedSprites.Length > 1 ? d.placedSprites[1] : null;
        SpriteRenderer warn = null;
        if (warnS != null)
        {
            GameObject w = new GameObject("Warning");
            w.transform.position = at;
            float ws = warnS.bounds.size.x; if (ws <= 0.01f) ws = 1f;
            float k = d.skyBoltRadius * 2f / ws;
            w.transform.localScale = new Vector3(k, k, 1f);
            warn = w.AddComponent<SpriteRenderer>(); warn.sprite = warnS; warn.sortingLayerName = "Effect"; warn.sortingOrder = 0;
        }
        else SkillFx.Burst(at, d.skyBoltRadius * 2f, d.skyBoltRadius * 2f, Spark, d.skyBoltDelay);
        t = 0f;
        while (t < d.skyBoltDelay)
        {
            t += Time.deltaTime;
            if (warn != null) warn.color = new Color(1f, 1f, 1f, 0.5f + 0.4f * Mathf.Abs(Mathf.Sin(t * 14f)));
            yield return null;
        }
        if (warn != null) Destroy(warn.gameObject);

        // 落雷
        Sprite boltS = d.placedSprites != null && d.placedSprites.Length > 0 ? d.placedSprites[0] : null;
        SpriteRenderer bolt = null;
        if (boltS != null)
        {
            GameObject b = new GameObject("Bolt");
            float h = boltS.bounds.size.y; if (h <= 0.01f) h = 1f;
            float k = Mathf.Max(0.6f, d.skyBoltRadius * 1.2f) * 2f / h;   // 高さを半径の2.4倍くらいに
            b.transform.position = at + Vector3.up * (h * k * 0.5f - 0.1f);
            b.transform.localScale = new Vector3(k, k, 1f);
            bolt = b.AddComponent<SpriteRenderer>(); bolt.sprite = boltS; bolt.sortingLayerName = "Effect"; bolt.sortingOrder = 5;
        }
        else SkillFx.Burst(at, 0.2f, d.skyBoltRadius * 2f, Spark, 0.25f, SkillFx.Glow);
        SkillParticles.Burst(at, Spark, 10, 3f, 0.35f, 0.08f);
        CameraShake.Shake(0.07f, 0.15f);
        Sound.PlayFirst("thunder", Sound.EnemyHitCrit, 1f);
        foreach (EnemyController e in new List<EnemyController>(EnemyController.Active))
        {
            if (e == null || e.IsDeadNow || e.IsCharmed || Vector2.Distance(e.transform.position, at) > d.skyBoltRadius) continue;
            e.TakeDamage(damage, 0.5f, critical, element);
            e.OnMeleeHit(Vector2.down, true, 1f);
        }
        t = 0f;
        while (t < 0.3f)
        {
            t += Time.deltaTime;
            if (bolt != null) bolt.color = new Color(1f, 1f, 1f, t < 0.1f ? 1f : 1f - (t - 0.1f) / 0.2f);
            yield return null;
        }
        if (bolt != null) Destroy(bolt.gameObject);
        Destroy(gameObject);
    }
}
