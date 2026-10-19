using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 武器のプレビュー（WeaponPreview）が使う部品の置き場所
//
// 戦闘と同じ武器の部品（近接・遠距離・光線）と、プレイヤーの絵を持つ。
// Resources/WeaponPreviewSettings.asset はエディタが自動で作る（WeaponPreviewSettingsSetup）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class WeaponPreviewSettings : ScriptableObject
{
    public const string ResourcePath = "WeaponPreviewSettings";

    [Header("=== 戦闘と同じ武器の部品（WeaponSlotManager と同じ物）===")]
    public GameObject meleeWeaponPrefab;
    public GameObject rangedWeaponPrefab;
    public GameObject instantLaserWeaponPrefab;

    [Header("=== プレイヤー ===")]
    public Sprite playerSprite;
    public float playerScale = 0.7f;

    [Header("=== 見た目 ===")]
    [Tooltip("プレビューの背景の色（地面の代わり）")]
    public Color backgroundColor = new Color(0.16f, 0.12f, 0.10f, 1f);

    [Tooltip("一番大きな軌道の外側に取る余白（ユニット）")]
    public float viewMargin = 0.7f;

    static WeaponPreviewSettings instance;

    public static WeaponPreviewSettings Instance
    {
        get
        {
            if (instance == null) instance = Resources.Load<WeaponPreviewSettings>(ResourcePath);
            return instance;
        }
    }
}
