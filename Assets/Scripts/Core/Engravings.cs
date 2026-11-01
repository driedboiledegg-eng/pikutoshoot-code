using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 刻印（武器の固有効果）の新しい仕組み（2026-11-01。docs/ENGRAVING_PLAN.md）
//   ・武器1本ずつに、手に入れた時にランダムで付く（以前は武器の種類ごとに決まっていた）
//   ・枠は4つ：メイン1つ（100%）＋サブ3つ（60%）。枠は強化で開く（Lv5で全部）
//     ★ 2026-11-01 見直し：手に入れた時から付いていると序盤が簡単すぎたので、前の仕組み（Lv1は0、強化ごとに1つ）と同じ速さに。
//       レア度の差は、メインが早く開くことだけ
//       C・R   ：Lv2・Lv3・Lv4・Lv5 で1つずつ（Lv1 は無し）
//       SR・SSR：Lv1 でメイン、Lv3・Lv4・Lv5 で1つずつ
//       UR     ：Lv1 でメイン、Lv2・Lv3・Lv5 で1つずつ
//   ・付け替え（カケラ）は2章の刻印の案内で使えるようになる（SwapUnlocked）。それまでは付いた刻印のまま
//   ・動きを変える刻印（3連射・貫通・連鎖・追尾・跳弾・ブーメラン・複数ロック・反射）はメインにだけ付く
//   ・武器ごとの得意な刻印（元のデータの Lv1 に付いていた物）は、ランダムで出やすく、メインに付けると1.5倍
//   ・カケラ：分解・合成の材料にした武器の刻印1つにつき、その刻印のカケラ1個。同じ物5個で好きな枠に付け替えられる
//   ・共鳴：メインとサブの決まった組み合わせで、効き目が増す（Resonances）
//   ・前のセーブの武器は、その時に付いていた刻印をそのまま引き継ぐ（Inherit）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Engravings
{
    public const int Slots = 4;            // メイン1 ＋ サブ3
    public const float SubRate = 0.6f;     // サブの枠の効き目
    public const float FavoriteRate = 1.5f;// 得意な刻印をメインに付けた時
    public const int FragmentsToSet = 5;   // 付け替えに要るカケラ

    // ━━━ 枠が開くレベル ━━━
    public static int OpenLevel(WeaponRarity rarity, int slot)
    {
        switch (rarity)
        {
            case WeaponRarity.UR: return slot == 0 ? 1 : slot == 1 ? 2 : slot == 2 ? 3 : 5;
            case WeaponRarity.SSR:
            case WeaponRarity.SR: return slot == 0 ? 1 : slot + 2;   // 1・3・4・5
            default: return slot + 2;                                  // 2・3・4・5
        }
    }

    // ━━━ 付け替えが使えるか（2026-11-01）━━━
    //   2章の刻印の案内（EngraveTutorial）を始めた時から。案内が出なかった時のために、2章をクリアしていれば使える
    public const string TutorialId = "ch2_engrave_guide";
    public static bool SwapUnlocked => TutorialProgress.IsCompleted(TutorialId) || StoryProgress.ClearedChapters >= 2;
    public const string LockedMessage = "刻印の付け替えは、2章を進めると使えるようになる";

    // 中身の無い刻印（effectType が None）は null にそろえる（Unity の直列化で空の物が入ることがある）
    static void Normalize(InventoryItem item)
    {
        if (item == null) return;
        if (item.engravings == null || item.engravings.Length != Slots) item.engravings = Resize(item.engravings);
        for (int i = 0; i < Slots; i++)
            if (item.engravings[i] != null && item.engravings[i].effectType == UniqueEffectType.None) item.engravings[i] = null;
    }

    // 今のレベルで開いている枠の数（引き継いだ刻印が多ければ、その分も開いている）
    public static int OpenSlots(InventoryItem item)
    {
        if (item == null || item.weaponData == null) return 0;
        Normalize(item);
        int n = 0;
        for (int i = 0; i < Slots; i++) if (OpenLevel(item.weaponData.rarity, i) <= item.level) n = i + 1;
        if (item.engravings != null)
            for (int i = 0; i < Slots && i < item.engravings.Length; i++) if (item.engravings[i] != null) n = Mathf.Max(n, i + 1);
        return n;
    }

    public static bool IsOpen(InventoryItem item, int slot) => slot >= 0 && slot < OpenSlots(item);

    // ━━━ 種類 ━━━
    // 動きを変える刻印（メインにだけ付く）
    public static bool IsMotion(UniqueEffectType t)
    {
        switch (t)
        {
            case UniqueEffectType.TripleShot: case UniqueEffectType.Penetrate: case UniqueEffectType.Chain:
            case UniqueEffectType.Homing: case UniqueEffectType.Bounce: case UniqueEffectType.Boomerang:
            case UniqueEffectType.MultiLock: case UniqueEffectType.Reflect:
                return true;
        }
        return false;
    }

    // その武器に付けられる刻印（近接・遠距離・守りで分ける）
    public static List<UniqueEffectType> PoolFor(WeaponData w, bool subSlot)
    {
        List<UniqueEffectType> list = new List<UniqueEffectType>();
        if (w == null) return list;
        bool melee = w.moveType == WeaponMoveType.Melee;
        bool defense = w.weaponType == WeaponType.Defense;
        // 数値を足す物（どの枠にも）
        list.Add(UniqueEffectType.Lifesteal);
        list.Add(UniqueEffectType.SlowEnemy);
        list.Add(UniqueEffectType.DefenseDown);
        if (melee) list.Add(UniqueEffectType.ExtraSlash);
        else { list.Add(UniqueEffectType.BulletSizeUp); if (!defense) list.Add(UniqueEffectType.Explosion); }
        if (subSlot) return list;
        // 動きを変える物（メインだけ）
        if (defense) list.Add(UniqueEffectType.Reflect);
        if (!melee)
        {
            list.Add(UniqueEffectType.Penetrate);
            if (!defense)
            {
                list.Add(UniqueEffectType.TripleShot); list.Add(UniqueEffectType.Chain); list.Add(UniqueEffectType.Homing);
                list.Add(UniqueEffectType.Bounce); list.Add(UniqueEffectType.Boomerang); list.Add(UniqueEffectType.MultiLock);
            }
        }
        return list;
    }

    public static bool Allowed(WeaponData w, int slot, UniqueEffectType t) => PoolFor(w, slot > 0).Contains(t);

    // 武器の得意な刻印：元のデータで最初のレベルに付いていた物（最大2つ）
    public static List<UniqueEffectType> Favorites(WeaponData w)
    {
        List<UniqueEffectType> f = new List<UniqueEffectType>();
        if (w == null || w.levelData == null) return f;
        foreach (WeaponLevelData l in w.levelData)
        {
            if (l == null || l.uniqueEffects == null) continue;
            foreach (UniqueEffect e in l.uniqueEffects)
                if (e != null && e.effectType != UniqueEffectType.None && !f.Contains(e.effectType) && f.Count < 2) f.Add(e.effectType);
            if (f.Count > 0) break;
        }
        return f;
    }

    public static bool IsFavorite(WeaponData w, UniqueEffectType t) => Favorites(w).Contains(t);

    // 刻印の決まった強さ（付け替え・ランダムで付く時の値）
    public static UniqueEffect Default(UniqueEffectType t)
    {
        UniqueEffect e = new UniqueEffect { effectType = t, effectValue = 1f, duration = 3f };
        switch (t)
        {
            case UniqueEffectType.Explosion: e.effectValue = 1.3f; break;
            case UniqueEffectType.Lifesteal: e.effectValue = 0.1f; break;
            case UniqueEffectType.SlowEnemy: e.effectValue = 0.6f; e.duration = 2f; break;
            case UniqueEffectType.DefenseDown: e.effectValue = 0.35f; e.duration = 3f; break;
            case UniqueEffectType.BulletSizeUp: e.effectValue = 1.4f; break;
            case UniqueEffectType.ExtraSlash: e.effectValue = 1f; break;
            case UniqueEffectType.Chain: e.effectValue = 2f; break;
            case UniqueEffectType.Homing: e.effectValue = 3f; break;
            case UniqueEffectType.Bounce: e.effectValue = 3f; break;
            case UniqueEffectType.Boomerang: e.effectValue = 8f; break;
        }
        return e;
    }

    static UniqueEffect Copy(UniqueEffect e) => e == null ? null : new UniqueEffect { effectType = e.effectType, effectValue = e.effectValue, duration = e.duration };

    // ━━━ ランダムで付ける ━━━
    // 開いているのに空の枠を埋める（手に入れた時・強化で枠が開いた時）。何個付けたかを返す
    public static int FillOpenSlots(InventoryItem item)
    {
        if (item == null || item.weaponData == null) return 0;
        Normalize(item);
        int open = OpenSlots(item), added = 0;
        for (int i = 0; i < open; i++)
        {
            if (item.engravings[i] != null) continue;
            UniqueEffectType t = Roll(item, i);
            if (t == UniqueEffectType.None) continue;
            item.engravings[i] = Default(t);
            added++;
        }
        item.engraveInit = true;
        return added;
    }

    static UniqueEffect[] Resize(UniqueEffect[] src)
    {
        UniqueEffect[] a = new UniqueEffect[Slots];
        if (src != null) for (int i = 0; i < src.Length && i < Slots; i++) a[i] = src[i];
        return a;
    }

    // その枠に付ける物をくじで決める。得意な物は3倍出やすい。同じ武器にもう付いている物は避ける（全部付いていれば避けない）
    static UniqueEffectType Roll(InventoryItem item, int slot)
    {
        List<UniqueEffectType> pool = PoolFor(item.weaponData, slot > 0);
        if (pool.Count == 0) return UniqueEffectType.None;
        List<UniqueEffectType> fav = Favorites(item.weaponData);
        List<UniqueEffectType> cand = pool.FindAll(t => !Has(item, t));
        if (cand.Count == 0) cand = pool;
        float total = 0f;
        foreach (UniqueEffectType t in cand) total += fav.Contains(t) ? 3f : 1f;
        float r = Random.value * total;
        foreach (UniqueEffectType t in cand)
        {
            r -= fav.Contains(t) ? 3f : 1f;
            if (r <= 0f) return t;
        }
        return cand[cand.Count - 1];
    }

    public static bool Has(InventoryItem item, UniqueEffectType t)
    {
        if (item?.engravings == null) return false;
        foreach (UniqueEffect e in item.engravings) if (e != null && e.effectType == t) return true;
        return false;
    }

    // 前のセーブの武器：その時に付いていた刻印（今のレベルの物）をそのまま引き継ぐ。1つ目がメイン
    public static void Inherit(InventoryItem item)
    {
        if (item == null || item.weaponData == null) return;
        item.engravings = new UniqueEffect[Slots];
        WeaponLevelData lv = item.weaponData.GetLevelData(item.level);
        int n = 0;
        if (lv != null && lv.uniqueEffects != null)
            foreach (UniqueEffect e in lv.uniqueEffects)
            {
                if (e == null || e.effectType == UniqueEffectType.None || Has(item, e.effectType) || n >= Slots) continue;
                // 動きを変える物はメインにしか付かない。メインが埋まっていれば飛ばす
                if (IsMotion(e.effectType) && n > 0) continue;
                item.engravings[n++] = Copy(e);
            }
        // 引き継いだ物にメインが無ければ、ランダムで埋める
        FillOpenSlots(item);
    }

    // 手に入れた時に呼ぶ（まだ刻印を決めていなければランダムで付ける）
    public static void EnsureRolled(InventoryItem item)
    {
        if (item == null || item.weaponData == null) return;
        if (!item.engraveInit) FillOpenSlots(item);
        else if (OpenSlots(item) > Filled(item)) FillOpenSlots(item);   // 強化で枠が開いた
    }

    static int Filled(InventoryItem item)
    {
        int n = 0;
        if (item.engravings != null) foreach (UniqueEffect e in item.engravings) if (e != null) n++;
        return n;
    }

    // ━━━ カケラ ━━━
    static readonly Dictionary<UniqueEffectType, int> fragments = new Dictionary<UniqueEffectType, int>();
    public static System.Action OnFragmentsChanged;

    public static int FragmentCount(UniqueEffectType t) => fragments.TryGetValue(t, out int n) ? n : 0;
    public static IEnumerable<KeyValuePair<UniqueEffectType, int>> AllFragments => fragments;
    public static int TotalFragments { get { int n = 0; foreach (var kv in fragments) n += kv.Value; return n; } }

    public static void AddFragments(UniqueEffectType t, int n)
    {
        if (t == UniqueEffectType.None || n == 0) return;
        fragments[t] = Mathf.Max(0, FragmentCount(t) + n);
        if (fragments[t] == 0) fragments.Remove(t);
        OnFragmentsChanged?.Invoke();
    }

    // 武器を分解・材料にした時：付いている刻印1つにつき、そのカケラ1個。もらった数を返す（種類ごと）
    public static Dictionary<UniqueEffectType, int> Salvage(InventoryItem item)
    {
        Dictionary<UniqueEffectType, int> got = new Dictionary<UniqueEffectType, int>();
        if (item?.engravings == null) return got;
        foreach (UniqueEffect e in item.engravings)
        {
            if (e == null || e.effectType == UniqueEffectType.None) continue;
            got[e.effectType] = (got.TryGetValue(e.effectType, out int n) ? n : 0) + 1;
            AddFragments(e.effectType, 1);
        }
        return got;
    }

    public static string SalvageText(Dictionary<UniqueEffectType, int> got)
    {
        if (got == null || got.Count == 0) return "";
        List<string> parts = new List<string>();
        foreach (var kv in got) parts.Add($"{Name(kv.Key)}×{kv.Value}");
        return "刻印のカケラ " + string.Join("・", parts);
    }

    // カケラで付け替える。前に付いていた刻印はカケラ1個になって戻る
    public static bool SetFromFragments(InventoryItem item, int slot, UniqueEffectType t)
    {
        if (!SwapUnlocked) return false;
        if (item == null || !IsOpen(item, slot) || !Allowed(item.weaponData, slot, t)) return false;
        if (FragmentCount(t) < FragmentsToSet) return false;
        AddFragments(t, -FragmentsToSet);
        UniqueEffect old = item.engravings[slot];
        if (old != null && old.effectType != UniqueEffectType.None) AddFragments(old.effectType, 1);
        item.engravings[slot] = Default(t);
        Sound.Play(Sound.UiUpgrade);
        return true;
    }

    public static void GetFragmentLists(out List<int> types, out List<int> counts)
    {
        types = new List<int>(); counts = new List<int>();
        foreach (var kv in fragments) { types.Add((int)kv.Key); counts.Add(kv.Value); }
    }

    public static void RestoreFragments(List<int> types, List<int> counts)
    {
        fragments.Clear();
        if (types == null || counts == null) return;
        for (int i = 0; i < types.Count && i < counts.Count; i++)
            if (counts[i] > 0) fragments[(UniqueEffectType)types[i]] = counts[i];
        OnFragmentsChanged?.Invoke();
    }

    public static void ClearFragments() { fragments.Clear(); OnFragmentsChanged?.Invoke(); }

    // ━━━ 共鳴（メイン × サブ）━━━
    public class Resonance
    {
        public UniqueEffectType main, sub;
        public string name, desc;
        public System.Action<UniqueEffect, UniqueEffect> apply;   // (メインの効き目, サブの効き目) を書き換える
    }

    public static readonly Resonance[] Resonances =
    {
        new Resonance { main = UniqueEffectType.Chain, sub = UniqueEffectType.Explosion, name = "連鎖する火", desc = "連鎖した先でも爆発する",
            apply = (m, s) => m.carry = true },
        new Resonance { main = UniqueEffectType.Chain, sub = UniqueEffectType.Lifesteal, name = "巡る血", desc = "連鎖した先でも吸血する",
            apply = (m, s) => m.carry = true },
        new Resonance { main = UniqueEffectType.Bounce, sub = UniqueEffectType.SlowEnemy, name = "絡む跳弾", desc = "鈍足の時間が2倍",
            apply = (m, s) => s.duration *= 2f },
        new Resonance { main = UniqueEffectType.Homing, sub = UniqueEffectType.Explosion, name = "追う火種", desc = "爆発の半径 +50%",
            apply = (m, s) => s.effectValue *= 1.5f },
        new Resonance { main = UniqueEffectType.Penetrate, sub = UniqueEffectType.DefenseDown, name = "鎧通し", desc = "防御ダウンが1.5倍",
            apply = (m, s) => s.effectValue = Mathf.Min(0.9f, s.effectValue * 1.5f) },
        new Resonance { main = UniqueEffectType.TripleShot, sub = UniqueEffectType.BulletSizeUp, name = "三つの大弾", desc = "弾がさらに大きく（+50%）",
            apply = (m, s) => s.effectValue = 1f + (s.effectValue - 1f) * 1.5f + 0.5f },
        new Resonance { main = UniqueEffectType.Boomerang, sub = UniqueEffectType.Lifesteal, name = "往復の渇き", desc = "吸血が1.5倍",
            apply = (m, s) => s.effectValue *= 1.5f },
        new Resonance { main = UniqueEffectType.MultiLock, sub = UniqueEffectType.SlowEnemy, name = "群れを縛る", desc = "鈍足の時間が2倍",
            apply = (m, s) => s.duration *= 2f },
        new Resonance { main = UniqueEffectType.ExtraSlash, sub = UniqueEffectType.Lifesteal, name = "斬って吸う", desc = "吸血が1.5倍",
            apply = (m, s) => s.effectValue *= 1.5f },
        new Resonance { main = UniqueEffectType.ExtraSlash, sub = UniqueEffectType.DefenseDown, name = "削り斬り", desc = "防御ダウンの時間が2倍",
            apply = (m, s) => s.duration *= 2f },
        new Resonance { main = UniqueEffectType.Reflect, sub = UniqueEffectType.SlowEnemy, name = "返し縛り", desc = "鈍足が1.5倍強く",
            apply = (m, s) => s.effectValue = 1f - Mathf.Min(0.9f, (1f - s.effectValue) * 1.5f) },
    };

    public static Resonance Find(UniqueEffectType main, UniqueEffectType sub)
    {
        foreach (Resonance r in Resonances) if (r.main == main && r.sub == sub) return r;
        return null;
    }

    // 今の武器で効いている共鳴（サブの枠ごとに1つまで）
    public static List<(Resonance r, int subSlot)> ActiveResonances(InventoryItem item)
    {
        List<(Resonance, int)> list = new List<(Resonance, int)>();
        if (item?.engravings == null || item.engravings[0] == null) return list;
        for (int i = 1; i < Slots; i++)
        {
            if (item.engravings[i] == null) continue;
            Resonance r = Find(item.engravings[0].effectType, item.engravings[i].effectType);
            if (r != null) list.Add((r, i));
        }
        return list;
    }

    // ━━━ 戦闘で使う効き目 ━━━
    //   サブは60%（種類ごとに意味が違うので、それぞれの数え方で弱める）。メインの得意な物は1.5倍。共鳴を掛ける
    public static List<UniqueEffect> Effective(InventoryItem item)
    {
        List<UniqueEffect> list = new List<UniqueEffect>();
        if (item?.engravings == null) return list;
        Normalize(item);
        UniqueEffect main = null;
        for (int i = 0; i < Slots; i++)
        {
            UniqueEffect src = item.engravings[i];
            if (src == null || src.effectType == UniqueEffectType.None) continue;
            UniqueEffect e = Copy(src);
            if (i == 0)
            {
                if (IsFavorite(item.weaponData, e.effectType)) Scale(e, FavoriteRate);
                main = e;
            }
            else Scale(e, SubRate);
            list.Add(e);
        }
        if (main != null)
            foreach (var (r, slot) in ActiveResonances(item))
            {
                UniqueEffect sub = list.Find(x => x.effectType == item.engravings[slot].effectType && x != main);
                if (sub != null) r.apply(main, sub);
            }
        return list;
    }

    // 効き目を rate 倍にする（1より大きければ強く、小さければ弱く）。意味が種類で違うので分ける
    public static void Scale(UniqueEffect e, float rate)
    {
        if (e == null || Mathf.Approximately(rate, 1f)) return;
        switch (e.effectType)
        {
            case UniqueEffectType.Lifesteal: case UniqueEffectType.DefenseDown: case UniqueEffectType.Explosion:
                e.effectValue *= rate; break;
            case UniqueEffectType.SlowEnemy:
                e.effectValue = 1f - Mathf.Clamp01((1f - e.effectValue) * rate); break;   // 0.6＝40%遅く → 60% で 24%遅く
            case UniqueEffectType.BulletSizeUp:
                e.effectValue = 1f + Mathf.Max(0f, e.effectValue - 1f) * rate; break;
            case UniqueEffectType.Chain: case UniqueEffectType.Bounce: case UniqueEffectType.Homing:
                e.effectValue = Mathf.Max(1f, Mathf.Round(e.effectValue * rate)); break;
            case UniqueEffectType.ExtraSlash:
                e.effectValue = Mathf.Max(1f, Mathf.Round(e.effectValue * rate)); break;   // +1 は +1 のまま。得意なら +2
            // 3連射・貫通・反射・ブーメラン・複数ロック：ON/OFF の物は変えない
        }
    }

    // 連鎖した弾に渡す刻印（共鳴「連鎖する火」など：連鎖そのもの以外を引き継ぐ。無ければ何も付けない）
    public static List<UniqueEffect> ForChain(List<UniqueEffect> effects)
    {
        List<UniqueEffect> list = new List<UniqueEffect>();
        if (effects == null) return list;
        bool carry = false;
        foreach (UniqueEffect e in effects) if (e != null && e.effectType == UniqueEffectType.Chain && e.carry) carry = true;
        if (!carry) return list;
        foreach (UniqueEffect e in effects) if (e != null && e.effectType != UniqueEffectType.Chain) list.Add(e);
        return list;
    }

    // ━━━ 名前・説明 ━━━
    public static string Name(UniqueEffectType t)
    {
        switch (t)
        {
            case UniqueEffectType.TripleShot: return "3連射";
            case UniqueEffectType.Penetrate: return "貫通";
            case UniqueEffectType.Explosion: return "爆発";
            case UniqueEffectType.Lifesteal: return "吸血";
            case UniqueEffectType.SlowEnemy: return "鈍足";
            case UniqueEffectType.DefenseDown: return "防御ダウン";
            case UniqueEffectType.BulletSizeUp: return "弾のサイズ";
            case UniqueEffectType.ExtraSlash: return "斬撃回数+";
            case UniqueEffectType.Chain: return "連鎖";
            case UniqueEffectType.Homing: return "追尾";
            case UniqueEffectType.Bounce: return "跳弾";
            case UniqueEffectType.Reflect: return "反射";
            case UniqueEffectType.Boomerang: return "ブーメラン";
            case UniqueEffectType.MultiLock: return "複数ロック";
            default: return "なし";
        }
    }

    public static string Desc(UniqueEffectType t)
    {
        switch (t)
        {
            case UniqueEffectType.TripleShot: return "一度に3発撃つ";
            case UniqueEffectType.Penetrate: return "弾が敵をつらぬいて進む";
            case UniqueEffectType.Explosion: return "当たった所で爆発し、まわりの敵にもダメージ";
            case UniqueEffectType.Lifesteal: return "与えたダメージの一部だけHPが回復する";
            case UniqueEffectType.SlowEnemy: return "当てた敵の動きを遅くする";
            case UniqueEffectType.DefenseDown: return "当てた敵の防御を下げる";
            case UniqueEffectType.BulletSizeUp: return "弾が大きくなり、当てやすくなる";
            case UniqueEffectType.ExtraSlash: return "1回の攻撃で斬る回数が増える";
            case UniqueEffectType.Chain: return "当たると近くの敵へつながって当たる";
            case UniqueEffectType.Homing: return "弾が敵を追いかける";
            case UniqueEffectType.Bounce: return "弾が敵に当たってはね返り、次の敵に当たる";
            case UniqueEffectType.Reflect: return "敵の弾をはね返す";
            case UniqueEffectType.Boomerang: return "弾が手元に戻ってきて、帰りも当たる";
            case UniqueEffectType.MultiLock: return "何体もの敵を同時に狙う";
            default: return "";
        }
    }

    // 数値つきの短い説明（効き目を計算した後の値で）
    public static string Label(UniqueEffect e)
    {
        if (e == null) return "";
        switch (e.effectType)
        {
            case UniqueEffectType.Explosion: return $"爆発　半径 {e.effectValue:0.#}";
            case UniqueEffectType.Lifesteal: return $"吸血　ダメージの {e.effectValue * 100:0}%";
            case UniqueEffectType.SlowEnemy: return $"鈍足　速さ -{(1f - e.effectValue) * 100:0}% / {e.duration:0.#}秒";
            case UniqueEffectType.DefenseDown: return $"防御ダウン　{e.effectValue * 100:0}% / {e.duration:0.#}秒";
            case UniqueEffectType.BulletSizeUp: return $"弾のサイズ　{e.effectValue:0.#}倍";
            case UniqueEffectType.ExtraSlash: return $"斬撃回数　+{e.effectValue:0}";
            case UniqueEffectType.Chain: return $"連鎖　{e.effectValue:0}回";
            case UniqueEffectType.Homing: return $"追尾　強さ {e.effectValue:0.#}";
            case UniqueEffectType.Bounce: return $"跳弾　{e.effectValue:0}回";
            case UniqueEffectType.Boomerang: return "ブーメラン";
            default: return Name(e.effectType);
        }
    }

    // その枠の効き目（表示用。共鳴も掛けた値）
    public static UniqueEffect EffectiveAt(InventoryItem item, int slot)
    {
        if (item?.engravings == null || slot < 0 || slot >= Slots || item.engravings[slot] == null) return null;
        List<UniqueEffect> all = Effective(item);
        // 同じ種類が複数ある時は、並び順で対応させる
        int k = 0;
        for (int i = 0; i < slot; i++) if (item.engravings[i] != null && item.engravings[i].effectType == item.engravings[slot].effectType) k++;
        foreach (UniqueEffect e in all)
            if (e.effectType == item.engravings[slot].effectType && k-- == 0) return e;
        return null;
    }
}
