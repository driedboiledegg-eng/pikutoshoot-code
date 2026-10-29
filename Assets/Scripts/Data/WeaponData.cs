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

// ★ 近接武器の攻撃の動き（MeleeWeapon）
public enum MeleeMotion
{
    Swing,   // 振り抜き：振りかぶって弧を描いて振り抜く（連続で斬る時は左右交互）。剣・短剣・木の枝
    Thrust,  // 突き：少し引いてから、まっすぐ素早く突き出す。槍
    Smash,   // 叩きつけ：大きく振り上げて叩きつける。当たった瞬間につぶれる。棍棒・大剣・農具
    Bash,    // 押し出し：体当たりのように前へ押す。盾
    Legacy,  // 以前の動き（その場で拡大・縮小）
    Sweep    // ★ 2026-10-29 薙ぎ払い：大きく後ろへ引き、広い弧で横一文字に薙ぐ。大剣（大樹薙ぎの大剣）
}

// ★ 遠距離武器の攻撃の動き（RangedWeapon など。構えている間と、撃った直後）
public enum RangedMotion
{
    Draw,    // 引き絞る：構えている間に少し後ろへ引き、放つと前へ跳ねる。弓
    Throw,   // 投げる：後ろへ振りかぶり、放つと前へ振り抜く。石・ブーメラン
    Cast,    // 念じる：浮き上がって小さく震え、放つとふくらむ。札・魔導書・杖
    Recoil,  // 反動：構えは静かに、撃った瞬間に後ろへ跳ねて銃口が上がる。銃・大砲・光線
    Legacy   // 以前の動き（縮んでから弾けるように拡大）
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

    [Tooltip("弾が飛びながら回る速さ（度/秒）。0なら回らずに進む方向を向く（矢）。\n" +
             "投げた鍬・手斧・石などは回す。大きいほど速く回る")]
    public float projectileSpinSpeed = 0f;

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

    [Header("=== 攻撃の動き ===")]
    [Tooltip("近接武器の動き：振り抜き（剣）／突き（槍）／叩きつけ（棍棒・大剣）／押し出し（盾）")]
    public MeleeMotion meleeMotion = MeleeMotion.Swing;

    [Tooltip("遠距離武器の動き：引き絞る（弓）／投げる（石）／念じる（札・魔導書）／反動（銃・大砲）")]
    public RangedMotion rangedMotion = RangedMotion.Draw;

    [Header("=== 軌道設定 ===")]
    [Tooltip("周回速度（度/秒）")]
    public float orbitSpeed = 90f;

    [Tooltip("長押し時の速度")]
    public float orbitSpeedAtMax = 45f;

    [Tooltip("デフォルト半径")]
    public float defaultRadius = 1.5f;

    [Tooltip("最大半径（遠距離）/ 最小半径（近接）")]
    public float altRadius = 3.5f;

    [Tooltip("長押しで軌道が切り替わるのにかかる時間（秒）。小さいほど素早く、大きいほどゆったり。\n" +
             "軽い武器は素早く、重い武器はゆったりにすると個性が出る")]
    public float radiusChangeTime = 0.3f;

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

    [Tooltip("1回の攻撃で続けて放つ弾の数（遠距離のみ）。魔導書は2つ")]
    [Min(1)] public int burstCount = 1;

    [Tooltip("続けて放つ弾の間（秒）")]
    public float burstInterval = 0.18f;

    [Tooltip("状態遷移時間")]
    public float firingDuration = 0.3f;
    public float postFireDuration = 3f;
    public float chargingDuration = 3.7f;

    [Header("=== 近接武器設定 ===")]
    [Tooltip("突進速度（近接のみ）")]
    public float dashSpeed = 15f;

    [Tooltip("防御武器が防ぐ時の倍率（2026-10-26）。防ぐ力 ＝ 一撃 × この倍率 が、来た攻撃・弾以上なら全部消す。\n" +
             "盾は高く、木剣・熊手などは低く。攻撃の武器では使わない")]
    public float blockMultiplier = 5f;

    [Tooltip("斬撃回数（近接のみ）")]
    public int slashCount = 2;

    [Tooltip("斬撃範囲（近接のみ）")]
    public float slashRadius = 0.8f;
    [Tooltip("★ 2026-10-28 近接：当てた敵を押し返す強さ（1＝ふつう。草刈り鎌は強く押し返す）")]
    public float hitKnockback = 1f;

    [Header("=== 2026-10-29 対の剣・咲く種 ===")]
    [Tooltip("近接：もう1本の剣（分身の刃）が並んで振る。射程に別の敵がいればそちらを、1体しかいなければ同じ敵を斬る（対の近衛剣）。敵が持つと振る回数が2倍")]
    public bool twinStrike;
    [Tooltip("遠距離：弾が敵か敵の弾に当たった所で止まり、花が咲く（絵が入っていれば有効。咲き種の魔導書）。花は続く間、相手の弾を打ち消し、中の相手に少しずつダメージ")]
    public Sprite[] bloomFrames;
    public Sprite bloomRing;
    public Sprite[] bloomPetals;
    [Tooltip("花が咲いている時間（秒）")]
    public float bloomDuration = 3f;
    [Tooltip("花の半径（障壁と、ダメージの範囲）")]
    public float bloomRadius = 1f;
    [Tooltip("花の中の相手に、0.5秒ごとに与えるダメージ（弾のダメージに掛ける）")]
    public float bloomDamageRate = 0.2f;
    public bool HasBloom => bloomFrames != null && bloomFrames.Length > 0;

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