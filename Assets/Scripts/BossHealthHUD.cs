using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

// ★ ボス・中ボスのHP（2026-10-22）。脅威S・A・Bの敵が出てくると、画面の上に大きな枠と名前を出す（2体なら2段）
public class BossHealthHUD : MonoBehaviour
{
    // 枠の絵（260x58）の中で、HPの棒を描く所・名前の札（ドット、上から）
    const float W = 260f, H = 58f;
    static readonly Rect Inner = Rect.MinMaxRect(37f, 25f, 233f, 35f);
    static readonly Rect Plate = Rect.MinMaxRect(96f, 4f, 164f, 22f);

    static readonly List<BossHealthHUD> bars = new List<BossHealthHUD>();
    EnemyController enemy;
    Image fill, lag;
    CanvasGroup group;
    float shown = 1f, fade = 0f;

    public static void Register(EnemyController e)
    {
        if (e == null || e.profile == null) return;
        EnemyClass c = e.profile.enemyClass;
        if (c != EnemyClass.S && c != EnemyClass.A && c != EnemyClass.B) return;
        Sprite frame = UIArt.Get("HUD/boss_bar");
        PauseManager pause = FindObjectOfType<PauseManager>();
        Canvas canvas = pause != null && pause.pauseButton != null ? pause.pauseButton.GetComponentInParent<Canvas>() : FindObjectOfType<Canvas>();
        if (frame == null || canvas == null) return;
        bars.RemoveAll(b => b == null);

        RectTransform root = UITheme.NewRect("BossHP_" + e.name, canvas.rootCanvas.transform);
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 1f);
        root.pivot = new Vector2(0.5f, 1f);
        float width = 880f, height = width * H / W;
        root.sizeDelta = new Vector2(width, height);
        root.anchoredPosition = new Vector2(0f, -190f - bars.Count * (height + 10f));
        BossHealthHUD hud = root.gameObject.AddComponent<BossHealthHUD>();
        hud.enemy = e;
        hud.group = root.gameObject.AddComponent<CanvasGroup>();
        hud.group.blocksRaycasts = false;

        // HPの棒（減った分は少し遅れて白っぽく消える）
        hud.lag = Bar(root, new Color(1f, 0.9f, 0.7f, 0.9f), "Lag");
        hud.fill = Bar(root, new Color(0.78f, 0.12f, 0.1f), "Fill");
        Image f = UIArt.Icon(root, frame, "Frame");
        f.preserveAspect = false;
        UITheme.Stretch(f.rectTransform);

        // 名前（脅威A 魔族の動物使い など）
        TextMeshProUGUI name = UITheme.NewText(root, $"脅威{c} {e.profile.jobName}", 30f, UITheme.Text, TextAlignmentOptions.Center, "Name");
        name.enableAutoSizing = true; name.fontSizeMin = 14f; name.fontSizeMax = 30f;
        Place(name.rectTransform, Plate, 2f);
        bars.Add(hud);
    }

    static Sprite white;
    static Sprite White => white != null ? white : (white = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f)));

    static Image Bar(RectTransform root, Color color, string n)
    {
        Image img = UITheme.NewPanel(root, color, n);
        img.sprite = White; img.type = Image.Type.Filled;
        img.fillMethod = Image.FillMethod.Horizontal;
        img.fillOrigin = 0;
        Place(img.rectTransform, Inner, 0f);
        return img;
    }

    // 絵の中の範囲（ドット、上から）に合わせる
    static void Place(RectTransform rt, Rect px, float inset)
    {
        rt.anchorMin = new Vector2(px.xMin / W, 1f - px.yMax / H);
        rt.anchorMax = new Vector2(px.xMax / W, 1f - px.yMin / H);
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
    }

    void Update()
    {
        float ratio = enemy != null ? Mathf.Clamp01(enemy.HPRatio) : 0f;
        fill.fillAmount = ratio;
        shown = Mathf.MoveTowards(shown, ratio, Time.deltaTime * 0.6f);
        lag.fillAmount = Mathf.Max(shown, ratio);
        // 倒れたら少し待って消える
        if (enemy == null || ratio <= 0f)
        {
            fade += Time.deltaTime;
            group.alpha = Mathf.Clamp01(1f - (fade - 0.8f) / 0.6f);
            if (fade > 1.5f) { bars.Remove(this); Destroy(gameObject); }
        }
    }
}
