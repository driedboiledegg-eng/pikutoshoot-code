using UnityEngine;

// ★ 2026-11-09 大亀の甲片：殻が割れた敵に重ねる印（割れた殻の絵）。割れている間（全部の武器のダメージ×1.5）出て、終わる前に薄くなる
public class ShellCrackMark : MonoBehaviour
{
    SpriteRenderer sr;
    float until;

    public static void Attach(EnemyController enemy, Sprite sprite, float seconds)
    {
        if (enemy == null || sprite == null) return;
        ShellCrackMark m = enemy.GetComponentInChildren<ShellCrackMark>();
        if (m == null)
        {
            GameObject g = new GameObject("ShellCrackMark");
            g.transform.SetParent(enemy.transform, false);
            g.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            m = g.AddComponent<ShellCrackMark>();
            m.sr = g.AddComponent<SpriteRenderer>();
            m.sr.sortingLayerName = "Effect"; m.sr.sortingOrder = 3;
        }
        m.sr.sprite = sprite;
        // 敵の大きさに合わせる（親の拡大に引きずられないように、見た目の幅を当たり判定の幅くらいに）
        CircleCollider2D col = enemy.GetComponent<CircleCollider2D>();
        float want = (col != null ? col.radius : 0.25f) * 1.6f;
        float w = sprite.bounds.size.x; if (w <= 0.01f) w = 1f;
        Vector3 ls = enemy.transform.lossyScale;
        float k = want / w;
        m.transform.localScale = new Vector3(k / Mathf.Max(0.01f, ls.x), k / Mathf.Max(0.01f, ls.y), 1f);
        m.until = Time.time + seconds;
        m.sr.color = Color.white;
    }

    void Update()
    {
        float left = until - Time.time;
        if (left <= 0f) { Destroy(gameObject); return; }
        sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(left / 1f) * (0.85f + 0.15f * Mathf.Sin(Time.time * 8f)));
    }
}
