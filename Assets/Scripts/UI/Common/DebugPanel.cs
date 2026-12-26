using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ デバッグ（確認用）の画面（2026-10-29）。【リリースの時に消す】
//   設定画面の「デバッグ」から開く。今はどのビルドでもボタンが出る（Enabled。リリースの時に false にする）
//   ・章をクリアした状態にする（0章〜。選んだ章までのステージをすべてクリア・解放にして、ホームを開き直す）
//   ・すべての武器・スキル・アクセサリを1つずつ手に入れる（押すたびに1つずつ増える）
//   ・1章の武器・スキルだけを1つずつ手に入れる（2026-11-18）
//   ・ゴールド・かけら・コインをたくさん手に入れる
//   消す時は、このファイルと SettingsPanel の「デバッグ」ボタン（DebugPanel.Enabled の所）を消す
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class DebugPanel : MonoBehaviour
{
    // ★ 2026-10-29：スマホの普通のビルドでも出す（前は エディタと Development Build だけで、スマホに出なかった）。
    //   【リリースの時】ここを false にする（またはこのファイルと SettingsPanel のボタンを消す）
#if PIKUTO_RELEASE
    public const bool Enabled = false;   // ★ 2026-11-05 配布用のビルド（Tools → WebGL をビルド が PIKUTO_RELEASE を付ける）では出さない
#else
    public const bool Enabled = true;
#endif

    const int SortingOrder = 310;   // 設定画面（300）より手前
    const float PanelWidth = 880f;
    const float PanelHeight = 2230f;   // ★ 2026-12-25 1 枚に描いた背景の分（前は 2060）   // ★ 2026-12-24 弓長・弓兵の見た目の分（前は 1890。低い画面では縮めて収める）   // ★ 2026-12-21 背景の見え方の切り替えの分（前は 1710）   // ★ 2026-11-01 刻印のカケラのボタンを足した分。2026-11-18 1 章コンプリートのボタンの分
    const string HomeScene = "Home";

    // たくさん：困らない量
    const int GoldAmount = 1000000;
    const int ShardAmount = 100000;
    const int CoinAmount = 10000;

    static DebugPanel instance;
    TextMeshProUGUI status;

    public static void Open()
    {
        if (!Enabled || instance != null) return;
        GameObject obj = new GameObject("DebugPanel");
        instance = obj.AddComponent<DebugPanel>();
        instance.Build();
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    void Build()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortingOrder + SettingsPanel.OrderBoost;   // ★ 2026-11-18 0章の案内の間は設定と一緒に上げる
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1000f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        gameObject.AddComponent<GraphicRaycaster>();

        Image dim = UITheme.NewPanel(transform, new Color(0f, 0f, 0f, 0.6f), "Dim", true);
        dim.sprite = null;
        UITheme.Stretch(dim.rectTransform);

        Image panel = UITheme.NewPanel(transform, UITheme.Panel, "Panel", true);
        RectTransform pr = panel.rectTransform;
        pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0.5f);
        pr.sizeDelta = new Vector2(PanelWidth, PanelHeight);
        float room = ((RectTransform)transform).rect.height - 20f;
        if (room > 100f && room < PanelHeight) pr.localScale = Vector3.one * (room / PanelHeight);

        TextMeshProUGUI title = UITheme.NewText(pr, "デバッグ（確認用）", 44f, UITheme.Text, TextAlignmentOptions.Left, "Title");
        title.fontStyle = FontStyles.Bold;
        UITheme.PlaceTopLeft(title.rectTransform, 48f, 40f, 600f, 70f);
        Button close = NewButton(pr, "閉じる", UITheme.PanelRaised, 30f, () => Destroy(gameObject));
        UITheme.PlaceTopRight((RectTransform)close.transform, 36f, 36f, 180f, 80f);

        float y = 150f;
        Heading(pr, "章をクリアした状態にする", y);
        y += 70f;
        List<(int number, string label)> chapters = ChapterChoices();
        const int perRow = 4;
        const float bw = 180f, gap = 16f;
        for (int i = 0; i < chapters.Count; i++)
        {
            int chapter = chapters[i].number;
            Button b = NewButton(pr, chapters[i].label, UITheme.PanelRaised, 28f, () => ClearChapter(chapter));
            UITheme.PlaceTopLeft((RectTransform)b.transform, 48f + (i % perRow) * (bw + gap), y + (i / perRow) * 96f, bw, 80f);
        }
        y += ((chapters.Count + perRow - 1) / perRow) * 96f + 20f;
        Note(pr, "選んだ章までのステージをすべてクリア・解放にして、ホームを開き直す", y);
        y += 90f;

        Heading(pr, "持ち物", y);
        y += 70f;
        Button all = NewButton(pr, "すべての武器・スキル・アクセサリを1つずつ", UITheme.PanelRaised, 28f, AddAllItems);
        UITheme.PlaceTopStretch((RectTransform)all.transform, 48f, y, 96f);
        y += 106f;
        // ★ 2026-11-18 1 章の武器・スキルだけを 1 つずつ（1 章を全部そろえた状態の確認用）
        Button ch1 = NewButton(pr, "1章の武器・スキルを1つずつ（コンプリート）", UITheme.PanelRaised, 28f, AddChapter1Items);
        UITheme.PlaceTopStretch((RectTransform)ch1.transform, 48f, y, 96f);
        y += 110f;
        Note(pr, "押すたびに1つずつ増える（2回押すと2つずつ）", y);
        y += 90f;

        Heading(pr, "お金", y);
        y += 70f;
        Button money = NewButton(pr, $"ゴールド +{GoldAmount:N0}　かけら +{ShardAmount:N0}　コイン +{CoinAmount:N0}",
            UITheme.PanelRaised, 26f, AddMoney);
        UITheme.PlaceTopStretch((RectTransform)money.transform, 48f, y, 96f);
        y += 106f;
        // ★ 2026-11-01 刻印のカケラ（付け替えの確認用）
        Button frag = NewButton(pr, "刻印のカケラ +100（全部の刻印を選べるように）", UITheme.PanelRaised, 26f, () =>
        {
            foreach (UniqueEffectType t in System.Enum.GetValues(typeof(UniqueEffectType))) Engravings.Learn(t);
            Engravings.AddShards(100);
            if (SaveManager.Instance != null) SaveManager.Instance.Save();
            Say("刻印のカケラ +100。全部の刻印を選べるようにした", true);
        });
        UITheme.PlaceTopStretch((RectTransform)frag.transform, 48f, y, 80f);
        y += 90f;
        // ★ 2026-11-13 スキルの紋のカケラ
        Button sfrag = NewButton(pr, "紋のカケラ +100（全部の紋を選べるように）", UITheme.PanelRaised, 26f, () =>
        {
            foreach (SkillEngraveType t in SkillEngravings.All) SkillEngravings.Learn(t);
            SkillEngravings.AddShards(100);
            if (SaveManager.Instance != null) SaveManager.Instance.Save();
            Say("紋のカケラ +100。全部の紋を選べるようにした", true);
        });
        UITheme.PlaceTopStretch((RectTransform)sfrag.transform, 48f, y, 80f);
        y += 110f;

        // ★ 2026-10-29 ステージごとの記録（挑戦・負け・クリア・時間・残りHP。StageStats）
        Heading(pr, "ステージの記録", y);
        y += 70f;
        Button show = NewButton(pr, "見る", UITheme.PanelRaised, 28f, ShowStats);
        UITheme.PlaceTopLeft((RectTransform)show.transform, 48f, y, 380f, 90f);
        Button wipe = NewButton(pr, "消す", UITheme.PanelRaised, 28f, () => { StageStats.Clear(); Say("ステージの記録を消した", true); });
        UITheme.PlaceTopLeft((RectTransform)wipe.transform, 452f, y, 380f, 90f);
        y += 110f;

        // ★ 2026-12-21 背景の見え方（docs/BACKGROUND_READABILITY_PLAN.md §6。実機で比べる。次の戦闘から効く）
        Heading(pr, "背景の見え方（次の戦闘から）", y);
        y += 70f;
        (int v, string label)[] looks = { (0, "今"), (4, "b"), (5, "b2"), (2, "A2") };
        for (int i = 0; i < looks.Length; i++)
        {
            int v = looks[i].v; string label = looks[i].label;
            Button b = NewButton(pr, label, BackgroundCalm.Preview == v ? UITheme.Good : UITheme.PanelRaised, 28f, () =>
            {
                BackgroundCalm.Preview = v;
                Say("背景の見え方：" + label + "（次の戦闘から）", true);
            });
            UITheme.PlaceTopLeft((RectTransform)b.transform, 48f + i * 196f, y, 180f, 80f);
        }
        y += 100f;

        // ★ 2026-12-24 コードで描く弓長・弓兵の試し（docs/WORLD_DECISIONS.md。次の戦闘から効く）
        Heading(pr, "コードの敵の大きさ（次の戦闘から）", y);
        y += 70f;
        string[] figures = { "前の絵", "小", "中", "大" };
        for (int i = 0; i < figures.Length; i++)
        {
            int v = i; string label = figures[i];
            Button b = NewButton(pr, label, CodeFigureView.Preview == v ? UITheme.Good : UITheme.PanelRaised, 28f, () =>
            {
                CodeFigureView.Preview = v;
                Say("コードの敵の大きさ：" + label + "（次の戦闘から）", true);
            });
            UITheme.PlaceTopLeft((RectTransform)b.transform, 48f + i * 160f, y, 148f, 80f);
        }
        // 戦闘の左上に、描くのにかかった時間を出す（ふだんは出さない）
        Button cost = NewButton(pr, "重さ", CodeFigureView.ShowCost ? UITheme.Good : UITheme.PanelRaised, 28f, () =>
        {
            CodeFigureView.ShowCost = !CodeFigureView.ShowCost;
            Say("コードの敵の重さの表示：" + (CodeFigureView.ShowCost ? "出す" : "出さない"), true);
        });
        UITheme.PlaceTopLeft((RectTransform)cost.transform, 48f + 4 * 160f, y, 148f, 80f);

        y += 100f;

        // ★ 2026-12-25 2 章 4 面の新しい背景（StageScenery。次の戦闘から効く）
        Heading(pr, "1 枚に描いた背景（次の戦闘から）", y);
        y += 70f;
        string[] sceneries = { "新", "前" };
        for (int i = 0; i < sceneries.Length; i++)
        {
            int v = i; string label = sceneries[i];
            Button b = NewButton(pr, label, StageScenery.Preview == v ? UITheme.Good : UITheme.PanelRaised, 28f, () =>
            {
                StageScenery.Preview = v;
                Say("1 枚に描いた背景：" + label + "（次の戦闘から）", true);
            });
            UITheme.PlaceTopLeft((RectTransform)b.transform, 48f + i * 196f, y, 180f, 80f);
        }

        status = UITheme.NewText(pr, "", 28f, UITheme.Good, TextAlignmentOptions.Center, "Status");
        status.textWrappingMode = TextWrappingModes.Normal;
        UITheme.PlaceBottomStretch(status.rectTransform, 48f, 50f, 120f);
    }

    // ━━━ 章のクリア ━━━
    static List<(int, string)> ChapterChoices()
    {
        List<(int, string)> list = new List<(int, string)>();
        if (Chapter0.Continent != null) list.Add((0, "0章"));
        foreach (ContinentData c in Continents())
            if (c != null && c.stages.Count > 0) list.Add((c.continentNumber, c.continentNumber + "章"));
        return list;
    }

    static List<ContinentData> Continents()
    {
        List<ContinentData> list = new List<ContinentData>(Resources.LoadAll<ContinentData>("StageData"));
        list.Sort((a, b) => a.continentNumber.CompareTo(b.continentNumber));
        return list;
    }

    void ClearChapter(int chapter)
    {
        // 0章（チュートリアル）はどの章を選んでも終えた扱い
        if (Chapter0.Continent != null) MarkAll(Chapter0.Continent);
        StoryProgress.MarkTutorialDone();
        foreach (ContinentData c in Continents())
            if (c != null && c.continentNumber >= 1 && c.continentNumber <= chapter) MarkAll(c);

        FeatureUnlock.MarkOpenAnnounced();   // ★ 2026-10-29 開いた機能の案内をまとめて出さない
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
        Time.timeScale = 1f;
        SceneManager.LoadScene(HomeScene);   // 地図・ステージの並びを作り直す
    }

    static void MarkAll(ContinentData c)
    {
        foreach (StageData s in c.stages)
        {
            if (s == null) continue;
            StageProgress.MarkUnlocked(s);
            StageProgress.MarkCleared(s);
        }
    }

    // ━━━ 持ち物 ━━━
    void AddAllItems()
    {
        InventoryManager inv = InventoryManager.Instance;
        if (inv == null) { Say("持ち物の係がいません（ホームで開いてください）", false); return; }
        int w = 0, s = 0, a = 0;
        HashSet<Object> seen = new HashSet<Object>();
        foreach (WeaponData d in Resources.LoadAll<WeaponData>(""))
            if (d != null && seen.Add(d) && EncyclopediaDatabase.ShowInCodex(d)) { inv.AddWeapon(d, 1); w++; }
        foreach (SkillData d in Resources.LoadAll<SkillData>(""))
            if (d != null && seen.Add(d) && !RetiredContent.IsRetired(d)) { inv.AddSkill(d); s++; }
        foreach (AccessoryData d in Resources.LoadAll<AccessoryData>(""))
            if (d != null && seen.Add(d)) { inv.AddAccessory(d); a++; }
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
        QuickEquipUI.RefreshAll();
        Say($"武器 {w}・スキル {s}・アクセサリ {a} を1つずつ手に入れた", true);
    }

    // ★ 2026-11-18 1 章の武器（図鑑に載る物）とスキル（やめた物を除く）を 1 つずつ
    void AddChapter1Items()
    {
        InventoryManager inv = InventoryManager.Instance;
        if (inv == null) { Say("持ち物の係がいません（ホームで開いてください）", false); return; }
        int w = 0, s = 0;
        HashSet<Object> seen = new HashSet<Object>();
        foreach (WeaponData d in Resources.LoadAll<WeaponData>("WeaponData/Chapter1"))
            if (d != null && seen.Add(d) && EncyclopediaDatabase.ShowInCodex(d)) { inv.AddWeapon(d, 1); w++; }
        foreach (SkillData d in Resources.LoadAll<SkillData>("SkillData/Chapter1"))
            if (d != null && seen.Add(d) && !RetiredContent.IsRetired(d)) { inv.AddSkill(d); s++; }
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
        QuickEquipUI.RefreshAll();
        Say($"1章の武器 {w}・スキル {s} を1つずつ手に入れた", true);
    }

    // ━━━ お金 ━━━
    void AddMoney()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) { Say("GameManager がいません", false); return; }
        gm.gold += GoldAmount;
        gm.skillPoints += ShardAmount;
        gm.deathCoins += CoinAmount;
        gm.onCurrencyChanged?.Invoke();
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
        Say($"ゴールド +{GoldAmount:N0}　かけら +{ShardAmount:N0}　コイン +{CoinAmount:N0}", true);
    }

    // ━━━ ステージの記録の一覧 ━━━
    void ShowStats()
    {
        Image back = UITheme.NewPanel(transform, UITheme.Panel, "StatsView", true);
        RectTransform br = back.rectTransform;
        br.anchorMin = br.anchorMax = new Vector2(0.5f, 0.5f);
        br.sizeDelta = new Vector2(PanelWidth - 40f, PanelHeight - 40f);
        Button close = NewButton(br, "閉じる", UITheme.PanelRaised, 30f, () => Destroy(back.gameObject));
        UITheme.PlaceTopRight((RectTransform)close.transform, 24f, 24f, 180f, 80f);

        RectTransform view = UITheme.NewRect("Scroll", br);
        UITheme.Stretch(view, 24f, 24f, 24f, 120f);
        view.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0f);
        view.gameObject.AddComponent<RectMask2D>();
        TextMeshProUGUI text = UITheme.NewText(view, StageStats.Report() + "\n\n── 案内の秒数（この起動の間。10 秒以上は ★迷った）──\n" + HomeTutorial.StepReport(), 24f, UITheme.Text, TextAlignmentOptions.TopLeft, "Text");
        text.textWrappingMode = TextWrappingModes.Normal;
        RectTransform tr = text.rectTransform;
        tr.anchorMin = new Vector2(0f, 1f); tr.anchorMax = new Vector2(1f, 1f); tr.pivot = new Vector2(0.5f, 1f);
        tr.anchoredPosition = Vector2.zero; tr.sizeDelta = Vector2.zero;
        ContentSizeFitter fit = text.gameObject.AddComponent<ContentSizeFitter>();
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        ScrollRect sr = view.gameObject.AddComponent<ScrollRect>();
        sr.viewport = view; sr.content = tr; sr.horizontal = false;
    }

    // ━━━ 部品 ━━━
    void Say(string text, bool good)
    {
        if (status == null) return;
        status.text = text;
        status.color = good ? UITheme.Good : UITheme.Danger;
    }

    static void Heading(RectTransform parent, string text, float y)
    {
        TextMeshProUGUI t = UITheme.NewText(parent, text, 34f, UITheme.Text, TextAlignmentOptions.Left, text);
        t.fontStyle = FontStyles.Bold;
        UITheme.PlaceTopLeft(t.rectTransform, 48f, y, PanelWidth - 96f, 60f);
    }

    static void Note(RectTransform parent, string text, float y)
    {
        TextMeshProUGUI t = UITheme.NewText(parent, text, 24f, UITheme.SubText, TextAlignmentOptions.Left, "Note");
        t.textWrappingMode = TextWrappingModes.Normal;
        UITheme.PlaceTopLeft(t.rectTransform, 48f, y, PanelWidth - 96f, 70f);
    }

    static Button NewButton(Transform parent, string label, Color color, float fontSize, UnityAction onClick)
    {
        Image bg = UITheme.NewPanel(parent, color, label + "Button", true);
        Button button = bg.gameObject.AddComponent<Button>();
        UITheme.NewText(bg.rectTransform, label, fontSize, UITheme.Text, TextAlignmentOptions.Center, "Label");
        UITheme.StyleButton(button, color, UITheme.Text, fontSize);
        button.onClick.AddListener(onClick);
        return button;
    }
}
