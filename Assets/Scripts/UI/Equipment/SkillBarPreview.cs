using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 装備の変更（スキルのタブ）の窓：戦闘の画面の右下と同じ並びで、装備中のスキルを見せる
//   ★ 2026-12-26 戦闘の丸いボタンの並び（SkillHandLayout.Slot）に合わせて作り直した
//   ・ボタンは装備の順。1 番目がいちばん親指に近い角。自動・常時のスキルは、反対側に小さな四角
//   ・「装備中」の札をドラッグして入れ替えると、ここも同じ順に変わる
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class SkillBarPreview : MonoBehaviour
{
    const float AutoSize = 92f, Pad = 16f;
    RectTransform root;
    readonly List<GameObject> made = new List<GameObject>();

    public static SkillBarPreview Attach(RectTransform area)
    {
        if (area == null) return null;
        SkillBarPreview p = area.GetComponentInChildren<SkillBarPreview>(true);
        if (p != null) return p;
        RectTransform rt = UITheme.NewRect("SkillBarPreview", area);
        UITheme.Stretch(rt, 6f, 6f, 6f, 6f);
        p = rt.gameObject.AddComponent<SkillBarPreview>();
        p.root = rt;
        p.Refresh();
        return p;
    }

    void OnEnable() { Refresh(); }

    public void Refresh()
    {
        if (root == null || InventoryManager.Instance == null) return;
        foreach (GameObject g in made) if (g != null) Destroy(g);
        made.Clear();

        List<SkillInventoryItem> equipped = InventoryManager.Instance.SkillInventory.FindAll(i => i != null && i.isEquipped && i.skillData != null);
        equipped.Sort((a, b) => a.equipOrder.CompareTo(b.equipOrder));
        List<SkillData> buttons = new List<SkillData>(), autos = new List<SkillData>();
        foreach (SkillInventoryItem i in equipped)
        {
            if (SkillSlotManager.IsAutoOrPassive(i.skillData)) autos.Add(i.skillData);
            else if (!buttons.Contains(i.skillData)) buttons.Add(i.skillData);   // 同じスキルは戦闘でも 1 つにまとまる
        }

        // 空いた所も丸だけ見せる（5 個まで）。全部が窓に収まる大きさにする
        int slots = Mathf.Max(5, buttons.Count);
        Vector2 max = Vector2.zero;
        for (int i = 0; i < slots; i++) max = Vector2.Max(max, SkillHandLayout.Slot(i));
        float half = SkillHandLayout.ButtonSize * 0.5f, autoW = autos.Count > 0 ? AutoSize + 24f : 0f;
        float w = root.rect.width > 10f ? root.rect.width : 400f, h = root.rect.height > 10f ? root.rect.height : 300f;
        float k = Mathf.Min((w - Pad * 2f) / (max.x + half + autoW), (h - Pad * 2f) / (max.y + half));

        for (int i = 0; i < slots; i++)
        {
            RectTransform r = UITheme.NewRect("Slot", root);
            made.Add(r.gameObject);
            SkillHandLayout.PlaceCorner(r, SkillHandLayout.Slot(i) * k + new Vector2(Pad, Pad));
            r.sizeDelta = Vector2.one * SkillHandLayout.ButtonSize * k;
            if (i < buttons.Count) SkillButtonUI.Face(r, buttons[i]);
            else
            {
                Image empty = BattleSkin.Picture(r, BattleSkin.WhiteDisc, "Empty");
                empty.color = new Color(0f, 0f, 0f, 0.28f);
                UITheme.Stretch(empty.rectTransform, 8f * k, 8f * k, 8f * k, 8f * k);
            }
        }
        bool left = GameSettings.LeftHand;
        for (int i = 0; i < autos.Count; i++)
        {
            Image f = BattleSkin.Picture(root, BattleSkin.Board(23, 23), "Auto");
            made.Add(f.gameObject);
            RectTransform r = f.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(left ? 1f : 0f, 0f);
            float size = Mathf.Max(48f, AutoSize * k);
            r.sizeDelta = new Vector2(size, size);
            r.anchoredPosition = new Vector2(left ? -Pad : Pad, Pad + i * (size + 6f));
            Image icon = BattleSkin.Picture(r, autos[i].iconSprite, "Icon");
            icon.preserveAspect = true; icon.enabled = icon.sprite != null;
            float rim = size * 3f / 23f;   // 戦闘の印（AutoSkillBadge）と同じ
            UITheme.Stretch(icon.rectTransform, rim, rim, rim, rim);
        }
    }
}
