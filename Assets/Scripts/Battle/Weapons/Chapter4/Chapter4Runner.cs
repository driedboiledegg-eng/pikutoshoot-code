using System.Collections;
using UnityEngine;

// ★ 4章の武器の仕組みの、時間のかかる処理（引きずる・雷が跳ねる）を動かす係と、線の演出（2026-11-02）
//   武器や敵が途中で消えても止まらないよう、場面に1つだけ置く物で動かす
public class Chapter4Runner : MonoBehaviour
{
    static Chapter4Runner instance;
    static Material lineMaterial;

    static Chapter4Runner Get()
    {
        if (instance == null) instance = new GameObject("Chapter4Runner").AddComponent<Chapter4Runner>();
        return instance;
    }

    public static void Run(IEnumerator routine) => Get().StartCoroutine(routine);

    // まっすぐな線（鉤縄・杭）
    public static void Line(Vector3 from, Vector3 to, Color color, float width, float seconds)
    {
        LineRenderer lr = MakeLine(color, width, 2);
        lr.SetPosition(0, from);
        lr.SetPosition(1, to);
        Get().StartCoroutine(Fade(lr, color, seconds));
    }

    // ギザギザの雷
    public static void Bolt(Vector3 from, Vector3 to, Color color, float width = 0.06f)
    {
        const int n = 7;
        LineRenderer lr = MakeLine(color, width, n);
        Vector2 dir = to - from;
        Vector2 side = dir.sqrMagnitude > 0.0001f ? new Vector2(-dir.y, dir.x).normalized : Vector2.right;
        for (int i = 0; i < n; i++)
        {
            float k = i / (float)(n - 1);
            Vector3 p = Vector3.Lerp(from, to, k);
            if (i > 0 && i < n - 1) p += (Vector3)(side * Random.Range(-0.18f, 0.18f));
            lr.SetPosition(i, p);
        }
        SkillParticles.Burst(to, color, 5, 2f, 0.2f, 0.06f);
        Get().StartCoroutine(Fade(lr, color, 0.18f));
    }

    static LineRenderer MakeLine(Color color, float width, int points)
    {
        if (lineMaterial == null) lineMaterial = new Material(Shader.Find("Sprites/Default"));
        GameObject go = new GameObject("C4Line");
        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.material = lineMaterial;
        lr.positionCount = points;
        lr.startWidth = lr.endWidth = width;
        lr.startColor = lr.endColor = color;
        lr.useWorldSpace = true;
        RenderLayers.Set(lr, "Effect");
        lr.sortingOrder = 40;
        return lr;
    }

    static IEnumerator Fade(LineRenderer lr, Color color, float seconds)
    {
        float t = 0f;
        while (t < seconds && lr != null)
        {
            t += Time.deltaTime;
            Color c = color;
            c.a *= 1f - t / seconds;
            lr.startColor = lr.endColor = c;
            yield return null;
        }
        if (lr != null) Destroy(lr.gameObject);
    }
}
