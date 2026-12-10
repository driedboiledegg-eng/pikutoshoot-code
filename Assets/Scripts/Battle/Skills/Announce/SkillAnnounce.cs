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
    }

    public static void Play(Info info)
    {
        if (StageCinematics.BossBusy) return;   // ボスの登場の芝居の間は出さない
        SkillAnnounceView.Get().Show(info);
    }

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
