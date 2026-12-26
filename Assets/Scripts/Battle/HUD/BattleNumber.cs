using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ドットの数字（2026-12-26）。板や棒と同じ大きさのドットで描く。文字は 0〜9 と「/」「.」「%」「×」
//   置いた四角の中で、右・左・中央にそろえる。縦は中央
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class BattleNumber : MonoBehaviour
{
    readonly List<Image> glyphs = new List<Image>();
    string text = null;
    bool small;
    float align;   // 0＝左、0.5＝中央、1＝右
    Color tint = BattleSkin.Text;

    public static BattleNumber Create(Transform parent, bool small, float align, string name = "Number")
    {
        BattleNumber n = UITheme.NewRect(name, parent).gameObject.AddComponent<BattleNumber>();
        n.small = small; n.align = align;
        return n;
    }

    public RectTransform Rect => (RectTransform)transform;

    public Color Tint
    {
        set { if (tint == value) return; tint = value; foreach (Image g in glyphs) g.color = value; }
    }

    public void Set(string s)
    {
        if (s == text) return;
        text = s;
        float total = 0f;
        for (int i = 0; i < s.Length; i++) total += Width(s[i]);
        float x = -total * align;
        for (int i = 0; i < s.Length || i < glyphs.Count; i++)
        {
            if (i >= glyphs.Count)
            {
                glyphs.Add(BattleSkin.Picture(transform, null, "Glyph"));
                glyphs[i].color = tint;
            }
            Image g = glyphs[i];
            g.enabled = i < s.Length;
            if (!g.enabled) continue;
            Sprite sp = BattleSkin.Glyph(s[i], small);
            g.sprite = sp;
            RectTransform r = g.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(align, 0.5f);
            r.pivot = new Vector2(0f, 0.5f);
            r.sizeDelta = sp.rect.size * BattleSkin.Dot;
            r.anchoredPosition = new Vector2(x, 0f);
            x += Width(s[i]);
        }
    }

    // ふち 1 ドットは隣と重ねる
    float Width(char c) => (BattleSkin.Glyph(c, small).rect.width - 1f) * BattleSkin.Dot;
}
