using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 装備の変更（スキルのタブ）の左上の窓：ステージの下の専用エリアと同じ並びで、装備中のスキルを見せる（2026-11-03）
//   ・カードは装備の順（equipOrder）に左から。並べ方は設定の「使ったスキル」に合わせる
//       「そのまま」：木の受け皿に乗る。5枚までは1段、6枚からは2段（SkillHandLayout.PlaceFixed と同じ式）
//       それ以外：1段に左から並び、はみ出した分は右の端に重なる（SkillHandLayout と同じ式。送りは0）
//   ・自動・常時のスキルはカードにならず、右上に小さな印（ステージの HP のバーの右の列と同じ）
//   ・右上の「装備中」の札をドラッグして入れ替えると、ここも同じ順に変わる
//   ステージの画面（1080 幅）をこの窓の幅に縮めて描く
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class SkillBarPreview : MonoBehaviour
{
    const float BattleWidth = 1080f;   // ステージの画面の幅（単位）
    const float CardSize = 330f, Gap = 12f, StackStep = 0.1f;   // SkillHandLayout の値
    const int MaxPerRow = 5;
    const float AutoSize = 96f;        // HPBarUI.AutoSize

    RectTransform root, cardArea, autoRow;
    TextMeshProUGUI hint;
    readonly List<GameObject> made = new List<GameObject>();
    static Sprite socketSprite;

    public static SkillBarPreview Attach(RectTransform area)
    {
        if (area == null) return null;
        SkillBarPreview p = area.GetComponentInChildren<SkillBarPreview>(true);
        if (p != null) return p;
        RectTransform rt = UITheme.NewRect("SkillBarPreview", area);
        UITheme.Stretch(rt, 6f, 6f, 6f, 6f);
        p = rt.gameObject.AddComponent<SkillBarPreview>();
        p.root = rt;
        p.Build();
        return p;
    }

    void Build()
    {
        // 自動・常時の印の列（右上）
        autoRow = UITheme.NewRect("AutoRow", root);
        autoRow.anchorMin = autoRow.anchorMax = new Vector2(1f, 1f);
        autoRow.pivot = new Vector2(1f, 1f);
        autoRow.anchoredPosition = new Vector2(-10f, -40f);
        HorizontalLayoutGroup h = autoRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 4f; h.childAlignment = TextAnchor.MiddleRight;
        h.childControlWidth = h.childControlHeight = false;
        h.childForceExpandWidth = h.childForceExpandHeight = false;
        TextMeshProUGUI autoLabel = UITheme.NewText(root, "自動・常時", 18f, SkillFx.A(UITheme.LightText, 0.7f), TextAlignmentOptions.TopRight, "AutoLabel");
        UITheme.PlaceTopRight(autoLabel.rectTransform, 10f, 10f, 200f, 28f);

        // カードの列（下）
        cardArea = UITheme.NewRect("Cards", root);
        cardArea.anchorMin = new Vector2(0f, 0f); cardArea.anchorMax = new Vector2(1f, 0f);
        cardArea.pivot = new Vector2(0.5f, 0f);
        cardArea.anchoredPosition = new Vector2(0f, 34f);
        cardArea.sizeDelta = new Vector2(0f, 200f);

        hint = UITheme.NewText(root, "ステージでの並び。右の札をドラッグで入れ替え", 18f, SkillFx.A(UITheme.LightText, 0.7f), TextAlignmentOptions.Bottom, "Hint");
        UITheme.Stretch(hint.rectTransform, 8f, 8f, 8f, 8f);
    }

    void OnEnable() { Refresh(); }

    public void Refresh()
    {
        if (root == null || InventoryManager.Instance == null) return;
        foreach (GameObject g in made) if (g != null) Destroy(g);
        made.Clear();

        List<SkillInventoryItem> equipped = InventoryManager.Instance.SkillInventory.FindAll(i => i != null && i.isEquipped && i.skillData != null);
        equipped.Sort((a, b) => a.equipOrder.CompareTo(b.equipOrder));
        List<SkillInventoryItem> cards = new List<SkillInventoryItem>(), autos = new List<SkillInventoryItem>();
        foreach (SkillInventoryItem i in equipped) (SkillSlotManager.IsAutoOrPassive(i.skillData) ? autos : cards).Add(i);

        float width = root.rect.width;
        if (width < 10f) width = 400f;
        float s = (width - 8f) / BattleWidth;   // ステージの単位 → この窓の単位
        // ★ 2026-11-04 低い窓（ビルドの画面）では高さにも合わせる
        float height = root.rect.height;
        if (height > 10f)
        {
            int rowsGuess = GameSettings.CooldownPlacement == 1 && cards.Count > MaxPerRow ? 2 : 1;
            float maxCard = (height - 64f - (rowsGuess - 1) * Gap * s) / rowsGuess;
            if (maxCard > 10f) s = Mathf.Min(s, maxCard / CardSize);
        }

        // 自動・常時：右上に小さく（ステージと同じ比率だと小さすぎるので、下限 56）
        float autoSize = Mathf.Max(56f, AutoSize * s);
        autoRow.sizeDelta = new Vector2(autoSize * Mathf.Max(1, autos.Count) + 4f * Mathf.Max(0, autos.Count - 1), autoSize);
        foreach (SkillInventoryItem a in autos)
        {
            GameObject g = SkillFrameCard.Create(autoRow, a.skillData.iconSprite, a.skillData.skillName, a.skillData.rarity, true, null);
            ((RectTransform)g.transform).sizeDelta = new Vector2(autoSize, autoSize);
            made.Add(g);
        }

        int n = cards.Count;
        if (n == 0)
        {
            TextMeshProUGUI none = UITheme.NewText(cardArea, "カードになるスキルが無い", 20f, SkillFx.A(UITheme.LightText, 0.6f), TextAlignmentOptions.Center, "None");
            UITheme.Stretch(none.rectTransform);
            made.Add(none.gameObject);
            return;
        }

        bool fixedPlace = GameSettings.CooldownPlacement == 1;
        float barWidth = width - 8f;
        if (fixedPlace)
        {
            // 「そのまま」：受け皿に乗せる。SkillHandLayout.PlaceFixed と同じ式
            int rows = n > MaxPerRow ? 2 : 1;
            int perRow = rows == 1 ? MaxPerRow : Mathf.Max(4, Mathf.CeilToInt(n / 2f));
            int slots = rows * perRow;
            float gap = Gap * s;
            float size = Mathf.Min(CardSize * s, (barWidth - gap * (perRow + 1)) / perRow);
            float rowWidth = perRow * size + (perRow - 1) * gap;
            cardArea.sizeDelta = new Vector2(0f, rows * size + (rows - 1) * gap + 30f);
            if (socketSprite == null) socketSprite = UIArt.Get("HUD/Console/card_socket");
            for (int i = 0; i < slots; i++)
            {
                Vector2 p = SlotPos(i, perRow, rows, size, gap, barWidth, rowWidth);
                if (socketSprite != null)
                {
                    Image so = UIArt.Icon(cardArea, socketSprite, "Socket");
                    so.preserveAspect = false; so.raycastTarget = false;
                    PlaceAt(so.rectTransform, p, size * 1.08f);
                    made.Add(so.gameObject);
                }
            }
            for (int i = 0; i < n; i++)
            {
                GameObject g = Card(cards[i]);
                PlaceAt((RectTransform)g.transform, SlotPos(i, perRow, rows, size, gap, barWidth, rowWidth), size * 0.94f);
            }
        }
        else
        {
            // 1段の帯：左から。はみ出した分は右の端に重なる（SkillHandLayout と同じ式、送りは0）
            float gap = Gap * s, big = CardSize * s;
            float view = Mathf.Max(big, barWidth - gap);
            float maxLeft = view - big, step = big * StackStep;
            float y = big / 2f + 14f;
            cardArea.sizeDelta = new Vector2(0f, big + 30f);
            bool freeScroll = GameSettings.HandFreeScroll;
            for (int i = 0; i < n; i++)
            {
                float left = gap + i * (big + gap);
                if (!freeScroll && left > maxLeft) left = maxLeft + (left - maxLeft) / (big + gap) * step;
                if (!freeScroll) left = Mathf.Min(left, maxLeft + step * 3f);
                GameObject g = Card(cards[i]);
                PlaceAt((RectTransform)g.transform, new Vector2(left + big / 2f, y), big);
            }
        }
    }

    GameObject Card(SkillInventoryItem item)
    {
        GameObject g = SkillFrameCard.Create(cardArea, item.skillData.iconSprite, item.skillData.skillName, item.skillData.rarity, true, null);
        made.Add(g);
        return g;
    }

    static Vector2 SlotPos(int i, int perRow, int rows, float size, float gap, float width, float rowWidth)
    {
        int row = i / perRow, col = i % perRow;
        float x = (width - rowWidth) / 2f + col * (size + gap) + size / 2f + 4f;
        float y = 14f + size / 2f + (rows - 1 - row) * (size + gap);
        return new Vector2(x, y);
    }

    static void PlaceAt(RectTransform rt, Vector2 pos, float size)
    {
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(size, size);
    }
}
