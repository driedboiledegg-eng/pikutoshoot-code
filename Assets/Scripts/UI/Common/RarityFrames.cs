using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

// ★ レア度ごとの枠の絵（2026-10-22、生成AIの素材。Assets/Resources/UI/SkillCard）
//   C＝旅人の木枠、R＝森の狩人、SR＝騎士の銀、SSR＝王家の魔術、UR＝聖なる遺物。
//   枠ごとに上の飾り（盾・冠・光輪・翼）の大きさが違うので、真ん中の暗い窓の位置（layout.json）を基準に、
//   どの枠でも窓が同じ所に来るように置く（RarityFrameFitter）。飾りはカードの外へはみ出してよい
public static class RarityFrames
{
    const string Folder = "UI/SkillCard/";
    static readonly string[] Names = { "frame_c", "frame_r", "frame_sr", "frame_ssr", "frame_ur" };

    [System.Serializable] class Entry { public float[] size; public float[] window; public float[] name; }

    public class Layout
    {
        public Rect window;   // 絵の中の窓（0〜1、左下が0）
        public Rect name;     // 名前を書く紙の帯（0〜1）
        public float aspect;  // 絵の 横÷縦
    }

    static readonly Dictionary<int, Sprite> sprites = new Dictionary<int, Sprite>();
    static Dictionary<string, Layout> layouts;
    static Sprite tagMP, tagHP, autoMark;

    public static Sprite Frame(int rarity)
    {
        rarity = Mathf.Clamp(rarity, 0, 4);
        if (!sprites.TryGetValue(rarity, out Sprite s) || s == null)
            sprites[rarity] = s = Resources.Load<Sprite>(Folder + Names[rarity]);
        return s;
    }

    public static Sprite TagMP => tagMP != null ? tagMP : (tagMP = Resources.Load<Sprite>(Folder + "tag_mp"));
    public static Sprite TagHP => tagHP != null ? tagHP : (tagHP = Resources.Load<Sprite>(Folder + "tag_hp"));
    public static Sprite AutoMark => autoMark != null ? autoMark : (autoMark = Resources.Load<Sprite>(Folder + "auto"));

    public static Layout LayoutFor(int rarity)
    {
        if (layouts == null) Load();
        layouts.TryGetValue(Names[Mathf.Clamp(rarity, 0, 4)], out Layout l);
        return l ?? new Layout { window = new Rect(0.19f, 0.31f, 0.63f, 0.51f), name = new Rect(0.19f, 0.05f, 0.63f, 0.25f), aspect = 1f };
    }

    static void Load()
    {
        layouts = new Dictionary<string, Layout>();
        TextAsset json = Resources.Load<TextAsset>(Folder + "layout");
        if (json == null) return;
        // JsonUtility は辞書を読めないので、名前ごとに取り出す
        foreach (string n in Names)
        {
            int i = json.text.IndexOf("\"" + n + "\"");
            if (i < 0) continue;
            int start = json.text.IndexOf('{', i), depth = 0, end = start;
            for (; end < json.text.Length; end++)
            {
                if (json.text[end] == '{') depth++;
                else if (json.text[end] == '}' && --depth == 0) break;
            }
            Entry e = JsonUtility.FromJson<Entry>(json.text.Substring(start, end - start + 1));
            if (e == null || e.window == null || e.window.Length < 4) continue;
            layouts[n] = new Layout
            {
                window = Rect.MinMaxRect(e.window[0], e.window[1], e.window[2], e.window[3]),
                name = Rect.MinMaxRect(e.name[0], e.name[1], e.name[2], e.name[3]),
                aspect = e.size[0] / Mathf.Max(1f, e.size[1]),
            };
        }
    }

    // 窓の位置（カードの中の 0〜1）。C の枠の窓に合わせる
    public static readonly Rect CardWindow = Rect.MinMaxRect(0.19f, 0.31f, 0.82f, 0.82f);

    // 子の位置を、絵の中の範囲（0〜1）に合わせる
    public static void AnchorTo(RectTransform rt, Rect r, float inset = 0f)
    {
        rt.anchorMin = new Vector2(r.xMin, r.yMin);
        rt.anchorMax = new Vector2(r.xMax, r.yMax);
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
    }
}
