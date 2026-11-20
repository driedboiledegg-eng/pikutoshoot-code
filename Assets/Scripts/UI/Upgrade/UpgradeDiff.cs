using UnityEngine;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 強化で変わる所だけを行にして返す（2026-11-19。docs/ADVICE_SESSION_FEEDBACK.md §7）
//   作業台の「変わる所」・強化した直後の札・まとめて強化の後の一覧が、同じこの行を使う。
//   載せるのは「変わった数字」と「新しく手に入った物（刻印・紋の枠、スキル・アクセサリの効果）」だけ。
//   変わらない数字は載せない。行は大事な順（先頭がいちばん大きな変化）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class UpgradeDiff
{
    public class Row
    {
        public string label;
        public string before, after;          // 前・今（新しく手に入った物は after だけ）
        public string delta;                  // 金色の札に出す差（「+11」「−2」）。無ければ出さない
        public bool isNew;                    // 新しく手に入った物
        public bool count;                    // 数え上げられる（from → to を fmt で文字にする）
        public float from, to;
        public System.Func<float, string> fmt;
        public string At(float t) => count && fmt != null ? fmt(Mathf.Lerp(from, to, Mathf.Clamp01(t))) : after;
    }

    public static List<Row> Rows(object item, int fromLv, int toLv)
    {
        var rows = new List<Row>();
        if (item == null || toLv <= fromLv) return rows;
        if (item is InventoryItem w) Weapon(rows, w, fromLv, toLv);
        else if (item is SkillInventoryItem s) Skill(rows, s, fromLv, toLv);
        else if (item is AccessoryInventoryItem a) Accessory(rows, a, fromLv, toLv);
        return rows;
    }

    // いちばん大きな変化を 1 行で（まとめて強化の後の一覧）
    public static string Biggest(object item, int fromLv, int toLv)
    {
        List<Row> rows = Rows(item, fromLv, toLv);
        if (rows.Count == 0) return "";
        Row r = rows[0];
        return r.isNew ? $"NEW　{r.label}　{r.after}" : $"{r.label}　{r.before} ＞ {r.after}";
    }

    // ─── 武器 ───
    static void Weapon(List<Row> rows, InventoryItem w, int a, int b)
    {
        WeaponData d = w.weaponData;
        if (d == null) return;
        WeaponLevelData la = d.GetLevelData(a), lb = d.GetLevelData(b);
        if (la == null || lb == null) return;
        if (HomeKinds.IsGuard(w)) Num(rows, "守り", la.defensePower, lb.defensePower, "0.#");
        else Num(rows, "理論火力", HomeKinds.WeaponFirePower(w, a), HomeKinds.WeaponFirePower(w, b), "0");
        Num(rows, "会心", la.criticalRate * 100f, lb.criticalRate * 100f, "0", "", "%");
        Num(rows, "会心の倍率", la.criticalMultiplier, lb.criticalMultiplier, "0.#", "×");
        Num(rows, "同時に狙う数", la.maxTargetCount, lb.maxTargetCount, "0");
        Num(rows, "防げる弾の数", la.maxBulletIntercept, lb.maxBulletIntercept, "0");
        Num(rows, "敵の防御を貫く", la.defenseBreakRate * 100f, lb.defenseBreakRate * 100f, "0", "", "%");
        Num(rows, "1発の上限", la.maxDamagePercent, lb.maxDamagePercent, "0", "", "%");
        // 新しく開いた刻印の枠
        for (int slot = 0; slot < Engravings.Slots; slot++)
            if (!EngraveOpen(d, a, slot) && EngraveOpen(d, b, slot))
                rows.Add(new Row { label = "刻印の枠", after = Engravings.SlotName(slot), isNew = true });
    }

    static bool EngraveOpen(WeaponData d, int level, int slot) =>
        Engravings.SlotExists(d, level, slot) && Engravings.OpenLevel(d.rarity, slot) <= level;

    // ─── スキル ───
    static void Skill(List<Row> rows, SkillInventoryItem s, int a, int b)
    {
        SkillData d = s.skillData;
        if (d == null) return;
        SkillLevelData la = d.GetLevelData(a), lb = d.GetLevelData(b);
        if (la == null || lb == null) return;
        SkillBase body = d.skillPrefab != null ? d.skillPrefab.GetComponent<SkillBase>() : null;

        Num(rows, "理論火力", HomeKinds.SkillPower(d, a), HomeKinds.SkillPower(d, b), "0");
        // 回復：合計（すぐ＋持続）が出せるスキルは合計、出せなければ式
        float maxHP = PlayerController.LastMaxHP;
        if (body != null && body.Preview(la, a, maxHP, out SkillBase.Outcome oa) && body.Preview(lb, b, maxHP, out SkillBase.Outcome ob) && (oa.heal > 0.5f || ob.heal > 0.5f))
            Num(rows, "回復", oa.heal, ob.heal, "0");
        else
            Txt(rows, "回復", HomeKinds.SkillHealText(la), HomeKinds.SkillHealText(lb));
        if (body == null || !body.IsPassive)
        {
            Num(rows, "MP", la.mpCost, lb.mpCost, "0");
            Num(rows, "CT", la.cooldown, lb.cooldown, "0.#", "", "秒");
        }
        if (body == null || body.PlayerUsesRange) Num(rows, "範囲", la.rangeMultiplier, lb.rangeMultiplier, "0.##", "×");
        if (body == null || body.PlayerUsesDuration) Num(rows, "持続", la.durationMultiplier, lb.durationMultiplier, "0.##", "×");
        Num(rows, "コスト", SkillEngravings.CostAt(s, a), SkillEngravings.CostAt(s, b), "0");

        // 効き目（スキルごとの行）。値が変わった行と、新しく増えた行
        if (body != null)
        {
            var now = new List<(string label, string value)>();
            var after = new List<(string label, string value)>();
            body.Describe(now, la, a);
            body.Describe(after, lb, b);
            foreach (var (label, value) in after)
            {
                if (string.IsNullOrEmpty(label) || rows.Exists(r => r.label == label)) continue;
                int at = now.FindIndex(n => n.label == label);
                if (at < 0) rows.Add(new Row { label = label, after = value, isNew = true });
                else Txt(rows, label, now[at].value, value);
            }
        }
        // 新しく付いた効果
        for (int l = a + 1; l <= b; l++)
        {
            SkillLevelData ld = d.GetLevelData(l);
            if (ld == null || ld.unlockedEffects == null) continue;
            foreach (SkillUniqueEffect e in ld.unlockedEffects)
                if (e != null) rows.Add(new Row { label = "効果", after = SkillDetailPanelUI.EffectLabel(e.effectType, e.effectValue), isNew = true });
        }
        // 新しく開いた紋の枠
        for (int slot = 0; slot < SkillEngravings.Slots; slot++)
        {
            int open = SkillEngravings.OpenLevel(slot);
            if (open > a && open <= b) rows.Add(new Row { label = "紋の枠", after = SkillEngravings.SlotName(slot), isNew = true });
        }
    }

    // ─── アクセサリ ───
    static void Accessory(List<Row> rows, AccessoryInventoryItem acc, int a, int b)
    {
        AccessoryData d = acc.accessoryData;
        if (d == null) return;
        AccessoryLevelData la = d.GetLevelData(a), lb = d.GetLevelData(b);
        if (la != null && lb != null)
        {
            Num(rows, "最大HP", la.hpBonus, lb.hpBonus, "0.#", "+");
            Num(rows, "攻撃力", la.attackBonus, lb.attackBonus, "0.#", "+");
            Num(rows, "防御力", la.defenseBonus, lb.defenseBonus, "0.#", "+");
        }
        // 効果は種類ごとの合計で比べる
        Dictionary<AccessoryEffectType, float> sa = Sum(d, a), sb = Sum(d, b);
        foreach (var kv in sb)
        {
            AccessoryEffectType t = kv.Key;
            string name = HomeKinds.AccessoryEffectName(t);
            string vb = HomeKinds.AccessoryEffectValue(t, kv.Value);
            if (!sa.TryGetValue(t, out float va))
            {
                rows.Add(new Row { label = name, after = vb, isNew = true });
                continue;
            }
            string vaText = HomeKinds.AccessoryEffectValue(t, va);
            if (vaText == vb) continue;
            rows.Add(new Row { label = name, before = vaText, after = vb, count = true, from = va, to = kv.Value, fmt = v => HomeKinds.AccessoryEffectValue(t, v) });
        }
    }

    static Dictionary<AccessoryEffectType, float> Sum(AccessoryData d, int level)
    {
        var sum = new Dictionary<AccessoryEffectType, float>();
        List<AccessoryUniqueEffect> list = d.GetAllEffects(level);
        if (list == null) return sum;
        foreach (AccessoryUniqueEffect e in list)
        {
            if (e == null) continue;
            sum.TryGetValue(e.effectType, out float v);
            sum[e.effectType] = v + e.effectValue;
        }
        return sum;
    }

    // ─── 行を足す ───
    // 数字の行。見た目（書式を通した文字）が同じなら載せない
    static void Num(List<Row> rows, string label, float a, float b, string format, string prefix = "", string suffix = "")
    {
        string sa = a.ToString(format), sb = b.ToString(format);
        if (sa == sb) return;
        float diff = b - a;
        rows.Add(new Row
        {
            label = label,
            before = prefix + sa + suffix,
            after = prefix + sb + suffix,
            delta = (diff > 0f ? "+" : "−") + Mathf.Abs(diff).ToString(format) + suffix,
            count = true, from = a, to = b,
            fmt = v => prefix + v.ToString(format) + suffix,
        });
    }

    // 文字の行（数え上げない）
    static void Txt(List<Row> rows, string label, string a, string b)
    {
        if (string.IsNullOrEmpty(b) || a == b) return;
        if (string.IsNullOrEmpty(a)) rows.Add(new Row { label = label, after = b, isNew = true });
        else rows.Add(new Row { label = label, before = a, after = b });
    }
}
