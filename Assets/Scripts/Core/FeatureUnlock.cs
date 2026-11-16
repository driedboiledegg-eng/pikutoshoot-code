using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ホームの機能を、進み具合に合わせて開く（2026-10-29）
//     図鑑        ：1章1ステージ（砂浜）をクリア
//     強化        ：1章3ステージ（けもの道）をクリア（2026-11-15 「初めて負けた時」は外した）
//     ショップ    ：1章4ステージ（村の大門）をクリア
//     亡者の市    ：初めて負けた時だけ（亡者のメダルを20枚もらう。2026-11-15 ステージのクリアでは開かない）
//                   前の決まり（1章5ステージをクリア）でもう開いていたセーブは、開いたままにする（deathshop_rule_v2）
//     実績        ：1章12ステージ（獣のねぐら）をクリア
//     限界突破    ：1章12ステージ（獣のねぐら）をクリア（＝2章から。2026-11-09）。案内は、同じ物を初めて2つ持った時（FeatureGuide）
//   名前：プレイヤーに見える文は「亡者の市」「亡者のメダル」。コードの中の名前（DeathShop・deathCoins）は変えない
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
            case Feature.DeathShop: return "亡者の市";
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

    const string DeathShopRuleFlag = "deathshop_rule_v2";

    public static bool IsOpen(Feature f)
    {
        if (StoryProgress.HasFlag("open_" + f)) return true;
        if (f == Feature.DeathShop)
        {
            // 負けるまで開かない。前の決まりでもう開いていたセーブだけ、1回確かめて開いたままにする
            if (StoryProgress.HasFlag(DeathShopRuleFlag)) return false;
            StoryProgress.SetFlag(DeathShopRuleFlag);
            StageData old = OpenStage(f);
            if (old != null && StageProgress.IsCleared(old)) { Open(f); return true; }
            return false;
        }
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
        StageData s = f == Feature.DeathShop ? null : OpenStage(f);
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
        // デバッグで1章を進めた時は、亡者の市も開けておく（負けなくても確かめられるように）
        StageData ds = OpenStage(Feature.DeathShop);
        if (ds != null && StageProgress.IsCleared(ds)) Open(Feature.DeathShop);
        foreach (Feature f in System.Enum.GetValues(typeof(Feature)))
            if (IsOpen(f)) MarkAnnounced(f);
    }

    public static bool FirstDefeatDone => StoryProgress.HasFlag(FirstDefeatFlag);

    // 負けた時（ResultManager）。初めて負けた時は、亡者の市を開き、亡者のメダルを渡す。渡す枚数を返す
    public static int OnDefeat(StageData stage)
    {
        if (Chapter0.Contains(stage) || FirstDefeatDone) return 0;
        StoryProgress.SetFlag(FirstDefeatFlag);
        Open(Feature.DeathShop);
        return FirstDefeatCoins;
    }
}
