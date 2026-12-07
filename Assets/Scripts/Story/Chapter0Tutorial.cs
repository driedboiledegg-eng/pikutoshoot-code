using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 0章のチュートリアル（戦闘中の進行役）。2026-11-15 作り直し（説明のカードをやめた）
//
// 案内は 3 つだけ：押す所を示す指／操作ヒントの札（2〜8 文字）／無機質な知らせ（1 行・自動で消える）。
// 時間を止める（暗幕＋見てほしい所だけ明るく）のは、押してほしい時だけ。0 章で 4 回（2026-11-15 幻猪の突進を足した）：
//   ① 封印跡：木の枝を拾う（知らせ）→【止める 1】長押し → 離す（目の前の敵が吹き飛んで倒れる）
//              → 第二波：石を拾う（知らせ「石を取得：遠距離」）→ 第三波：猪 →「幻猪の突進を奪取」
//              → 最終波：弓の見回り兵（射程の中で戦える）→「弓を奪取」
//   ② 外れ  ：【止める 2】HP 半分で始まり、開始すぐに回復スキル（「押す」→「どこかを押す」。2026-11-16。済んだ後は満タンで始まる）
//              【止める 3】最初の敵が画面に入ったら幻猪の突進（「押す」→「敵を押す」。ホームで装備している時だけ）
//              野うさぎが初めてかわす →「回避」／倒す →「脱兎を奪取」／最後の敵 →「槍を奪取」「盾を奪取」
//   ③ 岸辺  ：盾が初めて打ち消す・脱兎が初めて自動で発動（BattleNotices。どのステージでも一度だけ）
//              ボスの弓の見回り兵は、こちらの射程の外から撃つ →【止める 4】「敵をタップ」→「外をタップ」
//              →「長押し」→ 光ったら「離す」（溜め撃ち。知らせ「溜め撃ちの後：しばらく撃てない」）→ 倒す →「脅威を排除」
// 一度きりの案内は印（BattleNotices.Take）で覚える。済んでいれば止めずに普通に遊べる。
// 説明した操作は、説明が出るまで使えない（近接の長押し＝①、敵のタップと溜め撃ち＝③）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class Chapter0Tutorial : MonoBehaviour
{
    // ─── 文言 ───
    static class Text
    {
        // 操作ヒント（短い指示）
        // ★ 2026-12-07 目的の言葉に（長押しの操作は指の「押したまま」の動きで見せる）
        public const string Hold = "敵を飛ばす";
        public const string Charge = "溜めて撃つ";
        public const string Release = "離す";
        public const string TapEnemy = "敵をタップ";
        public const string TapOutside = "外をタップ";
        public const string Select = "スキルを使う";
        public const string Use = "どこかを押す";
        public const string Aim = "敵を狙う";

        // 知らせ（体言止め・1 行）
        public const string GotStick = "木の枝を取得";
        public const string GotStone = "石を取得：遠距離";
        public const string Dodge = "回避";
        public const string Stolen = "を奪取";
        public const string AutoAttack = "武器：自動で攻撃";
        public const string Overheat = "溜め撃ちの後：しばらく撃てない";
        public const string Repaired = "損傷を修復";
        public const string Cleared = "脅威を排除";
    }

    // 一度きりの印
    const string HoldFlag = "ch0_hold";
    const string StoneFlag = "ch0_stone";
    const string HealFlag = "ch0_heal";
    const string BoarFlag = "ch0_boar";
    const string DodgeFlag = "ch0_dodge";
    const string BossFlag = "ch0_boss_lesson";

    const float FocusTimeScale = 0.15f;   // 止める場面の時間の速さ（ほぼ止まる）
    const float Darkness = 0.6f;          // 暗幕の濃さ

    int stageIndex;
    bool focused;
    bool holdLesson;   // ①：長押しの案内をする（まだ済んでいない）

    // 0章のステージなら進行役を置く
    public static void StartIfNeeded()
    {
        StageData stage = GameManager.Instance != null ? GameManager.Instance.currentStageData : null;
        if (!Chapter0.Contains(stage)) return;
        if (FindObjectOfType<Chapter0Tutorial>() != null) return;

        Chapter0Tutorial tutorial = new GameObject("Chapter0Tutorial").AddComponent<Chapter0Tutorial>();
        tutorial.stageIndex = Chapter0.Continent.stages.IndexOf(stage);

        if (tutorial.stageIndex == 0)
        {
            if (StorySettings.Instance.debugPlayChapter0) BattleNotices.ResetSession();   // 確認用：最初から出し直す
            // ① は、この時点で地面と敵の出現を止め、最初の敵を画面の上の外で待たせておく（プロローグ中に近づかないように）
            tutorial.holdLesson = !BattleNotices.Done(HoldFlag);
            if (tutorial.holdLesson)
            {
                TutorialHold.Hold(tutorial);
                tutorial.PrepareDemoEnemy();
            }
        }
    }

    // ① 最初の敵：灯りを持って上から近づき、プレイヤーの少し前（木の枝の届く所）で止まる。長押しの押し出しでだけ倒れる
    EnemyController demoEnemy;
    static readonly Vector3 DemoEnemyOffset = new Vector3(0.4f, 1.5f, 0f);

    void PrepareDemoEnemy()
    {
        Transform player = PlayerTransform();
        foreach (EnemyController e in FindObjectsOfType<EnemyController>())
        {
            demoEnemy = e;
            break;
        }
        if (demoEnemy == null || player == null) return;
        Camera cam = Camera.main;
        float top = cam != null ? cam.transform.position.y + cam.orthographicSize + 1f : player.position.y + 7f;
        demoEnemy.transform.position = new Vector3(player.position.x + DemoEnemyOffset.x, top, 0f);
        demoEnemy.PauseMovement(9999f);
        demoEnemy.onlyPushDamage = true;   // ★ 武器の自動攻撃は効かない。長押しを離した押し出しでだけ倒れる
    }

    void Start()
    {
        StoryUI.Ensure();
        TutorialGate.ResetAll();
        BattleEvents.Stolen += OnStolen;
        // 敵のタップと溜め撃ちは、③のボスの案内まで使えない
        bool bossLesson = !BattleNotices.Done(BossFlag);
        EnemyTapDetail.Locked = bossLesson;
        TutorialGate.RangedHoldLocked = bossLesson;
        switch (stageIndex)
        {
            case 0: StartCoroutine(Stage1()); break;
            case 1: StartCoroutine(Stage2()); break;
            case 2: StartCoroutine(Stage3()); break;
        }
    }

    void OnDestroy()
    {
        chargeTarget = null;
        TutorialGate.ResetAll();
        EnemyTapDetail.Locked = false;
        Focus(false);
        TutorialHold.Release(this);
        BattleEvents.EnemyDodged -= OnEnemyDodged;
        BattleEvents.Stolen -= OnStolen;
    }

    // ━━━ ① 封印跡：木の枝・長押し（止める 1）・石・弓を奪う ━━━
    IEnumerator Stage1()
    {
        TutorialGate.MeleeHoldLocked = holdLesson;
        StartCoroutine(BringArchersClose());

        // 石は第二波まで隠しておく（最初に落ちているのは木の枝だけ）
        yield return null;
        WeaponPickup stoneHidden = FindPickup(stone: true);
        if (stoneHidden != null)
        {
            // 置き物のまとまりは画面の外へ流れると消えるので、石は地面（grid）へ付け替えておく
            Transform piecesRoot = stoneHidden.transform.parent;
            if (piecesRoot != null && piecesRoot.parent != null) stoneHidden.transform.SetParent(piecesRoot.parent, true);
            stoneHidden.gameObject.SetActive(false);
        }

        // プロローグ（初めての時だけ）→ 暗転から明ける
        PrologueView prologue = PrologueView.StartIfNeeded();
        while (prologue != null && !prologue.Finished) yield return null;
        StoryUI.FadeFromBlack(1.6f);
        yield return new WaitForSecondsRealtime(1.0f);

        // 灯りが揺れながら近づいてくる（最初の敵）
        if (holdLesson && demoEnemy != null) yield return LanternApproach();
        else yield return new WaitForSecondsRealtime(1.4f);

        // 木の枝を拾う（石は第二波で）
        WeaponPickup stick = FindPickup(stone: false);
        if (stick != null)
        {
            stick.Pick();
            StoryUI.Notice(Text.GotStick);
        }

        if (holdLesson)
        {
            // ★ 2026-11-18 拾ってすぐ長押しの案内にしない。少し置いて「武器：自動で攻撃」を出し、武器が自分で叩くのを見せてから
            //   （この敵は押し出しでしか倒れない）
            yield return new WaitForSeconds(1.5f);
            StoryUI.Notice(Text.AutoAttack);
            yield return new WaitForSeconds(3.5f);
            yield return HoldLesson();
            BattleNotices.Take(HoldFlag);
            yield return new WaitForSecondsRealtime(0.8f);
            TutorialHold.Release(this);
        }

        // 第二波：少し先の床に石が現れ、流れてきて拾う
        StageScrollManager scroll = FindObjectOfType<StageScrollManager>();
        while (scroll != null && scroll.CurrentWaveIndex < 1 && !scroll.StageFinished) yield return null;
        WeaponPickup stone = stoneHidden;
        if (stone != null)
        {
            Transform pl = PlayerTransform();
            stone.gameObject.SetActive(true);
            if (pl != null) stone.transform.position = pl.position + new Vector3(0.4f, 2.6f, 0f);
            while (stone != null && !stone.Picked) yield return null;
            if (BattleNotices.Take(StoneFlag)) StoryUI.Notice(Text.GotStone);
        }
        // 最終波の弓の見回り兵は、射程の中まで寄ってくる（BringArchersClose）。倒すと弓を必ず落とす →「弓を奪取」
    }

    // 【止める 1】長押し → 離す。暗幕で自分の周りだけ明るくし、指を出す
    IEnumerator HoldLesson()
    {
        Transform player = PlayerTransform();
        TutorialGate.MeleeHoldLocked = false;   // ここから近接の長押しが使える
        Focus(true);
        RectTransform area = TutorialWorldRect.On(player, new Vector2(4.6f, 4.6f), new Vector3(0f, 0.7f, 0f));
        TutorialSpotlight spot = area != null ? TutorialSpotlight.On(area, Darkness) : null;
        TutorialPointer pointer = TutorialPointer.OnWorld(player, TutorialPointer.Mode.Hold);
        HintHandle holdHint = StoryUI.ShowHint(Text.Hold, player, new Vector2(0.5f, 0.35f));
        // 押している間、武器は回り続ける。離した時の範囲が敵に届く少し前でスローにし、届いたら「離す」。
        // 回り過ぎて外れたら「離す」を消す（スローのまま次に回ってくるのを待つ）。
        // 早く離して倒れなかった時は、薙ぎ払いの後の待ちが明けてから、もう一度「長押し」（時間を止め直す）
        while (demoEnemy != null && demoEnemy.GetCurrentHP() > 0f)
        {
            if (!IsHolding()) { yield return null; continue; }
            Focus(false);   // 押した：時間を戻して、武器が集まるのを見せる
            if (holdHint != null) { holdHint.Dismiss(); holdHint = null; }
            HintHandle releaseHint = null;
            while (IsHolding())
            {
                bool charged = AnyMeleeCharged();
                if (charged && !focused && SweepReaches(demoEnemy, SweepNearMargin)) Focus(true);   // 範囲が敵に届く直前：スロー
                bool inRange = charged && SweepReaches(demoEnemy, 0f);
                if (inRange && releaseHint == null)
                    releaseHint = StoryUI.ShowHint(Text.Release, player, new Vector2(0.5f, 0.35f));   // 入った：ここで離す
                else if (!inRange && releaseHint != null) { releaseHint.Dismiss(); releaseHint = null; }   // 回り過ぎた：次を待つ
                yield return null;
            }
            if (releaseHint != null) releaseHint.Dismiss();
            Focus(false);
            yield return new WaitForSeconds(0.6f);   // 押し出しが届くのを待つ
            if (demoEnemy != null && demoEnemy.GetCurrentHP() > 0f)
            {
                while (AnyMeleeRecovering() && demoEnemy != null && demoEnemy.GetCurrentHP() > 0f) yield return null;   // 待ちの間は溜まらない
                if (demoEnemy == null || demoEnemy.GetCurrentHP() <= 0f) break;
                holdHint = StoryUI.ShowHint(Text.Hold, player, new Vector2(0.5f, 0.35f));   // 範囲の外で離した。もう一度
                Focus(true);
            }
        }
        if (holdHint != null) holdHint.Dismiss();
        Focus(false);
        pointer.Off();
        if (spot != null) spot.Off();
        TutorialWorldRect.Off(area);
    }

    // 灯り（ランタンの光）が、画面の上から揺れながら近づく。最初の敵をその下に連れてくる
    IEnumerator LanternApproach()
    {
        Transform player = PlayerTransform();
        if (player == null) yield break;
        GameObject lantern = new GameObject("Lantern");
        SpriteRenderer glow = lantern.AddComponent<SpriteRenderer>();
        glow.sprite = StolenLoot.GlowSprite();
        RenderLayers.Set(glow, "Effect");
        Color warm = new Color(1f, 0.8f, 0.45f, 0.55f);
        glow.color = warm;

        Vector3 from = demoEnemy.transform.position;
        const float Seconds = 3.2f;
        float t = 0f;
        while (t < Seconds && demoEnemy != null)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / Seconds);
            Vector3 to = player.position + DemoEnemyOffset;
            demoEnemy.transform.position = Vector3.Lerp(from, to, k);
            PlaceLantern(lantern.transform, glow, warm, 1f);
            yield return null;
        }
        if (demoEnemy != null) demoEnemy.transform.position = player.position + DemoEnemyOffset;
        // 着いたら、灯りは消える
        float fade = 0f;
        while (fade < 1f && demoEnemy != null)
        {
            fade += Time.unscaledDeltaTime / 0.9f;
            PlaceLantern(lantern.transform, glow, warm, 1f - fade);
            yield return null;
        }
        Destroy(lantern);
    }

    void PlaceLantern(Transform lantern, SpriteRenderer glow, Color warm, float alpha)
    {
        if (demoEnemy == null) return;
        float time = Time.unscaledTime;
        Vector3 sway = new Vector3(Mathf.Sin(time * 2.6f) * 0.12f, Mathf.Sin(time * 5.2f) * 0.04f, 0f);
        lantern.position = demoEnemy.transform.position + new Vector3(0.35f, 0.25f, 0f) + sway;
        float flicker = 0.85f + 0.15f * Mathf.Sin(time * 11f);
        lantern.localScale = Vector3.one * (2.4f * flicker);
        glow.color = new Color(warm.r, warm.g, warm.b, warm.a * alpha * flicker);
    }

    // ① 弓の見回り兵は、こちらの射程（石）の中まで寄ってくる
    IEnumerator BringArchersClose()
    {
        const float Close = 3f;
        while (true)
        {
            foreach (EnemyController e in FindObjectsOfType<EnemyController>())
                if (e.name.StartsWith("見回り兵_弓") && e.keepDistanceRange > Close) e.keepDistanceRange = Close;
            yield return new WaitForSeconds(0.3f);
        }
    }

    // ★ ③のボス：案内の「溜め撃ち」が当たるまでは、とどめを刺せない（EnemyController.TakeDamage が見る）
    static EnemyController chargeTarget;
    public static bool NeedsChargeShot(EnemyController e) => chargeTarget != null && e == chargeTarget;

    // ━━━ ② 外れ：回復スキル（止める 2）→ 幻猪の突進（止める 3）・敵のスキル・奪う ━━━
    IEnumerator Stage2()
    {
        BattleEvents.EnemyDodged += OnEnemyDodged;
        // ★ 2026-11-16 案内が済むまで、スキル自動モードを待たせる（自動で先に使われると、案内が出ないまま終わっていた）
        TutorialGate.AutoSkillsHeld = !BattleNotices.Done(HealFlag) || !BattleNotices.Done(BoarFlag);
        if (!BattleNotices.Done(HealFlag)) yield return HealLesson();
        if (!BattleNotices.Done(BoarFlag)) yield return BoarLesson();
        TutorialGate.AutoSkillsHeld = false;
    }

    // 【止める 2】回復スキル。2026-11-16：②を HP 半分で始めて、開始すぐに教える
    //   （前は「HP が 6 割を切ったら」だったが、敵に近づかれる前に倒せてしまい、案内が出ないことがあった）
    //   済んだ後（2 回目から）は満タンで始まる。回復のカードが無い時は HP を減らさない
    IEnumerator HealLesson()
    {
        PlayerController player = FindObjectOfType<PlayerController>();
        // スキルのカードが並ぶのを少し待つ
        SkillButtonUI healButton = null;
        for (float t = 0f; t < 2f && healButton == null; t += Time.unscaledDeltaTime)
        {
            healButton = FindHealButton();
            yield return null;
        }
        if (player == null || PlayerController.Downed) yield break;
        if (healButton == null || healButton.skill == null) yield break;
        // 使えるようになるのを少し待つ（始まってすぐは準備中のことがある）
        for (float t = 0f; t < 2f && !healButton.skill.IsReady; t += Time.unscaledDeltaTime) yield return null;
        if (!healButton.skill.IsReady) yield break;

        if (player.HPRatio > 0.5f) player.SetHPRatioQuiet(0.5f);
        yield return new WaitForSeconds(0.5f);   // 減った HP のバーを見せる
        if (player == null || PlayerController.Downed || healButton == null || healButton.skill == null || !healButton.skill.IsReady) yield break;

        RectTransform card = (RectTransform)healButton.transform;

        // 画面を暗くして、スキルのカードだけ明るく。指がカードを押す
        Focus(true);
        TutorialGate.Guide(ui: healButton);   // 案内の間は、回復のカードと「どこかを押す」だけ
        TutorialSpotlight spot = TutorialSpotlight.On(card, Darkness);
        UIHighlight frame = UIHighlight.On(card);
        while (true)
        {
            TutorialPointer selectPointer = TutorialPointer.OnUI(card, TutorialPointer.Mode.Tap, withArrow: true);
            HintHandle select = StoryUI.ShowHintOnUI(Text.Select, card, avoidPointer: true);
            while (!SkillSelectionController.IsSelected(healButton)) yield return null;
            select.Dismiss();
            selectPointer.Off();
            if (spot != null) { spot.Off(); spot = null; }

            // 選んだら、指が画面の真ん中を押す
            TutorialPointer usePointer = TutorialPointer.AtViewport(new Vector2(0.5f, 0.55f), TutorialPointer.Mode.Tap);
            HintHandle use = StoryUI.ShowHint(Text.Use, null, new Vector2(0.5f, 0.62f));
            while (SkillSelectionController.IsSelected(healButton)) yield return null;
            use.Dismiss();
            usePointer.Off();

            // 使えた（クールタイムに入った）なら終わり。取り消した時は、もう一度
            if (healButton.skill != null && !healButton.skill.IsReady) break;
            spot = TutorialSpotlight.On(card, Darkness);
            yield return new WaitForSecondsRealtime(0.3f);
        }
        Focus(false);
        TutorialGate.EndGuide();
        if (frame != null) frame.Off();
        BattleNotices.Take(HealFlag);
        StoryUI.Log(Text.Repaired);
    }

    // 【止める 3】幻猪の突進：カードを押す → 敵を押す（指を置いた所へ突っ込む）。2026-11-15
    //   ①の猪から奪って、ホームで装備している時だけ。装備していなければ何もしない（次に装備して来た時に教える）
    IEnumerator BoarLesson()
    {
        // スキルのカードが並ぶのを少し待つ
        SkillButtonUI button = null;
        for (float t = 0f; t < 2f && button == null; t += Time.unscaledDeltaTime)
        {
            button = FindBoarButton();
            yield return null;
        }
        if (button == null) yield break;

        // 敵が画面の中（狙いやすい所）に入り、スキルが使える時まで待つ
        //   ★ 2026-11-16 使えない時（自分で先に使った・準備中）は、やめずに次に使える時まで待つ（前は 1 回外すと、そのステージでは二度と出なかった）
        StageScrollManager scroll = FindObjectOfType<StageScrollManager>();
        PlayerController player = FindObjectOfType<PlayerController>();
        while (true)
        {
            if (scroll != null && scroll.StageFinished) yield break;
            if (player == null || PlayerController.Downed || button == null || button.skill == null) yield break;
            bool busy = SkillSelectionController.Instance == null || SkillSelectionController.Instance.IsHandling;
            if (!busy && button.skill.IsReady && NearestEnemyOnScreen() != null)
            {
                yield return new WaitForSeconds(0.4f);
                if (button == null || button.skill == null || PlayerController.Downed) yield break;
                busy = SkillSelectionController.Instance == null || SkillSelectionController.Instance.IsHandling;
                if (!busy && button.skill.IsReady && NearestEnemyOnScreen() != null) break;
            }
            yield return null;
        }
        // MP が足りないと撃てないので、足りない分だけ足しておく
        if (player.CurrentMP < button.skill.mpCost) player.RecoverMPInstant(button.skill.mpCost - player.CurrentMP + 1f);
        RectTransform card = (RectTransform)button.transform;

        Focus(true);
        TutorialGate.Guide(ui: button);   // 案内の間は、このカードと画面のタップだけ
        TutorialSpotlight spot = TutorialSpotlight.On(card, Darkness);
        UIHighlight frame = UIHighlight.On(card);
        while (button != null && button.skill != null)
        {
            TutorialPointer selectPointer = TutorialPointer.OnUI(card, TutorialPointer.Mode.Tap, withArrow: true);
            HintHandle select = StoryUI.ShowHintOnUI(Text.Select, card, avoidPointer: true);
            while (button != null && !SkillSelectionController.IsSelected(button)) yield return null;
            select.Dismiss();
            selectPointer.Off();
            if (spot != null) { spot.Off(); spot = null; }
            if (button == null) break;

            // 選んだら、指が敵を押す（敵が倒れたら、次に近い敵へ。居なければ画面の上の方）
            TutorialPointer aimPointer = null;
            HintHandle aim = null;
            EnemyController shown = null;
            bool first = true;
            while (button != null && SkillSelectionController.IsSelected(button))
            {
                EnemyController now = shown != null && shown.GetCurrentHP() > 0f ? shown : NearestEnemyOnScreen();
                if (first || now != shown)
                {
                    first = false;
                    shown = now;
                    if (aimPointer != null) aimPointer.Off();
                    if (aim != null) aim.Dismiss();
                    aimPointer = shown != null
                        ? TutorialPointer.OnWorld(shown.transform, TutorialPointer.Mode.Tap)
                        : TutorialPointer.AtViewport(new Vector2(0.5f, 0.7f), TutorialPointer.Mode.Tap);
                    aim = StoryUI.ShowHint(Text.Aim, shown != null ? shown.transform : null, new Vector2(0.5f, 0.78f));
                }
                yield return null;
            }
            if (aim != null) aim.Dismiss();
            if (aimPointer != null) aimPointer.Off();

            // 使えた（クールタイムに入った）なら終わり。取り消した時は、もう一度
            if (button == null || button.skill == null || !button.skill.IsReady) break;
            spot = TutorialSpotlight.On(card, Darkness);
            yield return new WaitForSecondsRealtime(0.3f);
        }
        if (spot != null) spot.Off();
        Focus(false);
        TutorialGate.EndGuide();
        if (frame != null) frame.Off();
        BattleNotices.Take(BoarFlag);
    }

    SkillButtonUI FindBoarButton()
    {
        foreach (SkillButtonUI b in FindObjectsOfType<SkillButtonUI>())
            if (b.skill is BoarChargeSkill) return b;
        return null;
    }

    // 画面の中（カードの並びより上・上の端より下）に居る、いちばん近い敵
    static EnemyController NearestEnemyOnScreen()
    {
        Camera cam = Camera.main;
        Transform pl = PlayerTransform();
        if (cam == null || pl == null) return null;
        EnemyController best = null;
        float bestD = float.MaxValue;
        foreach (EnemyController e in FindObjectsOfType<EnemyController>())
        {
            if (e == null || e.GetCurrentHP() <= 0f) continue;
            Vector3 v = cam.WorldToViewportPoint(e.transform.position);
            if (v.x < 0.08f || v.x > 0.92f || v.y < 0.32f || v.y > 0.86f) continue;
            float d = (e.transform.position - pl.position).sqrMagnitude;
            if (d < bestD) { bestD = d; best = e; }
        }
        return best;
    }

    // 野うさぎが初めて攻撃をかわした：頭の上に「回避」
    void OnEnemyDodged(EnemyController enemy)
    {
        if (enemy == null || stageIndex != 1) return;
        if (!BattleNotices.Take(DodgeFlag)) return;
        StoryUI.NoticeAt(enemy.transform, Text.Dodge);
    }

    // 奪った：「弓を奪取」「脱兎を奪取」（0 章の武器は短い呼び名で）
    void OnStolen(StealResult steal)
    {
        if (steal == null) return;
        string name = ShortName(steal);
        if (!string.IsNullOrEmpty(name)) StoryUI.Notice(name + Text.Stolen);
        // ★ 2026-12-07 奪った武器は、届いたその場で輪に加わる（ホームで付け替えなくてよい。槍は木の枝、盾は石と入れ替わる）
        if (steal.weapon != null && WeaponSlotManager.Instance != null &&
            WeaponSlotManager.Instance.JoinOrbit(steal.weapon, HomeTutorial.OffFor(steal.weapon)))
        {
            Sound.Play(Sound.Pickup, 0.8f, AudioManager.Instance != null ? AudioManager.Instance.skillSE : null);
            StartCoroutine(JoinFlash());
        }
    }

    // 輪に加わった時：結晶の周りに光の輪が広がる
    IEnumerator JoinFlash()
    {
        Transform player = PlayerTransform();
        if (player == null) yield break;
        SpriteRenderer ring = StolenLoot.CreateIconRenderer(StolenLoot.GlowSprite(), player.position, 1f);
        if (ring == null) yield break;
        ring.color = StolenLoot.StealPurple;
        RenderLayers.Set(ring, "Effect");
        ring.sortingOrder = 40;
        float k = ring.transform.localScale.x;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f)
        {
            if (ring == null || player == null) yield break;
            ring.transform.position = player.position;
            float s = k * Mathf.Lerp(1f, 5f, 1f - (1f - t) * (1f - t));
            ring.transform.localScale = new Vector3(s, s, 1f);
            Color c = StolenLoot.StealPurple; c.a = 0.8f * (1f - t);
            ring.color = c;
            yield return null;
        }
        if (ring != null) Destroy(ring.gameObject);
    }

    static string ShortName(StealResult steal)
    {
        if (steal.weapon != null)
        {
            string n = steal.weapon.weaponName ?? "";
            if (steal.weapon.weaponType == WeaponType.Defense) return "盾";
            if (n.Contains("弓")) return "弓";
            if (n.Contains("槍")) return "槍";
            return n;
        }
        return steal.ItemName;
    }

    // ━━━ ③ 岸辺：ボスの見回り兵（止める 3）━━━
    //   盾の「防御」と脱兎の「自動発動」の知らせは BattleNotices が出す（押させない）
    IEnumerator Stage3()
    {
        // 最後の波の弓の見回り兵を、ボスにする（大きく・硬く・登場の演出・上のHPの枠）
        StageScrollManager scroll = FindObjectOfType<StageScrollManager>();
        if (scroll == null) yield break;
        while (scroll.CurrentWaveIndex < 2 && !scroll.StageFinished) yield return null;
        EnemyController boss = null;
        while (boss == null && !scroll.StageFinished)
        {
            foreach (EnemyController e in FindObjectsOfType<EnemyController>())
                if (e.name.StartsWith("見回り兵_弓") && e.GetCurrentHP() > 0f) { boss = e; break; }
            yield return null;
        }
        if (boss == null) yield break;
        boss.MakeBoss(5f, 1.35f);

        // 案内がまだなら：こちらの射程の外に立って撃ってくる（案内が終わるまで倒れない）
        bool lesson = !BattleNotices.Done(BossFlag);
        EnemyWeapon bow = boss.GetComponentInChildren<EnemyWeapon>();
        float keepBefore = boss.keepDistanceRange;
        float rangeBefore = bow != null ? bow.attackRange : 0f;
        if (lesson)
        {
            float far = OutOfReachDistance();
            boss.keepDistanceRange = far;
            if (bow != null) bow.attackRange = far + 1f;
            boss.tutorialInvincible = true;
        }
        StageCinematics.BossEntrance(boss, force: true);
        BossHealthHUD.Focus(boss);
        StartCoroutine(WatchBossDown(boss));
        if (!lesson) yield break;

        // 登場の演出の後、最初の一発を撃ってくるまで待つ（撃たなくても、少ししたら始める）
        yield return null;
        while (StageCinematics.BossBusy) yield return null;
        bool fired = false;
        System.Action<EnemyController> onFired = e => { if (e == boss) fired = true; };
        BattleEvents.EnemyFired += onFired;
        float wait = 0f;
        while (!fired && wait < 6f && boss != null) { wait += Time.deltaTime; yield return null; }
        BattleEvents.EnemyFired -= onFired;
        yield return new WaitForSeconds(0.5f);
        if (boss == null || PlayerController.Downed) yield break;

        // 【止める 3】暗幕、敵だけ明るい。「敵をタップ」→ 詳細が開く →「外をタップ」
        Focus(true);
        EnemyTapDetail.Locked = false;   // ここで初めて、敵をタップして詳細を見られる
        RectTransform area = TutorialWorldRect.On(boss.transform, new Vector2(2.6f, 2.6f), new Vector3(0f, 0.2f, 0f));
        TutorialSpotlight spot = area != null ? TutorialSpotlight.On(area, Darkness) : null;
        TutorialHighlight highlight = TutorialHighlight.On(boss.transform);
        TutorialPointer tapPointer = TutorialPointer.OnWorld(boss.transform, TutorialPointer.Mode.Tap, withArrow: true);
        HintHandle tapHint = StoryUI.ShowHint(Text.TapEnemy, boss.transform, new Vector2(0.5f, 0.5f));
        TutorialGate.Guide(enemy: boss);   // 案内の間は、このボスをタップするほかの操作をできなくする
        while (!EnemyTapDetail.IsOpen && boss != null) yield return null;
        tapPointer.Off();
        tapHint.Dismiss();
        if (highlight != null) highlight.Off();
        if (spot != null) spot.Off();
        TutorialWorldRect.Off(area);
        if (EnemyTapDetail.IsOpen)
        {
            yield return new WaitForSecondsRealtime(1.2f);   // 詳細を読む間
            TutorialGate.Guide();   // 外をタップして閉じるだけ
            HintHandle closeHint = StoryUI.ShowHint(Text.TapOutside, null, new Vector2(0.5f, 0.25f));
            while (EnemyTapDetail.IsOpen) yield return null;
            closeHint.Dismiss();
        }
        TutorialGate.EndGuide();
        Focus(false);
        if (boss == null) { EndBossLesson(null, bow, keepBefore, rangeBefore); yield break; }

        // 溜め撃ち：「長押し」→ 光ったら「離す」。当たるまで、ボスは倒れない。遠距離武器が無ければ飛ばす
        TutorialGate.RangedHoldLocked = false;
        boss.tutorialInvincible = false;
        if (HasRangedHold())
        {
            TutorialGate.RangedNormalLocked = true;   // ★ 2026-11-18 案内の間、遠距離武器は溜め撃ちだけ（普通の弾を撃たない）
            chargeTarget = boss;
            Transform player = PlayerTransform();
            TutorialPointer chargePointer = TutorialPointer.OnWorld(player, TutorialPointer.Mode.Hold);
            HintHandle chargeHint = StoryUI.ShowHint(Text.Charge, player, new Vector2(0.5f, 0.35f));
            Focus(true);
            while (boss != null && boss.GetCurrentHP() > 0f && !boss.chargeShotLanded && HasRangedHold())
            {
                if (!IsHolding()) { yield return null; continue; }
                Focus(false);   // 押した：時間を戻して溜まるのを見せる
                if (chargeHint != null) { chargeHint.Dismiss(); chargeHint = null; }
                HintHandle releaseHint = null;
                while (IsHolding() && boss != null && boss.GetCurrentHP() > 0f)
                {
                    if (releaseHint == null && AnyShotReady())
                    {
                        Focus(true);   // 光った：ここで離す
                        releaseHint = StoryUI.ShowHint(Text.Release, player, new Vector2(0.5f, 0.35f));
                    }
                    yield return null;
                }
                if (releaseHint != null) releaseHint.Dismiss();
                Focus(false);
                yield return new WaitForSeconds(0.8f);   // 弾が届くのを待つ
                if (boss == null || boss.GetCurrentHP() <= 0f || boss.chargeShotLanded) break;
                // 外れた・早く離した：オーバーヒートが冷めてから、もう一度
                while (AnyWeaponOverheated() && boss != null && boss.GetCurrentHP() > 0f) yield return null;
                if (boss == null || boss.GetCurrentHP() <= 0f) break;
                chargeHint = StoryUI.ShowHint(Text.Charge, player, new Vector2(0.5f, 0.35f));
                Focus(true);
            }
            if (chargeHint != null) chargeHint.Dismiss();
            Focus(false);
            chargePointer.Off();
            TutorialGate.RangedNormalLocked = false;
            if (boss != null && boss.chargeShotLanded) StoryUI.Notice(Text.Overheat);
        }
        EndBossLesson(boss, bow, keepBefore, rangeBefore);
    }

    // 案内が終わった：ボスは普通の間合いに戻る（遠いままだと、溜め撃ちでしか届かず長引く）
    void EndBossLesson(EnemyController boss, EnemyWeapon bow, float keepBefore, float rangeBefore)
    {
        chargeTarget = null;
        TutorialGate.RangedHoldLocked = false;
        TutorialGate.RangedNormalLocked = false;
        EnemyTapDetail.Locked = false;
        BattleNotices.Take(BossFlag);
        if (boss == null) return;
        boss.tutorialInvincible = false;
        boss.keepDistanceRange = keepBefore;
        if (bow != null) bow.attackRange = rangeBefore;
    }

    // ボスを倒した：「脅威を排除」
    IEnumerator WatchBossDown(EnemyController boss)
    {
        while (boss != null && boss.GetCurrentHP() > 0f) yield return null;
        if (PlayerController.Downed) yield break;
        StoryUI.Notice(Text.Cleared);
    }

    // こちらの一番長い射程の少し外（画面の上の端より内側）
    static float OutOfReachDistance()
    {
        float reach = 0f;
        foreach (WeaponBase w in PlayerWeapons())
            if (w.weaponType != WeaponType.Defense) reach = Mathf.Max(reach, w.attackRange);
        float far = Mathf.Max(reach + 0.8f, 5f);
        Camera cam = Camera.main;
        Transform player = PlayerTransform();
        if (cam != null && player != null)
        {
            float top = cam.transform.position.y + cam.orthographicSize - player.position.y - 1.1f;   // 画面の中に見えている距離
            far = Mathf.Min(far, Mathf.Max(top, 3f));
        }
        return far;
    }

    static bool HasRangedHold()
    {
        foreach (WeaponBase w in PlayerWeapons())
            if (!w.IsMeleeOrbit && w.HasPlayerHold && w.weaponType != WeaponType.Defense) return true;
        return false;
    }

    // ━━━ 共通 ━━━

    // 止める場面：地面と敵の出現を止め、時間をほぼ止める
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
            if (!(stageIndex == 0 && holdLesson && !BattleNotices.Done(HoldFlag))) TutorialHold.Release(this);   // ①の長押しの案内が終わるまでは、地面は止めたまま
            SlowMotion.Release(this);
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
            if (b.skill.skillName.Contains("ヒール") || b.skill.skillName.Contains("回復")) return b;
        }
        return null;
    }

    // 落ちている武器（石か、それ以外か）
    static WeaponPickup FindPickup(bool stone)
    {
        foreach (WeaponPickup p in FindObjectsOfType<WeaponPickup>())
        {
            bool isStone = p.Weapon != null && p.Weapon.rangedMotion == RangedMotion.Throw;
            if (isStone == stone) return p;
        }
        return null;
    }

    static IEnumerable<WeaponBase> PlayerWeapons()
    {
        Transform p = PlayerTransform();
        if (p == null) yield break;
        foreach (WeaponBase w in p.GetComponentsInChildren<WeaponBase>()) yield return w;
    }

    static bool AnyWeaponOverheated()
    {
        foreach (WeaponBase w in PlayerWeapons()) if (w.IsOverheated) return true;
        return false;
    }

    // ★ 2026-11-05 離す時を教えるために：近接が溜まった（離せば薙ぎ払える）／薙ぎ払いの後の待ち／遠距離が光った
    static bool AnyMeleeCharged()
    {
        foreach (WeaponBase w in PlayerWeapons()) if (w.IsMeleeOrbit && w.HasPlayerHold && w.ReleaseCharged) return true;
        return false;
    }

    // ★ 2026-11-05 溜まった近接武器の「離した時の範囲」（薙ぎ払いの通り道）が、この敵に届くか。
    //   margin：この分だけ手前でも「届く」と見なす（スローを始める余裕）。ReleaseRangePreview の印と同じ計算（体の分 0.3 を足す）
    const float SweepNearMargin = 0.7f;
    static readonly List<Vector3> sweepPath = new List<Vector3>();
    static bool SweepReaches(EnemyController e, float margin)
    {
        if (e == null) return false;
        Vector3 ep = e.transform.position;
        foreach (WeaponBase w in PlayerWeapons())
        {
            if (!w.IsMeleeOrbit || !w.HasPlayerHold || !w.ReleaseCharged) continue;
            w.PredictReleaseSweep(sweepPath);
            float reach = w.SweepHitRadius + 0.3f + margin;
            for (int i = 0; i < sweepPath.Count; i += 2)
                if (Vector2.Distance(sweepPath[i], ep) <= reach) return true;
        }
        return false;
    }

    static bool AnyMeleeRecovering()
    {
        foreach (WeaponBase w in PlayerWeapons()) if (w.IsMeleeOrbit && w.HasPlayerHold && w.IsMeleeRecovering) return true;
        return false;
    }

    static bool AnyShotReady()
    {
        foreach (WeaponBase w in PlayerWeapons()) if (!w.IsMeleeOrbit && w.HasPlayerHold && w.IsReleaseShotReady) return true;
        return false;
    }

    static bool IsHolding() => HoldInputManager.Instance != null && HoldInputManager.Instance.IsHolding;

    static Transform PlayerTransform()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        return p != null ? p.transform : null;
    }

}
