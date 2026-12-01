using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 実績（2026-11-30。案は docs/ACHIEVEMENT_PLAN.md）
//   今あるのはメインの実績だけ：1 章につき 4 面のボス・8 面のボス（初討伐）と、章の踏破（12 面まで全部）。
//   条件を満たしても、自分で「受け取る」を押すまでごほうびは入らない（AchievementClaimCard）。
//     踏破：章クリアの強化（ChapterClearBonus。受け取った踏破の数で数える）＋メダル＋（1・4・7 章）武器の装備枠 +1
//     ボス：メダル
//   受け取った印は StoryProgress のフラグ「ach_<id>」（セーブに入る）。
//   この仕組みより前のセーブは、読み込んだ時に「もう満たしている物」を受け取り済みにする（強さはそのまま。メダル・枠は足さない）。
//   ユニークの実績・中ボスは、戦いの記録を作る時に足す。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Achievements
{
    public enum Kind { Boss, Chapter }

    public class Def
    {
        public string id;
        public Kind kind;
        public int chapter;
        public ContinentData continent;
        public StageData stage;      // ボス：そのステージ。踏破：章の最後のステージ
        public int medals;
        public int weaponSlots;
    }

    // ごほうびの量【仮】（バランス調整の時に決める）
    public const int BossMedals = 5;
    public const int ChapterMedals = 10;
    static readonly int[] WeaponSlotChapters = { 1, 4, 7 };   // docs/GROWTH_REVERSE_CALC.md §1

    const string ClaimPrefix = "ach_";
    const string InitFlag = "ach_init";

    static List<Def> all;

    public static List<Def> All
    {
        get
        {
            if (all == null || all.Count == 0) Build();
            return all;
        }
    }

    static void Build()
    {
        all = new List<Def>();
        foreach (ContinentData c in StageInfo.Continents)
        {
            if (c == null || c.continentNumber < 1 || c.stages == null || c.stages.Count == 0) continue;
            int n = c.continentNumber;
            foreach (int face in new[] { 4, 8 })
                if (c.stages.Count > face && c.stages[face - 1] != null)
                    all.Add(new Def { id = $"c{n}_s{face}", kind = Kind.Boss, chapter = n, continent = c, stage = c.stages[face - 1], medals = BossMedals });
            all.Add(new Def
            {
                id = $"c{n}_clear", kind = Kind.Chapter, chapter = n, continent = c, stage = c.stages[c.stages.Count - 1],
                medals = ChapterMedals, weaponSlots = System.Array.IndexOf(WeaponSlotChapters, n) >= 0 ? 1 : 0,
            });
        }
    }

    public static bool IsMet(Def d)
    {
        if (d == null) return false;
        return d.kind == Kind.Chapter ? d.continent != null && d.continent.IsCleared
                                      : d.stage != null && StageProgress.IsCleared(d.stage);
    }

    public static bool IsClaimed(Def d) => d != null && StoryProgress.HasFlag(ClaimPrefix + d.id);

    // 満たしていて、まだ受け取っていない物（章の順・ボス → 踏破の順）。セーブを読む前は空
    public static List<Def> Ready()
    {
        List<Def> list = new List<Def>();
        if (!EnsureInit()) return list;
        foreach (Def d in All) if (IsMet(d) && !IsClaimed(d)) list.Add(d);
        return list;
    }

    // 受け取った踏破の数（章クリアの強化はこれで数える）
    public static int ClaimedChapters
    {
        get
        {
            EnsureInit();
            int n = 0;
            foreach (Def d in All) if (d.kind == Kind.Chapter && IsClaimed(d)) n++;
            return n;
        }
    }

    // 受け取る：ごほうびを入れて、セーブする
    public static void Claim(Def d)
    {
        if (!EnsureInit() || d == null || IsClaimed(d) || !IsMet(d)) return;
        StoryProgress.SetFlag(ClaimPrefix + d.id);
        GameManager gm = GameManager.Instance;
        if (gm != null)
        {
            gm.deathCoins += d.medals;
            gm.maxWeaponEquipSlots += d.weaponSlots;
            gm.onCurrencyChanged?.Invoke();
        }
        if (SaveManager.Instance != null) SaveManager.Instance.Save();
    }

    // 名前（例：「門番 討伐」「セルペンティア島 踏破」）
    public static string Title(Def d)
    {
        if (d == null) return "";
        if (d.kind == Kind.Chapter) return (d.continent != null ? d.continent.continentName : d.chapter + "章") + " 踏破";
        EncyclopediaDatabase.EnemyEntry boss = StageInfo.BossOf(d.stage);
        string name = boss != null && !string.IsNullOrEmpty(boss.displayName) ? boss.displayName
                    : d.stage != null ? d.stage.stageName : "";
        // 呼び名の頭の「脅威B」は外す（図鑑の見え方のまま名前だけ）
        if (name.StartsWith("脅威"))
        {
            int sp = name.IndexOfAny(new[] { ' ', '　' });
            if (sp > 0 && sp + 1 < name.Length) name = name.Substring(sp + 1).Trim();
        }
        return name + " 討伐";
    }

    // セーブを読み込んだ直後（セーブが無い時も）に呼ぶ（SaveManager）
    public static void AfterLoad()
    {
        loaded = true;
        EnsureInit();
    }

    // ★ セーブを読む前に印を付けると、前のセーブの踏破が「受け取っていない」扱いになる
    //   （StoryProgress.Restore は印を足すだけで消さない）。なので読み込みが済むまで何もしない
    static bool loaded;

    // 初めての時：もう満たしている物を受け取り済みにする（前のセーブの強さをそのままにする。ごほうびは入れない）
    static bool EnsureInit()
    {
        if (!loaded) return false;
        if (StoryProgress.HasFlag(InitFlag)) return true;
        foreach (Def d in All)
            if (IsMet(d)) StoryProgress.SetFlag(ClaimPrefix + d.id);
        StoryProgress.SetFlag(InitFlag);
        return true;
    }
}
