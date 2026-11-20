using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ステージクリア／ゲームオーバーのリザルト画面
//
// 【前の問題】
//  灰色の板に緑のカードが並ぶだけで、何がもらえたのか、
//  いくら稼いだのかが読み取りにくかった。
//
// 【直した点】
//  ・結果の見出しを大きな帯にして、クリアと敗北で色を変えた
//  ・ゴールドと死神コインを、名前つきの札で見せた
//  ・ドロップ品は装備一覧と同じカードにして、レア度も分かるようにした
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class ResultPanelView : MonoBehaviour
{
    bool built;

    Image titleBand;
    TextMeshProUGUI titleText;
    UITheme.Chip goldChip;
    UITheme.Chip coinChip;
    TextMeshProUGUI dropHeader;

    public static ResultPanelView Attach(GameObject panel)
    {
        if (panel == null) return null;

        ResultPanelView view = panel.GetComponent<ResultPanelView>();
        if (view == null) view = panel.AddComponent<ResultPanelView>();

        view.Build();
        return view;
    }

    void Build()
    {
        if (built) return;
        built = true;

        RectTransform root = (RectTransform)transform;
        // ★ 2026-10-22：戦いの報告書（古い紙）
        UITheme.MakePanel(gameObject, UITheme.Panel);

        // 見出しの帯
        titleBand = UITheme.NewPanel(root, UITheme.PanelRaised, "TitleBand");
        UITheme.PlaceTopStretch(titleBand.rectTransform, 36f, 70f, 168f);

        titleText = FindChild<TextMeshProUGUI>("Header/ResultTitleText");
        if (titleText == null)
            titleText = UITheme.NewText(root, "", 92f, UITheme.Gold,
                TextAlignmentOptions.Center, "ResultTitleText");
        titleText.transform.SetParent(titleBand.rectTransform, false);
        UITheme.StyleText(titleText, 92f, UITheme.Gold, TextAlignmentOptions.Center);
        titleText.enableAutoSizing = true;
        titleText.fontSizeMin = 48f;
        titleText.fontSizeMax = 92f;
        UITheme.Inset(titleText.rectTransform, 24f, 10f, 24f, 10f);

        Transform header = transform.Find("Header");
        if (header != null) header.gameObject.SetActive(false);

        // 稼ぎの表示
        goldChip = UITheme.NewChip(root, "ゴールド", UITheme.Gold, "GoldChip");
        UITheme.PlaceTopLeft(goldChip.root.rectTransform, 40f, 268f, 440f, 100f);
        goldChip.value.fontSize = 40f;

        coinChip = UITheme.NewChip(root, "亡者のメダル", UITheme.DeathCoin, "CoinChip");
        UITheme.PlaceTopRight(coinChip.root.rectTransform, 40f, 268f, 440f, 100f);
        coinChip.value.fontSize = 40f;

        MoveInto("RewardArea/GoldRewardText", goldChip);
        MoveInto("RewardArea/DeathCoinRewardText", coinChip);

        Transform rewardArea = transform.Find("RewardArea");
        if (rewardArea != null)
        {
            Image img = rewardArea.GetComponent<Image>();
            if (img != null) img.color = new Color(0f, 0f, 0f, 0f);
        }

        // ドロップ品の見出し
        dropHeader = UITheme.NewText(root, "手に入れたもの", 30f, UITheme.Text,
            TextAlignmentOptions.Left, "DropHeader");
        UITheme.PlaceTopLeft(dropHeader.rectTransform, 44f, 392f, 600f, 46f);

        // ★ 2026-10-28：ゴールド・死神コインは「手に入れたもの」の一覧のカードで見せる（上の札・見出しの文字は出さない）
        goldChip.root.gameObject.SetActive(false);
        coinChip.root.gameObject.SetActive(false);
        dropHeader.gameObject.SetActive(false);

        // ドロップ品の置き場
        Transform scroll = transform.Find("DropScrollView");
        if (scroll != null)
        {
            UITheme.Inset((RectTransform)scroll, ListSide, ListTop, ListSide, ListBottom);

            Image scrollImage = scroll.GetComponent<Image>();
            if (scrollImage != null)
            {
                scrollImage.sprite = PaperSprites.Tag;
                scrollImage.type = Image.Type.Sliced;
                scrollImage.color = UITheme.PanelSunken;
            }

            // Viewportの画像はMaskが切り抜きに使うので透明にしない
            Transform viewport = scroll.Find("Viewport");
            if (viewport != null)
            {
                Image viewportImage = viewport.GetComponent<Image>();
                if (viewportImage != null) viewportImage.color = Color.white;

                Mask mask = viewport.GetComponent<Mask>();
                if (mask != null) mask.showMaskGraphic = false;

                Transform content = viewport.Find("Content");
                if (content != null)
                {
                    GridLayoutGroup grid = content.GetComponent<GridLayoutGroup>();
                    if (grid == null)
                        grid = content.gameObject.AddComponent<GridLayoutGroup>();
                    grid.padding = new RectOffset(14, 14, 14, 14);
                    grid.spacing = new Vector2(14f, 14f);
                    grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                    grid.constraintCount = 4;
                    grid.childAlignment = TextAnchor.UpperLeft;
                    grid.cellSize = new Vector2(196f, 306f);   // カードの枠の絵の縦横（2026-10-23）
                    // ★ 2026-10-28：カードは横4枚でちょうど一覧の幅いっぱいになる大きさに（ResultGridFit）
                    if (content.GetComponent<ResultGridFit>() == null) content.gameObject.AddComponent<ResultGridFit>();
                }
            }
        }

        // ボタン
        // ★ 2026-10-28：ボタンが画面の下すぎて気付きにくかったので、上へ
        StyleButton("DeathShopButton", UITheme.PanelRaised, UITheme.Text, 30f,
            null, 240f, ButtonBottom + 124f, 92f);
        StyleButton("RetryButton", UITheme.PanelRaised, UITheme.Text, 34f,
            "もう一度", 0f, 0f, 0f);
        StyleButton("HomeButton", UITheme.Accent, UITheme.LightText, 34f,
            "ホーム", 0f, 0f, 0f);

        PlaceBottomPair("RetryButton", "HomeButton", ButtonBottom, 110f);

        // ★ 2026-10-28：0章（チュートリアル）の間は「もう一度」と死神ショップのボタンを出さない。「ホームへ」を横いっぱいに
        if (StoryProgress.IsTutorialStage)
        {
            Transform retry = transform.Find("RetryButton");
            Transform shop = transform.Find("DeathShopButton");
            if (retry != null) retry.gameObject.SetActive(false);
            if (shop != null) shop.gameObject.SetActive(false);
            Transform home = transform.Find("HomeButton");
            if (home != null)
            {
                RectTransform rt = (RectTransform)home;
                rt.anchorMin = new Vector2(0f, 0f);
                rt.anchorMax = new Vector2(1f, 0f);
                rt.offsetMin = new Vector2(40f, rt.offsetMin.y);
                rt.offsetMax = new Vector2(-40f, rt.offsetMax.y);
            }
        }
    }

    void StyleButton(string name, Color bg, Color textColor, float size,
        string label, float sideMargin, float bottom, float height)
    {
        Transform t = transform.Find(name);
        if (t == null) return;

        Button button = t.GetComponent<Button>();
        if (button == null) return;

        UITheme.StyleButton(button, bg, textColor, size, label);

        if (height > 0f)
            UITheme.PlaceBottomStretch((RectTransform)t, sideMargin, bottom, height);
    }

    // 「もう一度」「ホームへ」を下に左右ならべる
    void PlaceBottomPair(string leftName, string rightName,
        float bottom, float height)
    {
        Transform left = transform.Find(leftName);
        Transform right = transform.Find(rightName);
        const float margin = 40f;
        const float gap = 20f;

        if (left != null)
        {
            RectTransform rt = (RectTransform)left;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = new Vector2(margin, 0f);
            rt.offsetMax = new Vector2(-gap * 0.5f, 0f);
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, bottom);
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, height);
        }

        if (right != null)
        {
            RectTransform rt = (RectTransform)right;
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = new Vector2(gap * 0.5f, 0f);
            rt.offsetMax = new Vector2(-margin, 0f);
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, bottom);
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, height);
        }
    }

    // 既存の数字テキストを、名前つきの札の中へ移す
    void MoveInto(string path, UITheme.Chip chip)
    {
        TextMeshProUGUI text = FindChild<TextMeshProUGUI>(path);
        if (text == null || chip == null) return;

        chip.value.gameObject.SetActive(false);
        RectTransform valueRect = chip.value.rectTransform;

        text.transform.SetParent(chip.root.rectTransform, false);
        UITheme.StyleText(text, 40f, UITheme.Text, TextAlignmentOptions.Left);
        text.overflowMode = TextOverflowModes.Overflow;

        RectTransform rt = text.rectTransform;
        rt.anchorMin = valueRect.anchorMin;
        rt.anchorMax = valueRect.anchorMax;
        rt.offsetMin = valueRect.offsetMin;
        rt.offsetMax = valueRect.offsetMax;
    }

    T FindChild<T>(string path) where T : Component
    {
        Transform t = transform.Find(path);
        return t != null ? t.GetComponent<T>() : null;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 結果に合わせて色と文言を変える
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ★ 2026-11-19 作り直し：主役を 1 つ大きく（負け＝やられた敵の札／勝ち＝初めての物か、解放された次のステージ）。
    //   中身の部品は ResultParts。docs/ADVICE_SESSION_FEEDBACK.md §6
    public void Apply(ResultSummary s, int dropCount)
    {
        Build();
        bool cleared = s.cleared;

        // ★ クリア：金の札に墨の文字／失敗：赤い札に明るい文字
        if (titleBand != null)
            titleBand.color = cleared ? UITheme.Gold : UITheme.Danger;

        if (titleText != null)
            titleText.color = cleared ? UITheme.DarkText : UITheme.LightText;

        // ★ 戦闘中の一時停止ボタンが見出しに重なるので隠す
        PauseManager pause = FindObjectOfType<PauseManager>();
        if (pause != null && pause.pauseButton != null)
        {
            pause.pauseButton.gameObject.SetActive(false);
            Transform controls = pause.pauseButton.transform.parent != null ? pause.pauseButton.transform.parent.Find("BattleControls") : null;
            if (controls != null) controls.gameObject.SetActive(false);   // ★ 2026-10-26「自動」「×1」も隠す
        }
        // ★ 自動スキルの印は後から作られて前に出るため、手に入れたものの一覧に重なっていた。隠す（2026-10-23）
        AutoSkillBadge.HideAll();
        BossHealthHUD.HideAll();   // ★ ボスのHPバーがリザルトの上に出たままだった

        if (dropHeader != null)
            dropHeader.text = dropCount > 0
                ? $"手に入れたもの　{dropCount}個" : "手に入れたもの";

        Layout(s, dropCount);
        ApplyArt(cleared);
        ShowList(dropCount > 0);
        LayoutButtons(s);
    }

    // ━━━ 上から順に積む：主役 → 稼ぎ → 「次」の帯 → 手に入れた物の一覧 ━━━
    RectTransform body;
    Button nextButton, equipButton;
    public RectTransform HeroCardSlot { get; private set; }   // 初めて手に入れた物の札を入れる所（ResultManager が入れる）

    void Layout(ResultSummary s, int dropCount)
    {
        RectTransform root = (RectTransform)transform;
        if (body != null) Destroy(body.gameObject);
        Transform detail = root.Find("FoeDetail");
        if (detail != null) Destroy(detail.gameObject);
        body = UITheme.NewRect("ResultBody", root);
        UITheme.Stretch(body);
        HeroCardSlot = null;

        float y = ListTop;
        bool hero = false;   // 主役がある時は、手に入れた物を小さく（横 5 枚）
        if (!s.cleared)
        {
            float y0 = y;
            y = ResultParts.Foes(body, y, f => ResultParts.ShowFoeDetail(root, f));
            hero = y > y0;
            y = ResultParts.Recommend(body, y, s);
            y = ResultParts.Earnings(body, y, s.gold, s.coins);
        }
        else if (s.HasHeroItem)
        {
            y = ResultParts.HeroItem(body, y, s, out RectTransform slot);
            HeroCardSlot = slot;
            hero = true;
            y = ResultParts.Earnings(body, y, s.gold, s.coins);
            y = ResultParts.NextStrip(body, y, s.nextStage);
        }
        else if (s.firstClear && s.nextStage != null)
        {
            y = ResultParts.HeroNextStage(body, y, s);
            hero = true;
            y = ResultParts.Earnings(body, y, s.gold, s.coins);
        }
        else
        {
            y = ResultParts.Earnings(body, y, s.gold, s.coins);
            y = ResultParts.NextStrip(body, y, s.nextStage);
        }

        Transform scroll = transform.Find("DropScrollView");
        if (scroll == null) return;
        // 額の縁（FrameBorder）が一覧の外に来る分だけ空ける
        UITheme.Inset((RectTransform)scroll, ListSide, y + FrameBorder - 6f + (y > ListTop ? 0f : ListTopGap - 38f), ListSide, ListBottom);
        Transform content = scroll.Find("Viewport/Content");
        GridLayoutGroup grid = content != null ? content.GetComponent<GridLayoutGroup>() : null;
        if (grid != null)
        {
            grid.constraintCount = hero ? 5 : 4;
            ResultGridFit fit = content.GetComponent<ResultGridFit>();
            if (fit != null) fit.Refit();
        }
    }

    // 手に入れた物が無い時は、一覧（額）を出さない
    void ShowList(bool show)
    {
        Transform scroll = transform.Find("DropScrollView");
        if (scroll != null) scroll.gameObject.SetActive(show);
        if (lootFrame != null) lootFrame.gameObject.SetActive(show);
    }

    // 下のボタン。勝ち：もう一度／ホーム／次へ（主役）。負け：ホーム／装備／もう一度（主役）
    void LayoutButtons(ResultSummary s)
    {
        if (nextButton != null) { Destroy(nextButton.gameObject); nextButton = null; }
        if (equipButton != null) { Destroy(equipButton.gameObject); equipButton = null; }
        if (s.tutorial) return;   // 0章は「ホーム」だけ（Build で置いた形のまま）

        RectTransform root = (RectTransform)transform;
        RectTransform retry = transform.Find("RetryButton") as RectTransform;
        RectTransform home = transform.Find("HomeButton") as RectTransform;
        var row = new List<(RectTransform rt, float weight)>();
        if (s.cleared)
        {
            bool next = s.onNext != null;
            if (retry != null) row.Add((retry, 1f));
            if (home != null) row.Add((home, 1f));
            if (next)
            {
                nextButton = ResultParts.MakeButton(root, "NextButton", "次へ ＞", true, 34f, s.onNext);
                row.Add(((RectTransform)nextButton.transform, 1.5f));
            }
            StyleButton("RetryButton", UITheme.PanelRaised, UITheme.Text, 34f, "もう一度", 0f, 0f, 0f);
            StyleButton("HomeButton", next ? UITheme.PanelRaised : UITheme.Accent, next ? UITheme.Text : UITheme.LightText, 34f, "ホーム", 0f, 0f, 0f);
        }
        else
        {
            if (home != null) row.Add((home, 1f));
            if (s.onEquip != null)
            {
                equipButton = ResultParts.MakeButton(root, "EquipButton", "装備", false, 34f, s.onEquip);
                row.Add(((RectTransform)equipButton.transform, 1f));
            }
            if (retry != null) row.Add((retry, 1.5f));
            StyleButton("HomeButton", UITheme.PanelRaised, UITheme.Text, 34f, "ホーム", 0f, 0f, 0f);
            StyleButton("RetryButton", UITheme.Accent, UITheme.LightText, 34f, "もう一度", 0f, 0f, 0f);
        }
        ResultParts.PlaceRow(row, ButtonBottom, 110f);
    }

    // ━━━ ★ 2026-10-25：生成AIの絵（UI/Result）━━━
    //   紙＝戦いの報告書（封蝋は伸ばすとゆがむので別の絵で上に）、見出し＝勝ち：金の月桂樹の赤い旗／負け：割れたコアの黒い破れ旗、
    //   稼ぎ＝木の札（左の丸にお金の印）、助言＝釘で留めた紙切れ、手に入れたもの＝赤い布張りの木の盆。勝ちは旗の後ろにきらめき
    Image seal, sparkle;
    Image lootFrame, lootOrnament;

    static Sprite Art(string name) => UIArt.Get("Result/" + name);

    void ApplyArt(bool cleared)
    {
        Sprite paper = Art("report_paper");
        if (paper == null) return;   // 絵がまだ無い時は、以前の見た目のまま
        RectTransform root = (RectTransform)transform;
        const float Px = 4f;         // 絵の1ドットを、画面で何ユニットにするか

        Image bg = GetComponent<Image>();
        if (bg != null) Sliced(bg, paper, Px);

        // 見出しの旗
        if (titleBand != null)
        {
            Sprite band = Art(cleared ? "banner_victory" : "banner_defeat");
            if (band != null)
            {
                UITheme.PlaceTopStretch(titleBand.rectTransform, 20f, 46f, 200f);
                Sliced(titleBand, band, 200f / band.rect.height);
                titleBand.color = Color.white;
                if (titleText != null)
                {
                    UITheme.Inset(titleText.rectTransform, 150f, 36f, 150f, 44f);
                    titleText.color = cleared ? UITheme.LightText : new Color(1f, 0.78f, 0.72f);
                    titleText.outlineWidth = 0.18f;
                    titleText.outlineColor = new Color32(30, 8, 6, 255);
                }
            }
        }

        // 勝ち：旗の後ろのきらめき（旗より奥）
        if (sparkle == null)
        {
            sparkle = MakeImage(root, Art("sparkle"), "VictorySparkle");
            if (sparkle != null && titleBand != null) sparkle.transform.SetSiblingIndex(titleBand.transform.GetSiblingIndex());
        }
        if (sparkle != null)
        {
            Place(sparkle.rectTransform, 0f, 146f, 300f, 300f);
            sparkle.gameObject.SetActive(cleared);
        }

        // 封蝋：旗の下の真ん中に下げる
        if (seal == null) seal = MakeImage(root, Art("report_seal"), "ReportSeal");
        if (seal != null) Place(seal.rectTransform, 0f, 250f, 92f, 92f * seal.sprite.rect.height / seal.sprite.rect.width);

        // 稼ぎの札（木の札、左の丸にお金の印）
        Sprite plaque = Art("plaque");
        foreach (UITheme.Chip chip in new[] { goldChip, coinChip })
        {
            if (chip.root == null || plaque == null) continue;
            Sliced(chip.root, plaque, 100f / plaque.rect.height);
            chip.root.color = Color.white;
            Transform dot = chip.root.transform.Find("Dot");
            if (dot != null) ((RectTransform)dot).anchoredPosition = new Vector2(26f, 0f);
            chip.label.color = new Color(0.95f, 0.85f, 0.65f);
            chip.label.rectTransform.offsetMin = new Vector2(100f, chip.label.rectTransform.offsetMin.y);
            // 数字（もとの GoldRewardText などを札に移した物）も、木の上で読めるよう明るく
            foreach (TextMeshProUGUI t in chip.root.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (t == chip.label) continue;
                t.color = UITheme.LightText;
                t.rectTransform.offsetMin = new Vector2(100f, t.rectTransform.offsetMin.y);
            }
        }

        // 手に入れたもの：木の盆
        Transform scroll = transform.Find("DropScrollView");
        // ★ 2026-10-25 作り直し：真正面から見た木の額（縁だけ伸ばす）＋中は赤い布の模様を敷き詰める＋上の真ん中に飾り
        Sprite frameArt = Art("loot_frame"), velvet = Art("velvet_tile");
        if (scroll != null && frameArt != null && velvet != null)
        {
            Image img = scroll.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = velvet;
                img.type = Image.Type.Tiled;
                img.pixelsPerUnitMultiplier = 1f / Px;
                img.color = Color.white;
            }
            if (lootFrame == null)
            {
                lootFrame = MakeImage((RectTransform)scroll.parent, frameArt, "LootFrame");
                lootFrame.preserveAspect = false;
                lootFrame.type = Image.Type.Sliced;
                lootFrame.fillCenter = false;
                lootFrame.pixelsPerUnitMultiplier = 1f / Px;
                lootOrnament = MakeImage(lootFrame.rectTransform, Art("loot_ornament"), "Ornament");
            }
            // ★ 額の縁は、一覧の四角の外側に置く（以前は縁がカードの左にかぶって、カードが切れて見えた）
            lootFrame.pixelsPerUnitMultiplier = frameArt.border.x / FrameBorder;   // 縁の太さを FrameBorder に
            RectTransform fr = lootFrame.rectTransform;
            RectTransform sr = (RectTransform)scroll;
            fr.anchorMin = sr.anchorMin; fr.anchorMax = sr.anchorMax;
            fr.pivot = sr.pivot;
            fr.offsetMin = sr.offsetMin - new Vector2(FrameBorder - 6f, FrameBorder - 6f);
            fr.offsetMax = sr.offsetMax + new Vector2(FrameBorder - 6f, FrameBorder - 6f);
            // カードは横4枚に収める（額の内側の幅に合わせて小さめに）
            Transform content = scroll.Find("Viewport/Content");
            GridLayoutGroup grid = content != null ? content.GetComponent<GridLayoutGroup>() : null;
            if (grid != null)
            {
                grid.padding = new RectOffset(12, 12, 14, 14);
                grid.spacing = new Vector2(10f, 12f);
                grid.childAlignment = TextAnchor.UpperLeft;   // 大きさは ResultGridFit が横4枚に合わせる
            }
            lootFrame.transform.SetSiblingIndex(scroll.GetSiblingIndex() + 1);
            if (lootOrnament != null)
            {
                RectTransform orr = lootOrnament.rectTransform;
                orr.anchorMin = orr.anchorMax = new Vector2(0.5f, 1f);
                orr.pivot = new Vector2(0.5f, 1f);
                orr.anchoredPosition = Vector2.zero;
                orr.sizeDelta = lootOrnament.sprite.rect.size * Px;
            }
        }
        if (dropHeader != null) dropHeader.color = UITheme.Text;
    }

    // 9スライスの絵を、1ドット＝px ユニットの大きさで張る
    static void Sliced(Image img, Sprite sprite, float px)
    {
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        // 絵（100 ドット＝1ユニット）の1ドットが、画面で px ユニットになる
        img.pixelsPerUnitMultiplier = 1f / Mathf.Max(0.01f, px);
    }

    static Image MakeImage(RectTransform parent, Sprite sprite, string name)
    {
        if (sprite == null) return null;
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Image img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }

    // 上の真ん中から y の所に、中心を置く
    static void Place(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
    }

    // ★ 2026-10-28：一覧は封蝋のすぐ下から。下はボタンの上まで（ボタンを上げた分、一覧の下も上がる）
    const float ListTop = 316f, ButtonBottom = 230f, ListBottom = ButtonBottom + 124f + 92f + 56f;
    // 手に入れたものの一覧の左右の余白・上の余白（額の縁が一覧の外に来るように。額の縁は FrameBorder の太さ）
    const float ListSide = 76f, ListTopGap = 20f, FrameBorder = 44f;
}

// ★ 2026-10-28：結果の一覧のカードを、横4枚でちょうど幅いっぱいになる大きさにする（カードの縦横の比はそのまま）
[RequireComponent(typeof(GridLayoutGroup))]
public class ResultGridFit : MonoBehaviour
{
    const float Aspect = 306f / 196f;
    GridLayoutGroup grid;
    float lastWidth = -1f;

    public void Refit() => lastWidth = -1f;   // 列の数を変えた時に呼ぶ

    void LateUpdate()
    {
        if (grid == null) grid = GetComponent<GridLayoutGroup>();
        RectTransform parent = transform.parent as RectTransform;   // Viewport の幅
        float width = parent != null ? parent.rect.width : ((RectTransform)transform).rect.width;
        if (width <= 0f || Mathf.Approximately(width, lastWidth)) return;
        lastWidth = width;
        int columns = Mathf.Max(1, grid.constraintCount);
        float w = (width - grid.padding.left - grid.padding.right - grid.spacing.x * (columns - 1)) / columns;
        grid.cellSize = new Vector2(Mathf.Floor(w), Mathf.Floor(w * Aspect));
    }
}
