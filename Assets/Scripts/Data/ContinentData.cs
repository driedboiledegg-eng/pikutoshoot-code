using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(
    fileName = "NewContinent",
    menuName = "Game/ContinentData")]
public class ContinentData : ScriptableObject
{
    [Header("=== 大陸情報 ===")]
    [Tooltip("大陸の番号（1〜12）。この順番で解放され、世界地図でもこの順に選ぶ")]
    public int continentNumber = 1;

    public string continentName = "第一大陸";
    public Sprite continentMapImage;

    [Header("=== 世界地図 ===")]
    [Tooltip("世界地図の上での大陸の中心（地図全体に対する割合。左下が0,0、右上が1,1）")]
    public Vector2 worldMapPosition = new Vector2(0.5f, 0.5f);

    [Tooltip("世界地図のカーソルの半径（地図の横幅に対する割合）。大陸の大きさに合わせる")]
    [Range(0.02f, 0.4f)] public float worldMapRadius = 0.12f;

    [Header("=== ステージリスト ===")]
    public List<StageData> stages =
        new List<StageData>();

    // ★ 大陸をクリアしたか：ステージが1つ以上あり、すべてクリア済み
    //   2026-11-09：参照が切れたステージ（Missing）が1つでもあれば「クリアしていない」。
    //   以前は切れた物を飛ばして数えていたので、5〜12章のステージ（git に入れていない）の参照が切れたPCでは
    //   その大陸が丸ごと「クリア済み」になり、0章を終えただけで「1章をクリア：強くなった」が出て、章の強化が1つずれていた
    public bool IsCleared
    {
        get
        {
            if (stages == null || stages.Count == 0) return false;
            foreach (StageData stage in stages)
            {
                if (stage == null) { WarnMissing(); return false; }
                if (!StageProgress.IsCleared(stage)) return false;
            }
            return true;
        }
    }

    // 参照が切れている時に、どの大陸か1回だけ知らせる（その章の「N章を作成」メニューを実行し直すと直る）
    bool warnedMissing;
    void WarnMissing()
    {
        if (warnedMissing) return;
        warnedMissing = true;
        Debug.LogWarning($"大陸 {name}（{continentNumber}章）のステージの参照が切れています。Tools/ストーリー/{continentNumber}章を作成 を実行し直してください");
    }

    // ★ 大陸が解放されているか：最初の大陸は常に解放、それ以外は1つ前の大陸をクリアしたら解放
    //   continents は番号順に並んだ一覧
    public static bool IsUnlocked(IList<ContinentData> continents, int index)
    {
        if (index <= 0) return true;
        if (index >= continents.Count) return false;
        ContinentData previous = continents[index - 1];
        return previous != null && previous.IsCleared;
    }
}
