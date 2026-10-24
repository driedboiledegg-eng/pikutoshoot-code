using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

// ★ 敵の Prefab から「見た目だけ」を作る（2026-10-23）
//   スキルを真似る時の幽霊（SkillMimicGhost）や、呼び寄せた味方の動物（AllyBeast）に使う。
//   敵の動き・当たり判定・HPなどの部品は取り除き、絵と部品の動き（EnemyPartsVisual：足・羽・耳・ポーズ）だけ残す。
//   作る前に、いったん非表示の入れ物の中で作るので、敵の部品の Awake は動かない
public static class EnemyVisualClone
{
    // ★ 2026-10-23 直し：スキルは当たり判定の最中（OnTrigger）に使われることがあり、その中では DestroyImmediate が使えない。
    //   なので部品は Destroy（フレームの終わりに消える）で外し、入れ物は次のフレームまで非表示のまま置いて、それから表示する。
    //   返す物はすぐ使える（位置・親・部品の付け足し）。表示されるのは1フレーム後
    public static GameObject Create(GameObject prefab, Vector3 position, Transform parent = null)
    {
        if (prefab == null) return null;
        GameObject holder = new GameObject("VisualCloneHolder");
        holder.SetActive(false);
        if (parent != null) holder.transform.SetParent(parent, false);
        GameObject g = Object.Instantiate(prefab, holder.transform);
        g.name = prefab.name + "_Visual";
        g.transform.position = position;
        g.tag = "Untagged";

        // ① 振る舞い（スクリプト）を外す。見た目の部品を動かす EnemyPartsVisual だけ残す
        foreach (MonoBehaviour mb in g.GetComponentsInChildren<MonoBehaviour>(true))
            if (!(mb is EnemyPartsVisual)) Object.Destroy(mb);
        // ② 当たり判定・物理・音・UI など、絵以外を外す
        foreach (Component c in g.GetComponentsInChildren<Component>(true))
        {
            if (c == null || c is Transform || c is SpriteRenderer || c is SortingGroup || c is EnemyPartsVisual || c is MonoBehaviour) continue;
            if (c is Collider2D || c is AudioSource || c is Canvas || c is Animator || c is Joint2D
                || c is ParticleSystemRenderer || c is LineRenderer || c is TrailRenderer || c is MeshRenderer || c is MeshFilter)
                Object.Destroy(c);
        }
        foreach (Rigidbody2D rb in g.GetComponentsInChildren<Rigidbody2D>(true)) Object.Destroy(rb);   // 当たり判定の後に
        foreach (ParticleSystem ps in g.GetComponentsInChildren<ParticleSystem>(true)) Object.Destroy(ps.gameObject);

        Runner.Instance.StartCoroutine(Reveal(holder, g, parent));
        return g;
    }

    static System.Collections.IEnumerator Reveal(GameObject holder, GameObject g, Transform parent)
    {
        yield return null;   // 外した部品が本当に消えるのを待つ
        if (holder == null || g == null) yield break;
        g.transform.SetParent(parent, true);
        if (parent != null) g.transform.localPosition = Vector3.zero;
        Object.Destroy(holder);   // ここで表示され、EnemyPartsVisual が部品を組み立てる
    }

    class Runner : MonoBehaviour
    {
        static Runner instance;
        public static Runner Instance
        {
            get
            {
                if (instance == null) instance = new GameObject("EnemyVisualCloneRunner").AddComponent<Runner>();
                return instance;
            }
        }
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
