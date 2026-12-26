using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 戦闘中の「初めての時だけ出す知らせ」（2026-11-15。チュートリアルの作り直し）
//
// 説明のカードの代わり。時間は止めず（0.5 秒ほどスローにするだけ）、押さなくても消える。
//   ・防御：盾（防御武器）が敵の攻撃を初めて打ち消した時 →「防御：攻撃を打ち消す」（盾を光らせる）
//   ・自動スキル：自動のスキルが初めて発動した時 →「（名前）：自動発動」（右下の印を光らせる）
//   ・魔法：2 章から、魔法の弾が物理の守りを持つ自分に初めて当たった時 →「魔法：物理の守りを通る」
// どのステージでも聞いている（0 章③で盾を付けていなければ、後で初めて打ち消した時に出る）。
//
// 一度きりの印（Take / Done）は StoryProgress の印に入れる。
// 確認用の設定（StorySettings.debugPlayChapter0）が ON の間は、起動のたびにもう一度出す。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class BattleNotices
{
    public const string DefenseFlag = "notice_defense";
    public const string AutoSkillFlag = "notice_autoskill";
    public const string MagicFlag = "notice_magic_guard";

    const string DefenseText = "防御：攻撃を打ち消す";
    const string AutoSkillText = "：自動発動";
    const string MagicText = "魔法：物理の守りを通る";

    static readonly HashSet<string> session = new HashSet<string>();   // 確認用の設定の時に、この起動で出した物
    static readonly object slowOwner = new object();

    static bool Replay => StorySettings.Instance.debugPlayChapter0;

    // もう出したか
    public static bool Done(string flag) => Replay ? session.Contains(flag) : StoryProgress.HasFlag(flag);

    // まだなら印を付けて true（＝今、出す）
    public static bool Take(string flag)
    {
        if (Done(flag)) return false;
        session.Add(flag);
        StoryProgress.SetFlag(flag);
        return true;
    }

    // 確認用：0 章を最初から遊び直す時に、この起動で出した印を消す
    public static void ResetSession() => session.Clear();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Hook()
    {
        session.Clear();
        BattleEvents.PlayerBlocked -= OnPlayerBlocked;
        BattleEvents.PlayerBlocked += OnPlayerBlocked;
        BattleEvents.PlayerAutoSkillFired -= OnAutoSkill;
        BattleEvents.PlayerAutoSkillFired += OnAutoSkill;
        BattleEvents.EnemyShotHitPlayer -= OnEnemyShotHitPlayer;
        BattleEvents.EnemyShotHitPlayer += OnEnemyShotHitPlayer;
        SceneManager.sceneLoaded += (s, m) => SlowMotion.Release(slowOwner);   // スローの途中でシーンが変わっても戻す
    }

    // ほかの案内（時間を止める場面）の最中と、詳細を見ている間は出さない。次の機会に出す
    static bool Busy => TutorialGate.Guiding || BattleHudFade.Hiding || PlayerController.Current == null || PlayerController.Downed;

    static WeaponBase PlayerDefense(Vector3 near, bool physicalOnly)
    {
        PlayerController player = PlayerController.Current;
        if (player == null) return null;
        WeaponBase best = null;
        float bestDist = float.MaxValue;
        foreach (WeaponBase w in player.GetComponentsInChildren<WeaponBase>())
        {
            if (w.weaponType != WeaponType.Defense) continue;
            if (physicalOnly && w.element != WeaponElement.Physical) continue;
            float d = Vector2.Distance(w.transform.position, near);
            if (d < bestDist) { best = w; bestDist = d; }
        }
        return best;
    }

    static void OnPlayerBlocked(Vector3 position)
    {
        if (Done(DefenseFlag) || Busy) return;
        WeaponBase shield = PlayerDefense(position, false);
        if (shield == null || !Take(DefenseFlag)) return;
        StoryUI ui = StoryUI.Ensure();
        ui.StartCoroutine(BriefSlow(0.5f));
        // ★ 2026-11-18 盾と一緒に回ると読みにくいので、結晶（プレイヤー）の上に止めて出す
        PlayerController pc = Object.FindObjectOfType<PlayerController>();
        StoryUI.NoticeAt(pc != null ? pc.transform : shield.transform, DefenseText, new Vector3(0f, 1.5f, 0f), 2.6f);
        ui.StartCoroutine(GlowWorld(shield.transform, 1.6f));
    }

    static void OnAutoSkill(SkillBase skill)
    {
        if (skill == null || skill.IsEnemyCast || Done(AutoSkillFlag) || Busy) return;
        AutoSkillBadge badge = null;
        foreach (AutoSkillBadge b in Object.FindObjectsOfType<AutoSkillBadge>())
            if (b.Skill == skill) { badge = b; break; }
        if (badge == null || !Take(AutoSkillFlag)) return;
        string name = skill.skillData != null && !string.IsNullOrEmpty(skill.skillData.skillName) ? skill.skillData.skillName : skill.skillName;
        StoryUI.Notice(name + AutoSkillText);
        StoryUI.Ensure().StartCoroutine(GlowUI((RectTransform)badge.transform, 2.4f));
    }

    static void OnEnemyShotHitPlayer(WeaponElement element, Vector3 position)
    {
        if (element != WeaponElement.Magic || Done(MagicFlag) || Busy) return;
        if (StoryProgress.CurrentStageChapter < 2) return;
        if (PlayerDefense(position, true) == null || !Take(MagicFlag)) return;
        StoryUI.Ensure().StartCoroutine(BriefSlow(0.5f));
        StoryUI.Notice(MagicText);
    }

    static IEnumerator BriefSlow(float seconds)
    {
        SlowMotion.Request(slowOwner, 0.3f);
        yield return new WaitForSecondsRealtime(seconds);
        SlowMotion.Release(slowOwner);
    }

    static IEnumerator GlowWorld(Transform target, float seconds)
    {
        TutorialHighlight h = TutorialHighlight.On(target);
        yield return new WaitForSecondsRealtime(seconds);
        if (h != null) h.Off();
    }

    static IEnumerator GlowUI(RectTransform target, float seconds)
    {
        UIHighlight h = UIHighlight.On(target);
        for (float t = 0f; t < seconds && !BattleHudFade.Hiding; t += Time.unscaledDeltaTime) yield return null;   // 詳細を開いたら、印は隠れるので光もやめる
        if (h != null) h.Off();
    }
}
