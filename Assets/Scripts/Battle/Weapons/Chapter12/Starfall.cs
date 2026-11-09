using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 2026-11-09 星光の魔杖（12章・魔法・遠）：弾は無く、射程内の敵全員の頭上に星の光（WeaponData.placedSprites[0]）が降り、0.35秒後に当たる。1体あたりの威力は低いが取りこぼさない
public class Starfall : MonoBehaviour
{
    public static void Cast(Vector3 from, float range, WeaponData d, float damage, WeaponElement element, Vector3 scale, bool critical)
    {
        List<EnemyController> targets = new List<EnemyController>();
        foreach (EnemyController e in EnemyController.Active)
            if (e != null && !e.IsDeadNow && !e.IsCharmed && Vector2.Distance(e.transform.position, from) <= range) targets.Add(e);
        if (targets.Count == 0) return;
        Sound.PlayFirst(Sound.RangedShot, Sound.SkillCast, 0.7f);
        SkillFx.Burst(from, 0.2f, 1.2f, new Color(1f, 1f, 0.8f, 0.8f), 0.3f, SkillFx.Glow);
        GameObject g = new GameObject("Starfall");
        Starfall s = g.AddComponent<Starfall>();
        s.StartCoroutine(s.Run(targets, d, damage, element, scale, critical));
    }

    IEnumerator Run(List<EnemyController> targets, WeaponData d, float damage, WeaponElement element, Vector3 scale, bool critical)
    {
        Sprite sp = d.placedSprites != null && d.placedSprites.Length > 0 ? d.placedSprites[0] : null;
        List<SpriteRenderer> lights = new List<SpriteRenderer>();
        foreach (EnemyController e in targets)
        {
            if (e == null) continue;
            GameObject o = new GameObject("StarLight");
            o.transform.position = e.transform.position + Vector3.up * 2.2f;
            o.transform.localScale = scale;
            SpriteRenderer sr = o.AddComponent<SpriteRenderer>();
            sr.sprite = sp; sr.sortingLayerName = "Effect"; sr.sortingOrder = 4;
            lights.Add(sr);
        }
        float t = 0f;
        while (t < 0.35f)
        {
            t += Time.deltaTime;
            for (int i = 0; i < targets.Count && i < lights.Count; i++)
            {
                if (lights[i] == null) continue;
                Vector3 goal = targets[i] != null ? targets[i].transform.position : lights[i].transform.position;
                lights[i].transform.position = Vector3.Lerp(goal + Vector3.up * 2.2f, goal, t / 0.35f);
            }
            yield return null;
        }
        foreach (EnemyController e in targets)
        {
            if (e == null || e.IsDeadNow) continue;
            e.TakeDamage(damage, 0.2f, critical, element);
            SkillParticles.Burst(e.transform.position, new Color(1f, 1f, 0.8f, 0.9f), 4, 2f, 0.3f, 0.07f);
        }
        CameraShake.Shake(0.04f, 0.1f);
        foreach (SpriteRenderer sr in lights) if (sr != null) Destroy(sr.gameObject);
        Destroy(gameObject);
    }
}
