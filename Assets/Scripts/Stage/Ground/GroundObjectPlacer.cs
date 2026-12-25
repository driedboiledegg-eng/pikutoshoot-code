using UnityEngine;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 地面の上に木・岩・倒木などを置き、地面と一緒に流す
//
// 【仕組み】
//  ・GroundTileGenerator の Grid の子に置くので、地面とまったく同じ動きで流れる
//  ・配置はマス目ごとにハッシュとノイズで決める（同じシードなら毎回同じ森になる）
//  ・ピボットは足元なので、Yソートで「手前（画面下）の物ほど前」に描かれる
//    → 敵と同じソーティングレイヤー（Enemy）に置き、木の裏に敵が隠れるようにする
//  ・画面の下へ出た物は回収して使い回す（プール）
//  ・彩度・明るさは Custom/SpriteColorAdjust シェーダーで下げ、敵より目立たせない
//
// 【使い方】
//  メニュー「Tools/地面タイル/シーンに地面タイルを追加」で、GroundTiles に自動で付く。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class GroundObjectPlacer : MonoBehaviour
{
    [Header("=== 参照 ===")]
    [Tooltip("未設定なら同じオブジェクトか、シーンから探す")]
    public GroundTileGenerator ground;

    [Tooltip("StageDataに地上物の設定が無い時に使う構成")]
    public GroundObjectSet defaultObjectSet;

    [Tooltip("彩度を下げるシェーダー（Custom/SpriteColorAdjust）")]
    public Shader colorAdjustShader;

    [Header("=== 描画 ===")]
    [Tooltip("敵と同じレイヤーにすると、Yソートで木の裏に敵が隠れる")]
    public string sortingLayerName = "Enemy";
    public int sortingOrder = 0;

    [Header("=== 生成範囲 ===")]
    [Tooltip("画面の下にこの距離（ユニット）まで残す\n" +
             "足元がピボットなので、一番背の高い物（巨木≒4）以上にする")]
    public float bottomMargin = 4.5f;

    [Tooltip("画面の左右にこの距離（ユニット）まで置く（物の横幅の半分以上）")]
    public float sideMargin = 2.5f;

    [Tooltip("配置を1ドット単位に揃える（地面タイルとドットの位置を合わせる）")]
    public float pixelsPerUnit = 32f;

    // 内部
    GroundObjectSet objectSet;
    Camera cam;
    Transform grid;
    Material material;
    int lastEditVersion = -1;
    Vector2 noiseOffset;

    readonly Dictionary<int, Vector2Int> filledRows = new Dictionary<int, Vector2Int>();
    readonly Dictionary<int, List<SpriteRenderer>> rowObjects = new Dictionary<int, List<SpriteRenderer>>();
    readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();
    readonly List<int> rowsToRemove = new List<int>();
    readonly List<GroundObjectEntry> eligible = new List<GroundObjectEntry>();

    void Start()
    {
        if (StageScenery.Active) { enabled = false; return; }   // ★ 2026-12-25 1 枚に描いた背景の面では、ばらまかない

        cam = Camera.main;
        if (ground == null) ground = GetComponent<GroundTileGenerator>();
        if (ground == null) ground = FindObjectOfType<GroundTileGenerator>();

        objectSet = ResolveObjectSet();
        if (objectSet == null || ground == null)
        {
            Debug.LogWarning("GroundObjectPlacer：GroundObjectSet か GroundTileGenerator が無いため、地上物を置きません");
            enabled = false;
            return;
        }

        if (colorAdjustShader == null) colorAdjustShader = objectSet.colorAdjustShader;
        if (colorAdjustShader == null) colorAdjustShader = Shader.Find("Custom/SpriteColorAdjust");
        if (colorAdjustShader != null)
            material = new Material(colorAdjustShader);
        else
            Debug.LogWarning("GroundObjectPlacer：Custom/SpriteColorAdjust が見つからないため、彩度は下げません");

        int kinds = objectSet.entries.FindAll(e => e.sprites != null && e.sprites.Count > 0).Count;
        Debug.Log($"GroundObjectPlacer：地上物の配置を開始（{objectSet.name}、{kinds}種類）");
    }

    GroundObjectSet ResolveObjectSet()
    {
        if (GameManager.Instance != null &&
            GameManager.Instance.currentStageData != null &&
            GameManager.Instance.currentStageData.groundObjectSet != null)
            return GameManager.Instance.currentStageData.groundObjectSet;

        return defaultObjectSet;
    }

    void LateUpdate()
    {
        if (cam == null) cam = Camera.main;
        Transform currentGrid = ground != null ? ground.GridTransform : null;
        if (cam == null || currentGrid == null) return;

        // ★ 地面が作り直された（Gridが変わった）／設定を変えた → 置き直す
        if (currentGrid != grid || objectSet.EditVersion != lastEditVersion)
            ResetAll(currentGrid);

        UpdateVisibleObjects();
        UpdateBossClearAndFade();
    }

    // ━━━ ★ 2026-11-02 ボスの Wave：真ん中（|x| < CenterClear）の地上物を消す。敵に重なる地上物は薄くして、敵をタップしやすく ━━━
    const float CenterClear = 2.2f;
    const float FadeAlpha = 0.35f;
    StageScrollManager scroll;
    float bossCheckAt;
    bool bossWave;

    static bool IsBossWave(WaveData w)
    {
        if (w == null || w.enemyEntries == null) return false;
        foreach (EnemySpawnEntry e in w.enemyEntries)
        {
            EnemyController ec = e != null && e.enemyPrefab != null ? e.enemyPrefab.GetComponent<EnemyController>() : null;
            EnemyClass c = ec != null && ec.profile != null ? ec.profile.enemyClass : EnemyClass.C;
            if (Threat.IsBoss(c)) return true;   // ★ 2026-12-25 ボス（SSS・S・A）の波だけ
        }
        return false;
    }

    void UpdateBossClearAndFade()
    {
        if (Time.unscaledTime >= bossCheckAt)
        {
            bossCheckAt = Time.unscaledTime + 0.5f;
            if (scroll == null) scroll = FindObjectOfType<StageScrollManager>();
            bossWave = scroll != null && IsBossWave(scroll.CurrentWave);
        }
        List<EnemyController> enemies = EnemyController.Active;
        foreach (List<SpriteRenderer> list in rowObjects.Values)
        {
            foreach (SpriteRenderer sr in list)
            {
                if (sr == null) continue;
                bool hide = bossWave && Mathf.Abs(sr.transform.localPosition.x) < CenterClear;
                if (sr.enabled == hide) sr.enabled = !hide;
                if (hide) continue;
                // 敵の立ち位置が地上物の絵の中にあれば薄くする
                Bounds b = sr.bounds;
                b.Expand(new Vector3(0.3f, 0.3f, 10f));
                bool covered = false;
                for (int i = 0; i < enemies.Count && !covered; i++)
                {
                    EnemyController e = enemies[i];
                    if (e != null && !e.IsDeadNow && b.Contains(new Vector3(e.transform.position.x, e.transform.position.y, b.center.z))) covered = true;
                }
                float a = covered ? FadeAlpha : 1f;
                if (!Mathf.Approximately(sr.color.a, a)) sr.color = new Color(sr.color.r, sr.color.g, sr.color.b, a);
            }
        }
    }

    void ResetAll(Transform newGrid)
    {
        // 古いGridの子は、Gridと一緒に破棄されている場合がある
        foreach (List<SpriteRenderer> list in rowObjects.Values)
            foreach (SpriteRenderer sr in list)
                Release(sr);

        rowObjects.Clear();
        filledRows.Clear();

        grid = newGrid;
        lastEditVersion = objectSet.EditVersion;

        System.Random rnd = new System.Random(objectSet.seed);
        noiseOffset = new Vector2((float)rnd.NextDouble() * 10000f + 1000f,
                                  (float)rnd.NextDouble() * 10000f + 1000f);

        if (material != null)
        {
            // ★ 2026-12-01 背景の落ち着き（BackgroundCalm）：飾りの色をさらに落とす
            float k = BackgroundCalm.Strength;
            material.SetFloat("_Saturation", BackgroundCalm.ObjectSat(objectSet.saturation, k));
            material.SetFloat("_Brightness", BackgroundCalm.ObjectBright(objectSet.brightness, k));
            BackgroundCalm.ApplyReadability(material);   // ★ 2026-12-21 明暗の差・細かさ
            BackgroundCalm.ApplyDecorFade(material, BackgroundCalm.DecorFadeObjects);
        }
    }

    // ─── カメラに映る範囲（＋余白）のマスに物を置き、通り過ぎた行を回収する ───
    void UpdateVisibleObjects()
    {
        float cell = objectSet.cellSize;
        float halfH = cam.orthographic ? cam.orthographicSize : 5f;
        float halfW = halfH * cam.aspect;
        Vector3 c = cam.transform.position;

        // Gridのローカル座標に直す（Gridは下へ流れている）
        Vector3 bottomLeft = grid.InverseTransformPoint(new Vector3(c.x - halfW - sideMargin, c.y - halfH - bottomMargin, 0f));
        Vector3 topRight = grid.InverseTransformPoint(new Vector3(c.x + halfW + sideMargin, c.y + halfH, 0f));

        int minCol = Mathf.FloorToInt(bottomLeft.x / cell);
        int maxCol = Mathf.FloorToInt(topRight.x / cell);
        int minRow = Mathf.FloorToInt(bottomLeft.y / cell);
        // 足元が画面の上端より上なら絵は丸ごと画面外なので、上端の1マス先まで置けば足りる
        int maxRow = Mathf.FloorToInt(topRight.y / cell) + 1;

        rowsToRemove.Clear();
        foreach (int row in filledRows.Keys)
            if (row < minRow) rowsToRemove.Add(row);
        foreach (int row in rowsToRemove)
        {
            if (rowObjects.TryGetValue(row, out List<SpriteRenderer> list))
            {
                foreach (SpriteRenderer sr in list) Release(sr);
                rowObjects.Remove(row);
            }
            filledRows.Remove(row);
        }

        for (int row = minRow; row <= maxRow; row++)
        {
            if (!filledRows.TryGetValue(row, out Vector2Int span))
            {
                for (int col = minCol; col <= maxCol; col++) PlaceCell(col, row);
                filledRows[row] = new Vector2Int(minCol, maxCol);
                continue;
            }

            // ★ ズームアウトで横に広がった分だけ継ぎ足す
            for (int col = minCol; col < span.x; col++) PlaceCell(col, row);
            for (int col = span.y + 1; col <= maxCol; col++) PlaceCell(col, row);
            if (minCol < span.x || maxCol > span.y)
                filledRows[row] = new Vector2Int(Mathf.Min(minCol, span.x), Mathf.Max(maxCol, span.y));
        }
    }

    // 1マス分：置くか → 位置 → 種類 → 見た目 の順に決める
    void PlaceCell(int col, int row)
    {
        if (Hash01(col, row, 0) >= objectSet.density) return;
        if (bossWave && Mathf.Abs((col + 0.5f) * objectSet.cellSize) < CenterClear) return;   // ★ ボスの Wave では真ん中に置かない

        float cell = objectSet.cellSize;
        float jitter = objectSet.jitter;
        float x = (col + 0.5f + (Hash01(col, row, 1) - 0.5f) * jitter) * cell;
        float y = (row + 0.5f + (Hash01(col, row, 2) - 0.5f) * jitter) * cell;

        float noise = Mathf.PerlinNoise(x * objectSet.noiseScale + noiseOffset.x,
                                        y * objectSet.noiseScale + noiseOffset.y);

        // この場所に置ける種類だけを候補にして、重みで選ぶ
        eligible.Clear();
        float total = 0f;
        foreach (GroundObjectEntry e in objectSet.entries)
        {
            if (e.sprites == null || e.sprites.Count == 0 || e.weight <= 0f) continue;
            if (Mathf.Abs(x) < e.minDistanceFromCenter) continue;
            if (noise < e.noiseMin || noise > e.noiseMax) continue;
            eligible.Add(e);
            total += e.weight;
        }
        if (eligible.Count == 0) return;

        float pick = Hash01(col, row, 3) * total;
        GroundObjectEntry entry = eligible[eligible.Count - 1];
        foreach (GroundObjectEntry e in eligible)
        {
            pick -= e.weight;
            if (pick <= 0f) { entry = e; break; }
        }

        uint h = Hash(col, row, 4);
        Sprite sprite = entry.sprites[(int)(h % (uint)entry.sprites.Count)];
        bool flip = entry.randomFlip && ((h >> 8) & 1) == 1;
        float scale = Mathf.Lerp(entry.scaleRange.x, entry.scaleRange.y, Hash01(col, row, 5));

        // ★ 地面タイルとドットの位置を揃える
        if (pixelsPerUnit > 0f)
        {
            x = Mathf.Round(x * pixelsPerUnit) / pixelsPerUnit;
            y = Mathf.Round(y * pixelsPerUnit) / pixelsPerUnit;
        }

        SpriteRenderer sr = Acquire();
        sr.transform.SetParent(grid, false);
        sr.transform.localPosition = new Vector3(x, y, 0f);
        sr.transform.localScale = new Vector3(scale, scale, 1f);
        sr.sprite = sprite;
        sr.flipX = flip;
        RenderLayers.Set(sr, sortingLayerName);
        sr.sortingOrder = sortingOrder;
        if (material != null) sr.sharedMaterial = material;
        sr.gameObject.name = entry.name;
        sr.color = Color.white; sr.enabled = true;
        sr.gameObject.SetActive(true);

        if (!rowObjects.TryGetValue(row, out List<SpriteRenderer> list))
        {
            list = new List<SpriteRenderer>();
            rowObjects[row] = list;
        }
        list.Add(sr);
    }

    SpriteRenderer Acquire()
    {
        while (pool.Count > 0)
        {
            SpriteRenderer pooled = pool.Pop();
            if (pooled != null) return pooled;
        }
        GameObject obj = new GameObject("GroundObject");
        return obj.AddComponent<SpriteRenderer>();
    }

    void Release(SpriteRenderer sr)
    {
        // Gridと一緒に破棄されたものは使い回せない
        if (sr == null) return;
        sr.gameObject.SetActive(false);
        sr.transform.SetParent(transform, false);
        pool.Push(sr);
    }

    uint Hash(int x, int y, int salt)
    {
        unchecked
        {
            uint h = (uint)objectSet.seed * 374761393u
                   + (uint)x * 668265263u
                   + (uint)y * 2246822519u
                   + (uint)salt * 3266489917u;
            h = (h ^ (h >> 13)) * 1274126177u;
            return h ^ (h >> 16);
        }
    }

    float Hash01(int x, int y, int salt)
        => (Hash(x, y, salt) & 0xFFFFFF) / (float)0x1000000;

    void OnDestroy()
    {
        if (material != null) Destroy(material);
    }
}
