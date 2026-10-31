using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

// ★ ボス・中ボスのHP（2026-10-22、2026-10-23 1つだけに）
//   画面の上に、脅威B以上の敵のHPを1体ぶんだけ出す。どの敵を出すかは次の順で決める：
//   ① プレイヤーが詳細を見た敵（EnemyTapDetail → Focus）。倒れるまで、または別の敵の詳細を見るまで
//   ② それ以外は、脅威が上の敵（S＞A＞B）。同じ脅威なら、最後にダメージを受けた敵（まだなら先に出てきた敵）
public class BossHealthHUD : MonoBehaviour
{
    // 枠の絵（260x58）の中で、HPの棒を描く所・名前の札（ドット、上から）
    const float W = 260f, H = 58f;
    static readonly Rect Inner = Rect.MinMaxRect(37f, 25f, 233f, 35f);
    static readonly Rect Plate = Rect.MinMaxRect(96f, 4f, 164f, 22f);

    static readonly List<EnemyController> candidates = new List<EnemyController>();
    static EnemyController focused;
    static BossHealthHUD instance;
    const float Width = 680f;
    // ★ 2026-10-31 勝利条件の札が、ボスのバーの下へよけるため
    public static bool Visible => instance != null && instance.alpha > 0.5f;
    public static float ShownHeight => Width * H / W;

    EnemyController shownEnemy;
    Image fill, lag;
    TextMeshProUGUI nameText;
    // ★ 2026-10-27：詳細を見ている間、枠を光らせてHPの数字を重ねる（HPバーを2つに増やさない）
    static EnemyController highlighted;
    Image glow;
    TextMeshProUGUI hpText;
    CanvasGroup group;
    float shown = 1f, alpha, swap;

    static int Rank(EnemyController e)
    {
        if (e == null || e.profile == null) return -1;
        switch (e.profile.enemyClass)
        {
            case EnemyClass.S: return 3;
            case EnemyClass.A: return 2;
            case EnemyClass.B: return 1;
            default: return -1;
        }
    }

    // ★ 2026-10-25：リザルトの画面の上に出たままにならないよう隠す
    public static void HideAll()
    {
        if (instance != null) instance.gameObject.SetActive(false);
    }

    public static void Register(EnemyController e)
    {
        if (Rank(e) < 1 || e.isSummoned) return;   // 魔物使いに呼ばれた狼などは出さない
        candidates.RemoveAll(c => c == null);
        if (!candidates.Contains(e)) candidates.Add(e);
        Ensure();
    }

    // プレイヤーが詳細を見た敵（脅威B以上なら、上の枠に出す）
    public static void Focus(EnemyController e)
    {
        if (Rank(e) < 1) return;
        focused = e;
        Register(e);
    }

    // 詳細を見ている敵の枠を光らせ、数字を出す。null で戻す。
    //   戻り値：その敵が上の枠に出ている（＝詳細の板にHPバーはいらない）
    public static bool Highlight(EnemyController e)
    {
        highlighted = e;
        if (e == null) return false;
        Focus(e);
        return Rank(e) >= 1 && instance != null;
    }

    static void Ensure()
    {
        if (instance != null) return;
        Sprite frame = UIArt.Get("HUD/boss_bar");
        PauseManager pause = FindObjectOfType<PauseManager>();
        Canvas canvas = pause != null && pause.pauseButton != null ? pause.pauseButton.GetComponentInParent<Canvas>() : FindObjectOfType<Canvas>();
        if (frame == null || canvas == null) return;

        RectTransform root = UITheme.NewRect("BossHP", canvas.rootCanvas.transform);
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 1f);
        root.pivot = new Vector2(0.5f, 1f);
        float width = Width;
        root.sizeDelta = new Vector2(width, width * H / W);
        // ★ 2026-10-31 戦闘画面の作り直し：いちばん上はプレイヤーのHP・MP。ボスのバーはその下の2段目
        float scale = canvas.rootCanvas.scaleFactor > 0f ? canvas.rootCanvas.scaleFactor : 1f;
        float safeTop = (Screen.height - Screen.safeArea.yMax) / scale;
        root.anchoredPosition = new Vector2(-40f, -safeTop - BattleHUDLayout.Row2Top);
        instance = root.gameObject.AddComponent<BossHealthHUD>();
        instance.group = root.gameObject.AddComponent<CanvasGroup>();
        instance.group.blocksRaycasts = false;
        instance.group.alpha = 0f;

        instance.glow = UITheme.NewPanel(root, new Color(1f, 0.85f, 0.45f, 0f), "Glow");
        instance.glow.sprite = GeneratedSprites.RadialGlow;
        instance.glow.type = Image.Type.Simple;
        UITheme.Stretch(instance.glow.rectTransform, -40f, -30f, -40f, -10f);
        instance.lag = Bar(root, new Color(1f, 0.9f, 0.7f, 0.9f), "Lag");
        instance.fill = Bar(root, new Color(0.78f, 0.12f, 0.1f), "Fill");
        Image f = UIArt.Icon(root, frame, "Frame");
        f.preserveAspect = false;
        UITheme.Stretch(f.rectTransform);
        instance.nameText = UITheme.NewText(root, "", 30f, UITheme.Text, TextAlignmentOptions.Center, "Name");
        instance.nameText.enableAutoSizing = true;
        instance.nameText.fontSizeMin = 14f; instance.nameText.fontSizeMax = 30f;
        Place(instance.nameText.rectTransform, Plate, 2f);
        instance.hpText = UITheme.NewText(root, "", 30f, Color.white, TextAlignmentOptions.Center, "HP");
        GameFonts.UseHeavy(instance.hpText);
        FocusPanel.Outline(instance.hpText, 0.3f, new Color(0.25f, 0f, 0f));
        instance.hpText.textWrappingMode = TextWrappingModes.NoWrap;
        Place(instance.hpText.rectTransform, Rect.MinMaxRect(Inner.xMin, Inner.yMin - 6f, Inner.xMax, Inner.yMax + 6f), 0f);
        instance.hpText.gameObject.SetActive(false);

        // ★ 2026-10-26：バフ・デバフの印（枠は画面のいちばん上なので、枠のすぐ下に左から並べる）
        BossHealthHUD self = instance;
        StatusIconRow row = StatusIconRow.Create(root, 46f, 6f, true,
            () => self != null && self.shownEnemy != null ? self.shownEnemy.gameObject : null);
        RectTransform rr = row.Rect;
        rr.anchorMin = rr.anchorMax = new Vector2(Inner.xMin / W, 0f);
        rr.pivot = new Vector2(0f, 1f);
        rr.sizeDelta = new Vector2(600f, 46f);
        rr.anchoredPosition = new Vector2(0f, -4f);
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

    static void Place(RectTransform rt, Rect px, float inset)
    {
        rt.anchorMin = new Vector2(px.xMin / W, 1f - px.yMax / H);
        rt.anchorMax = new Vector2(px.xMax / W, 1f - px.yMin / H);
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
    }

    static bool Alive(EnemyController e) => e != null && e.HPRatio > 0f;

    EnemyController Pick()
    {
        if (Alive(focused)) return focused;
        focused = null;
        candidates.RemoveAll(c => !Alive(c));
        EnemyController best = null;
        foreach (EnemyController c in candidates)
        {
            if (best == null) { best = c; continue; }
            int rc = Rank(c), rb = Rank(best);
            if (rc > rb || (rc == rb && c.lastDamagedTime > best.lastDamagedTime)) best = c;
        }
        return best;
    }

    void Update()
    {
        EnemyController target = Pick();
        if (target != shownEnemy)
        {
            // 出す敵が変わった：名前を差し替え、棒をすぐ合わせる
            shownEnemy = target;
            if (target != null)
            {
                nameText.text = $"脅威{target.profile.enemyClass} {target.profile.jobName}";
                shown = target.HPRatio;
                swap = 1f;
            }
        }

        float goal = shownEnemy != null ? 1f : 0f;
        alpha = Mathf.MoveTowards(alpha, goal, Time.unscaledDeltaTime * (goal > 0f ? 3f : 1.2f));
        group.alpha = alpha;
        if (shownEnemy == null) return;

        float ratio = Mathf.Clamp01(shownEnemy.HPRatio);
        fill.fillAmount = ratio;
        shown = Mathf.MoveTowards(shown, ratio, Time.deltaTime * 0.6f);
        lag.fillAmount = Mathf.Max(shown, ratio);

        // 詳細を見ている敵なら、枠を光らせて数字を重ねる
        bool lit = highlighted != null && highlighted == shownEnemy;
        hpText.gameObject.SetActive(lit);
        if (lit) hpText.text = $"HP {Mathf.Max(0f, shownEnemy.GetCurrentHP()):0} / {shownEnemy.maxHP:0}";
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
        Color gc = glow.color;
        gc.a = Mathf.MoveTowards(gc.a, lit ? 0.45f + 0.25f * pulse : 0f, Time.unscaledDeltaTime * 4f);
        glow.color = gc;

        // 切り替わった時、名前の札が一瞬ぽんと大きくなる
        swap = Mathf.Max(0f, swap - Time.unscaledDeltaTime * 4f);
        nameText.rectTransform.localScale = Vector3.one * (1f + 0.25f * swap);
    }

    void OnDestroy()
    {
        if (instance == this) { instance = null; candidates.Clear(); focused = null; highlighted = null; }
    }
}
