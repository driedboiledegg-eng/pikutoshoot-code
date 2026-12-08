using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ホーム画面の見た目を整える
//
// 【前の問題】
//  ・水色・黄色・黄緑・茶色が混ざった仮の色のままで、
//    どこが押せる場所なのか分からない
//  ・上の数字が3つ並んでいるだけで、どれがゴールドで
//    どれが死神コインなのか分からない
//  ・下のタブが全部同じ見た目で、今どのタブにいるのか分からない
//
// 【直した点】
//  ・暗い色でそろえて、押せるものだけ明るくする
//  ・所持数に丸い印と名前を付ける
//  ・選択中のタブを金色にする
//
// シーンを直接編集するとズレやすいので、起動時にコードで整える。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class HomeUIStyler : MonoBehaviour
{
    HomeSceneManager manager;
    bool built;

    Button[] navButtons = new Button[5];
    HomeTab[] navTabs =
    {
        HomeTab.Shop, HomeTab.Achievement, HomeTab.Expedition,
        HomeTab.Strengthen, HomeTab.Encyclopedia
    };

    // HomeSceneManager から呼ばれる入口
    public static HomeUIStyler Apply(HomeSceneManager owner)
    {
        if (owner == null) return null;

        HomeUIStyler styler = owner.GetComponent<HomeUIStyler>();
        if (styler == null) styler = owner.gameObject.AddComponent<HomeUIStyler>();

        styler.manager = owner;
        styler.Build();
        return styler;
    }

    void Build()
    {
        if (built) return;
        built = true;

        Canvas canvas = FindHomeCanvas();
        if (canvas == null) return;

        StyleBackground(canvas);
        HideLeftovers(canvas);
        StyleTopBar(canvas);
        StyleBottomNav(canvas);
        StyleMainContent(canvas);
        AvoidScreenCutout(canvas);
        FitGridsToWidth(canvas);
        SetupExpedition();
    }

    // ★ 2026-10-23：初期のころの「pikutoshoot」の文字と「ステージかいし」ボタン（画面の真ん中）。
    //   いつもは紙のパネルの後ろに隠れていたが、背景の絵を見せるタブ（図鑑など）で透けて見えたので消す
    void HideLeftovers(Canvas canvas)
    {
        foreach (string n in new[] { "TitleText", "StartButton" })
        {
            Transform t = canvas.transform.Find(n);
            if (t != null) t.gameObject.SetActive(false);
        }
    }

    // ★ 列の数が決まったカードの並びが、縦長の iPhone の横幅に収まらない時は縮めて収める（GridFitWidth）
    void FitGridsToWidth(Canvas canvas)
    {
        foreach (GridLayoutGroup grid in canvas.GetComponentsInChildren<GridLayoutGroup>(true))
            if (grid.GetComponent<GridFitWidth>() == null)
                grid.gameObject.AddComponent<GridFitWidth>();
    }

    // ★ iPhone の画面上の切り欠き（Dynamic Island・ノッチ）に、上の帯が隠れないようにする。
    //   切り欠きの分（Screen.safeArea の外側）だけ、上の帯と中身を下げる。切り欠きの無い画面では何もしない
    void AvoidScreenCutout(Canvas canvas)
    {
        // ★ 2026-10-23：1回だけの計算では、画面の倍率が決まる前だとずれたままだった。変わるたびに置き直す
        SafeAreaFitter.Attach(canvas);
    }

    // ★ ホームのパネルが乗っているCanvasを探す
    //
    //   スキル発動の演出などが自前のCanvasを常駐させているため、
    //   FindObjectOfTypeだとそちらを掴んでしまうことがある。
    //   その場合、演出用のCanvas（最前面）に暗い背景を貼ってしまい、
    //   戦闘から戻ったときに画面が真っ暗になっていた。
    Canvas FindHomeCanvas()
    {
        if (manager != null)
        {
            GameObject[] panels =
            {
                manager.expeditionPanel, manager.strengthenPanel,
                manager.shopPanel, manager.encyclopediaPanel,
                manager.achievementPanel,
            };

            foreach (GameObject panel in panels)
            {
                if (panel == null) continue;
                Canvas found = panel.GetComponentInParent<Canvas>(true);
                if (found != null) return found;
            }
        }

        // 保険：MainContentを持っているCanvasを探す
        foreach (Canvas c in FindObjectsOfType<Canvas>(true))
            if (c.transform.Find("MainContent") != null) return c;

        return null;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 画面全体の背景
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void StyleBackground(Canvas canvas)
    {
        Transform existing = canvas.transform.Find("ThemeBackground");
        if (existing != null) { themeBack = existing.GetComponent<Image>(); return; }

        // ★ 木の机（木目を敷き詰める）。紙の書類がこの上に置かれている
        Image back = UITheme.NewPanel(canvas.transform,
            UITheme.Background, "ThemeBackground");
        themeBack = back;
        // ★ 2026-10-23：冒険者の部屋の机の絵（生成AI）。画面いっぱいに（はみ出す分は切れる）
        Sprite room = UIArt.Get("Backgrounds/home");
        if (room != null)
        {
            back.sprite = room; back.type = Image.Type.Simple; back.color = Color.white;
            RectTransform rr = back.rectTransform;
            rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 0.5f);
            AspectRatioFitter fit = back.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = room.rect.width / room.rect.height;
            back.transform.SetAsFirstSibling();
            return;
        }
        UITheme.Stretch(back.rectTransform);
        back.transform.SetAsFirstSibling();
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 上の所持数バー
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void StyleTopBar(Canvas canvas)
    {
        Transform topBar = canvas.transform.Find("TopBar");
        if (topBar == null) return;

        // ★ 2026-11-27 上の帯は、星空の上の暗い帯（下に細い線）。所持の窓は左から 3 つ、数字は右寄せで大きく
        UITheme.MakePanel(topBar.gameObject, new Color(UITheme.FillSunken.r, UITheme.FillSunken.g, UITheme.FillSunken.b, 0.9f));
        if (topBar.Find("BottomLine") == null)
        {
            Image line = UITheme.NewPanel(topBar, UITheme.Line, "BottomLine");
            UITheme.PlaceBottomStretch(line.rectTransform, 0f, 0f, 4f);
        }

        WrapCurrency(topBar, "GoldText", "ゴールド", UITheme.Gold, 24f, 224f);
        WrapCurrency(topBar, "SkillPointTex", "スキルのかけら", UITheme.Shard, 260f, 224f);
        WrapCurrency(topBar, "DeathCoinText", "亡者のメダル", UITheme.DeathCoin, 496f, 224f);
        AddSettingsButton(topBar);
    }

    // 右端に「設定」ボタン（音量・フレームレート・データ削除など。SettingsPanel）
    void AddSettingsButton(Transform topBar)
    {
        if (topBar.Find("SettingsButton") != null) return;

        Image bg = UITheme.NewPanel(topBar, UITheme.PanelRaised, "SettingsButton", true);
        TextMeshProUGUI settingsLabel = UITheme.NewText(bg.rectTransform, "設定", 30f, UITheme.Text, TextAlignmentOptions.Center, "Label");
        Button button = bg.gameObject.AddComponent<Button>();
        UITheme.StyleButton(button, UITheme.PanelRaised, UITheme.Text, 26f);
        UITheme.PlaceTopRight(bg.rectTransform, 16f, 17f, 160f, 86f);
        HitPad.Add(bg.rectTransform, 16f, 14f, 16f, 17f);   // ★ 2026-12-08 押せる所を広げる
        // ★ 歯車の印（2026-10-22）
        Sprite gear = UIArt.Get("Icons/icon_settings");
        if (gear != null)
        {
            Image gi = UIArt.Icon(bg.rectTransform, gear, "Gear");
            RectTransform gr = gi.rectTransform;
            gr.anchorMin = new Vector2(0.06f, 0.15f); gr.anchorMax = new Vector2(0.44f, 0.85f);
            gr.offsetMin = gr.offsetMax = Vector2.zero;
            RectTransform lr = settingsLabel.rectTransform;
            lr.anchorMin = new Vector2(0.42f, 0f); lr.anchorMax = new Vector2(1f, 1f);
            lr.offsetMin = lr.offsetMax = Vector2.zero;
        }
        button.onClick.AddListener(SettingsPanel.Open);
    }

    // 数字だけのテキストを、丸い印と名前の付いたチップに入れ直す
    void WrapCurrency(Transform topBar, string textName, string label,
        Color dotColor, float x, float width)
    {
        Transform textObj = topBar.Find(textName);
        if (textObj == null) return;

        TextMeshProUGUI tmp = textObj.GetComponent<TextMeshProUGUI>();
        if (tmp == null) return;

        // すでにチップの中にいるなら何もしない
        if (textObj.parent != topBar) return;

        UITheme.Chip chip = UITheme.NewChip(topBar, label, dotColor, textName + "Chip");
        UITheme.PlaceTopLeft(chip.root.rectTransform, x, 17f, width, 86f);

        // 数字は他のスクリプトが書き換えるので、元のテキストを使い続ける
        chip.value.gameObject.SetActive(false);

        RectTransform valueRect = chip.value.rectTransform;
        textObj.SetParent(chip.root.rectTransform, false);
        UITheme.StyleText(tmp, 36f, UITheme.Text, TextAlignmentOptions.MidlineRight);
        tmp.fontStyle |= FontStyles.Bold;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;

        // 枠からはみ出す設定（Ellipsis）だと、高さが少し足りないだけで
        // 数字がまるごと消えてしまうので、はみ出しを許可する
        tmp.overflowMode = TextOverflowModes.Overflow;

        RectTransform tr = (RectTransform)textObj;
        tr.anchorMin = valueRect.anchorMin;
        tr.anchorMax = valueRect.anchorMax;
        tr.offsetMin = valueRect.offsetMin;
        tr.offsetMax = valueRect.offsetMax;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 下のタブ
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void StyleBottomNav(Canvas canvas)
    {
        Transform nav = canvas.transform.Find("BottomNav");
        if (nav == null) return;

        UITheme.MakePanel(nav.gameObject, UITheme.Panel);

        string[] names =
        {
            "ShopButton", "AchievementButton", "ExpeditionButton",
            "StrengthenButton", "EncyclopediaButton"
        };

        const float margin = 12f;

        // ★ 2026-11-25 下の帯の 5 つのタブをやめた（docs/SCREEN_PLAN.md §9）。ホームのボタンで画面を開き、「戻る」でホームへ帰る
        //   帯はホームでは出さない（SetTab）。ほかの画面では「戻る」だけを置く
        for (int i = 0; i < names.Length; i++)
        {
            Transform t = nav.Find(names[i]);
            if (t != null) t.gameObject.SetActive(false);
        }
        homeCanvas = canvas;
        Button back = HomeKit.Button(nav, "戻る", HomeKit.Btn.Normal, () => { if (manager != null) manager.SwitchTab(HomeTab.Expedition); }, 40f, "BackButton");
        HomeKit.Fill((RectTransform)back.transform, margin, 20f, margin, 20f);

        SetTab(HomeTab.Expedition);
    }

    // 今いるタブだけ金色にする
    Canvas homeCanvas;
    public void SetTab(HomeTab tab)
    {
        ApplyTabBackground(tab);
        SafeAreaFitter.SetNavHidden(homeCanvas, tab == HomeTab.Expedition || tab == HomeTab.Strengthen || tab == HomeTab.Shop || tab == HomeTab.Encyclopedia);   // ★ 2026-11-26 強化（鍛える・分解）・店・図鑑は 1 段目に「戻る」がある
        for (int i = 0; i < navButtons.Length; i++)
        {
            if (navButtons[i] == null) continue;

            bool selected = navTabs[i] == tab;
            UITheme.StyleButton(navButtons[i],
                selected ? UITheme.Gold : UITheme.PanelRaised,
                selected ? UITheme.DarkText : UITheme.Text,
                selected ? 26f : 24f);
            PlaceNavIcon(navButtons[i], NavIcons[i], selected);
        }
    }

    // ★ 2026-10-23：タブごとの背景の絵（ショップ＝夜の店、実績＝獲物と勲章の広間、図鑑＝書斎）。
    //   絵の無いタブは冒険者の部屋の机。絵のあるタブは、紙のパネルを透かして絵を見せる
    Image themeBack;
    static readonly Dictionary<HomeTab, string> TabBackgrounds = new Dictionary<HomeTab, string>
    {
        { HomeTab.Shop, "Backgrounds/shop" },
        { HomeTab.Achievement, "Backgrounds/achievement" },
        { HomeTab.Encyclopedia, "Backgrounds/encyclopedia" },
        { HomeTab.Strengthen, "Backgrounds/forge" },
    };

    void ApplyTabBackground(HomeTab tab)
    {
        if (themeBack == null) return;
        Sprite s = TabBackgrounds.TryGetValue(tab, out string path) ? UIArt.Get(path) : null;
        bool own = s != null;
        if (!own) s = UIArt.Get("Backgrounds/home");
        if (s == null) return;
        themeBack.sprite = s;
        themeBack.color = Color.white;
        AspectRatioFitter fit = themeBack.GetComponent<AspectRatioFitter>();
        if (fit != null) fit.aspectRatio = s.rect.width / s.rect.height;

        GameObject panel = PanelFor(tab);
        if (own && panel != null)
        {
            Image pi = panel.GetComponent<Image>();
            if (pi != null) pi.color = new Color(pi.color.r, pi.color.g, pi.color.b, 0f);
        }
    }

    GameObject PanelFor(HomeTab tab)
    {
        if (manager == null) return null;
        switch (tab)
        {
            case HomeTab.Shop: return manager.shopPanel;
            case HomeTab.Achievement: return manager.achievementPanel;
            case HomeTab.Encyclopedia: return manager.encyclopediaPanel;
            case HomeTab.Strengthen: return manager.strengthenPanel;
            default: return null;
        }
    }

    // ★ 下のメニューのアイコン（2026-10-22）：上にアイコン、下に文字
    static readonly string[] NavIcons = { "nav_shop", "nav_achievement", "nav_hunt", "nav_strengthen", "nav_codex" };

    void PlaceNavIcon(Button button, string iconName, bool selected)
    {
        Sprite s = UIArt.Get("Icons/" + iconName);
        if (s == null) return;
        Transform t = button.transform.Find("NavIcon");
        Image icon = t != null ? t.GetComponent<Image>() : UIArt.Icon(button.transform, s, "NavIcon");
        RectTransform ir = icon.rectTransform;
        ir.anchorMin = new Vector2(0.18f, 0.36f); ir.anchorMax = new Vector2(0.82f, 0.94f);
        ir.offsetMin = ir.offsetMax = Vector2.zero;
        ir.localScale = Vector3.one * (selected ? 1.12f : 1f);
        TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null)
        {
            RectTransform lr = label.rectTransform;
            lr.anchorMin = new Vector2(0f, 0.02f); lr.anchorMax = new Vector2(1f, 0.38f);
            lr.offsetMin = lr.offsetMax = Vector2.zero;
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 中身のパネル（各タブ）の背景をそろえる
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void StyleMainContent(Canvas canvas)
    {
        Transform main = canvas.transform.Find("MainContent");
        if (main == null) return;

        Image mainImage = main.GetComponent<Image>();
        if (mainImage != null) mainImage.color = new Color(0f, 0f, 0f, 0f);

        string[] panels =
        {
            "AchievementPanel", "ExpeditionPanel",
            "StrengthenPanel", "EncyclopediaPanel", "EquipmentPanel"
        };

        foreach (string name in panels)
        {
            Transform t = main.Find(name);
            if (t == null) continue;
            // ★ 2026-11-27 各タブは星空の上にじかに置く（板で囲まない。中の部品が自分の板を持つ）
            Image pi = t.GetComponent<Image>();
            if (pi != null) { pi.sprite = null; pi.color = new Color(0f, 0f, 0f, 0f); pi.raycastTarget = false; }
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 討伐タブ（ホームの主役）の中身
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void SetupExpedition()
    {
        if (manager == null || manager.expeditionPanel == null) return;

        // ★ 2026-11-25 新しいホーム（前は手配書の画面 HomeExpeditionView）
        if (manager.expeditionPanel.GetComponent<HomeMenuView>() == null)
            manager.expeditionPanel.AddComponent<HomeMenuView>();
    }
}
