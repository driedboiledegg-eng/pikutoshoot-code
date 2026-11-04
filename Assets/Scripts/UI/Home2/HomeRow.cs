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
        public string value = "";    // 右の大きな数字
        public string valueLabel = "";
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
    TextMeshProUGUI nameText, noteText, valueText, valueLabelText, diffText, markText, checkText;
    RectTransform badgeRow;
    Button button;
    CanvasGroup group;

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
        RectTransform rt = (RectTransform)transform;
        group = gameObject.AddComponent<CanvasGroup>();
        selectEdge = HomeKit.Outline(rt, HomeKit.Gold, "Selected", true);
        pickEdge = HomeKit.Outline(rt, HomeKit.Dark, "Picked", true);

        iconHolder = HomeKit.Rect(rt, "IconHolder");
        HomeKit.TL(iconHolder, 10f, 10f, 80f, 80f);

        nameText = HomeKit.Text(rt, "", 28f, HomeKit.Ink, TextAlignmentOptions.MidlineLeft, "Name", true);
        HomeKit.TL(nameText.rectTransform, 104f, 10f, 520f, 42f);
        noteText = HomeKit.Text(rt, "", 20f, HomeKit.Sub, TextAlignmentOptions.MidlineLeft, "Note");
        HomeKit.TL(noteText.rectTransform, 104f, 56f, 200f, 32f);
        badgeRow = HomeKit.HRow(rt, 26f, 4f, TextAnchor.MiddleLeft, 0, 0, "Badges");
        HomeKit.TL(badgeRow, 104f, 58f, 300f, 26f);

        valueText = HomeKit.Text(rt, "", 32f, HomeKit.Ink, TextAlignmentOptions.MidlineRight, "Value", true);
        HomeKit.TR(valueText.rectTransform, 112f, 8f, 230f, 46f);
        valueLabelText = HomeKit.Text(rt, "", 18f, HomeKit.Sub, TextAlignmentOptions.MidlineRight, "ValueLabel");
        HomeKit.TR(valueLabelText.rectTransform, 112f, 56f, 230f, 30f);
        diffText = HomeKit.Text(rt, "", 24f, HomeKit.Ink, TextAlignmentOptions.MidlineRight, "Diff", true);
        HomeKit.TR(diffText.rectTransform, 14f, 8f, 94f, 46f);
        markText = HomeKit.Text(rt, "", 22f, HomeKit.Primary, TextAlignmentOptions.MidlineRight, "Mark", true);
        HomeKit.TR(markText.rectTransform, 14f, 56f, 94f, 30f);
        checkText = HomeKit.Text(rt, "✓", 40f, HomeKit.Light, TextAlignmentOptions.Center, "Check", true);
        HomeKit.TL(checkText.rectTransform, 10f, 10f, 80f, 80f);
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
        bg.color = i.picked ? HomeKit.Paper2 : i.equipped ? HomeKit.CardOn : HomeKit.Card;
        selectEdge.gameObject.SetActive(i.selected);
        pickEdge.gameObject.SetActive(i.picked);
        group.alpha = i.dim ? 0.55f : 1f;

        HomeKit.Clear(iconHolder);
        RectTransform frame = HomeKit.IconFrame(iconHolder, i.unknown ? null : i.icon, i.unknown ? 0 : i.rarity, 80f, i.unknown ? 0 : i.level, "Icon", i.dim);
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
        bool hasBadges = i.badges != null && i.badges.Length > 0;
        noteText.text = i.note ?? "";
        noteText.rectTransform.anchoredPosition = new Vector2(hasBadges ? 104f + 30f * i.badges.Length + 8f : 104f, -56f);
        HomeKit.Clear(badgeRow);
        if (hasBadges) foreach (HomeKinds.Badge b in i.badges) HomeKit.Badge(badgeRow, b, 26f);
        badgeRow.gameObject.SetActive(hasBadges);

        valueText.text = i.value ?? "";
        valueLabelText.text = i.valueLabel ?? "";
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
