using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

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
        public Color? selectColor;   // ★ 2026-11-13 選んだ枠の色（無ければ金）。行の大きさは変えず、上に重ねる
        public int appearIndex = -1; // ★ 2026-11-13 0以上なら、開いた時に順に滑り出す（まとめの中の行）
        public bool picked;          // 材料・分解に選んだ（濃い枠＋✓）
        public bool dim;             // 薄く（押せない・未発見）
        public bool unknown;         // 絵を出さない（？）
        public bool isNew;           // ★ 2026-12-07 NEW の印（手に入れてから、まだ見ていない）
        public bool better;          // ★ 2026-12-07 付けている物より強い（緑の↑）
        public System.Action onTap;
        public System.Action onLongPress;
    }

    public object Item { get; private set; }
    Info info;
    Image bg, selectEdge, pickEdge;
    RectTransform iconHolder;
    TextMeshProUGUI nameText, noteText, valueText, valueLabelText, valueNoteText, diffText, markText, checkText, countText;
    Image countBox, indent;
    Image stack1, stack2;   // ★ 2026-11-13 まとめ（閉じている）の重なった巻物の影
    Image childBar;         // まとめの中の行の左の帯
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
        // ★ 2026-11-13 まとめの影（行の後ろ。下に少しはみ出して、巻物が重なって見える）
        stack2 = HomeKit.Plate(transform, Pix.Shape.Raised, HomeKit.Line, "Stack2");
        stack1 = HomeKit.Plate(transform, Pix.Shape.Raised, HomeKit.Paper, "Stack1");
        content = HomeKit.Rect(transform, "Content");
        HomeKit.Fill(content);
        RectTransform rt = content;
        childBar = HomeKit.Box(rt, HomeKit.Gold, "ChildBar");
        childBar.gameObject.SetActive(false);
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
        // ★ 2026-11-27 刻印の玉は、名前のすぐ下に小さく並べる（名前 → 玉 の順に目が動く。前は行の真ん中に大きく）
        gemRow = HomeKit.HRow(rt, 34f, 4f, TextAnchor.MiddleLeft, 0, 0, "Gems");
        HomeKit.TL(gemRow, 122f, 66f, 420f, 34f);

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
            // ★ 2026-11-13 選んだ行も絵は変えない（row_focus は端の飾りが大きく、中身が内へ寄って行が小さく見えた）。枠を上に重ねる
            bg.sprite = i.child ? artChild : i.equipped ? artOn : artRow;
            bg.type = Image.Type.Sliced;
            HomeKit.Fill(content, artL, 0f, artR, 0f);
            bg.pixelsPerUnitMultiplier = 1f;
            bg.color = i.picked ? new Color(0.82f, 0.78f, 0.7f) : Color.white;
        }
        else bg.color = i.picked ? HomeKit.Selected : i.equipped ? HomeKit.CardOn : HomeKit.Card;
        selectEdge.gameObject.SetActive(i.selected);
        selectEdge.color = i.selectColor ?? HomeKit.Gold;
        selectEdge.transform.SetAsLastSibling();
        // ★ 2026-11-13 まとめ（閉じている）：後ろに2枚の影。開いたら影は消え、中の行には左の帯
        bool stacked = i.count > 1 && !i.expanded;
        stack1.gameObject.SetActive(stacked); stack2.gameObject.SetActive(stacked);
        if (stacked)
        {
            if (HasArt) { stack1.sprite = bg.sprite; stack1.type = Image.Type.Sliced; stack2.sprite = bg.sprite; stack2.type = Image.Type.Sliced; }
            HomeKit.Fill(stack1.rectTransform, 14f, 6f, 14f, -6f);
            HomeKit.Fill(stack2.rectTransform, 28f, 12f, 28f, -12f);
            stack2.transform.SetAsFirstSibling(); stack1.transform.SetSiblingIndex(1);
        }
        childBar.gameObject.SetActive(i.child);
        if (i.child) { HomeKit.TL(childBar.rectTransform, 18f, 10f, 6f, HomeKit.RowH - 20f); childBar.transform.SetAsFirstSibling(); }
        if (i.appearIndex >= 0 && Application.isPlaying) StartCoroutine(Appear(i.appearIndex));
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
            Image cover = HomeKit.Flat(frame, new Color(0.02f, 0.03f, 0.07f, 0.72f), "Cover");
            HomeKit.Fill(cover.rectTransform);
            checkText.transform.SetAsLastSibling();
        }

        nameText.text = i.name ?? "";
        // まとめ（×n）
        bool grouped = i.count > 1;
        countBox.gameObject.SetActive(grouped);
        if (grouped)
        {
            countText.text = i.expanded ? $"×{i.count} 閉じる ▲" : $"×{i.count} 開く ▼";   // ▾▴ はフォントに無い（□になった）
            countBox.color = i.expanded ? HomeKit.Gold : HomeKit.Paper2;
            float nw = Mathf.Min(nameText.GetPreferredValues(nameText.text).x, 420f);
            HomeKit.TL(countBox.rectTransform, 122f + nw + 10f, 18f, 130f, 36f);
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
            float gs = 34f;
            foreach (HomeKinds.Badge g in i.gems)
            {
                // ★ 2026-11-29 玉は前の絵（UIArt.GemOf。無ければコードの絵）
                bool empty = string.IsNullOrEmpty(g.ch);
                Sprite gem = g.icon != null ? g.icon : BuildArt.Gem(g.color, empty);
                Image dot;
                if (gem != null)
                {
                    dot = HomeKit.Picture(gemRow, gem, "Gem");
                    HomeKit.Size(dot, gs, gs);
                    dot.color = new Color(1f, 1f, 1f, !empty && g.color.a < 0.99f ? 0.4f : 1f);   // まだ開いていない枠は薄く
                }
                else
                {
                    dot = HomeKit.Dot(gemRow, g.color, gs, "Gem");
                    if (!empty) { TextMeshProUGUI gt = HomeKit.Text(dot.transform, g.ch, gs * 0.46f, UITheme.Readable(HomeKit.Light, g.color), TextAlignmentOptions.Center, "T", true); HomeKit.Fill(gt.rectTransform); }
                }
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

    // ★ 2026-11-13 まとめを開いた時：中の行が順に、左から滑り出しながら現れる
    IEnumerator Appear(int index)
    {
        float delay = 0.04f * index, dur = 0.16f;
        group.alpha = 0f;
        Vector2 home = content.anchoredPosition;
        for (float t = 0f; t < delay; t += Time.unscaledDeltaTime) yield return null;
        for (float t = 0f; t < dur; t += Time.unscaledDeltaTime)
        {
            float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / dur), 3f);
            group.alpha = info != null && info.dim ? 0.55f * e : e;
            content.anchoredPosition = home + new Vector2(-40f * (1f - e), 0f);
            yield return null;
        }
        group.alpha = info != null && info.dim ? 0.55f : 1f;
        content.anchoredPosition = home;
    }
}
