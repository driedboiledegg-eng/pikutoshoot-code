using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ビルド画面の絵（2026-11-04、Assets/Resources/UI/Build。docs/ui_prompts_build.txt で生成）
//   絵が無い時は何もしない（コードで描いた面のまま）ので、絵を消しても画面は壊れない
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class BuildArt
{
    public static Sprite Get(string name) => UIArt.Get("Build/" + name);

    // 面に絵を貼る（9スライス）。border は .meta に無い時だけ使う（左・下・右・上）
    public static bool Apply(Image img, string name, float ppuMul = 1f, Vector4? border = null, bool sliced = true)
    {
        if (img == null) return false;
        Sprite s = Get(name);
        if (s == null) return false;
        if (sliced && border != null && s.border == Vector4.zero)
        {
            // .meta に境目が入っていない（Unity が作り直した）時は、ここで切る
            Sprite cut = Sprite.Create(s.texture, s.rect, new Vector2(0.5f, 0.5f), s.pixelsPerUnit, 0, SpriteMeshType.FullRect, border.Value);
            cut.name = s.name;
            s = cut;
        }
        img.sprite = s;
        img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        img.preserveAspect = !sliced;
        img.pixelsPerUnitMultiplier = ppuMul;
        img.color = Color.white;
        return true;
    }

    // 押すと別の絵になるボタン（封蝋の「保存」）
    public static bool SwapButton(Button b, string normal, string pressed)
    {
        if (b == null) return false;
        Image img = b.targetGraphic as Image;
        if (!Apply(img, normal, 1f, null, false)) return false;
        Sprite p = Get(pressed);
        if (p != null)
        {
            b.transition = Selectable.Transition.SpriteSwap;
            SpriteState st = b.spriteState;
            st.pressedSprite = p; st.highlightedSprite = img.sprite; st.selectedSprite = img.sprite;
            b.spriteState = st;
        }
        return true;
    }

    // 刻印の玉：色から近い玉を選ぶ（赤・橙・青・紫。空＝枠だけ）
    public static Sprite Gem(Color c, bool empty)
    {
        if (empty) return Get("gem_empty");
        Color.RGBToHSV(c, out float h, out float s, out float v);
        string n;
        if (s < 0.25f) n = "gem_blue";
        else if (h < 0.04f || h >= 0.92f) n = "gem_red";
        else if (h < 0.17f) n = "gem_orange";
        else if (h < 0.72f) n = "gem_blue";
        else n = "gem_purple";
        return Get(n);
    }
}
