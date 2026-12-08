using UnityEngine;
using System.Collections.Generic;

// 地面の1層分の設定（L1 ベースの土、L2 苔 など）
[System.Serializable]
public class GroundLayerDef
{
    [Tooltip("メモ用の名前（L1_base など）")]
    public string layerName = "L1";

    [Tooltip("この層で使うタイル（32×32）。複数あればランダムに使い分ける\n" +
             "空のままだとこの層は描画しない")]
    public List<Sprite> sprites = new List<Sprite>();

    [Header("=== 模様モード（大きなシームレス画像を分割したL1用）===")]
    [Tooltip("1より大きいと、spritesを「横N枚×縦M枚の1つの模様」として元の並び順で敷き詰める\n" +
             "（sprites は 上の行から順・左から順。pixel_snap.py --split の出力をそのまま使う）\n" +
             "N×M枚の組が複数あれば、模様1枚分ごとにランダムで使い分ける（端が共通の差分用）")]
    [Min(1)] public int patternColumns = 1;
    [Min(1)] public int patternRows = 1;

    public bool IsPattern => patternColumns > 1 || patternRows > 1;

    [Header("=== 配置（パーリンノイズ）===")]
    [Tooltip("OFFにするとノイズを使わず、密度だけでまばらに置く（L4の装飾向け）")]
    public bool useNoise = true;

    [Tooltip("ノイズの細かさ\n小さいほど大きな塊（L2は広め=小さめ、L3は狭め=大きめ）")]
    public float noiseScale = 0.1f;

    [Tooltip("ノイズの重ね数。増やすと塊の縁が自然にギザギザになる")]
    [Range(1, 4)]
    public int octaves = 2;

    [Tooltip("ノイズ値がこの範囲に入った場所にだけ置く\n" +
             "（パーリンノイズの値はおおむね0.2〜0.8に集まる）")]
    [Range(0f, 1f)] public float noiseMin = 0f;
    [Range(0f, 1f)] public float noiseMax = 1f;

    [Tooltip("範囲に入った場所のうち、実際に置く割合\n1=全部置く、0.02=ごくまばら")]
    [Range(0f, 1f)]
    public float density = 1f;

    [Header("=== 置かない列（道など）===")]
    [Tooltip("ONにすると、下の列（マスの横の番号。0 が x=0〜1）の間には置かない\n" +
             "（5面の畑：真ん中の道の上に野菜を生やさない）")]
    public bool skipColumns = false;
    public int skipColumnMin = -1;
    public int skipColumnMax = 0;

    [Header("=== 見た目のバリエーション ===")]
    [Tooltip("90度単位でランダムに回転する（透過素材向け。L1のシームレスタイルはOFF）")]
    public bool randomRotate = false;

    [Tooltip("ランダムに左右反転する")]
    public bool randomFlip = false;

    [Tooltip("層全体の色（彩度・明るさの調整用）")]
    public Color tint = Color.white;
}

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 地面タイルの層構成（ステージ・大陸ごとに差し替える）
//
// layers の順番がそのまま描画順（上の要素ほど奥）。
// L1〜L4 の区別はコード上は無く、素材と数値だけで層を増減できる。
// 将来は ContinentData から参照して、大陸ごとに切り替える。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
[CreateAssetMenu(fileName = "GroundLayerSet", menuName = "Game/GroundLayerSet")]
public class GroundLayerSet : ScriptableObject
{
    [Tooltip("配置のシード値。同じ値なら毎回同じ地形になる")]
    public int seed = 12345;

    public List<GroundLayerDef> layers = new List<GroundLayerDef>();

    // ★ Inspectorで値を変えるたびに増える。
    //   GroundTileGeneratorがこれを見て、再生中でもその場で地面を作り直す
    public int EditVersion { get; private set; }

    void OnValidate()
    {
        EditVersion++;
    }
}
