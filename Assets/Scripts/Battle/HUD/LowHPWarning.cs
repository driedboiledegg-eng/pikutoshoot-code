using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ HPが少ない・攻撃を受けた時に、画面の縁を赤く光らせる（2026-10-30）
//   実機で「HPを見逃す」と言われたため。目は真ん中の敵を見ているので、縁の色で気づけるようにする
//   ・攻撃を受けた：受けた量に合わせて、縁が一瞬赤くなる
//   ・HPが lowRatio 以下：心臓の鼓動のように「どくん・どくん」と赤く脈打つ。少ないほど濃く速い
//   HPBarUI が始まる時に作る。押す操作は邪魔しない
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class LowHPWarning : MonoBehaviour
{
    [Tooltip("これ以下の割合で脈打ち始める")]
    public float lowRatio = 0.3f;
    public Color color = new Color(0.9f, 0.08f, 0.05f, 1f);

    static LowHPWarning instance;
    HPBarUI hud;
    Image vignette;
    float flash, beatT;

    public static void Create(HPBarUI hud)
    {
        if (instance != null) Destroy(instance.gameObject);
        GameObject go = new GameObject("LowHPWarning");
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 55;   // 戦闘の画面の上、Wave・ボスの演出（60）の下
        instance = go.AddComponent<LowHPWarning>();
        instance.hud = hud;

        GameObject img = new GameObject("Vignette", typeof(RectTransform));
        img.transform.SetParent(go.transform, false);
        RectTransform r = (RectTransform)img.transform;
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        instance.vignette = img.AddComponent<Image>();
        instance.vignette.sprite = VignetteSprite();
        instance.vignette.raycastTarget = false;
        instance.vignette.color = new Color(instance.color.r, instance.color.g, instance.color.b, 0f);
    }

    // 攻撃を受けた時（HPBarUI が呼ぶ）
    public static void Hit(float amount, float maxHP)
    {
        if (instance == null || maxHP <= 0f) return;
        instance.flash = Mathf.Min(0.6f, Mathf.Max(instance.flash, 0.22f + amount / maxHP * 2.5f));
    }

    void Update()
    {
        PlayerController p = hud != null ? hud.player : null;
        float dt = Time.unscaledDeltaTime;
        flash = Mathf.Max(0f, flash - dt * 1.8f);

        float low = 0f;
        if (p != null && p.CurrentHP > 0f && p.HPRatio <= lowRatio)
        {
            float k = 1f - p.HPRatio / lowRatio;                // 0（境目）〜1（ほぼ0）
            float period = Mathf.Lerp(1.1f, 0.6f, k);
            beatT = (beatT + dt / period) % 1f;
            // どくん（強）・どくん（弱）
            float beat = Mathf.Max(Pulse(beatT, 0f), Pulse(beatT, 0.22f) * 0.6f);
            low = Mathf.Lerp(0.18f, 0.32f, k) + Mathf.Lerp(0.15f, 0.3f, k) * beat;
        }
        else beatT = 0f;

        Color c = color;
        c.a = Mathf.Max(flash, low);
        vignette.color = c;
    }

    static float Pulse(float t, float at)
    {
        float d = t - at;
        if (d < 0f || d > 0.25f) return 0f;
        return Mathf.Sin(d / 0.25f * Mathf.PI);
    }

    // 真ん中が透明で、縁ほど濃い絵（コードで作る）
    static Sprite cached;
    static Sprite VignetteSprite()
    {
        if (cached != null) return cached;
        const int N = 128;
        Texture2D tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        Color[] px = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                // 角を少し丸めた四角い距離（縁に沿って帯になる）
                float d = Mathf.Pow(Mathf.Pow(Mathf.Abs(dx), 4f) + Mathf.Pow(Mathf.Abs(dy), 4f), 0.25f);
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f, 1.02f, d));
                px[y * N + x] = new Color(1f, 1f, 1f, a);
            }
        tex.SetPixels(px);
        tex.Apply();
        cached = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
        return cached;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
