using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ホームの機能を、進み具合に合わせて開く（2026-10-29）
//     図鑑        ：1章4ステージ（村の大門）をクリア（2026-12-26 1 → 4）
//     強化        ：1章3ステージ（けもの道）をクリア（2026-11-15 「初めて負けた時」は外した）
//     ショップ    ：1章6ステージ（市の立つ広場）をクリア（2026-12-26 4 → 6）
//     亡者の市    ：1章12ステージ（獣のねぐら）をクリア（＝1章クリア。2026-11-17。知らせだけ）
//                   前の決まり（初めて負けた時に開く）でもう開いていたセーブは、開いたまま（open_DeathShop の印が残っている）
//     初めて負けた時：亡者の市は開かない・メダルも渡さない。武器の枠のレベルアップを案内する（FeatureGuide）。
//                   強化がまだ開いていなければ、その時に開ける（2026-11-17）
//     実績（記録）：1章4ステージ（村の大門）をクリア（2026-11-30 早めた。最初の実績＝門番の討伐をその場で受け取るので）
//     限界突破    ：1章12ステージ（獣のねぐら）をクリア（＝2章から。2026-11-09）。案内は、同じ物を初めて2つ持った時（FeatureGuide）
//   名前：プレイヤーに見える文は「亡者の市」「亡者のメダル」。コードの中の名前（DeathShop・deathCoins）は変えない
//   開いた印は StoryProgress のフラグ（open_〜）。開いた時の案内（FeatureGuide）を見た印は seen_open_〜。
//   ステージのクリアで開く物は、フラグが無くてもクリアしていれば開いている（前のセーブも、そのまま使える）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class FeatureUnlock
{
    public enum Feature { Encyclopedia, Strengthen, Shop, DeathShop, Achievement, LimitBreak }

    const string FirstDefeatFlag = "first_defeat";
    const string InitFlag = "feature_unlock_init";

    // 1章の何番目（0から）のステージをクリアすると開くか
    static int OpenStageIndex(Feature f)
    {
        switch (f)
        {
            case Feature.Encyclopedia: return 3;   // ★ 2026-12-26 0 → 3（記録と一緒に。1 面の後は装備の付け替えだけ）
            case Feature.Strengthen: return 2;
            case Feature.Shop: return 5;           // ★ 2026-12-26 3 → 5（市の立つ広場の後）
            case Feature.Achievement: return 3;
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
            case Feature.DeathShop: return "亡者の市";
            case Feature.LimitBreak: return "限界突破";
            default: return "記録";   // ★ 2026-11-26 実績は図鑑のしおり「記録」になった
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
        if (StoryProgress.HasFlag("open_" + f) || Announced(f)) return true;   // Announced：前の決まりでもう開いていたセーブは、開いたまま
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
        return s != null ? $"{Name(f)}：「{s.stageName}」クリアで解放" : $"{Name(f)}は、まだ使えない";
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

    // 負けた時（ResultManager）。初めて負けた印を付ける（ホームに戻ると FeatureGuide が武器の枠のレベルアップを案内する）
    public static void OnDefeat(StageData stage)
    {
        if (Chapter0.Contains(stage) || FirstDefeatDone) return;
        StoryProgress.SetFlag(FirstDefeatFlag);
    }
}
