using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ステージの決まった場所に、物と落ちている武器を置く（StageData.setPieces / weaponPickups）
//
// 置く場所は「プレイヤーの開始位置からの距離」。地面（GroundTileGenerator のGrid）の子にするので、
// 地面と一緒に流れて、画面の下へ出たら消える。
// GroundTileGenerator が地面を作った直後に呼ぶ。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class StageSetPieces : MonoBehaviour
{
    // 地上物（柱など）は GroundObjectPlacer と同じ描画順（Yソート）。平らな物は地面の上
    const string ObjectLayer = "Enemy";
    const string FloorLayer = "MidBackground";
    const int FloorOrder = 20;

    Transform grid;
    Camera cam;

    public static void Spawn(Transform grid)
    {
        StageData stage = GameManager.Instance != null ? GameManager.Instance.currentStageData : null;
        if (stage == null || grid == null) return;
        if (stage.setPieces.Count == 0 && stage.weaponPickups.Count == 0) return;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        Vector3 origin = player != null ? player.transform.position : Vector3.zero;

        GameObject root = new GameObject("StageSetPieces");
        root.transform.SetParent(grid, false);
        StageSetPieces pieces = root.AddComponent<StageSetPieces>();
        pieces.grid = grid;

        foreach (StageSetPiece p in stage.setPieces)
        {
            if (p.sprite == null || StageScenery.Active) continue;   // ★ 2026-12-25 1 枚に描いた背景の面では、置き物も絵の中
            SpriteRenderer sr = pieces.Place(p.sprite.name, p.sprite, origin + (Vector3)p.position, p.scale);
            sr.flipX = p.flipX;
            RenderLayers.Set(sr, p.onFloor ? FloorLayer : ObjectLayer);
            sr.sortingOrder = p.onFloor ? FloorOrder : 0;
            Material calm = BackgroundCalm.SetPieceMaterial();   // ★ 2026-12-21 置き物も背景として（docs/BACKGROUND_READABILITY_PLAN.md 案 A）
            if (calm != null) sr.sharedMaterial = calm;
            if (!p.onFloor) pieces.PlaceOver(p, sr);
        }

        foreach (StageWeaponPickup w in stage.weaponPickups)
        {
            if (w.weapon == null) continue;
            Sprite drawn = WeaponLook.Picture(w.weapon), icon = drawn != null ? drawn : w.weapon.weaponSprite != null ? w.weapon.weaponSprite : w.weapon.iconSprite;   // ★ 2026-12-27 コードで描く武器
            if (icon == null) continue;
            SpriteRenderer sr = pieces.Place(w.weapon.weaponName, icon, origin + (Vector3)w.position, 1f);
            sr.transform.localScale = drawn != null ? Vector3.one / WeaponBase.SizeMultiplier : new Vector3(w.weapon.weaponScale.x, w.weapon.weaponScale.y, 1f);
            RenderLayers.Set(sr, ObjectLayer);
            sr.sortingOrder = 1;
            sr.gameObject.AddComponent<WeaponPickup>().Init(w.weapon, sr);
        }
    }

    // ★ 2026-12-26 くぐれる門・アーチの、横木から上（絵の下からのドット数）。流れて自機の所へ来た時に、
    //   自機・武器がその下を通って見えるよう、同じ絵の上の部分だけを武器より手前にもう 1 枚重ねる
    static int LintelOf(string sprite)
    {
        if (sprite.StartsWith("c8_sand_border_gate")) return 64;
        if (sprite.StartsWith("c10_roots_root_arch")) return 55;
        if (sprite.StartsWith("c10_shrine_old_gate")) return 77;
        if (sprite.StartsWith("c12_sky_island_stone_archway")) return 116;
        return 0;
    }

    void PlaceOver(StageSetPiece p, SpriteRenderer body)
    {
        int cut = LintelOf(p.sprite.name);
        Rect r = p.sprite.rect;
        if (cut <= 0 || cut >= r.height) return;
        Vector2 pivot = new Vector2(p.sprite.pivot.x / r.width, (p.sprite.pivot.y - cut) / (r.height - cut));
        Sprite top = Sprite.Create(p.sprite.texture, new Rect(r.x, r.y + cut, r.width, r.height - cut), pivot, p.sprite.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        SpriteRenderer sr = Place(p.sprite.name + "_over", top, body.transform.position, p.scale);
        sr.flipX = p.flipX;
        sr.sharedMaterial = body.sharedMaterial;
        RenderLayers.Set(sr, StageScenery.OverLayer);
        sr.sortingOrder = StageScenery.OverOrder;
    }

    SpriteRenderer Place(string name, Sprite sprite, Vector3 worldPos, float scale)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(transform, false);
        obj.transform.position = worldPos;
        obj.transform.localScale = new Vector3(scale, scale, 1f);
        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        return sr;
    }

    // 画面の下へ十分に出た物は消す
    void Update()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return;
        float bottom = cam.transform.position.y - cam.orthographicSize - 4f;
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (child.position.y < bottom) Destroy(child.gameObject);
        }
    }
}
