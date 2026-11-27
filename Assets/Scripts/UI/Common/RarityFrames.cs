using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ スキルの札の枠（2026-11-26 作り直し。docs/UI_REBUILD.md §2）
//   絵のファイルは使わない。枠は Pix の板（Slot）で、ふちの色＝レアリティ、中は暗い面。
//   窓（絵の入る所）と名前の帯は「札の大きさに対する割合」で決める（どのレアリティも同じ）。
//   使い方：札いっぱいに広げた Image に Card() を付け、中身は AnchorTo() で窓・帯に合わせる
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class RarityFrames
{
    public class Layout
    {
        public Rect window;   // 窓（0〜1。左下が原点）
        public Rect name;     // 名前の帯
        public float aspect;  // 枠の横÷縦（いつも 1）
    }

    // 窓＝上の 7 割弱、名前の帯＝下の 2 割。あいだに細い線を 1 本引く
    public static readonly Rect CardWindow = Rect.MinMaxRect(0.07f, 0.275f, 0.93f, 0.94f);
    static readonly Rect CardName = Rect.MinMaxRect(0.05f, 0.045f, 0.95f, 0.255f);
    static readonly Layout card = new Layout { window = CardWindow, name = CardName, aspect = 1f };

    public static Layout LayoutFor(int rarity) => card;

    public static Color ColorOf(int rarity) => HomeKit.RarityColor(rarity);

    // 古い呼び方（「枠の絵があるか」を見ている所のために残す。今はいつもある）
    public static Sprite Frame(int rarity) => Pix.Get(Pix.Shape.Slot);
    public static Sprite TagMP => null;                    // 消費の札は色の板で描く
    public static Sprite TagHP => null;
    public static Sprite AutoMark => PixIcons.Get("auto"); // 「自動」の印

    // 札の枠にする。known＝false は「まだ知らない物」（灰色のふち）。rule＝窓と名前のあいだの線
    public static Image Card(Image img, int rarity, bool known = true, bool rule = true)
    {
        if (img == null) return null;
        Color rim = known ? ColorOf(rarity) : UITheme.Disabled;
        Pix.Apply(img, Pix.Shape.Slot, rim);
        img.preserveAspect = false;
        PixFit.Add(img);
        if (rule && img.transform.Find("Rule") == null)
        {
            GameObject o = new GameObject("Rule", typeof(RectTransform));
            RectTransform r = (RectTransform)o.transform;
            r.SetParent(img.transform, false);
            r.anchorMin = new Vector2(CardWindow.xMin, CardWindow.yMin);
            r.anchorMax = new Vector2(CardWindow.xMax, CardWindow.yMin);
            r.pivot = new Vector2(0.5f, 1f);
            r.sizeDelta = new Vector2(0f, 2f);
            r.anchoredPosition = new Vector2(0f, -2f);
            Image line = o.AddComponent<Image>();
            line.color = new Color(rim.r, rim.g, rim.b, 0.45f);
            line.raycastTarget = false;
        }
        return img;
    }

    // 四角（0〜1）に合わせて置く。inset＝内側へ寄せる量
    public static void AnchorTo(RectTransform rt, Rect r, float inset = 0f)
    {
        rt.anchorMin = new Vector2(r.xMin, r.yMin);
        rt.anchorMax = new Vector2(r.xMax, r.yMax);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
    }
}
