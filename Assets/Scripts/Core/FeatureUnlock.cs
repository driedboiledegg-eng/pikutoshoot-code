using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ホームの機能を、進み具合に合わせて開く（2026-10-29）
//   「遅くともここで開く」（1章のステージをクリア）と「困ったら早く開く」（初めて負けた時）の2つの決まり。
//     図鑑        ：1章1ステージ（砂浜）をクリア
//     強化        ：1章3ステージ（けもの道）をクリア ／ 初めて負けた時
//     ショップ    ：1章4ステージ（村の大門）をクリア
//     死神ショップ：1章5ステージ（村の畑）をクリア ／ 初めて負けた時（死神コインを20枚もらう）
//     実績        ：1章12ステージ（獣のねぐら）をクリア
//     限界突破    ：1章12ステージ（獣のねぐら）をクリア（＝2章から。2026-11-09）
//   開いた印は StoryProgress のフラグ（open_〜）。開いた時の案内（FeatureGuide）を見た印は seen_open_〜。
//   ステージのクリアで開く物は、フラグが無くてもクリアしていれば開いている（前のセーブも、そのまま使える）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class FeatureUnlock
{
    public enum Feature { Encyclopedia, Strengthen, Shop, DeathShop, Achievement, LimitBreak }

    public const int FirstDefeatCoins = 20;
    const string FirstDefeatFlag = "first_defeat";
    const string InitFlag = "feature_unlock_init";

    // 1章の何番目（0から）のステージをクリアすると開くか
    static int OpenStageIndex(Feature f)
    {
        switch (f)
        {
            case Feature.Encyclopedia: return 0;
            case Feature.Strengthen: return 2;
            case Feature.Shop: return 3;
            case Feature.DeathShop: return 4;
            default: return 11;
        }
    }

    public static string Name(Feature f)
    {
        switch (f)
        {
            case Feature.Encyclopedia: return "図鑑";
            case Feature.Strengthen: return "強化";
            case Feature.Shop: return "ショップ";
            case Feature.DeathShop: return "死神ショップ";
            case Feature.LimitBreak: return "限界突破";
            default: return "実績";
        }
    }

    static StageData OpenStage(Feature f)
    {
        foreach (ContinentData c in Resources.LoadAll<ContinentData>("StageData"))
            if (c != null && c.continentNumber == 1 && c.stages != null)
            {
                int i = OpenStageIndex(f);
                return i < c.stages.Count ? c.stages[i] : null;
            }
        return null;
    }

    public static bool IsOpen(Feature f)
    {
        if (StoryProgress.HasFlag("open_" + f)) return true;
        StageData s = OpenStage(f);
        return s == null || StageProgress.IsCleared(s);   // 1章のデータが無い時は開いておく
    }

    public static void Open(Feature f)
    {
        if (!StoryProgress.HasFlag("open_" + f)) StoryProgress.SetFlag("open_" + f);
    }

    public static bool Announced(Feature f) => StoryProgress.HasFlag("seen_open_" + f);
    public static void MarkAnnounced(Feature f) { if (!Announced(f)) StoryProgress.SetFlag("seen_open_" + f); }

    // まだ開いていない時に出す言葉
    public static string LockedMessage(Feature f)
    {
        StageData s = OpenStage(f);
        return s != null ? $"{Name(f)}は、1章「{s.stageName}」をクリアすると使えるようになる" : $"{Name(f)}は、まだ使えない";
    }

    // 初めてこの仕組みを使う時：もう開いている物は、案内を出さない（前のセーブで、案内がまとめて出ないように）
    public static void InitIfNeeded()
    {
        if (StoryProgress.HasFlag(InitFlag)) return;
        StoryProgress.SetFlag(InitFlag);
        foreach (Feature f in System.Enum.GetValues(typeof(Feature)))
            if (IsOpen(f)) MarkAnnounced(f);
    }

    // デバッグで章をクリアした時など：開いている物の案内を出さない
    public static void MarkOpenAnnounced()
    {
        StoryProgress.SetFlag(InitFlag);
        foreach (Feature f in System.Enum.GetValues(typeof(Feature)))
            if (IsOpen(f)) MarkAnnounced(f);
    }

    public static bool FirstDefeatDone => StoryProgress.HasFlag(FirstDefeatFlag);

    // 負けた時（ResultManager）。初めて負けた時は、死神ショップと強化を開き、死神コインを渡す。渡す枚数を返す
    public static int OnDefeat(StageData stage)
    {
        if (Chapter0.Contains(stage) || FirstDefeatDone) return 0;
        StoryProgress.SetFlag(FirstDefeatFlag);
        Open(Feature.DeathShop);
        Open(Feature.Strengthen);
        return FirstDefeatCoins;
    }
}
