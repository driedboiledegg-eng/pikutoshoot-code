using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ★ 2026-12-27 鍬：打った場所へ、周りの敵を土ごとかき集める（docs/CHAPTER1_WEAPONS.md §3）
//   集めた敵は重ならないよう、打った場所の周りに小さく並ぶ。自分の目の前（KeepOff）より内側へは寄せない。ボスは動く距離が半分
public class GatherSoil : MonoBehaviour
{
    const float Seconds = 0.34f, KeepOff = 1.3f, Packed = 0.42f;
    static readonly Color Soil = new Color(0.47f, 0.35f, 0.23f, 0.95f), Dust = new Color(0.68f, 0.56f, 0.4f, 0.8f);

    public static void Rake(Vector3 at, float radius, Vector3 player)
    {
        Vector2 away = at - player;
        if (away.magnitude < KeepOff) at = player + (Vector3)((away.sqrMagnitude > 0.001f ? away.normalized : Vector2.up) * KeepOff);
        List<EnemyController> near = new List<EnemyController>();
        foreach (EnemyController e in EnemyController.Active)
            if (e != null && !e.IsDeadNow && !e.isObjective && Vector2.Distance(e.transform.position, at) <= radius) near.Add(e);
        if (near.Count == 0) return;
        GameObject g = new GameObject("GatherSoil");
        g.AddComponent<GatherSoil>().StartCoroutine(g.GetComponent<GatherSoil>().Run(at, near));
    }

    IEnumerator Run(Vector3 at, List<EnemyController> near)
    {
        int n = near.Count; Vector3[] from = new Vector3[n], to = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            from[i] = near[i].transform.position;
            Vector2 d = from[i] - at; float keep = n > 1 ? Packed : 0f;
            to[i] = d.magnitude <= keep ? from[i] : at + (Vector3)(d.normalized * keep);
            if (SkillEffects.IsBoss(near[i])) to[i] = Vector3.Lerp(from[i], to[i], 0.5f);
            near[i].PauseMovement(Seconds + 0.25f);
        }
        float t = 0f, chip = 0f;
        while (t < Seconds)
        {
            t += Time.deltaTime; chip -= Time.deltaTime; float k = Mathf.SmoothStep(0f, 1f, t / Seconds); bool puff = chip <= 0f; if (puff) chip = 0.07f;
            for (int i = 0; i < n; i++)
            {
                EnemyController e = near[i]; if (e == null || e.IsDeadNow || (to[i] - from[i]).sqrMagnitude < 0.01f) continue;
                e.transform.position = Vector3.Lerp(from[i], to[i], k);
                if (puff) SkillParticles.Burst(e.transform.position + Vector3.down * 0.2f, Soil, 2, 1.1f, 0.35f, 0.07f);
            }
            yield return null;
        }
        SkillParticles.Burst(at + Vector3.down * 0.1f, Dust, 8, 1.8f, 0.4f, 0.08f);
        Destroy(gameObject);
    }
}
