using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ タブを切り替えた時に、開いている上乗せの画面を閉じる（2026-11-01）
//   以前は、装備の変更で武器の詳細を開いたまま「スキル」のタブへ移ると、武器の詳細が残っていた
//   CloseDetails：詳細（武器・スキル・アクセサリ）と、その上の小さな画面（刻印の付け替え・合成の材料・まとめて強化・ビルド・長押しの吹き出し）
//   使う所：下のタブ（HomeSceneManager）、装備の変更・強化・図鑑の中のタブ
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class OpenPopups
{
    public static void CloseDetails()
    {
        foreach (WeaponDetailPanelUI p in Object.FindObjectsOfType<WeaponDetailPanelUI>(true))
            if (p.detailPanel != null && p.detailPanel.activeSelf) p.CloseDetail();
        foreach (SkillDetailPanelUI p in Object.FindObjectsOfType<SkillDetailPanelUI>(true))
            if (p.gameObject.activeSelf) p.gameObject.SetActive(false);
        foreach (AccessoryDetailPanelUI p in Object.FindObjectsOfType<AccessoryDetailPanelUI>(true))
            if (p.gameObject.activeSelf) p.gameObject.SetActive(false);
        EngravePicker.Close();
        foreach (SynthesisPicker p in Object.FindObjectsOfType<SynthesisPicker>(true))
            if (p != null) Object.Destroy(p.gameObject);
        foreach (BuildPanelUI p in Object.FindObjectsOfType<BuildPanelUI>(true))
            if (p != null && p.gameObject.activeSelf) p.gameObject.SetActive(false);
        DestroyNamed("BulkUpgradeDialog");
        DestroyNamed("ItemFilterSheet");   // 一覧の絞り込みの紙（ItemSortBar）
        DestroyNamed("LongPressTip");
    }

    // コードで作った画面（部品の型が無い物）を名前で探して消す
    static void DestroyNamed(string name)
    {
        foreach (Canvas c in Object.FindObjectsOfType<Canvas>())
        {
            if (c == null || !c.isRootCanvas) continue;
            for (int i = c.transform.childCount - 1; i >= 0; i--)
            {
                Transform t = c.transform.GetChild(i);
                if (t.name == name) Object.Destroy(t.gameObject);
            }
        }
    }
}
