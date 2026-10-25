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

        coinChip = UITheme.NewChip(root, "死神コイン", UITheme.DeathCoin, "CoinChip");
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

        // ドロップ品の置き場
        Transform scroll = transform.Find("DropScrollView");
        if (scroll != null)
        {
            UITheme.Inset((RectTransform)scroll, 36f, 448f, 36f, 300f);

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
                }
            }
        }

        // ボタン
        StyleButton("DeathShopButton", UITheme.PanelRaised, UITheme.Text, 30f,
            null, 240f, 160f, 92f);
        StyleButton("RetryButton", UITheme.PanelRaised, UITheme.Text, 34f,
            "もう一度", 0f, 0f, 0f);
        StyleButton("HomeButton", UITheme.Accent, UITheme.LightText, 34f,
            "ホームへ", 0f, 0f, 0f);

        PlaceBottomPair("RetryButton", "HomeButton", 40f, 110f);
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
        if (pause != null && pause.pauseButton != null) pause.pauseButton.gameObject.SetActive(false);
        // ★ 自動スキルの印は後から作られて前に出るため、手に入れたものの一覧に重なっていた。隠す（2026-10-23）
        AutoSkillBadge.HideAll();

        if (dropHeader != null)
            dropHeader.text = dropCount > 0
                ? $"手に入れたもの　{dropCount}個" : "手に入れたもの";

        ApplyAdvice(!cleared && GameOverAdvice.HasAdvice);
    }

    // ★ ゲームオーバー：次に勝つための助言を、稼ぎの下に出す（手に入れたものは下へずらす）（2026-10-25）
    const float AdviceTop = 392f, AdviceHeight = 250f;
    Image adviceBox;
    TextMeshProUGUI adviceTitle, adviceBody;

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
        }

        // 手に入れたものの見出しと一覧を、助言の分だけ下へ
        float shift = show ? AdviceHeight + 16f : 0f;
        if (dropHeader != null) UITheme.PlaceTopLeft(dropHeader.rectTransform, 44f, 392f + shift, 600f, 46f);
        Transform scroll = transform.Find("DropScrollView");
        if (scroll != null) UITheme.Inset((RectTransform)scroll, 36f, 448f + shift, 36f, 300f);
    }
}
