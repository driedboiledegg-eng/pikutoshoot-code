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
//   ・ゴールド・かけら・コインをたくさん手に入れる
//   消す時は、このファイルと SettingsPanel の「デバッグ」ボタン（DebugPanel.Enabled の所）を消す
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class DebugPanel : MonoBehaviour
{
    // ★ 2026-10-29：スマホの普通のビルドでも出す（前は エディタと Development Build だけで、スマホに出なかった）。
    //   【リリースの時】ここを false にする（またはこのファイルと SettingsPanel のボタンを消す）
    public const bool Enabled = true;

    const int SortingOrder = 310;   // 設定画面（300）より手前
    const float PanelWidth = 880f;
    const float PanelHeight = 1500f;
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
        canvas.sortingOrder = SortingOrder;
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
        y += 110f;
        Note(pr, "押すたびに1つずつ増える（2回押すと2つずつ）", y);
        y += 90f;

        Heading(pr, "お金", y);
        y += 70f;
        Button money = NewButton(pr, $"ゴールド +{GoldAmount:N0}　かけら +{ShardAmount:N0}　コイン +{CoinAmount:N0}",
            UITheme.PanelRaised, 26f, AddMoney);
        UITheme.PlaceTopStretch((RectTransform)money.transform, 48f, y, 96f);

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
        foreach (QuickEquipUI ui in Resources.FindObjectsOfTypeAll<QuickEquipUI>()) ui.RefreshList();
        Say($"武器 {w}・スキル {s}・アクセサリ {a} を1つずつ手に入れた", true);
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
