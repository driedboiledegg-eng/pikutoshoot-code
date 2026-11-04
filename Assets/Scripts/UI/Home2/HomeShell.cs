using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 新しいホームUIの骨組み（2026-11-04。画像を使わず、全部コードで組む）
//
//   画面の上：所持（ゴールド・かけら・死神コイン）と設定
//   画面の下：5つのタブ（売買・実績・討伐・強化・図鑑）
//   真ん中：今のタブの画面。「装備の変更」「討伐依頼（ステージ選択）」は押して開く画面として上に重ねる
//   いちばん上：シート（詳細・ステージ詳細・死神ショップ・確認）を出す層
//
//   シーンの古い部品（TopBar・BottomNav・MainContent）は隠す。HomeSceneManager のタブの切り替えはここに来る
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class HomeShell : MonoBehaviour
{
    public static HomeShell Instance { get; private set; }

    const float TopH = 100f, NavH = 140f;

    HomeSceneManager owner;
    Canvas canvas;
    RectTransform root, topBar, nav, content, modal;
    TextMeshProUGUI goldText, shardText, coinText;
    readonly Dictionary<HomeTab, HomeScreen> tabs = new Dictionary<HomeTab, HomeScreen>();
    readonly Dictionary<HomeTab, Button> navButtons = new Dictionary<HomeTab, Button>();
    HomeScreen current, pushed;
    float refreshTimer;
    Rect lastSafe; Vector2 lastScreen; float lastScale;

    public Transform ModalLayer => modal;
    public RectTransform Content => content;
    public HomeTab CurrentTab { get; private set; } = HomeTab.Expedition;

    public HuntView Hunt { get; private set; }
    public EquipView Equip { get; private set; }
    public ForgeView Forge { get; private set; }
    public MarketView Market { get; private set; }
    public CodexView Codex { get; private set; }
    public RecordsView Records { get; private set; }
    public StagePicker Stages { get; private set; }
    public HomeScreen Pushed => pushed;

    public static HomeShell Attach(HomeSceneManager owner)
    {
        if (owner == null) return null;
        HomeShell s = owner.GetComponent<HomeShell>();
        if (s == null) s = owner.gameObject.AddComponent<HomeShell>();
        Instance = s;
        s.owner = owner;
        s.Build();
        return s;
    }

    void Awake() { if (Instance == null) Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; }

    Canvas FindCanvas()
    {
        GameObject[] panels = { owner.expeditionPanel, owner.strengthenPanel, owner.shopPanel, owner.encyclopediaPanel, owner.achievementPanel };
        foreach (GameObject p in panels)
            if (p != null) { Canvas c = p.GetComponentInParent<Canvas>(true); if (c != null) return c.rootCanvas; }
        foreach (Canvas c in FindObjectsOfType<Canvas>(true))
            if (c.transform.Find("MainContent") != null) return c.rootCanvas;
        return null;
    }

    void Build()
    {
        if (root != null) return;
        canvas = FindCanvas();
        if (canvas == null) { Debug.LogWarning("HomeShell: Canvas が見つかりません"); return; }

        // 古い部品を隠す（名前も変えて、名前で探す物（下のタブ）が新しい方を見つけるように）
        foreach (string n in new[] { "TopBar", "BottomNav", "MainContent", "TitleText", "StartButton" })
        {
            Transform t = canvas.transform.Find(n);
            if (t == null) continue;
            t.gameObject.SetActive(false);
            t.name = n + "_old";
        }

        root = HomeKit.Rect(canvas.transform, "Home2");
        HomeKit.Fill(root);
        Image back = HomeKit.Flat(root, HomeKit.Bg, "Background", true);
        HomeKit.Fill(back.rectTransform);

        BuildTopBar();
        content = HomeKit.Rect(root, "Content");
        BuildNav();
        // シートの層は下のタブより手前（Canvas の直下・いちばん後ろ）
        modal = HomeKit.Rect(canvas.transform, "HomeModal");
        HomeKit.Fill(modal);
        modal.SetAsLastSibling();
        ApplySafeArea(true);

        // タブの画面
        Hunt = AddScreen<HuntView>("Hunt");
        Market = AddScreen<MarketView>("Market");
        Forge = AddScreen<ForgeView>("Forge");
        Codex = AddScreen<CodexView>("Codex");
        Records = AddScreen<RecordsView>("Records");
        tabs[HomeTab.Expedition] = Hunt;
        tabs[HomeTab.Shop] = Market;
        tabs[HomeTab.Strengthen] = Forge;
        tabs[HomeTab.Encyclopedia] = Codex;
        tabs[HomeTab.Achievement] = Records;
        // 押して開く画面
        Equip = AddScreen<EquipView>("Equip");
        Stages = AddScreen<StagePicker>("Stages");

        RefreshCurrency();
    }

    T AddScreen<T>(string name) where T : HomeScreen
    {
        RectTransform rt = HomeKit.Rect(content, name);
        HomeKit.Fill(rt);
        Image paper = HomeKit.Flat(rt, HomeKit.Paper, "Paper", true);
        HomeKit.Fill(paper.rectTransform);
        T s = rt.gameObject.AddComponent<T>();
        rt.gameObject.SetActive(false);
        return s;
    }

    // ─── 上の帯：所持と設定 ───
    void BuildTopBar()
    {
        topBar = HomeKit.Rect(root, "TopBar");
        Image bg = HomeKit.Flat(topBar, HomeKit.Dark, "Bg", true);
        HomeKit.Fill(bg.rectTransform);
        RectTransform row = HomeKit.HRow(topBar, 64f, 10f, TextAnchor.MiddleLeft, 0, 0, "Currencies");
        HomeKit.Fill(row, HomeKit.Side, 18f, 200f, 18f);
        goldText = Currency(row, "ゴールド", HomeKit.Gold);
        shardText = Currency(row, "かけら", UITheme.Shard);
        coinText = Currency(row, "死神コイン", UITheme.DeathCoin);

        Button settings = HomeKit.Button(topBar, "設定", HomeKit.Btn.Normal, SettingsPanel.Open, 26f, "SettingsButton");
        HomeKit.TR((RectTransform)settings.transform, HomeKit.Side, 18f, 150f, 64f);
    }

    TextMeshProUGUI Currency(Transform row, string label, Color dot)
    {
        Image box = HomeKit.Box(row, new Color(0f, 0f, 0f, 0.25f), "Currency_" + label);
        HomeKit.Size(box, -1f, 64f, 1f);
        Image d = HomeKit.Box(box.transform, dot, "Dot");
        d.sprite = GeneratedSprites.Circle; d.type = Image.Type.Simple;
        HomeKit.TL(d.rectTransform, 10f, 18f, 28f, 28f);
        TextMeshProUGUI l = HomeKit.Text(box.transform, label, 16f, new Color(1f, 0.95f, 0.85f, 0.7f), TextAlignmentOptions.TopLeft, "Label");
        HomeKit.Fill(l.rectTransform, 46f, 4f, 6f, 30f);
        TextMeshProUGUI v = HomeKit.Text(box.transform, "0", 26f, HomeKit.Light, TextAlignmentOptions.BottomLeft, "Value", true);
        HomeKit.Fill(v.rectTransform, 46f, 24f, 6f, 4f);
        return v;
    }

    // ─── 下の帯：5つのタブ ───
    static readonly (HomeTab tab, string name, string label)[] NavItems =
    {
        (HomeTab.Shop, "ShopButton", "売買"), (HomeTab.Achievement, "AchievementButton", "実績"),
        (HomeTab.Expedition, "ExpeditionButton", "討伐"), (HomeTab.Strengthen, "StrengthenButton", "強化"),
        (HomeTab.Encyclopedia, "EncyclopediaButton", "図鑑"),
    };

    void BuildNav()
    {
        nav = HomeKit.Rect(canvas.transform, "BottomNav");   // 名前で探す物（案内）のため、Canvas の直下に
        Image bg = HomeKit.Flat(nav, HomeKit.Dark, "Bg", true);
        HomeKit.Fill(bg.rectTransform);
        RectTransform row = HomeKit.HRow(nav, NavH - 24f, 8f, TextAnchor.MiddleCenter, 0, 0, "Row");
        HomeKit.Fill(row, 12f, 12f, 12f, 12f);
        foreach (var it in NavItems)
        {
            HomeTab tab = it.tab;
            Button b = HomeKit.Button(row, it.label, HomeKit.Btn.Normal, () => { if (owner != null) owner.SwitchTab(tab); }, 28f, it.name);
            HomeKit.Size(b, -1f, NavH - 24f, 1f);
            navButtons[tab] = b;
        }
        nav.SetAsLastSibling();
    }

    // ─── 切り欠き・ホームバーを避ける ───
    void ApplySafeArea(bool force = false)
    {
        float scale = canvas != null ? canvas.scaleFactor : 1f;
        if (!force && Screen.safeArea == lastSafe && lastScreen.x == Screen.width && lastScreen.y == Screen.height && Mathf.Approximately(scale, lastScale)) return;
        lastSafe = Screen.safeArea; lastScreen = new Vector2(Screen.width, Screen.height); lastScale = scale;
        if (scale <= 0f) scale = 1f;
        float top = Mathf.Max(0f, Screen.height - Screen.safeArea.yMax) / scale;
        float bottom = Mathf.Max(0f, Screen.safeArea.yMin) / scale * 0.5f;
        HomeKit.Top(topBar, top, TopH);
        HomeKit.Bottom(nav, bottom, NavH);
        HomeKit.Fill(content, 0f, top + TopH, 0f, bottom + NavH);
        if (modal != null) HomeKit.Fill(modal, 0f, top, 0f, bottom);
    }

    void Update()
    {
        ApplySafeArea();
        refreshTimer -= Time.unscaledDeltaTime;
        if (refreshTimer > 0f) return;
        refreshTimer = 0.3f;
        RefreshCurrency();
    }

    public void RefreshCurrency()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || goldText == null) return;
        goldText.text = gm.gold.ToString("N0");
        shardText.text = gm.skillPoints.ToString("N0");
        coinText.text = gm.deathCoins.ToString("N0");
    }

    // ━━━ タブ ━━━
    public void SwitchTab(HomeTab tab)
    {
        CurrentTab = tab;
        CloseAll();
        if (current != null) current.Hide();
        current = tabs.TryGetValue(tab, out HomeScreen s) ? s : null;
        if (current != null) current.Show();
        foreach (var kv in navButtons)
        {
            bool sel = kv.Key == tab;
            Image img = kv.Value.GetComponent<Image>();
            if (img != null) img.color = sel ? HomeKit.Gold : HomeKit.Paper2;
            HomeKit.SetLabelColor(kv.Value, sel ? UITheme.DarkText : HomeKit.Ink);
        }
    }

    public void RefreshLocks()
    {
        foreach (var kv in navButtons)
        {
            CanvasGroup g = kv.Value.GetComponent<CanvasGroup>();
            if (g == null) g = kv.Value.gameObject.AddComponent<CanvasGroup>();
            g.alpha = HomeSceneManager.IsTabOpen(kv.Key) ? 1f : 0.4f;
        }
    }

    // ━━━ 押して開く画面（タブの上に重ねる。× で戻る）━━━
    public void Push(HomeScreen screen)
    {
        if (screen == null) return;
        if (pushed != null && pushed != screen) pushed.Hide();
        pushed = screen;
        screen.Root.SetAsLastSibling();
        screen.Show();
    }

    public void Pop()
    {
        if (pushed == null) return;
        pushed.Hide();
        pushed = null;
        if (current != null) current.Show();   // 戻った時に数を描き直す
    }

    public bool IsPushed(HomeScreen s) => pushed != null && pushed == s && s.gameObject.activeInHierarchy;

    // 開いている物（押して開く画面・シート）を全部閉じる
    public void CloseAll()
    {
        if (pushed != null) { pushed.Hide(); pushed = null; }
        if (modal != null) HomeKit.Clear(modal);
        EngravePicker.Close();
    }

    public void OpenEquip(int tab = 0)
    {
        if (Equip == null) return;
        Equip.StartTab = tab;
        Push(Equip);
    }

    public void OpenStages() { if (Stages != null) Push(Stages); }

    public void OpenStageSelectAt(StageData stage)
    {
        if (owner != null) owner.SwitchTab(HomeTab.Expedition);
        OpenStages();
        if (Stages != null) Stages.Focus(stage);
    }

    // 強化タブを開いて、その物を作業台に乗せる
    public void OpenForgeWith(object item)
    {
        if (owner != null) owner.SwitchTab(HomeTab.Strengthen);
        if (Forge != null && CurrentTab == HomeTab.Strengthen) Forge.SetTarget(item);
    }
}
