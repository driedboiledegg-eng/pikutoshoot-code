using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 弓の弦をコードで描く（2026-12-08。docs/WEAPON_MOTION_PLAN.md）
//   絵は弦の無い弓（WeaponData.bowString）。弓の両端（絵の右上・右下）から、引く点を通る 2 本の線を描く。
//   引き絞る量（pull：0〜1）で、真ん中の点が後ろ（絵の右）へ下がる。弓の絵は弦の側が右になるように描いてある前提
//   プレイヤーの武器（WeaponBase.RangedWind）と、敵が浮かべている弓（EnemyVisualController の draw）の両方に付ける
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class BowString : MonoBehaviour
{
    public System.Func<float> pull;
    public System.Func<Sprite> arrow;   // ★ 2026-12-26 つがえた矢の絵（溜めている間だけ。null なら出さない）
    SpriteRenderer nock;
    SpriteRenderer sr;
    LineRenderer line;
    static readonly Color StringColor = new Color(0.9f, 0.84f, 0.68f, 1f);

    // ★ 2026-12-15 弓ごとの弦の色（星穿ちの長弓は魔法の若草色）
    public static Color ColorFor(WeaponData d) => d != null && d.motionStyle == WeaponMotionStyle.StarBow ? new Color(0.71f, 0.87f, 0.46f, 1f)
        : d != null && d.motionStyle == WeaponMotionStyle.DawnBow ? new Color(1f, 0.88f, 0.5f, 1f)
        : d != null && d.motionStyle == WeaponMotionStyle.BuddingBow ? new Color(0.62f, 1f, 0.55f, 1f) : StringColor;   // ★ 2026-12-19 世界樹の弓は若葉色   // 曙光の王弓は金
    // ★ 2026-12-15 弦の両端（絵のドット。左上が 0）。弦の端が絵の右上・右下の角ではない弓（曙光の王弓：両端が葉の飾りの内側）
    public Vector4 ends;   // (上の x, 上の y, 下の x, 下の y)。0 なら絵の右上・右下
    public static Vector4 EndsFor(WeaponData d) => d != null && d.motionStyle == WeaponMotionStyle.DawnBow ? new Vector4(28.5f, 3f, 29f, 97.5f) : Vector4.zero;

    public static BowString Attach(SpriteRenderer sr, System.Func<float> pull, Color? color = null, Vector4 ends = default)
    {
        if (sr == null) return null;
        GameObject o = new GameObject("BowString");
        o.transform.SetParent(sr.transform, false);
        BowString b = o.AddComponent<BowString>();
        b.sr = sr; b.pull = pull; b.ends = ends;
        b.line = o.AddComponent<LineRenderer>();
        b.line.useWorldSpace = false;
        b.line.positionCount = 3;
        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null) b.line.material = new Material(shader);
        b.line.startColor = b.line.endColor = color ?? StringColor;
        b.line.numCapVertices = 0;
        return b;
    }

    void LateUpdate()
    {
        if (sr == null || sr.sprite == null || line == null) return;
        line.enabled = sr.enabled && sr.color.a > 0.02f;
        Color lc = line.startColor; lc.a = sr.color.a; line.startColor = line.endColor = lc;   // ★ 2026-12-15 弓が透けている間（登場で現れる時）は弦も透ける
        line.sortingLayerID = sr.sortingLayerID;
        line.sortingOrder = sr.sortingOrder + 1;
        Bounds b = sr.sprite.bounds;
        float ppu = sr.sprite.pixelsPerUnit > 0f ? sr.sprite.pixelsPerUnit : 32f;
        float px = 1f / ppu;
        float xSign = sr.flipX ? -1f : 1f;
        float x = (b.max.x - px * 0.5f) * xSign;
        float p = Mathf.Clamp01(pull != null ? pull() : 0f);
        Vector3 top = new Vector3(x, b.max.y - px, 0f);
        Vector3 bot = new Vector3(x, b.min.y + px, 0f);
        if (ends != Vector4.zero)
        {
            top = new Vector3((b.min.x + ends.x * px) * xSign, b.max.y - ends.y * px, 0f);
            bot = new Vector3((b.min.x + ends.z * px) * xSign, b.max.y - ends.w * px, 0f);
            x = (top.x + bot.x) * 0.5f;
        }
        Vector3 mid = new Vector3(x + xSign * p * b.size.y * 0.22f, (top.y + bot.y) * 0.5f, 0f);
        Sprite a = arrow != null && line.enabled ? arrow() : null;
        if (a != null)
        {
            if (nock == null) { nock = new GameObject("NockedArrow").AddComponent<SpriteRenderer>(); nock.transform.SetParent(transform, false); }
            nock.sprite = a; nock.color = sr.color;
            nock.sortingLayerID = sr.sortingLayerID; nock.sortingOrder = sr.sortingOrder + 2;
            float len = a.bounds.size.y;   // 矢の絵は上が先。矢羽を弦に当て、弓の外側へ向ける
            nock.transform.localPosition = mid + new Vector3(-xSign * len * 0.5f, 0f, 0f);
            nock.transform.localRotation = Quaternion.Euler(0f, 0f, 90f * xSign);
        }
        if (nock != null && nock.enabled != (a != null)) nock.enabled = a != null;
        line.SetPosition(0, top);
        line.SetPosition(1, mid);
        line.SetPosition(2, bot);
        line.widthMultiplier = Mathf.Max(0.03f, px * Mathf.Abs(sr.transform.lossyScale.x));   // 細すぎると見えない
    }
}
