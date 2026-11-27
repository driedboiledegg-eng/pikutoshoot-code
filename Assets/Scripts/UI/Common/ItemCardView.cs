using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 武器・スキル・アクセサリの一覧の札（2026-11-27 作り直し。docs/UI_REBUILD.md §2）
//
// 絵のファイルは使わない。札は Pix の板（Slot）で、ふちの色＝レアリティ、中は暗い面。
// 置き方は 1 つだけ（札の幅から決める）。縦長でも真四角に近くても同じ順に並ぶ：
//   上＝絵の窓（左上にレアリティと Lv、右上に★と錠、右下に「装備中」）
//   中＝名前
//   下＝印の列（左に種類の印、右に刻印の宝石とコスト）。印が無ければ補足の文字
// 幅が 170 より小さい札（材料の小さな枠）は、絵と Lv だけにする。
//
// 状態の見せ方：
//   装備中＝青緑の細い枠（ゆっくり明滅）と「装備中」の札
//   選択中＝金の太い枠と、うっすら金の面
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class ItemCardView : MonoBehaviour
{
    // ★ 2026-11-27：置き方は札の幅から決めるので、ここは大きさがまだ分からない時の目安だけに使う
    public enum Layout
    {
        Card,  // 縦長（結果・店・作業台）
        Row,   // 横長（今は使っていない）
        Quick, // 真四角に近い札（鍛えるの一覧）
    }

    public struct Badge
    {
        public string label;
        public Color color;
        public string icon;    // 印の絵の名前（詳細の画面で使う。札の上では頭文字の札を出す）
        public string count;   // 印の右下に重ねる数（消費MPなど）
        public Badge(string label, Color color) { this.label = label; this.color = color; icon = null; count = null; }
        public Badge(string label, Color color, string icon, string count = null) { this.label = label; this.color = color; this.icon = icon; this.count = count; }
    }

    public struct Info
    {
        public Sprite icon;
        public string name;
        public string levelLabel;   // 「Lv 3」。空なら非表示
        public int level;           // ★ 2026-10-28：強化のレベル（0 なら levelLabel の数字を使う）。高いほど豪華に光る
        public string subLabel;     // 「コスト 4」など。空なら非表示
        public string costLabel;    // スキルのコスト。下の段の右端に出す（空なら非表示）
        public int rarity;          // 0=C 1=R 2=SR 3=SSR 4=UR
        public Color rarityColor;   // 省略可（入れた時だけ色を上書きする）
        public Badge[] badges;      // 属性・攻防など（最大3つ）
        public bool equipped;
        public bool favorite;
        public bool locked;
        public bool selected;
        public bool noRarity;       // レアリティの札を出さない（お金・「ドロップなし」）
        // 下の段の宝石（最大3つ）。宝石の名前（GemFor）、null＝まだ開いていない穴、""＝空の穴
        public string[] gems;
        public bool showGems;   // 今は使わない（宝石は gems があればいつも出す）

        // ★や🔒を押せるようにしたい画面だけ入れる
        public System.Action onFavorite;
        public System.Action onLock;
    }

    // ─── 大きさと色 ───
    const float FullWidth = 170f;     // これより細い札は絵と Lv だけ
    const float TinyWidth = 96f;      // これより細い札は、ふちを半分の太さにする
    const float StackAspect = 1.25f;  // 窓が横長なら、レアリティと Lv を縦に重ねる
    const float BoldWide = 1.08f;     // 太字は少し幅が広い

    static readonly Color EquipColor = HomeKit.CardOn;
    static readonly Color SelectColor = UITheme.Gold;
    static readonly Color TagBack = new Color(UITheme.FillSunken.r, UITheme.FillSunken.g, UITheme.FillSunken.b, 0.92f);

    class Chip { public RectTransform rt; public Image plate; public TextMeshProUGUI text; }

    Layout layout;
    Info last;
    bool hasInfo, dirty, equipped;
    Vector2 lastSize = new Vector2(-1f, -1f);

    Image background;
    RectTransform window;
    Image iconGlow, iconImage;
    Image rule;
    TextMeshProUGUI nameText, subText;
    RectTransform row;
    RectTransform tagRoot;
    Image tagBack, rarityPlate;
    TextMeshProUGUI rarityText, levelText;
    Image costPill;
    TextMeshProUGUI costText;
    Image equippedChip;
    TextMeshProUGUI equippedText;
    Image starImage, lockImage;
    Button favoriteButton, lockButton;
    Image selectionTint, equippedFrame, selectionFrame;
    readonly Image[] gemImages = new Image[3];
    readonly List<Chip> chips = new List<Chip>();

    // 店の札が「予約」の印を載せる所（札の全体）
    public RectTransform ArtRoot => (RectTransform)transform;

    // カードに貼り付ける（最初の1回だけ中身を組み立てる）
    public static ItemCardView Attach(GameObject card)
    {
        return Attach(card, Layout.Card);
    }

    public static ItemCardView Attach(GameObject card, Layout layout)
    {
        ItemCardView view = card.GetComponent<ItemCardView>();
        if (view != null) return view;

        view = card.AddComponent<ItemCardView>();
        view.layout = layout;
        view.Build();
        return view;
    }

    void Build()
    {
        RectTransform root = (RectTransform)transform;
        // プレハブに元からある部品（古い絵・文字）は使わないので隠す
        for (int i = root.childCount - 1; i >= 0; i--) root.GetChild(i).gameObject.SetActive(false);

        // 札の板：ふちの色＝レアリティ。色とふちの太さは Refresh が札の幅から決める
        background = GetComponent<Image>();
        if (background == null) background = gameObject.AddComponent<Image>();
        Pix.Apply(background, Pix.Shape.Slot, RarityColor(0));
        background.preserveAspect = false;

        // 絵の窓
        window = CreateRect("Window", root);
        iconGlow = CreateImage(window, new Color(1f, 1f, 1f, 0f), GeneratedSprites.RadialGlow);
        iconGlow.name = "IconGlow";
        Stretch(iconGlow.rectTransform, 0f, 0f, 0f, 0f);
        iconImage = CreateImage(window, Color.white, null);
        iconImage.name = "Icon";
        iconImage.preserveAspect = true;
        iconImage.enabled = false;
        IconTilt.Attach(iconImage);   // 細長い武器の絵は斜めにして大きく

        // 左上：レアリティと Lv（絵に重なっても読めるように暗い板を敷く）
        tagRoot = CreateRect("Tag", window);
        tagBack = CreateImage(tagRoot, TagBack, null);
        tagBack.name = "Back";
        Pix.Apply(tagBack, Pix.Shape.Flat, TagBack, true);
        Stretch(tagBack.rectTransform, 0f, 0f, 0f, 0f);
        rarityPlate = CreateImage(tagRoot, Color.white, null);
        rarityPlate.name = "Rarity";
        Pix.Apply(rarityPlate, Pix.Shape.Solid, Color.white);
        PixFit.Add(rarityPlate);
        rarityText = Label(rarityPlate.transform, UITheme.DarkText, true);
        Stretch(rarityText.rectTransform, 0f, 0f, 0f, 0f);
        levelText = Label(tagRoot, UITheme.LightText, true, "Lv");

        // 右下：装備中
        equippedChip = CreateImage(window, EquipColor, null);
        equippedChip.name = "Equipped";
        Pix.Apply(equippedChip, Pix.Shape.Solid, EquipColor);
        PixFit.Add(equippedChip);
        equippedText = Label(equippedChip.transform, UITheme.Readable(UITheme.LightText, EquipColor), true);
        equippedText.text = "装備中";
        Stretch(equippedText.rectTransform, 0f, 0f, 0f, 0f);

        // 右上：★と錠
        starImage = CreateImage(window, Color.white, PixIcons.Get("star_off"));
        starImage.name = "Star";
        starImage.preserveAspect = true;
        favoriteButton = starImage.gameObject.AddComponent<Button>();
        favoriteButton.transition = Selectable.Transition.None;
        lockImage = CreateImage(window, Color.white, PixIcons.Get("lock"));
        lockImage.name = "Lock";
        lockImage.preserveAspect = true;
        lockButton = lockImage.gameObject.AddComponent<Button>();
        lockButton.transition = Selectable.Transition.None;

        // 名前の上の細い線・名前
        rule = CreateImage(root, Color.white, null);
        rule.name = "Rule";
        nameText = CreateText(root, "", 24f, UITheme.Text, TextAlignmentOptions.Center);
        nameText.name = "Name";
        nameText.textWrappingMode = TextWrappingModes.NoWrap;
        nameText.overflowMode = TextOverflowModes.Ellipsis;
        nameText.enableAutoSizing = true;

        // 下の段：種類の印（左）・宝石とコスト（右）。印が無い札は補足の文字
        row = CreateRect("Row", root);
        subText = CreateText(row, "", 18f, UITheme.SubText, TextAlignmentOptions.Center);
        subText.name = "Sub";
        subText.textWrappingMode = TextWrappingModes.NoWrap;
        subText.overflowMode = TextOverflowModes.Ellipsis;
        subText.enableAutoSizing = true;
        for (int i = 0; i < gemImages.Length; i++)
        {
            gemImages[i] = CreateImage(row, Color.white, null);
            gemImages[i].name = "Gem" + i;
            gemImages[i].preserveAspect = true;
        }
        costPill = CreateImage(row, UITheme.PanelSunken, null);
        costPill.name = "Cost";
        Pix.Apply(costPill, Pix.Shape.Well, UITheme.PanelSunken);
        PixFit.Add(costPill);
        costText = Label(costPill.transform, UITheme.Text, false);
        Stretch(costText.rectTransform, 0f, 0f, 0f, 0f);

        // 状態の枠（上に重ねる）
        selectionTint = CreateImage(root, new Color(SelectColor.r, SelectColor.g, SelectColor.b, 0.10f), null);
        selectionTint.name = "SelectTint";
        equippedFrame = CreateImage(root, EquipColor, null);
        equippedFrame.name = "EquippedFrame";
        Pix.Apply(equippedFrame, Pix.Shape.Outline, EquipColor);
        PixFit.Add(equippedFrame);
        Stretch(equippedFrame.rectTransform, -4f, -4f, -4f, -4f);
        selectionFrame = CreateImage(root, SelectColor, null);
        selectionFrame.name = "SelectFrame";
        Pix.Apply(selectionFrame, Pix.Shape.OutlineThick, SelectColor);
        PixFit.Add(selectionFrame);
        Stretch(selectionFrame.rectTransform, -4f, -4f, -4f, -4f);
    }

    static TextMeshProUGUI Label(Transform parent, Color color, bool bold, string name = "Text")
    {
        TextMeshProUGUI t = CreateText(parent, "", 20f, color, TextAlignmentOptions.Center);
        t.name = name;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        if (bold) t.fontStyle = FontStyles.Bold;
        return t;
    }

    // 今のレアリティ（0=C … 4=UR。お金などレアリティの無い札は 0）
    public int Rarity => hasInfo && !last.noRarity ? Mathf.Clamp(last.rarity, 0, 4) : 0;

    public void Set(Info info)
    {
        last = info;
        hasInfo = true;
        Refresh();
        int rarity = Mathf.Clamp(info.rarity, 0, 4);
        Color rarityCol = info.rarityColor.a > 0f ? info.rarityColor : RarityColor(rarity);
        CardRarityEffect.Apply(gameObject, rarity, rarityCol, LevelOf(info));
    }

    void OnEnable() { dirty = true; }

    // 札の大きさが変わったら並べ直す（絵を描いている最中だけは次のコマへ回す）
    void OnRectTransformDimensionsChange()
    {
        if (!hasInfo) return;
        if (CanvasUpdateRegistry.IsRebuildingGraphics()) { dirty = true; return; }
        Refresh();
    }

    void LateUpdate()
    {
        if (!hasInfo) return;
        if (dirty || ((RectTransform)transform).rect.size != lastSize) Refresh();
    }

    void Update()
    {
        if (!equipped || equippedFrame == null) return;
        float pulse = (Mathf.Sin(Time.unscaledTime * 2.6f) + 1f) * 0.5f;
        equippedFrame.canvasRenderer.SetAlpha(Mathf.Lerp(0.6f, 1f, pulse));
    }

    void Refresh()
    {
        if (!hasInfo || background == null) return;
        RectTransform root = (RectTransform)transform;
        lastSize = root.rect.size;
        dirty = false;
        Vector2 size = LayoutSize(lastSize);
        float w = size.x, h = size.y;
        Info info = last;

        int rarity = Mathf.Clamp(info.rarity, 0, 4);
        Color rarityCol = info.rarityColor.a > 0f ? info.rarityColor : RarityColor(rarity);
        bool blank = info.icon == null && string.IsNullOrEmpty(info.name);   // 中身の無い札（空の枠）
        background.color = blank ? UITheme.Line : rarityCol;

        bool full = w >= FullWidth;
        bool tiny = w < TinyWidth;
        float mul = tiny ? 2f : 1f;
        if (!Mathf.Approximately(background.pixelsPerUnitMultiplier, mul)) background.pixelsPerUnitMultiplier = mul;
        float rim = tiny ? 4f : 8f;       // Slot の板のふち（2 ドット）
        float pad = full ? Mathf.Max(4f, w * 0.025f) : tiny ? 2f : 3f;
        float m = rim + pad;

        int nb = full && info.badges != null ? Mathf.Min(info.badges.Length, 4) : 0;
        bool hasGems = full && info.gems != null && info.gems.Length > 0;
        bool hasCost = full && !string.IsNullOrEmpty(info.costLabel);
        bool hasSub = full && nb == 0 && !string.IsNullOrEmpty(info.subLabel);
        bool hasRow = nb > 0 || hasGems || hasCost || hasSub;

        float rowH = hasRow ? Mathf.Clamp(w * 0.145f, 26f, 38f) : 0f;
        float nameH = full ? Mathf.Clamp(w * 0.18f, 30f, 46f) : 0f;
        float gapRow = hasRow ? 2f : 0f;
        float gapName = full ? 8f : 0f;
        float winH = h - 2f * m - rowH - gapRow - nameH - gapName;
        if (full && winH < h * 0.42f)
        {
            // 背の低い札：名前と下の段を縮めて、絵の窓を残す
            float room = Mathf.Max(0f, h - 2f * m - gapRow - gapName - h * 0.42f);
            float k = room / Mathf.Max(1f, rowH + nameH);
            rowH *= k; nameH *= k;
            winH = h - 2f * m - rowH - gapRow - nameH - gapName;
        }
        if (!full) winH = h - 2f * m;
        float winW = w - 2f * m;

        // 下の段・名前・線・窓（下から積む。札の本当の大きさが後で決まっても付いてくる）
        row.gameObject.SetActive(hasRow);
        if (hasRow) BottomStretch(row, m, m, rowH);
        float nameY = m + rowH + gapRow;
        nameText.gameObject.SetActive(full);
        rule.gameObject.SetActive(full && !blank);
        if (full)
        {
            nameText.text = info.name ?? "";
            nameText.fontSizeMax = Mathf.Max(8f, nameH * 0.62f);
            nameText.fontSizeMin = Mathf.Min(12f, nameText.fontSizeMax);
            BottomStretch(nameText.rectTransform, m - 2f, nameY, nameH);
            rule.color = new Color(rarityCol.r, rarityCol.g, rarityCol.b, 0.45f);
            BottomStretch(rule.rectTransform, m, nameY + nameH + (gapName - 2f) * 0.5f, 2f);
        }
        Stretch(window, m, full ? nameY + nameH + gapName : m, m, m);

        // 絵
        iconImage.sprite = info.icon;
        iconImage.enabled = info.icon != null;
        iconImage.type = Image.Type.Simple;   // ★ 縦横の比率を保つ（他の処理に札の形式へ変えられても戻す）
        iconImage.preserveAspect = true;
        float ix = full ? winW * 0.08f : 2f, iy = full ? winH * 0.07f : 2f;
        Stretch(iconImage.rectTransform, ix, iy, ix, iy);
        iconGlow.enabled = info.icon != null;
        iconGlow.color = new Color(rarityCol.r, rarityCol.g, rarityCol.b, GlowAlpha(rarity));

        // 左上：レアリティと Lv
        bool showRarity = full && !info.noRarity && !blank;
        string lv = info.levelLabel ?? "";
        if (!full) lv = lv.Replace(" ", "");
        bool hasLv = lv.Length > 0;
        float ph = full ? Mathf.Clamp(w * 0.135f, 22f, 36f) : Mathf.Clamp(w * 0.24f, 18f, 28f);
        float tf = ph * 0.66f;
        string rl = RarityLabel(rarity);
        float rW = showRarity ? TextWidth(rl, tf) * BoldWide + ph * 0.56f : 0f;
        float lW = hasLv ? TextWidth(lv, tf) * BoldWide + ph * 0.5f : 0f;
        bool stack = showRarity && hasLv && winW >= winH * StackAspect;
        tagRoot.gameObject.SetActive(showRarity || hasLv);
        if (showRarity || hasLv)
        {
            float tagW = stack ? Mathf.Max(rW, lW) : rW + lW;
            float tagH = stack ? ph + ph * 0.92f : ph;
            TopLeft(tagRoot, 0f, 0f, tagW, tagH);
            rarityPlate.gameObject.SetActive(showRarity);
            if (showRarity)
            {
                rarityPlate.color = rarityCol;
                rarityText.text = rl;
                rarityText.fontSize = tf;
                rarityText.color = UITheme.Readable(UITheme.LightText, rarityCol);
                TopLeft(rarityPlate.rectTransform, 0f, 0f, stack ? tagW : rW, ph);
            }
            levelText.gameObject.SetActive(hasLv);
            if (hasLv)
            {
                levelText.text = lv;
                levelText.fontSize = tf;
                if (stack) TopLeft(levelText.rectTransform, 0f, -ph, tagW, ph * 0.92f);
                else TopLeft(levelText.rectTransform, rW, 0f, lW, ph);
            }
        }

        // 右下：装備中
        bool showEq = full && info.equipped;
        equippedChip.gameObject.SetActive(showEq);
        if (showEq)
        {
            float eh = ph * 0.9f, ef = eh * 0.58f;
            equippedText.fontSize = ef;
            Corner(equippedChip.rectTransform, new Vector2(1f, 0f), TextWidth("装備中", ef) * BoldWide + eh * 0.5f, eh);
        }

        // 右上：★と錠
        float ss = full ? Mathf.Clamp(w * 0.13f, 22f, 34f) : Mathf.Clamp(w * 0.2f, 14f, 22f);
        bool showStar = info.favorite || (full && info.onFavorite != null);
        starImage.gameObject.SetActive(showStar);
        if (showStar)
        {
            starImage.sprite = PixIcons.Get(info.favorite ? "star" : "star_off");
            Corner(starImage.rectTransform, new Vector2(1f, 1f), ss, ss);
            bool tap = info.onFavorite != null;
            starImage.raycastTarget = tap;
            favoriteButton.interactable = tap;
            favoriteButton.onClick.RemoveAllListeners();
            if (tap) { System.Action a = info.onFavorite; favoriteButton.onClick.AddListener(() => a()); }
        }
        bool showLock = full && (info.locked || info.onLock != null);
        lockImage.gameObject.SetActive(showLock);
        if (showLock)
        {
            lockImage.color = info.locked ? Color.white : new Color(1f, 1f, 1f, 0.3f);
            Corner(lockImage.rectTransform, new Vector2(1f, 1f), ss, ss);
            lockImage.rectTransform.anchoredPosition = new Vector2(0f, showStar ? -(ss + 2f) : 0f);
            bool tap = info.onLock != null;
            lockImage.raycastTarget = tap;
            lockButton.interactable = tap;
            lockButton.onClick.RemoveAllListeners();
            if (tap) { System.Action a = info.onLock; lockButton.onClick.AddListener(() => a()); }
        }

        if (hasRow) LayoutRow(info, winW, rowH, nb, hasGems, hasCost, hasSub);

        // 状態
        equipped = info.equipped;
        equippedFrame.gameObject.SetActive(info.equipped);
        selectionFrame.gameObject.SetActive(info.selected);
        selectionTint.gameObject.SetActive(info.selected);
        if (info.selected) Stretch(selectionTint.rectTransform, rim, rim, rim, rim);
    }

    // 札の大きさ：並べる親（Grid）が決めていればそれ、まだ分からなければ目安
    Vector2 LayoutSize(Vector2 rectSize)
    {
        Transform p = transform.parent;
        GridLayoutGroup g = p != null ? p.GetComponent<GridLayoutGroup>() : null;
        if (g != null && g.enabled && g.cellSize.x >= 8f && g.cellSize.y >= 8f) return g.cellSize;
        if (rectSize.x >= 8f && rectSize.y >= 8f) return rectSize;
        switch (layout)
        {
            case Layout.Row: return new Vector2(460f, 140f);
            case Layout.Quick: return new Vector2(248f, 260f);
            default: return new Vector2(196f, 306f);
        }
    }

    // 下の段：左から種類の印、右の端からコスト・宝石。入りきらない時は全部を同じ割合で縮める
    void LayoutRow(Info info, float rowW, float rowH, int nb, bool hasGems, bool hasCost, bool hasSub)
    {
        int ng = hasGems ? Mathf.Min(info.gems.Length, gemImages.Length) : 0;
        float costF = hasCost ? TextEm(info.costLabel) * 0.56f + 0.6f : 0f;
        float total = ng + costF;
        for (int i = 0; i < nb; i++) total += ChipFactor(info.badges[i]);
        int groups = (nb > 0 ? 1 : 0) + (ng > 0 ? 1 : 0) + (hasCost ? 1 : 0);
        float gaps = Mathf.Max(0, nb - 1) * 4f + Mathf.Max(0, ng - 1) * 2f + Mathf.Max(0, groups - 1) * 8f;
        float chip = total > 0f ? Mathf.Max(8f, Mathf.Min(rowH - 2f, (rowW - gaps) / total)) : rowH - 2f;

        // 左：種類の印
        float x = 0f;
        for (int i = 0; i < nb; i++)
        {
            Badge b = info.badges[i];
            Chip c = GetChip(i);
            bool wide = ChipWide(b);
            float cw = chip * ChipFactor(b);
            c.rt.gameObject.SetActive(true);
            c.rt.anchorMin = c.rt.anchorMax = c.rt.pivot = new Vector2(0f, 0.5f);
            c.rt.anchoredPosition = new Vector2(x, 0f);
            c.rt.sizeDelta = new Vector2(cw, chip);
            c.plate.color = b.color;
            c.text.text = ChipLabel(b);
            c.text.fontSize = chip * (wide ? 0.56f : 0.62f);
            c.text.color = UITheme.Readable(HomeKit.Light, b.color);
            x += cw + 4f;
        }
        for (int i = nb; i < chips.Count; i++) chips[i].rt.gameObject.SetActive(false);

        // 右：コスト → その左に宝石
        float right = 0f;
        costPill.gameObject.SetActive(hasCost);
        if (hasCost)
        {
            float cw = chip * costF;
            RectTransform cr = costPill.rectTransform;
            cr.anchorMin = cr.anchorMax = cr.pivot = new Vector2(1f, 0.5f);
            cr.anchoredPosition = Vector2.zero;
            cr.sizeDelta = new Vector2(cw, chip);
            costText.text = info.costLabel;
            costText.fontSize = chip * 0.56f;
            right = cw + (ng > 0 ? 8f : 0f);
        }
        for (int j = 0; j < gemImages.Length; j++)
        {
            Image g = gemImages[j];
            bool on = j < ng;
            g.gameObject.SetActive(on);
            if (!on) continue;
            string gem = info.gems[j];
            if (gem == null) { g.sprite = PixIcons.GemLocked; g.color = new Color(1f, 1f, 1f, 0.55f); }   // まだ開いていない穴
            else if (gem.Length == 0) { g.sprite = PixIcons.GemEmpty; g.color = UITheme.Dim; }              // 空の穴
            else
            {
                Sprite s = UIArt.Get("Gems/" + gem);
                g.sprite = s != null ? s : PixIcons.GemEmpty;
                g.color = s != null ? Color.white : UITheme.Dim;
            }
            RectTransform gr = g.rectTransform;
            gr.anchorMin = gr.anchorMax = gr.pivot = new Vector2(1f, 0.5f);
            gr.anchoredPosition = new Vector2(-(right + (ng - 1 - j) * (chip + 2f)), 0f);
            gr.sizeDelta = new Vector2(chip, chip);
        }
        float used = right + (ng > 0 ? ng * chip + (ng - 1) * 2f : 0f);

        // 印が無い時は補足の文字
        subText.gameObject.SetActive(hasSub);
        if (hasSub)
        {
            subText.text = info.subLabel;
            subText.fontSizeMax = Mathf.Max(8f, rowH * 0.62f);
            subText.fontSizeMin = Mathf.Min(11f, subText.fontSizeMax);
            Stretch(subText.rectTransform, 0f, 0f, used > 0f ? used + 6f : 0f, 0f);
        }
    }

    Chip GetChip(int i)
    {
        while (chips.Count <= i)
        {
            Chip c = new Chip();
            Image plate = CreateImage(row, Color.white, null);
            plate.name = "Badge" + chips.Count;
            Pix.Apply(plate, Pix.Shape.Solid, Color.white);
            PixFit.Add(plate);
            c.plate = plate;
            c.rt = plate.rectTransform;
            c.text = Label(plate.transform, UITheme.DarkText, true);
            Stretch(c.text.rectTransform, 0f, 0f, 0f, 0f);
            chips.Add(c);
        }
        return chips[i];
    }

    // 印の文字：数が付く物は「MP 12」、他は頭の 1 文字（「選択」は「手」。HomeKinds と同じ言い方）
    static string ChipLabel(Badge b)
    {
        string l = b.label ?? "";
        if (!string.IsNullOrEmpty(b.count)) return l + " " + b.count;
        if (l == "選択") return "手";
        if (l.Length == 0) return "";
        return l[0] < 0x80 ? l : l.Substring(0, 1);
    }

    static bool ChipWide(Badge b)
        => !string.IsNullOrEmpty(b.count) || (!string.IsNullOrEmpty(b.label) && b.label[0] < 0x80 && b.label.Length > 1);

    static float ChipFactor(Badge b) => ChipWide(b) ? TextEm(ChipLabel(b)) * 0.56f * BoldWide + 0.5f : 1f;

    // 文字の幅の見積もり（DotGothic16：全角 1、半角 0.5）
    static float TextEm(string s)
    {
        if (string.IsNullOrEmpty(s)) return 0f;
        float em = 0f;
        for (int i = 0; i < s.Length; i++) em += s[i] < 0x80 ? 0.5f : 1f;
        return em;
    }

    static float TextWidth(string s, float fontSize) => TextEm(s) * fontSize;

    static void TopLeft(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
    }

    static void Corner(RectTransform rt, Vector2 corner, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = corner;
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(w, h);
    }

    static void BottomStretch(RectTransform rt, float side, float y, float height)
    {
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.offsetMin = new Vector2(side, y);
        rt.offsetMax = new Vector2(-side, y + height);
    }

    // ★ スキルの印：自動（歯車）か選んで使う（指）か、消費（MP は青いしずく＋数、HP は赤いハート＋％）
    public static Badge[] SkillBadges(SkillData data)
    {
        SkillBase sb = data != null && data.skillPrefab != null ? data.skillPrefab.GetComponent<SkillBase>() : null;
        bool auto = sb != null && sb.IsAuto;
        bool passive = sb != null && sb.IsPassive;   // ★ 2026-10-28 常時（アイコンは自動と同じ）
        Badge kind = passive ? new Badge("常時", HomeKit.Passive, "Types/type_auto")
                   : auto ? new Badge("自動", HomeKit.Auto, "Types/type_auto") : new Badge("選択", HomeKit.Atk, "Types/type_manual");
        if (sb != null && sb.hpCostRatio > 0f)
            return new[] { kind, new Badge("HP", HomeKit.HpCol, "Types/cost_hp", Mathf.RoundToInt(sb.hpCostRatio * 100f) + "%") };
        int mp = data != null && !passive ? data.mpCost : 0;
        if (mp <= 0) return new[] { kind };
        return new[] { kind, new Badge("MP", HomeKit.MpCol, "Types/cost_mp", mp.ToString()) };
    }

    // ★ 武器の特殊能力を宝石の名前に
    // 強化のレベル（info.level が無ければ「Lv 3」の数字を読む。読めなければ 1）
    static int LevelOf(Info info)
    {
        if (info.level > 0) return info.level;
        if (string.IsNullOrEmpty(info.levelLabel)) return 1;
        int n = 0; bool found = false;
        foreach (char ch in info.levelLabel)
        {
            if (ch >= '0' && ch <= '9') { n = n * 10 + (ch - '0'); found = true; }
            else if (found) break;
        }
        return found ? n : 1;
    }

    public static string GemFor(UniqueEffectType t)
    {
        switch (t)
        {
            case UniqueEffectType.TripleShot: return "gem_triple";
            case UniqueEffectType.Penetrate: return "gem_penetrate";
            case UniqueEffectType.Explosion: return "gem_explosion";
            case UniqueEffectType.Lifesteal: return "gem_lifesteal";
            case UniqueEffectType.SlowEnemy: return "gem_slow";
            case UniqueEffectType.DefenseDown: return "gem_defdown";
            case UniqueEffectType.BulletSizeUp: return "gem_bigshot";
            case UniqueEffectType.ExtraSlash: return "gem_extraslash";
            case UniqueEffectType.Chain: return "gem_chain";
            case UniqueEffectType.Homing: return "gem_homing";
            case UniqueEffectType.Bounce: return "gem_bounce";
            case UniqueEffectType.Reflect: return "gem_reflect";
            case UniqueEffectType.Boomerang: return "gem_boomerang";
            case UniqueEffectType.MultiLock: return "gem_multilock";
            // ★ 2026-11-12 作り直しで増えた刻印の宝石（docs/UI_PROMPTS_2026-11-12.md。4枚のシートから切り出した）
            case UniqueEffectType.FollowShot: return "gem_followshot";
            case UniqueEffectType.SideShot: return "gem_sideshot";
            case UniqueEffectType.Retarget: return "gem_retarget";
            case UniqueEffectType.ShieldBreak: return "gem_shieldbreak";
            case UniqueEffectType.Stock: return "gem_stock";
            case UniqueEffectType.QuickDraw: return "gem_quickdraw";
            case UniqueEffectType.Overkill: return "gem_overkill";
            case UniqueEffectType.SlashWave: return "gem_slashwave";
            case UniqueEffectType.MissRecover: return "gem_missrecover";
            case UniqueEffectType.Focus: return "gem_focus";
            case UniqueEffectType.Stance: return "gem_stance";
            case UniqueEffectType.Devour: return "gem_devour";
            case UniqueEffectType.DoubleGuard: return "gem_doubleguard";
            case UniqueEffectType.Riposte: return "gem_riposte";
            case UniqueEffectType.ChainBlock: return "gem_chainblock";
            case UniqueEffectType.ReverseOrbit: return "gem_reverseorbit";
            case UniqueEffectType.WideOrbit: return "gem_wideorbit";
            case UniqueEffectType.FastOrbit: return "gem_fastorbit";
            case UniqueEffectType.RangeUp: return "gem_rangeup";
            case UniqueEffectType.StepIn: return "gem_stepin";
            case UniqueEffectType.RapidFire: return "gem_rapidfire";
            case UniqueEffectType.Intercept: return "gem_intercept";
            case UniqueEffectType.AimFar: return "gem_aimfar";
            case UniqueEffectType.AimWeak: return "gem_aimweak";
            case UniqueEffectType.AimBig: return "gem_aimbig";
            case UniqueEffectType.AimShooter: return "gem_aimshooter";
            case UniqueEffectType.PreferBigBullet: return "gem_preferbig";
            case UniqueEffectType.PreferNearBullet: return "gem_prefernear";
            case UniqueEffectType.CritUp: return "gem_critup";
            case UniqueEffectType.FirstStrike: return "gem_firststrike";
            case UniqueEffectType.Finisher: return "gem_finisher";
            case UniqueEffectType.AntiShooter: return "gem_antishooter";
            case UniqueEffectType.ManaOnHit: return "gem_manaonhit";
            case UniqueEffectType.GoldOnHit: return "gem_goldonhit";
            case UniqueEffectType.Desperation: return "gem_desperation";
            case UniqueEffectType.CastSpeed: return "gem_castspeed";
            case UniqueEffectType.Sync: return "gem_sync";
            case UniqueEffectType.Bulwark: return "gem_bulwark";
            case UniqueEffectType.HealGuard: return "gem_healguard";
            case UniqueEffectType.Persist: return "gem_persist";
            case UniqueEffectType.BlockStack: return "gem_blockstack";
            case UniqueEffectType.Tenacity: return "gem_tenacity";
            case UniqueEffectType.Stasis: return "gem_stasis";
            case UniqueEffectType.Repel: return "gem_repel";
            case UniqueEffectType.ManaOnBlock: return "gem_manaonblock";
            case UniqueEffectType.Retribution: return "gem_retribution";
            case UniqueEffectType.BloodPact: return "gem_bloodpact";
            case UniqueEffectType.BloodFrenzy: return "gem_bloodfrenzy";
            case UniqueEffectType.BloodContract: return "gem_bloodcontract";
            case UniqueEffectType.BloodThrift: return "gem_bloodthrift";
            case UniqueEffectType.BloodReturn: return "gem_bloodreturn";
            case UniqueEffectType.BloodRecover: return "gem_bloodrecover";
            case UniqueEffectType.BloodHaste: return "gem_bloodhaste";
            default: return "";
        }
    }

    // 武器の宝石：今のレベルで付いている能力は宝石、合成すると付く能力は錠前、付かない穴は空
    // ★ 2026-11-01 刻印は持ち物の1本ずつに付く（Engravings）。札の穴は3つなので、メインと最初のサブ2つを見せる
    //   level：その時のレベルで見る（強化した後の札。省略すると今のレベル）
    public static string[] WeaponGems(InventoryItem item, int level = -1)
    {
        string[] gems = { "", "", "" };
        if (item == null || item.weaponData == null) return gems;
        Engravings.EnsureRolled(item);
        int lv = level > 0 ? level : item.level;
        // ★ 2026-11-12 穴は3つ：メイン・便利・サブ1
        int[] slots = { Engravings.MainSlot, Engravings.UtilSlot, Engravings.SubFirst };
        for (int i = 0; i < 3; i++)
        {
            int s = slots[i];
            UniqueEffect e = item.engravings != null && s < item.engravings.Length ? item.engravings[s] : null;
            bool open = (Engravings.SlotExists(item.weaponData, lv, s) && Engravings.OpenLevel(item.weaponData.rarity, s) <= lv) || e != null;
            if (e != null) gems[i] = GemFor(e.effectType);
            else gems[i] = open ? "" : null;   // 開いているが空＝空の穴、まだ＝錠前
        }
        return gems;
    }

    public static string[] WeaponGems(WeaponData data, int level)
    {
        string[] gems = { "", "", "" };
        if (data == null) return gems;
        WeaponLevelData cur = data.GetLevelData(level);
        int have = cur != null && cur.uniqueEffects != null ? cur.uniqueEffects.Count : 0;
        for (int i = 0; i < 3 && i < have; i++) gems[i] = GemFor(cur.uniqueEffects[i].effectType);
        return gems;
    }

    // ─── UI部品 ───
    static RectTransform CreateRect(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return (RectTransform)obj.transform;
    }

    static void Stretch(RectTransform rt, float left, float bottom, float right, float top)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }

    static Image CreateImage(Transform parent, Color color, Sprite sprite)
    {
        RectTransform rt = CreateRect("Image", parent);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static TextMeshProUGUI CreateText(Transform parent, string text, float size, Color color,
                                      TextAlignmentOptions align)
    {
        RectTransform rt = CreateRect("Text", parent);
        TextMeshProUGUI tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (GameFonts.Japanese != null) tmp.font = GameFonts.Japanese;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
    }

    // ─── 色の定義（HomeKit と同じ色。ここは昔からの名前を残してあるだけ） ───
    public static readonly Color RangedColor = HomeKit.Far;
    public static readonly Color MeleeColor = HomeKit.Near;
    public static readonly Color PhysicalColor = HomeKit.Phy;
    public static readonly Color MagicColor = HomeKit.Mag;
    public static readonly Color BloodColor = HomeKit.Blood;
    public static readonly Color AttackColor = HomeKit.Atk;
    public static readonly Color DefenseColor = HomeKit.Def;

    public static Color RarityColor(int rarity) => HomeKit.RarityColor(rarity);
    public static string RarityLabel(int rarity) => HomeKit.RarityLabel(rarity);

    // レアリティごとの暗い面の色（店の札など、板を自分で塗る所が使う）
    public static Color RarityTint(int rarity) => Color.Lerp(UITheme.FillRaised, RarityColor(rarity), 0.12f);

    // 絵の後ろの光（レアリティが高いほど強い）
    static float GlowAlpha(int rarity)
    {
        switch (rarity)
        {
            case 1: return 0.16f;
            case 2: return 0.28f;
            case 3: return 0.40f;
            case 4: return 0.52f;
            default: return 0.10f;
        }
    }

    public static Badge ElementBadge(WeaponElement element)
    {
        switch (element)
        {
            case WeaponElement.Magic: return new Badge("魔法", MagicColor, "Types/type_magic");
            case WeaponElement.Blood: return new Badge("血", BloodColor, "Types/type_blood");
            default: return new Badge("物理", PhysicalColor, "Types/type_physical");
        }
    }

    public static Badge MoveTypeBadge(WeaponMoveType moveType)
    {
        switch (moveType)
        {
            case WeaponMoveType.Melee: return new Badge("近接", MeleeColor, "Types/type_melee");
            case WeaponMoveType.InstantLaser: return new Badge("光線", RangedColor, "Types/type_ranged");
            default: return new Badge("遠距離", RangedColor, "Types/type_ranged");
        }
    }

    public static Badge WeaponTypeBadge(WeaponType type)
        => type == WeaponType.Attack
            ? new Badge("攻", AttackColor, "Types/type_attack") : new Badge("守", DefenseColor, "Types/type_defense");
}
