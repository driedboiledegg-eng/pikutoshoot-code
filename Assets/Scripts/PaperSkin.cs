using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ★ シーンに作ってある古い画面（装備の変更・強化・ポーズなど）を、表示する時に「古い紙」の見た目に塗り直す（2026-10-22）
//   シーンを直接書き換えると崩れやすいので、開いた時にコードで整える。
//   ・ただの四角（絵の無い Image）→ 大きい物は古い紙、小さい物は紙の札
//   ・ボタン → 紙の札（赤・橙っぽかった物は封蝋の赤、選ぶタブは選ばれている時に金色）
//   ・文字 → 墨色（暗い札の上は明るい色）
//   ・アイコン・武器の絵など、絵の入った Image はそのまま
public static class PaperSkin
{
    // 何度呼んでもよい（一度塗った物は飛ばす）
    public static void Apply(GameObject root, bool rootIsPage = true)
    {
        if (root == null) return;

        foreach (Image img in root.GetComponentsInChildren<Image>(true))
        {
            if (img == null || img.GetComponent<PaperSkinned>() != null) continue;
            if (!IsPlain(img.sprite)) continue;            // 絵（アイコンなど）は触らない
            if (img.color.a < 0.05f) continue;             // 透明な当たり判定などはそのまま
            if (img.GetComponentInParent<ItemCardView>(true) != null) continue; // カードは自分で整える（★ 隠れているカードも。2026-10-25：隠れた強化台のカードの絵が「札」に塗られて伸びていた）
            img.gameObject.AddComponent<PaperSkinned>();

            Button button = img.GetComponent<Button>();
            if (button != null && button.targetGraphic == img)
            {
                SkinButton(button, img);
                continue;
            }
            if (img.GetComponentInParent<Scrollbar>() != null)
            {
                img.sprite = PaperSprites.Tag; img.type = Image.Type.Sliced;
                img.color = UITheme.Line;
                continue;
            }
            Rect r = ((RectTransform)img.transform).rect;
            bool page = (img.gameObject == root && rootIsPage) || r.width * r.height > 300f * 300f;
            img.sprite = page ? PaperSprites.Parchment : PaperSprites.Tag;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = page ? 1.3f : 1f;
            img.color = page ? UITheme.Panel : UITheme.PanelSunken;
        }

        foreach (TextMeshProUGUI t in root.GetComponentsInChildren<TextMeshProUGUI>(true))
            SkinText(t);
        foreach (Text t in root.GetComponentsInChildren<Text>(true))
            t.color = OnDark(t.transform) ? UITheme.LightText : UITheme.Text;
    }

    static void SkinButton(Button button, Image img)
    {
        Color orig = img.color * button.colors.normalColor;
        Color.RGBToHSV(orig, out float h, out float sat, out float v);
        bool strong = sat > 0.45f && v > 0.35f && (h < 0.12f || h > 0.92f);   // 赤・橙 → 決めるボタン
        Color bg = strong ? UITheme.Accent : UITheme.PanelRaised;

        img.sprite = PaperSprites.Tag;
        img.type = Image.Type.Sliced;
        img.color = Color.white;
        // ★ 共通の部品のボタン（2026-10-23）があれば、それを使う（色は絵のまま）
        Sprite kit = UIArt.Get(strong ? "Kit/btn_primary" : "Kit/btn_normal");
        if (kit != null && !button.name.Contains("Tab"))
        {
            img.sprite = kit;
            img.pixelsPerUnitMultiplier = 0.22f;
            bg = Color.white;
        }
        button.transition = Selectable.Transition.ColorTint;
        ColorBlock c = button.colors;
        c.normalColor = bg;
        c.highlightedColor = UITheme.Lighten(bg, bg == Color.white ? -0.03f : 0.06f);
        c.pressedColor = UITheme.Lighten(bg, -0.12f);
        c.selectedColor = bg;
        // タブ（選ばれている時は押せなくしている）は、選ばれている時に金色にする
        c.disabledColor = button.name.Contains("Tab") ? UITheme.Gold : UITheme.Disabled;
        c.colorMultiplier = 1f;
        button.colors = c;
    }

    static void SkinText(TextMeshProUGUI t)
    {
        if (t == null) return;
        if (GameFonts.Japanese != null) t.font = GameFonts.Japanese;
        t.fontStyle &= ~FontStyles.Bold;
        bool dark = OnDark(t.transform);
        // 色の付いた強調（赤い警告など）は残す。白・灰色・黒っぽい文字だけ墨色に
        Color.RGBToHSV(t.color, out _, out float sat, out _);
        if (sat < 0.3f || dark) t.color = dark ? UITheme.LightText : UITheme.Text;
    }

    // 暗い札（封蝋の赤など）の上の文字か
    static bool OnDark(Transform t)
    {
        Button b = t.GetComponentInParent<Button>();
        if (b == null) return false;
        return UITheme.Brightness(b.colors.normalColor) < 0.45f;
    }

    // 絵の無い、ただの四角か（Unity の標準の四角・コードで作った角丸・紙）
    static bool IsPlain(Sprite s)
    {
        if (s == null) return true;
        if (s == GeneratedSprites.RoundedRect || s == PaperSprites.Parchment || s == PaperSprites.Tag) return true;
        string n = s.name;
        return n == "UISprite" || n == "Background" || n == "InputFieldBackground" || n == "UIMask";
    }
}

// 塗り直し済みの印
public class PaperSkinned : MonoBehaviour { }
