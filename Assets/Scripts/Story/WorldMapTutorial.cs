using UnityEngine;

// ★ 世界地図の案内（2026-10-25。以前は初めてホームに来た時の案内の中にあった）
//   1章の12ステージ（魔物使い）を倒した後、ホームで初めて世界地図を開いた時に、説明のカードを出す。
//   それまでの間、ステージ選択の「世界地図」ボタンを金色の枠で光らせて、開くように誘う。
public static class WorldMapTutorial
{
    public const string SeenFlag = "world_map_tutorial_seen";
    const string LastStageName = "C1_Stage12_Data";   // 魔物使いのステージ（StageData のアセット名）

    const string Title = "世界地図";
    const string Body = "魔物使いを退け、この大陸の封印は解けた。\n世界地図で、次に向かう大陸を選ぶ。\nまだ行けない大陸は、霧に包まれている。";

    // 魔物使いを倒していて、まだ地図の案内を見ていない
    public static bool Pending
    {
        get
        {
            if (StoryProgress.HasFlag(SeenFlag)) return false;
            StageData last = Resources.Load<StageData>("StageData/" + LastStageName);
            return last != null && StageProgress.IsCleared(last);
        }
    }

    // 地図を開いた直後に呼ぶ
    public static void OnMapOpened()
    {
        if (!Pending) return;
        StoryProgress.SetFlag(SeenFlag);
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
        StoryUI.ShowCard(Title, Body, null);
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
