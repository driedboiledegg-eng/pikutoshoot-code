using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 武器のプレビュー（ホームの「そうび」の欄・装備画面の左上の枠）
//
// 真ん中にプレイヤー、その周りを今装備している武器が、戦闘と同じ部品・同じ動きで回る。
// 枠を押している間は長押しと同じで、武器の軌道が変わる（魔法陣の広がり方・武器の回転も戦闘と同じ）。
//
// しくみ：画面から遠く離れた場所に小さな世界（プレイヤー＋武器）を作り、専用のカメラで写した絵を、
//        この枠（RawImage）に映す。武器は WeaponBase.holdSource で「この枠を押しているか」を長押しとして受け取る。
// 装備が変わったら（0.5秒ごとに確かめる）武器を作り直す。枠が見えていない間は、世界ごと止める。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
[RequireComponent(typeof(RawImage))]
public class WeaponPreview : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    const string HintText = "押している間、軌道が変わる";
    const float WorldOrigin = 5000f;     // プレビューの世界を置く場所（戦闘・ホームの物と重ならない遠く）
    const float WorldSpacing = 200f;     // プレビューが複数ある時の間隔
    const float RefreshInterval = 0.5f;
    const float CameraZoomSpeed = 4f;

    static int nextIndex;

    RawImage image;
    RenderTexture texture;
    Camera previewCamera;
    GameObject world;
    Transform player;
    readonly List<WeaponBase> weapons = new List<WeaponBase>();
    string loadoutSignature;
    float refreshTimer;
    bool holding;
    float targetCameraSize = 3f;

    // ★ 2026-11-04 今の写す範囲（画面の半分の高さ＝この値の世界の単位）。装備の画面が軌道の輪を重ねる時に使う
    public float CameraSize => previewCamera != null ? previewCamera.orthographicSize : targetCameraSize;

    // ★ 2026-12-26 ホーム：戦った面の景色の上に出す。写す範囲は戦闘に近い広さで、1 ドットが画面の整数倍になるよう選ぶ
    //   stage＝景色の面、at＝自機の高さ（画面の下から 0〜1）
    StageScenery scenery;
    StageData sceneryStage;
    float playerAt = 0.5f;
    public void ShowScenery(StageData stage, float at)
    {
        if (!Mathf.Approximately(at, playerAt)) { playerAt = at; targetCameraSize = CameraSizeFor(weapons); PlaceCamera(); }
        if (stage == sceneryStage || stage == null) return;
        if (scenery != null) Destroy(scenery.gameObject);
        sceneryStage = stage;
        targetCameraSize = CameraSizeFor(weapons);
        PlaceCamera();
        scenery = StageScenery.SpawnHome(world.transform, stage, previewCamera, player);
    }
    void PlaceCamera()
    {
        if (sceneryStage == null) return;
        previewCamera.orthographicSize = targetCameraSize;
        previewCamera.transform.localPosition = new Vector3(0f, (0.5f - playerAt) * 2f * targetCameraSize, -10f);
    }

    // 枠の中いっぱいにプレビューを作る（もう作ってあれば、それを返す）
    public static WeaponPreview Attach(RectTransform area, float inset = 0f)
    {
        if (area == null) return null;
        WeaponPreview existing = area.GetComponentInChildren<WeaponPreview>(true);
        if (existing != null) return existing;

        RectTransform rt = UITheme.NewRect("WeaponPreview", area);
        UITheme.Stretch(rt, inset, inset, inset, inset);
        RawImage raw = rt.gameObject.AddComponent<RawImage>();
        raw.raycastTarget = true;
        WeaponPreview preview = rt.gameObject.AddComponent<WeaponPreview>();

        TextMeshProUGUI hint = UITheme.NewText(rt, HintText, 20f, SkillFx.A(UITheme.LightText, 0.7f), TextAlignmentOptions.Bottom, "Hint");
        UITheme.Stretch(hint.rectTransform, 8f, 8f, 8f, 8f);
        hint.enableAutoSizing = true; hint.fontSizeMin = 14f; hint.fontSizeMax = hint.fontSize;   // ★ 2026-12-07 窓の幅に収める（字を大きくした分）
        return preview;
    }

    void Awake()
    {
        image = GetComponent<RawImage>();
        BuildWorld(nextIndex++);
    }

    void BuildWorld(int index)
    {
        WeaponPreviewSettings settings = WeaponPreviewSettings.Instance;
        Vector3 origin = new Vector3(WorldOrigin + WorldSpacing * index, WorldOrigin, 0f);

        world = new GameObject("WeaponPreviewWorld_" + index);
        world.transform.position = origin;

        GameObject playerObj = new GameObject("PreviewPlayer");
        playerObj.transform.SetParent(world.transform, false);
        player = playerObj.transform;
        if (settings != null)
        {
            player.localScale = Vector3.one * settings.playerScale;
            SpriteRenderer sr = playerObj.AddComponent<SpriteRenderer>();
            sr.sprite = settings.playerSprite;
            RenderLayers.Set(sr, "Player");
            playerObj.AddComponent<PlayerSlimeVisual>();   // 戦闘と同じスライムの見た目
        }

        GameObject camObj = new GameObject("PreviewCamera");
        camObj.transform.SetParent(world.transform, false);
        camObj.transform.localPosition = new Vector3(0f, 0f, -10f);
        previewCamera = camObj.AddComponent<Camera>();
        previewCamera.orthographic = true;
        previewCamera.orthographicSize = targetCameraSize;
        previewCamera.clearFlags = CameraClearFlags.SolidColor;
        previewCamera.backgroundColor = new Color(0.043f, 0.063f, 0.125f, 0f);   // ★ 2026-11-27 透明（後ろの星空を見せる。昔の茶色の背景は使わない）
        previewCamera.nearClipPlane = 0.1f;
        previewCamera.farClipPlane = 50f;
        previewCamera.depth = -10f;
    }

    void OnEnable()
    {
        if (world != null) world.SetActive(true);
        loadoutSignature = null;   // 見えるようになったら、装備を確かめ直す
        refreshTimer = 0f;
    }

    void OnDisable()
    {
        holding = false;
        if (world != null) world.SetActive(false);
    }

    void OnDestroy()
    {
        if (world != null) Destroy(world);
        if (texture != null)
        {
            texture.Release();
            Destroy(texture);
        }
    }

    void LateUpdate()
    {
        FitTexture();

        refreshTimer -= Time.unscaledDeltaTime;
        if (refreshTimer <= 0f)
        {
            refreshTimer = RefreshInterval;
            RefreshWeapons();
        }

        if (sceneryStage != null) { PlaceCamera(); return; }
        previewCamera.orthographicSize = Mathf.Lerp(previewCamera.orthographicSize, targetCameraSize,
            1f - Mathf.Exp(-CameraZoomSpeed * Time.unscaledDeltaTime));
    }

    // ─── 枠の大きさに合わせた絵を用意する ───
    void FitTexture()
    {
        Canvas canvas = image.canvas;
        float scale = canvas != null ? canvas.rootCanvas.scaleFactor : 1f;
        Vector2 size = image.rectTransform.rect.size * scale;
        int w = Mathf.Clamp(Mathf.RoundToInt(size.x), 64, sceneryStage != null ? 4096 : 1024);
        int h = Mathf.Clamp(Mathf.RoundToInt(size.y), 64, sceneryStage != null ? 4096 : 1024);
        if (texture != null && texture.width == w && texture.height == h) return;

        if (texture != null)
        {
            previewCamera.targetTexture = null;
            texture.Release();
            Destroy(texture);
        }
        texture = new RenderTexture(w, h, 16, RenderTextureFormat.ARGB32) { name = "WeaponPreview" };
        previewCamera.targetTexture = texture;
        image.texture = texture;
        targetCameraSize = CameraSizeFor(weapons);
    }

    // ─── 今の装備に合わせて武器を並べる ───
    void RefreshWeapons()
    {
        List<InventoryItem> equipped = EquippedWeapons();
        string signature = "";
        foreach (InventoryItem item in equipped)
            signature += item.weaponData.name + ":" + item.level + "/";
        if (signature == loadoutSignature) return;
        loadoutSignature = signature;

        foreach (WeaponBase w in weapons)
            if (w != null) Destroy(w.gameObject);
        weapons.Clear();

        WeaponPreviewSettings settings = WeaponPreviewSettings.Instance;
        if (settings == null) return;

        for (int i = 0; i < equipped.Count; i++)
        {
            WeaponData data = equipped[i].weaponData;
            GameObject prefab = data.moveType == WeaponMoveType.Ranged ? settings.rangedWeaponPrefab
                : data.moveType == WeaponMoveType.InstantLaser ? settings.instantLaserWeaponPrefab
                : settings.meleeWeaponPrefab;
            if (prefab == null) continue;

            // 戦闘（WeaponSlotManager）と同じ並べ方：プレイヤーの子にして、等しい角度で始める
            GameObject obj = Instantiate(prefab, player.position, Quaternion.identity, player);
            WeaponBase weapon = obj.GetComponent<WeaponBase>();
            if (weapon == null)
            {
                Destroy(obj);
                continue;
            }
            weapon.startAngle = WeaponSlotManager.StartAngle(k => equipped[k].weaponData, equipped.Count, i);
            weapon.holdSource = () => holding;
            weapon.ApplyWeaponData(data, equipped[i].level);
            weapons.Add(weapon);
        }
        targetCameraSize = CameraSizeFor(weapons);
    }

    // 装備中の武器（戦闘で軌道に出る数まで）
    static List<InventoryItem> EquippedWeapons()
    {
        List<InventoryItem> list = new List<InventoryItem>();
        if (InventoryManager.Instance == null) return list;
        foreach (InventoryItem item in InventoryManager.Instance.GetEquippedWeapons())
            if (item != null && item.weaponData != null) list.Add(item);

        int max = GameManager.Instance != null ? GameManager.Instance.maxWeaponEquipSlots : list.Count;
        if (list.Count > max) list.RemoveRange(max, list.Count - max);
        return list;
    }

    // カメラの大きさ。ふだんは settings.fixedViewRadius に固定（武器を替えてもプレイヤーの大きさが変わらない）。
    // それに収まらない大きな軌道（ふだん・長押し）の武器を付けた時だけ、その軌道が入るまで広げる。
    // ★ 2026-11-15 以前は「装備中で一番大きな軌道」に毎回合わせていたので、武器ごとにプレイヤーの見える大きさが変わり、
    //   戦闘の軌道と見比べにくかった
    float CameraSizeFor(List<WeaponBase> list)
    {
        WeaponPreviewSettings settings = WeaponPreviewSettings.Instance;
        if (sceneryStage != null && texture != null)
        {
            float need = 0f;   // 押せないので、ふだんの軌道が入ればよい
            foreach (WeaponBase w in list) if (w != null && w.weaponData != null) need = Mathf.Max(need, w.weaponData.defaultRadius);
            need = (need + 0.6f) * texture.height / texture.width;
            int dot = Mathf.Max(1, Mathf.RoundToInt(texture.height / 585f));
            while (dot > 1 && texture.height / (64f * dot) < need) dot--;
            return Mathf.Max(texture.height / (64f * dot), need);
        }
        float radius = settings != null ? settings.fixedViewRadius : 3.5f;
        foreach (WeaponBase w in list)
        {
            WeaponData d = w != null ? w.weaponData : null;
            if (d == null) continue;
            radius = Mathf.Max(radius, d.defaultRadius, d.altRadius);
        }
        float half = radius + (settings != null ? settings.viewMargin : 0.7f);
        float aspect = texture != null ? (float)texture.width / texture.height : 1f;
        return aspect < 1f ? half / aspect : half;
    }

    // ─── 枠を押している間は長押し ───
    public void OnPointerDown(PointerEventData eventData) => holding = true;
    public void OnPointerUp(PointerEventData eventData) => holding = false;
    public void OnPointerExit(PointerEventData eventData) => holding = false;
}
