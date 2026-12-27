using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class EnemyAppearInfo
{
    public string enemyName = "兵士";
    public Sprite enemyIcon;
    public int count = 3;
    public bool isUnlocked = false;
}

// ★ ステージの決まった場所に置く物（0章の封印の石板・柱・鎖など）
//   position：プレイヤーの開始位置からの距離（ユニット。yが正＝前方）。地面と一緒に流れる
[System.Serializable]
public class StageSetPiece
{
    public Sprite sprite;
    public Vector2 position;
    public float scale = 1f;
    public bool flipX = false;

    [Tooltip("ONなら地面に描く（魔法陣など平らな物。キャラより常に下）。OFFなら柱などの地上物と同じ")]
    public bool onFloor = false;
}

// ★ ステージに落ちている武器（0章の木の枝・石）。タップか、プレイヤーに触れると拾う
[System.Serializable]
public class StageWeaponPickup
{
    public WeaponData weapon;
    public Vector2 position;
}

[CreateAssetMenu(
    fileName = "NewStage",
    menuName = "Game/StageData")]
public class StageData : ScriptableObject
{
    [Header("=== 基本情報 ===")]
    public string stageName = "大門前";
    public Sprite stageImage;

    [Tooltip("ステージ詳細画面に出す短い説明")]
    [TextArea(2, 4)]
    public string description = "";

    [Tooltip("★ここは「最初から解放されているか」の初期設定です\n" +
             "最初のステージだけtrueにしてください。\n" +
             "プレイ中の解放・クリア状況はStageProgressが管理するので、\n" +
             "ゲーム側がこの値を書き換えることはありません")]
    public bool isUnlocked = false;

    [Header("=== マップ上の位置 ===")]
    [Tooltip("大陸マップ画像上でのこのステージの位置\n" +
             "0〜1の正規化座標（0,0=左下、1,1=右上）")]
    public Vector2 mapPosition = new Vector2(0.5f, 0.5f);
    // ★ 2026-12-27 この面へ来る道の、始まりと曲がり角（空なら、前の面からまっすぐ）。家などを突き抜ける時だけ入れる
    public Vector2[] mapVia;

    [Header("=== Sceneの名前 ===")]
    public string sceneName = "main";

    [Header("=== 背景設定（2.5D演出用）===")]
    [Tooltip("メインの地面背景（中景レイヤー）")]
    public Sprite groundBackgroundSprite;

    [Tooltip("道の両端に流れる装飾帯（視差レイヤー）\n" +
             "未設定の場合は装飾なしで進行")]
    public Sprite sideDecorationSprite;

    [Tooltip("側面装飾のスクロール速度倍率\n" +
             "1.0より大きいと道より速く流れて手前に見える")]
    public float sideDecorationSpeedMultiplier = 1.3f;

    [Tooltip("★ タイル地面の層構成（L1〜L4）\n" +
             "設定するとgroundBackgroundSpriteの代わりにタイル地面になる\n" +
             "未設定ならシーンのGroundTileGeneratorの既定設定を使う")]
    public GroundLayerSet groundLayerSet;

    [Tooltip("★ 2026-12-01 背景の落ち着き（敵を見やすくするため、地面と飾りの色を落とし、薄い暗い幕をかける）\n" +
             "-1＝既定（1）。0＝かけない。1＝決めた強さ。1 より大きいと強め（明るい雪の章など）")]
    [Range(-1f, 2f)] public float backgroundCalm = -1f;

    [Tooltip("★ 地面の上に置く物（木・岩・倒木など）の構成\n" +
             "未設定ならシーンのGroundObjectPlacerの既定設定を使う")]
    public GroundObjectSet groundObjectSet;

    [Header("=== 決まった配置（0章など）===")]
    [Tooltip("開始地点の周りに置く物（地面と一緒に流れる）")]
    public List<StageSetPiece> setPieces = new List<StageSetPiece>();

    [Tooltip("落ちている武器。拾うとその場で軌道に加わる")]
    public List<StageWeaponPickup> weaponPickups = new List<StageWeaponPickup>();

    [Tooltip("ONなら装備中の武器を持たずに始める（0章の1ステージ目：拾って手に入れる）")]
    public bool startWithoutWeapons = false;

    [Tooltip("（0章）このステージの前に、ホームでこの武器を装備するよう案内する")]
    public WeaponData homeEquipWeapon;

    [Tooltip("（0章）このステージの前に持たせて装備するスキル（2ステージ目の回復スキルなど）")]
    public SkillData grantSkill;

    [Header("=== 難しさ（2026-10-23）===")]
    [Tooltip("このステージに出る敵の HP の倍率（敵の Prefab の値に掛ける）")]
    public float enemyHpScale = 1f;
    [Tooltip("このステージに出る敵の攻撃力（basePower）の倍率")]
    public float enemyPowerScale = 1f;
    [Tooltip("このステージに出る敵の防御（defensePower）の倍率。目的の物（置物）には掛けない（2026-11-16。3章で使う）")]
    public float enemyDefenseScale = 1f;

    [Header("=== Wave設定 ===")]
    public List<WaveData> waves = new List<WaveData>();

    [Header("=== 出現敵 ===")]
    public List<EnemyAppearInfo> enemies =
        new List<EnemyAppearInfo>();

    [Header("=== BGM設定 ===")]
    [Tooltip("このステージの通常Wave中のBGM\n" +
             "未設定の場合はデフォルトのBGMが流れます")]
    public AudioClip battleBGM;

    [Tooltip("最終Wave（ボスWave）のBGM\n" +
             "未設定の場合は通常のBattleBGMが継続します")]
    public AudioClip finalWaveBGM;

    [Header("=== 報酬 ===")]
    public int goldReward = 100;
    public int deathCoinReward = 10;
}