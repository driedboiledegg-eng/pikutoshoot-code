using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ★ 敵の札。ステージ詳細の「出現する敵」と、図鑑の一覧で共通に使う
//   左の窓に敵の絵、右に名前と一言（数など）、右上に脅威の段階の小さな板。
//   ★ 2026-11-27 絵の札をやめて、コードで描く紺の板にした。縁の色が脅威（C・D＝青灰、B＝水色、A＝赤、S＝金）。
//     まだ会っていない敵は、くぼんだ暗い板に「？？？」
public static class EnemyRecordCard
{
    public const float Aspect = 124f / 46f;   // 横÷縦

    // 脅威ごとの色（縁と、右上の板）
    public static Color ClassColor(EnemyClass? c)
    {
        switch (c)
        {
            case EnemyClass.SSS:
            case EnemyClass.S: return UITheme.Gold;
            case EnemyClass.A: return UITheme.Danger;
            case EnemyClass.B: return UITheme.Cyan;
            default: return UITheme.Panel;
        }
    }

    // 札の中の置き場所（札に対する割合）。窓は正方形に近く、名前は上の段、一言は下の段
    static readonly Rect Window = Rect.MinMaxRect(0.035f, 0.1f, 0.332f, 0.9f);
    static readonly Rect NameBox = Rect.MinMaxRect(0.37f, 0.5f, 0.82f, 0.9f);
    static readonly Rect NoteBox = Rect.MinMaxRect(0.37f, 0.12f, 0.96f, 0.47f);
    static readonly Rect ThreatBox = Rect.MinMaxRect(0.84f, 0.54f, 0.965f, 0.9f);

    public static GameObject Create(Transform parent, EncyclopediaDatabase.EnemyEntry entry, bool known, string note)
    {
        EnemyClass? cls = entry != null && entry.profile != null ? entry.profile.enemyClass : (EnemyClass?)null;
        if (cls == null && entry != null && entry.isBoss) cls = EnemyClass.A;
        Color rim = known ? ClassColor(cls) : UITheme.PanelSunken;

        RectTransform root = UITheme.NewRect("EnemyCard", parent);
        Image card = root.gameObject.AddComponent<Image>();
        Pix.Apply(card, known ? Pix.Shape.Frame : Pix.Shape.Well, rim);
        PixFit.Add(card);
        card.raycastTarget = false;

        // 絵の窓（くぼみ）
        Image window = Pix.Box(root, Pix.Shape.Well, known ? UITheme.PanelSunken : UITheme.Line, "Window");
        PixFit.Add(window);
        Anchor(window.rectTransform, Window, 0f);

        // 絵（物語仕様の敵は、戦闘中と同じ紫の濃淡で正体の色を隠す）
        if (known && entry.icon != null)
        {
            Image icon = UIArt.Icon(root, entry.icon, "Icon");
            StoryIcon.Apply(icon, StoryText.GetMonsterTone(entry.profile, EncyclopediaDatabase.GetKills(entry)));
            Anchor(icon.rectTransform, Window, 0.12f);
        }
        else
        {
            TextMeshProUGUI q = UITheme.NewText(root, "？", 40f, UITheme.Dim, TextAlignmentOptions.Center, "Unknown");
            q.enableAutoSizing = true; q.fontSizeMin = 16f; q.fontSizeMax = 44f;
            q.raycastTarget = false;
            Anchor(q.rectTransform, Window, 0.1f);
        }

        // 名前（「脅威C 鴉」の「脅威C」は右上の板で見せるので、名前だけ）
        string name = known ? entry.displayName : "？？？";
        if (known && name.StartsWith("脅威") && name.Length > 4 && (name[3] == ' ' || name[3] == '　')) name = name.Substring(4);
        TextMeshProUGUI n = UITheme.NewText(root, name, 30f, known ? UITheme.Text : UITheme.Dim, TextAlignmentOptions.Left, "Name");
        n.fontStyle = FontStyles.Bold;
        n.enableAutoSizing = true; n.fontSizeMin = 16f; n.fontSizeMax = UITheme.Readable(30f);
        n.textWrappingMode = TextWrappingModes.NoWrap;
        n.overflowMode = TextOverflowModes.Ellipsis;
        n.alignment = TextAlignmentOptions.MidlineLeft;
        n.margin = Vector4.zero;
        n.raycastTarget = false;
        bool threat = known && cls != null;
        Anchor(n.rectTransform, threat ? NameBox : Rect.MinMaxRect(NameBox.xMin, NameBox.yMin, NoteBox.xMax, NameBox.yMax), 0f);

        TextMeshProUGUI t = UITheme.NewText(root, note ?? "", 26f, UITheme.SubText, TextAlignmentOptions.Left, "Note");
        t.enableAutoSizing = true; t.fontSizeMin = 14f; t.fontSizeMax = UITheme.Readable(26f);
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Ellipsis;
        t.alignment = TextAlignmentOptions.MidlineLeft;
        t.margin = Vector4.zero;
        t.raycastTarget = false;
        Anchor(t.rectTransform, NoteBox, 0f);

        // 脅威の段階（右上の小さな板。色＝段階）
        if (threat)
        {
            Color plate = ClassColor(cls);
            bool strong = cls != null && Threat.IsStrong(cls.Value);
            Image st = Pix.Box(root, Pix.Shape.Flat, strong ? plate : UITheme.Line, "Threat");
            Anchor(st.rectTransform, ThreatBox, 0f);
            TextMeshProUGUI letter = UITheme.NewText(st.rectTransform, cls.Value.ToString(), 28f,
                strong ? UITheme.Readable(UITheme.LightText, plate) : UITheme.SubText, TextAlignmentOptions.Center, "Letter");
            letter.fontStyle = FontStyles.Bold;
            letter.enableAutoSizing = true; letter.fontSizeMin = 12f; letter.fontSizeMax = UITheme.Readable(30f);
            letter.raycastTarget = false;
            UITheme.Inset(letter.rectTransform, 2f, 2f, 2f, 2f);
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
