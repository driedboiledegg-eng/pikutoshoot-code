using System.Collections;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-27 1 章 4 面の案内「敵の大技を止める」（docs/CHAPTER0_REWORK.md §3-9）
//   金まで溜めて待ち、門番が赤く構えたら離す → 崩しのゲージが半分溜まる → もう 1 回当てると満タンで崩れる（決まりは ChargeHit・BossBreak）。
//   操作に鍵はかけない
//   1 回目の大技：何も出さない（自分で当てた人には、最後まで出ない）
//   受けた後    ：時間を止めて、実際の画面の絵 3 枚と文で説明する（PhotoGuide）。2 回外したら、もう 1 度だけ出す
//   2 回目から  ：構えの約 2 秒前に指と「長押し」→ 溜める →「赤く構えるまで待つ」→ 赤く構えたら「離す」。構えを長めにする
//   1 回当てた後：案内なしでもう 1 回（確かめ）。外したら、また案内を出す。2 回当てて崩れたら終わり
//   お供は、2 回当てた後（または大技が 5 回過ぎた後）に出る。1 回目の後に出すと、盾兵が矢を受け止めて、正しく離しても当たらない
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class GateLesson : MonoBehaviour
{
    const string Flag = "c1_stop_lesson";
    const string HoldText = "長押し", ReleaseText = "離す", ChargeText = "金になるまで溜める", WaitText = "赤く構えるまで待つ";
    const float Before = 2f;             // 構えの何秒前から誘うか（溜めが遅い武器はその分早く）
    const float FirstExtra = 0.3f, MissExtra = 0.3f, MaxExtra = 0.9f;   // 構えを長くする分（0.9 → 1.2 秒）
    const float MeleeLead = 0.35f;       // 薙ぎ払いだけの時：構えが終わる少し前に離す（走って来た所に当たる）
    const float NextIn = 4.5f;           // 次の大技までの秒（ふだんは槍を投げる間は数えないので 20 秒ほど空き、教えた事が続かない）
    const float FillEach = 0.52f;        // 案内の間だけ：どの武器でも 2 回で崩れる
    const int GuardsAfter = 5;
    static readonly Vector2 FingerAt = new Vector2(0.46f, 0.175f), HintAt = new Vector2(0.67f, 0.15f);

    public static void StartIfNeeded()
    {
        StageData s = GameManager.Instance != null ? GameManager.Instance.currentStageData : null;
        if (s == null || s.name != "C1_Stage04_Data" || BattleNotices.Done(Flag)) return;
        current = new GameObject("GateLesson").AddComponent<GateLesson>();
        current.scroll = FindObjectOfType<StageScrollManager>();
    }

    // お供を待たせているか（ボスと同じ波に入った時から。TutorialHold.SpawnStopped が見る）
    static GateLesson current;
    StageScrollManager scroll;
    bool guardsOut;
    public static bool HoldsGuards => current != null && !current.guardsOut && current.scroll != null && current.scroll.CurrentWaveIndex >= BossWave;
    const int BossWave = 2;

    TutorialPointer finger;
    HintHandle hint;
    string hintText;
    int shown;                           // 説明を出した数

    IEnumerator Start()
    {
        StoryUI.Ensure();
        EnemyController boss = null;
        while (boss == null)
        {
            foreach (EnemyController e in EnemyController.Active)
                if (e != null && e.name.StartsWith("村の門番")) { boss = e; break; }
            yield return null;
        }
        while (boss != null && (boss.bossMove == null || boss.breaker == null)) yield return null;
        if (boss == null) { Destroy(gameObject); yield break; }

        BossMovement move = boss.bossMove;
        boss.breaker.LessonFill = FillEach;
        int stops = 0, misses = 0, help = 0;
        bool guide = false;              // 次の大技で案内を出す
        float seconds = 0f;
        while (Alive(boss) && stops < 2)
        {
            // 大技が来るまで
            float waited = 0f;
            int count = move.LungeCount, before = boss.breaker.OpenCharges;
            move.ExtraWindup = guide ? Mathf.Min(MaxExtra, FirstExtra + MissExtra * Mathf.Max(0, misses - 1)) : 0f;
            while (Alive(boss) && move.LungeCount == count)
            {
                seconds += Time.deltaTime;
                if (count > 0) move.Hurry(NextIn);
                if (count > 0 && (move.Retreating || move.LungeIn < NextIn - 1.5f)) SkillStatus.Of(boss).HoldAttacks(0.2f);   // 下がる間と、誘っている間は槍を投げない（投げる間は大技までの秒が進まない）
                bool near = guide && !boss.breaker.Broken && move.LungeIn < Mathf.Max(Before, ChargeSeconds() + 1.1f);
                if (near && waited < 8f && Resting()) { waited += Time.deltaTime; move.Delay(ChargeSeconds() + 0.8f); Clear(); yield return null; continue; }   // 休んでいる武器が溜められるまで、大技を待たせる
                Guide(near, false, misses);
                yield return null;
            }
            // 構えている間・走って来る間
            float t = 0f;
            while (Alive(boss) && (move.InWindup || move.Rushing) && boss.breaker.OpenCharges == before)
            {
                t += Time.deltaTime; seconds += Time.deltaTime;
                Guide(guide, HasShot() ? t > 0.1f : t > move.WindLen - MeleeLead, misses);
                yield return null;
            }
            yield return null;
            Clear();
            if (!Alive(boss)) break;
            if (boss.breaker.OpenCharges > before)
            {
                stops++;
                if (guide) help++;
                guide = false; misses = 0;
                guardsOut = stops >= 2;
                BattleNotices.Take(Flag);
            }
            else
            {
                if (guide) misses++;
                guide = true;
                if (shown == 0 || (shown == 1 && misses >= 2))
                {
                    float rest = 0f;
                    while (Alive(boss) && rest < 0.5f) { rest += Time.deltaTime; yield return null; }   // 突きを受けたのを見てから
                    if (!Alive(boss)) break;
                    if (CanHold()) { shown++; Explain(); while (PhotoGuide.Current != null) yield return null; }
                }
                if (move.LungeCount >= GuardsAfter) guardsOut = true;
            }
        }
        if (boss != null && move != null) { move.ExtraWindup = 0f; boss.breaker.LessonFill = 0f; }
        HomeTutorial.LogStep($"大技を止める・助け{help}", seconds, stops == 0);
        Destroy(gameObject);
    }

    static bool Alive(EnemyController e) => e != null && !e.IsDeadNow && !PlayerController.Downed;

    // near：誘う間　now：今離せば当たる
    void Guide(bool near, bool now, int misses)
    {
        if (!near || Time.timeScale <= 0f || BattleHudFade.Hiding || !CanHold()) { Clear(); return; }
        bool holding = HoldInputManager.Instance != null && HoldInputManager.Instance.IsHolding;
        ShowFinger(!holding && !now);
        ShowHint(holding ? (!Full() ? ChargeText : now ? ReleaseText : WaitText) : now ? null : HoldText);
    }

    void Clear()
    {
        ShowFinger(false);
        ShowHint(null);
    }

    void OnDestroy()
    {
        Clear();
        if (current == this) current = null;
    }

    void ShowFinger(bool on)
    {
        if (on && finger == null) finger = TutorialPointer.AtViewport(FingerAt, TutorialPointer.Mode.Hold);
        else if (!on && finger != null) { finger.Off(); finger = null; }
    }

    void ShowHint(string text)
    {
        if (text == hintText) return;
        if (hint != null) hint.Dismiss();
        hint = text != null ? StoryUI.ShowHint(text, null, HintAt) : null;
        hintText = text;
    }

    // 実際の画面の絵と文。遠距離の武器が無い人には、薙ぎ払いの絵
    static void Explain()
    {
        bool shot = HasShot();
        string k = shot ? "shot_" : "sweep_";
        PhotoGuide.Show("大技を崩す", "Gate", new[]
        {
            new PhotoGuide.Step { photos = new[] { k + "1a", k + "1b" }, press = new[] { true, true }, text = "長押しして\n<color=#FFD25A>金</color>になるまで\n溜める" },
            new PhotoGuide.Step { photos = new[] { k + "2a", k + "2b" }, press = new[] { true, false }, text = shot ? "敵が<color=#FF7A62>赤く</color>構えたら\n指を離す" : "<color=#FF7A62>赤く</color>構えた敵が\n走って来たら\n指を離す" },
            new PhotoGuide.Step { photos = new[] { k + "3a", k + "3b" }, text = "当てると\nゲージが溜まる\n満タンで止まる" },
        });
    }

    // ─── 付けている武器 ───
    static WeaponBase[] Weapons() => PlayerController.Current != null ? PlayerController.Current.GetComponentsInChildren<WeaponBase>() : new WeaponBase[0];
    static bool Shot(WeaponBase w) => !w.IsMeleeOrbit && w.HasPlayerHold && w.weaponType != WeaponType.Defense;
    static bool Sweep(WeaponBase w) => w.SweepsAround && w.HasPlayerHold;

    static bool HasShot() { foreach (WeaponBase w in Weapons()) if (Shot(w)) return true; return false; }
    static bool CanHold() { foreach (WeaponBase w in Weapons()) if (Shot(w) || Sweep(w)) return true; return false; }

    // 弓などがあればその溜め、無ければ薙ぎ払いの溜め（いちばん早い物）
    static float ChargeSeconds()
    {
        bool shot = HasShot();
        float s = 9f;
        foreach (WeaponBase w in Weapons()) if (shot ? Shot(w) : Sweep(w)) s = Mathf.Min(s, w.ChargeSeconds);
        return s < 9f ? s : 0f;
    }

    static bool Resting()
    {
        if (HoldInputManager.Instance != null && HoldInputManager.Instance.IsHolding && Full()) return false;
        bool shot = HasShot(), any = false;
        foreach (WeaponBase w in Weapons())
            if (shot ? Shot(w) : Sweep(w)) { if (!(shot ? w.IsOverheated : w.IsMeleeRecovering)) return false; any = true; }
        return any;
    }

    static bool Full()
    {
        bool shot = HasShot();
        foreach (WeaponBase w in Weapons()) if (shot ? Shot(w) && w.IsReleaseShotReady : Sweep(w) && w.Charge01 >= 1f) return true;
        return false;
    }
}
