using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 投げた武器（手斧・槍・銛・熊手・石）を、飛んでいる間に見やすくする（2026-12-08。docs/WEAPON_MOTION_PLAN.md）
//   前は木と鉄の暗い色の細い絵がそのまま飛び、地面に紛れて見にくかった。見た目だけ足す（当たり・速さは変えない）：
//     ・縁取り：絵を上下左右に 1 ドットずらした写しを、明るい色で後ろに敷く（プレイヤー＝白、敵＝赤みの白）
//     ・残像の筋：通った所に細く短い光の筋
//     ・地面の影：少し下に、楕円の影（回らない）
//     ・少し大きく：飛ぶ間だけ 1.2 倍
//   RangedWeapon / EnemyWeapon が、投げる武器（RangedMotion.Throw）の弾を撃った時に付ける
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class ThrownLook : MonoBehaviour
{
    SpriteRenderer shadow;
    Vector3 shadowOffset;

    public static void Attach(GameObject proj, bool enemy, float size = 1f)
    {
        if (proj == null || proj.GetComponent<ThrownLook>() != null || proj.GetComponent<CodeShot>() != null) return;
        SpriteRenderer sr = proj.GetComponentInChildren<SpriteRenderer>();
        if (sr == null || sr.sprite == null) return;
        if (size != 1f)   // 絵だけ小さく・大きくする（当たりの大きさは同じまま）
        {
            proj.transform.localScale *= size;
            foreach (BoxCollider2D b in proj.GetComponentsInChildren<BoxCollider2D>()) { b.size /= size; b.offset /= size; }
        }
        proj.AddComponent<ThrownLook>().Setup(sr, enemy);
    }

    void Setup(SpriteRenderer sr, bool enemy)
    {
        transform.localScale *= 1.2f;
        Color rim = enemy ? new Color(1f, 0.78f, 0.72f, 0.85f) : new Color(1f, 1f, 0.95f, 0.85f);
        float ppu = sr.sprite.pixelsPerUnit > 0f ? sr.sprite.pixelsPerUnit : 32f;
        float px = 1f / ppu;
        Vector2[] dirs = { new Vector2(px, 0f), new Vector2(-px, 0f), new Vector2(0f, px), new Vector2(0f, -px) };
        foreach (Vector2 d in dirs)
        {
            GameObject o = new GameObject("Rim");
            o.transform.SetParent(sr.transform, false);
            o.transform.localPosition = d;
            SpriteRenderer r = o.AddComponent<SpriteRenderer>();
            r.sprite = sr.sprite;
            r.flipX = sr.flipX; r.flipY = sr.flipY;
            r.color = rim;
            Material m = SolidMaterial();   // 絵の形のまま一色で塗る（WeaponOutline と同じ）
            if (m != null) r.sharedMaterial = m;
            r.sortingLayerID = sr.sortingLayerID;
            r.sortingOrder = sr.sortingOrder - 1;
        }

        // 残像の筋
        TrailRenderer trail = gameObject.AddComponent<TrailRenderer>();
        trail.time = 0.12f;
        trail.minVertexDistance = 0.03f;
        float w = Mathf.Max(sr.bounds.size.x, sr.bounds.size.y) * 0.18f;
        trail.widthCurve = new AnimationCurve(new Keyframe(0f, Mathf.Clamp(w, 0.05f, 0.18f)), new Keyframe(1f, 0f));
        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null) trail.material = new Material(shader);
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(rim, 0f), new GradientColorKey(rim, 1f) },
                  new[] { new GradientAlphaKey(0.5f, 0f), new GradientAlphaKey(0f, 1f) });
        trail.colorGradient = g;
        trail.sortingLayerID = sr.sortingLayerID;
        trail.sortingOrder = sr.sortingOrder - 2;

        // 地面の影（回らない・弾について行く）
        shadowOffset = new Vector3(0f, -0.28f, 0f);
        shadow = SkillFx.Make("ThrownShadow", SkillFx.Glow, transform.position + shadowOffset, 0.5f, new Color(0f, 0f, 0f, 0.4f), RenderLayers.GetName(sr), sr.sortingOrder - 3);
        shadow.transform.localScale = new Vector3(shadow.transform.localScale.x, shadow.transform.localScale.y * 0.4f, 1f);
    }

    static Material solid;
    static Material SolidMaterial()
    {
        if (solid == null)
        {
            Shader shader = Shader.Find("GUI/Text Shader");
            solid = shader != null ? new Material(shader) : null;
        }
        return solid;
    }

    void LateUpdate()
    {
        if (shadow != null) shadow.transform.position = transform.position + shadowOffset;
    }

    void OnDestroy()
    {
        if (shadow != null) Destroy(shadow.gameObject);
    }
}
