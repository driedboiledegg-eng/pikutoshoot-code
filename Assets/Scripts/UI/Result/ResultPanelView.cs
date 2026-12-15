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
            UITheme.Inset((RectTransform)scroll, ResultParts.Side, BodyTop, ResultParts.Side, ButtonBottom + ButtonH + 42f);

            Image scrollImage = scroll.GetComponent<Image>();
            if (scrollImage != null)
            {
                Pix.Apply(scrollImage, Pix.Shape.Well, UITheme.PanelSunken);
                PixFit.Add(scrollImage);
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
        //   2026-11-27：「亡者の市」は稼ぎの帯の右の端へ（Layout で置く）
        StyleButton("DeathShopButton", UITheme.PanelRaised, UITheme.Text, 26f,
            null, 0f, 0f, 0f);
        StyleButton("RetryButton", UITheme.PanelRaised, UITheme.Text, 34f,
            "もう一度", 0f, 0f, 0f);
        StyleButton("HomeButton", UITheme.Accent, UITheme.LightText, 34f,
            "ホーム", 0f, 0f, 0f);

        PlaceBottomPair("RetryButton", "HomeButton", ButtonBottom, ButtonH);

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
                rt.offsetMin = new Vector2(ResultParts.Side, rt.offsetMin.y);
                rt.offsetMax = new Vector2(-ResultParts.Side, rt.offsetMax.y);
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
        const float margin = ResultParts.Side;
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
        ShowList(dropCount > 0);
        LayoutButtons(s);
    }

    // ━━━ 並べ方（2026-11-27 並べ直し。docs/UI_REBUILD.md §4-9）━━━
    //   上＝見出し。真ん中＝主役 → 稼ぎの帯 → 手に入れた物（物が無い時は、主役と稼ぎを空きの中ほどへ寄せる）。
    //   下＝「次」の帯 → ボタン（琥珀は右の 1 つだけ）。横は左右の余白で決める（幅を数字で決めない）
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

        // 下：ボタンのすぐ上に「次」の帯（次のステージが主役の時は出さない）
        float bottom = ButtonBottom + ButtonH + 18f;
        bool heroNext = s.cleared && !s.HasHeroItem && s.firstClear && s.nextStage != null;
        RectTransform strip = null;
        if (s.cleared && !heroNext && !s.tutorial) bottom = ResultParts.NextStrip(body, bottom, s.nextStage, out strip);

        // 真ん中：主役（負け＝やられた敵とおすすめ／勝ち＝初めての物か、解放された次のステージ）→ 稼ぎの帯
        RectTransform mid = UITheme.NewRect("Mid", body);
        RectTransform shop = transform.Find("DeathShopButton") as RectTransform;
        bool shopOn = shop != null && shop.gameObject.activeSelf && !s.tutorial;
        float h = 0f, rewardsY = -1f;
        bool hero = false;   // 主役がある時は、手に入れた物を小さく（横 5 枚）
        if (!s.cleared)
        {
            h = ResultParts.Foes(mid, h, f => ResultParts.ShowFoeDetail(root, f));
            hero = h > 0f;
            h = ResultParts.Recommend(mid, h, s);
            h = ResultParts.Grow(mid, h, s);   // ★ 2026-12-15 強くなるには
        }
        else if (s.HasHeroItem)
        {
            h = ResultParts.HeroItem(mid, h, s, out RectTransform slot);
            HeroCardSlot = slot;
            hero = true;
        }
        else if (heroNext)
        {
            h = ResultParts.HeroNextStage(mid, h, s);
            hero = true;
        }
        TextMeshProUGUI goldLabel = null, coinLabel = null;
        if (!s.tutorial || s.gold > 0 || s.coins > 0)
        {
            rewardsY = h;
            h = ResultParts.Rewards(mid, h, s.gold, s.coins, out goldLabel, out coinLabel);
        }
        h = Mathf.Max(0f, h - ResultParts.Gap);

        // 手に入れた物が無い時は、真ん中のかたまりを空きの中ほど（少し上）へ
        float height = root.rect.height > 100f ? root.rect.height : 1920f;
        float free = height - BodyTop - bottom - 24f - h;
        float top = BodyTop + (dropCount > 0 ? 0f : Mathf.Max(0f, free * 0.42f));
        mid.anchorMin = new Vector2(0f, 1f);
        mid.anchorMax = new Vector2(1f, 1f);
        mid.pivot = new Vector2(0.5f, 1f);
        mid.anchoredPosition = new Vector2(0f, -top);
        mid.sizeDelta = new Vector2(0f, h);

        // 「亡者の市」は、稼ぎの帯の右の端へ（メダルの数のすぐ横＝使う所）
        if (shopOn && rewardsY >= 0f)
        {
            UITheme.PlaceTopRight(shop, ResultParts.Side + 14f, top + rewardsY + (ResultParts.RewardsH - ShopH) * 0.5f, ShopW, ShopH);
            shop.SetAsLastSibling();
        }

        // 手に入れた物の一覧：真ん中のかたまりの下から、下の帯の上まで
        Transform scroll = transform.Find("DropScrollView");
        Transform content = scroll != null ? scroll.Find("Viewport/Content") : null;
        if (scroll != null)
        {
            UITheme.Inset((RectTransform)scroll, ResultParts.Side, top + h + (h > 0f ? 20f : 0f), ResultParts.Side, bottom + 24f);
            GridLayoutGroup grid = content != null ? content.GetComponent<GridLayoutGroup>() : null;
            if (grid != null)
            {
                grid.constraintCount = hero ? 5 : 4;
                ResultGridFit fit = content.GetComponent<ResultGridFit>();
                if (fit != null) fit.Refit();
            }
        }

        // ━━━ 演出：見出しが滑って入る → 主役が弾む → 稼ぎが数え上がる → 札が順番に弾んで出る（レアは光る）━━━
        //   時間が止まっていても動く（UiFx は止まらない時間で進む）。ボタンは最初から押せる
        if (titleBand != null) UiFx.SlideIn(titleBand.rectTransform, new Vector2(0f, 260f), 0.28f);
        UiFx.FadeIn(mid.gameObject, 0.2f, 0.12f);
        UiFx.Pop(mid, 0.94f, 0.24f, 0.12f);
        if (shopOn) UiFx.FadeIn(shop.gameObject, 0.2f, 0.2f);
        if (goldLabel != null) UiFx.CountTo(goldLabel, 0, s.gold, 0.7f, v => "+" + UITheme.FormatNumber(v), 0.35f);
        if (coinLabel != null) UiFx.CountTo(coinLabel, 0, s.coins, 0.4f, v => "+" + UITheme.FormatNumber(v), 0.7f);
        if (strip != null)
        {
            UiFx.FadeIn(strip.gameObject, 0.2f, 0.3f);
            UiFx.SlideIn(strip, new Vector2(0f, -40f), 0.25f, 0.3f);
        }
        if (content != null)
        {
            int i = 0;
            foreach (Transform card in content)
            {
                if (!card.gameObject.activeSelf) continue;
                float delay = 0.5f + 0.07f * Mathf.Min(i, 14);
                UiFx.Pop(card, 0.6f, 0.22f, delay);
                ItemCardView view = card.GetComponent<ItemCardView>();
                Graphic g = card.GetComponent<Graphic>();
                if (view != null && view.Rarity >= 2 && g != null)
                    UiFx.After(delay + 0.2f, () => { if (g != null) UiFx.Flash(g, Color.white, 0.5f); }, card);
                i++;
            }
        }
    }

    // 手に入れた物が無い時は、一覧（額）を出さない
    void ShowList(bool show)
    {
        Transform scroll = transform.Find("DropScrollView");
        if (scroll != null) scroll.gameObject.SetActive(show);
    }

    // 下のボタン。勝ち：もう一度／ホーム／次へ（主役）。負け：ホーム／装備／もう一度（主役）
    void LayoutButtons(ResultSummary s)
    {
        if (nextButton != null) { Destroy(nextButton.gameObject); nextButton = null; }
        if (equipButton != null) { Destroy(equipButton.gameObject); equipButton = null; }
        if (s.tutorial)
        {
            // 0章はボタン 1 つ（Build で置いた形のまま）。★ 2026-12-07 ホームを通さず進むので「次へ」／負けた時は「もう一度」
            //   （0章の最後のステージを倒した時は「ホーム」）
            if (Chapter0.NextStage() != null)
                StyleButton("HomeButton", UITheme.Accent, UITheme.LightText, 36f, s.cleared ? "次へ ＞" : "もう一度", 0f, 0f, 0f);
            return;
        }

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
                nextButton = ResultParts.MakeButton(root, "NextButton", "次へ ＞", true, 36f, s.onNext);
                row.Add(((RectTransform)nextButton.transform, 1.5f));
            }
            StyleButton("RetryButton", UITheme.PanelRaised, UITheme.Text, 32f, "もう一度", 0f, 0f, 0f);
            StyleButton("HomeButton", next ? UITheme.PanelRaised : UITheme.Accent, next ? UITheme.Text : UITheme.LightText, 32f, "ホーム", 0f, 0f, 0f);
        }
        else
        {
            if (home != null) row.Add((home, 1f));
            if (s.onEquip != null)
            {
                equipButton = ResultParts.MakeButton(root, "EquipButton", "装備", false, 32f, s.onEquip);
                row.Add(((RectTransform)equipButton.transform, 1f));
            }
            if (retry != null) row.Add((retry, 1.5f));
            StyleButton("HomeButton", UITheme.PanelRaised, UITheme.Text, 32f, "ホーム", 0f, 0f, 0f);
            StyleButton("RetryButton", UITheme.Accent, UITheme.LightText, 36f, "もう一度", 0f, 0f, 0f);
        }
        ResultParts.PlaceRow(row, ButtonBottom, ButtonH);
    }

    // 上：見出しの下から。下：ボタンは親指の届く高さ（下の端から少し上）。「亡者の市」は稼ぎの帯の中
    const float BodyTop = 262f, ButtonBottom = 140f, ButtonH = 124f, ShopW = 250f, ShopH = 72f;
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
