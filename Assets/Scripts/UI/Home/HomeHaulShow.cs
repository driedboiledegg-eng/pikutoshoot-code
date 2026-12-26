using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 持ち帰りの演出（2026-11-27。docs/UI_REBUILD.md §4 拠点）
//   拠点に帰った時に「何が増えたか」をひと目で見せる。押す物は無い（触っても邪魔をしない）
//   ① 魔王の下に帯が出る：コイン +n ／ メダル +n ／ 持ち帰った物の絵（6 個まで。残りは +n）
//   ② コインが上の帯の財布へ飛んで、数字が増えていく（メダルも同じ）
//   ③ 物の絵が「装備」のボタンへ飛んで、ボタンの絵がふくらむ
//   ④ 帯が消える
//   上の帯の数字は GoldTextUI が毎フレーム書くので、「まだ見せていない分」（Hidden）を引いて出してもらう
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class HomeHaulShow
{
    static GameObject current;
    public static bool Playing => current != null;

    const float StripH = 200f;
    const int MaxIcons = 6;

    public static void Play(RectTransform menuRoot, Button equipButton)
    {
        int gold = HomeHaul.Gold, medals = HomeHaul.Medals;
        List<HomeHaul.Item> items = new List<HomeHaul.Item>(HomeHaul.Items);
        HomeHaul.Clear();
        GoldTextUI.HiddenGold = gold;
        GoldTextUI.HiddenMedals = medals;
        Canvas canvas = menuRoot != null ? menuRoot.GetComponentInParent<Canvas>() : null;
        if (canvas == null || (gold <= 0 && medals <= 0 && items.Count == 0))
        {
            GoldTextUI.HiddenGold = GoldTextUI.HiddenMedals = 0;
            return;
        }
        canvas = canvas.rootCanvas;

        // 飛ぶ絵を置く層（画面のいちばん手前。押す物を邪魔しない）
        RectTransform layer = HomeKit.Rect(canvas.transform, "HaulLayer");
        HomeKit.Fill(layer);
        layer.SetAsLastSibling();
        CanvasGroup lg = layer.gameObject.AddComponent<CanvasGroup>();
        lg.blocksRaycasts = false; lg.interactable = false;
        current = layer.gameObject;

        // 帯
        float stripW = Mathf.Floor(((menuRoot.rect.width > 100f ? menuRoot.rect.width : 1080f) - 48f) / HomeSkin.Dot) * HomeSkin.Dot;   // ★ 2026-11-27 幅は画面に合わせる
        Image strip = BattleSkin.Picture(menuRoot, BattleSkin.Board((int)(stripW / HomeSkin.Dot), (int)(StripH / HomeSkin.Dot)), "HaulStrip");   // ★ 2026-12-26 木の板。面の名前のすぐ上
        RectTransform sr = strip.rectTransform;
        sr.anchorMin = sr.anchorMax = sr.pivot = new Vector2(0.5f, 0f);
        sr.sizeDelta = new Vector2(stripW, StripH);
        sr.anchoredPosition = new Vector2(0f, HomeMenuView.LowerTop + 12f);
        CanvasGroup sg = strip.gameObject.AddComponent<CanvasGroup>();
        sg.blocksRaycasts = false; sg.interactable = false;
        UiFx.FadeIn(strip.gameObject, 0.2f);
        UiFx.SlideIn(strip.rectTransform, new Vector2(0f, -50f), 0.28f);
        Sound.Play("Pickup");

        // 左：コインとメダル
        Image coin = null, medal = null;
        TextMeshProUGUI goldLabel = null, medalLabel = null;
        bool both = gold > 0 && medals > 0;
        if (gold > 0) coin = MoneyRow(strip.transform, "coin", UITheme.Gold, both ? 26f : 62f, out goldLabel);
        if (medals > 0) medal = MoneyRow(strip.transform, "medal", UITheme.DeathCoin, both ? 104f : 62f, out medalLabel);
        if (goldLabel != null) UiFx.CountTo(goldLabel, 0, gold, 0.5f, n => "+" + n.ToString("N0"), 0.15f, false);
        if (medalLabel != null) UiFx.CountTo(medalLabel, 0, medals, 0.5f, n => "+" + n.ToString("N0"), 0.25f, false);

        // 右：持ち帰った物（レア度の高い順に 6 個まで）
        items.Sort((a, b) => b.rarity.CompareTo(a.rarity));
        int shown = Mathf.Min(items.Count, MaxIcons);
        bool money = gold > 0 || medals > 0;
        float size = 124f, gap = 10f;
        float left = money ? 330f : 30f;
        float room = stripW - left - 24f - (items.Count > shown ? 96f : 0f);
        if (shown > 0 && shown * size + (shown - 1) * gap > room) size = Mathf.Floor((room - (shown - 1) * gap) / shown);
        List<RectTransform> icons = new List<RectTransform>();
        for (int i = 0; i < shown; i++)
        {
            RectTransform f = HomeKit.IconFrame(strip.transform, items[i].icon, items[i].rarity, size, 0, "Loot" + i);
            UITheme.PlaceTopLeft(f, left + i * (size + gap), (StripH - size) * 0.5f, size, size);
            UiFx.Pop(f, 0.4f, 0.24f, 0.3f + i * 0.08f);
            icons.Add(f);
        }
        if (items.Count > shown)
        {
            TextMeshProUGUI more = HomeKit.Text(strip.transform, "+" + (items.Count - shown), 40f, UITheme.SubText, TextAlignmentOptions.Center, "More", true);
            UITheme.PlaceTopLeft(more.rectTransform, left + shown * (size + gap), 0f, 90f, StripH);
        }

        // ② コイン・メダルが財布へ
        float t = 1.0f + shown * 0.08f;
        if (gold > 0)
        {
            SendMoney(layer, canvas.transform, coin, "GoldText", "coin", t, gold, v => GoldTextUI.HiddenGold = v);
            t += 0.35f;
        }
        else GoldTextUI.HiddenGold = 0;
        if (medals > 0)
        {
            SendMoney(layer, canvas.transform, medal, "DeathCoinText", "medal", t, medals, v => GoldTextUI.HiddenMedals = v);
            t += 0.35f;
        }
        else GoldTextUI.HiddenMedals = 0;
        if (money) t += 0.45f;

        // ③ 物が「装備」へ
        Transform equipIcon = equipButton != null ? equipButton.transform.Find("Icon") : null;
        for (int i = 0; i < icons.Count; i++)
        {
            RectTransform f = icons[i];
            Sprite sprite = items[i].icon;
            float delay = t + i * 0.09f;
            UiFx.After(delay, () =>
            {
                if (f == null) return;
                Vector3 from = f.position;
                f.gameObject.SetActive(false);
                if (equipIcon == null || sprite == null) return;
                UiFx.Fly(layer, sprite, from, equipIcon.position, 96f, 0.45f, 0f, () =>
                {
                    if (equipIcon != null) UiFx.Punch(equipIcon, 0.22f, 0.2f);
                    Sound.Play("UiEquip", 0.6f);
                });
            }, layer);
        }
        if (icons.Count > 0) t += icons.Count * 0.09f + 0.5f;

        // ④ 帯を消す
        t += 0.5f;
        UiFx.After(t, () => { if (strip != null) UiFx.FadeOut(strip.gameObject, 0.3f); }, strip);   // 先に予約すると、出る時の動きを止めてしまう
        UiFx.After(t + 0.7f, () =>
        {
            GoldTextUI.HiddenGold = GoldTextUI.HiddenMedals = 0;
            if (layer != null) Object.Destroy(layer.gameObject);
        }, layer);
    }

    // 途中で画面が変わった時：残りを出さずに片付ける（数字は本当の値に戻る）
    public static void Cancel()
    {
        GoldTextUI.HiddenGold = GoldTextUI.HiddenMedals = 0;
        if (current != null) Object.Destroy(current);
        current = null;
    }

    static Image MoneyRow(Transform strip, string icon, Color color, float y, out TextMeshProUGUI label)
    {
        Image img = UIArt.Icon(strip, PixIcons.Get(icon), "Icon_" + icon);
        img.raycastTarget = false;
        UITheme.PlaceTopLeft(img.rectTransform, 30f, y + 6f, 64f, 64f);
        label = HomeKit.Text(strip, "+0", 48f, color, TextAlignmentOptions.Left, "Value_" + icon, true);
        UITheme.PlaceTopLeft(label.rectTransform, 108f, y, 220f, 76f);
        return img;
    }

    // コイン（メダル）を 8 枚、財布の札へ飛ばす。着くたびに札がふくらみ、隠していた分が減って数字が増える
    static void SendMoney(RectTransform layer, Transform canvasRoot, Image from, string walletName, string icon,
        float delay, int amount, System.Action<int> setHidden)
    {
        Transform home = HomeWallet.Target(icon);   // ホームの財布（無ければ、上の帯の窓）
        Transform wallet = home != null ? home : FindDeep(canvasRoot, walletName);
        Sprite sprite = PixIcons.Get(icon);
        const int count = 8;
        if (wallet != null && from != null && sprite != null)
        {
            Transform chip = home == null && wallet.parent != null ? wallet.parent : wallet;
            for (int i = 0; i < count; i++)
            {
                Vector3 start = from.transform.position + new Vector3(Random.Range(-18f, 18f), Random.Range(-18f, 18f), 0f) * layer.lossyScale.x;
                UiFx.Fly(layer, sprite, start, chip.position, 52f, 0.42f, delay + i * 0.05f, () =>
                {
                    if (wallet != null) UiFx.Punch(wallet, 0.14f, 0.12f);
                });
            }
            UiFx.After(delay + 0.42f, () => Sound.Play("Gold"), layer);
        }
        // 数字：最初のコインが着く頃から増え始める
        UiFx.Run(delay + 0.4f, 0.7f,
            p => setHidden(Mathf.RoundToInt(amount * (1f - UiFx.OutCubic(p)))),
            () => setHidden(0), layer);
    }

    static Transform FindDeep(Transform root, string name)
    {
        if (root == null) return null;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }
}
