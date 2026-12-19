using UnityEngine;

// ★ 2026-12-19 世界樹の弓：引くと弓の両端に若葉が芽吹き、放つと散る（RangedPose.BeginCue / FireCue）。
//   弓の絵について回る。寿命で必ず消える
public class LeafBudFx : MonoBehaviour
{
    Transform follow;
    SpriteRenderer bowSr;
    SpriteRenderer a, b;
    float duration, t;
    bool popped;

    public static LeafBudFx Spawn(Transform follow, float duration)
    {
        GameObject g = new GameObject("LeafBudFx");
        LeafBudFx f = g.AddComponent<LeafBudFx>();
        f.follow = follow; f.duration = Mathf.Max(0.1f, duration);
        f.bowSr = follow != null ? follow.GetComponent<SpriteRenderer>() : null;
        int order = f.bowSr != null ? f.bowSr.sortingOrder + 1 : 12;
        string layer = f.bowSr != null ? RenderLayers.GetName(f.bowSr) : "Effect";
        f.a = SkillFx.Make("Bud", HareDodgeSkill.LeafSprite, g.transform.position, 1f, Color.white, layer, order, g.transform);
        f.b = SkillFx.Make("Bud", HareDodgeSkill.LeafSprite, g.transform.position, 1f, Color.white, layer, order, g.transform);
        f.a.transform.localScale = f.b.transform.localScale = Vector3.zero;
        Destroy(g, duration + 1.5f);
        return f;
    }

    // 弓の両端（絵の長い方の両はし、少し内側）
    void Ends(out Vector3 p, out Vector3 q, out float ang)
    {
        Vector3 c = follow.position;
        Vector2 axis = Vector2.up; float half = 0.25f;
        if (bowSr != null && bowSr.sprite != null)
        {
            Vector2 sz = bowSr.sprite.bounds.size;
            bool tall = sz.y >= sz.x;
            axis = tall ? (Vector2)follow.up : (Vector2)follow.right;
            half = (tall ? sz.y * Mathf.Abs(follow.lossyScale.y) : sz.x * Mathf.Abs(follow.lossyScale.x)) * 0.42f;
        }
        p = c + (Vector3)(axis * half); q = c - (Vector3)(axis * half);
        ang = Mathf.Atan2(axis.y, axis.x) * Mathf.Rad2Deg;
    }

    void LateUpdate()
    {
        if (follow == null) { if (!popped) Pop(); return; }
        if (popped) return;
        t += Time.deltaTime;
        Ends(out Vector3 p, out Vector3 q, out float ang);
        float k = Mathf.Clamp01(t / (duration * 0.8f));
        float s = (k * k * (3f - 2f * k)) * (1f + 0.15f * Mathf.Sin(t * 14f) * k);
        a.transform.position = p; b.transform.position = q;
        a.transform.rotation = Quaternion.Euler(0f, 0f, ang + 40f);
        b.transform.rotation = Quaternion.Euler(0f, 0f, ang + 180f - 40f);
        a.transform.localScale = b.transform.localScale = Vector3.one * s * 1.2f;
    }

    // 放った：葉が散る
    public void Pop()
    {
        if (popped) return;
        popped = true;
        if (a != null) { LeafDrift.Spawn(a.transform.position, Random.insideUnitCircle, 1.6f, 2); a.enabled = false; }
        if (b != null) { LeafDrift.Spawn(b.transform.position, Random.insideUnitCircle, 1.6f, 2); b.enabled = false; }
        Destroy(gameObject, 0.05f);
    }
}
