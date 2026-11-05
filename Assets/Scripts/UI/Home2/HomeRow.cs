using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 一覧の1行（2026-11-04）。全画面で同じ形：
//   [絵（レア度の縁・Lv）] 名前                     数字   差
//                          ■■■（3つの印）          小さな名前   印（装・★・鍵）
//   押す＝その画面の主な操作（装備する・作業台に乗せる・買う…）、長押し＝詳細
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class HomeRow : MonoBehaviour
{
    public class Info
    {
        public object item;          // 物（InventoryItem など。無くてもよい）
        public Sprite icon;
        public int rarity;
        public int level;
        public string name = "";
        public string note = "";     // 名前の右の小さな字（例：×3、所持）
        public HomeKinds.Badge[] badges;
        public HomeKinds.Badge[] gems;      // 刻印の玉（印の右。ch が空＝空の枠）
        public string value = "";    // 右の大きな数字
        public string valueLabel = "";
        public string valueNote = "";  // 数字の下の小さな字（攻撃の回数など）
        public int count;              // 同じ物のまとめ（2以上なら「×n」）
        public bool expanded;          // まとめを開いている
        public bool child;             // まとめの中の1つ（段を下げる）
        public string diff = "";     // 差（色付きの文字列）
        public string mark = "";     // 装・★・鍵
        public bool equipped;
        public bool selected;        // 金の枠
        public bool picked;          // 材料・分解に選んだ（濃い枠＋✓）
        public bool dim;             // 薄く（押せない・未発見）
        public bool unknown;         // 絵を出さない（？）
        public System.Action onTap;
        public System.Action onLongPress;
    }

    public object Item { get; private set; }
    Info info;
    Image bg, selectEdge, pickEdge;
    RectTransform iconHolder;
    TextMeshProUGUI nameText, noteText, valueText, valueLabelText, valueNoteText, diffText, markText, checkText, countText;
    Image countBox, indent;
    RectTransform badgeRow;
    Button button;
    CanvasGroup group;
    // ★ 2026-11-04 絵の行（ビルド画面）。無ければコードで描いた札のまま
    RectTransform content;
    Sprite artRow, artOn, artChild, artFocus;
    float artL, artR;
    bool HasArt => artRow != null;
    RectTransform gemRow;

    // 行の絵を貼る（通常・装備中・まとめの中・選んでいる）。inset は絵の飾り（左右の軸や封蝋）の分、中身をずらす幅
    public void SetArt(Sprite row, Sprite equipped, Sprite child, Sprite focus, float insetL, float insetR)
    {
        artRow = row; artOn = equipped ?? row; artChild = child ?? row; artFocus = focus;
        artL = insetL; artR = insetR;
        HomeKit.Fill(content, insetL, 0f, insetR, 0f);
        if (info != null) Set(info);
    }

    public static HomeRow Make(Transform parent, Info info)
    {
        Image bg = HomeKit.Box(parent, HomeKit.Card, "Row", true);
        HomeKit.Size(bg, -1f, HomeKit.RowH);
        HomeRow r = bg.gameObject.AddComponent<HomeRow>();
        r.bg = bg;
        r.Build();
        r.Set(info);
        return r;
    }

    void Build()
    {
        group = gameObject.AddComponent<CanvasGroup>();
        content = HomeKit.Rect(transform, "Content");
        HomeKit.Fill(content);
        RectTransform rt = content;
        selectEdge = HomeKit.Outline(rt, HomeKit.Gold, "Selected", true);
        pickEdge = HomeKit.Outline(rt, HomeKit.Dark, "Picked", true);

        iconHolder = HomeKit.Rect(rt, "IconHolder");
        HomeKit.TL(iconHolder, 12f, 12f, 96f, 96f);

        nameText = HomeKit.Text(rt, "", 32f, HomeKit.Ink, TextAlignmentOptions.MidlineLeft, "Name", true);
        HomeKit.TL(nameText.rectTransform, 122f, 12f, 520f, 46f);
        noteText = HomeKit.Text(rt, "", 22f, HomeKit.Sub, TextAlignmentOptions.MidlineLeft, "Note");
        HomeKit.TL(noteText.rectTransform, 122f, 66f, 200f, 34f);
        badgeRow = HomeKit.HRow(rt, 30f, 4f, TextAnchor.MiddleLeft, 0, 0, "Badges");
        HomeKit.TL(badgeRow, 122f, 68f, 300f, 30f);
        // ★ 2026-11-05 刻印の玉は、名前と数字の間の空きに大きく並べる（右寄せ）
        gemRow = HomeKit.HRow(rt, 56f, 6f, TextAnchor.MiddleRight, 0, 0, "Gems");
        HomeKit.TR(gemRow, 372f, 32f, 300f, 56f);

        valueText = HomeKit.Text(rt, "", 38f, HomeKit.Ink, TextAlignmentOptions.MidlineRight, "Value", true);
        HomeKit.TR(valueText.rectTransform, 120f, 10f, 240f, 50f);
        valueLabelText = HomeKit.Text(rt, "", 20f, HomeKit.Sub, TextAlignmentOptions.MidlineRight, "ValueLabel");
        HomeKit.TR(valueLabelText.rectTransform, 120f, 60f, 240f, 26f);
        valueNoteText = HomeKit.Text(rt, "", 18f, HomeKit.Sub, TextAlignmentOptions.MidlineRight, "ValueNote");
        HomeKit.TR(valueNoteText.rectTransform, 120f, 86f, 240f, 22f);
        countBox = HomeKit.Box(rt, HomeKit.Paper2, "Count");
        HomeKit.Outline(countBox.transform, HomeKit.Line, "Edge");
        countText = HomeKit.Text(countBox.transform, "", 18f, HomeKit.Ink, TextAlignmentOptions.Center, "T", true);
        HomeKit.Fill(countText.rectTransform);
        countBox.gameObject.SetActive(false);
        indent = HomeKit.Flat(rt, HomeKit.Line, "Indent");
        indent.gameObject.SetActive(false);
        diffText = HomeKit.Text(rt, "", 28f, HomeKit.Ink, TextAlignmentOptions.MidlineRight, "Diff", true);
        HomeKit.TR(diffText.rectTransform, 14f, 10f, 100f, 50f);
        markText = HomeKit.Text(rt, "", 24f, HomeKit.Primary, TextAlignmentOptions.MidlineRight, "Mark", true);
        HomeKit.TR(markText.rectTransform, 14f, 64f, 100f, 34f);
        checkText = HomeKit.Text(rt, "✓", 44f, HomeKit.Light, TextAlignmentOptions.Center, "Check", true);
        HomeKit.TL(checkText.rectTransform, 12f, 12f, 96f, 96f);
        checkText.gameObject.SetActive(false);

        button = gameObject.AddComponent<Button>();
        button.targetGraphic = bg;
        button.transition = Selectable.Transition.ColorTint;
        ColorBlock cb = button.colors;
        cb.normalColor = Color.white; cb.highlightedColor = Color.white;
        cb.pressedColor = new Color(0.85f, 0.85f, 0.85f); cb.selectedColor = Color.white; cb.disabledColor = Color.white;
        button.colors = cb;
        button.onClick.AddListener(() => { if (info != null && info.onTap != null) info.onTap(); });
    }

    public void Set(Info i)
    {
        info = i;
        Item = i.item;
        if (HasArt)
        {
            bool focus = !i.child && i.selected && artFocus != null;
            bg.sprite = i.child ? artChild : focus ? artFocus : i.equipped ? artOn : artRow;
            bg.type = Image.Type.Sliced;
            // 選んだ行（青い縁）は端の飾りが大きいので、中身をさらに内へ
            HomeKit.Fill(content, artL + (focus ? 18f : 0f), 0f, artR + (focus ? 22f : 0f), 0f);
            bg.pixelsPerUnitMultiplier = 1f;
            bg.color = i.picked ? new Color(0.82f, 0.78f, 0.7f) : Color.white;
        }
        else bg.color = i.picked ? HomeKit.Paper2 : i.equipped ? HomeKit.CardOn : HomeKit.Card;
        selectEdge.gameObject.SetActive(i.selected && !(HasArt && artFocus != null));
        pickEdge.gameObject.SetActive(i.picked);
        group.alpha = i.dim ? 0.55f : 1f;

        HomeKit.Clear(iconHolder);
        RectTransform frame = HomeKit.IconFrame(iconHolder, i.unknown ? null : i.icon, i.unknown ? 0 : i.rarity, i.child ? 80f : 96f, i.unknown ? 0 : i.level, "Icon", i.dim);
        HomeKit.Fill(frame);
        if (i.unknown)
        {
            TextMeshProUGUI q = HomeKit.Text(frame, "？", 40f, HomeKit.Sub, TextAlignmentOptions.Center, "Q", true);
            HomeKit.Fill(q.rectTransform);
        }
        checkText.gameObject.SetActive(i.picked);
        if (i.picked)
        {
            Image cover = HomeKit.Box(frame, new Color(0.2f, 0.13f, 0.08f, 0.75f), "Cover");
            HomeKit.Fill(cover.rectTransform);
            checkText.transform.SetAsLastSibling();
        }

        nameText.text = i.name ?? "";
        // まとめ（×n）
        bool grouped = i.count > 1;
        countBox.gameObject.SetActive(grouped);
        if (grouped)
        {
            countText.text = $"×{i.count} {(i.expanded ? "▴" : "▾")}";
            float nw = Mathf.Min(nameText.GetPreferredValues(nameText.text).x, 420f);
            HomeKit.TL(countBox.rectTransform, 122f + nw + 10f, 18f, 100f, 36f);
        }
        // まとめの中の1つ：段を下げる
        indent.gameObject.SetActive(i.child && !HasArt);   // 絵の行は自分の飾りで段が分かる
        if (i.child)
        {
            HomeKit.TL(indent.rectTransform, 0f, 0f, 10f, HomeKit.RowH);
            HomeKit.TL(iconHolder, 40f, 20f, 80f, 80f);
            HomeKit.TL(checkText.rectTransform, 40f, 20f, 80f, 80f);
        }
        else
        {
            HomeKit.TL(iconHolder, 12f, 12f, 96f, 96f);
            HomeKit.TL(checkText.rectTransform, 12f, 12f, 96f, 96f);
        }
        bool hasBadges = i.badges != null && i.badges.Length > 0;
        noteText.text = i.note ?? "";
        noteText.rectTransform.anchoredPosition = new Vector2(hasBadges ? 122f + 34f * i.badges.Length + 8f : 122f, -66f);
        HomeKit.Clear(badgeRow);
        if (hasBadges) foreach (HomeKinds.Badge b in i.badges) HomeKit.Badge(badgeRow, b, 30f);
        bool hasGems = i.gems != null && i.gems.Length > 0;
        HomeKit.Clear(gemRow);
        gemRow.gameObject.SetActive(hasGems);
        if (hasGems)
        {
            float gs = i.child ? 44f : 52f;
            foreach (HomeKinds.Badge g in i.gems)
            {
                bool empty = string.IsNullOrEmpty(g.ch);
                Image dot = HomeKit.Dot(gemRow, g.color, gs, "Gem");
                Sprite gem = BuildArt.Gem(g.color, empty);   // ★ 2026-11-04 玉の絵があればそれ
                if (gem != null) { dot.sprite = gem; dot.color = Color.white; }
                if (empty && gem == null) { Image ring = HomeKit.Rect(dot.transform, "Ring").gameObject.AddComponent<Image>(); ring.sprite = HomeKit.Ring; ring.color = new Color(0f, 0f, 0f, 0.3f); ring.raycastTarget = false; HomeKit.Fill(ring.rectTransform); }
                else if (!empty) { TextMeshProUGUI gt = HomeKit.Text(dot.transform, g.ch, gs * 0.46f, HomeKit.Light, TextAlignmentOptions.Center, "T", true); HomeKit.Fill(gt.rectTransform); }
                if (!string.IsNullOrEmpty(g.tip)) LongPressTip.Add(dot, () => g.tip);
            }
        }
        badgeRow.gameObject.SetActive(hasBadges);

        valueText.text = i.value ?? "";
        valueLabelText.text = i.valueLabel ?? "";
        valueNoteText.text = i.valueNote ?? "";
        diffText.text = i.diff ?? "";
        markText.text = i.mark ?? "";
        button.interactable = i.onTap != null;

        HomeLongPress lp = GetComponent<HomeLongPress>();
        if (i.onLongPress != null)
        {
            if (lp == null) lp = gameObject.AddComponent<HomeLongPress>();
            lp.onLongPress = i.onLongPress;
        }
        else if (lp != null) Destroy(lp);
    }
}
