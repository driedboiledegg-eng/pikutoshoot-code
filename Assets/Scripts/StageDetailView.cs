using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 挑戦前のステージ詳細画面
//
// 【前の問題】
//  敵の名前が縦に並ぶだけで、どんな場所なのか、何が手に入るのかが
//  分からなかった。画像の枠も空のままだった。
//
// 【直した点】
//  ・ステージの絵と説明文を上に置いた
//  ・「出現する敵」と「手に入るもの」を分けて並べた
//  ・まだ会ったことのない敵や、見たことのない武器・スキルは
//    図鑑と同じ判定で「？」にする
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class StageDetailView : MonoBehaviour
{
    const float PanelWidth = 950f;

    StageSelectManager owner;
    bool built;

    Image stageFrame;
    Image stageImage;
    TextMeshProUGUI titleText;
    TextMeshProUGUI descriptionText;
    TextMeshProUGUI enemyHeader;
    TextMeshProUGUI dropHeader;
    RectTransform enemyGrid;
    RectTransform dropGrid;

    readonly List<GameObject> spawned = new List<GameObject>();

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
    // 枠組みを1回だけ組み立てる
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void Build()
    {
        if (built) return;
        built = true;

        RectTransform root = (RectTransform)transform;
        UITheme.MakePanel(gameObject, UITheme.Panel);

        // 見出し（シーンのテキストをそのまま使う）
        titleText = Find<TextMeshProUGUI>("DetailStageName");
        if (titleText == null)
            titleText = UITheme.NewText(root, "", 44f, UITheme.Text,
                TextAlignmentOptions.Left, "DetailStageName");
        UITheme.StyleText(titleText, 44f, UITheme.Text, TextAlignmentOptions.Left);
        UITheme.PlaceTopLeft(titleText.rectTransform, 32f, 22f, 640f, 62f);

        // 閉じるボタン（右上）
        Button close = Find<Button>("CloseDetailButton");
        if (close != null)
        {
            UITheme.StyleButton(close, UITheme.PanelRaised, UITheme.Text, 34f);
            UITheme.PlaceTopRight((RectTransform)close.transform, 26f, 22f, 84f, 84f);
        }

        // ステージの絵
        stageFrame = UITheme.NewPanel(root, UITheme.PanelSunken, "StageFrame");
        UITheme.PlaceTopStretch(stageFrame.rectTransform, 30f, 104f, 320f);

        stageImage = Find<Image>("DetailStageImage");
        if (stageImage == null)
            stageImage = UITheme.NewPanel(root, Color.white, "DetailStageImage");
        stageImage.transform.SetParent(stageFrame.rectTransform, false);
        stageImage.sprite = null;
        stageImage.type = Image.Type.Simple;
        stageImage.preserveAspect = true;
        UITheme.Inset(stageImage.rectTransform, 6f, 6f, 6f, 6f);

        // 説明文
        descriptionText = UITheme.NewText(root, "", 23f, UITheme.SubText,
            TextAlignmentOptions.TopLeft, "Description");
        descriptionText.textWrappingMode = TextWrappingModes.Normal;
        descriptionText.enableAutoSizing = true;
        descriptionText.fontSizeMin = 17f;
        descriptionText.fontSizeMax = 23f;
        UITheme.PlaceTopStretch(descriptionText.rectTransform, 34f, 436f, 92f);

        // 出現する敵
        enemyHeader = UITheme.NewText(root, "出現する敵", 28f, UITheme.Text,
            TextAlignmentOptions.Left, "EnemyHeader");
        UITheme.PlaceTopLeft(enemyHeader.rectTransform, 32f, 538f, 600f, 42f);

        enemyGrid = NewGrid(root, "EnemyGrid", 584f, 258f, 4,
            new Vector2(214f, 120f));

        // 手に入るもの
        dropHeader = UITheme.NewText(root, "手に入るもの", 28f, UITheme.Text,
            TextAlignmentOptions.Left, "DropHeader");
        UITheme.PlaceTopLeft(dropHeader.rectTransform, 32f, 862f, 600f, 42f);

        dropGrid = NewGrid(root, "DropGrid", 908f, 282f, 5,
            new Vector2(168f, 200f));

        // 挑戦ボタン（下に固定）
        Button challenge = Find<Button>("ChallengeButton");
        if (challenge != null)
        {
            UITheme.StyleButton(challenge, UITheme.Accent, Color.white, 38f, "挑戦する");
            UITheme.PlaceBottomStretch(
                (RectTransform)challenge.transform, 120f, 26f, 110f);
        }

        // もう使わない古い敵リストは隠す
        Transform oldScroll = transform.Find("StageScrollView");
        if (oldScroll != null) oldScroll.gameObject.SetActive(false);
        ApplyContractArt(root, challenge, close);
    }

    // ★ 2026-10-23：依頼の書類の絵（生成AI、UI/Docs）に合わせて並べ直す。書類の縁と、下のリボン・封蝋の内側に収める
    void ApplyContractArt(RectTransform root, Button challenge, Button close)
    {
        Sprite sheet = UIArt.Get("Docs/contract_sheet");
        if (sheet == null) return;
        Image bg = root.GetComponent<Image>();
        if (bg != null) { bg.sprite = sheet; bg.type = Image.Type.Simple; bg.color = Color.white; bg.preserveAspect = false; }

        // 書類は 950x1400。下の 23% はリボンと封蝋なので、中身は上から 1000 までに収める
        const float side = 100f;
        UITheme.PlaceTopStretch(titleText.rectTransform, side + 70f, 98f, 60f);
        titleText.alignment = TextAlignmentOptions.Center;
        titleText.enableAutoSizing = true; titleText.fontSizeMin = 34f; titleText.fontSizeMax = 54f; titleText.fontStyle = FontStyles.Bold;
        if (close != null)
        {
            Sprite x = UIArt.Get("Kit/close");
            Image ci = close.targetGraphic as Image;
            if (x != null && ci != null)
            {
                ci.sprite = x; ci.type = Image.Type.Simple; ci.preserveAspect = true; ci.color = Color.white;
                close.transition = Selectable.Transition.ColorTint;
                ColorBlock c = close.colors; c.normalColor = c.selectedColor = Color.white; close.colors = c;
                foreach (TextMeshProUGUI t in close.GetComponentsInChildren<TextMeshProUGUI>(true)) t.gameObject.SetActive(false);
            }
            UITheme.PlaceTopRight((RectTransform)close.transform, 74f, 84f, 80f, 80f);
        }

        // 絵：印刷された額縁
        Sprite pic = UIArt.Get("Docs/contract_picture");
        if (pic != null) { stageFrame.sprite = pic; stageFrame.type = Image.Type.Sliced; stageFrame.pixelsPerUnitMultiplier = 0.3f; stageFrame.color = Color.white; }
        UITheme.PlaceTopStretch(stageFrame.rectTransform, side, 162f, 230f);
        stageImage.preserveAspect = true;
        UITheme.Inset(stageImage.rectTransform, 34f, 30f, 34f, 30f);

        UITheme.PlaceTopStretch(descriptionText.rectTransform, side + 8f, 398f, 62f);
        descriptionText.fontSizeMax = 27f; descriptionText.fontSizeMin = 20f;
        descriptionText.color = new Color(0.27f, 0.16f, 0.08f);

        Heading(root, enemyHeader, 464f);
        PlaceGrid(root, enemyGrid, "EnemyGridBack", 506f, 206f, side, new Vector2(226f, 86f), 3);
        Heading(root, dropHeader, 714f);
        PlaceGrid(root, dropGrid, "DropGridBack", 754f, 186f, side, new Vector2(124f, 158f), 5);

        // 受けるボタンは封蝋の上
        if (challenge != null)
            UITheme.PlaceBottomStretch((RectTransform)challenge.transform, 270f, 326f, 74f);
    }

    // 見出し：真ん中に文字、左右に飾りの線
    void Heading(RectTransform root, TextMeshProUGUI text, float y)
    {
        Sprite orn = UIArt.Get("Docs/contract_heading");
        UITheme.PlaceTopStretch(text.rectTransform, 100f, y, 38f);
        text.fontSize = 32f; text.fontStyle = FontStyles.Bold;
        text.color = new Color(0.3f, 0.15f, 0.07f);
        text.alignment = TextAlignmentOptions.Center;
        if (orn == null || root.Find(text.name + "_Orn") != null) return;
        Image o = UIArt.Icon(root, orn, text.name + "_Orn");
        o.preserveAspect = false;
        UITheme.PlaceTopStretch(o.rectTransform, 100f, y + 5f, 28f);
        o.transform.SetSiblingIndex(text.transform.GetSiblingIndex());
    }

    void PlaceGrid(RectTransform root, RectTransform grid, string backName, float y, float h, float side, Vector2 cell, int columns)
    {
        UITheme.PlaceTopStretch(grid, side, y, h);
        GridLayoutGroup g = grid.GetComponent<GridLayoutGroup>();
        if (g != null) { g.cellSize = cell; g.padding = new RectOffset(14, 14, 14, 14); g.spacing = new Vector2(8f, 8f); g.childAlignment = TextAnchor.UpperCenter; g.constraintCount = columns; }
        Transform back = root.Find(backName);
        if (back == null) return;
        UITheme.PlaceTopStretch((RectTransform)back, side, y, h);
        Image bi = back.GetComponent<Image>();
        Sprite box = UIArt.Get("Docs/contract_list");
        if (bi != null && box != null) { bi.sprite = box; bi.type = Image.Type.Sliced; bi.pixelsPerUnitMultiplier = 0.35f; bi.color = Color.white; }
    }

    RectTransform NewGrid(RectTransform root, string name, float y, float height,
        int columns, Vector2 cell)
    {
        Image back = UITheme.NewPanel(root, UITheme.PanelSunken, name + "Back");
        UITheme.PlaceTopStretch(back.rectTransform, 30f, y, height);

        RectTransform grid = UITheme.NewRect(name, root);
        UITheme.PlaceTopStretch(grid, 30f, y, height);

        GridLayoutGroup layout = grid.gameObject.AddComponent<GridLayoutGroup>();
        layout.padding = new RectOffset(12, 12, 12, 12);
        layout.spacing = new Vector2(10f, 10f);
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = columns;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.cellSize = cell;

        return grid;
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

        // 図鑑の情報を最新にしてから「？」の判定をする
        EncyclopediaDatabase.Build();

        if (titleText != null) titleText.text = stage.stageName;

        if (stageImage != null)
        {
            stageImage.sprite = stage.stageImage;
            stageImage.enabled = stage.stageImage != null;
        }

        if (descriptionText != null)
            descriptionText.text = string.IsNullOrEmpty(stage.description)
                ? "このあたりの話は、まだ分かっていない。"
                : stage.description;

        foreach (GameObject obj in spawned)
            if (obj != null) { obj.SetActive(false); Destroy(obj); }
        spawned.Clear();

        List<EncyclopediaDatabase.EnemyEntry> enemies = BuildEnemyList(stage,
            out List<int> counts);

        if (enemyHeader != null)
            enemyHeader.text = $"出現する敵　{enemies.Count}種";

        for (int i = 0; i < enemies.Count; i++)
            spawned.Add(CreateEnemyCard(enemies[i], counts[i]));

        if (enemies.Count == 0)
            spawned.Add(CreateEmptyNote(enemyGrid, "情報なし"));

        int dropCount = BuildDropList(enemies);
        if (dropHeader != null)
            dropHeader.text = dropCount > 0
                ? $"手に入るもの　{dropCount}種" : "手に入るもの";

        if (dropCount == 0)
            spawned.Add(CreateEmptyNote(dropGrid, "ドロップなし"));
    }

    // ─── 出現する敵を集める（ウェーブの設定が正） ───
    List<EncyclopediaDatabase.EnemyEntry> BuildEnemyList(
        StageData stage, out List<int> counts)
    {
        List<EncyclopediaDatabase.EnemyEntry> result =
            new List<EncyclopediaDatabase.EnemyEntry>();
        counts = new List<int>();

        Dictionary<string, int> total = new Dictionary<string, int>();
        List<string> order = new List<string>();

        if (stage.waves != null)
        {
            foreach (WaveData wave in stage.waves)
            {
                if (wave == null || wave.enemyEntries == null) continue;
                foreach (EnemySpawnEntry entry in wave.enemyEntries)
                {
                    if (entry == null || entry.enemyPrefab == null) continue;

                    string id = entry.enemyPrefab.name;
                    if (!total.ContainsKey(id))
                    {
                        total[id] = 0;
                        order.Add(id);
                    }
                    total[id] += Mathf.Max(1, entry.count);
                }
            }
        }

        foreach (string id in order)
        {
            EncyclopediaDatabase.EnemyEntry entry =
                EncyclopediaDatabase.GetEnemy(id);
            if (entry == null) continue;

            result.Add(entry);
            counts.Add(total[id]);
        }

        return result;
    }

    // ─── 出現する敵から、手に入るものを集める ───
    int BuildDropList(List<EncyclopediaDatabase.EnemyEntry> enemies)
    {
        List<WeaponData> weapons = new List<WeaponData>();
        List<SkillData> skills = new List<SkillData>();

        foreach (EncyclopediaDatabase.EnemyEntry enemy in enemies)
        {
            foreach (WeaponData w in enemy.dropWeapons)
                if (w != null && !weapons.Contains(w)) weapons.Add(w);
            foreach (SkillData s in enemy.dropSkills)
                if (s != null && !skills.Contains(s)) skills.Add(s);
        }

        foreach (WeaponData w in weapons)
        {
            bool known = EncyclopediaDatabase.IsKnown(
                EncyclopediaDatabase.GetWeapon(w));
            spawned.Add(CreateDropCard(
                known ? w.weaponName : "？",
                known ? w.iconSprite : null,
                (int)w.rarity, "武器", known));
        }

        foreach (SkillData s in skills)
        {
            bool known = EncyclopediaDatabase.IsKnown(
                EncyclopediaDatabase.GetSkill(s));
            spawned.Add(CreateDropCard(
                known ? s.skillName : "？",
                known ? s.iconSprite : null,
                s.rarity, "スキル", known));
        }

        return weapons.Count + skills.Count;
    }

    // ─── 敵カード ───
    GameObject CreateEnemyCard(EncyclopediaDatabase.EnemyEntry entry, int count)
    {
        bool known = EncyclopediaDatabase.IsKnown(entry);

        Image card = UITheme.NewPanel(enemyGrid,
            known ? UITheme.PanelRaised : new Color(0.14f, 0.13f, 0.18f), "EnemyCard");
        // ★ 書類の小さな枠（2026-10-23）
        Sprite slot = UIArt.Get("Docs/contract_slot");
        if (slot != null) { card.sprite = slot; card.type = Image.Type.Sliced; card.pixelsPerUnitMultiplier = 0.3f; card.color = known ? Color.white : new Color(0.55f, 0.48f, 0.4f); }

        Image icon = UITheme.NewPanel(card.rectTransform, Color.white, "Icon");
        icon.sprite = known ? entry.icon : null;
        // ★ 物語仕様の敵は、戦闘中と同じ紫の濃淡で正体の色を隠す（崩壊後は図鑑Lvで色が戻る）
        StoryIcon.Apply(icon, StoryText.GetMonsterTone(entry.profile, EncyclopediaDatabase.GetKills(entry)));
        icon.type = Image.Type.Simple;
        icon.preserveAspect = true;
        icon.enabled = known && entry.icon != null;
        RectTransform iconRect = icon.rectTransform;
        iconRect.anchorMin = iconRect.anchorMax = new Vector2(0f, 0.5f);
        iconRect.pivot = new Vector2(0f, 0.5f);
        iconRect.anchoredPosition = new Vector2(8f, 0f);
        iconRect.sizeDelta = new Vector2(66f, 66f);

        if (!known || entry.icon == null)
        {
            TextMeshProUGUI mark = UITheme.NewText(card.rectTransform, "？", 40f,
                UITheme.Line, TextAlignmentOptions.Center, "Mark");
            RectTransform markRect = mark.rectTransform;
            markRect.anchorMin = markRect.anchorMax = new Vector2(0f, 0.5f);
            markRect.pivot = new Vector2(0f, 0.5f);
            markRect.anchoredPosition = new Vector2(8f, 0f);
            markRect.sizeDelta = new Vector2(66f, 66f);
        }

        TextMeshProUGUI name = UITheme.NewText(card.rectTransform,
            known ? entry.displayName : "？", 26f,
            known ? UITheme.Text : UITheme.SubText,
            TextAlignmentOptions.Left, "Name");
        name.textWrappingMode = TextWrappingModes.NoWrap;
        name.overflowMode = TextOverflowModes.Ellipsis;
        name.enableAutoSizing = true; name.fontSizeMin = 17f; name.fontSizeMax = 26f;
        RectTransform nameRect = name.rectTransform;
        nameRect.anchorMin = new Vector2(0f, 0.46f);
        nameRect.anchorMax = new Vector2(1f, 1f);
        nameRect.offsetMin = new Vector2(80f, 0f);
        nameRect.offsetMax = new Vector2(-8f, -10f);

        TextMeshProUGUI countText = UITheme.NewText(card.rectTransform,
            $"×{count}", 26f, new Color(0.55f, 0.3f, 0.05f), TextAlignmentOptions.Left, "Count");
        RectTransform countRect = countText.rectTransform;
        countRect.anchorMin = new Vector2(0f, 0f);
        countRect.anchorMax = new Vector2(1f, 0.46f);
        countRect.offsetMin = new Vector2(82f, 8f);
        countRect.offsetMax = new Vector2(-8f, 0f);

        // ボスは分かるようにする
        if (entry.isBoss)
        {
            Image pill = UITheme.NewPill(card.rectTransform, "ボス",
                new Color(0.8f, 0.2f, 0.25f), Color.white, 17f);
            RectTransform pillRect = pill.rectTransform;
            pillRect.anchorMin = pillRect.anchorMax = new Vector2(1f, 1f);
            pillRect.pivot = new Vector2(1f, 1f);
            pillRect.anchoredPosition = new Vector2(-6f, -6f);
            pillRect.sizeDelta = new Vector2(58f, 26f);
        }

        return card.gameObject;
    }

    // ─── ドロップ品カード ───
    GameObject CreateDropCard(string name, Sprite icon, int rarity,
        string typeLabel, bool known)
    {
        Color accent = known
            ? ItemCardView.RarityColor(rarity) : UITheme.Line;

        Image card = UITheme.NewPanel(dropGrid,
            known ? UITheme.PanelRaised : new Color(0.14f, 0.13f, 0.18f), "DropCard");
        Sprite slot = UIArt.Get("Docs/contract_slot");
        if (slot != null) { card.sprite = slot; card.type = Image.Type.Sliced; card.pixelsPerUnitMultiplier = 0.3f; card.color = known ? Color.white : new Color(0.55f, 0.48f, 0.4f); }

        Image strip = UITheme.NewPanel(card.rectTransform, accent, "Strip");
        UITheme.PlaceTopStretch(strip.rectTransform, 0f, 0f, 8f);

        Image iconImage = UITheme.NewPanel(card.rectTransform, Color.white, "Icon");
        iconImage.sprite = icon;
        iconImage.type = Image.Type.Simple;
        iconImage.preserveAspect = true;
        iconImage.enabled = icon != null;
        RectTransform iconRect = iconImage.rectTransform;
        iconRect.anchorMin = new Vector2(0.14f, 0.36f);
        iconRect.anchorMax = new Vector2(0.86f, 0.88f);
        iconRect.offsetMin = iconRect.offsetMax = Vector2.zero;

        if (icon == null)
        {
            TextMeshProUGUI mark = UITheme.NewText(card.rectTransform, "？", 44f,
                UITheme.Line, TextAlignmentOptions.Center, "Mark");
            RectTransform markRect = mark.rectTransform;
            markRect.anchorMin = new Vector2(0f, 0.36f);
            markRect.anchorMax = new Vector2(1f, 0.88f);
            markRect.offsetMin = markRect.offsetMax = Vector2.zero;
        }

        TextMeshProUGUI nameText = UITheme.NewText(card.rectTransform, name, 22f,
            known ? UITheme.Text : UITheme.SubText,
            TextAlignmentOptions.Center, "Name");
        nameText.textWrappingMode = TextWrappingModes.NoWrap;
        nameText.overflowMode = TextOverflowModes.Ellipsis;
        RectTransform nameRect = nameText.rectTransform;
        nameRect.anchorMin = new Vector2(0f, 0.16f);
        nameRect.anchorMax = new Vector2(1f, 0.36f);
        nameRect.offsetMin = new Vector2(4f, 0f);
        nameRect.offsetMax = new Vector2(-4f, 0f);

        Image typePill = UITheme.NewPill(card.rectTransform, typeLabel,
            known ? accent : UITheme.Line,
            known ? UITheme.DarkText : UITheme.Text, 16f);
        RectTransform typeRect = typePill.rectTransform;
        typeRect.anchorMin = new Vector2(0.18f, 0.03f);
        typeRect.anchorMax = new Vector2(0.82f, 0.15f);
        typeRect.offsetMin = typeRect.offsetMax = Vector2.zero;

        return card.gameObject;
    }

    GameObject CreateEmptyNote(RectTransform grid, string message)
    {
        TextMeshProUGUI note = UITheme.NewText(grid, message, 21f,
            UITheme.SubText, TextAlignmentOptions.Center, "Note");
        return note.gameObject;
    }
}
