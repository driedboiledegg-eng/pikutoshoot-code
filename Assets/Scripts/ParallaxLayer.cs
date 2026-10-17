using UnityEngine;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// 視差スクロール用の1レイヤー分のスクリプト
//
// 【前の作り】
//  背景を2枚だけ使い、「背景の縦の長さ」を手入力でループさせていた。
//  そのため問題が2つあった。
//   ① 2枚ぶんしか無いので、カメラが引くと上下が足りなくなる
//   ② 手入力の長さと実際の画像の高さがずれていると、継ぎ目が出る
//      （例：入力11に対し、森の背景は11.33、深い森は7.17）
//
// 【新しい作り】
//  画像の実際の高さを測り、カメラの高さに合わせて必要な枚数だけ
//  自動で並べる。下へ出た1枚を上へ回していく（終わりのない帯）。
//  ステージごとに画像が変わっても、その場で測り直す。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class ParallaxLayer : MonoBehaviour
{
    [Header("スクロールマネージャー")]
    public StageScrollManager stageScrollManager;

    [Header("このレイヤーのスクロール速度倍率")]
    [Tooltip("1.0=通常速度、0.2=ゆっくり（遠景）、1.5=速い（近景）")]
    public float speedMultiplier = 1f;

    [Header("背景の縦の長さ")]
    [Tooltip("自動測定を切った時だけ使う")]
    public float backgroundHeight = 20f;

    [Tooltip("画像の高さとカメラの大きさから自動で決める")]
    public bool autoFit = true;

    [Tooltip("一度に並べる最大枚数（増えすぎ防止）")]
    public int maxTiles = 8;

    readonly List<Transform> tiles = new List<Transform>();
    Camera cam;

    float tileHeight = 1f;
    Sprite lastSprite;
    int activeCount;
    bool laidOut;

    void Start()
    {
        cam = Camera.main;
        CollectTiles();
        Rebuild();
    }

    // 直下の背景スプライトを集める
    void CollectTiles()
    {
        tiles.Clear();

        foreach (Transform child in transform)
        {
            if (child.GetComponent<SpriteRenderer>() == null) continue;
            tiles.Add(child);
        }
    }

    SpriteRenderer SourceRenderer()
    {
        if (tiles.Count == 0) return null;
        return tiles[0].GetComponent<SpriteRenderer>();
    }

    void Rebuild() => EnsureLayout(true);

    // ★ 枚数を合わせる。
    //
    //   以前はズームのたびに全枚を並べ直していたため、
    //   流れていた位置がリセットされて背景がカクッと跳んでいた。
    //   今ある帯はそのままにして、足りない分だけ上へ継ぎ足す。
    void EnsureLayout(bool force)
    {
        SpriteRenderer source = SourceRenderer();
        if (source == null || source.sprite == null) return;

        float height = autoFit
            ? source.sprite.bounds.size.y
                * Mathf.Abs(source.transform.lossyScale.y)
            : backgroundHeight;

        if (height <= 0.01f) return;

        bool heightChanged = !Mathf.Approximately(height, tileHeight);
        tileHeight = height;
        lastSprite = source.sprite;

        float cameraHeight = cam != null && cam.orthographic
            ? cam.orthographicSize * 2f : 10f;

        // 画面の高さぶん ＋ 上下に1枚ずつの余裕
        int needed = Mathf.Clamp(
            Mathf.CeilToInt(cameraHeight / tileHeight) + 2, 2, maxTiles);

        while (tiles.Count < needed) AddTile(source);

        // ─── 初回・画像差し替え時だけ、下から順に並べ直す ───
        if (force || heightChanged || !laidOut)
        {
            for (int i = 0; i < tiles.Count; i++)
                tiles[i].gameObject.SetActive(i < needed);

            float cameraY = cam != null ? cam.transform.position.y : 0f;
            float bottom = cameraY - cameraHeight * 0.5f - tileHeight * 0.5f;

            for (int i = 0; i < needed; i++)
            {
                Transform tile = tiles[i];
                tile.position = new Vector3(
                    tile.position.x, bottom + i * tileHeight, tile.position.z);
            }

            activeCount = needed;
            laidOut = true;
            return;
        }

        // ─── 足りない分だけ、今の帯の一番上へ継ぎ足す ───
        if (needed <= activeCount) return;

        float top = HighestActiveY();

        for (int i = activeCount; i < needed; i++)
        {
            top += tileHeight;
            tiles[i].gameObject.SetActive(true);
            tiles[i].position = new Vector3(
                tiles[i].position.x, top, tiles[i].position.z);
        }

        activeCount = needed;
    }

    float HighestActiveY()
    {
        float top = float.NegativeInfinity;

        for (int i = 0; i < activeCount && i < tiles.Count; i++)
            if (tiles[i].position.y > top) top = tiles[i].position.y;

        return top == float.NegativeInfinity ? 0f : top;
    }

    void AddTile(SpriteRenderer source)
    {
        GameObject obj = new GameObject("BGTile_" + tiles.Count);
        obj.transform.SetParent(transform, false);
        obj.transform.localScale = source.transform.localScale;
        obj.transform.localPosition =
            new Vector3(source.transform.localPosition.x, 0f,
                        source.transform.localPosition.z);

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = source.sprite;
        sr.color = source.color;
        RenderLayers.Set(sr, RenderLayers.Get(source));
        sr.sortingOrder = source.sortingOrder;

        tiles.Add(obj.transform);
    }

    void Update()
    {
        if (cam == null) cam = Camera.main;

        // 画像が差し替わった／カメラの大きさが変わったら組み直す
        SpriteRenderer source = SourceRenderer();
        if (source == null) return;

        if (source.sprite != lastSprite)
        {
            SyncSprites(source);
            EnsureLayout(true);
        }
        else
        {
            // 枚数が足りなければ継ぎ足すだけ（並べ直さない）
            EnsureLayout(false);
        }

        if (stageScrollManager == null) return;

        float speed =
            stageScrollManager.CurrentScrollSpeed * speedMultiplier;
        float move = speed * Time.deltaTime;
        if (Mathf.Approximately(move, 0f)) return;

        Scroll(move);
    }

    // ステージで絵が変わった時、増やした分にも反映する
    void SyncSprites(SpriteRenderer source)
    {
        foreach (Transform tile in tiles)
        {
            SpriteRenderer sr = tile.GetComponent<SpriteRenderer>();
            if (sr != null) sr.sprite = source.sprite;
        }
    }

    // 下へ流し、画面の下に出た1枚を上へ回す
    void Scroll(float move)
    {
        if (activeCount == 0) return;

        float total = tileHeight * activeCount;
        float cameraY = cam != null ? cam.transform.position.y : 0f;
        float cameraHalf = cam != null && cam.orthographic
            ? cam.orthographicSize : 5f;

        // 画面の下端より、さらに1枚ぶん下へ出たら回す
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
