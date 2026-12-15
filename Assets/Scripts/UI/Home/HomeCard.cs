using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 装備の一覧の札（2026-11-28。前は 1 行ずつの HomeRow）
//   数が多いと、行の小さな絵と名前だけでは違いがパッと分からなかった。行の真ん中も空いていた。
//   3 列の札にして、絵を大きく（前の約 2 倍）、種類の印（物/魔/血・近/遠・手/自/常…）を絵の左上に出す。
//   ┌──────────────┐
//   │[物][遠]   ×3│  ← 種類の印・まとめの数（装備中は「装」）
//   │    （絵）     │
//   │+2      ◆◆◇│  ← 限界突破・刻印の玉
//   └──────────────┘
//    名前
//    火力 122  +101   ← 一番大事な数字と、基準との差
//   押す＝選ぶ（もう一度で詳細）・長押し＝詳細。中身は HomeRow.Info をそのまま使う
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class HomeCard : MonoBehaviour
{
    public const float H = 300f;      // 札の高さ（幅は列で決まる）
    const float WinH = 168f;          // 絵の窓の高さ

    public object Item { get; private set; }

    public static HomeCard Make(Transform parent, HomeRow.Info i, string name = "Card")
    {
        Image bg = HomeKit.Box(parent, HomeKit.Card, name, true);
        HomeCard c = bg.gameObject.AddComponent<HomeCard>();
        c.Item = i.item;
        c.Build(bg, i);
        return c;
    }

    void Build(Image bg, HomeRow.Info i)
    {
        RectTransform rt = (RectTransform)transform;
        bg.color = i.equipped ? HomeKit.CardOn : HomeKit.Card;
        CanvasGroup group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = i.dim ? 0.55f : 1f;

        // まとめの中の 1 つ：上に金の帯
        if (i.child)
        {
            Image bar = HomeKit.Flat(rt, HomeKit.Gold, "ChildBar");
            HomeKit.Top(bar.rectTransform, 4f, 6f, 16f, 16f);
        }

        // 絵の窓（レア度の色の縁・暗い中）
        Image win = HomeKit.Plate(rt, Pix.Shape.Slot, i.unknown ? HomeKit.Disabled : HomeKit.RarityColor(i.rarity), "Window");
        HomeKit.Top(win.rectTransform, 12f, WinH, 12f, 12f);
        RectTransform inner = HomeKit.Rect(win.transform, "Inner");
        HomeKit.Fill(inner, 18f, 34f, 18f, 18f);
        if (!i.unknown && i.icon != null)
        {
            Image pic = HomeKit.Picture(inner, i.icon, "Pic");
            HomeKit.Fill(pic.rectTransform);
            if (i.dim) pic.color = new Color(0.45f, 0.48f, 0.58f, 0.6f);
        }
        else
        {
            TextMeshProUGUI q = HomeKit.Text(inner, "？", 60f, HomeKit.Sub, TextAlignmentOptions.Center, "Q", true);
            HomeKit.Fill(q.rectTransform);
        }

        // 種類の印（左上）
        if (i.badges != null && i.badges.Length > 0)
        {
            RectTransform badges = HomeKit.Badges(win.transform, i.badges, 30f, 3f);
            HomeKit.TL(badges, 8f, 8f, 34f * i.badges.Length, 30f);
        }

        // 右上：まとめの数（×n）。装備中は「装」
        if (i.count > 1)
        {
            Image chip = HomeKit.Plate(win.transform, Pix.Shape.Solid, i.expanded ? HomeKit.Gold : HomeKit.Line, "Count");
            HomeKit.TR(chip.rectTransform, 8f, 8f, 66f, 32f);
            TextMeshProUGUI t = HomeKit.Text(chip.transform, "×" + i.count, 24f, i.expanded ? UITheme.DarkText : HomeKit.Light, TextAlignmentOptions.Center, "T", true);
            HomeKit.Fill(t.rectTransform);
        }
        else if (i.equipped)
        {
            Image chip = HomeKit.Plate(win.transform, Pix.Shape.Solid, HomeKit.Primary, "Equipped");
            HomeKit.TR(chip.rectTransform, 8f, 8f, 40f, 34f);
            TextMeshProUGUI t = HomeKit.Text(chip.transform, "装", 24f, UITheme.DarkText, TextAlignmentOptions.Center, "T", true);
            HomeKit.Fill(t.rectTransform);
        }

        // ★ 2026-12-07 NEW（右上。まとめの数があればその左）・付けている物より強い＝緑の↑（右上の下の段）
        float newX = i.count > 1 ? 80f : i.equipped ? 54f : 8f;
        if (i.isNew)
        {
            Image nb = HomeKit.Plate(win.transform, Pix.Shape.Solid, UITheme.Danger, "New");
            HomeKit.TR(nb.rectTransform, newX, 8f, 62f, 30f);
            TextMeshProUGUI nt = HomeKit.Text(nb.transform, "NEW", 18f, HomeKit.Light, TextAlignmentOptions.Center, "T", true);
            HomeKit.Fill(nt.rectTransform);
        }
        if (i.better)
        {
            Image up = HomeKit.Picture(win.transform, PixIcons.Get("up"), "Better");
            up.color = UITheme.Good;
            HomeKit.TR(up.rectTransform, 8f, 44f, 36f, 36f);
        }

        // 左下：限界突破（+n）または Lv の幅（まとめ）
        string corner = !string.IsNullOrEmpty(i.note) ? i.note : i.level > 1 ? "+" + (i.level - 1) : "";
        if (corner.Length > 0)
        {
            Image tag = HomeKit.Plate(win.transform, Pix.Shape.Solid, !string.IsNullOrEmpty(i.note) ? HomeKit.Line : HomeKit.Gold, "Lv");
            RectTransform tr = tag.rectTransform;
            tr.anchorMin = tr.anchorMax = new Vector2(0f, 0f); tr.pivot = new Vector2(0f, 0f);
            tr.anchoredPosition = new Vector2(6f, 6f);
            TextMeshProUGUI t = HomeKit.Text(tag.transform, corner, 22f, !string.IsNullOrEmpty(i.note) ? HomeKit.Light : UITheme.DarkText, TextAlignmentOptions.Center, "T", true);
            HomeKit.Fill(t.rectTransform, 6f, 0f, 6f, 0f);
            tr.sizeDelta = new Vector2(Mathf.Max(48f, t.GetPreferredValues(corner).x + 16f), 30f);
        }

        // 右下：刻印の玉
        if (i.gems != null && i.gems.Length > 0)
        {
            const float gs = 56f;   // ★ 2026-12-15 28 → 56（実機で小さすぎて見えなかった）
            RectTransform gems = HomeKit.HRow(win.transform, gs, 2f, TextAnchor.MiddleRight, 0, 0, "Gems");
            gems.anchorMin = gems.anchorMax = new Vector2(1f, 0f); gems.pivot = new Vector2(1f, 0f);
            gems.anchoredPosition = new Vector2(-8f, 8f);
            gems.sizeDelta = new Vector2((gs + 2f) * i.gems.Length, gs);
            foreach (HomeKinds.Badge g in i.gems)
            {
                bool empty = string.IsNullOrEmpty(g.ch);
                Sprite gem = g.icon != null ? g.icon : BuildArt.Gem(g.color, empty);
                Image dot;
                if (gem != null)
                {
                    dot = HomeKit.Picture(gems, gem, "Gem");
                    HomeKit.Size(dot, gs, gs);
                    dot.color = new Color(1f, 1f, 1f, !empty && g.color.a < 0.99f ? 0.4f : 1f);
                }
                else dot = HomeKit.Dot(gems, g.color, gs, "Gem");
                if (!string.IsNullOrEmpty(g.tip)) LongPressTip.Add(dot, () => g.tip);
            }
        }

        // 名前
        TextMeshProUGUI nameText = HomeKit.Text(rt, i.name ?? "", 28f, HomeKit.Ink, TextAlignmentOptions.Left, "Name", true);
        HomeKit.Top(nameText.rectTransform, 12f + WinH + 8f, 40f, 14f, 12f);
        nameText.enableAutoSizing = true; nameText.fontSizeMin = 18f; nameText.fontSizeMax = UITheme.Readable(28f);

        // 数字（左）と差（右）
        RectTransform line = HomeKit.Rect(rt, "ValueLine");
        HomeKit.Bottom(line, 12f, 52f, 14f, 12f);
        TextMeshProUGUI value = HomeKit.Text(line, "", 38f, HomeKit.Ink, TextAlignmentOptions.Left, "Value", true);
        value.text = string.IsNullOrEmpty(i.valueLabel) ? i.value
            : $"<size=20><color=#{HomeKit.Hex(HomeKit.Sub)}>{i.valueLabel}</color></size> {i.value}";
        HomeKit.Fill(value.rectTransform);
        TextMeshProUGUI diff = HomeKit.Text(line, i.diff ?? "", 28f, HomeKit.Ink, TextAlignmentOptions.Right, "Diff", true);
        HomeKit.Fill(diff.rectTransform);

        // 選んでいる札（金＝基準・青＝候補）
        if (i.selected)
        {
            Image edge = HomeKit.Outline(rt, i.selectColor ?? HomeKit.Gold, "Selected", true);
            edge.transform.SetAsLastSibling();
        }

        Button button = gameObject.AddComponent<Button>();
        button.targetGraphic = bg;
        button.transition = Selectable.Transition.ColorTint;
        ColorBlock cb = button.colors;
        cb.normalColor = Color.white; cb.highlightedColor = Color.white;
        cb.pressedColor = new Color(0.85f, 0.85f, 0.85f); cb.selectedColor = Color.white; cb.disabledColor = Color.white;
        button.colors = cb;
        button.interactable = i.onTap != null;
        System.Action tap = i.onTap;
        button.onClick.AddListener(() => tap?.Invoke());
        ButtonPress.Add(gameObject, 0.96f);
        if (i.onLongPress != null) gameObject.AddComponent<HomeLongPress>().onLongPress = i.onLongPress;
    }
}
