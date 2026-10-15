using UnityEngine;
using UnityEngine.EventSystems;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 地面に落ちている武器（0章の木の枝・石）
//
// 淡く光って脈打つ。タップするか、流れてきてプレイヤーに触れると拾う。
// 拾うと、敵から奪った時と同じ演出（StolenLoot）でプレイヤーへ吸い寄せられ、
// 届いたらその場で公転軌道に加わる（WeaponSlotManager.AddWeaponNow）。
// 持っていない武器なら持ち物にも加える。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class WeaponPickup : MonoBehaviour
{
    const float TouchRadius = 1.1f;      // プレイヤーにこの距離まで近づいたら拾う
    const float TapRadius = 0.6f;        // タップした位置からこの距離（＋絵の大きさ）なら拾う
    const float TapMaxDuration = 0.3f;

    WeaponData weapon;
    SpriteRenderer itemRenderer;
    SpriteRenderer halo;
    Transform player;
    bool picked;

    float pressTime;
    bool pressOnUI;

    public void Init(WeaponData data, SpriteRenderer sr)
    {
        weapon = data;
        itemRenderer = sr;

        // 下に敷く光（奪う力と同じ紫）
        GameObject haloObj = new GameObject("Glow");
        haloObj.transform.SetParent(transform, false);
        halo = haloObj.AddComponent<SpriteRenderer>();
        halo.sprite = StolenLoot.GlowSprite();
        halo.sortingLayerName = sr.sortingLayerName;
        halo.sortingOrder = sr.sortingOrder - 1;
        float size = Mathf.Max(sr.sprite.bounds.size.x, sr.sprite.bounds.size.y) * 1.6f;
        float glowSize = Mathf.Max(halo.sprite.bounds.size.x, 0.01f);
        haloObj.transform.localScale = Vector3.one * (size / glowSize);
    }

    void Update()
    {
        if (picked || weapon == null) return;

        // 脈打つ光
        if (halo != null)
        {
            float pulse = 0.35f + 0.25f * Mathf.Sin(Time.time * 3f);
            Color c = StolenLoot.StealPurple;
            halo.color = new Color(c.r, c.g, c.b, pulse);
        }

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
        if (halo != null) Destroy(halo.gameObject);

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
