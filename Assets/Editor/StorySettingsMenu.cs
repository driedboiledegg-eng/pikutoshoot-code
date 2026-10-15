using UnityEditor;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ストーリー・敵の見た目の共通設定を、メニューから一発で開く
//
// Projectウィンドウはフォルダを先に並べるので、Resources 直下の設定ファイルは見つけにくい。
// 無い場合は作ってから開く。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class StorySettingsMenu
{
    [MenuItem("Tools/ストーリー/ストーリーの設定を開く（確認用の切り替えもここ）")]
    static void OpenStorySettings() => Open<StorySettings>("Assets/Resources/StorySettings.asset");

    [MenuItem("Tools/ストーリー/敵の見た目の設定を開く")]
    static void OpenEnemyVisualSettings() => Open<EnemyVisualSettings>("Assets/Resources/EnemyVisualSettings.asset");

    // ★ セーブデータを消して、最初（0章・初期装備）から遊べるようにする。プレイ中は使えない
    [MenuItem("Tools/ストーリー/セーブデータを削除（最初から遊ぶ）")]
    static void DeleteSaveData()
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog("セーブデータを削除", "プレイを止めてから実行してください。", "OK");
            return;
        }
        string path = System.IO.Path.Combine(Application.persistentDataPath, "savedata.json");
        if (!System.IO.File.Exists(path))
        {
            EditorUtility.DisplayDialog("セーブデータを削除", "セーブデータはありません。\n" + path, "OK");
            return;
        }
        if (!EditorUtility.DisplayDialog("セーブデータを削除",
                "セーブデータを削除します（元に戻せません）。\n" + path, "削除する", "やめる"))
            return;
        System.IO.File.Delete(path);
        Debug.Log("セーブデータを削除しました：" + path);
    }

    static void Open<T>(string path) where T : ScriptableObject
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            Debug.Log($"{path} が無かったので作成しました");
        }

        Selection.activeObject = asset;
        EditorGUIUtility.PingObject(asset);
    }
}
