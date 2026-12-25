using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 地面をタイルで自動生成し、スクロールに合わせて流す
//
// 【仕組み】
//  ・GroundLayerSet の層ごとに Tilemap を1枚ずつ作り、重ねて描く
//  ・Grid ごと下へ流す。Gridのマス目の行番号＝「ワールドの行番号」なので、
//    スクロールしても配置（ノイズ）がつながったまま続く（無限生成）
//  ・カメラに映る範囲＋余白だけタイルを置き、画面の下へ出た行は消す
//  ・カメラが引いて（CameraAutoZoom）見える範囲が広がったら、その分を継ぎ足す
//
// 【使い方】
//  メニュー「Tools/地面タイル/シーンに地面タイルを追加」で自動セットアップできる。
//  StageData の groundLayerSet が設定されていればそれを、無ければ defaultLayerSet を使う。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class GroundTileGenerator : MonoBehaviour
{
    [Header("=== 参照 ===")]
    [Tooltip("未設定なら自動で探す")]
    public StageScrollManager stageScrollManager;

    [Tooltip("StageDataに地面設定が無い時に使う層構成")]
    public GroundLayerSet defaultLayerSet;

    [Tooltip("タイル地面を使う時に非表示にする旧背景（MidLayer・SideDecorationLayer など）")]
    public List<GameObject> legacyBackgrounds = new List<GameObject>();

    [Header("=== スクロール ===")]
    [Tooltip("ステージのスクロール速度に掛ける倍率\n旧背景（MidLayer）は0.25")]
    public float speedMultiplier = 0.25f;

    public enum ScrollSnapMode
    {
        None,        // 揃えない（一番なめらか。ドットがわずかにちらつくことがある）
        ScreenPixel, // 画面の1ピクセル単位（なめらか＋ちらつき軽減）
        ArtPixel     // 素材の1ドット単位（ドットはくっきりだが、遅いスクロールではカクつく）
    }

    [Tooltip("流れる位置を何単位に揃えるか\n" +
             "ScreenPixel：画面の1ピクセル単位（推奨）\n" +
             "ArtPixel：素材の1ドット単位。遅いスクロールだと数フレームに1回だけ動くのでカクつく\n" +
             "None：揃えない")]
    public ScrollSnapMode scrollSnap = ScrollSnapMode.ScreenPixel;

    [Tooltip("1ユニットあたりのピクセル数（素材のPPUと合わせる。ArtPixelで使う）")]
    public float pixelsPerUnit = 32f;

    [Header("=== 生成範囲 ===")]
    [Tooltip("1マスの大きさ（ユニット）。32px・PPU32なら1")]
    public float cellSize = 1f;

    [Tooltip("画面の外側に余分に置いておくマス数")]
    public int marginTiles = 2;

    [Header("=== 描画 ===")]
    public string sortingLayerName = "MidBackground";
    [Tooltip("1層目のOrder。2層目以降は+1ずつ")]
    public int baseSortingOrder = 0;

    [Header("=== 地上物 ===")]
    [Tooltip("シーンに GroundObjectPlacer が無い時、自動で付けて木・岩などを置く")]
    public bool autoAddObjectPlacer = true;

    [Tooltip("自動で付ける時に使う地上物セット（Resources からの相対パス）")]
    public string defaultObjectSetPath = "GroundData/Objects_Continent01_Forest";

    [Header("=== シード ===")]
    [Tooltip("ONにすると、プレイのたびに違う地形になる")]
    public bool randomizeSeedEachPlay = false;

    // 内部
    GroundLayerSet layerSet;
    Camera cam;
    Transform gridTransform;
    readonly List<Tilemap> tilemaps = new List<Tilemap>();
    readonly Dictionary<Sprite, Tile> tileCache = new Dictionary<Sprite, Tile>();
    readonly List<Vector2> noiseOffsets = new List<Vector2>();

    // 置き済みの行と、その行の列範囲（minCol, maxCol）
    readonly Dictionary<int, Vector2Int> filledRows = new Dictionary<int, Vector2Int>();
    readonly List<int> rowsToRemove = new List<int>();

    float scrollOffset;
    int seed;
    int lastEditVersion = -1;

    // 外から現在の層構成を読みたい場合に使う（地上物の配置などで利用予定）
    public GroundLayerSet LayerSet => layerSet;
    public float ScrollOffset => scrollOffset;

    // ★ 地面と一緒に流れるGrid。地上物（GroundObjectPlacer）はこの子に置く。
    //   層構成を作り直すとGridごと作り直されるので、参照が変わったら置き直すこと
    public Transform GridTransform => gridTransform;

    void Start()
    {
        cam = Camera.main;
        if (stageScrollManager == null)
            stageScrollManager = FindObjectOfType<StageScrollManager>();

        layerSet = ResolveLayerSet();
        if (layerSet == null)
        {
            Debug.LogWarning("GroundTileGenerator：GroundLayerSetが未設定のため、旧背景のまま進行します");
            enabled = false;
            return;
        }

        // ★ タイル地面を使うので、旧背景を隠す
        foreach (GameObject legacy in legacyBackgrounds)
            if (legacy != null) legacy.SetActive(false);

        seed = randomizeSeedEachPlay ? Random.Range(int.MinValue, int.MaxValue) : layerSet.seed;
        BuildTilemaps();

        // ★ ステージの決まった配置（0章の石板・柱・落ちている武器など）
        StageSetPieces.Spawn(gridTransform);

        // ★ 2026-12-01 背景の落ち着き：地面の上に薄い暗い幕（敵・飾り・地割れより下）
        BackgroundCalm.AddVeil(transform, BackgroundCalm.Strength);

        EnsureObjectPlacer();
    }

    // ★ 地上物の配置がシーンに無ければ自動で付ける（セットアップ漏れで木が出ないのを防ぐ）
    void EnsureObjectPlacer()
    {
        if (!autoAddObjectPlacer) return;
        if (GetComponent<GroundObjectPlacer>() != null) return;
        if (FindObjectOfType<GroundObjectPlacer>() != null) return;

        GroundObjectSet set = Resources.Load<GroundObjectSet>(defaultObjectSetPath);
        if (set == null)
        {
            Debug.LogWarning($"GroundTileGenerator：地上物セット Resources/{defaultObjectSetPath} が無いため、地上物は置きません");
            return;
        }

        GroundObjectPlacer placer = gameObject.AddComponent<GroundObjectPlacer>();
        placer.ground = this;
        placer.defaultObjectSet = set;
        Debug.Log("GroundTileGenerator：GroundObjectPlacer がシーンに無いため、自動で追加しました");
    }

    // StageDataの設定を優先し、無ければ既定の層構成を使う
    GroundLayerSet ResolveLayerSet()
    {
        if (GameManager.Instance != null &&
            GameManager.Instance.currentStageData != null &&
            GameManager.Instance.currentStageData.groundLayerSet != null)
            return GameManager.Instance.currentStageData.groundLayerSet;

        return defaultLayerSet;
    }

    // ★ 2026-12-01 背景の落ち着き（BackgroundCalm）：地面のタイルの色を落とす材質
    Material calmMaterial;
    Material decorMaterial;   // ★ 2026-12-21 下草・飾りの層（3 番目から）：遊ぶ所の中で薄くする（試し撮り）

    // 層の数だけTilemapを作り直す
    void BuildTilemaps()
    {
        if (calmMaterial == null) calmMaterial = BackgroundCalm.GroundMaterial(null, BackgroundCalm.Strength);
        if (gridTransform != null) Destroy(gridTransform.gameObject);
        tilemaps.Clear();
        filledRows.Clear();
        noiseOffsets.Clear();

        GameObject gridObj = new GameObject("GroundGrid");
        gridObj.transform.SetParent(transform, false);
        Grid grid = gridObj.AddComponent<Grid>();
        grid.cellSize = new Vector3(cellSize, cellSize, 0f);
        gridTransform = gridObj.transform;

        // ★ 2026-12-25 1 枚に描いた背景がある面は、タイルの層を作らずそれを流す（StageScenery）
        if (StageScenery.Active) StageScenery.Spawn(gridTransform);
        else for (int i = 0; i < layerSet.layers.Count; i++)
        {
            GroundLayerDef def = layerSet.layers[i];

            GameObject layerObj = new GameObject(
                string.IsNullOrEmpty(def.layerName) ? $"Layer{i}" : def.layerName);
            layerObj.transform.SetParent(gridTransform, false);

            Tilemap tilemap = layerObj.AddComponent<Tilemap>();
            tilemap.color = def.tint;

            TilemapRenderer renderer = layerObj.AddComponent<TilemapRenderer>();
            RenderLayers.Set(renderer, sortingLayerName);
            if (calmMaterial != null) renderer.sharedMaterial = calmMaterial;   // ★ 2026-12-01 背景の落ち着き
            if (calmMaterial != null && i >= 2 && BackgroundCalm.AreaOnly)
            {
                if (decorMaterial == null) { decorMaterial = new Material(calmMaterial); BackgroundCalm.ApplyDecorFade(decorMaterial, BackgroundCalm.DecorFadeTiles); }
                renderer.sharedMaterial = decorMaterial;
            }
            renderer.sortingOrder = baseSortingOrder + i;

            tilemaps.Add(tilemap);

            // ★ 層ごとにノイズの位置をずらす（同じ形の塊が重ならないように）
            System.Random rnd = new System.Random(seed + i * 7919);
            noiseOffsets.Add(new Vector2(
                (float)rnd.NextDouble() * 10000f + 1000f,
                (float)rnd.NextDouble() * 10000f + 1000f));
        }

        lastEditVersion = layerSet.EditVersion;
        ApplyScrollPosition();
    }

    void Update()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null || layerSet == null) return;

        // ★ Inspectorで層構成をいじったら、その場で作り直す（調整用）
        if (layerSet.EditVersion != lastEditVersion)
        {
            if (!randomizeSeedEachPlay) seed = layerSet.seed;
            BuildTilemaps();
        }

        if (stageScrollManager != null)
            scrollOffset += stageScrollManager.CurrentScrollSpeed
                            * speedMultiplier * Time.deltaTime;

        ApplyScrollPosition();
        UpdateVisibleTiles();
    }

    void ApplyScrollPosition()
    {
        if (gridTransform == null) return;

        float y = -scrollOffset;
        float unit = SnapUnit();
        if (unit > 0f)
            y = Mathf.Round(y / unit) * unit;

        gridTransform.localPosition = new Vector3(0f, y, 0f);
    }

    // 揃える単位（ワールド座標）。0なら揃えない
    float SnapUnit()
    {
        switch (scrollSnap)
        {
            case ScrollSnapMode.ArtPixel:
                return pixelsPerUnit > 0f ? 1f / pixelsPerUnit : 0f;

            case ScrollSnapMode.ScreenPixel:
                // ★ 画面の高さ（ピクセル）でカメラの映す高さを割る。
                //   ズームで変わるので毎フレーム計算する
                if (cam != null && cam.orthographic && cam.pixelHeight > 0)
                    return cam.orthographicSize * 2f / cam.pixelHeight;
                return 0f;

            default:
                return 0f;
        }
    }

    // ─── カメラに映る範囲のタイルを用意し、通り過ぎた行を消す ───
    void UpdateVisibleTiles()
    {
        float halfH = cam.orthographic ? cam.orthographicSize : 5f;
        float halfW = halfH * cam.aspect;
        Vector3 c = cam.transform.position;
        Vector3 origin = gridTransform.position;

        int minCol = Mathf.FloorToInt((c.x - halfW - origin.x) / cellSize) - marginTiles;
        int maxCol = Mathf.FloorToInt((c.x + halfW - origin.x) / cellSize) + marginTiles;
        int minRow = Mathf.FloorToInt((c.y - halfH - origin.y) / cellSize) - marginTiles;
        int maxRow = Mathf.FloorToInt((c.y + halfH - origin.y) / cellSize) + marginTiles;

        // 画面の下へ出た行を消す
        rowsToRemove.Clear();
        foreach (var pair in filledRows)
            if (pair.Key < minRow) rowsToRemove.Add(pair.Key);
        foreach (int row in rowsToRemove)
        {
            ClearCells(row, filledRows[row].x, filledRows[row].y);
            filledRows.Remove(row);
        }

        // 足りない行・列を置く
        for (int row = minRow; row <= maxRow; row++)
        {
            if (!filledRows.TryGetValue(row, out Vector2Int span))
            {
                FillCells(row, minCol, maxCol);
                filledRows[row] = new Vector2Int(minCol, maxCol);
                continue;
            }

            // ★ ズームアウトで横に広がった分だけ継ぎ足す
            if (minCol < span.x) FillCells(row, minCol, span.x - 1);
            if (maxCol > span.y) FillCells(row, span.y + 1, maxCol);
            if (minCol < span.x || maxCol > span.y)
                filledRows[row] = new Vector2Int(Mathf.Min(minCol, span.x), Mathf.Max(maxCol, span.y));
        }
    }

    void FillCells(int row, int fromCol, int toCol)
    {
        for (int i = 0; i < tilemaps.Count; i++)
        {
            GroundLayerDef def = layerSet.layers[i];
            if (def.sprites == null || def.sprites.Count == 0) continue;

            for (int col = fromCol; col <= toCol; col++)
                PlaceTile(i, def, col, row);
        }
    }

    void ClearCells(int row, int fromCol, int toCol)
    {
        foreach (Tilemap tilemap in tilemaps)
            for (int col = fromCol; col <= toCol; col++)
                tilemap.SetTile(new Vector3Int(col, row, 0), null);
    }

    // 1マス分：ノイズと密度で置くか決め、素材・回転・反転を選ぶ
    void PlaceTile(int layerIndex, GroundLayerDef def, int col, int row)
    {
        if (def.skipColumns && col >= def.skipColumnMin && col <= def.skipColumnMax) return;

        if (def.useNoise)
        {
            float n = SampleNoise(layerIndex, def, col, row);
            if (n < def.noiseMin || n > def.noiseMax) return;
        }

        if (def.density < 1f && Hash01(col, row, layerIndex, 0) >= def.density) return;

        int variant = def.IsPattern
            ? PatternIndex(def, layerIndex, col, row)
            : (int)(Hash(col, row, layerIndex, 1) % (uint)def.sprites.Count);
        Tile tile = GetTile(def.sprites[variant]);
        if (tile == null) return;

        Vector3Int pos = new Vector3Int(col, row, 0);
        Tilemap tilemap = tilemaps[layerIndex];
        tilemap.SetTile(pos, tile);

        // ★ 模様モードは並び順でつながっているので、回転・反転はしない
        if (!def.IsPattern && (def.randomRotate || def.randomFlip))
        {
            uint h = Hash(col, row, layerIndex, 2);
            float angle = def.randomRotate ? 90f * (h % 4) : 0f;
            float flipX = def.randomFlip && ((h >> 2) & 1) == 1 ? -1f : 1f;
            tilemap.SetTransformMatrix(pos, Matrix4x4.TRS(
                Vector3.zero, Quaternion.Euler(0f, 0f, angle), new Vector3(flipX, 1f, 1f)));
        }
    }

    // 模様モード：マスの位置から「模様の何行何列目か」を求める。
    // Tilemapの行は上向きに増えるが、spritesは上の行から並んでいるので上下を反転する
    int PatternIndex(GroundLayerDef def, int layerIndex, int col, int row)
    {
        int cols = def.patternColumns, rows = def.patternRows;
        int perSheet = cols * rows;
        int sheets = Mathf.Max(1, def.sprites.Count / perSheet);

        int sheet = 0;
        if (sheets > 1)
        {
            int blockX = Mathf.FloorToInt(col / (float)cols);
            int blockY = Mathf.FloorToInt(row / (float)rows);
            sheet = (int)(Hash(blockX, blockY, layerIndex, 3) % (uint)sheets);
        }

        int c = Mod(col, cols);
        int r = rows - 1 - Mod(row, rows);
        int index = sheet * perSheet + r * cols + c;
        return Mathf.Min(index, def.sprites.Count - 1);
    }

    static int Mod(int a, int n) => ((a % n) + n) % n;

    // 重ね合わせたパーリンノイズ（0〜1）
    float SampleNoise(int layerIndex, GroundLayerDef def, int col, int row)
    {
        Vector2 offset = noiseOffsets[layerIndex];
        float sum = 0f, amplitude = 1f, frequency = def.noiseScale, total = 0f;

        for (int o = 0; o < def.octaves; o++)
        {
            sum += Mathf.PerlinNoise(col * frequency + offset.x, row * frequency + offset.y) * amplitude;
            total += amplitude;
            amplitude *= 0.5f;
            frequency *= 2f;
        }
        return sum / total;
    }

    Tile GetTile(Sprite sprite)
    {
        if (sprite == null) return null;
        if (tileCache.TryGetValue(sprite, out Tile tile)) return tile;

        tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = sprite;
        // ★ 回転・反転をマスごとに付けられるよう、タイル側では固定しない
        tile.flags = TileFlags.None;
        tileCache[sprite] = tile;
        return tile;
    }

    // マスごとに決まった乱数（同じ場所なら毎回同じ値）
    uint Hash(int x, int y, int layer, int salt)
    {
        unchecked
        {
            uint h = (uint)seed * 374761393u
                   + (uint)x * 668265263u
                   + (uint)y * 2246822519u
                   + (uint)(layer * 31 + salt) * 3266489917u;
            h = (h ^ (h >> 13)) * 1274126177u;
            return h ^ (h >> 16);
        }
    }

    float Hash01(int x, int y, int layer, int salt)
        => (Hash(x, y, layer, salt) & 0xFFFFFF) / (float)0x1000000;

    void OnDestroy()
    {
        foreach (Tile tile in tileCache.Values)
            if (tile != null) Destroy(tile);
        tileCache.Clear();
    }
}
