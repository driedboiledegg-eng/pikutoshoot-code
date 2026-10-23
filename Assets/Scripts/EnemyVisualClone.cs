using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

// ★ 敵の Prefab から「見た目だけ」を作る（2026-10-23）
//   スキルを真似る時の幽霊（SkillMimicGhost）や、呼び寄せた味方の動物（AllyBeast）に使う。
//   敵の動き・当たり判定・HPなどの部品は取り除き、絵と部品の動き（EnemyPartsVisual：足・羽・耳・ポーズ）だけ残す。
//   作る前に、いったん非表示の入れ物の中で作るので、敵の部品の Awake は動かない
public static class EnemyVisualClone
{
    public static GameObject Create(GameObject prefab, Vector3 position, Transform parent = null)
    {
        if (prefab == null) return null;
        GameObject holder = new GameObject("VisualCloneHolder");
        holder.SetActive(false);
        GameObject g = Object.Instantiate(prefab, holder.transform);
        g.name = prefab.name + "_Visual";

        // ① 振る舞い（スクリプト）を外す。見た目の部品を動かす EnemyPartsVisual だけ残す
        foreach (MonoBehaviour mb in g.GetComponentsInChildren<MonoBehaviour>(true))
            if (!(mb is EnemyPartsVisual)) Object.DestroyImmediate(mb);
        // ② 当たり判定・物理・音・UI など、絵以外を外す
        foreach (Component c in g.GetComponentsInChildren<Component>(true))
        {
            if (c == null || c is Transform || c is SpriteRenderer || c is SortingGroup || c is EnemyPartsVisual) continue;
            if (c is Collider2D || c is Rigidbody2D || c is AudioSource || c is Canvas || c is Animator || c is Joint2D
                || c is ParticleSystem || c is ParticleSystemRenderer || c is LineRenderer || c is TrailRenderer || c is MeshRenderer || c is MeshFilter)
                Object.DestroyImmediate(c);
        }

        g.transform.SetParent(parent, false);
        g.transform.position = position;
        g.tag = "Untagged";
        Object.Destroy(holder);
        return g;   // ここで初めて表示され、EnemyPartsVisual が部品を組み立てる
    }

    // 全部の絵の色をまとめて変える（部品は表示された後に作られるので、毎回探す）
    public static void Tint(GameObject g, Color color)
    {
        if (g == null) return;
        foreach (SpriteRenderer sr in g.GetComponentsInChildren<SpriteRenderer>(true)) sr.color = color;
    }

    // 左右の向き（絵は左向きが基本）
    public static void Face(GameObject g, float dirX)
    {
        if (g == null || Mathf.Abs(dirX) < 0.05f) return;
        Vector3 s = g.transform.localScale;
        s.x = Mathf.Abs(s.x) * (dirX > 0f ? -1f : 1f);
        g.transform.localScale = s;
    }
}
