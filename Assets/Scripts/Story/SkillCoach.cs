using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ スキルの案内役（2026-12-26。0 章②。考え方は TutorialCoach と同じ＝できなかった人にだけ助ける）
//   0 使える間、ボタンのふちが光るだけ
//   1 指が「押す → すべる → 離す」と「押したまま狙う」。狙えたら「離す」（しばらく押さない・やめた・外した）
//   2 動く見本の小さな札（2 回続けてやめた・しばらく経ってもできない）
//   待ち時間（準備中・MP 不足）の間は何も出さず、数えない
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class SkillCoach : MonoBehaviour
{
    const string AimText = "押したまま狙う";
    const string ReleaseText = "離す";

    string stepName;
    SkillButtonUI button;
    System.Func<Vector2> slide;   // 指をすべらせる向きと長さ（画面の点）
    System.Func<bool> aimed;      // 今離せば、列に当たる
    float fingerAfter, demoAfter;

    public int Help { get; private set; }
    public float Seconds { get; private set; }

    float idle, aimedFor;
    int quits;
    bool aiming, finished, used;
    TutorialPointer finger;
    HintHandle hint;
    string hintText;
    TutorialDemo demo;

    public static SkillCoach Watch(string name, SkillButtonUI button, System.Func<Vector2> slide, System.Func<bool> aimed, float fingerAfter = 3f, float demoAfter = 14f)
    {
        SkillCoach c = new GameObject("SkillCoach").AddComponent<SkillCoach>();
        c.stepName = name; c.button = button; c.slide = slide; c.aimed = aimed;
        c.fingerAfter = fingerAfter; c.demoAfter = demoAfter;
        SkillBase.PlayerSkillUsed += c.OnUsed;
        return c;
    }

    void OnUsed(SkillBase s) { if (button != null && s == button.skill) used = true; }

    // 使ったけれど列に当たらなかった：次に使える時、すぐ指を出す
    public void Missed()
    {
        Help = Mathf.Max(Help, 1);
        idle = fingerAfter;
    }

    void Update()
    {
        if (finished) return;
        if (button == null || Time.timeScale <= 0f || PlayerController.Downed || BattleHudFade.Hiding && !aiming) { Clear(); return; }
        float dt = Time.unscaledDeltaTime;
        bool now = SkillSelectionController.IsSelected(button);
        if (now)
        {
            if (!aiming) { aiming = true; used = false; aimedFor = 0f; }
            Seconds += dt;
            ShowFinger(false);
            aimedFor = aimed() ? aimedFor + dt : 0f;
            if (aimedFor > 2.5f) Help = Mathf.Max(Help, 1);   // 離せば使えると気づいていない
            ShowHint(Help == 0 ? null : aimedFor > 0.25f ? ReleaseText : AimText);
        }
        else
        {
            if (aiming)
            {
                aiming = false;
                if (used || !button.skill.IsReady) {   // 使った（ための最中も含む）
                    quits = 0; idle = 0f; }
                else { quits++; Help = Mathf.Max(Help, 1); idle = fingerAfter; }   // × でやめた：すぐもう一度
            }
            if (!button.CanUseNow() || !button.skill.IsReady) { ShowFinger(false); ShowHint(null); button.Beckon = false; return; }
            Seconds += dt;
            idle += dt;
            bool show = idle >= fingerAfter;
            if (show) Help = Mathf.Max(Help, 1);
            ShowFinger(show);
            ShowHint(show ? AimText : null);
        }
        button.Beckon = !now;
        if (quits >= 2 || Seconds >= demoAfter) Help = 2;
        if (Help >= 2 && demo == null) demo = TutorialDemo.ShowCard(skill: true);
    }

    public void Finish(bool success)
    {
        if (finished) return;
        finished = true;
        Clear();
        HomeTutorial.LogStep($"{stepName}・助け{Help}", Seconds, !success);
        Destroy(gameObject);
    }

    void OnDestroy() { SkillBase.PlayerSkillUsed -= OnUsed; Clear(); }

    void Clear()
    {
        ShowFinger(false);
        ShowHint(null);
        if (demo != null) demo.Close();
        demo = null;
        if (button != null) button.Beckon = false;
    }

    void ShowFinger(bool on)
    {
        if (on && finger == null) finger = TutorialPointer.Drag((RectTransform)button.transform, slide);
        else if (!on && finger != null) { finger.Off(); finger = null; }
    }

    void ShowHint(string text)
    {
        if (text == hintText) return;
        if (hint != null) hint.Dismiss();
        hint = text != null ? StoryUI.ShowHint(text, null, new Vector2(0.5f, 0.27f)) : null;   // ボタンと HP の札より上、自機より下
        hintText = text;
    }
}
