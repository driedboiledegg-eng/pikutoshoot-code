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
//   ★ 2026-12-01 ユニークの実績（1〜3 章で 4 つずつ。§2）：「◯◯を装備して ◯◯ を倒す」など。
//     戦いの記録（BattleRecord）が、敵が倒れた時に条件を調べて「満たした」印（フラグ「achmet_<id>」）を付ける。
//     ごほうびはサブストーリーの 1 話（読む所は作る順番 4 で作る）。
//     条件は隠す：章を踏破する前は「？？？」、踏破した後はヒント（「門番 ― 槍」）、満たした後は全文。
//   中ボスの実績は、まだ無い。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Achievements
{
    public enum Kind { Boss, Chapter, Unique }

    public class Def
    {
        public string id;
        public Kind kind;
        public int chapter;
        public ContinentData continent;
        public StageData stage;      // ボス：そのステージ。踏破：章の最後のステージ
        public int medals;
        public int weaponSlots;
        // ユニーク：倒す敵（プレハブの名前）と条件。null の条件は見ない
        public string target;
        public string weapon;     // この武器（武器のデータの名前）を装備している
        public string skill;      // このスキル（スキルのデータの名前）を付けている
        public string before;     // この敵（プレハブの名前）より先に倒す
        public string noCast;     // 倒す敵に、このスキル（スキルのデータの名前）を 1 回も使わせない
        public string text;       // 条件の全文
        public string hint;       // ヒント（踏破の後）
    }

    // ごほうびの量【仮】（バランス調整の時に決める）
    public const int BossMedals = 5;
    public const int ChapterMedals = 10;
    static readonly int[] WeaponSlotChapters = { 1, 4, 7 };   // docs/GROWTH_REVERSE_CALC.md §1

    const string ClaimPrefix = "ach_";
    const string InitFlag = "ach_init";
    const string MetPrefix = "achmet_";

    // ユニークの実績（docs/ACHIEVEMENT_PLAN.md §2-2。名前は docs/GAME_NAMES_NOW.md の物だけ）
    //   2 章の 1 つ目は案の「星穿ちの長弓」が今は使わない武器（手に入らない）なので、浅瀬の弓長のスキル（2026-12-25 から「渡らずの縄」）にした
    static readonly Def[] UniqueTable =
    {
        U(1, "村の門番", "潮見の槍を装備して門番を倒す", "門番 ― 槍", weapon: "P_GateSpear"),
        U(1, "村長", "号令を付けて村長を倒す", "村長 ― 号令", skill: "Rally_Data"),
        U(1, "村長", "聖職者ルチアより先に村長を倒す", "村長 ― 先に", before: "聖職者_礼拝堂"),
        U(1, "魔族の動物使い", "獣使いの手引書を装備して半魔族の獣使いを倒す", "半魔族の獣使い ― 書", weapon: "P_BeastGrimoire"),
        U(2, "浅瀬の弓長", "渡らずの縄を付けて浅瀬の弓長を倒す", "浅瀬の弓長 ― 縄", skill: "NoCrossRope_Data"),
        U(2, "守り人", "樹の巫女より先に守り人を倒す", "守り人 ― 先に", before: "樹の巫女"),
        U(2, "樹の巫女", "守り人より先に樹の巫女を倒す", "樹の巫女 ― 先に", before: "守り人"),
        U(2, "エルフの王子の分身", "曙光の王弓を装備してエルフの王子の分身を倒す", "エルフの王子の分身 ― 弓", weapon: "P2_DawnlightRoyalBow"),
        U(3, "鉱山の親方", "大落盤を 1 回も落とさせずに鉱山の親方を倒す", "鉱山の親方 ― 落盤", noCast: "GreatCaveIn_Data"),
        U(3, "鍛冶の名工", "鉄輪刃を装備して鍛冶の名工を倒す", "鍛冶の名工 ― 刃", weapon: "P3_UnbreakableShield"),
        U(3, "ドワーフの王", "総掛かりの号令を 1 回も使わせずにドワーフの王を倒す", "ドワーフの王 ― 号令", noCast: "AllOutCharge_Data"),   // ★ 2026-12-23 王の玉座を外したので替えた（docs/ACHIEVEMENT_PLAN.md）
        U(3, "ドワーフの王", "深鉄の双刃斧を装備してドワーフの王を倒す", "ドワーフの王 ― 斧", weapon: "P3_KingsTwinAxe"),
    };

    static Def U(int chapter, string target, string text, string hint,
                 string weapon = null, string skill = null, string before = null, string noCast = null)
        => new Def { kind = Kind.Unique, chapter = chapter, target = target, text = text, hint = hint,
                     weapon = weapon, skill = skill, before = before, noCast = noCast };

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
            int k = 0;
            foreach (Def u in UniqueTable)
            {
                if (u.chapter != n) continue;
                k++;
                all.Add(new Def
                {
                    id = $"c{n}_u{k}", kind = Kind.Unique, chapter = n, continent = c, stage = c.stages[c.stages.Count - 1],
                    target = u.target, weapon = u.weapon, skill = u.skill, before = u.before, noCast = u.noCast, text = u.text, hint = u.hint,
                });
            }
        }
    }

    // ★ 敵が倒れた時（BattleRecord）：その敵が相手のユニークの実績の条件を調べて、満たしていれば印を付ける
    //   （「先に倒す」は、倒した敵をまだ BattleRecord.Kills に入れる前に呼ぶ）
    public static void OnKill(string enemyId)
    {
        if (string.IsNullOrEmpty(enemyId)) return;
        foreach (Def d in All)
        {
            if (d.kind != Kind.Unique || d.target != enemyId || IsMet(d)) continue;
            if (d.weapon != null && !BattleRecord.HasWeapon(d.weapon)) continue;
            if (d.skill != null && !BattleRecord.HasSkill(d.skill)) continue;
            if (d.before != null && !BattleRecord.AliveNow(d.before)) continue;   // 相方がまだ立っている（同じ波にいる）
            if (d.noCast != null && BattleRecord.Casts(enemyId, d.noCast) > 0) continue;
            StoryProgress.SetFlag(MetPrefix + d.id);
            Debug.Log($"実績（ユニーク）を満たした：{d.text}");
        }
    }

    // ユニークの札に出す文：満たした → 全文、章を踏破した → ヒント、まだ → 「？？？」
    public static string UniqueText(Def d)
    {
        if (d == null) return "";
        if (IsMet(d) || IsClaimed(d)) return d.text;
        if (d.continent != null && d.continent.IsCleared) return d.hint;
        return "？？？";
    }

    public static string Icon(Def d) => d == null ? "trophy" : d.kind == Kind.Chapter ? "crown" : d.kind == Kind.Unique ? "star" : "trophy";

    public static bool IsMet(Def d)
    {
        if (d == null) return false;
        if (d.kind == Kind.Unique) return StoryProgress.HasFlag(MetPrefix + d.id);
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
        if (d.kind == Kind.Unique) return d.text;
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
            if (d.kind != Kind.Unique && IsMet(d)) StoryProgress.SetFlag(ClaimPrefix + d.id);
        StoryProgress.SetFlag(InitFlag);
        return true;
    }
}
