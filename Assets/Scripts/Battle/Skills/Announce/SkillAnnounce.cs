using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ スキル発動の知らせ（docs/SKILL_FX_PLAN.md §発動の知らせ）
//   2026-12-09 カードと帯の段階式にした → 2026-12-10 やめて、ふだん見ている所で自然に分かる形にした
//   （開発者「通知というより、自然にわかりやすくしたい」。案 ①a・②a・③a）
//   自分：下のスキルの枠（自動の印）が光り、そこから光の筋が自機へ飛んで、自機がスキルの色に一瞬光る
//   敵：構えの間、体の縁がスキルの色に脈打ち、頭の上に小さなアイコンの紋章（文字なし）。放つ瞬間に紋章が弾ける。
//       すくみで取りやめたら紋章は灰色になって落ちる
//   ボス：そのボスのそのスキルを初めて見た時だけ、カメラが少し寄って一瞬止まり、画面の上に技の名前を小さく
//         （見た事はセーブに覚える。2 回目からは構えと紋章だけ）
//   見た目と動きは SkillAnnounceView
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class SkillAnnounce
{
    public struct Info
    {
        public bool enemy;
        public Sprite icon;
        public string name;
        public Color color;
        public Transform caster;    // 自機・敵（null なら持ち主での見せ方なし）
        public EnemyController boss;
        public SkillBase skill;     // 自分：光らせる枠を探す
        public float windup;        // 敵：構えの秒（0 ならすぐ放つ）
    }

    // 敵の紋章：放つ時に Release、取りやめたら Cancel
    public class Handle
    {
        internal System.Action<bool> end;
        bool done;
        public void Release() { if (done) return; done = true; end?.Invoke(true); }
        public void Cancel() { if (done) return; done = true; end?.Invoke(false); }
    }

    public static Handle Play(Info info)
    {
        if (StageCinematics.BossBusy) return null;   // ボスの登場の芝居の間は出さない
        SkillAnnounceView view = SkillAnnounceView.Get();
        if (!info.enemy) { view.Player(info); return null; }
        return view.Enemy(info, FirstBossUse(info));
    }

    // ━━━ ボスのスキルを初めて見たか（セーブする）━━━
    static readonly Dictionary<string, int> seen = new Dictionary<string, int>();

    static bool FirstBossUse(Info info)
    {
        EnemyController e = info.boss;
        if (e == null || e.profile == null || string.IsNullOrEmpty(info.name)) return false;
        if (e.profile.enemyClass != EnemyClass.S && e.profile.enemyClass != EnemyClass.A) return false;
        string key = "h/" + BossKey(e) + "/" + info.name;
        if (seen.ContainsKey(key)) return false;
        seen[key] = 1;
        return true;
    }

    static string BossKey(EnemyController boss)
    {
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
            if (!string.IsNullOrEmpty(names[i]) && names[i].StartsWith("h/")) seen[names[i]] = counts[i];
    }
    public static void ResetAll() => seen.Clear();
}
