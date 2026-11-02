using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static SkillsKit;

// ★ 7章（流刑の島）のスキル9個を作り、敵に持たせる（2026-11-02。値は【仮】）
//   毒霧・牢獄・墨の帳・溶岩溜まり・処刑場・猛毒の沼・対等の卓＝FieldSkill（FieldZone）、擬態・丸呑み＝CreatureSkills
public static class Chapter7SkillsMenu
{
    static System.Action<SkillBase> Field(FieldZone.Kind kind, float radius, float distance, float seconds, float tickRate, Color color, string look, SkillsKit k,
        int maxStacks = 5, float grow = 0f, bool self = false)
        => s =>
        {
            FieldSkill f = (FieldSkill)s;
            f.kind = kind; f.radius = radius; f.distance = distance; f.seconds = seconds; f.tickRate = tickRate; f.color = color;
            f.look = look != null ? k.Fx(look) : null; f.maxStacks = maxStacks; f.growPerSecond = grow; f.aroundSelf = self;
        };

    static List<Def> Defs(SkillsKit k) => new List<Def>
    {
        new Def { type = SkillType.PoisonMist, file = "PoisonMist", name = "毒霧", component = typeof(FieldSkill),
            description = "6秒、狙った所に毒の霧。中の敵に毒が重なる（5つまで。防御を無視して削る）。蛙が使うと、霧の中でこちらに毒が重なる",
            setup = Field(FieldZone.Kind.Poison, 2.2f, 4f, 6f, 0.12f, new Color(0.55f, 0.95f, 0.3f, 0.9f), null, k),
            rarity = 1, cost = 12, cooldown = Same(16), mp = Mp(25), baseDamage = Up(8, 16), attackRef = Up(0.3f, 0.5f), range = Up(1, 1.2f), duration = Up(1, 1.2f),
            enemies = new[] { "毒沼の蛙" }, enemyCooldown = 11, firstUse = 3, target = SkillTargetType.PlayerPosition },
        new Def { type = SkillType.Prison, file = "Prison", name = "牢獄", component = typeof(FieldSkill),
            description = "8秒、円の中の敵は遅くなり、外へ出られない（牢番が使うと、円に入った武器が遅くなる）",
            setup = Field(FieldZone.Kind.Prison, 2.4f, 4f, 8f, 0f, new Color(0.6f, 0.6f, 0.7f, 0.9f), "prison_bars", k),
            rarity = 2, cost = 12, cooldown = Same(24), mp = Mp(30), range = Up(1, 1.2f), duration = Up(1, 1.2f),
            enemies = new[] { "牢番の囚人" }, enemyCooldown = 14, firstUse = 3, target = SkillTargetType.PlayerPosition },
        new Def { type = SkillType.InkVeil, file = "InkVeil", name = "墨の帳", component = typeof(FieldSkill),
            description = "8秒、円の中に墨の霧。外から飛び込む敵の弾が消える（大蛸が使うと、霧の中の敵に遠距離が届かない）",
            setup = Field(FieldZone.Kind.Ink, 2.4f, 3f, 8f, 0f, new Color(0.2f, 0.2f, 0.3f, 0.9f), "ink_cloud", k),
            rarity = 2, cost = 12, cooldown = Same(26), mp = Mp(30), range = Up(1, 1.2f), duration = Up(1, 1.2f),
            enemies = new[] { "墨吐きの大蛸" }, enemyCooldown = 15, firstUse = 2 },
        new Def { type = SkillType.LavaPool, file = "LavaPool", name = "溶岩溜まり", component = typeof(FieldSkill),
            description = "8秒、自分の周りが焼ける。近づく敵に強い持続ダメージ。自分も毎秒最大HPの1%を失う（火山とかげの周りは近接の武器が傷つく。遠距離で攻める）",
            setup = Field(FieldZone.Kind.Lava, 1.8f, 0f, 8f, 0.25f, new Color(1f, 0.5f, 0.15f, 0.9f), "lava_ring", k, self: true),
            rarity = 2, cost = 14, cooldown = Same(30), mp = Mp(20), baseDamage = Up(10, 18), attackRef = Up(0.35f, 0.6f), range = Up(1, 1.2f), duration = Up(1, 1.2f),
            enemies = new[] { "火山とかげ" }, enemyCooldown = 16, firstUse = 2 },
        new Def { type = SkillType.ExecutionGround, file = "ExecutionGround", name = "処刑場", component = typeof(FieldSkill),
            description = "6秒、円の中のHPが20%以下の敵をすぐ倒す（ボスは除く。首切り役人が使っても、プレイヤー本人には効かない）",
            setup = Field(FieldZone.Kind.Execution, 2.4f, 4f, 6f, 0f, new Color(0.8f, 0.2f, 0.2f, 0.9f), "executioner_axe", k),
            rarity = 2, cost = 14, cooldown = Same(28), mp = Mp(35), range = Up(1, 1.2f), duration = Up(1, 1.2f),
            enemies = new[] { "首切り役人の囚人" }, enemyCooldown = 16, firstUse = 4, target = SkillTargetType.PlayerPosition },
        new Def { type = SkillType.Mimicry, file = "Mimicry", name = "擬態", component = typeof(MimicrySkill),
            description = "自動：HPが50%を切ると4秒、狙われなくなる（範囲の攻撃は当たる）。とかげが使うと消えたように狙えなくなる。範囲のスキルで叩く",
            setup = s => { MimicrySkill m = (MimicrySkill)s; m.seconds = 4f; m.hpBelow = 0.5f; },
            rarity = 1, cost = 10, cooldown = Same(40), mp = Mp(0), duration = Up(1, 1.3f),
            enemies = new[] { "擬態とかげ" }, enemyCooldown = 20, firstUse = 1 },
        new Def { type = SkillType.SwallowWhole, file = "SwallowWhole", name = "丸呑み", component = typeof(SwallowWholeSkill),
            description = "敵1体を5秒飲み込んで戦いから外し、吐き出す時に大ダメージ（ボスは飲めない）。大顎の主が使うと、こちらの武器を1本5秒飲み込む",
            setup = s => { SwallowWholeSkill w = (SwallowWholeSkill)s; w.seconds = 5f; w.range = 3.5f; w.jawSprite = null; },
            rarity = 2, cost = 14, cooldown = Same(25), mp = Mp(35), baseDamage = Up(40, 70), attackRef = Up(1.2f, 1.8f), range = Up(1, 1.2f), duration = Up(1, 1.2f),
            enemies = new[] { "大顎の主" }, enemyCooldown = 14, firstUse = 4, steal = 0.1f },
        new Def { type = SkillType.DeadlySwamp, file = "DeadlySwamp", name = "猛毒の沼", component = typeof(FieldSkill),
            description = "毒霧の上位。沼が広がり続け、中の毒は10まで重なる",
            setup = Field(FieldZone.Kind.Swamp, 1.8f, 4f, 8f, 0.12f, new Color(0.6f, 0.3f, 0.8f, 0.9f), null, k, maxStacks: 10, grow: 0.3f),
            rarity = 3, cost = 16, cooldown = Same(30), mp = Mp(45), baseDamage = Up(10, 20), attackRef = Up(0.35f, 0.6f), range = Up(1, 1.2f), duration = Up(1, 1.2f),
            enemies = new[] { "毒沼の女王" }, enemyCooldown = 16, firstUse = 4, steal = 0.1f, target = SkillTargetType.PlayerPosition },
        new Def { type = SkillType.TableOfEquals, file = "TableOfEquals", name = "対等の卓", component = typeof(FieldSkill),
            description = "8秒、領域の中では数の差が消える。プレイヤーが使うと、中の敵は1体ずつしか攻撃できない。リーダーが使うと、こちらの武器は2本しか攻撃できない（スキルは止められない）",
            setup = Field(FieldZone.Kind.Table, 3.0f, 2f, 8f, 0f, new Color(0.9f, 0.85f, 0.6f, 0.9f), null, k),
            rarity = 3, cost = 18, cooldown = Same(40), mp = Mp(45), range = Up(1, 1.2f), duration = Up(1, 1.2f),
            enemies = new[] { "島のリーダー" }, enemyCooldown = 18, firstUse = 5, steal = 0.1f, target = SkillTargetType.PlayerPosition },
    };

    static readonly string[] Enemies =
    {
        "棍棒の戦士", "投石の戦士", "剛弓の戦士", "吹き矢の狩人", "黒曜の剣士", "骨盾の呪い師", "牢番の囚人", "首切り役人の囚人",
        "毒沼の蛙", "墨吐きの大蛸", "火山とかげ", "擬態とかげ", "大顎の主", "毒沼の女王", "島のリーダー",
    };

    [MenuItem("Tools/スキル/7章のスキルを作って敵に持たせる")]
    public static void Build()
    {
        SkillsKit k = new SkillsKit(7);
        k.Build(Defs(k), Enemies);
    }
}
