using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 敵ごとの手直し（2026-11-13）。Prefab は開発者の手元で変わっているので触らず、出現時（EnemyController.Awake。ステージの倍率を掛ける前）にコードで当てる
//   聖職者：祈りの灯の輪に自分も入って回復・被ダメージ軽減を受け、村長と離れて戦う今は削りにくかった
//     → 回復と軽減を受けない（healImmune）、HP 35→24、防御 6→2
//   狼・熊：遠吠え・荒熊の怒りを奪える確率が 0.2 で、ほかのスキル（0.1）よりかなり高かった → 0.1
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class EnemyTuning
{
    public static void Apply(EnemyController e)
    {
        if (e == null) return;
        string n = e.gameObject.name;
        int k = n.IndexOf("(Clone)"); if (k >= 0) n = n.Substring(0, k);
        n = n.Trim();
        switch (n)
        {
            case "聖職者":
            case "聖職者_礼拝堂":   // ★ 2026-11-15 8 面の村長戦の個体（ルチア）。強さは聖職者と同じ
                e.healImmune = true;
                e.maxHP = 24f;
                e.defensePower = 2f;
                break;
            case "狼":
            case "熊":
                SetSkillSteal(e, 0.1f);
                break;
            // ★ 2026-12-21 3 章のボスの元の HP（11/16 の難しさの見直しで面の倍率と一緒に決めた値。Prefab には入っていなかった。docs/CHAPTER3_FINISH.md §4）
            case "鉱山の親方": e.maxHP = 300f; break;
            case "鍛冶の名工": e.maxHP = 270f; break;
            case "ドワーフの王": e.maxHP = 560f; break;
            case "エルフの王子の分身":
                // ★ 2026-12-16 分身の写しは 12 秒いるのに、CT が使った時から 14 秒で、写しのいない時間が 2 秒しかなかった（開発者「スキルのクールタイム短すぎる？」）
                //   写しが消えてから 14 秒（12＋14＝26 秒）。Prefab は触らない
                SetSplitCooldown(e, 26f);
                break;
        }
        // ★ 2026-12-15 敵のタイプ（docs/WEAPON_ENEMY_TYPES_PLAN.md §7）。0 章（チュートリアル）には掛けない
        if (Chapter0.IsPlaying) { e.moveStyle = StyleOf(n); return; }
        switch (n)
        {
            // 装甲の大物：1 発ごとに引く。小さな弾・連射は効きにくく、重い一撃が効く
            case "熊": e.defensePower = Mathf.Max(e.defensePower, 4f); break;
            case "木こり": e.defensePower = Mathf.Max(e.defensePower, 3f); break;
            case "エルフの騎士": e.defensePower = Mathf.Max(e.defensePower, 6f); break;
            case "大鹿": e.defensePower = Mathf.Max(e.defensePower, 5f); break;
            // ★ 2026-12-21 3 章（docs/CHAPTER3_FINISH.md §2）
            case "酒樽運び": e.defensePower = Mathf.Max(e.defensePower, 5f); break;   // 装甲の大物
            case "岩とかげ": e.GiveShell(6, 0.2f); break;   // 硬い殻：6 回当たると割れ、防御は 1/5 に
            // 大きく揺れる：遅い弾は外れる。速い弾・近接が効く
            case "野うさぎ":
            case "狐":
            case "エルフの剣士":
                e.zigzagAmplitude *= 1.8f;
                break;
        }
        // ★ 2026-12-16 動きの個性（EnemyMoveStyles.cs・docs/WEAPON_ENEMY_TYPES_PLAN.md §9）
        e.moveStyle = StyleOf(n);
        // ★ 2026-12-15 タイプごとの体力・攻撃力（開発者「他の敵もタイプによって攻撃力や体力を調整して」）。
        //   役目がはっきり出るように：前で受ける敵は硬く弱く、後ろから撃つ敵・狙撃手・速い敵は脆く。群れは EnemySpawnEntry.share で別に下げる
        if (TypeScale.TryGetValue(n, out (float hp, float power) t))
        {
            e.maxHP *= t.hp;
            e.basePower *= t.power;
        }
    }

    // 名前 → 動きの個性（1〜2 章）。出す側（EnemySpawner）も、塊で出すかを見るのに使う
    public static EnemyMoveStyle StyleOf(string name)
    {
        if (name == "狐") return EnemyMoveStyle.Skitter;   // 0 章でも同じ走り方
        if (Chapter0.IsPlaying) return EnemyMoveStyle.None;
        switch (name)
        {
            case "見回り兵_弓": return EnemyMoveStyle.Sentry;
            case "木こり": return EnemyMoveStyle.Hewer;
            case "羊飼い": return EnemyMoveStyle.Whirler;
            case "狩人": return EnemyMoveStyle.Snipe;
            case "漁師": return EnemyMoveStyle.Harpoon;
            case "見張り番": return EnemyMoveStyle.Lookout;
            case "盾兵": return EnemyMoveStyle.Guard;
            case "聖職者": return EnemyMoveStyle.Tend;   // ルチア（聖職者_礼拝堂）は別
            case "見回り兵_槍": return EnemyMoveStyle.File;
            case "農民": return EnemyMoveStyle.Row;
            case "草刈りの娘": return EnemyMoveStyle.Stalk;
            case "名もなき民": return StoryProgress.CurrentStageChapter == 1 ? EnemyMoveStyle.Huddle : EnemyMoveStyle.None;   // ほかの章は、その章の姿を決める時に
            case "ドワーフの鉱夫":
            case "坑道の衛兵": case "古参の盾持ち":
            case "エルフの盾持ち": case "エルフの障壁番":
                return EnemyMoveStyle.March;
            case "狼":
                return EnemyMoveStyle.Prowl;
            case "鴉": case "蛙":
                return EnemyMoveStyle.Pack;
            case "エルフの剣士": case "鹿": case "エルフの槍衛士":
                return EnemyMoveStyle.Leap;
            case "エルフの魔弓手": case "ドワーフの石弓兵":
                return EnemyMoveStyle.Strafe;
            case "エルフの見習い術士": case "エルフの魔導士": case "ドワーフの発破師":
                return EnemyMoveStyle.HitAndRun;
            case "土竜":
                return EnemyMoveStyle.Burrow;
        }
        return EnemyMoveStyle.None;
    }

    // 名前 → （体力の倍率, 攻撃力の倍率）。docs/WEAPON_ENEMY_TYPES_PLAN.md §7
    static readonly System.Collections.Generic.Dictionary<string, (float, float)> TypeScale =
        new System.Collections.Generic.Dictionary<string, (float, float)>
    {
        // 盾の列（前衛）：硬いが弱い
        ["盾兵"] = (1.25f, 0.8f), ["エルフの盾持ち"] = (1.25f, 0.8f), ["エルフの障壁番"] = (1.25f, 0.8f),
        // 後衛（盾の後ろから撃つ・治す）：脆い
        ["羊飼い"] = (0.85f, 1f), ["見張り番"] = (0.85f, 1f), ["見回り兵_弓"] = (0.85f, 1f),
        ["エルフの弓兵"] = (0.85f, 1f), ["エルフの見習い術士"] = (0.85f, 1f), ["エルフの癒し手"] = (0.85f, 1f),
        // 狙撃手：とても脆いが痛い（★ 攻撃 ×1.2→×1.1、速い敵 ×1.15→×1.05：2 章 2 面で前より HP の減りが 80〜100 多かったため）
        ["狩人"] = (0.75f, 0.9f), ["漁師"] = (0.75f, 1.1f), ["エルフの魔弓手"] = (0.75f, 1.1f),
        // 弾幕：弾が多い分、1 発は弱い
        ["エルフの魔術師"] = (0.9f, 0.85f), ["エルフの魔導士"] = (0.9f, 0.85f),
        // 大きく揺れる：当てにくい分、脆い
        ["野うさぎ"] = (0.85f, 1f), ["狐"] = (0.85f, 1f), ["エルフの剣士"] = (0.85f, 1f), ["エルフの斥候"] = (0.85f, 1f),
        // 速い・飛び込む：脆いが痛い
        ["鷹"] = (0.8f, 1.05f), ["鹿"] = (0.8f, 1.05f), ["エルフの槍衛士"] = (0.8f, 1.05f),
        // 取り囲む（狼）：数で来る分、少し脆い
        ["狼"] = (0.85f, 1f),
        // 装甲の大物：装甲に加えて少し大きく、痛い
        ["熊"] = (1.1f, 1.1f), ["木こり"] = (1.1f, 1.1f), ["エルフの騎士"] = (1.1f, 1.1f), ["大鹿"] = (1.1f, 1.1f),
        // ★ 2026-12-21 3 章（docs/CHAPTER3_FINISH.md §2）
        ["坑道の衛兵"] = (1.25f, 0.8f), ["古参の盾持ち"] = (1.25f, 0.8f),
        ["ルーン刻み"] = (0.85f, 1f), ["鉱山の呪い師"] = (0.85f, 1f), ["炉の番人"] = (0.85f, 1f), ["坑道の案内人"] = (0.85f, 1f), ["発破頭"] = (0.85f, 1f),
        ["ドワーフの石弓兵"] = (0.75f, 1.1f), ["ドワーフの発破師"] = (0.85f, 1f),
        ["ドワーフの鍛冶屋"] = (1.1f, 1.1f), ["近衛の重装兵"] = (1.1f, 1.1f), ["酒樽運び"] = (1.1f, 1.1f),
        ["酒場の用心棒"] = (0.8f, 1.05f), ["土竜"] = (0.85f, 1f), ["岩とかげ"] = (0.9f, 1f),
        // 隊列（見回り兵の槍・農民）は隊列を作る時に決める。群れ（名もなき民・鴉・蛙）は取り分で下げている
    };

    static void SetSplitCooldown(EnemyController e, float seconds)
    {
        EnemySkillController sc = e.GetComponent<EnemySkillController>();
        if (sc == null) return;
        foreach (EnemySkillSlot s in sc.skillSlots)
            if (s != null && s.skillData != null && s.skillData.skillPrefab != null && s.skillData.skillPrefab.GetComponent<SplitImageSkill>() != null)
                s.cooldownOverride = Mathf.Max(s.cooldownOverride, seconds);
    }

    static void SetSkillSteal(EnemyController e, float chance)
    {
        EnemySkillController sc = e.GetComponent<EnemySkillController>();
        if (sc == null) return;
        foreach (EnemySkillSlot s in sc.skillSlots)
            if (s != null && s.stealChance > chance) s.stealChance = chance;
    }
}
