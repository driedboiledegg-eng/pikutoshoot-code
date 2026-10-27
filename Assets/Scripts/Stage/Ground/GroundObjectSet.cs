using UnityEngine;
using System.Collections.Generic;

// 地上物1種類分の設定（木・岩・倒木など）
[System.Serializable]
public class GroundObjectEntry
{
    [Tooltip("メモ用の名前")]
    public string name = "";

    [Tooltip("見た目（足元＝下端中央がピボット）。複数あればランダムに使い分ける")]
    public List<Sprite> sprites = new List<Sprite>();

    [Tooltip("出やすさの重み（他の種類との比率）")]
    [Min(0f)] public float weight = 1f;

    [Tooltip("画面中央からこの距離（ユニット）より内側には置かない\n" +
             "大きな木が敵やプレイヤーを隠さないよう、端に寄せるのに使う")]
    [Min(0f)] public float minDistanceFromCenter = 0f;

    [Tooltip("ノイズの値がこの範囲の場所にだけ置く（木は森っぽい場所に固める、など）")]
    [Range(0f, 1f)] public float noiseMin = 0f;
    [Range(0f, 1f)] public float noiseMax = 1f;

    [Tooltip("ランダムに左右反転する")]
    public bool randomFlip = true;

    [Tooltip("大きさのばらつき（1で固定。ドットを崩さないよう、通常は1のまま）")]
    public Vector2 scaleRange = Vector2.one;
}

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 地面の上に置く物体（木・岩・倒木など）の構成
//
// 置き場所はマス目（cellSize）ごとに決める。1マスに置くのは最大1個。
// 置くかどうか（density）→ どの種類か（weight）→ マス内のどこか（ずらし）の順に決める。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
[CreateAssetMenu(fileName = "GroundObjectSet", menuName = "Game/GroundObjectSet")]
public class GroundObjectSet : ScriptableObject
{
    [Tooltip("配置のシード値")]
    public int seed = 777;

    [Header("=== 配置 ===")]
    [Tooltip("配置判定のマスの大きさ（ユニット）。大きいほど物同士の間隔が空く")]
    [Min(0.25f)] public float cellSize = 1.5f;

    [Tooltip("1マスに物を置く確率")]
    [Range(0f, 1f)] public float density = 0.18f;

    [Tooltip("マス内でずらす量（0=マスの中心、1=マス全体に散らばる）")]
    [Range(0f, 1f)] public float jitter = 0.8f;

    [Tooltip("木などをまとめる「森の濃さ」ノイズの細かさ")]
    public float noiseScale = 0.12f;

    [Header("=== 見た目（背景は敵より目立たせない）===")]
    [Tooltip("彩度（0=白黒, 1=元のまま）")]
    [Range(0f, 1.5f)] public float saturation = 0.75f;

    [Tooltip("明るさ")]
    [Range(0f, 2f)] public float brightness = 0.9f;

    [Tooltip("彩度を下げるシェーダー（Custom/SpriteColorAdjust）\n" +
             "ここで参照しておくと、ビルドにもシェーダーが含まれる")]
    public Shader colorAdjustShader;

    public List<GroundObjectEntry> entries = new List<GroundObjectEntry>();

    // Inspectorで値を変えたら、再生中でもその場で置き直すための目印
    public int EditVersion { get; private set; }

    void OnValidate()
    {
        EditVersion++;
    }
}
