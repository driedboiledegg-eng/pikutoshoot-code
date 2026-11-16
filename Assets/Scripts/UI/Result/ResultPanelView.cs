using UnityEngine;
using UnityEngine.UI;
using TMPro;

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
            "ホームへ", 0f, 0f, 0f);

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
    public void Apply(bool cleared, int dropCount)
    {
        Build();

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

        ApplyAdvice(!cleared && GameOverAdvice.HasAdvice);
        ApplyArt(cleared);
    }

    // ━━━ ★ 2026-10-25：生成AIの絵（UI/Result）━━━
    //   紙＝戦いの報告書（封蝋は伸ばすとゆがむので別の絵で上に）、見出し＝勝ち：金の月桂樹の赤い旗／負け：割れたコアの黒い破れ旗、
    //   稼ぎ＝木の札（左の丸にお金の印）、助言＝釘で留めた紙切れ、手に入れたもの＝赤い布張りの木の盆。勝ちは旗の後ろにきらめき
    Image seal, sparkle, crack;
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

        // 助言：釘で留めた紙切れ。題の左に割れたコアの印
        Sprite note = Art("note");
        if (adviceBox != null && note != null)
        {
            Sliced(adviceBox, note, Px);
            adviceBox.color = Color.white;
            UITheme.PlaceTopStretch(adviceTitle.rectTransform, 96f, 30f, 48f);
            UITheme.PlaceTopStretch(adviceBody.rectTransform, 52f, 84f, AdviceHeight - 110f);
            if (crack == null)
            {
                crack = MakeImage(adviceBox.rectTransform, Art("crack"), "DefeatCrack");
                if (crack != null)
                {
                    RectTransform cr = crack.rectTransform;
                    cr.anchorMin = cr.anchorMax = new Vector2(0f, 1f);
                    cr.pivot = new Vector2(0f, 1f);
                    cr.anchoredPosition = new Vector2(40f, -22f);
                    cr.sizeDelta = new Vector2(52f, 52f * crack.sprite.rect.height / crack.sprite.rect.width);
                }
            }
        }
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

    // ★ ゲームオーバー：次に勝つための助言を、稼ぎの下に出す（手に入れたものは下へずらす）（2026-10-25）
    const float AdviceTop = 300f, AdviceHeight = 250f;
    // ★ 2026-10-28：一覧は封蝋のすぐ下から。下はボタンの上まで（ボタンを上げた分、一覧の下も上がる）
    const float ListTop = 316f, ButtonBottom = 230f, ListBottom = ButtonBottom + 124f + 92f + 56f;
    // 手に入れたものの一覧の左右の余白・上の余白（額の縁が一覧の外に来るように。額の縁は FrameBorder の太さ）
    const float ListSide = 76f, ListTopGap = 20f, FrameBorder = 44f;
    Image adviceBox;
    TextMeshProUGUI adviceTitle, adviceBody;
    // ★ 2026-11-01 おすすめの武器・スキルの段（助言の紙の下の方。ある時だけ紙を伸ばす）
    const float RecHeight = 176f;
    RectTransform recRow;
    float AdviceH => AdviceHeight + (HasRecs ? RecHeight : 0f);
    static bool HasRecs => GameOverAdvice.HasAdvice
        && ((GameOverAdvice.Current.weapons != null && GameOverAdvice.Current.weapons.Count > 0)
         || (GameOverAdvice.Current.skills != null && GameOverAdvice.Current.skills.Count > 0));

    void ApplyAdvice(bool show)
    {
        RectTransform root = (RectTransform)transform;
        if (show && adviceBox == null)
        {
            adviceBox = UITheme.NewPanel(root, UITheme.PanelSunken, "AdviceBox");
            UITheme.PlaceTopStretch(adviceBox.rectTransform, 36f, AdviceTop, AdviceHeight);
            adviceTitle = UITheme.NewText(adviceBox.rectTransform, "", 34f, UITheme.Danger, TextAlignmentOptions.TopLeft, "AdviceTitle");
            UITheme.PlaceTopStretch(adviceTitle.rectTransform, 28f, 18f, 48f);
            adviceBody = UITheme.NewText(adviceBox.rectTransform, "", 27f, UITheme.Text, TextAlignmentOptions.TopLeft, "AdviceBody");
            UITheme.PlaceTopStretch(adviceBody.rectTransform, 28f, 72f, AdviceHeight - 86f);
            adviceBody.enableAutoSizing = true;
            adviceBody.fontSizeMin = 20f;
            adviceBody.fontSizeMax = 27f;
        }
        if (adviceBox != null) adviceBox.gameObject.SetActive(show);
        if (show)
        {
            adviceTitle.text = "次に勝つために：" + GameOverAdvice.Current.title;
            adviceBody.text = GameOverAdvice.Current.body;
            UITheme.PlaceTopStretch(adviceBox.rectTransform, 36f, AdviceTop, AdviceH);
            BuildRecommend();
        }

        // 手に入れたものの見出しと一覧を、助言の分だけ下へ
        float shift = show ? AdviceH + 16f : 0f;
        Transform scroll = transform.Find("DropScrollView");
        if (scroll != null) UITheme.Inset((RectTransform)scroll, ListSide, ListTop + shift + ListTopGap, ListSide, ListBottom);
    }

    // ★ 2026-11-01 おすすめ：図鑑で見つけている武器・スキルの中から、助言に合う物を並べる。長押しで説明
    void BuildRecommend()
    {
        if (recRow != null) { Destroy(recRow.gameObject); recRow = null; }
        if (!HasRecs || adviceBox == null) return;
        recRow = UITheme.NewRect("Recommend", adviceBox.rectTransform);
        recRow.anchorMin = new Vector2(0f, 0f); recRow.anchorMax = new Vector2(1f, 0f);
        recRow.pivot = new Vector2(0.5f, 0f);
        recRow.offsetMin = new Vector2(52f, 26f); recRow.offsetMax = new Vector2(-52f, 26f + RecHeight - 26f);

        TextMeshProUGUI head = UITheme.NewText(recRow, "おすすめ", 26f, UITheme.Danger, TextAlignmentOptions.MidlineLeft, "Label");
        head.fontStyle = FontStyles.Bold;
        RectTransform hr = head.rectTransform;
        hr.anchorMin = new Vector2(0f, 0f); hr.anchorMax = new Vector2(0f, 1f);
        hr.pivot = new Vector2(0f, 0.5f);
        hr.anchoredPosition = Vector2.zero; hr.sizeDelta = new Vector2(130f, 0f);

        float h = RecHeight - 26f, w = h * 0.76f, x = 136f;
        GameOverAdvice.Advice a = GameOverAdvice.Current;
        if (a.weapons != null)
            foreach (WeaponData d in a.weapons)
            {
                WeaponData wd = d;
                bool owned = ItemTips.IsOwned(wd);
                AddRec(x, w, h, d.iconSprite != null ? d.iconSprite : d.weaponSprite, d.weaponName, (int)d.rarity, "武器", owned, () => ItemTips.Weapon(wd));
                x += w + 10f;
            }
        if (a.skills != null)
            foreach (SkillData d in a.skills)
            {
                SkillData sd = d;
                AddRec(x, w, h, d.iconSprite, d.skillName, d.rarity, "スキル", ItemTips.IsOwned(sd), () => ItemTips.Skill(sd));
                x += w + 10f;
            }
    }

    void AddRec(float x, float w, float h, Sprite icon, string name, int rarity, string tag, bool owned, System.Func<string> tip)
    {
        GameObject card = SkillFrameCard.Create(recRow, icon, name, rarity, true, tag);
        RectTransform rt = (RectTransform)card.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(x, 0f);
        rt.sizeDelta = new Vector2(w, h);
        Graphic g = card.GetComponent<Graphic>();
        if (g != null) LongPressTip.Add(g, tip);
        if (owned)
        {
            Image pill = UITheme.NewPill(rt, "所持", new Color(0.18f, 0.55f, 0.24f), Color.white, 16f);
            foreach (Graphic pg in pill.GetComponentsInChildren<Graphic>()) pg.raycastTarget = false;
            RectTransform p = pill.rectTransform;
            p.anchorMin = p.anchorMax = new Vector2(1f, 1f);
            p.pivot = new Vector2(1f, 1f);
            p.anchoredPosition = new Vector2(0f, 0f);
            p.sizeDelta = new Vector2(54f, 26f);
        }
    }
}

// ★ 2026-10-28：結果の一覧のカードを、横4枚でちょうど幅いっぱいになる大きさにする（カードの縦横の比はそのまま）
[RequireComponent(typeof(GridLayoutGroup))]
public class ResultGridFit : MonoBehaviour
{
    const float Aspect = 306f / 196f;
    GridLayoutGroup grid;
    float lastWidth = -1f;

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
