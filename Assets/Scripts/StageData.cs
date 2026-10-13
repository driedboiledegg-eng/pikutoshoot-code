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

    [Tooltip("★ 地面の上に置く物（木・岩・倒木など）の構成\n" +
             "未設定ならシーンのGroundObjectPlacerの既定設定を使う")]
    public GroundObjectSet groundObjectSet;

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