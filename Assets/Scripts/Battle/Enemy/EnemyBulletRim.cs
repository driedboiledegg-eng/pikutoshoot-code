using UnityEngine;

// ★ 2026-12-20 敵の弾を背景・自分の武器から浮かせる：弾の絵の後ろに、赤橙の縁と暗い外の縁を重ねる
//   （開発者「2 章は背景と攻撃、武器が同化」→ docs/BOSS_READABILITY_PLAN.md 案 D「敵の攻撃は赤系、自分は白・青系」）。
//   弾の絵はそのまま。絵が変わる弾（アニメ）にも合わせる。EnemyWeapon.ApplyBulletLook が付ける
public class EnemyBulletRim : MonoBehaviour
{
    public static readonly Color RimColor = new Color(1f, 0.33f, 0.16f, 0.85f);
    public static readonly Color DarkColor = new Color(0.14f, 0.02f, 0.02f, 0.85f);
    const float RimScale = 1.22f, DarkScale = 1.42f;

    SpriteRenderer main, rim, dark;

    public static void Attach(GameObject proj)
    {
        if (proj == null || proj.GetComponent<EnemyBulletRim>() != null) return;
        SpriteRenderer sr = proj.GetComponentInChildren<SpriteRenderer>();
        if (sr == null || sr.sprite == null) return;
        EnemyBulletRim r = proj.AddComponent<EnemyBulletRim>();
        r.main = sr;
        r.dark = r.Layer("BulletRimDark", DarkColor, DarkScale, -2);
        r.rim = r.Layer("BulletRim", RimColor, RimScale, -1);
    }

    SpriteRenderer Layer(string name, Color color, float scale, int order)
    {
        GameObject o = new GameObject(name);
        o.transform.SetParent(main.transform, false);
        o.transform.localScale = Vector3.one * scale;
        SpriteRenderer s = o.AddComponent<SpriteRenderer>();
        s.sprite = main.sprite;
        s.material = SilhouetteMaterial();
        s.color = color;
        s.sortingLayerID = main.sortingLayerID;
        s.sortingOrder = main.sortingOrder + order;
        s.flipX = main.flipX; s.flipY = main.flipY;
        return s;
    }

    void LateUpdate()
    {
        if (main == null) return;
        bool on = main.enabled && main.gameObject.activeInHierarchy;
        Sync(rim, on); Sync(dark, on);
    }

    void Sync(SpriteRenderer s, bool on)
    {
        if (s == null) return;
        s.enabled = on;
        if (s.sprite != main.sprite) s.sprite = main.sprite;
        s.flipX = main.flipX; s.flipY = main.flipY;
        Color c = s.color; c.a = (s == rim ? RimColor.a : DarkColor.a) * main.color.a; s.color = c;   // 弾が薄れて消える時は一緒に
    }

    // 絵の形だけを一色で塗る（色は SpriteRenderer.color）
    static Material silhouette;
    static Material SilhouetteMaterial()
    {
        if (silhouette != null) return silhouette;
        Shader sh = Shader.Find("GUI/Text Shader");
        silhouette = sh != null ? new Material(sh) : null;
        return silhouette;
    }
}
