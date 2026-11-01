using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ★ 敵の札（2026-10-23、UI/Enemy）。ステージ詳細の「出現する敵」と、図鑑の一覧で共通に使う
//   左の窓に敵の絵、右に名前と一言（数など）、右上に朱の判子で脅威の段階。
//   枠は脅威で変わる（C・D＝紙、B＝木と鋲、A＝赤い革と爪、S＝黒い鉄と髑髏）。まだ会っていない敵は封をした札
public static class EnemyRecordCard
{
    public const float Aspect = 124f / 46f;   // 横÷縦

    // ★ 2026-11-01 名前・一言は、札の絵の罫線の間に入れる（以前は罫線をまたいで、文字が線とずれて見えた）
    //   nameY・noteY：その行の下と上（下から0〜1）。絵ごとに罫線の高さが違う
    struct Layout { public string sprite; public Rect window; public Vector2 nameY, noteY; }
    static Layout For(EnemyClass? c, bool known)
    {
        if (!known) return new Layout { sprite = "Enemy/enemy_unknown", window = Rect.MinMaxRect(0.09f, 0.2f, 0.31f, 0.8f), nameY = new Vector2(0.36f, 0.84f), noteY = new Vector2(0.19f, 0.31f) };
        switch (c)
        {
            case EnemyClass.S: return new Layout { sprite = "Enemy/enemy_s", window = Rect.MinMaxRect(0.09f, 0.241f, 0.301f, 0.741f), nameY = new Vector2(0.53f, 0.77f), noteY = new Vector2(0.22f, 0.49f) };
            case EnemyClass.A: return new Layout { sprite = "Enemy/enemy_a", window = Rect.MinMaxRect(0.1f, 0.208f, 0.308f, 0.792f), nameY = new Vector2(0.55f, 0.84f), noteY = new Vector2(0.34f, 0.515f) };
            case EnemyClass.B: return new Layout { sprite = "Enemy/enemy_b", window = Rect.MinMaxRect(0.094f, 0.213f, 0.305f, 0.787f), nameY = new Vector2(0.56f, 0.83f), noteY = new Vector2(0.345f, 0.525f) };
            default: return new Layout { sprite = "Enemy/enemy_c", window = Rect.MinMaxRect(0.081f, 0.196f, 0.306f, 0.804f), nameY = new Vector2(0.57f, 0.85f), noteY = new Vector2(0.35f, 0.535f) };
        }
    }

    public static GameObject Create(Transform parent, EncyclopediaDatabase.EnemyEntry entry, bool known, string note)
    {
        EnemyClass? cls = entry != null && entry.profile != null ? entry.profile.enemyClass : (EnemyClass?)null;
        if (cls == null && entry != null && entry.isBoss) cls = EnemyClass.A;
        Layout l = For(cls, known);

        RectTransform root = UITheme.NewRect("EnemyCard", parent);
        Image card = root.gameObject.AddComponent<Image>();
        card.sprite = UIArt.Get(l.sprite);
        card.type = Image.Type.Simple;
        card.preserveAspect = false;
        card.raycastTarget = false;

        // 絵（物語仕様の敵は、戦闘中と同じ紫の濃淡で正体の色を隠す）
        if (known && entry.icon != null)
        {
            Image icon = UIArt.Icon(root, entry.icon, "Icon");
            StoryIcon.Apply(icon, StoryText.GetMonsterTone(entry.profile, EncyclopediaDatabase.GetKills(entry)));
            Anchor(icon.rectTransform, l.window, 0.08f);
        }

        // 名前（「脅威C 鴉」の「脅威C」は判子で見せるので、名前だけ）
        string name = known ? entry.displayName : "？？？";
        if (known && name.StartsWith("脅威") && name.Length > 4 && (name[3] == ' ' || name[3] == '　')) name = name.Substring(4);
        TextMeshProUGUI n = UITheme.NewText(root, name, 30f, new Color(0.22f, 0.12f, 0.06f), TextAlignmentOptions.Left, "Name");
        n.fontStyle = FontStyles.Bold;
        n.enableAutoSizing = true; n.fontSizeMin = 16f; n.fontSizeMax = 30f;
        n.textWrappingMode = TextWrappingModes.NoWrap;
        n.overflowMode = TextOverflowModes.Ellipsis;
        n.alignment = TextAlignmentOptions.BottomLeft;   // 罫線の上に乗るように
        n.margin = Vector4.zero;
        Anchor(n.rectTransform, Rect.MinMaxRect(0.36f, l.nameY.x, 0.8f, l.nameY.y), 0f);

        TextMeshProUGUI t = UITheme.NewText(root, note ?? "", 26f, new Color(0.45f, 0.28f, 0.12f), TextAlignmentOptions.Left, "Note");
        t.enableAutoSizing = true; t.fontSizeMin = 14f; t.fontSizeMax = 26f;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.alignment = TextAlignmentOptions.BottomLeft;
        t.margin = Vector4.zero;
        Anchor(t.rectTransform, Rect.MinMaxRect(0.36f, l.noteY.x, 0.9f, l.noteY.y), 0f);

        // 脅威の判子（右上）
        Sprite stamp = UIArt.Get("Enemy/threat_stamp");
        if (known && cls != null && stamp != null)
        {
            Image st = UIArt.Icon(root, stamp, "Threat");
            st.color = StageDocument.Ink;
            Anchor(st.rectTransform, Rect.MinMaxRect(0.8f, 0.42f, 0.96f, 0.96f), 0f);
            st.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -10f);
            TextMeshProUGUI letter = UITheme.NewText(st.rectTransform, cls.Value.ToString(), 28f, StageDocument.Ink, TextAlignmentOptions.Center, "Letter");
            letter.fontStyle = FontStyles.Bold;
            letter.enableAutoSizing = true; letter.fontSizeMin = 12f; letter.fontSizeMax = 30f;
            UITheme.Inset(letter.rectTransform, 4f, 4f, 4f, 4f);
        }
        return root.gameObject;
    }

    static void Anchor(RectTransform rt, Rect r, float inset)
    {
        float ix = (r.xMax - r.xMin) * inset, iy = (r.yMax - r.yMin) * inset;
        rt.anchorMin = new Vector2(r.xMin + ix, r.yMin + iy);
        rt.anchorMax = new Vector2(r.xMax - ix, r.yMax - iy);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
