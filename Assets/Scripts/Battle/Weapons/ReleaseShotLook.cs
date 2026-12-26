using UnityEngine;

// ★ 2026-12-26 溜め撃ちの弾の見た目：弾の形の金の光が、長い尾になって残る（見た目だけ）
public class ReleaseShotLook : MonoBehaviour
{
    const int Count = 16;
    const float Gap = 0.16f, Life = 0.22f;
    static readonly Color Gold = new Color(1f, 0.74f, 0.32f, 1f);
    static Material light;
    SpriteRenderer sr;
    readonly SpriteRenderer[] tail = new SpriteRenderer[Count];
    readonly float[] left = new float[Count];
    int next;
    Vector3 last;

    public static void Attach(GameObject proj)
    {
        SpriteRenderer s = proj != null ? proj.GetComponentInChildren<SpriteRenderer>() : null;
        if (s == null || proj.GetComponent<ReleaseShotLook>() != null) return;
        ReleaseShotLook l = proj.AddComponent<ReleaseShotLook>();
        l.sr = s; l.last = proj.transform.position;
        if (light == null) light = new Material(Resources.Load<Shader>("Scenery/LampLight"));
    }

    void LateUpdate()
    {
        if (sr == null) return;
        for (int i = 0; i < Count; i++)
        {
            if (left[i] <= 0f || tail[i] == null) continue;
            left[i] -= Time.deltaTime / Life;
            tail[i].enabled = left[i] > 0f;
            tail[i].color = SkillFx.A(Gold, 0.45f * Mathf.Max(0f, left[i]));
        }
        Vector3 to = transform.position;
        float move = (to - last).magnitude;
        int n = Mathf.Min(8, Mathf.FloorToInt(move / Gap));
        for (int i = 1; i <= n; i++) Drop(Vector3.Lerp(last, to, i / (float)n), i / (float)n);
        if (n > 0) last = to;
    }

    void Drop(Vector3 at, float fresh)
    {
        SpriteRenderer t = tail[next];
        if (t == null)
        {
            t = tail[next] = new GameObject("ReleaseShotTail").AddComponent<SpriteRenderer>();
            t.sharedMaterial = light;
        }
        t.sprite = sr.sprite; t.flipX = sr.flipX; t.flipY = sr.flipY;
        t.sortingLayerID = sr.sortingLayerID; t.sortingOrder = sr.sortingOrder - 1;
        t.transform.SetPositionAndRotation(at, sr.transform.rotation);
        t.transform.localScale = Vector3.Scale(sr.transform.lossyScale, new Vector3(1.6f, 1.15f, 1f));
        left[next] = 0.85f + 0.15f * fresh;
        t.color = SkillFx.A(Gold, 0.45f * left[next]);
        t.enabled = true;
        next = (next + 1) % Count;
    }

    void OnDestroy()
    {
        foreach (SpriteRenderer t in tail) if (t != null) Destroy(t.gameObject, 0.02f);
    }
}
