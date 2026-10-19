using UnityEditor;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 武器のプレビューの設定（Resources/WeaponPreviewSettings.asset）が無ければ、エディタを開いた時に自動で作る
//   戦闘と同じ武器の部品と、プレイヤーの絵（クリスタル）を入れる。中身は後から Inspector で変えてよい
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
[InitializeOnLoad]
public static class WeaponPreviewSettingsSetup
{
    const string AssetPath = "Assets/Resources/WeaponPreviewSettings.asset";
    const string MeleePrefab = "Assets/Prefab/Weapons/MeleeWeapon.prefab";
    const string RangedPrefab = "Assets/Prefab/Weapons/bowWeapon.prefab";
    const string LaserPrefab = "Assets/Prefab/Weapons/InstantLaserWeaponPrefab.prefab";
    const string PlayerTexture = "Assets/Image/UI/クリスタル.PNG";
    const string PlayerSpriteName = "クリスタル_0";

    static WeaponPreviewSettingsSetup()
    {
        EditorApplication.delayCall += EnsureAsset;
    }

    static void EnsureAsset()
    {
        if (AssetDatabase.LoadAssetAtPath<WeaponPreviewSettings>(AssetPath) != null) return;

        WeaponPreviewSettings settings = ScriptableObject.CreateInstance<WeaponPreviewSettings>();
        settings.meleeWeaponPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MeleePrefab);
        settings.rangedWeaponPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RangedPrefab);
        settings.instantLaserWeaponPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LaserPrefab);
        foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(PlayerTexture))
            if (asset is Sprite sprite && sprite.name == PlayerSpriteName) settings.playerSprite = sprite;

        AssetDatabase.CreateAsset(settings, AssetPath);
        AssetDatabase.SaveAssets();
        Debug.Log("武器のプレビューの設定を作りました：" + AssetPath);
    }
}
