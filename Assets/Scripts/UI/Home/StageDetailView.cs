using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 挑戦前のステージ詳細（2026-11-28 並べ直し・UI の作り直し ②-8）
//
// 問い：「ここへ行く？ 何が手に入る？ 何が出る？」
// 視線：上の帯（番号・名前・×）→ 景色（ボスの札・討伐の判子）
//       → 手に入る物（持っていない物が先・光る）→ 出る敵 → 下の「装備」「挑戦する」
// 形：道の札と同じ紙（依頼書）。真ん中はまとめてスクロール。決まった幅は使わない。
// シーンの ChallengeButton・CloseDetailButton はそのまま使う（押した時の処理と案内の指のため）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class StageDetailView : MonoBehaviour
{
    // 紙の色（StageRouteView の札と同じ）
    static readonly Color PaperCol  = new Color32(0xE6, 0xD2, 0xA2, 0xFF);
    static readonly Color PaperEdge = new Color32(0x5A, 0x3E, 0x1E, 0xFF);
    static readonly Color Ink       = new Color32(0x3A, 0x28, 0x12, 0xFF);
    static readonly Color Ink2      = new Color32(0x7A, 0x5A, 0x32, 0xFF);
    static readonly Color Wax       = new Color32(0xA8, 0x32, 0x2A, 0xFF);
    static readonly Color StampCol  = new Color32(0xA8, 0x2A, 0x20, 0xFF);
    static readonly Color Slot      = new Color32(0x2A, 0x20, 0x16, 0xFF);   // 紙にあいた暗い窓
    static readonly Color Unknown   = new Color(0.10f, 0.07f, 0.04f, 0.92f);  // まだ会っていない敵の影

    const float HeaderH = 118f, FooterH = 156f, Side = 24f;
    const int DropColumns = 4, EnemyColumns = 2;

    StageSelectManager owner;
    bool built;

    TextMeshProUGUI tagText, titleText, dropCount, enemyCount;
    Image tagPlate, heroPic, heroBack, stamp;
    AspectRatioFitter heroBackFit;
    RectTransform heroWindow, bossChip, dropList, enemyList;
    TextMeshProUGUI bossName;
    ScrollRect scroll;
    Button equipButton, challenge;

    readonly List<Transform> popItems = new List<Transform>();

    public static StageDetailView Attach(GameObject panel, StageSelectManager owner)
    {
        if (panel == null) return null;
        StageDetailView view = panel.GetComponent<StageDetailView>();
        if (view == null) view = panel.AddComponent<StageDetailView>();
        view.owner = owner;
        view.Build();
        return view;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 枠組みを 1 回だけ組む
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void Build()
    {
        if (built) return;
        built = true;

        RectTransform root = (RectTransform)transform;
        challenge = Find<Button>("ChallengeButton");
        Button close = Find<Button>("CloseDetailButton");

        // シーンにある古い中身は隠す（2 つのボタンだけ使う）
        for (int i = 0; i < root.childCount; i++)
        {
            Transform c = root.GetChild(i);
            if ((challenge != null && c == challenge.transform) || (close != null && c == close.transform)) continue;
            c.gameObject.SetActive(false);
        }

        // 紙：パネルいっぱい（決まった幅をやめた）
        root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one;
        root.pivot = new Vector2(0.5f, 0.5f);
        root.offsetMin = new Vector2(10f, 10f); root.offsetMax = new Vector2(-10f, -10f);
        Image bg = root.GetComponent<Image>();
        if (bg == null) bg = root.gameObject.AddComponent<Image>();
        Pix.Apply(bg, Pix.Shape.Solid, PaperCol);
        PixFit.Add(bg);
        bg.raycastTarget = true;   // 紙の上を押しても閉じない
        HomeKit.Outline(root, PaperEdge, "Rim", true).transform.SetAsFirstSibling();

        BuildHeader(root, close);
        BuildBody(root);
        BuildFooter(root);
    }

    // 上の帯：番号の札（封蝋の赤）・名前・×
    void BuildHeader(RectTransform root, Button close)
    {
        RectTransform head = HomeKit.Rect(root, "Header");
        HomeKit.Top(head, 0f, HeaderH);

        tagPlate = HomeKit.Plate(head, Pix.Shape.Solid, Wax, "Tag");
        RectTransform tr = tagPlate.rectTransform;
        tr.anchorMin = new Vector2(0f, 0.5f); tr.anchorMax = new Vector2(0f, 0.5f); tr.pivot = new Vector2(0f, 0.5f);
        tr.anchoredPosition = new Vector2(Side, -4f); tr.sizeDelta = new Vector2(130f, 64f);
        tagText = HomeKit.Text(tagPlate.transform, "", 34f, PaperCol, TextAlignmentOptions.Center, "T", true);
        HomeKit.Fill(tagText.rectTransform, 4f, 0f, 4f, 0f);
        tagText.enableAutoSizing = true; tagText.fontSizeMin = 20f; tagText.fontSizeMax = 34f;

        titleText = HomeKit.Text(head, "", 50f, Ink, TextAlignmentOptions.Left, "Title", true);
        HomeKit.Fill(titleText.rectTransform, Side + 130f + 18f, 8f, 124f, 0f);
        titleText.enableAutoSizing = true; titleText.fontSizeMin = 28f; titleText.fontSizeMax = 50f;

        Image line = HomeKit.Flat(head, new Color(Ink2.r, Ink2.g, Ink2.b, 0.55f), "Line");
        HomeKit.Bottom(line.rectTransform, 0f, 3f, Side, Side);

        if (close != null)
        {
            RectTransform cr = (RectTransform)close.transform;
            cr.SetParent(head, false);
            cr.anchorMin = cr.anchorMax = new Vector2(1f, 0.5f); cr.pivot = new Vector2(1f, 0.5f);
            cr.anchoredPosition = new Vector2(-Side + 6f, -4f); cr.sizeDelta = new Vector2(88f, 88f);
            Image ci = close.targetGraphic as Image ?? close.GetComponent<Image>();
            if (ci != null) { ci.sprite = Pix.Disc; ci.type = Image.Type.Simple; ci.preserveAspect = true; ci.color = new Color(0.16f, 0.10f, 0.05f, 0.92f); }
            close.transition = Selectable.Transition.ColorTint;
            foreach (TextMeshProUGUI t in close.GetComponentsInChildren<TextMeshProUGUI>(true)) t.gameObject.SetActive(false);
            foreach (Transform t in close.transform) if (t.name == "X") t.gameObject.SetActive(false);
            if (close.transform.Find("PixX") == null)
            {
                Image x = HomeKit.Picture(close.transform, PixIcons.Get("close"), "PixX");
                x.color = PaperCol;
                HomeKit.Fill(x.rectTransform, 22f, 22f, 22f, 22f);
            }
            ButtonPress.Add(close.gameObject);
        }
    }

    // 真ん中：景色 → 手に入る物 → 出る敵（まとめてスクロール）
    void BuildBody(RectTransform root)
    {
        scroll = HomeKit.Scroll(root, out RectTransform content, 14f, 0, "Body");
        RectTransform sr = (RectTransform)scroll.transform;
        HomeKit.Fill(sr, 0f, HeaderH + 4f, 0f, FooterH);
        VerticalLayoutGroup v = content.GetComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset((int)Side, (int)Side, 14, 24);

        // 景色の窓（絵は窓いっぱいに。はみ出た所は切る）
        Image win = HomeKit.Plate(content, Pix.Shape.Solid, Slot, "Hero");
        HomeKit.Size(win, -1f, 360f);
        heroWindow = win.rectTransform;
        RectTransform mask = HomeKit.Rect(win.transform, "Mask");
        HomeKit.Fill(mask, 6f, 6f, 6f, 6f);
        mask.gameObject.AddComponent<RectMask2D>();
        // 後ろ：同じ絵を窓いっぱいに広げて暗く（左右の空きを埋める）。前：絵を切らずに真ん中へ
        heroBack = HomeKit.Picture(mask, null, "Back");
        heroBack.preserveAspect = false;
        RectTransform bkr = heroBack.rectTransform;
        bkr.anchorMin = bkr.anchorMax = new Vector2(0.5f, 0.5f); bkr.pivot = new Vector2(0.5f, 0.5f);
        heroBackFit = heroBack.gameObject.AddComponent<AspectRatioFitter>();
        heroBackFit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        heroPic = HomeKit.Picture(mask, null, "Picture");
        heroPic.preserveAspect = true;
        HomeKit.Fill(heroPic.rectTransform);
        HomeKit.Outline(win.transform, PaperEdge, "Edge", true);

        // ボスの札（景色の左下）
        Image boss = HomeKit.Plate(win.transform, Pix.Shape.Solid, new Color(0.12f, 0.05f, 0.04f, 0.92f), "BossChip");
        bossChip = boss.rectTransform;
        bossChip.anchorMin = new Vector2(0f, 0f); bossChip.anchorMax = new Vector2(0.75f, 0f); bossChip.pivot = new Vector2(0f, 0f);
        bossChip.offsetMin = new Vector2(16f, 16f); bossChip.offsetMax = new Vector2(0f, 16f + 64f);
        Image skull = HomeKit.Picture(boss.transform, PixIcons.Get("skull"), "Skull");
        skull.color = new Color(1f, 0.45f, 0.38f);
        HomeKit.TL(skull.rectTransform, 12f, 8f, 48f, 48f);
        bossName = HomeKit.Text(boss.transform, "", 30f, PaperCol, TextAlignmentOptions.Left, "Name", true);
        HomeKit.Fill(bossName.rectTransform, 70f, 0f, 14f, 0f);
        bossName.enableAutoSizing = true; bossName.fontSizeMin = 20f; bossName.fontSizeMax = UITheme.Readable(30f);
        HomeKit.Outline(boss.transform, Wax, "Edge");

        // 討伐の判子（景色の右上）
        stamp = MakeStamp(win.transform);

        // 手に入る物
        dropCount = Section(content, "手に入る物");
        dropList = HomeKit.VList(content, 10f, 0, "Drops");

        // 出る敵
        enemyCount = Section(content, "出る敵");
        enemyList = HomeKit.VList(content, 10f, 0, "Enemies");
    }

    static Image MakeStamp(Transform parent)
    {
        RectTransform rt = HomeKit.Rect(parent, "Stamp");
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f); rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-18f, -18f); rt.sizeDelta = new Vector2(150f, 74f);
        Image back = rt.gameObject.AddComponent<Image>();
        back.color = new Color(PaperCol.r, PaperCol.g, PaperCol.b, 0.85f);
        back.raycastTarget = false;
        HomeKit.Outline(rt, StampCol, "Ring", true);
        TextMeshProUGUI t = HomeKit.Text(rt, "討伐", 40f, StampCol, TextAlignmentOptions.Center, "T", true);
        HomeKit.Fill(t.rectTransform);
        return back;
    }

    // 見出し（紙の色）：左に名前、右に数
    static TextMeshProUGUI Section(Transform parent, string title)
    {
        RectTransform rt = HomeKit.Rect(parent, "Section_" + title);
        HomeKit.Size(rt, -1f, 66f);
        TextMeshProUGUI t = HomeKit.Text(rt, title, 32f, Ink, TextAlignmentOptions.Left, "Title", true);
        HomeKit.Fill(t.rectTransform, 2f, 0f, 200f, 10f);
        TextMeshProUGUI r = HomeKit.Text(rt, "", 30f, Ink2, TextAlignmentOptions.Right, "Right", true);
        HomeKit.Fill(r.rectTransform, 200f, 0f, 2f, 10f);
        Image line = HomeKit.Flat(rt, new Color(Ink2.r, Ink2.g, Ink2.b, 0.55f), "Line");
        HomeKit.Bottom(line.rectTransform, 0f, 3f);
        return r;
    }

    // 下の帯：「装備」（左・小）と「挑戦する」（右・琥珀）
    void BuildFooter(RectTransform root)
    {
        Image band = HomeKit.Flat(root, new Color(PaperEdge.r, PaperEdge.g, PaperEdge.b, 0.16f), "FooterBand");
        HomeKit.Bottom(band.rectTransform, 0f, FooterH, 6f, 6f);
        Image line = HomeKit.Flat(root, new Color(Ink2.r, Ink2.g, Ink2.b, 0.55f), "FooterLine");
        HomeKit.Bottom(line.rectTransform, FooterH, 3f, Side, Side);

        equipButton = HomeKit.Button(root, "装備", HomeKit.Btn.Normal, OpenEquip, 36f, "StageEquipButton");

        if (challenge != null)
        {
            Image img = challenge.targetGraphic as Image ?? challenge.GetComponent<Image>();
            if (img != null) { Pix.Apply(img, Pix.Shape.Solid, HomeKit.Primary); PixFit.Add(img); }
            foreach (TextMeshProUGUI t in challenge.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                t.text = "挑戦する"; t.fontSize = 44f; t.color = UITheme.DarkText; t.fontStyle = FontStyles.Bold;
                t.enableAutoSizing = false; t.alignment = TextAlignmentOptions.Center;
            }
            challenge.transition = Selectable.Transition.ColorTint;
            ColorBlock cb = challenge.colors;
            cb.normalColor = cb.highlightedColor = cb.selectedColor = Color.white;
            cb.pressedColor = new Color(0.78f, 0.78f, 0.78f);
            cb.disabledColor = new Color(0.42f, 0.44f, 0.52f, 1f);
            cb.colorMultiplier = 1f;
            challenge.colors = cb;
            ButtonPress.Add(challenge.gameObject);
            challenge.transform.SetAsLastSibling();
        }
        PlaceFooter(true);
    }

    void PlaceFooter(bool withEquip)
    {
        const float pad = 22f, h = 116f, split = 0.32f;
        float y = (FooterH - h) * 0.5f;
        if (equipButton != null)
        {
            equipButton.gameObject.SetActive(withEquip);
            RectTransform e = (RectTransform)equipButton.transform;
            e.anchorMin = new Vector2(0f, 0f); e.anchorMax = new Vector2(split, 0f); e.pivot = new Vector2(0.5f, 0f);
            e.offsetMin = new Vector2(Side, y); e.offsetMax = new Vector2(-pad * 0.5f, y + h);
        }
        if (challenge != null)
        {
            RectTransform c = (RectTransform)challenge.transform;
            c.anchorMin = new Vector2(withEquip ? split : 0f, 0f); c.anchorMax = new Vector2(1f, 0f); c.pivot = new Vector2(0.5f, 0f);
            c.offsetMin = new Vector2(withEquip ? pad * 0.5f : Side, y); c.offsetMax = new Vector2(-Side, y + h);
        }
    }

    void OpenEquip()
    {
        EquipmentPanelUI equip = FindObjectOfType<EquipmentPanelUI>(true);
        if (equip == null || equip.equipmentPanel == null) return;
        equip.equipmentPanel.transform.SetAsLastSibling();   // マップの画面より上に出す
        equip.OpenPanel();
        // ★ 2026-12-07 装備の画面の下に「挑戦する」（この詳細の「挑戦する」と同じ。戻らずに出発できる）
        if (BuildScreen.Current != null && challenge != null && challenge.gameObject.activeInHierarchy)
        {
            Button go = challenge;
            BuildScreen.Current.ShowGo("挑戦する", () => go.onClick.Invoke());
        }
    }

    T Find<T>(string name) where T : Component
    {
        Transform t = transform.Find(name);
        return t != null ? t.GetComponent<T>() : null;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 中身を入れ替える
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public void Show(StageData stage)
    {
        Build();
        if (stage == null) return;
        EncyclopediaDatabase.Build();   // 図鑑を最新にしてから「？」の判定をする

        ContinentData continent = StageInfo.ContinentOf(stage);
        int number = owner != null ? owner.StageNumber(stage) : 0;
        bool cleared = StageProgress.IsCleared(stage);

        tagText.text = continent != null && number > 0 ? continent.continentNumber + "-" + number : (number > 0 ? number.ToString() : "");
        tagPlate.gameObject.SetActive(tagText.text.Length > 0);
        titleText.text = stage.stageName;
        PlaceFooter(StoryProgress.TutorialDone);   // 0 章の案内の間は「装備」を出さない

        // 景色
        // ★ 2026-12-27 横長の絵がある面（1 章）は、窓いっぱいに出す（Tools/scenery/make_stage_cards.py が今の背景から切り出す）
        Sprite wide = stage.stageImage != null ? Resources.Load<Sprite>("UI/Stages/Wide/" + stage.stageImage.name) : null;
        heroPic.sprite = wide != null ? wide : stage.stageImage;
        heroPic.preserveAspect = wide == null;
        heroPic.enabled = heroPic.sprite != null;
        heroPic.color = Color.white;
        heroBack.sprite = stage.stageImage;
        heroBack.enabled = stage.stageImage != null;
        heroBack.color = new Color(0.32f, 0.28f, 0.26f, 1f);
        if (stage.stageImage != null)
            heroBackFit.aspectRatio = stage.stageImage.rect.width / Mathf.Max(1f, stage.stageImage.rect.height);
        stamp.gameObject.SetActive(cleared);

        popItems.Clear();
        HomeKit.Clear(dropList);
        HomeKit.Clear(enemyList);

        // 出る敵（先に集めて、ボスの名前を景色の札に出す）
        List<EncyclopediaDatabase.EnemyEntry> enemies = BuildEnemyList(stage, out List<int> counts);
        EncyclopediaDatabase.EnemyEntry bossEntry = StageInfo.BossOf(stage);
        bossChip.gameObject.SetActive(bossEntry != null);
        bossName.text = bossEntry == null ? "" : EncyclopediaDatabase.IsKnown(bossEntry) ? bossEntry.displayName : "？？？";

        // 手に入る物
        int owned;
        int total = FillDrops(stage, out owned);
        dropCount.text = total > 0 ? owned + "/" + total : "";
        dropCount.color = total > 0 && owned >= total ? new Color32(0xB0, 0x78, 0x10, 0xFF) : Ink2;
        if (total == 0) Note(dropList, "—");

        enemyCount.text = enemies.Count > 0 ? enemies.Count.ToString() : "";
        RectTransform row = null;
        for (int i = 0; i < enemies.Count; i++)
        {
            if (i % EnemyColumns == 0) row = NewRow(enemyList, 112f);
            EncyclopediaDatabase.EnemyEntry en = enemies[i];
            bool known = EncyclopediaDatabase.IsKnown(en);
            GameObject card = EnemyCard(row, en, counts[i], known, en.isBoss || en == bossEntry);
            AddTip(card, () => EnemyTip(en, known));   // 長押しで中身
            popItems.Add(card.transform);
        }
        PadRow(row, enemies.Count, EnemyColumns);
        if (enemies.Count == 0) Note(enemyList, "—");

        // 開くたびに一番上から。札が順に弾む
        Canvas.ForceUpdateCanvases();
        scroll.StopMovement();
        scroll.verticalNormalizedPosition = 1f;
        UiFx.Stagger(popItems, 0.03f, 0.12f);
    }

    static RectTransform NewRow(Transform parent, float h)
    {
        RectTransform row = HomeKit.HRow(parent, h, 12f, TextAnchor.MiddleLeft, 0, 0, "Row");
        row.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
        return row;
    }

    // 行の残りを空きで埋める（最後の行の札が横に伸びないように）
    static void PadRow(RectTransform row, int count, int columns)
    {
        if (row == null) return;
        int rest = (columns - count % columns) % columns;
        for (int i = 0; i < rest; i++) HomeKit.Size(HomeKit.Rect(row, "Spacer"), 0f, -1f, 1f);
    }

    static void Note(Transform parent, string text)
    {
        TextMeshProUGUI t = HomeKit.Text(parent, text, 30f, Ink2, TextAlignmentOptions.Center, "Note");
        HomeKit.Size(t, -1f, 70f);
    }

    // ─── 手に入る物の札 ───
    // 暗い窓・レア度の色の縁・大きな絵・名前。種類は左上の小さな印。
    // 持っていない物：金の光ときらめき（先に並ぶ）。持っている物：沈めて右上にチェック。
    int FillDrops(StageData stage, out int owned)
    {
        StageInfo.Drops(stage, out List<WeaponData> weapons, out List<SkillData> skills, out List<AccessoryData> accessories);
        Dictionary<Object, float> pity = StageInfo.PityBonuses(stage);   // 奪い損ねて上がっている確率

        var list = new List<(bool owned, bool known, Sprite icon, string name, int rarity, string kind, System.Func<string> tip, Object item)>();
        foreach (WeaponData w in weapons)
        {
            WeaponData d = w;
            bool known = EncyclopediaDatabase.IsKnown(EncyclopediaDatabase.GetWeapon(d));
            list.Add((ItemTips.IsOwned(d), known, d.iconSprite, d.weaponName, (int)d.rarity, "sword", () => ItemTips.Weapon(d, known), d));
        }
        foreach (SkillData s in skills)
        {
            SkillData d = s;
            bool known = EncyclopediaDatabase.IsKnown(EncyclopediaDatabase.GetSkill(d));
            list.Add((ItemTips.IsOwned(d), known, d.iconSprite, d.skillName, d.rarity, "magic", () => ItemTips.Skill(d, known), d));
        }
        foreach (AccessoryData a in accessories)
        {
            AccessoryData d = a;
            bool known = ItemTips.IsOwned(d);   // アクセサリは図鑑が無いので、持っていれば見せる
            list.Add((known, known, d.iconSprite, d.accessoryName, d.rarity, "ring", () => ItemTips.Accessory(d, known), d));
        }

        owned = 0;
        int n = 0;
        RectTransform row = null;
        for (int pass = 0; pass < 2; pass++)   // 持っていない物が先
            foreach (var x in list)
            {
                if (x.owned != (pass == 1)) continue;
                if (n % DropColumns == 0) row = NewRow(dropList, 226f);
                pity.TryGetValue(x.item, out float bonus);
                GameObject card = DropCard(row, x.known, x.icon, x.name, x.rarity, x.kind, x.owned, bonus);
                AddTip(card, x.tip);
                popItems.Add(card.transform);
                if (x.owned) owned++;
                n++;
            }
        PadRow(row, n, DropColumns);
        return list.Count;
    }

    static GameObject DropCard(Transform row, bool known, Sprite icon, string name, int rarity, string kind, bool owned, float pity)
    {
        Color edge = known ? HomeKit.RarityColor(rarity) : new Color32(0x6A, 0x58, 0x40, 0xFF);
        RectTransform card = HomeKit.Rect(row, "Drop");
        HomeKit.Size(card, 0f, -1f, 1f);
        Image hit = card.gameObject.AddComponent<Image>();
        hit.color = new Color(0f, 0f, 0f, 0f);   // 長押しを受ける

        RectTransform body = HomeKit.Rect(card, "Body");
        HomeKit.Fill(body);
        Image win = HomeKit.Plate(body, Pix.Shape.Solid, Slot, "Window");
        HomeKit.Fill(win.rectTransform);
        HomeKit.Outline(win.transform, edge, "Edge", true);

        // 絵（上 7 割）
        RectTransform pic = HomeKit.Rect(body, "PicArea");
        pic.anchorMin = new Vector2(0f, 0.30f); pic.anchorMax = new Vector2(1f, 1f);
        pic.offsetMin = new Vector2(14f, 4f); pic.offsetMax = new Vector2(-14f, -14f);
        if (known && icon != null)
        {
            Image p = HomeKit.Picture(pic, icon, "Pic");
            HomeKit.Fill(p.rectTransform);
            if (owned) p.color = new Color(0.62f, 0.62f, 0.66f, 1f);   // 持っている物は少し沈める
        }
        else
        {
            TextMeshProUGUI q = HomeKit.Text(pic, "？", 72f, new Color32(0x8A, 0x74, 0x52, 0xFF), TextAlignmentOptions.Center, "Q", true);
            HomeKit.Fill(q.rectTransform);
        }

        // 名前（下 3 割、暗い帯）
        Image band = HomeKit.Flat(body, new Color(0f, 0f, 0f, 0.35f), "NameBand");
        RectTransform br = band.rectTransform;
        br.anchorMin = new Vector2(0f, 0f); br.anchorMax = new Vector2(1f, 0.30f);
        br.offsetMin = new Vector2(6f, 6f); br.offsetMax = new Vector2(-6f, 0f);
        TextMeshProUGUI nt = HomeKit.Text(band.transform, known ? name : "？？？", 24f, known ? HomeKit.Ink : new Color32(0x9A, 0x86, 0x66, 0xFF), TextAlignmentOptions.Center, "Name", true);
        HomeKit.Fill(nt.rectTransform, 6f, 0f, 6f, 0f);
        nt.enableAutoSizing = true; nt.fontSizeMin = 16f; nt.fontSizeMax = UITheme.Readable(24f);

        // 種類（左上の小さな印）
        Image k = HomeKit.Picture(body, PixIcons.Get(kind), "Kind");
        k.color = new Color(1f, 1f, 1f, 0.85f);
        HomeKit.TL(k.rectTransform, 10f, 10f, 30f, 30f);

        if (owned)
        {
            Image disc = HomeKit.Dot(card, HomeKit.Good, 40f, "Owned");
            RectTransform dr = disc.rectTransform;
            dr.anchorMin = dr.anchorMax = new Vector2(1f, 1f); dr.pivot = new Vector2(1f, 1f);
            dr.anchoredPosition = new Vector2(-6f, -6f); dr.sizeDelta = new Vector2(40f, 40f);
            Image chk = HomeKit.Picture(disc.transform, PixIcons.Get("check"), "Check");
            chk.color = UITheme.DarkText;
            HomeKit.Fill(chk.rectTransform, 8f, 8f, 8f, 8f);
        }
        else
        {
            NewItemMark.Attach(card.gameObject);   // 金の光ときらめき
        }

        if (pity > 0f)   // 奪い損ねて上がっている確率（左下）
        {
            Image chip = HomeKit.Plate(card, Pix.Shape.Solid, HomeKit.Gold, "Pity");
            RectTransform cr = chip.rectTransform;
            cr.anchorMin = new Vector2(0f, 0.30f); cr.anchorMax = new Vector2(0f, 0.30f); cr.pivot = new Vector2(0f, 0f);
            cr.anchoredPosition = new Vector2(8f, 6f); cr.sizeDelta = new Vector2(84f, 34f);
            TextMeshProUGUI pt = HomeKit.Text(chip.transform, "+" + Mathf.RoundToInt(pity * 100f) + "%", 22f, UITheme.DarkText, TextAlignmentOptions.Center, "T", true);
            HomeKit.Fill(pt.rectTransform);
        }
        return card.gameObject;
    }

    // ─── 出る敵の札 ───
    // 絵（まだ会っていない敵は影）・名前・数・脅威。ボスは赤い縁とどくろ。
    static GameObject EnemyCard(Transform row, EncyclopediaDatabase.EnemyEntry e, int count, bool known, bool boss)
    {
        RectTransform card = HomeKit.Rect(row, "Enemy");
        HomeKit.Size(card, 0f, -1f, 1f);
        Image win = HomeKit.Plate(card, Pix.Shape.Solid, Slot, "Window", true);
        HomeKit.Fill(win.rectTransform);
        HomeKit.Outline(win.transform, boss ? Wax : new Color32(0x6A, 0x58, 0x40, 0xFF), "Edge", boss);

        RectTransform pic = HomeKit.Rect(card, "PicArea");
        pic.anchorMin = new Vector2(0f, 0f); pic.anchorMax = new Vector2(0f, 1f); pic.pivot = new Vector2(0f, 0.5f);
        pic.offsetMin = new Vector2(10f, 10f); pic.offsetMax = new Vector2(10f + 92f, -10f);
        if (e.icon != null)
        {
            Image p = HomeKit.Picture(pic, e.icon, "Pic");
            EnemyBookIcon.Set(p, e);   // ★ 2026-12-27 今の戦いの姿
            HomeKit.Fill(p.rectTransform);
            if (known) StoryIcon.Apply(p, EnemyBookHero.Tone(e));
            else p.color = Unknown;   // 影だけ見せる
        }
        else
        {
            TextMeshProUGUI q = HomeKit.Text(pic, "？", 56f, new Color32(0x8A, 0x74, 0x52, 0xFF), TextAlignmentOptions.Center, "Q", true);
            HomeKit.Fill(q.rectTransform);
        }

        TextMeshProUGUI nt = HomeKit.Text(card, known ? e.displayName : "？？？", 30f, known ? HomeKit.Ink : new Color32(0x9A, 0x86, 0x66, 0xFF), TextAlignmentOptions.Left, "Name", true);
        RectTransform nr = nt.rectTransform;
        nr.anchorMin = new Vector2(0f, 0.5f); nr.anchorMax = new Vector2(1f, 1f);
        nr.offsetMin = new Vector2(114f, 0f); nr.offsetMax = new Vector2(boss ? -54f : -12f, -8f);
        nt.enableAutoSizing = true; nt.fontSizeMin = 18f; nt.fontSizeMax = UITheme.Readable(30f);

        string cls = e.profile != null ? e.profile.enemyClass.ToString() : (boss ? "A" : "C");
        TextMeshProUGUI info = HomeKit.Text(card, "×" + count, 28f, HomeKit.Gold, TextAlignmentOptions.Left, "Count", true);
        RectTransform ir = info.rectTransform;
        ir.anchorMin = new Vector2(0f, 0f); ir.anchorMax = new Vector2(1f, 0.5f);
        ir.offsetMin = new Vector2(114f, 8f); ir.offsetMax = new Vector2(-12f, 0f);

        if (boss)
        {
            Image skull = HomeKit.Picture(card, PixIcons.Get("skull"), "Skull");
            skull.color = new Color(1f, 0.45f, 0.38f);
            HomeKit.TR(skull.rectTransform, 10f, 10f, 38f, 38f);
        }
        if (known && e.displayName.Contains("脅威")) return card.gameObject;   // 名前に脅威が入っている時は札を出さない
        Image clsChip = HomeKit.Plate(card, Pix.Shape.Solid, ThreatColor(cls), "Threat");
        RectTransform cr = clsChip.rectTransform;
        cr.anchorMin = cr.anchorMax = new Vector2(1f, 0f); cr.pivot = new Vector2(1f, 0f);
        cr.anchoredPosition = new Vector2(-12f, 12f); cr.sizeDelta = new Vector2(44f, 36f);
        TextMeshProUGUI ct = HomeKit.Text(clsChip.transform, cls, 24f, UITheme.DarkText, TextAlignmentOptions.Center, "T", true);
        HomeKit.Fill(ct.rectTransform);

        return card.gameObject;
    }

    static Color ThreatColor(string cls)
    {
        switch (cls)
        {
            case "SSS":
            case "S": return new Color32(0xE8, 0x4A, 0x3C, 0xFF);
            case "A": return new Color32(0xF0, 0x8A, 0x3C, 0xFF);
            case "B": return new Color32(0xE0, 0xB8, 0x4A, 0xFF);
            default:  return new Color32(0xA9, 0xB1, 0xC4, 0xFF);
        }
    }

    // ─── 出る敵を集める（ウェーブの設定が正） ───
    List<EncyclopediaDatabase.EnemyEntry> BuildEnemyList(StageData stage, out List<int> counts)
    {
        List<EncyclopediaDatabase.EnemyEntry> result = new List<EncyclopediaDatabase.EnemyEntry>();
        counts = new List<int>();
        Dictionary<string, int> total = new Dictionary<string, int>();
        List<string> order = new List<string>();

        if (stage.waves != null)
            foreach (WaveData wave in stage.waves)
            {
                if (wave == null || wave.enemyEntries == null) continue;
                foreach (EnemySpawnEntry entry in wave.enemyEntries)
                {
                    if (entry == null || entry.enemyPrefab == null) continue;
                    string id = entry.enemyPrefab.name;
                    if (!total.ContainsKey(id)) { total[id] = 0; order.Add(id); }
                    total[id] += Mathf.Max(1, entry.count);
                }
            }

        // 脅威の高い順（S → A → B → C …）。同じ脅威の中は出てくる順
        var list = new List<(EncyclopediaDatabase.EnemyEntry e, int n, int rank, int at)>();
        foreach (string id in order)
        {
            EncyclopediaDatabase.EnemyEntry entry = EncyclopediaDatabase.GetEnemy(id);
            if (entry == null) continue;
            list.Add((entry, total[id], ThreatRank(entry), list.Count));
        }
        list.Sort((a, b) => a.rank != b.rank ? a.rank.CompareTo(b.rank) : a.at.CompareTo(b.at));
        foreach (var x in list) { result.Add(x.e); counts.Add(x.n); }
        return result;
    }

    // 脅威の順位（小さいほど強い）。物語のデータが無い敵は、ボスなら A、ほかは C と同じ
    static int ThreatRank(EncyclopediaDatabase.EnemyEntry e)
    {
        if (e.profile != null) return Threat.Order(e.profile.enemyClass);
        return e.isBoss ? (int)EnemyClass.A : (int)EnemyClass.C;
    }

    // ─── 長押しの説明 ───
    static string EnemyTip(EncyclopediaDatabase.EnemyEntry e, bool known)
    {
        if (!known) return "？？？";
        System.Text.StringBuilder b = new System.Text.StringBuilder();
        b.Append($"<b>{e.displayName}</b>");
        if (e.profile != null) b.Append($"　脅威{e.profile.enemyClass}");
        if (e.controller != null) b.Append($"\nHP {e.controller.maxHP:0}　攻撃 {e.controller.basePower:0}");
        List<string> w = new List<string>();
        foreach (WeaponData d in e.useWeapons) if (d != null) w.Add(d.stealResult != null ? d.stealResult.weaponName : d.weaponName);
        if (w.Count > 0) b.Append("\n武器：" + string.Join("・", w));
        List<string> sk = new List<string>();
        foreach (SkillData d in e.useSkills) if (d != null) sk.Add(d.skillName);
        if (sk.Count > 0) b.Append("\nスキル：" + string.Join("・", sk));
        return b.ToString();
    }

    static void AddTip(GameObject card, System.Func<string> text)
    {
        if (card == null) return;
        Graphic g = card.GetComponent<Graphic>();
        if (g == null) g = card.GetComponentInChildren<Graphic>();
        if (g != null) LongPressTip.Add(g, text);
    }
}
