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
        }

        foreach (StageWeaponPickup w in stage.weaponPickups)
        {
            if (w.weapon == null) continue;
            Sprite icon = w.weapon.weaponSprite != null ? w.weapon.weaponSprite : w.weapon.iconSprite;
            if (icon == null) continue;
            SpriteRenderer sr = pieces.Place(w.weapon.weaponName, icon, origin + (Vector3)w.position, 1f);
            sr.transform.localScale = new Vector3(w.weapon.weaponScale.x, w.weapon.weaponScale.y, 1f);
            RenderLayers.Set(sr, ObjectLayer);
            sr.sortingOrder = 1;
            sr.gameObject.AddComponent<WeaponPickup>().Init(w.weapon, sr);
        }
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
