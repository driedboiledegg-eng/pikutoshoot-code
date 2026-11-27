using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ レア度の高いカードを動かして目立たせる
//
// 色の帯だけだと、並んだときにどれが強いのか目に入らない。
// 動いているものは必ず目に留まるので、レア度に応じて演出を足す。
//
//   SR  … カードを斜めに横切る光
//   SSR … 上の光 ＋ きらきら
//   UR  … 上の2つ ＋ カードの周りをらせんに回る光
//
// ★ 2026-10-28：強化したレベルでも、枠はそのままで豪華になる（レア度と高い方の演出）
//   Lv2 … 縁がうっすら金に光る（Lv が上がるほど強く）
//   Lv3 … ＋ 斜めに横切る光　　Lv4 … ＋ きらきら　　Lv5 … ＋ 周りを回る光
//   レベルで付いた演出は、金色に寄せる。
//
// 演出はカードの中だけに収まるように切り抜く（RectMask2D）ので、
// 隣のカードにはみ出さない。
// 時間は unscaledDeltaTime を使うので、ポーズ中でも止まらない。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class CardRarityEffect : MonoBehaviour
{
    const int SparkleCount = 5;
    const int OrbitCount = 3;

    int rarity;
    Color color = Color.white;

    RectTransform cardRect;
    RectTransform maskRoot;

    // 斜めに横切る光
    RectTransform shine;
    Image shineImage;
    float shineTimer;
    const float ShineSweep = 0.9f;  // 横切るのにかかる時間
    const float ShineWait  = 2.6f;  // 次に光るまでの間

    // きらきら
    RectTransform[] sparkles;
    Image[] sparkleImages;
    float[] sparkleTime;
    float[] sparkleLife;
    float sparkleSpawnTimer;

    // らせんに回る光
    RectTransform[] orbits;
    Image[] orbitImages;
    float orbitTime;

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // カードに演出を付ける（レア度が低い時は消す）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public static void Apply(GameObject card, int rarity, Color color, int level = 1)
    {
        CardRarityEffect effect = card.GetComponent<CardRarityEffect>();

        // レベルで決まる演出の強さ（Lv3＝SR、Lv4＝SSR、Lv5＝UR と同じ）
        int levelTier = level >= 3 ? level - 1 : 0;
        int tier = Mathf.Max(rarity, Mathf.Min(levelTier, 4));
        bool glow = level >= 2;

        // SR未満・Lv1 は演出なし
        if (tier < 2 && !glow)
        {
            if (effect != null) effect.Disable();
            return;
        }

        if (effect == null)
        {
            effect = card.AddComponent<CardRarityEffect>();
            effect.Build();
        }
        // レベルの方が強い時は、金色に寄せる
        Color c = levelTier > rarity ? Color.Lerp(color, LevelGold, 0.7f) : color;
        effect.Configure(tier, c);
        effect.ConfigureLevelGlow(level);
    }

    static readonly Color LevelGold = new Color(1f, 0.82f, 0.36f);

    // ─── 縁の金の光（Lv2 から。Lv が上がるほど強い）───
    Image levelGlow;
    float levelGlowAlpha;

    void ConfigureLevelGlow(int level)
    {
        if (levelGlow == null)
        {
            // 札のふち（レアリティの色）のすぐ内側に、細い金の線を 1 本
            levelGlow = NewImage(maskRoot, Pix.Get(Pix.Shape.Outline));
            levelGlow.type = Image.Type.Sliced;
            levelGlow.name = "LevelGlow";
            RectTransform r = levelGlow.rectTransform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            levelGlow.transform.SetAsFirstSibling();
        }
        levelGlowAlpha = level >= 2 ? Mathf.Lerp(0.3f, 0.75f, (Mathf.Min(level, 5) - 2) / 3f) : 0f;
        levelGlow.gameObject.SetActive(levelGlowAlpha > 0f);
        levelGlow.color = WithAlpha(LevelGold, levelGlowAlpha);
    }

    void Build()
    {
        cardRect = (RectTransform)transform;

        // カードの中だけに演出を収める入れ物
        maskRoot = NewRect("RarityEffect", cardRect);
        maskRoot.anchorMin = Vector2.zero;
        maskRoot.anchorMax = Vector2.one;
        maskRoot.offsetMin = Vector2.zero;
        maskRoot.offsetMax = Vector2.zero;
        maskRoot.gameObject.AddComponent<RectMask2D>();

        // 斜めに横切る光
        shineImage = NewImage(maskRoot, GeneratedSprites.SoftBand);
        shine = shineImage.rectTransform;
        shine.anchorMin = shine.anchorMax = new Vector2(0.5f, 0.5f);
        shine.pivot = new Vector2(0.5f, 0.5f);
        shine.localRotation = Quaternion.Euler(0f, 0f, -22f);

        // きらきら
        sparkles = new RectTransform[SparkleCount];
        sparkleImages = new Image[SparkleCount];
        sparkleTime = new float[SparkleCount];
        sparkleLife = new float[SparkleCount];
        for (int i = 0; i < SparkleCount; i++)
        {
            sparkleImages[i] = NewImage(maskRoot, GeneratedSprites.Sparkle);
            sparkles[i] = sparkleImages[i].rectTransform;
            sparkles[i].anchorMin = sparkles[i].anchorMax = new Vector2(0.5f, 0.5f);
            sparkles[i].pivot = new Vector2(0.5f, 0.5f);
            sparkles[i].gameObject.SetActive(false);
            sparkleLife[i] = -1f;
        }

        // らせんに回る光
        orbits = new RectTransform[OrbitCount];
        orbitImages = new Image[OrbitCount];
        for (int i = 0; i < OrbitCount; i++)
        {
            orbitImages[i] = NewImage(maskRoot, GeneratedSprites.Sparkle);
            orbits[i] = orbitImages[i].rectTransform;
            orbits[i].anchorMin = orbits[i].anchorMax = new Vector2(0.5f, 0.5f);
            orbits[i].pivot = new Vector2(0.5f, 0.5f);
            orbits[i].sizeDelta = new Vector2(26f, 26f);
        }
    }

    void Configure(int newRarity, Color newColor)
    {
        rarity = newRarity;
        color = newColor;
        enabled = true;
        if (maskRoot != null) maskRoot.gameObject.SetActive(true);

        // 光の色はレア度の色を少し白に寄せる（白すぎず、濃すぎず）
        Color shineColor = Color.Lerp(newColor, Color.white, 0.6f);
        if (shineImage != null)
        {
            shineImage.gameObject.SetActive(rarity >= 2);
            shineImage.color = new Color(shineColor.r, shineColor.g, shineColor.b, 0f);
            shineTimer = Random.Range(0f, ShineWait);
        }

        bool useSparkle = rarity >= 3;
        for (int i = 0; i < SparkleCount; i++)
        {
            sparkleImages[i].color = shineColor;
            if (!useSparkle)
            {
                sparkles[i].gameObject.SetActive(false);
                sparkleLife[i] = -1f;
            }
        }

        bool useOrbit = rarity >= 4;
        for (int i = 0; i < OrbitCount; i++)
        {
            orbitImages[i].color = shineColor;
            orbits[i].gameObject.SetActive(useOrbit);
        }

        orbitTime = 0f;
        sparkleSpawnTimer = 0f;
    }

    void Disable()
    {
        enabled = false;
        if (maskRoot != null) maskRoot.gameObject.SetActive(false);
    }

    void Update()
    {
        if (cardRect == null) return;

        Rect rect = cardRect.rect;
        if (rect.width <= 1f || rect.height <= 1f) return;

        float dt = Time.unscaledDeltaTime;

        // 縁の金の光は、ゆっくり明るくなったり暗くなったり
        if (levelGlow != null && levelGlowAlpha > 0f)
        {
            // 小さい札はふちが半分の太さなので、線も半分の太さで内側へ寄せる
            bool tiny = rect.width < 96f;
            float mul = Mathf.Min(rect.width, rect.height) < 150f ? 2f : 1f;
            if (!Mathf.Approximately(levelGlow.pixelsPerUnitMultiplier, mul)) levelGlow.pixelsPerUnitMultiplier = mul;
            float inset = tiny ? 4f : 8f;
            RectTransform lr = levelGlow.rectTransform;
            if (!Mathf.Approximately(lr.offsetMin.x, inset))
            {
                lr.offsetMin = new Vector2(inset, inset);
                lr.offsetMax = new Vector2(-inset, -inset);
            }
            levelGlow.color = WithAlpha(levelGlow.color, levelGlowAlpha * (0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 2.2f)));
        }

        if (rarity < 2) return;   // 光の帯などは SR 以上の強さから
        UpdateShine(rect, dt);
        if (rarity >= 3) UpdateSparkles(rect, dt);
        if (rarity >= 4) UpdateOrbits(rect, dt);
    }

    // ─── 斜めに横切る光 ───
    void UpdateShine(Rect rect, float dt)
    {
        shineTimer += dt;
        float cycle = ShineSweep + ShineWait;
        float t = shineTimer % cycle;

        if (t > ShineSweep)
        {
            shineImage.color = WithAlpha(shineImage.color, 0f);
            return;
        }

        float progress = t / ShineSweep;
        float travel = rect.width * 0.85f + rect.height * 0.4f;

        shine.sizeDelta = new Vector2(
            Mathf.Max(48f, rect.height * 0.45f), rect.height * 2.2f);
        shine.anchoredPosition = new Vector2(
            Mathf.Lerp(-travel, travel, progress), 0f);

        // 出入りを柔らかくする
        float fade = Mathf.Sin(progress * Mathf.PI);
        shineImage.color = WithAlpha(shineImage.color, fade * 0.45f);
    }

    // ─── きらきら ───
    void UpdateSparkles(Rect rect, float dt)
    {
        sparkleSpawnTimer -= dt;
        if (sparkleSpawnTimer <= 0f)
        {
            sparkleSpawnTimer = Random.Range(0.18f, 0.42f);
            SpawnSparkle(rect);
        }

        for (int i = 0; i < SparkleCount; i++)
        {
            if (sparkleLife[i] <= 0f) continue;

            sparkleTime[i] += dt;
            float progress = sparkleTime[i] / sparkleLife[i];

            if (progress >= 1f)
            {
                sparkleLife[i] = -1f;
                sparkles[i].gameObject.SetActive(false);
                continue;
            }

            // ふくらんで、しぼむ
            float scale = Mathf.Sin(progress * Mathf.PI);
            float size = Mathf.Lerp(10f, 30f, scale);
            sparkles[i].sizeDelta = new Vector2(size, size);
            sparkles[i].localRotation =
                Quaternion.Euler(0f, 0f, progress * 110f);
            sparkleImages[i].color =
                WithAlpha(sparkleImages[i].color, scale * 0.95f);
        }
    }

    void SpawnSparkle(Rect rect)
    {
        for (int i = 0; i < SparkleCount; i++)
        {
            if (sparkleLife[i] > 0f) continue;

            sparkleLife[i] = Random.Range(0.5f, 0.85f);
            sparkleTime[i] = 0f;
            sparkles[i].anchoredPosition = new Vector2(
                Random.Range(-rect.width * 0.44f, rect.width * 0.44f),
                Random.Range(-rect.height * 0.42f, rect.height * 0.42f));
            sparkles[i].gameObject.SetActive(true);
            return;
        }
    }

    // ─── らせんに回る光（URだけ） ───
    void UpdateOrbits(Rect rect, float dt)
    {
        orbitTime += dt;

        float radiusX = rect.width * 0.42f;
        float radiusY = rect.height * 0.40f;

        for (int i = 0; i < OrbitCount; i++)
        {
            float phase = orbitTime * 1.5f + i * (Mathf.PI * 2f / OrbitCount);

            // 半径を揺らすと、ただの円ではなくらせんに見える
            float wobble = 0.78f + 0.22f * Mathf.Sin(orbitTime * 2.3f + i);

            orbits[i].anchoredPosition = new Vector2(
                Mathf.Cos(phase) * radiusX * wobble,
                Mathf.Sin(phase) * radiusY * wobble);
            orbits[i].localRotation = Quaternion.Euler(0f, 0f, phase * 40f);

            // 奥に回り込んだ時は薄くする（立体感を出す）
            float depth = (Mathf.Sin(phase) + 1f) * 0.5f;
            orbitImages[i].color = WithAlpha(
                orbitImages[i].color, Mathf.Lerp(0.35f, 0.95f, depth));
        }
    }

    // ─── 部品作り ───
    static RectTransform NewRect(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return (RectTransform)obj.transform;
    }

    static Image NewImage(Transform parent, Sprite sprite)
    {
        RectTransform rt = NewRect("Effect", parent);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        return img;
    }

    static Color WithAlpha(Color c, float a)
    {
        return new Color(c.r, c.g, c.b, a);
    }
}
