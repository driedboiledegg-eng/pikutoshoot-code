using UnityEngine;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// 道の両端に視差スクロールする装飾帯を表示する
//
// 【前の作り】
//  左右2枚ずつを「装飾画像の縦の長さ（手入力20）」でループさせていた。
//  ところが実際の画像は 1024x1536px = 高さ15.36ユニットしかないため、
//  1枚ごとに約4.6ユニットのすき間が空いていた。
//  左右で流れる位置がずれると、片側だけ木があって片側は地面、
//  という不自然な見え方になっていた。
//
// 【新しい作り】
//  ・画像の高さを実測してすき間をなくす
//  ・カメラの高さに合わせて必要な枚数だけ並べる
//  ・右側は左右反転して、同じ絵の貼り付けに見えないようにする
//  ・1枚おきに上下反転して、同じ模様の繰り返しを目立たなくする
//  ・奥行きに合わせて少し暗く沈ませ、地面から浮かないようにする
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class SideDecorationLayer : MonoBehaviour
{
    [Header("=== スクロールマネージャー ===")]
    public StageScrollManager stageScrollManager;

    [Header("=== 装飾画像の縦の長さ ===")]
    [Tooltip("自動測定を切った時だけ使う")]
    public float decorationHeight = 20f;

    [Tooltip("画像の高さとカメラの大きさから自動で決める")]
    public bool autoFit = true;

    [Tooltip("一度に並べる最大枚数（片側）")]
    public int maxTilesPerSide = 6;

    [Header("=== 左右の配置X座標 ===")]
    [Tooltip("画面左端のX座標（マイナス値）")]
    public float leftX = -5.5f;

    [Tooltip("画面右端のX座標（プラス値）")]
    public float rightX = 5.5f;

    [Header("=== 見た目の調整 ===")]
    [Tooltip("右側を左右反転する（同じ絵の貼り付けに見えなくなる）")]
    public bool mirrorRightSide = true;

    [Tooltip("1枚おきに上下反転して、繰り返しを目立たなくする")]
    public bool alternateFlipY = true;

    [Tooltip("装飾の色味。少し暗く沈ませると地面になじむ")]
    public Color tint = new Color(0.82f, 0.86f, 0.84f, 1f);

    [Header("=== Sorting設定 ===")]
    public string sortingLayerName = "MidBackground";
    public int sortingOrder = 1;

    readonly List<Transform> leftTiles = new List<Transform>();
    readonly List<Transform> rightTiles = new List<Transform>();

    Sprite currentSprite;
    Camera cam;
    float speedMultiplier = 1.3f;
    float tileHeight = 1f;
    int activeCount;
    bool laidOut;
    bool isInitialized;

    // StageScrollManagerから呼んで初期化する
    public void Setup(
        Sprite decorationSprite,
        float speed,
        StageScrollManager manager)
    {
        stageScrollManager = manager;
        speedMultiplier = speed;

        if (decorationSprite == null)
        {
            // 装飾画像が無いステージは何もしない
            gameObject.SetActive(false);
            return;
        }

        gameObject.SetActive(true);
        cam = Camera.main;
        currentSprite = decorationSprite;

        Rebuild();
        isInitialized = true;
    }

    void Rebuild() => EnsureLayout(true);

    // ★ ズームのときは並べ直さず、足りない分だけ継ぎ足す。
    //   全枚を置き直すと流れていた位置が戻り、背景が跳ぶ。
    void EnsureLayout(bool force)
    {
        if (currentSprite == null) return;

        float height = autoFit
            ? currentSprite.bounds.size.y : decorationHeight;
        if (height <= 0.01f) return;

        bool heightChanged = !Mathf.Approximately(height, tileHeight);
        tileHeight = height;

        float cameraHeight = cam != null && cam.orthographic
            ? cam.orthographicSize * 2f : 10f;

        int needed = Mathf.Clamp(
            Mathf.CeilToInt(cameraHeight / tileHeight) + 2,
            2, maxTilesPerSide);

        bool full = force || heightChanged || !laidOut;

        FitSide(leftTiles, needed, leftX, false, full);
        FitSide(rightTiles, needed, rightX, mirrorRightSide, full);

        if (needed > activeCount || full) activeCount = needed;
        laidOut = true;
    }

    void FitSide(List<Transform> tiles, int needed, float x,
        bool mirror, bool full)
    {
        while (tiles.Count < needed)
            tiles.Add(CreateOne(tiles.Count, x));

        if (full)
        {
            for (int i = 0; i < tiles.Count; i++)
                tiles[i].gameObject.SetActive(i < needed);

            float cameraY = cam != null ? cam.transform.position.y : 0f;
            float cameraHalf = cam != null && cam.orthographic
                ? cam.orthographicSize : 5f;
            float bottom = cameraY - cameraHalf - tileHeight * 0.5f;

            for (int i = 0; i < needed; i++)
            {
                tiles[i].position = new Vector3(
                    x, bottom + i * tileHeight, tiles[i].position.z);
                Decorate(tiles[i], i, mirror);
            }
            return;
        }

        if (needed <= activeCount) return;

        float top = float.NegativeInfinity;
        for (int i = 0; i < activeCount && i < tiles.Count; i++)
            if (tiles[i].position.y > top) top = tiles[i].position.y;
        if (top == float.NegativeInfinity) top = 0f;

        for (int i = activeCount; i < needed; i++)
        {
            top += tileHeight;
            tiles[i].gameObject.SetActive(true);
            tiles[i].position = new Vector3(x, top, tiles[i].position.z);
            Decorate(tiles[i], i, mirror);
        }
    }

    void Decorate(Transform tile, int index, bool mirror)
    {
        SpriteRenderer sr = tile.GetComponent<SpriteRenderer>();
        if (sr == null) return;

        sr.sprite = currentSprite;
        sr.color = tint;
        sr.flipX = mirror;
        sr.flipY = alternateFlipY && (index % 2 == 1);
    }

    Transform CreateOne(int index, float x)
    {
        GameObject obj = new GameObject("Deco_" + index);
        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = new Vector3(x, 0f, 0f);

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = currentSprite;
        sr.sortingLayerName = sortingLayerName;
        sr.sortingOrder = sortingOrder;

        return obj.transform;
    }

    void Update()
    {
        if (!isInitialized) return;
        if (cam == null) cam = Camera.main;

        // カメラが引いたら枚数を足す（並べ直しはしない）
        EnsureLayout(false);

        if (stageScrollManager == null) return;

        float speed =
            stageScrollManager.CurrentScrollSpeed * speedMultiplier;
        float move = speed * Time.deltaTime;
        if (Mathf.Approximately(move, 0f)) return;

        Scroll(leftTiles, move);
        Scroll(rightTiles, move);
    }

    // 下へ流し、画面の下に出た1枚を上へ回す
    void Scroll(List<Transform> tiles, float move)
    {
        if (activeCount == 0) return;

        float total = tileHeight * activeCount;
        float cameraY = cam != null ? cam.transform.position.y : 0f;
        float cameraHalf = cam != null && cam.orthographic
            ? cam.orthographicSize : 5f;
        float limit = cameraY - cameraHalf - tileHeight;

        foreach (Transform tile in tiles)
        {
            if (!tile.gameObject.activeSelf) continue;

            Vector3 position = tile.position;
            position.y -= move;

            if (position.y + tileHeight * 0.5f < limit)
                position.y += total;

            tile.position = position;
        }
    }
}
