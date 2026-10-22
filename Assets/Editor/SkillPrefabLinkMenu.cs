using UnityEditor;
using UnityEngine;

// ★ スキルデータ（SkillData）に、スキル本体の Prefab（SkillData.skillPrefab）を結び付ける。
//   プレイヤーも敵も、この Prefab を使ってスキルを使う（2026-10-21 統一）。
//   新しいスキルを作った時や、結び付けが外れた時に使う
public static class SkillPrefabLinkMenu
{
    const string PrefabFolder = "Assets/Prefab/SkillPrefab";

    [MenuItem("Tools/スキル/スキルデータに本体のPrefabを結び付ける")]
    public static void LinkAll()
    {
        int linked = 0, missing = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:SkillData"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            SkillData data = AssetDatabase.LoadAssetAtPath<SkillData>(path);
            if (data == null || data.skillPrefab != null) continue;

            // スキルの種類と同じ名前の Prefab（例：Fireball → FireballSkill.prefab）
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                $"{PrefabFolder}/{data.skillType}Skill.prefab");
            if (prefab == null || prefab.GetComponent<SkillBase>() == null)
            {
                Debug.LogWarning($"スキル本体のPrefabが見つかりません：{data.skillName}（{data.skillType}）");
                missing++;
                continue;
            }

            data.skillPrefab = prefab;
            EditorUtility.SetDirty(data);
            linked++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"スキルデータの結び付け：{linked}件（見つからない：{missing}件）");
    }
}
