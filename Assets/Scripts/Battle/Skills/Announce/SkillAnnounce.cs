using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-09 スキル発動の知らせ（段階式。docs/SKILL_FX_PLAN.md §発動の知らせ）
//   前は「頭の上にスキル名の文字」だけだった。誰が・何を使ったかを、文字を読まなくても分かるようにする
//   軽：持ち主の頭の上にスキルのアイコンの紋章がポンと飛び出し → 画面の端の小さなカード（アイコン＋名前）へ飛び込む
//       自分のカードは左、敵のカードは右（縁が橙）。自動のスキル・何度も出るスキル・ふつうの敵
//   中：軽＋画面を横切る細い帯（アイコン＋名前）。自分で押すスキルは時間が少しゆっくりになる。中ボスのスキル・ボスの 2 回目から
//   重：ボスがそのステージで初めて使うスキル。画面が暗くなり、ボスだけが明るく残り、太い帯に技の名前。時間がほぼ止まる
//   見た目と動きは SkillAnnounceView。時間はふつうの時間（止めた時間の中でも動く）
//   ★ 2026-12-10 慣れたスキルは小さく（開発者「画面をかなり占領する。初めての方はそれでもいいが、普段の方は対策を」）
//     スキルごとに「知らせを見た回数」をセーブに覚える。重はそのボスのスキルを初めて見た時だけ（2 回目の挑戦からは中）、
//     中（帯）は 2 回まで（3 回目からは軽）、軽は 2 回見たら紋章とカードを小さく・短く
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class SkillAnnounce
{
    public enum Tier { Light, Medium, Heavy }

    public struct Info
    {
        public Tier tier;
        public bool enemy;          // 敵が使った（右・橙の縁）
        public bool slow;           // 中：時間を少しゆっくりにする（自分で押すスキル）
        public Sprite icon;
        public string name;
        public Color color;
        public Transform caster;    // 紋章が飛び出す所（null なら紋章なし）
        public EnemyController boss;   // 重：明るく残すボス
        public bool compact;        // 慣れたスキル：紋章とカードを小さく・短く（Play が決める）
    }

    public const int BandShows = 2;      // 帯（中）を出す回数。これを超えたら軽
    public const int CompactAfter = 2;   // 軽をこの回数見たら小さく

    public static void Play(Info info)
    {
        if (StageCinematics.BossBusy) return;   // ボスの登場の芝居の間は出さない
        Familiarize(ref info);
        SkillAnnounceView.Get().Show(info);
    }

    // ━━━ 慣れ：スキルごとに知らせを見た回数（セーブする）━━━
    static readonly Dictionary<string, int> seen = new Dictionary<string, int>();
    static int Seen(string key) => seen.TryGetValue(key, out int n) ? n : 0;
    static void Count(string key) => seen[key] = Seen(key) + 1;

    static void Familiarize(ref Info info)
    {
        if (string.IsNullOrEmpty(info.name)) return;
        string key = (info.enemy ? "e/" : "p/") + info.name;
        if (info.tier == Tier.Heavy)
        {
            string hk = "h/" + BossKey(info.boss) + "/" + info.name;
            if (Seen(hk) > 0) info.tier = Tier.Medium;   // 前の挑戦で見た：暗くしない・止めない
            else Count(hk);
        }
        if (info.tier == Tier.Medium)
        {
            if (Seen("b/" + key) >= BandShows) info.tier = Tier.Light;
            else Count("b/" + key);
        }
        if (info.tier == Tier.Light)
        {
            info.slow = false;
            info.compact = Seen(key) >= CompactAfter;
        }
        Count(key);
    }

    static string BossKey(EnemyController boss)
    {
        if (boss == null) return "";
        string n = boss.name;
        int i = n.IndexOf("(Clone)");
        return (i >= 0 ? n.Substring(0, i) : n).Trim();
    }

    // セーブ・ロード（SaveManager）
    public static void GetLists(out List<string> names, out List<int> counts)
    {
        names = new List<string>(seen.Keys);
        counts = new List<int>();
        foreach (string k in names) counts.Add(seen[k]);
    }
    public static void Restore(List<string> names, List<int> counts)
    {
        seen.Clear();
        if (names == null || counts == null) return;
        for (int i = 0; i < names.Count && i < counts.Count; i++)
            if (!string.IsNullOrEmpty(names[i])) seen[names[i]] = counts[i];
    }
    public static void ResetAll() => seen.Clear();

    // ★ ボスのスキル：そのステージで初めて使う時だけ「重」、2 回目からは「中」
    static readonly HashSet<string> heavySeen = new HashSet<string>();
    static bool hooked;
    public static Tier BossTier(EnemyController boss, string skill)
    {
        if (!hooked) { hooked = true; SceneManager.sceneLoaded += (s, m) => heavySeen.Clear(); }
        string key = (boss != null ? boss.name : "") + "/" + skill;
        return heavySeen.Add(key) ? Tier.Heavy : Tier.Medium;
    }

    // 敵の強さ（脅威）で段階を決める：S・A（ボス）＝初めてだけ重、登場の演出がある B（中ボス）＝中、それ以外＝軽
    //   （鷹のように波でたくさん出る脅威 B は軽。帯が何度も出てうるさくならないように）
    public static Tier ForEnemy(EnemyController e, string skill)
    {
        if (e == null || e.profile == null) return Tier.Light;
        switch (e.profile.enemyClass)
        {
            case EnemyClass.S:
            case EnemyClass.A: return BossTier(e, skill);
            case EnemyClass.B: return e.hasEntrance ? Tier.Medium : Tier.Light;
            default: return Tier.Light;
        }
    }
}
