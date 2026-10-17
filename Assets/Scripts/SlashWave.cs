using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 斬撃の波：近接武器が届かない距離を埋める、短く飛ぶ三日月形の波
//
// 敵の近接攻撃で、武器を体から伸ばせる距離（EnemyVisualSettings.meleeMaxReach）より目標が遠い時に、
// 振った武器の位置から目標へ飛ばす。届いた瞬間に onArrive（ダメージと火花）を呼ぶ。
// 目標が動いても追いかける（短い時間なので外れない）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class SlashWave : MonoBehaviour
{
    const float Speed = 9f;            // ユニット/秒
    const float MaxTime = 0.35f;       // これ以上かかる時は、その時点で届いたことにする
    const float Width = 0.42f;         // 波の幅（ユニット）

    System.Func<Vector3> target;
    System.Action onArrive;
    SpriteRenderer sr;
    float time;
    Color color;

    public static void Fire(Vector3 from, System.Func<Vector3> target, Color color, System.Action onArrive)
    {
        GameObject obj = new GameObject("SlashWave");
        obj.transform.position = from;
        SlashWave wave = obj.AddComponent<SlashWave>();
        wave.target = target;
        wave.onArrive = onArrive;
        wave.color = color;

        wave.sr = obj.AddComponent<SpriteRenderer>();
        wave.sr.sprite = CrescentSprite();
        wave.sr.sortingLayerName = "Effect";
        wave.sr.sortingOrder = 35;
        wave.sr.color = color;
        wave.Face();
    }

    void Update()
    {
        time += Time.deltaTime;
        Vector3 goal = SafeTarget();
        Vector3 to = goal - transform.position;
        float step = Speed * Time.deltaTime;

        if (to.magnitude <= step || time >= MaxTime)
        {
            transform.position = goal;
            // ★ 先に消してから呼ぶ（呼んだ先でエラーが起きても、波が残って毎フレーム当たり続けないように）
            System.Action arrive = onArrive;
            onArrive = null;
            Destroy(gameObject);
            arrive?.Invoke();
            return;
        }

        transform.position += to.normalized * step;
        Face();

        // 少しずつ広がりながら、最初はくっきり、だんだん薄く
        float k = Mathf.Clamp01(time / 0.2f);
        float w = Width * Mathf.Lerp(0.8f, 1.15f, k);
        float size = Mathf.Max(sr.sprite.bounds.size.x, 0.01f);
        transform.localScale = new Vector3(w / size * 0.55f, w / size, 1f);
        sr.color = new Color(color.r, color.g, color.b, color.a * Mathf.Lerp(1f, 0.6f, k));
    }

    // 目標の位置。読めなければ（目標が消えた等）、今の位置で届いたことにする
    Vector3 SafeTarget()
    {
        if (target == null) return transform.position;
        try { return target(); }
        catch (System.Exception) { target = null; return transform.position; }
    }

    // 三日月のふくらみを進む向きへ
    void Face()
    {
        Vector3 goal = target != null ? SafeTarget() : transform.position + Vector3.up;
        Vector2 d = goal - transform.position;
        if (d.sqrMagnitude < 0.0001f) return;
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
    }

    // 三日月形（右へふくらむ）。白。色は使う側で付ける
    static Sprite crescent;
    static Sprite CrescentSprite()
    {
        if (crescent != null) return crescent;
        const int size = 48;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            name = "SlashWave"
        };
        Color[] px = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x + 0.5f) / size - 0.5f, (y + 0.5f) / size - 0.5f) * 2f;
                float outer = 1f - p.magnitude;                                    // 外の円の内側
                float inner = (p - new Vector2(-0.45f, 0f)).magnitude - 0.85f;     // 左にずらした円の外側
                float a = Mathf.Clamp01(outer * 6f) * Mathf.Clamp01(inner * 6f);
                a *= Mathf.Clamp01(1f - Mathf.Abs(p.y) * 0.9f);                     // 先端ほど細く薄く
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        tex.SetPixels(px);
        tex.Apply();
        crescent = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return crescent;
    }
}
