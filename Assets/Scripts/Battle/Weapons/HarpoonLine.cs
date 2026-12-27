using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-27 漁師の銛の綱（漁師の銛＝当てた相手を引き寄せる武器。自機は動かないので、銛の方をたぐり戻して見せる）
//   投げる → 綱が走る → 当たる・弾かれると綱が張る → 3 回たぐって、銛が手に戻る（手繰りの刻みは FisherFigure.Hauled と同じ）
//   見た目だけ。戻ってくる銛に当たりは無い（赤い布の付いた先は、向こうを向いたまま引きずられる）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
[DefaultExecutionOrder(110)]
public class HarpoonLine : MonoBehaviour
{
    CodeShot shot; EnemyController owner; SpriteRenderer look; LineRenderer line, edge; Vector3 at, from; float angle, taut, gone, lateFor; bool back;
    static Material plain;
    const int N = 13;

    public static void Begin(CodeShot shot, EnemyController owner)
    {
        HarpoonLine h = new GameObject("HarpoonLine").AddComponent<HarpoonLine>(); h.shot = shot; h.owner = owner; h.at = shot.transform.position;
        SpriteRenderer s = shot.GetComponentInChildren<SpriteRenderer>();
        h.edge = h.Make(s, 3.2f / 48f, new Color(0.1f, 0.08f, 0.09f), -2); h.line = h.Make(s, 1.6f / 48f, new Color(0.62f, 0.52f, 0.37f), -1);
        h.look = new GameObject("Harpoon").AddComponent<SpriteRenderer>(); h.look.transform.SetParent(h.transform, false); h.look.sortingLayerID = s.sortingLayerID; h.look.sortingOrder = s.sortingOrder; h.look.enabled = false;
        h.LateUpdate();
    }
    LineRenderer Make(SpriteRenderer s, float w, Color c, int order)
    {
        if (plain == null) plain = new Material(Shader.Find("Sprites/Default"));
        LineRenderer l = new GameObject("Rope").AddComponent<LineRenderer>(); l.transform.SetParent(transform, false); l.sharedMaterial = plain; l.useWorldSpace = true; l.positionCount = N; l.widthMultiplier = w; l.startColor = l.endColor = c; l.sortingLayerID = s.sortingLayerID; l.sortingOrder = s.sortingOrder + order; return l;
    }

    void LateUpdate()
    {
        bool alive = owner != null && !owner.IsDeadNow;
        if (!alive) { gone += Time.deltaTime / 0.35f; if (gone >= 1f) { Destroy(gameObject); return; } }   // 漁師が倒れた：綱がゆるんで消える
        Vector3 hand = alive ? CodeFigureView.MuzzleOf(owner, owner.transform.position) : hold; hold = hand;
        if (!back)
        {
            if (shot != null && !shot.Fallen) { at = shot.transform.position; angle = shot.Angle; }
            else { back = true; from = at; look.enabled = true; }
        }
        if (back && alive)
        {
            float k = owner.FolkReload;
            if (k >= 0f) { hauling = true; float q = (float)FisherFigure.Hauled(k); at = Vector3.Lerp(from, hand, q); taut = Mathf.MoveTowards(taut, 1f, Time.deltaTime * 8f); if (k >= 0.9f) { Destroy(gameObject); return; } }
            else if (hauling || (lateFor += Time.deltaTime) > 3f) { Destroy(gameObject); return; }   // たぐり終わった・何かで止められた
            Vector2 d = at - hand; if (d.sqrMagnitude > 0.04f) angle = Mathf.MoveTowardsAngle(angle, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, 240f * Time.deltaTime);
        }
        look.sprite = CodeShot.HarpoonFrame(angle); look.transform.position = new Vector3(Mathf.Round(at.x * 48f) / 48f, Mathf.Round(at.y * 48f) / 48f, at.z);
        Vector3 tail = at - Quaternion.Euler(0f, 0f, angle) * Vector3.right * (25f / 48f);
        float sag = back ? Mathf.Lerp(0.26f, 0.03f, taut) : 0.12f, a = 1f - Mathf.Clamp01(gone);
        for (int i = 0; i < N; i++)
        {
            float u = i / (N - 1f); Vector3 p = Vector3.Lerp(hand, tail, u) + Vector3.down * sag * Mathf.Sin(u * Mathf.PI) + (back ? Vector3.zero : Vector3.right * 0.05f * Mathf.Sin(u * 9f + Time.time * 26f) * Mathf.Sin(u * Mathf.PI));
            line.SetPosition(i, p); edge.SetPosition(i, p);
        }
        Color c = line.startColor; c.a = a; line.startColor = line.endColor = c; c = edge.startColor; c.a = a * 0.8f; edge.startColor = edge.endColor = c; look.color = new Color(1f, 1f, 1f, a);
    }
    Vector3 hold; bool hauling;
}
