using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ★ シーンに置いてある昔の無地の板・ボタン・文字を、今の見た目（暗い紺の点の板）に塗り直す。
//   2026-11-27：紙の絵をやめてコードの板（Pix）に。1 つの根につき 1 回だけ塗る
//   （後からコードで作った板や文字を、開き直すたびに塗り替えてしまわないため）
public static class PaperSkin
{
    public static void Apply(GameObject root, bool rootIsPage = true)
    {
        if (root == null) return;
        if (root.GetComponent<PaperSkinRoot>() != null) return;   // もう塗った
        root.AddComponent<PaperSkinRoot>();

        foreach (Image img in root.GetComponentsInChildren<Image>(true))
        {
            if (img == null || img.GetComponent<PaperSkinned>() != null) continue;
            if (!IsPlain(img.sprite)) continue;            // 絵（アイコンなど）とコードの板は触らない
            if (img.color.a < 0.05f) continue;             // 透明な当たり判定などはそのまま
            if (img.GetComponentInParent<ItemCardView>(true) != null) continue;   // 共通の札は自分で塗る
            img.gameObject.AddComponent<PaperSkinned>();

            Button button = img.GetComponent<Button>();
            if (button != null && button.targetGraphic == img) { SkinButton(button, img); continue; }

            if (img.GetComponentInParent<Scrollbar>() != null)
            {
                Pix.Apply(img, Pix.Shape.Flat, UITheme.Line);
                continue;
            }
            if (img.gameObject == root && rootIsPage)
            {
                // 画面いっぱいの地：ほぼ透けない暗い紺（後ろの星空がうっすら見える）
                Color bg = UITheme.Background; bg.a = 0.94f;
                Pix.Apply(img, Pix.Shape.Flat, bg);
                continue;
            }
            Rect r = ((RectTransform)img.transform).rect;
            bool page = r.width * r.height > 300f * 300f;
            Pix.Apply(img, page ? Pix.Shape.Frame : Pix.Shape.Well, page ? UITheme.Panel : UITheme.PanelSunken);
            PixFit.Add(img);
        }
        foreach (TextMeshProUGUI t in root.GetComponentsInChildren<TextMeshProUGUI>(true)) SkinText(t);
        foreach (Text t in root.GetComponentsInChildren<Text>(true))
            t.color = UITheme.Readable(UITheme.Text, SurfaceUnder(t.transform));
    }

    static void SkinButton(Button button, Image img)
    {
        Color orig = img.color * button.colors.normalColor;
        Color.RGBToHSV(orig, out float h, out float sat, out float v);
        bool strong = sat > 0.45f && v > 0.35f && (h < 0.12f || h > 0.92f);   // 赤・橙 → 決めるボタン
        bool tab = button.name.Contains("Tab");
        Color bg = strong ? UITheme.Accent : UITheme.PanelRaised;

        Pix.Apply(img, strong ? Pix.Shape.Solid : Pix.Shape.Raised, Color.white);
        PixFit.Add(img);
        button.transition = Selectable.Transition.ColorTint;
        ColorBlock c = button.colors;
        c.normalColor = bg;
        c.highlightedColor = UITheme.Lighten(bg, 0.08f);
        c.pressedColor = UITheme.Lighten(bg, -0.18f);
        c.selectedColor = bg;
        c.disabledColor = tab ? UITheme.Gold : UITheme.Disabled;   // タブは選ばれている時に金の縁
        c.colorMultiplier = 1f;
        c.fadeDuration = 0.06f;
        button.colors = c;
        if (!tab) ButtonPress.Add(button.gameObject);
    }

    static void SkinText(TextMeshProUGUI t)
    {
        if (t == null) return;
        if (GameFonts.Japanese != null) t.font = GameFonts.Japanese;
        t.fontStyle &= ~FontStyles.Bold;
        // 色の付いた文字（金・赤など）は残す。灰色・黒・白は今の文字の色に。暗い板で読めない色は明るくする
        Color.RGBToHSV(t.color, out _, out float sat, out _);
        Color want = sat < 0.3f ? UITheme.Text : t.color;
        want.a = t.color.a;
        t.color = UITheme.Readable(want, SurfaceUnder(t.transform));
    }

    // その文字が乗っている面の色（ボタンの上ならボタンの面、ほかは暗い板）
    static Color SurfaceUnder(Transform t)
    {
        Button b = t.GetComponentInParent<Button>(true);
        return b != null ? UITheme.SurfaceOf(b.colors.normalColor) : UITheme.Fill;
    }

    // シーンに置いてある無地の板か（コードで作った点の板は入れない）
    static bool IsPlain(Sprite s)
    {
        if (s == null) return true;
        if (Pix.IsPix(s)) return false;
        string n = s.name;
        return n == "UISprite" || n == "Background" || n == "InputFieldBackground" || n == "UIMask";
    }
}

// 塗り直し済みの印
public class PaperSkinned : MonoBehaviour { }
