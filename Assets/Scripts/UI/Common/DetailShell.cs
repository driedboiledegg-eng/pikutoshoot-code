using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 詳細の紙の入れ物（2026-11-27。UI の作り直し ②-6）
//   武器・スキル・アクセサリの詳細を同じ形にそろえる。
//   上の帯：戻る（＜）・名前・鍵・★　／　真ん中：縦に送る中身　／　下の帯：材料とゴールド・「強化 ＞」・「装備する／外す」
//   「装備する」は以前、中身の上に浮かせていて刻印・紋を隠していた。下の帯の中へ入れて、何も隠さないようにした。
//   琥珀の塗り（決めるボタン）は「装備する」だけ。「強化 ＞」は作業台へ移るだけなので、ふつうのボタン
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class DetailShell : MonoBehaviour
{
    public RectTransform paper;     // 紙（開く時に下から入ってくる）
    public RectTransform content;   // 中身を並べる所（縦に並ぶ）
    public ScrollRect scroll;

    const float TopH = 76f, FooterH = 124f;

    RectTransform topBar, footer, info;
    TextMeshProUGUI title;
    Button upgradeButton, equipButton, favButton, lockButton;

    public RectTransform EquipRect => equipButton != null ? (RectTransform)equipButton.transform : null;

    // 紙を組み立てる（1 回だけ。2 回目からは同じ物を返す）
    public static DetailShell Build(GameObject panel, Action onBack, Action onUpgrade)
    {
        DetailShell s = panel.GetComponent<DetailShell>();
        if (s != null) return s;
        s = panel.AddComponent<DetailShell>();

        // 以前からシーンに置かれていた中身は使わないので隠す
        Transform root = panel.transform;
        for (int i = root.childCount - 1; i >= 0; i--) root.GetChild(i).gameObject.SetActive(false);

        Image bg = panel.GetComponent<Image>();
        if (bg == null) bg = panel.AddComponent<Image>();
        bg.sprite = null;
        bg.color = UITheme.Background;
        bg.raycastTarget = true;   // 後ろのボタンを押せないようにする

        Image frame = HomeKit.Plate(root, Pix.Shape.Frame, UITheme.Panel, "Card");
        s.paper = frame.rectTransform;
        HomeKit.Fill(s.paper, 12f, 8f, 12f, 10f);

        // ── 上の帯：戻る・名前・鍵・★ ──
        s.topBar = HomeKit.Rect(s.paper, "TopBar");
        HomeKit.Top(s.topBar, 16f, TopH, 18f, 18f);
        Button back = HomeKit.Button(s.topBar, "＜", HomeKit.Btn.Normal, () => onBack?.Invoke(), 34f, "DetailBack");
        HomeKit.TL((RectTransform)back.transform, 0f, 0f, TopH, TopH);
        s.title = DetailKit.Text(s.topBar, "", 46f, UITheme.Text, TextAlignmentOptions.Center, true, "Title");
        s.title.textWrappingMode = TextWrappingModes.NoWrap;
        s.title.enableAutoSizing = true; s.title.fontSizeMin = 26f; s.title.fontSizeMax = 46f;
        HomeKit.Fill(s.title.rectTransform, 180f, 0f, 180f, 0f);

        Image line = HomeKit.Flat(s.paper, UITheme.Line, "TopLine");
        HomeKit.Top(line.rectTransform, 16f + TopH + 10f, 3f, 18f, 18f);

        // ── 下の帯 ──
        Image foot = HomeKit.Plate(s.paper, Pix.Shape.Well, UITheme.PanelSunken, "BottomBar");
        s.footer = foot.rectTransform;
        HomeKit.Bottom(s.footer, 14f, FooterH, 14f, 14f);
        s.info = HomeKit.Rect(s.footer, "Info");
        s.upgradeButton = HomeKit.Button(s.footer, "強化 ＞", HomeKit.Btn.Normal, () => onUpgrade?.Invoke(), 32f, "UpgradeButton");
        s.LayoutFooter();

        // ── 中身（縦に送る）──
        s.scroll = HomeKit.Scroll(s.paper, out s.content, 12f, 0, "Scroll");
        HomeKit.Fill((RectTransform)s.scroll.transform, 18f, 16f + TopH + 22f, 18f, 14f + FooterH + 10f);
        VerticalLayoutGroup v = s.content.GetComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(2, 2, 2, 24);
        return s;
    }

    // 下の帯の割り付け：「装備する」がある時は 材料 ｜ 強化 ｜ 装備、無い時は 材料 ｜ 強化
    void LayoutFooter()
    {
        bool eq = equipButton != null;
        Span(info, 0f, eq ? 0.37f : 0.62f, 0f, 4f);
        Span((RectTransform)upgradeButton.transform, eq ? 0.37f : 0.62f, eq ? 0.63f : 1f, 4f, eq ? 4f : 12f);
        if (eq) Span((RectTransform)equipButton.transform, 0.63f, 1f, 4f, 12f);
    }

    // 帯の中の横の割合（上下は 12 あける）
    static void Span(RectTransform rt, float x0, float x1, float padL, float padR)
    {
        rt.anchorMin = new Vector2(x0, 0f); rt.anchorMax = new Vector2(x1, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        bool isInfo = rt.name == "Info";
        rt.offsetMin = new Vector2(padL, isInfo ? 0f : 12f);
        rt.offsetMax = new Vector2(-padR, isInfo ? 0f : -12f);
    }

    // 名前・★・鍵（開くたび・切り替えるたびに呼ぶ）
    public void SetHead(string name, bool favorite, bool locked, Action onFavorite, Action onLock)
    {
        title.text = name;
        if (favButton != null) Destroy(favButton.gameObject);
        if (lockButton != null) Destroy(lockButton.gameObject);
        favButton = DetailKit.IconButton(topBar, favorite ? "Icons/icon_star_on" : "Icons/icon_star_off", favorite, onFavorite, TopH);
        favButton.name = "FavoriteButton";
        HomeKit.TR((RectTransform)favButton.transform, 0f, 0f, TopH, TopH);
        lockButton = DetailKit.IconButton(topBar, "Icons/icon_lock", locked, onLock, TopH);
        lockButton.name = "LockButton";
        HomeKit.TR((RectTransform)lockButton.transform, TopH + 10f, 0f, TopH, TopH);
    }

    // 下の帯の左：材料の枠（集まった数）・ゴールド・「？」。右の「強化 ＞」の字と押せるか
    public void SetUpgrade(Synthesis.Plan plan)
    {
        HomeKit.Clear(info);
        if (plan == null) return;

        if (plan.capped || plan.isMax)
        {
            // 上限（亡者の市で上げる）・最大
            string text = plan.capped ? $"上限 Lv{plan.cap}\n<size=70%><color=#9AA6C8>亡者の市で解放</color></size>" : "最大レベル";
            TextMeshProUGUI m = DetailKit.Text(info, text, 30f, plan.capped ? UITheme.Gold : UITheme.SubText, TextAlignmentOptions.MidlineLeft, true, "State");
            HomeKit.Fill(m.rectTransform, 20f, 0f, 0f, 0f);
        }
        else
        {
            // 上の段：材料の枠と数　下の段：ゴールド　右：「？」（くわしい内訳）
            int have = Mathf.Min(plan.have, plan.need);
            float size = plan.need > 3 ? 36f : 46f;
            RectTransform slots = DetailKit.MaterialSlots(info, have, plan.need, size);
            HomeKit.TL(slots, 16f, 14f + (46f - size) * 0.5f, slots.sizeDelta.x, size);
            TextMeshProUGUI count = DetailKit.Text(info, $"{have}/{plan.need}", 30f,
                have >= plan.need ? UITheme.Good : UITheme.Danger, TextAlignmentOptions.MidlineLeft, true, "Count");
            HomeKit.TL(count.rectTransform, 20f + slots.sizeDelta.x, 12f, 110f, 50f);

            float x = 18f;
            Image coin = DetailKit.Icon(info, "Icons/icon_gold");
            if (coin != null) { HomeKit.TL(coin.rectTransform, x, 72f, 34f, 34f); x += 42f; }
            TextMeshProUGUI gold = DetailKit.Text(info, $"{plan.gold:N0}", 28f,
                plan.enoughGold ? UITheme.Text : UITheme.Danger, TextAlignmentOptions.MidlineLeft, true, "Gold");
            HomeKit.TL(gold.rectTransform, x, 66f, 220f, 46f);

            Button help = DetailKit.HelpButton(info, () => plan.CopiesLine + "\n" +
                (plan.enoughGold ? $"ゴールド {plan.gold:N0}（所持 {GoldNow():N0}）" : $"ゴールド {plan.gold:N0}（{plan.gold - GoldNow():N0} 足りない）"), 52f);
            RectTransform hr = (RectTransform)help.transform;
            hr.anchorMin = hr.anchorMax = new Vector2(1f, 0.5f); hr.pivot = new Vector2(1f, 0.5f);
            hr.anchoredPosition = new Vector2(-6f, 0f); hr.sizeDelta = new Vector2(52f, 52f);
        }

        upgradeButton.interactable = !plan.isMax;   // 足りるかは、材料を選ぶ画面（作業台）で確かめる
        HomeKit.SetLabel(upgradeButton, plan.capped ? "上限" : plan.isMax ? "MAX" : "強化 ＞");
    }

    // 「装備する／外す」を下の帯の右に出す（onEquip が null なら消す）。ビルドの画面から開いた時だけ
    public void SetEquip(Action onEquip, string label)
    {
        if (equipButton != null) { Destroy(equipButton.gameObject); equipButton = null; }
        if (onEquip != null)
        {
            bool off = label == "外す";
            equipButton = HomeKit.Button(footer, label, off ? HomeKit.Btn.Normal : HomeKit.Btn.Primary, () => onEquip(), 34f, "EquipButton");
        }
        LayoutFooter();
    }

    // 開いた時だけ：紙が下から入ってくる
    public void PlayOpen()
    {
        if (paper != null) UiFx.SlideIn(paper, new Vector2(0f, -70f), 0.16f);
        if (scroll != null) scroll.verticalNormalizedPosition = 1f;
    }

    static int GoldNow() => GameManager.Instance != null ? GameManager.Instance.gold : 0;
}
