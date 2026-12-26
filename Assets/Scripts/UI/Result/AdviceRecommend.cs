using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ゲームオーバーの「おすすめ」（2026-11-01）
//   助言（GameOverAdvice）に合う武器・スキルを、図鑑で見つけている物の中から選ぶ。
//   助言ごとに欲しい性質（キー）を決め、当てはまる数が多い物から。同じなら持っている物・レア度の高い物を先に
//   キー：phys_def 物理の守り / magic_def 魔法の守り / ranged 遠距離の攻撃 / melee 近接の攻撃 /
//         magic_atk 魔法の攻撃 / magic_ranged 魔法の遠距離 / phys_atk 物理の攻撃 / def_down 防御を下げる /
//         many_hits 手数が多い / heavy 1発が重い遠距離 / knock 押し返す近接 /
//         heal 回復のスキル / shield 守り・無敵・よけのスキル / area 範囲の攻撃スキル / single 遠くの1体を狙うスキル
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class AdviceRecommend
{
    public const int MaxWeapons = 3, MaxSkills = 2;

    // 敵の名前（Prefab の名前の始め）→ 欲しい性質。GameOverAdvice.Table と同じ敵
    public static readonly Dictionary<string, string> Wants = new Dictionary<string, string>
    {
        { "ドワーフの王", "def_down heavy heal shield" },
        { "鍛冶の名工", "magic_ranged many_hits" },
        { "鉱山の親方", "melee shield" },
        { "近衛の重装兵", "def_down magic_atk heavy" },
        { "ルーン刻み", "phys_atk magic_def" },
        { "ドワーフの石弓兵", "phys_def ranged" },
        { "発破頭", "shield melee" },
        { "ドワーフの発破師", "phys_def melee" },
        { "鉱山の呪い師", "heavy shield" },
        { "エルフの王子の分身", "magic_def melee area" },
        { "王子の分身・剣", "magic_def melee area" },
        { "守り人", "heavy heal" },
        { "樹の巫女", "phys_atk" },
        { "浅瀬の弓長", "magic_def" },
        { "エルフの鷹匠", "melee" },
        { "大鹿", "many_hits" },
        { "魔族の動物使い", "heavy melee phys_def" },
        { "村長", "ranged melee single" },
        { "村の門番", "phys_def" },
        { "占い師", "shield heavy" },
        { "聖職者", "heavy single" },
        { "熊", "knock" },
        { "狼", "knock many_hits" },
        { "見回り兵_弓", "phys_def" },
        { "狩人", "phys_def" },
        { "猪", "knock" },
        { "鴉", "melee area" },
    };
    public const string GeneralWants = "phys_def magic_def heal shield";

    static readonly HashSet<SkillType> Heal = new HashSet<SkillType>
    {
        SkillType.Heal, SkillType.AutoHeal, SkillType.PrayerLight, SkillType.HealingDrops, SkillType.CheekPouch,
        SkillType.SaplingBlessing, SkillType.MorningDew, SkillType.ForestBreath, SkillType.LifeSeed, SkillType.ForestGrace, SkillType.StoutAle,
    };
    static readonly HashSet<SkillType> Shield = new HashSet<SkillType>
    {
        SkillType.Barrier, SkillType.LeafGuard, SkillType.BubbleGuard, SkillType.AntlerWard, SkillType.TreeVeil, SkillType.IronWall,
        SkillType.MountainGuard, SkillType.UnyieldingAntler, SkillType.HareDodge, SkillType.FeatherHide, SkillType.BarkStance,
    };
    static readonly HashSet<SkillType> Area = new HashSet<SkillType>
    {
        SkillType.ArrowRain, SkillType.NoCrossRope, SkillType.LightArrowRain, SkillType.GroundRumble, SkillType.Rockfall, SkillType.GreatCaveIn,
        SkillType.Explosion, SkillType.CrowFlock,   // ★ 2026-11-18 Howl（群猟）は範囲のスキルではなくなったので外した
    };
    static readonly HashSet<SkillType> Single = new HashSet<SkillType>
    {
        SkillType.BoarCharge, SkillType.Dive, SkillType.SpiralLance, SkillType.Laser, SkillType.StarFire, SkillType.Fireball,
    };

    public static void Pick(string wants, List<WeaponData> weapons, List<SkillData> skills)
    {
        weapons.Clear(); skills.Clear();
        if (string.IsNullOrEmpty(wants)) return;
        string[] keys = wants.Split(' ');
        if (EncyclopediaDatabase.Weapons == null || EncyclopediaDatabase.Weapons.Count == 0) EncyclopediaDatabase.Build();

        var wScored = new List<(WeaponData d, int score, bool owned)>();
        foreach (EncyclopediaDatabase.WeaponEntry e in EncyclopediaDatabase.Weapons)
        {
            if (e == null || e.data == null || !EncyclopediaDatabase.IsKnown(e)) continue;
            int s = 0;
            foreach (string k in keys) if (Match(e.data, k)) s++;
            if (s > 0) wScored.Add((e.data, s, EncyclopediaDatabase.IsOwned(e.data)));
        }
        wScored.Sort((a, b) =>
        {
            int c = b.score.CompareTo(a.score);
            if (c == 0) c = b.owned.CompareTo(a.owned);
            if (c == 0) c = ((int)b.d.rarity).CompareTo((int)a.d.rarity);
            return c;
        });
        for (int i = 0; i < wScored.Count && weapons.Count < MaxWeapons; i++) weapons.Add(wScored[i].d);

        var sScored = new List<(SkillData d, int score, bool owned)>();
        foreach (EncyclopediaDatabase.SkillEntry e in EncyclopediaDatabase.Skills)
        {
            if (e == null || e.data == null || !EncyclopediaDatabase.IsKnown(e)) continue;
            int s = 0;
            foreach (string k in keys) if (Match(e.data, k)) s++;
            if (s > 0) sScored.Add((e.data, s, EncyclopediaDatabase.IsOwned(e.data)));
        }
        sScored.Sort((a, b) =>
        {
            int c = b.score.CompareTo(a.score);
            if (c == 0) c = b.owned.CompareTo(a.owned);
            if (c == 0) c = b.d.rarity.CompareTo(a.d.rarity);
            return c;
        });
        for (int i = 0; i < sScored.Count && skills.Count < MaxSkills; i++) skills.Add(sScored[i].d);
    }

    // ★ 2026-11-19 負けた画面のおすすめに添える短い言葉（欲しい性質のうち、最初に当てはまる物）
    static readonly Dictionary<string, string> Words = new Dictionary<string, string>
    {
        { "phys_def", "物理防御" }, { "magic_def", "魔法防御" }, { "ranged", "遠距離" }, { "melee", "近接" },
        { "magic_atk", "魔法" }, { "magic_ranged", "魔法・遠距離" }, { "phys_atk", "物理" }, { "def_down", "防御ダウン" },
        { "many_hits", "連撃" }, { "heavy", "重い一撃" }, { "knock", "押し返し" },
        { "heal", "回復" }, { "shield", "守り" }, { "area", "範囲" }, { "single", "単体" },
    };

    public static string Word(WeaponData w, string wants)
    {
        if (w == null || string.IsNullOrEmpty(wants)) return "";
        foreach (string k in wants.Split(' '))
            if (Match(w, k) && Words.TryGetValue(k, out string word)) return word;
        return "";
    }

    public static string Word(SkillData s, string wants)
    {
        if (s == null || string.IsNullOrEmpty(wants)) return "";
        foreach (string k in wants.Split(' '))
            if (Match(s, k) && Words.TryGetValue(k, out string word)) return word;
        return "";
    }

    static bool Match(WeaponData w, string key)
    {
        bool atk = w.weaponType == WeaponType.Attack, def = w.weaponType == WeaponType.Defense;
        bool melee = w.moveType == WeaponMoveType.Melee;
        bool magic = w.element == WeaponElement.Magic, phys = w.element == WeaponElement.Physical;
        switch (key)
        {
            case "phys_def": return def && phys;
            case "magic_def": return def && magic;
            case "ranged": return atk && !melee;
            case "melee": return atk && melee;
            case "magic_atk": return atk && magic;
            case "magic_ranged": return atk && magic && !melee;
            case "phys_atk": return atk && phys;
            case "def_down": return atk && (w.armorShred > 0f || Engravings.IsFavorite(w, UniqueEffectType.DefenseDown));   // ★ 2026-11-01 得意な刻印で
            case "many_hits": return atk && (w.burstCount > 1 || (melee && w.slashCount >= 3));
            case "heavy": return atk && !melee && w.burstCount <= 1;
            case "knock": return atk && melee && w.hitKnockback >= 1.5f;
        }
        return false;
    }

    static bool Match(SkillData s, string key)
    {
        switch (key)
        {
            case "heal": return Heal.Contains(s.skillType);
            case "shield": return Shield.Contains(s.skillType);
            case "area": return Area.Contains(s.skillType);
            case "single": return Single.Contains(s.skillType);
        }
        return false;
    }

}
