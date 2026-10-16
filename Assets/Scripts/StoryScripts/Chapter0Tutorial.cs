using UnityEngine;
using System.Collections;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 0章のチュートリアル（戦闘中の進行役）。docs/STORY_IMPL.md §7
//
// 0章のステージが始まると StageScrollManager が置く。ステージごとの台本を順に進める。
//   ① 封印跡  ：プロローグ（おとぎ話。初回のみ）→ 暗転から明ける → 武器が目に付く（目の前に敵が1体立っている）
//               → 武器が手に入り、射程内のその敵を自動で攻撃して倒す → 残りの敵が現れる（撃退するまで地面は止まる）
//               → 地面が流れ出し、新しい敵が現れたらスロー、長押しで軌道を変えられると案内「長押し」
//               → 弓の見回り兵が撃ってきたらスロー、その敵を目立たせて「タップ」で持ち物を確認 → 何もない所をタップして閉じる
//   ② 外れ    ：弓の見回り兵で「射程外」 → HPが減ったら「HPが減っている。スキルで回復する」と、スキルのカードを金色の枠で
//               囲んで「選ぶ」「タップ」（スローは最初の少しだけ）→ 最後に盾持ち（盾を奪う。②では防御の説明はしない）
//   ③ 岸辺    ：敵の盾に初めて防がれた時・自分の盾で初めて防いだ時に、防御の説明カード → 見回りの長（スキルを奪う）
// ルール：ヒントの枠は操作を教える時だけ。起きたことは知覚ログが短く言い当てる。
//         大事な場面では、地面と敵の出現を止め（TutorialHold）、時間をほぼ止めて（SlowMotion）文字に集中させる。
// 文言はすべて下の Text にまとめてある（【仮】のものは後で差し替える）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class Chapter0Tutorial : MonoBehaviour
{
    // ─── 文言 ───
    static class Text
    {
        // 操作ヒント
        public const string Hold = "長押し";
        public const string Tap = "タップ";
        public const string TapEmpty = "何もない所をタップ";
        public const string Select = "選ぶ";

        // 案内の文（画面の上の方）【仮】
        public const string HoldGuide = "長押しで、武器の軌道を変えられる";
        public const string CheckBelongings = "敵をタップして、持ち物を確認する";
        public const string AutoAttackGuide = "武器は、射程内の敵を自動で攻撃する";
        public const string HealGuide = "HPが減っている。スキルで回復する";

        // 知覚ログ
        public const string OutOfRange = "射程外";
        public const string Repaired = "損傷を修復";
        public const string EnemyBlocked = "攻撃を防がれた";
        public const string PlayerBlocked = "攻撃を相殺";

        // 防御の説明カード【仮】
        public const string EnemyDefenseTitle = "防御";
        public const string EnemyDefenseBody = "盾などの防御の武器は、\n飛んでくる攻撃を消す。\n敵も、防御の武器を持っている。";
        public const string PlayerDefenseTitle = "防御";
        public const string PlayerDefenseBody = "自分の防御の武器も、\n近づく攻撃へ向かって消す。\n攻撃の武器と一緒に持つ。";
    }

    const float FocusTimeScale = 0.15f;   // 大事な場面の時間の速さ（ほぼ止まる）


    int stageIndex;
    bool focused;

    // 0章のステージなら進行役を置く
    public static void StartIfNeeded()
    {
        StageData stage = GameManager.Instance != null ? GameManager.Instance.currentStageData : null;
        if (!Chapter0.Contains(stage)) return;
        if (FindObjectOfType<Chapter0Tutorial>() != null) return;

        Chapter0Tutorial tutorial = new GameObject("Chapter0Tutorial").AddComponent<Chapter0Tutorial>();
        tutorial.stageIndex = Chapter0.Continent.stages.IndexOf(stage);

        // ① は、この時点で地面と敵の出現を止め、最初に出た敵を射程内に立たせておく（プロローグ中に近づかないように）
        if (tutorial.stageIndex == 0)
        {
            TutorialHold.Hold(tutorial);
            tutorial.PrepareDemoEnemy();
        }
    }

    // ① 最初の敵：プレイヤーの少し前（武器の射程内）に立たせ、動かないようにする。
    //   武器を拾った瞬間に、武器が自動でこの敵を攻撃する（武器は射程内の敵を自動で攻撃する、を見せる）
    EnemyController demoEnemy;
    static readonly Vector3 DemoEnemyOffset = new Vector3(0.5f, 1.7f, 0f);

    void PrepareDemoEnemy()
    {
        Transform player = PlayerTransform();
        foreach (EnemyController e in FindObjectsOfType<EnemyController>())
        {
            demoEnemy = e;
            break;
        }
        if (demoEnemy == null || player == null) return;
        demoEnemy.transform.position = player.position + DemoEnemyOffset;
        demoEnemy.PauseMovement(9999f);
    }

    void Start()
    {
        StoryUI.Ensure();
        switch (stageIndex)
        {
            case 0: StartCoroutine(Stage1()); break;
            case 1: StartCoroutine(Stage2()); break;
            case 2: StartCoroutine(Stage3()); break;
        }
    }

    void OnDestroy()
    {
        Focus(false);
        foreach (object owner in briefSlowOwners) SlowMotion.Release(owner);   // 途中でシーンが変わっても戻す
        TutorialHold.Release(this);
        BattleEvents.EnemyBlocked -= OnEnemyBlocked;
        BattleEvents.PlayerBlocked -= OnPlayerBlocked;
    }

    // ━━━ ① 封印跡：軌道と奪取 ━━━
    IEnumerator Stage1()
    {
        // 武器が手に入るまでは、地面も敵の出現も止める
        TutorialHold.Hold(this);

        // プロローグ（村に伝わるおとぎ話。初めての時だけ）→ 暗転から明ける
        PrologueView prologue = PrologueView.StartIfNeeded();
        while (prologue != null && !prologue.Finished) yield return null;
        StoryUI.FadeFromBlack(1.6f);
        yield return new WaitForSecondsRealtime(2f);

        // 武器が目に付く（目の前には敵が立っている）→ 手に入る
        yield return new WaitForSecondsRealtime(1.5f);
        foreach (WeaponPickup pickup in FindObjectsOfType<WeaponPickup>())
        {
            pickup.Pick();
            yield return new WaitForSecondsRealtime(0.25f);
        }

        // 武器は射程内の敵を自動で攻撃する：目の前の敵を、手に入れた武器がそのまま攻撃して倒す
        if (demoEnemy != null)
        {
            GameObject autoGuide = StoryUI.ShowGuide(Text.AutoAttackGuide);
            float t0 = Time.time;
            while (demoEnemy != null && demoEnemy.GetCurrentHP() > 0f && Time.time - t0 < 10f) yield return null;
            if (demoEnemy != null) demoEnemy.PauseMovement(0f);   // 倒しきれなかったら動き出す
            yield return new WaitForSecondsRealtime(0.8f);
            StoryUI.HideGuide(autoGuide);
        }
        else
        {
            yield return new WaitForSecondsRealtime(1f);   // 武器が軌道に加わるのを見せる
        }

        // 残りの敵が現れる。撃退するまで地面は止めたまま
        TutorialHold.Release(this);
        TutorialHold.HoldScroll(this);
        StageScrollManager scroll = FindObjectOfType<StageScrollManager>();
        while (scroll != null && scroll.CurrentWaveIndex < 1 && !scroll.StageFinished) yield return null;
        TutorialHold.Release(this);   // 地面が流れ出す

        // 新しい敵が現れたら：スローにして、長押しで軌道を変えられると案内する
        yield return WaitUntilEnemy(e => true);
        Focus(true);
        GameObject holdGuide = StoryUI.ShowGuide(Text.HoldGuide);
        HintHandle holdHint = StoryUI.ShowHint(Text.Hold, PlayerTransform(), new Vector2(0.5f, 0.4f));
        while (HoldInputManager.Instance == null || !HoldInputManager.Instance.IsHolding) yield return null;
        Focus(false);   // 押し始めたら時間を戻し、軌道が広がるのを見せる
        yield return WaitUntilHeldOr(0.5f, 6f);
        holdHint.Dismiss();
        StoryUI.HideGuide(holdGuide);

        // 弓の見回り兵が撃ってきたら：スローにして、その敵を目立たせ、タップで持ち物を確認するよう案内する
        EnemyController archer = null;
        System.Action<EnemyController> onFired = e =>
        {
            if (archer == null && e != null && e.name.StartsWith("見回り兵")) archer = e;
        };
        BattleEvents.EnemyFired += onFired;
        while (archer == null) yield return null;
        BattleEvents.EnemyFired -= onFired;

        Focus(true);
        TutorialHighlight highlight = TutorialHighlight.On(archer.transform);
        GameObject guide = StoryUI.ShowGuide(Text.CheckBelongings);
        HintHandle tapHint = StoryUI.ShowHint(Text.Tap, archer.transform, new Vector2(0.5f, 0.6f));
        while (!EnemyTapDetail.IsOpen && archer != null) yield return null;
        tapHint.Dismiss();
        StoryUI.HideGuide(guide);
        if (highlight != null) highlight.Off();

        // 何もない所をタップして閉じる
        if (EnemyTapDetail.IsOpen)
        {
            yield return new WaitForSecondsRealtime(0.8f);   // 詳細を読む間
            HintHandle closeHint = StoryUI.ShowHint(Text.TapEmpty, null, new Vector2(0.7f, 0.3f));
            while (EnemyTapDetail.IsOpen) yield return null;
            closeHint.Dismiss();
        }
        Focus(false);
        // 倒すと武器を奪う（知覚ログ「武器を奪取」。軌道には加わらず、ステージ後に受け取る）
    }

    // ━━━ ② 封印跡の外れ：遠近の違いとスキル ━━━
    IEnumerator Stage2()
    {
        StartCoroutine(WatchOutOfRange());

        // HPが減ったら（減らなくても、しばらく戦ったら）回復スキルを教える
        float start = Time.time;
        PlayerController player = FindObjectOfType<PlayerController>();
        while (player != null && player.HPRatio > 0.6f && Time.time - start < 40f) yield return null;

        SkillButtonUI healButton = FindHealButton();
        if (healButton == null) yield break;

        // 気づけるよう最初の少しだけスローにし、あとは普通の速さで案内を出したままにする
        //   画面上部の案内文と、スキルのカードを囲む金色の枠は、スキルを使うまで消さない
        StartCoroutine(BriefSlow(1.2f));
        GameObject healGuide = StoryUI.ShowGuide(Text.HealGuide);
        UIHighlight healFrame = UIHighlight.On((RectTransform)healButton.transform);
        while (true)
        {
            HintHandle select = StoryUI.ShowHintOnUI(Text.Select, (RectTransform)healButton.transform);
            while (!SkillSelectionController.IsSelected(healButton)) yield return null;
            select.Dismiss();

            HintHandle tap = StoryUI.ShowHint(Text.Tap, null, new Vector2(0.5f, 0.55f));
            while (SkillSelectionController.IsSelected(healButton)) yield return null;
            tap.Dismiss();

            // 使えた（クールタイムに入った）なら終わり。取り消した時は、もう一度教える
            if (healButton.skill != null && !healButton.skill.IsReady)
            {
                StoryUI.Log(Text.Repaired);
                StoryUI.HideGuide(healGuide);
                if (healFrame != null) healFrame.Off();
                break;
            }
            yield return new WaitForSecondsRealtime(0.3f);
        }
        // 最後に盾持ちが出る（盾を奪う。3本の上限のため軌道には加わらない）
    }

    // 短いスロー（実時間 seconds 秒）
    readonly System.Collections.Generic.List<object> briefSlowOwners = new System.Collections.Generic.List<object>();
    IEnumerator BriefSlow(float seconds)
    {
        object owner = new object();
        briefSlowOwners.Add(owner);
        SlowMotion.Request(owner, 0.2f);
        yield return new WaitForSecondsRealtime(seconds);
        SlowMotion.Release(owner);
        briefSlowOwners.Remove(owner);
    }

    // 弓の見回り兵（遠距離）が、近接武器の届かない距離にしばらくいたら「射程外」
    IEnumerator WatchOutOfRange()
    {
        float farTime = 0f;
        while (true)
        {
            EnemyController far = FindEnemy(e => e.GetComponent<EnemyWeapon>() != null && DistanceToPlayer(e) > 3f);
            farTime = far != null ? farTime + Time.deltaTime : 0f;
            if (farTime > 1.5f)
            {
                StoryUI.Log(Text.OutOfRange);
                yield break;
            }
            yield return null;
        }
    }

    SkillButtonUI FindHealButton()
    {
        StageData stage = GameManager.Instance != null ? GameManager.Instance.currentStageData : null;
        SkillData heal = stage != null ? stage.grantSkill : null;
        foreach (SkillButtonUI b in FindObjectsOfType<SkillButtonUI>())
        {
            if (b.skill == null) continue;
            if (heal != null && b.skill.skillData == heal) return b;
            if (b.skill.skillName.Contains("ヒール")) return b;
        }
        return null;
    }

    // ━━━ ③ 岸辺：防御（敵も自分も） ━━━
    bool enemyBlockShown, playerBlockShown, cardOpen;

    IEnumerator Stage3()
    {
        BattleEvents.EnemyBlocked += OnEnemyBlocked;
        BattleEvents.PlayerBlocked += OnPlayerBlocked;
        yield break;
        // 見回りの長の「接近」と、スキルの「能力を奪取」は StoryUI が出す
    }

    void OnEnemyBlocked(Vector3 position)
    {
        if (enemyBlockShown || cardOpen) return;
        enemyBlockShown = true;
        StoryUI.Log(Text.EnemyBlocked);
        StartCoroutine(ShowCardAfter(0.35f, Text.EnemyDefenseTitle, Text.EnemyDefenseBody));
    }

    void OnPlayerBlocked(Vector3 position)
    {
        if (playerBlockShown || cardOpen) return;
        playerBlockShown = true;
        StoryUI.Log(Text.PlayerBlocked);
        StartCoroutine(ShowCardAfter(0.35f, Text.PlayerDefenseTitle, Text.PlayerDefenseBody));
    }

    // 弾かれた様子を少し見せてから、説明カードを出す（カードを出している間は地面と敵の出現も止める）
    IEnumerator ShowCardAfter(float delay, string title, string body)
    {
        cardOpen = true;
        yield return new WaitForSecondsRealtime(delay);
        TutorialHold.Hold(this);
        bool closed = false;
        StoryUI.ShowCard(title, body, () => closed = true);
        while (!closed) yield return null;
        TutorialHold.Release(this);
        cardOpen = false;
    }

    // ━━━ 共通 ━━━

    // 大事な場面：地面と敵の出現を止め、時間をほぼ止める
    void Focus(bool on)
    {
        if (on == focused) return;
        focused = on;
        if (on)
        {
            TutorialHold.Hold(this);
            SlowMotion.Request(this, FocusTimeScale);
        }
        else
        {
            TutorialHold.Release(this);
            SlowMotion.Release(this);
        }
    }

    IEnumerator WaitUntilEnemy(System.Func<EnemyController, bool> match)
    {
        while (FindEnemy(match) == null) yield return null;
    }

    // 画面に見えている敵のうち、条件に合う最初の1体
    static EnemyController FindEnemy(System.Func<EnemyController, bool> match)
    {
        Camera cam = Camera.main;
        foreach (EnemyController e in FindObjectsOfType<EnemyController>())
        {
            if (e.GetCurrentHP() <= 0f) continue;
            if (cam != null)
            {
                Vector3 vp = cam.WorldToViewportPoint(e.transform.position);
                if (vp.x < 0f || vp.x > 1f || vp.y < 0f || vp.y > 1f) continue;
            }
            if (match(e)) return e;
        }
        return null;
    }

    static Transform PlayerTransform()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        return p != null ? p.transform : null;
    }

    static float DistanceToPlayer(EnemyController e)
    {
        Transform p = PlayerTransform();
        return p != null ? Vector2.Distance(p.position, e.transform.position) : float.MaxValue;
    }

    // 長押しを seconds 秒続けたら（timeout 秒たったら、続けなくても次へ）
    static IEnumerator WaitUntilHeldOr(float seconds, float timeout)
    {
        float held = 0f, elapsed = 0f;
        while (held < seconds && elapsed < timeout)
        {
            HoldInputManager input = HoldInputManager.Instance;
            held = input != null && input.IsHolding ? held + Time.unscaledDeltaTime : 0f;
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    // 長押しを seconds 秒続けたら
    static IEnumerator WaitUntilHeld(float seconds)
    {
        float held = 0f;
        while (held < seconds)
        {
            HoldInputManager input = HoldInputManager.Instance;
            held = input != null && input.IsHolding ? held + Time.unscaledDeltaTime : 0f;
            yield return null;
        }
    }
}
