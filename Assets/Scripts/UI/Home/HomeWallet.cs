using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ホームの上の段（2026-12-26）：枠なしの財布と、木の丸い歯車。ホームがそのまま見えている間だけ、
//   ほかの画面の上の帯（紺の窓 3 つ＋「設定」）と入れ替わる。帯の中に置くので、切り欠きは SafeAreaFitter が避ける
//   かけら＝限界突破が開いてから、メダル＝手に入ってから（か、亡者の市が開いてから）出す
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class HomeWallet : MonoBehaviour
{
    class Purse { public RectTransform root; public BattleNumber number; public string text; }

    static HomeWallet current;
    readonly Purse[] purses = new Purse[3];   // ゴールド・かけら・メダル
    Transform bar;
    Image barImage;
    bool on;

    public static HomeWallet Attach(Canvas canvas)
    {
        Transform bar = canvas != null ? canvas.transform.Find("TopBar") : null;
        if (bar == null) return null;
        RectTransform rt = HomeKit.Rect(bar, "HomeWallet");
        HomeKit.Fill(rt);
        HomeWallet w = rt.gameObject.AddComponent<HomeWallet>();
        w.bar = bar; w.barImage = bar.GetComponent<Image>();
        w.Build();
        rt.gameObject.SetActive(false);
        return current = w;
    }

    void Build()
    {
        string[] icons = { "coin", "shard", "medal" };
        for (int i = 0; i < 3; i++)
        {
            Purse p = purses[i] = new Purse { root = HomeKit.Rect(transform, "Purse_" + icons[i]) };
            Image icon = BattleSkin.Picture(p.root, PixIcons.Get(icons[i]), "Icon");
            BattleSkin.TopLeft(icon.rectTransform, 0f, 0f, 64f, 64f);
            p.number = BattleNumber.Create(p.root, false, 0f);
            BattleSkin.TopLeft(p.number.Rect, 76f, 0f, 10f, 64f);
        }
        Image gear = BattleSkin.Picture(transform, HomeSkin.SmallRound, "SettingsButton", true);
        HomeKit.TR(gear.rectTransform, 24f, 8f, 116f, 116f);
        Image gi = BattleSkin.Picture(gear.transform, PixIcons.Get("gear"), "Icon");
        gi.rectTransform.sizeDelta = new Vector2(64f, 64f);
        Button b = gear.gameObject.AddComponent<Button>();
        b.targetGraphic = gear;
        b.onClick.AddListener(SettingsPanel.Open);
        ButtonPress.Add(gear.gameObject);
        HitPad.Add(gear.rectTransform, 16f, 12f, 24f, 8f);
    }

    // ホームが見えている間だけ入れ替える
    public void Show(bool show)
    {
        if (on == show) return;
        on = show;
        if (barImage != null) barImage.enabled = !show;
        foreach (Transform t in bar) t.gameObject.SetActive(t == transform ? show : !show);
        if (show) Update();
    }

    void Update()
    {
        GameManager g = GameManager.Instance;
        if (g == null) return;
        Set(0, Mathf.Max(0, g.gold - GoldTextUI.HiddenGold), true);
        Set(1, g.skillPoints, FeatureUnlock.IsOpen(FeatureUnlock.Feature.LimitBreak));
        Set(2, Mathf.Max(0, g.deathCoins - GoldTextUI.HiddenMedals), g.deathCoins > 0 || FeatureUnlock.IsOpen(FeatureUnlock.Feature.DeathShop));
        float x = 36f;
        foreach (Purse p in purses)
        {
            if (!p.root.gameObject.activeSelf) continue;
            float w = 76f + p.text.Length * 32f;
            BattleSkin.TopLeft(p.root, x, 34f, w, 64f);
            x += w + 40f;
        }
    }

    void Set(int i, int value, bool show)
    {
        Purse p = purses[i];
        if (p.root.gameObject.activeSelf != show) p.root.gameObject.SetActive(show);
        p.text = value.ToString();
        p.number.Set(p.text);
    }

    // 持ち帰りの演出（HomeHaulShow）でコイン・メダルが飛んでいく所
    public static Transform Target(string icon)
    {
        if (current == null || !current.on) return null;
        Purse p = current.purses[icon == "medal" ? 2 : 0];
        return p.root.gameObject.activeInHierarchy ? p.root.Find("Icon") : null;
    }
}
