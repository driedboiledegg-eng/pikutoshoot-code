using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 武器・スキル・アクセサリのタブを、左から「武器 → スキル → アクセサリ」に並べ直す（2026-10-29）
//   装備・強化の画面のタブはシーンに置いた位置のままで、アクセサリがスキルより前にある画面があった。
//   ボタンの押した時の呼び先（OnWeaponTabButton・OnSkillTabButton・OnAccessoryTabButton）で見分け、
//   今ある3つの場所（左から）に、決まった順で入れ直す。並べる部品（Layout Group）の中なら、兄弟の順を入れ替える
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class TabOrder
{
    static readonly string[] Methods = { "OnWeaponTabButton", "OnSkillTabButton", "OnAccessoryTabButton" };

    // root の中から呼び先で3つのタブを探して並べ直す（owner があれば、その部品を呼ぶボタンだけ）
    public static void Arrange(Transform root, Object owner = null)
    {
        if (root == null) return;
        RectTransform[] tabs = new RectTransform[3];
        foreach (Button b in root.GetComponentsInChildren<Button>(true))
        {
            for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++)
            {
                if (owner != null && b.onClick.GetPersistentTarget(i) != owner) continue;
                int k = System.Array.IndexOf(Methods, b.onClick.GetPersistentMethodName(i));
                if (k >= 0 && tabs[k] == null) tabs[k] = (RectTransform)b.transform;
            }
        }
        Arrange(tabs[0], tabs[1], tabs[2]);
    }

    public static void Arrange(Transform weapon, Transform skill, Transform accessory)
    {
        RectTransform[] tabs = { weapon as RectTransform, skill as RectTransform, accessory as RectTransform };
        foreach (RectTransform t in tabs) if (t == null) return;
        if (tabs[0].parent != tabs[1].parent || tabs[1].parent != tabs[2].parent) return;

        // 並べる部品の中なら、兄弟の順で決まる
        if (tabs[0].parent.GetComponent<HorizontalOrVerticalLayoutGroup>() != null || tabs[0].parent.GetComponent<GridLayoutGroup>() != null)
        {
            List<int> idx = new List<int> { tabs[0].GetSiblingIndex(), tabs[1].GetSiblingIndex(), tabs[2].GetSiblingIndex() };
            idx.Sort();
            for (int i = 0; i < 3; i++) tabs[i].SetSiblingIndex(idx[i]);
            return;
        }

        // 今の場所を、左から順に集める
        var places = new List<(Vector2 min, Vector2 max, Vector2 pivot, Vector2 pos, Vector2 size, float x)>();
        foreach (RectTransform t in tabs)
        {
            Vector3[] c = new Vector3[4];
            t.GetWorldCorners(c);
            places.Add((t.anchorMin, t.anchorMax, t.pivot, t.anchoredPosition, t.sizeDelta, c[0].x));
        }
        places.Sort((a, b) => a.x.CompareTo(b.x));
        for (int i = 0; i < 3; i++)
        {
            var p = places[i];
            tabs[i].anchorMin = p.min; tabs[i].anchorMax = p.max; tabs[i].pivot = p.pivot;
            tabs[i].anchoredPosition = p.pos; tabs[i].sizeDelta = p.size;
        }
    }
}
