using UnityEngine;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 公転武器の軌道上に「魔法陣のリング」を描く
//
// ・WeaponBase.Start から自動で付く（enableOrbitRing）
// ・軌道の形（楕円・歳差）を武器から受け取って、そのままなぞる
// ・ルーン模様のテクスチャをコードで作り、ゆっくり流して回転して見せる
// ・同じ軌道を回る武器が複数あっても、リングは1本だけ表示する（重なって濃くならないように）
//
// 実行中に Hierarchy のプレイヤー直下「OrbitRing_～」を選ぶと、見た目を調整できる。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class OrbitRingRenderer : MonoBehaviour
{
    const int Segments = 72;

    [Header("=== 見た目 ===")]
    [Tooltip("リングの太さ（ユニット）")]
    public float width = 0.22f;

    [Tooltip("リングの濃さ")]
    [Range(0f, 1f)] public float alpha = 0.45f;

    [Tooltip("ルーン模様の細かさ（1ユニットあたりの繰り返し数）")]
    public float tilesPerUnit = 1.5f;

    [Tooltip("模様が流れる速さ（マイナスで逆回り）")]
    public float scrollSpeed = 0.25f;

    [Header("=== 描画順 ===")]
    public string sortingLayerName = "Shadow";
    public int sortingOrder = 10;

    static readonly List<OrbitRingRenderer> all = new List<OrbitRingRenderer>();
    static Texture2D runeTexture;

    WeaponBase weapon;
    Transform player;
    LineRenderer line;
    Color baseColor;
    readonly Vector3[] points = new Vector3[Segments];

    public static OrbitRingRenderer Attach(WeaponBase weapon, Transform player, Color color)
    {
        GameObject obj = new GameObject("OrbitRing_" + weapon.name);
        obj.transform.SetParent(player, false);

        OrbitRingRenderer ring = obj.AddComponent<OrbitRingRenderer>();
        ring.Init(weapon, player, color);
        return ring;
    }

    void Init(WeaponBase w, Transform p, Color color)
    {
        weapon = w;
        player = p;
        baseColor = color;

        line = gameObject.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.loop = true;
        line.positionCount = Segments;
        line.textureMode = LineTextureMode.Tile;
        line.numCornerVertices = 0;
        line.material = new Material(Shader.Find("Sprites/Default"))
        {
            mainTexture = GetRuneTexture()
        };
        line.sortingLayerName = sortingLayerName;
        line.sortingOrder = sortingOrder;
    }

    void OnEnable() => all.Add(this);
    void OnDisable() => all.Remove(this);

    void OnDestroy()
    {
        if (line != null && line.material != null)
            Destroy(line.material);
    }

    void LateUpdate()
    {
        // 武器が外された・破棄されたらリングも消す
        if (weapon == null || player == null)
        {
            Destroy(gameObject);
            return;
        }

        bool visible = weapon.gameObject.activeInHierarchy && !IsDuplicate();
        line.enabled = visible;
        if (!visible) return;

        Vector3 center = player.position;
        for (int i = 0; i < Segments; i++)
        {
            Vector2 offset = weapon.GetOrbitShapeOffset(360f * i / Segments);
            points[i] = new Vector3(center.x + offset.x, center.y + offset.y, center.z);
        }
        line.SetPositions(points);

        line.widthMultiplier = width;
        Color c = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);
        line.startColor = c;
        line.endColor = c;
        line.sortingLayerName = sortingLayerName;
        line.sortingOrder = sortingOrder;

        Material mat = line.material;
        mat.mainTextureScale = new Vector2(tilesPerUnit, 1f);
        mat.mainTextureOffset = new Vector2(
            Mathf.Repeat(mat.mainTextureOffset.x + scrollSpeed * Time.deltaTime, 1f), 0f);
    }

    // 自分より前に登録された、同じプレイヤー・ほぼ同じ軌道のリングがあれば重複とみなす
    bool IsDuplicate()
    {
        foreach (OrbitRingRenderer other in all)
        {
            if (other == this) return false;
            if (other.weapon == null || other.player != player) continue;
            if (!other.weapon.gameObject.activeInHierarchy) continue;

            if (SameShape(other.weapon)) return true;
        }
        return false;
    }

    bool SameShape(WeaponBase other)
    {
        // 3方向の位置を比べれば、半径・楕円・歳差の違いはほぼ見分けられる
        foreach (float angle in new[] { 0f, 60f, 120f })
        {
            if ((weapon.GetOrbitShapeOffset(angle) - other.GetOrbitShapeOffset(angle)).sqrMagnitude > 0.0025f)
                return false;
        }
        return true;
    }

    // ─── ルーン模様のテクスチャ（白。色はLineRendererの色で付ける）───
    //   中央に細い線、一定間隔で菱形と小さな点を並べる
    static Texture2D GetRuneTexture()
    {
        if (runeTexture != null) return runeTexture;

        const int w = 32, h = 16;
        runeTexture = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Repeat,
            name = "OrbitRuneTexture"
        };

        Color clear = new Color(1f, 1f, 1f, 0f);
        Color[] pixels = new Color[w * h];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = clear;

        void Set(int x, int y, float a)
        {
            if (x < 0 || x >= w || y < 0 || y >= h) return;
            int i = y * w + x;
            pixels[i] = new Color(1f, 1f, 1f, Mathf.Max(pixels[i].a, a));
        }

        // 外側・内側の細い線
        for (int x = 0; x < w; x++)
        {
            Set(x, 3, 0.55f);
            Set(x, 12, 0.55f);
        }

        // 菱形のルーン（中央）
        int cx = 8, cy = 7;
        for (int dy = -3; dy <= 3; dy++)
        {
            int half = 3 - Mathf.Abs(dy);
            for (int dx = -half; dx <= half; dx++)
                Set(cx + dx, cy + dy, Mathf.Abs(dx) == half ? 1f : 0.35f);
        }

        // 小さな点と短い線（菱形の間）
        Set(20, 7, 1f); Set(21, 7, 1f); Set(20, 8, 1f); Set(21, 8, 1f);
        for (int x = 25; x <= 29; x++) Set(x, 7, 0.8f);

        runeTexture.SetPixels(pixels);
        runeTexture.Apply();
        return runeTexture;
    }
}
