using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 奪った物（武器・スキル）が、光って浮かび、プレイヤーへ吸い込まれる演出
//
// 宝箱の代わりに「何を奪ったか」をその場で見せる。
//   ①その場で光る：レア度の色の光の輪と、縦に伸びる光の柱（URは虹色）
//   ②少し浮き上がって脈打つ（stealHoverTime）
//   ③プレイヤーへ加速しながら飛ぶ
//   ④届いたら、光の輪が広がり「奪い取った！」の帯を出す（onCollected）
// 入手の登録（ResultManager）は倒した瞬間に済ませてあり、ここは見せ方だけを受け持つ。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class StolenLoot : MonoBehaviour
{
    const string SortingLayer = "Effect";
    const int SortingOrder = 30;

    SpriteRenderer itemRenderer;
    SpriteRenderer halo;
    SpriteRenderer pillar;
    Color color;
    bool rainbow;
    System.Action onCollected;
    Transform player;
    EnemyVisualSettings settings;

    Vector3 startPosition;
    Vector3 baseScale;
    float time;
    float flySpeed;
    bool flying;

    // ─── 既にある見た目（敵が持っていた武器など）を、そのまま奪った物にする ───
    public static StolenLoot FromRenderer(SpriteRenderer renderer, int rarity, System.Action onCollected)
    {
        GameObject obj = new GameObject("StolenLoot");
        obj.transform.position = renderer.transform.position;

        renderer.transform.SetParent(obj.transform, true);
        StolenLoot loot = obj.AddComponent<StolenLoot>();
        loot.Init(renderer, rarity, onCollected);
        return loot;
    }

    // ─── 見た目が無い物（スキル・追加のドロップ）は、アイコンから作る ───
    public static StolenLoot FromIcon(Sprite icon, Vector3 position, float worldSize, int rarity,
                                      System.Action onCollected)
    {
        GameObject obj = new GameObject("StolenLoot");
        obj.transform.position = position;

        GameObject itemObj = new GameObject("Item");
        itemObj.transform.SetParent(obj.transform, false);
        SpriteRenderer sr = itemObj.AddComponent<SpriteRenderer>();
        sr.sprite = icon;
        if (icon != null)
        {
            float size = Mathf.Max(icon.bounds.size.x, icon.bounds.size.y);
            float k = size > 0.0001f ? worldSize / size : 1f;
            itemObj.transform.localScale = new Vector3(k, k, 1f);
        }

        StolenLoot loot = obj.AddComponent<StolenLoot>();
        loot.Init(sr, rarity, onCollected);
        return loot;
    }

    void Init(SpriteRenderer renderer, int rarity, System.Action collected)
    {
        settings = EnemyVisualSettings.Instance;
        itemRenderer = renderer;
        onCollected = collected;
        rainbow = rarity >= 4;
        color = ItemCardView.RarityColor(Mathf.Clamp(rarity, 0, 4));

        // 奪った物は一番手前に、元の色で見せる
        itemRenderer.color = Color.white;
        itemRenderer.sortingLayerName = SortingLayer;
        itemRenderer.sortingOrder = SortingOrder;

        float itemSize = Mathf.Max(itemRenderer.bounds.size.x, itemRenderer.bounds.size.y, 0.3f);
        halo = CreateGlow("Halo", GlowSprite(), new Vector3(itemSize * 2.2f, itemSize * 2.2f, 1f), SortingOrder - 1);
        pillar = CreateGlow("Pillar", PillarSprite(), new Vector3(itemSize * 0.9f, itemSize * 4f, 1f), SortingOrder - 2);

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;

        startPosition = transform.position;
        baseScale = itemRenderer.transform.localScale;
    }

    SpriteRenderer CreateGlow(string name, Sprite sprite, Vector3 worldSize, int order)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(transform, false);
        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerName = SortingLayer;
        sr.sortingOrder = order;
        Vector3 size = sprite.bounds.size;
        obj.transform.localScale = new Vector3(worldSize.x / size.x, worldSize.y / size.y, 1f);
        return sr;
    }

    void Update()
    {
        time += Time.deltaTime;
        Color c = rainbow ? Color.HSVToRGB(Mathf.Repeat(time * 0.6f, 1f), 0.6f, 1f) : color;

        if (!flying)
        {
            // ① 光りながら少し浮き上がり、脈打つ
            float t = settings.stealHoverTime > 0f ? Mathf.Clamp01(time / settings.stealHoverTime) : 1f;
            transform.position = startPosition + new Vector3(0f, Mathf.SmoothStep(0f, 0.45f, t), 0f);
            float pulse = 1f + Mathf.Sin(time * 14f) * 0.08f;
            itemRenderer.transform.localScale = baseScale * Mathf.Lerp(1f, 1.25f, t) * pulse;

            SetGlow(c, Mathf.Clamp01(time / 0.15f), pillarAlpha: Mathf.Clamp01(time / 0.15f));

            if (time >= settings.stealHoverTime)
            {
                flying = true;
                flySpeed = settings.stealFlySpeed * 0.4f;
            }
            return;
        }

        // ② プレイヤーへ加速しながら飛ぶ。光の柱は消し、光の輪は付いていく
        if (player == null)
        {
            Collect();
            return;
        }

        flySpeed += settings.stealFlySpeed * 3f * Time.deltaTime;
        transform.position = Vector3.MoveTowards(transform.position, player.position, flySpeed * Time.deltaTime);
        itemRenderer.transform.Rotate(0f, 0f, 540f * Time.deltaTime);
        SetGlow(c, 1f, pillarAlpha: Mathf.Max(0f, pillar.color.a - Time.deltaTime * 4f));

        if (Vector3.Distance(transform.position, player.position) < 0.2f)
            Collect();
    }

    void SetGlow(Color c, float haloAlpha, float pillarAlpha)
    {
        halo.color = new Color(c.r, c.g, c.b, 0.75f * haloAlpha);
        pillar.color = new Color(c.r, c.g, c.b, 0.55f * pillarAlpha);
    }

    // ③ 届いた：光の輪を広げて、帯を出す
    void Collect()
    {
        Vector3 at = player != null ? player.position : transform.position;
        Color c = rainbow ? Color.HSVToRGB(Mathf.Repeat(time * 0.6f, 1f), 0.6f, 1f) : color;
        CollectRing.Play(at, c);
        onCollected?.Invoke();
        Destroy(gameObject);
    }

    // ─── 光の画像（コードで作る。白。色は使う側で付ける）───
    static Sprite glowSprite;
    static Sprite pillarSprite;

    // 中心が明るく、外へ柔らかく消える丸
    public static Sprite GlowSprite()
    {
        if (glowSprite != null) return glowSprite;
        const int size = 64;
        Texture2D tex = NewTexture(size, size, "LootGlow");
        Color[] pixels = new Color[size * size];
        float center = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center)) / center;
                float a = Mathf.Clamp01(1f - d);
                pixels[y * size + x] = new Color(1f, 1f, 1f, a * a);
            }
        tex.SetPixels(pixels);
        tex.Apply();
        glowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
        return glowSprite;
    }

    // 縦に伸びる光の柱（下が濃く、上と左右へ消える）
    static Sprite PillarSprite()
    {
        if (pillarSprite != null) return pillarSprite;
        const int w = 16, h = 64;
        Texture2D tex = NewTexture(w, h, "LootPillar");
        Color[] pixels = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float side = 1f - Mathf.Abs((x + 0.5f) / w * 2f - 1f);
                float up = 1f - y / (float)(h - 1);
                pixels[y * w + x] = new Color(1f, 1f, 1f, side * side * up);
            }
        tex.SetPixels(pixels);
        tex.Apply();
        // ピボットは下端の少し上（光の柱が物の位置から上へ伸びる）
        pillarSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.15f), 16f);
        return pillarSprite;
    }

    static Texture2D NewTexture(int w, int h, string name)
    {
        return new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            name = name
        };
    }
}
