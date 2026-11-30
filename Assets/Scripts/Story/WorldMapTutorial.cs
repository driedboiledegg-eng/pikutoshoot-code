using UnityEngine;

// ★ 世界地図の案内（2026-10-25。2026-11-15 説明のカードをやめ、指と知らせにした）
//   1章の12ステージを倒した後、ホームで FeatureGuide が「マップ → 世界 → 次の章 → この章へ」に順に指を出す（知らせ「新たな大陸へ」）。
//   ここは「まだ案内していないか」の印と、ステージ選択の「世界地図」ボタンの光だけを持つ。
public static class WorldMapTutorial
{
    public const string SeenFlag = "world_map_tutorial_seen";
    const string LastStageName = "C1_Stage12_Data";   // 1章の最後のステージ（StageData のアセット名）

    // 1章の最後のステージを倒していて、まだ地図を開いていない
    public static bool Pending
    {
        get
        {
            if (StoryProgress.HasFlag(SeenFlag)) return false;
            StageData last = Resources.Load<StageData>("StageData/" + LastStageName);
            return last != null && StageProgress.IsCleared(last);
        }
    }

    // 地図を開いた直後に呼ぶ（自分で開いた時も、案内は済んだことにする）
    public static void OnMapOpened()
    {
        if (!Pending) return;
        StoryProgress.SetFlag(SeenFlag);
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
    }

    // ステージ選択を出した時に呼ぶ：まだなら「世界地図」ボタンを光らせる
    static UIHighlight highlight;
    public static void HighlightButton(RectTransform button)
    {
        if (highlight != null) { highlight.Off(); highlight = null; }
        if (button == null || !Pending) return;
        highlight = UIHighlight.On(button);
    }
}
