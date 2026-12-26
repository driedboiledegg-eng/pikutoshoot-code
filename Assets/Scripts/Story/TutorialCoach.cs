using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 案内役：できなかった人にだけ、少しずつ助ける（2026-12-26。docs/CHAPTER0_REWORK.md §3-2）
//
// 時間を止めず、操作に鍵をかけず、「押す → 溜める → 離す」を見守る。助けの段階：
//   0 何も出さない（自分でできた人には、最後まで何も出ない）
//   1 指の動きと「長押し」（しばらく押さない・早く離した）。満タンになったら「離す」
//   2 動く見本の小さな札（2 回早く離した・しばらく経ってもできない）
// 1 つの案内は「始まる条件（作る側が呼ぶ）・成功の条件（Done）・助けの段階」だけで決まる。
// 済んだら Finish。かかった秒数と助けの段階を記録に残す（デバッグの画面の「ステージの記録」）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class TutorialCoach : MonoBehaviour
{
    const string HoldText = "長押し";
    const string ReleaseText = "離す";
    static readonly Vector2 FingerAt = new Vector2(0.46f, 0.175f);   // 囲む敵より下（どこを押してもよい）
    static readonly Vector2 HintAt = new Vector2(0.67f, 0.15f);

    string stepName;
    System.Func<bool> full;      // 満タン（今離せばよい）
    System.Func<bool> resting;   // 休み中（今押しても溜まらない）
    float fingerAfter, demoAfter;

    public int Help { get; private set; }
    public float Seconds { get; private set; }

    float idle, fullFor;
    int early;
    bool pressed, reached, finished;
    TutorialPointer finger;
    HintHandle hint;
    string hintText;
    TutorialDemo demo;
    bool shot;                   // 溜め撃ち（見本の札が、遠くの 1 体に届く絵になる）

    // name：記録に残す名前　fingerAfter：押さないまま何秒で指を出すか　demoAfter：何秒で見本を出すか
    public static TutorialCoach Watch(string name, System.Func<bool> full, System.Func<bool> resting, float fingerAfter = 3f, float demoAfter = 12f, bool shot = false)
    {
        TutorialCoach c = new GameObject("TutorialCoach").AddComponent<TutorialCoach>();
        c.stepName = name;
        c.full = full;
        c.resting = resting;
        c.fingerAfter = fingerAfter;
        c.demoAfter = demoAfter;
        c.shot = shot;
        return c;
    }

    static bool Holding => HoldInputManager.Instance != null && HoldInputManager.Instance.IsHolding;

    void Update()
    {
        if (finished) return;
        if (Time.timeScale <= 0f || PlayerController.Downed || BattleHudFade.Hiding) { Clear(); return; }   // ポーズ・敵の詳細の間は数えない
        float dt = Time.unscaledDeltaTime;
        Seconds += dt;

        if (Holding)
        {
            if (!pressed) { pressed = true; reached = false; fullFor = 0f; }
            idle = 0f;
            if (full()) { reached = true; fullFor += dt; }
            ShowFinger(false);
            // 助けが要った人には満タンですぐ、ほかの人には、押したまま離さない時だけ
            ShowHint(reached && (Help > 0 || fullFor > 1.5f) ? ReleaseText : null);
            if (reached && fullFor > 1.5f) Help = Mathf.Max(Help, 1);
        }
        else
        {
            if (pressed)
            {
                pressed = false;
                if (!reached) { early++; Help = Mathf.Max(Help, 1); idle = Mathf.Max(0f, fingerAfter - 1.2f); }   // 早く離した：欠けた輪を見せてから、もう一度
            }
            if (!resting()) idle += dt;
            bool show = idle >= fingerAfter;
            if (show) Help = Mathf.Max(Help, 1);
            ShowFinger(show);
            ShowHint(show ? HoldText : null);
        }

        if (early >= 2 || Seconds >= demoAfter) Help = 2;
        if (Help >= 2 && demo == null) demo = TutorialDemo.ShowCard(shot: shot);
    }

    // 案内を終える（success：自分の手でできた）
    public void Finish(bool success)
    {
        if (finished) return;
        finished = true;
        Clear();
        HomeTutorial.LogStep($"{stepName}・助け{Help}", Seconds, !success);
        Destroy(gameObject);
    }

    void OnDestroy() => Clear();

    void Clear()
    {
        ShowFinger(false);
        ShowHint(null);
        if (demo != null) demo.Close();
        demo = null;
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
}
