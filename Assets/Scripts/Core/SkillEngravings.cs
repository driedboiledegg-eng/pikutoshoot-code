using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ スキルの「紋」（限界突破の恩恵。2026-11-13。docs/SKILL_ENGRAVING_PLAN.md）
//   武器の刻印（Engravings）のスキル版。ただし紋はスキルの種類にではなく、スキルが通る共通の経路（チャンネル）に付く。
//   ・枠：0 便利（最初から）・1 型（突破1）・2 補1（突破2）・3 補2（突破4）。開いた枠にはその時ランダムで付く（空の枠はできない）
//   ・候補＝そのスキルが使う経路に属する紋だけ（SkillChannel。スキルの Prefab の SkillBase.Channels から）
//   ・型の枠は開く前から何が付くか決まっていて薄く見える（PredictMain。uniqueId から決める）
//   ・付け替えはカケラ 5 個（武器と同じ）。カケラはスキルを分解・材料にした時に、付いていた紋 1 つにつき 1 個
//   ・B：限界突破 1 回ごとにスキルコスト −1（下限は元の 6 割）。便利「身軽」でさらに −2
//   戦闘での効き目は SkillEngraveRuntime（Battle/Skills）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public enum SkillEngraveType
{
    None = 0,
    // 便利（使い勝手）
    Thrift = 1,        // 節約：MP −20%
    QuickReturn = 2,   // 早戻り：クールタイム −15%
    Instant = 3,       // 即応：ため半分
    Light = 4,         // 身軽：コスト −2
    Sense = 5,         // 気配：自動の条件がゆるい（HP +15%、近さ ×1.3）
    Momentum = 6,      // 弾み：使った直後 3 秒、武器が速い（×1.15）
    // 型（効き方を変える）
    Intimidate = 20,   // 威圧：発動時、周り 2.5 の敵を 0.5 秒すくませる
    Brace = 21,        // 備え：発動時、最大HPの 8% のシールド（4 秒）
    Echo = 22,         // 残響：当てた敵に 0.4 秒後もう一度、半分の威力
    Hunt = 23,         // 追い込み：当てた敵は 3 秒、受けるダメージ +15%
    FirstBlow = 24,    // 初撃：1 回の発動で最初に当てた 1 体に 1.5 倍
    Contagion = 25,    // 伝染：すくみ・遅さが、かかった敵の隣（1.5）にも半分の時間
    Afterglow = 26,    // 余韻：回復した相手は 3 秒、受けるダメージ −20%
    Overflow = 27,     // 溢れ：最大HPを越えた回復はシールドに（上限 最大HPの 20%、6 秒）
    Reinforce = 28,    // 増員：呼び出す数 +1
    // 補（数値）
    Power = 40,        // 力：威力 +15%
    Reach = 41,        // 広がり：範囲 +20%
    Lasting = 42,      // 長持ち：持続 +25%
    Bind = 43,         // 縛り：すくみ・遅さの時間 +30%
    Mend = 44,         // 癒し：回復 +20%
    Thick = 45,        // 厚み：シールド +20%
    Linger = 46,       // 居残り：呼び出した物が残る時間 +25%
    Deft = 47,         // 手際：自動の再発動（クールタイム）−10%
}

// スキルが通る経路。SkillBase.Channels が返す
[System.Flags]
public enum SkillChannel
{
    None = 0,
    Cast = 1,        // 発動（全部）
    Damage = 2,      // ダメージ
    Status = 4,      // 状態（すくみ・遅さ・押す・魅了）
    Heal = 8,        // 回復
    Buff = 16,       // 強化・シールド
    Summon = 32,     // 呼び出し（分身・獣・鷹・幻影）
    Auto = 64,       // 自動（条件で発動）
    Range = 128,     // 範囲を使う（PlayerUsesRange）
    Duration = 256,  // 持続を使う（PlayerUsesDuration）
}

public static class SkillEngravings
{
    public const int Slots = 4;
    public const int UtilSlot = 0, MainSlot = 1, SubFirst = 2;
    // ★ 2026-11-15 カケラは共通の素材。付け替えに要る数は枠で違う（武器と同じ）。付けられるのは手に入れた事のある紋だけ
    public const int MainCost = 30, UtilCost = 15, SubCost = 10;
    public static int CostFor(int slot) => slot == MainSlot ? MainCost : slot == UtilSlot ? UtilCost : SubCost;
    public const float CostFloor = 0.6f;   // B：コストの下限（元の 6 割）

    public enum SlotKind { Utility, Main, Sub }
    public static SlotKind KindOf(int slot) => slot == UtilSlot ? SlotKind.Utility : slot == MainSlot ? SlotKind.Main : SlotKind.Sub;
    public static string SlotName(int slot) => slot == UtilSlot ? "便利" : slot == MainSlot ? "型" : $"補{slot - SubFirst + 1}";
    public static string SlotCaption(int slot) => slot == UtilSlot ? "便利" : slot == MainSlot ? "型" : $"補{slot - SubFirst + 1}";

    // 枠が開く段（Lv＝突破＋1）：便利 1・型 2・補1 3・補2 5
    public static int OpenLevel(int slot) => slot == UtilSlot ? 1 : slot == MainSlot ? 2 : slot == SubFirst ? 3 : 5;
    public static bool IsOpen(SkillInventoryItem item, int slot) => item != null && slot >= 0 && slot < Slots && item.level >= OpenLevel(slot);

    public static SlotKind KindOfType(SkillEngraveType t) => (int)t >= 40 ? SlotKind.Sub : (int)t >= 20 ? SlotKind.Main : SlotKind.Utility;

    // ━━━ 付け替えが使えるか：武器の刻印と同じ（2章の刻印の案内の後）━━━
    public static bool SwapUnlocked => Engravings.SwapUnlocked;
    public const string LockedMessage = "紋の付け替えは、2章を進めると使えるようになる";

    // ━━━ 経路 ━━━
    // スキルのデータから経路を調べる（Prefab の SkillBase.Channels。無ければ発動だけ）
    public static SkillChannel ChannelsOf(SkillData d)
    {
        if (d == null || d.skillPrefab == null) return SkillChannel.Cast;
        SkillBase b = d.skillPrefab.GetComponent<SkillBase>();
        if (b == null) return SkillChannel.Cast;
        SkillChannel c = b.Channels | SkillChannel.Cast;
        if (b.IsAuto) c |= SkillChannel.Auto;
        if (b.PlayerUsesRange) c |= SkillChannel.Range;
        if (b.PlayerUsesDuration) c |= SkillChannel.Duration;
        return c;
    }

    // 紋が要る経路（どれか 1 つあれば付く）
    public static SkillChannel Needs(SkillEngraveType t)
    {
        switch (t)
        {
            case SkillEngraveType.Thrift: case SkillEngraveType.QuickReturn: case SkillEngraveType.Instant:
            case SkillEngraveType.Light: case SkillEngraveType.Momentum:
            case SkillEngraveType.Intimidate: case SkillEngraveType.Brace:
                return SkillChannel.Cast;
            case SkillEngraveType.Sense: case SkillEngraveType.Deft: return SkillChannel.Auto;
            case SkillEngraveType.Echo: case SkillEngraveType.Hunt: case SkillEngraveType.FirstBlow: case SkillEngraveType.Power:
                return SkillChannel.Damage;
            case SkillEngraveType.Contagion: case SkillEngraveType.Bind: return SkillChannel.Status;
            case SkillEngraveType.Afterglow: case SkillEngraveType.Overflow: case SkillEngraveType.Mend: return SkillChannel.Heal;
            case SkillEngraveType.Thick: return SkillChannel.Buff;
            case SkillEngraveType.Reinforce: case SkillEngraveType.Linger: return SkillChannel.Summon;
            case SkillEngraveType.Reach: return SkillChannel.Range;
            case SkillEngraveType.Lasting: return SkillChannel.Duration;
        }
        return SkillChannel.None;
    }

    // MP を使わないスキル（常時・自動の無料）には節約は付けない。ため・CT の無い常時には早戻り・即応も付けない
    static bool UsesMp(SkillData d) { SkillLevelData l = d != null ? d.GetLevelData(1) : null; return (l != null ? l.mpCost : d != null ? d.mpCost : 0) > 0; }
    static bool UsesCooldown(SkillData d) { SkillLevelData l = d != null ? d.GetLevelData(1) : null; return (l != null ? l.cooldown : d != null ? d.cooldown : 0f) > 0f; }

    public static readonly SkillEngraveType[] All =
    {
        SkillEngraveType.Thrift, SkillEngraveType.QuickReturn, SkillEngraveType.Instant, SkillEngraveType.Light, SkillEngraveType.Sense, SkillEngraveType.Momentum,
        SkillEngraveType.Intimidate, SkillEngraveType.Brace, SkillEngraveType.Echo, SkillEngraveType.Hunt, SkillEngraveType.FirstBlow,
        SkillEngraveType.Contagion, SkillEngraveType.Afterglow, SkillEngraveType.Overflow, SkillEngraveType.Reinforce,
        SkillEngraveType.Power, SkillEngraveType.Reach, SkillEngraveType.Lasting, SkillEngraveType.Bind, SkillEngraveType.Mend, SkillEngraveType.Thick, SkillEngraveType.Linger, SkillEngraveType.Deft,
    };

    // そのスキルのその枠に付けられる紋
    public static List<SkillEngraveType> PoolFor(SkillData d, int slot)
    {
        SlotKind kind = KindOf(slot);
        SkillChannel ch = ChannelsOf(d);
        List<SkillEngraveType> list = new List<SkillEngraveType>();
        foreach (SkillEngraveType t in All)
        {
            if (KindOfType(t) != kind) continue;
            if ((Needs(t) & ch) == 0) continue;
            if (t == SkillEngraveType.Thrift && !UsesMp(d)) continue;
            if ((t == SkillEngraveType.QuickReturn || t == SkillEngraveType.Instant || t == SkillEngraveType.Deft) && !UsesCooldown(d)) continue;
            list.Add(t);
        }
        return list;
    }
    public static bool Allowed(SkillData d, int slot, SkillEngraveType t) => PoolFor(d, slot).Contains(t);

    // ━━━ ランダムで付ける ━━━
    static void Normalize(SkillInventoryItem item)
    {
        if (item.engravings == null || item.engravings.Length != Slots)
        {
            int[] a = new int[Slots];
            if (item.engravings != null) for (int i = 0; i < item.engravings.Length && i < Slots; i++) a[i] = item.engravings[i];
            item.engravings = a;
        }
    }

    public static SkillEngraveType At(SkillInventoryItem item, int slot)
    {
        if (item == null || item.engravings == null || slot < 0 || slot >= item.engravings.Length) return SkillEngraveType.None;
        return (SkillEngraveType)item.engravings[slot];
    }

    public static bool Has(SkillInventoryItem item, SkillEngraveType t)
    {
        if (item?.engravings == null) return false;
        foreach (int e in item.engravings) if (e == (int)t) return true;
        return false;
    }

    // 開いているのに空の枠を埋める（手に入れた時・突破で枠が開いた時）。何個付けたかを返す
    public static int FillOpenSlots(SkillInventoryItem item)
    {
        if (item == null || item.skillData == null) return 0;
        Normalize(item);
        int added = 0;
        for (int i = 0; i < Slots; i++)
        {
            if (item.engravings[i] != 0 || !IsOpen(item, i)) continue;
            SkillEngraveType t = Roll(item, i);
            if (t == SkillEngraveType.None) continue;
            item.engravings[i] = (int)t;
            added++;
        }
        item.engraveInit = true;
        return added;
    }

    public static void EnsureRolled(SkillInventoryItem item)
    {
        if (item == null) return;
        Normalize(item);
        if (!item.engraveInit) FillOpenSlots(item);
    }

    static SkillEngraveType Roll(SkillInventoryItem item, int slot)
    {
        List<SkillEngraveType> pool = PoolFor(item.skillData, slot);
        if (pool.Count == 0) return SkillEngraveType.None;
        List<SkillEngraveType> cand = pool.FindAll(t => !Has(item, t));
        if (cand.Count == 0) cand = pool;
        float r = (slot == MainSlot ? Seeded01(item.uniqueId) : Random.value) * cand.Count;
        return cand[Mathf.Clamp(Mathf.FloorToInt(r), 0, cand.Count - 1)];
    }

    static float Seeded01(string id)
    {
        if (string.IsNullOrEmpty(id)) return Random.value;
        int h = 23;
        foreach (char c in id) h = unchecked(h * 31 + c);
        return new System.Random(h).Next(0, 10000) / 10000f;
    }

    // まだ開いていない型の枠に、開いた時に付く紋（薄く見せる用）。もう付いていればそれ
    public static SkillEngraveType PredictMain(SkillInventoryItem item)
    {
        if (item == null || item.skillData == null) return SkillEngraveType.None;
        Normalize(item);
        if (item.engravings[MainSlot] != 0) return (SkillEngraveType)item.engravings[MainSlot];
        return Roll(item, MainSlot);
    }

    // ━━━ カケラ ━━━
    // ★ 2026-11-15 共通の素材にした（武器の刻印と同じ決まり。Engravings.cs の「カケラ」）
    static int shards;
    static readonly HashSet<SkillEngraveType> known = new HashSet<SkillEngraveType>();
    public static System.Action OnFragmentsChanged;
    public static int Shards => shards;
    public static int TotalFragments => shards;
    public static void AddShards(int n)
    {
        if (n == 0) return;
        shards = Mathf.Max(0, shards + n);
        OnFragmentsChanged?.Invoke();
    }
    public static void Learn(SkillEngraveType t) { if (t != SkillEngraveType.None) known.Add(t); }
    public static void Learn(SkillInventoryItem item)
    {
        if (item?.engravings == null) return;
        foreach (int e in item.engravings) if (e != 0) Learn((SkillEngraveType)e);
    }
    // 今持っているスキルに付いている紋を「手に入れた事がある」に入れる（付け替えの一覧を出す前に呼ぶ）
    public static void LearnOwned()
    {
        InventoryManager inv = InventoryManager.Instance;
        if (inv == null) return;
        foreach (SkillInventoryItem i in inv.SkillInventory) Learn(i);
    }
    public static bool IsKnown(SkillEngraveType t) => known.Contains(t);
    // スキルを分解・材料にした時：付いている紋 1 つにつきカケラ 1 個
    public static Dictionary<SkillEngraveType, int> Salvage(SkillInventoryItem item)
    {
        Dictionary<SkillEngraveType, int> got = new Dictionary<SkillEngraveType, int>();
        if (item?.engravings == null) return got;
        foreach (int e in item.engravings)
        {
            if (e == 0) continue;
            SkillEngraveType t = (SkillEngraveType)e;
            Learn(t);
            AddShards(1);
            got[t] = (got.TryGetValue(t, out int n) ? n : 0) + 1;
        }
        return got;
    }
    public static string SalvageText(Dictionary<SkillEngraveType, int> got)
    {
        if (got == null || got.Count == 0) return "";
        int total = 0;
        foreach (var kv in got) total += kv.Value;
        return $"紋のカケラ +{total}";
    }
    // カケラで付け替える。前に付いていた紋はカケラ 1 個になって戻る
    public static bool SetFromFragments(SkillInventoryItem item, int slot, SkillEngraveType t)
    {
        if (item == null || item.skillData == null || !IsOpen(item, slot) || !Allowed(item.skillData, slot, t)) return false;
        Normalize(item);
        Learn(item);
        if (!IsKnown(t) || shards < CostFor(slot)) return false;
        AddShards(-CostFor(slot));
        SkillEngraveType old = (SkillEngraveType)item.engravings[slot];
        if (old != SkillEngraveType.None) AddShards(1);
        item.engravings[slot] = (int)t;
        return true;
    }
    public static void WriteSave(SaveData data)
    {
        data.skillEngraveShards = shards;
        data.skillEngraveKnown = new List<int>();
        foreach (SkillEngraveType t in known) data.skillEngraveKnown.Add((int)t);
        data.skillEngraveFragTypes = new List<int>();
        data.skillEngraveFragCounts = new List<int>();
    }
    // 前のセーブの種類ごとのカケラは、合計の数をそのまま共通のカケラにする
    public static void ReadSave(SaveData data)
    {
        shards = 0; known.Clear();
        if (data != null)
        {
            shards = Mathf.Max(0, data.skillEngraveShards);
            if (data.skillEngraveKnown != null) foreach (int t in data.skillEngraveKnown) Learn((SkillEngraveType)t);
            if (data.skillEngraveFragTypes != null && data.skillEngraveFragCounts != null)
                for (int i = 0; i < data.skillEngraveFragTypes.Count && i < data.skillEngraveFragCounts.Count; i++)
                {
                    if (data.skillEngraveFragCounts[i] <= 0) continue;
                    shards += data.skillEngraveFragCounts[i];
                    Learn((SkillEngraveType)data.skillEngraveFragTypes[i]);
                }
        }
        OnFragmentsChanged?.Invoke();
    }
    public static void ClearFragments() { shards = 0; known.Clear(); OnFragmentsChanged?.Invoke(); }

    // ━━━ B：限界突破でコストが下がる ━━━
    public static int CostOf(SkillInventoryItem item) => item != null ? CostAt(item, item.level) : 0;

    // その段でのコスト（強化で変わる所を出すのに使う。2026-11-19）
    public static int CostAt(SkillInventoryItem item, int level)
    {
        if (item == null || item.skillData == null) return 0;
        int baseCost = item.skillData.skillCost;
        int floor = Mathf.CeilToInt(baseCost * CostFloor);
        int c = baseCost - Mathf.Max(0, level - 1);
        if (Has(item, SkillEngraveType.Light)) c -= 2;
        return Mathf.Max(floor, c);
    }

    // ━━━ 共鳴（型 × 便利、型 × 補）━━━
    public class Resonance { public SkillEngraveType main, other; public string name, desc; }
    public static readonly Resonance[] Resonances =
    {
        new Resonance { main = SkillEngraveType.Hunt, other = SkillEngraveType.Power, name = "狩り立て", desc = "追い込みが +25% に" },
        new Resonance { main = SkillEngraveType.Echo, other = SkillEngraveType.QuickReturn, name = "こだま", desc = "残響が 60% の威力に" },
        new Resonance { main = SkillEngraveType.Afterglow, other = SkillEngraveType.Mend, name = "灯火", desc = "余韻が −30% に" },
        new Resonance { main = SkillEngraveType.Reinforce, other = SkillEngraveType.Linger, name = "群れ", desc = "呼び出した物が +40% 長く残る" },
    };
    public static Resonance Find(SkillEngraveType main, SkillEngraveType other)
    {
        foreach (Resonance r in Resonances) if (r.main == main && r.other == other) return r;
        return null;
    }
    public static List<Resonance> ActiveResonances(SkillInventoryItem item)
    {
        List<Resonance> list = new List<Resonance>();
        SkillEngraveType main = At(item, MainSlot);
        if (main == SkillEngraveType.None) return list;
        for (int i = 0; i < Slots; i++)
        {
            if (i == MainSlot) continue;
            Resonance r = Find(main, At(item, i));
            if (r != null) list.Add(r);
        }
        return list;
    }

    // ━━━ 名前・説明 ━━━
    public static string Name(SkillEngraveType t)
    {
        switch (t)
        {
            case SkillEngraveType.Thrift: return "節約";
            case SkillEngraveType.QuickReturn: return "早戻り";
            case SkillEngraveType.Instant: return "即応";
            case SkillEngraveType.Light: return "身軽";
            case SkillEngraveType.Sense: return "気配";
            case SkillEngraveType.Momentum: return "弾み";
            case SkillEngraveType.Intimidate: return "威圧";
            case SkillEngraveType.Brace: return "備え";
            case SkillEngraveType.Echo: return "残響";
            case SkillEngraveType.Hunt: return "追い込み";
            case SkillEngraveType.FirstBlow: return "初撃";
            case SkillEngraveType.Contagion: return "伝染";
            case SkillEngraveType.Afterglow: return "余韻";
            case SkillEngraveType.Overflow: return "溢れ";
            case SkillEngraveType.Reinforce: return "増員";
            case SkillEngraveType.Power: return "力";
            case SkillEngraveType.Reach: return "広がり";
            case SkillEngraveType.Lasting: return "長持ち";
            case SkillEngraveType.Bind: return "縛り";
            case SkillEngraveType.Mend: return "癒し";
            case SkillEngraveType.Thick: return "厚み";
            case SkillEngraveType.Linger: return "居残り";
            case SkillEngraveType.Deft: return "手際";
        }
        return "";
    }

    public static string Desc(SkillEngraveType t)
    {
        switch (t)
        {
            case SkillEngraveType.Thrift: return "MP −20%";
            case SkillEngraveType.QuickReturn: return "クールタイム −15%";
            case SkillEngraveType.Instant: return "ためる時間が半分";
            case SkillEngraveType.Light: return "装備のコスト −2";
            case SkillEngraveType.Sense: return "自動で使う条件がゆるい（HP +15%、近さ ×1.3）";
            case SkillEngraveType.Momentum: return "使った直後 3 秒、武器が速い（×1.15）";
            case SkillEngraveType.Intimidate: return "発動した時、周り 2.5 の敵を 0.5 秒すくませる";
            case SkillEngraveType.Brace: return "発動した時、最大HPの 8% のシールド（4 秒）";
            case SkillEngraveType.Echo: return "当てた敵に 0.4 秒後もう一度、半分の威力";
            case SkillEngraveType.Hunt: return "当てた敵は 3 秒、受けるダメージ +15%";
            case SkillEngraveType.FirstBlow: return "1 回の発動で最初に当てた 1 体に 1.5 倍";
            case SkillEngraveType.Contagion: return "すくみ・遅さが、かかった敵の隣にも半分の時間";
            case SkillEngraveType.Afterglow: return "回復した相手は 3 秒、受けるダメージ −20%";
            case SkillEngraveType.Overflow: return "最大HPを越えた回復はシールドに（上限 最大HPの 20%）";
            case SkillEngraveType.Reinforce: return "呼び出す数 +1";
            case SkillEngraveType.Power: return "威力 +15%";
            case SkillEngraveType.Reach: return "範囲 +20%";
            case SkillEngraveType.Lasting: return "持続 +25%";
            case SkillEngraveType.Bind: return "すくみ・遅さの時間 +30%";
            case SkillEngraveType.Mend: return "回復 +20%";
            case SkillEngraveType.Thick: return "シールド +20%";
            case SkillEngraveType.Linger: return "呼び出した物が残る時間 +25%";
            case SkillEngraveType.Deft: return "自動の再発動 −10%";
        }
        return "";
    }

    public static string Label(SkillEngraveType t) => t == SkillEngraveType.None ? "" : $"{Name(t)}（{Desc(t)}）";

    // ★ 2026-11-14 紋の絵（封蝋の印章。Assets/Resources/UI/Seals/seal_*.png。docs/UI_PROMPTS_2026-11-14.md）
    public static string SealFor(SkillEngraveType t) => t == SkillEngraveType.None ? null : "Seals/seal_" + t.ToString().ToLowerInvariant();
    public static Sprite Seal(SkillEngraveType t) => t == SkillEngraveType.None ? null : UIArt.Get(SealFor(t));
}
