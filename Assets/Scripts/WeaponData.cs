using UnityEngine;

// 武器の等級
public enum WeaponRarity
{
    C,    // コモン（白）
    R,    // レア（緑）
    SR,   // スーパーレア（青）
    SSR,  // ダブルスーパーレア（紫）
    UR    // ウルトラレア（金）
}

// 武器の動作タイプ
public enum WeaponMoveType
{
    Ranged,       // 遠距離
    Melee,        // 近接
    InstantLaser  // ★追加：一瞬で出る光線
}

// 公転軌道の形
public enum OrbitShape
{
    Circle, // 真円
    Ellipse // 楕円（orbitPrecessionSpeedと組み合わせると花びら状の軌跡を疑似的に再現できる）
}

// CreateAssetMenuをつけることで
// Projectウィンドウから右クリックで作成できる
[CreateAssetMenu(
    fileName = "NewWeapon",
    menuName = "Game/WeaponData")]
public class WeaponData : ScriptableObject
{
    [Header("=== 基本情報 ===")]
    [Tooltip("武器の名前")]
    public string weaponName = "新しい武器";

    [Tooltip("武器の説明文")]
    [TextArea(2, 4)]
    public string description = "武器の説明";

    [Tooltip("武器の等級")]
public WeaponRarity rarity = WeaponRarity.C;

    [Tooltip("ショップでの販売価格（ゴールド）")]
    public int shopPrice = 100;

    [Header("=== 見た目 ===")]
    [Tooltip("武器のSprite（見た目）")]
    public Sprite weaponSprite;

    [Tooltip("武器のアイコン（UI用）")]
    public Sprite iconSprite;

    [Tooltip("武器のサイズ")]
    public Vector2 weaponScale = new Vector2(0.4f, 0.4f);

    [Header("=== 弾・エフェクト設定 ===")]
    [Tooltip("発射する弾のPrefab（遠距離のみ）")]
    public GameObject projectilePrefab;

    [Tooltip("斬撃エフェクトのPrefab（近接のみ）")]
    public GameObject slashEffectPrefab;

    [Header("=== 武器属性 ===")]
    [Tooltip("武器の属性")]
    public WeaponElement element = WeaponElement.Physical;

    [Tooltip("攻タイプ or 防タイプ")]
    public WeaponType weaponType = WeaponType.Attack;

    [Header("=== 奪取（敵が持つ武器の時だけ使う）===")]
    [Tooltip("この武器を持つ敵を倒して奪った時に、プレイヤーが手に入れる武器\n" +
             "（敵の強さはこのデータのまま、奪った物だけプレイヤー用の武器にそろえる）\n" +
             "未設定なら奪えない")]
    public WeaponData stealResult;

    [Tooltip("奪える基本の確率（0〜1）。敵の倍率・止めを刺した条件で上がる")]
    [Range(0f, 1f)] public float stealChance = 0.15f;

    [Tooltip("遠距離 or 近接")]
    public WeaponMoveType moveType = WeaponMoveType.Ranged;

    [Header("=== 軌道設定 ===")]
    [Tooltip("周回速度（度/秒）")]
    public float orbitSpeed = 90f;

    [Tooltip("長押し時の速度")]
    public float orbitSpeedAtMax = 45f;

    [Tooltip("デフォルト半径")]
    public float defaultRadius = 1.5f;

    [Tooltip("最大半径（遠距離）/ 最小半径（近接）")]
    public float altRadius = 3.5f;

    [Header("=== 軌道の形（個性付け） ===")]
    [Tooltip("公転軌道の形状")]
    public OrbitShape orbitShape = OrbitShape.Circle;

    [Tooltip("楕円の潰れ具合（1=真円、小さいほど潰れる）\nOrbitShapeがEllipseのときに使用")]
    [Range(0.3f, 1f)]
    public float orbitEllipseRatio = 1f;

    [Tooltip("軌道の向きがゆっくり回転する速さ（度/秒）\n" +
             "0で回転しない。楕円と組み合わせて値を大きめにすると、" +
             "楕円の向きがぐるぐる回転し、花びら状の軌跡を疑似的に再現できる")]
    public float orbitPrecessionSpeed = 0f;

    [Header("=== 待機回転の個性付け ===")]
    [Tooltip("待機中（ターゲット未確保時）の基準となる自転速度（度/秒）")]
    public float idleSpinSpeed = 140f;

    [Tooltip("速度のブレ幅（基準速度に対する割合）\n" +
             "1以上にすると、時々回転方向が逆転することがある")]
    [Range(0f, 2f)]
    public float idleSpinVariation = 1.4f;

    [Tooltip("次の速度に切り替わるまでの平均間隔（秒）\n" +
             "短いほどせわしなく動きが変わる武器になる")]
    public float idleSpinChangeInterval = 1.2f;

    [Tooltip("新しい速度へ加速・減速する速さ\n" +
             "大きいほど「カクッ」と急に切り替わり、小さいほどふわっと滑らかに変化する")]
    public float idleSpinAccel = 400f;

    [Header("=== 攻撃設定 ===")]
    [Tooltip("攻撃範囲")]
    public float attackRange = 2f;

    [Tooltip("弾の速度（遠距離のみ）")]
    public float projectileSpeed = 10f;

    [Tooltip("状態遷移時間")]
    public float firingDuration = 0.3f;
    public float postFireDuration = 3f;
    public float chargingDuration = 3.7f;

    [Header("=== 近接武器設定 ===")]
    [Tooltip("突進速度（近接のみ）")]
    public float dashSpeed = 15f;

    [Tooltip("斬撃回数（近接のみ）")]
    public int slashCount = 2;

    [Tooltip("斬撃範囲（近接のみ）")]
    public float slashRadius = 0.8f;

    [Header("=== レベルデータ（Lv1〜5）===")]
    [Tooltip("レベル1〜5のデータ（必ず5つ設定）")]
    public WeaponLevelData[] levelData =
        new WeaponLevelData[5];

    // 指定レベルのデータを取得（0始まり）
    public WeaponLevelData GetLevelData(int level)
    {
        // levelは1〜5なので配列は0〜4
        int index = Mathf.Clamp(level - 1, 0, 4);
        return levelData[index];
    }

    // 等級の色を返す
    public Color GetRarityColor()
{
    switch (rarity)
    {
        case WeaponRarity.C:
            return Color.white;         // コモン：白
        case WeaponRarity.R:
            return Color.green;         // レア：緑
        case WeaponRarity.SR:
            return Color.blue;          // スーパーレア：青
        case WeaponRarity.SSR:
            return new Color(0.5f, 0f, 1f); // SSR：紫
        case WeaponRarity.UR:
            return Color.yellow;        // UR：金
        default:
            return Color.white;
    }
}
}