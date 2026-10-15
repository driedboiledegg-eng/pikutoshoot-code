using UnityEngine;
using UnityEngine.EventSystems;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 地面に落ちている武器（0章の木の枝・石）
//
// 背景に同化しないよう、はっきり目立たせる：
//   白い縁取り（点滅）／大きめの紫の光／広がる光の輪／立ち上る光の粒／ふわふわ浮く
// タップするか、流れてきてプレイヤーに触れると拾う。
// 拾うと、敵から奪った時と同じ演出（StolenLoot）でプレイヤーへ吸い寄せられ、
// 届いたらその場で公転軌道に加わる（WeaponSlotManager.AddWeaponNow）。
// 持っていない武器なら持ち物にも加える。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class WeaponPickup : MonoBehaviour
{
    const float TouchRadius = 1.1f;      // プレイヤーにこの距離まで近づいたら拾う
    const float TapRadius = 0.6f;        // タップした位置からこの距離（＋絵の大きさ）なら拾う
    const float TapMaxDuration = 0.3f;

    const float BobHeight = 0.06f;       // 浮き沈みの幅（ユニット）
    const float RingInterval = 1.1f;     // 光の輪が広がる間隔（秒）
    const float SparkInterval = 0.12f;   // 光の粒を出す間隔（秒）
    static readonly Color OutlineColor = new Color(1f, 0.95f, 1f, 1f);

    WeaponData weapon;
    SpriteRenderer itemRenderer;
    SpriteRenderer halo;
    SpriteRenderer[] outlines;
    SpriteRenderer ring;
    Transform player;
    bool picked;

    Vector3 baseLocalPosition;
    float itemSize;          // 武器の絵の大きさ（ワールド）
    float phase;
    float ringTime;
    float sparkTimer;

    float pressTime;
    bool pressOnUI;

    public void Init(WeaponData data, SpriteRenderer sr)
    {
        weapon = data;
        itemRenderer = sr;

        baseLocalPosition = transform.localPosition;
        phase = Random.value * 10f;
        itemSize = Mathf.Max(sr.bounds.size.x, sr.bounds.size.y);

        // ① 下に敷く光（奪う力と同じ紫）。絵より大きめに
        halo = CreateChild("Glow", StolenLoot.GlowSprite(), sr.sortingOrder - 3);
        SetWorldSize(halo, Mathf.Max(itemSize * 2.4f, 0.9f));

        // ② 白い縁取り：同じ絵を上下左右に1.5ドットずらして、白で後ろに重ねる
        Vector2[] dirs = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
        outlines = new SpriteRenderer[dirs.Length];
        float offset = 1.5f / 32f / Mathf.Max(transform.lossyScale.x, 0.01f);
        for (int i = 0; i < dirs.Length; i++)
        {
            SpriteRenderer o = CreateChild("Outline", sr.sprite, sr.sortingOrder - 1);
            o.transform.localPosition = dirs[i] * offset;
            o.color = OutlineColor;
            // 単色で塗るため、白く光らせる素材にする（Sprites/Default の色の掛け算では白くならない）
            Material white = WhiteMaterial();
            if (white != null) o.material = white;
            outlines[i] = o;
        }

        // ③ 広がる光の輪
        ring = CreateChild("Ring", RingSprite(), sr.sortingOrder - 2);
        ring.color = new Color(1f, 1f, 1f, 0f);
    }

    SpriteRenderer CreateChild(string name, Sprite sprite, int order)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(transform, false);
        SpriteRenderer r = obj.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.sortingLayerName = itemRenderer.sortingLayerName;
        r.sortingOrder = order;
        return r;
    }

    // 子の絵を、ワールドでの大きさ（直径）に合わせる（親の縮小を打ち消す）
    void SetWorldSize(SpriteRenderer r, float worldSize)
    {
        float spriteSize = Mathf.Max(r.sprite.bounds.size.x, 0.01f);
        float parentScale = Mathf.Max(transform.lossyScale.x, 0.01f);
        r.transform.localScale = Vector3.one * (worldSize / spriteSize / parentScale);
    }

    void UpdateLook()
    {
        float t = Time.time + phase;

        // ふわふわ浮く
        transform.localPosition = baseLocalPosition + new Vector3(0f, Mathf.Sin(t * 2.2f) * BobHeight, 0f);

        // 紫の光：脈打つ
        Color purple = StolenLoot.StealPurple;
        float pulse = 0.55f + 0.3f * Mathf.Sin(t * 3f);
        halo.color = new Color(purple.r, purple.g, purple.b, pulse);

        // 白い縁取り：明滅（消えきらない）
        float outlineAlpha = 0.65f + 0.35f * Mathf.Sin(t * 4f);
        foreach (SpriteRenderer o in outlines)
            o.color = new Color(OutlineColor.r, OutlineColor.g, OutlineColor.b, outlineAlpha);

        // 光の輪：一定間隔で広がって消える
        ringTime += Time.deltaTime;
        if (ringTime > RingInterval) ringTime -= RingInterval;
        float k = ringTime / RingInterval;
        SetWorldSize(ring, Mathf.Lerp(itemSize * 0.6f, itemSize * 2.6f + 0.6f, k));
        ring.color = new Color(1f, 0.85f, 1f, (1f - k) * 0.85f);

        // 立ち上る光の粒
        sparkTimer -= Time.deltaTime;
        if (sparkTimer <= 0f)
        {
            sparkTimer = SparkInterval;
            SpawnSpark();
        }
    }

    void SpawnSpark()
    {
        GameObject obj = new GameObject("Spark");
        Vector2 jitter = Random.insideUnitCircle * itemSize * 0.5f;
        obj.transform.position = transform.position + new Vector3(jitter.x, jitter.y, 0f);
        SpriteRenderer r = obj.AddComponent<SpriteRenderer>();
        r.sprite = StolenLoot.GlowSprite();
        r.sortingLayerName = itemRenderer.sortingLayerName;
        r.sortingOrder = itemRenderer.sortingOrder + 1;
        float size = Random.Range(0.08f, 0.14f);
        obj.transform.localScale = Vector3.one * (size / Mathf.Max(r.sprite.bounds.size.x, 0.01f));
        bool white = Random.value < 0.5f;
        r.color = white ? new Color(1f, 0.95f, 1f, 0.9f) : StolenLoot.StealPurple;
        obj.AddComponent<RisingSpark>();
    }

    // 縁取り用：絵の形のまま白一色で描く素材（GUI/Text Shader は頂点色で塗りつぶす）
    static Material whiteMaterial;
    static Material WhiteMaterial()
    {
        if (whiteMaterial == null)
        {
            Shader shader = Shader.Find("GUI/Text Shader");
            whiteMaterial = shader != null ? new Material(shader) : null;
        }
        return whiteMaterial;
    }

    // 光の輪（白。直径1ユニット）
    static Sprite ringSprite;
    static Sprite RingSprite()
    {
        if (ringSprite != null) return ringSprite;
        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            name = "PickupRing"
        };
        Color[] pixels = new Color[size * size];
        float c = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.88f) / 0.1f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        tex.SetPixels(pixels);
        tex.Apply();
        ringSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return ringSprite;
    }

    void Update()
    {
        if (picked || weapon == null) return;

        UpdateLook();

        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }
        // ★ 触れたら拾う。横にずれていて触れなくても、プレイヤーの高さまで流れてきたら拾う（取り逃がし防止）
        if (player != null &&
            (Vector2.Distance(player.position, transform.position) < TouchRadius ||
             transform.position.y < player.position.y + 0.2f))
        {
            Pick();
            return;
        }

        ReadTap();
    }

    void ReadTap()
    {
        bool began, ended;
        Vector2 pos;
        int fingerId = -1;
        if (Input.touchCount > 0)
        {
            Touch t = Input.GetTouch(0);
            began = t.phase == TouchPhase.Began;
            ended = t.phase == TouchPhase.Ended;
            pos = t.position;
            fingerId = t.fingerId;
        }
        else
        {
            began = Input.GetMouseButtonDown(0);
            ended = Input.GetMouseButtonUp(0);
            pos = Input.mousePosition;
        }

        if (began)
        {
            pressTime = Time.unscaledTime;
            EventSystem es = EventSystem.current;
            pressOnUI = es != null && (fingerId >= 0 ? es.IsPointerOverGameObject(fingerId) : es.IsPointerOverGameObject());
        }
        if (!ended || pressOnUI || Time.unscaledTime - pressTime > TapMaxDuration) return;

        Camera cam = Camera.main;
        if (cam == null) return;
        Vector2 world = cam.ScreenToWorldPoint(pos);
        float reach = TapRadius + (itemRenderer != null ? itemRenderer.bounds.extents.magnitude * 0.5f : 0f);
        if (Vector2.Distance(world, transform.position) < reach) Pick();
    }

    void Pick()
    {
        picked = true;
        // 目立たせるための飾りは外してから飛ばす
        if (halo != null) Destroy(halo.gameObject);
        if (ring != null) Destroy(ring.gameObject);
        if (outlines != null)
            foreach (SpriteRenderer o in outlines)
                if (o != null) Destroy(o.gameObject);

        WeaponData data = weapon;
        bool isNew = AddToInventoryIfMissing(data);
        transform.SetParent(null, true);   // 地面から離して飛ばす
        StolenLoot.FromRenderer(itemRenderer, (int)data.rarity, () =>
        {
            SkillBannerUI.ShowPickup(data.weaponName, data.iconSprite != null ? data.iconSprite : data.weaponSprite,
                                     (int)data.rarity, "武器", isNew);
            StoryUI.Log("武器を入手");
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySkillSE();
            if (WeaponSlotManager.Instance != null) WeaponSlotManager.Instance.AddWeaponNow(data);
        });
        Destroy(this);
    }

    static bool AddToInventoryIfMissing(WeaponData data)
    {
        InventoryManager inv = InventoryManager.Instance;
        if (inv == null) return false;
        foreach (InventoryItem item in inv.WeaponInventory)
            if (item.weaponData == data) return false;
        inv.AddWeapon(data, 1);
        return true;
    }
}
