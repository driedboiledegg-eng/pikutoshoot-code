using System.Collections.Generic;
using UnityEngine;

// ★ 2026-11-08 共鳴剣（4章）：最近斬った敵（最大 N 体）に共鳴の印が残り、どれかを斬るたびに印の付いた他の敵全員にも割合ダメージ。
//   印の絵は WeaponData.placedSprites[0] を敵に重ねる。武器1本ごとに印の名簿を持つ
public class ResonanceMark : MonoBehaviour
{
    static readonly Dictionary<Object, List<EnemyController>> marks = new Dictionary<Object, List<EnemyController>>();
    SpriteRenderer sr;

    public static void OnHit(Object weaponKey, WeaponData d, EnemyController enemy, float dealt, WeaponElement element)
    {
        if (weaponKey == null || d == null || enemy == null || d.resonanceRate <= 0f) return;
        if (!marks.TryGetValue(weaponKey, out List<EnemyController> list)) { list = new List<EnemyController>(); marks[weaponKey] = list; }
        list.RemoveAll(e => e == null || e.IsDeadNow);
        // 印の付いた他の敵へ共鳴
        foreach (EnemyController e in list)
        {
            if (e == enemy) continue;
            e.TakeDamage(dealt * d.resonanceRate, 0f, false, element);
            SkillFx.Beam(enemy.transform.position, e.transform.position, new Color(0.75f, 0.6f, 1f, 0.6f), 0.15f, 0.08f);
        }
        // この敵に印を付ける（古い物から外す）
        if (!list.Contains(enemy))
        {
            list.Add(enemy);
            Sprite s = d.placedSprites != null && d.placedSprites.Length > 0 ? d.placedSprites[0] : null;
            ResonanceMark m = enemy.GetComponent<ResonanceMark>();
            if (m == null) { m = enemy.gameObject.AddComponent<ResonanceMark>(); m.Build(enemy, s); }
            while (list.Count > Mathf.Max(1, d.resonanceMarks))
            {
                EnemyController old = list[0]; list.RemoveAt(0);
                ResonanceMark om = old != null ? old.GetComponent<ResonanceMark>() : null;
                if (om != null) Destroy(om);
            }
        }
    }

    void Build(EnemyController enemy, Sprite s)
    {
        if (s == null) return;
        SpriteRenderer body = enemy.GetComponentInChildren<SpriteRenderer>();
        GameObject o = new GameObject("ResonanceMark");
        o.transform.SetParent(enemy.transform, false);
        o.transform.localPosition = new Vector3(0f, 0.2f, 0f);
        sr = o.AddComponent<SpriteRenderer>();
        sr.sprite = s;
        if (body != null)
        {
            RenderLayers.Set(sr, RenderLayers.Get(body)); sr.sortingOrder = body.sortingOrder + 3;
            float k = body.bounds.size.y * 0.9f / Mathf.Max(0.01f, s.bounds.size.y * Mathf.Abs(enemy.transform.lossyScale.y));
            o.transform.localScale = new Vector3(k, k, 1f);
        }
    }

    void Update() { if (sr != null) sr.color = new Color(1f, 1f, 1f, 0.6f + 0.3f * Mathf.Sin(Time.time * 6f)); }
    void OnDestroy() { if (sr != null) Destroy(sr.gameObject); }
}
