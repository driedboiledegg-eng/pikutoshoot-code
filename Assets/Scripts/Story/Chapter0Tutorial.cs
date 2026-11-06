using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 0章のチュートリアル（戦闘中の進行役）。2026-10-23 作り直し（docs/CHAPTER0_PLAN.md）
//
// 0章で教えること：近接武器・遠距離武器・防御武器・長押し（押し出し／溜め撃ち）・スキル（選んで使う／自動）・敵から奪う
//   ① 封印跡：木の枝を拾う → 武器は自動で攻撃する（目の前の名もなき民は、この間は倒れない）
//              → 長押しで近接武器を引き寄せ、離して押し出す（名もなき民が吹き飛んで倒れる）
//              → 第二波：石を拾う → 遠距離武器は離れた敵を撃つ
//              → 最終波：弓の見回り兵が撃ってくる → 敵をタップして持ち物を確かめる
//              → 射程で負けている → 長押しで溜め、光ったら離して撃つ（強い。撃った後はオーバーヒート）
//   ② 外れ  ：HPが減ったら回復スキル（暗くしてカードだけ明るく、指で「押して選ぶ」→「どこかを押して使う」）
//              野うさぎがスキルで攻撃をかわす → 敵もスキルを使う／倒してスキルを奪う
//   ③ 岸辺  ：自動スキルの印（押すと詳しく読める）→ 盾が攻撃を打ち消す（防御武器）→ ボスの見回り兵
// 説明は魔王の本能の声として、紫の魔力の枠（UI/Tutorial）で出す。励ます口調は使わない。
// 大事な場面では、地面と敵の出現を止め（TutorialHold）、時間をほぼ止める（SlowMotion）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class Chapter0Tutorial : MonoBehaviour
{
    // ─── 文言 ───
    static class Text
    {
        // 操作ヒント（短い指示）
        public const string Hold = "長押し";
        public const string Release = "離す";
        public const string Tap = "タップ";
        public const string TapEmpty = "何もない所をタップ";
        public const string Select = "押して選ぶ";
        public const string Use = "どこかを押して使う";

        // 説明（タイトル・本文）
        public const string AutoTitle = "武器は自動で戦う";
        public const string AutoBody = "武器は、射程に入った敵を\n自分で狙って攻撃する。";
        public const string PushGuide = "長押しすると、近接武器が手元に集まる。\n離すと、光った範囲の敵を薙ぎ払い、押し出す";
        public const string RangedTitle = "遠距離武器";
        public const string RangedBody = "石は遠距離武器。離れた敵を撃つ。\n近づかれる前に倒せる。";
        public const string CheckGuide = "敵をタップすると、持ち物が分かる";
        public const string ChargeTitle = "溜め撃ち";
        public const string ChargeBody = "長押しで溜めると、遠距離武器が光る。\n光った時に離すと、射程の外まで強く撃つ。\n撃った後は熱を持ち、しばらく撃てない\n（オーバーヒート）。";
        public const string ChargeGuide = "長押しで溜め、光ったら離す";
        public const string HealGuide = "HPが減っている。回復のスキルを使う";
        public const string DodgeTitle = "敵もスキルを使う";
        public const string DodgeBody = "野うさぎは「脱兎」で攻撃をかわした。\n敵も、それぞれの技（スキル）を持つ。";
        public const string StealTitle = "スキルを奪った";
        public const string StealBody = "倒した敵から、スキルを奪えることがある。\n奪ったスキルは、戦いの後に装備できる。";
        public const string AutoSkillGuide = "自動で使われるスキル。\n印を押すと、詳しく読める";
        public const string CloseDetail = "もう一度押すか、ほかの所を押して閉じる";
        public const string DefenseTitle = "防御武器";
        public const string DefenseBody = "盾などの防御武器は、相手が放った攻撃へ向かい、\n打ち消す。近づいて振る攻撃も、\n受け止められる時がある。敵も同じように防ぐ。";

        // 知覚ログ
        public const string OutOfRange = "射程外";
        public const string Overheat = "オーバーヒート";
        public const string Repaired = "損傷を修復";
        public const string PlayerBlocked = "攻撃を相殺";
    }

    const float FocusTimeScale = 0.15f;   // 大事な場面の時間の速さ（ほぼ止まる）

    int stageIndex;
    bool focused;
    readonly List<object> briefSlowOwners = new List<object>();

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
            EnemyTapDetail.Locked = true;   // 持ち物を確かめる場面までは、敵をタップしても詳細を出さない
            TutorialHold.Hold(tutorial);
            tutorial.PrepareDemoEnemy();
        }
    }

    // ① 最初の敵：プレイヤーの少し前（木の枝の届く所）に立たせ、動かず、倒れないようにする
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
        demoEnemy.transform.position = player.position + DemoEnemyOffset;
        demoEnemy.PauseMovement(9999f);
        demoEnemy.onlyPushDamage = true;   // ★ 武器の自動攻撃は効かない。長押しを離した押し出しでだけ倒れる
    }

    void Start()
    {
        StoryUI.Ensure();
        TutorialGate.ResetAll();
        switch (stageIndex)
        {
            case 0: StartCoroutine(Stage1()); break;
            case 1: StartCoroutine(Stage2()); break;
            case 2: StartCoroutine(Stage3()); break;
        }
    }

    void OnDestroy()
    {
        ArchersGuarded = false;
        ArchersNeedChargeShot = false;
        TutorialGate.ResetAll();
        EnemyTapDetail.Locked = false;
        Focus(false);
        foreach (object owner in briefSlowOwners) { SlowMotion.Release(owner); TutorialHold.Release(owner); }   // 途中でシーンが変わっても戻す
        TutorialHold.Release(this);
        BattleEvents.PlayerBlocked -= OnPlayerBlocked;
        BattleEvents.EnemyDodged -= OnEnemyDodged;
        BattleEvents.Stolen -= OnStolen;
    }

    // ━━━ ① 封印跡：自動攻撃・押し出し・遠距離・持ち物・溜め撃ち ━━━
    IEnumerator Stage1()
    {
        ArchersGuarded = true;
        ArchersNeedChargeShot = true;
        // ★ 2026-10-28：長押しは説明してから。近接（押し出し）と遠距離（溜め撃ち）は別々に解放する
        TutorialGate.MeleeHoldLocked = true;
        TutorialGate.RangedHoldLocked = true;
        TutorialHold.Hold(this);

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
        yield return new WaitForSecondsRealtime(2.4f);

        // 木の枝を拾う（石は第二波で）
        WeaponPickup stick = FindPickup(stone: false);
        if (stick != null) stick.Pick();
        yield return new WaitForSecondsRealtime(1.6f);

        // 武器は自動で攻撃する：目の前の敵を、少しの間たたかせてから説明（この敵は倒れない）
        yield return new WaitForSeconds(1.8f);
        yield return Card(Text.AutoTitle, Text.AutoBody, IconOf(stick));

        // 長押しで引き寄せ、離して押し出す → 目の前の敵が吹き飛んで倒れる（この敵は押し出しでしか倒れない）
        GameObject pushGuide = StoryUI.ShowGuide(Text.PushGuide);
        TutorialGate.MeleeHoldLocked = false;   // 説明が出た：ここから近接の長押しが使える
        TutorialPointer pointer = TutorialPointer.OnWorld(PlayerTransform(), TutorialPointer.Mode.Hold);
        HintHandle holdHint = StoryUI.ShowHint(Text.Hold, PlayerTransform(), new Vector2(0.5f, 0.35f));
        // ★ 2026-11-05 離す時を「範囲」で教える：押している間、武器は回り続けるので、離した時の範囲（台形）が敵に
        //   かかる瞬間がある。溜まって、範囲が敵に届く少し前（SweepNearMargin）でスローにし、敵が範囲に入ったら「離す」。
        //   回り過ぎて範囲から外れたら「離す」を消す（スローのまま次に回ってくるのを待つ）。離したらスローを解く。
        //   離すのが早すぎた（倒れなかった）時は、薙ぎ払いの後の待ちが明けてから、もう一度「長押し」
        while (demoEnemy != null && demoEnemy.GetCurrentHP() > 0f)
        {
            if (!IsHolding()) { yield return null; continue; }
            if (holdHint != null) { holdHint.Dismiss(); holdHint = null; }
            HintHandle releaseHint = null;
            while (IsHolding())
            {
                bool charged = AnyMeleeCharged();
                if (charged && !focused && SweepReaches(demoEnemy, SweepNearMargin)) Focus(true);   // 範囲が敵に届く直前：スロー
                bool inRange = charged && SweepReaches(demoEnemy, 0f);
                if (inRange && releaseHint == null)
                    releaseHint = StoryUI.ShowHint(Text.Release, PlayerTransform(), new Vector2(0.5f, 0.35f));   // 入った：ここで離す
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
                holdHint = StoryUI.ShowHint(Text.Hold, PlayerTransform(), new Vector2(0.5f, 0.35f));   // 範囲の外で離した。もう一度
            }
        }
        if (holdHint != null) holdHint.Dismiss();
        Focus(false);
        pointer.Off();
        StoryUI.HideGuide(pushGuide);
        yield return new WaitForSecondsRealtime(0.8f);

        // 第二波：石を拾う → 遠距離武器
        TutorialHold.Release(this);
        StageScrollManager scroll = FindObjectOfType<StageScrollManager>();
        while (scroll != null && scroll.CurrentWaveIndex < 1 && !scroll.StageFinished) yield return null;
        // 第二波：少し先の床に石が現れ、流れてきて拾う → 遠距離武器の説明
        WeaponPickup stone = stoneHidden;
        Sprite stoneIcon = IconOf(stone);
        if (stone != null)
        {
            Transform pl = PlayerTransform();
            stone.gameObject.SetActive(true);
            if (pl != null) stone.transform.position = pl.position + new Vector3(0.4f, 2.6f, 0f);
            while (stone != null && !stone.Picked) yield return null;
            yield return new WaitForSecondsRealtime(1.2f);
        }
        yield return Card(Text.RangedTitle, Text.RangedBody, stoneIcon);

        // 最終波：弓の見回り兵が撃ってきたら、タップで持ち物を確かめる
        EnemyController archer = null;
        System.Action<EnemyController> onFired = e =>
        {
            if (archer == null && e != null && e.name.StartsWith("見回り兵")) archer = e;
        };
        BattleEvents.EnemyFired += onFired;
        while (archer == null) yield return null;
        BattleEvents.EnemyFired -= onFired;

        Focus(true);
        EnemyTapDetail.Locked = false;   // ここで初めて、敵をタップして詳細を見られる
        TutorialHighlight highlight = TutorialHighlight.On(archer.transform);
        GameObject guide = StoryUI.ShowGuide(Text.CheckGuide, 0.56f);   // ★ 2026-10-28：上の方の弓兵に重ならないよう、少し下に
        TutorialPointer tapPointer = TutorialPointer.OnWorld(archer.transform, TutorialPointer.Mode.Tap, withArrow: true);
        TutorialGate.Guide(enemy: archer);   // 案内の間は、この弓兵をタップするほかの操作をできなくする
        while (!EnemyTapDetail.IsOpen && archer != null) yield return null;
        tapPointer.Off();
        StoryUI.HideGuide(guide);
        if (highlight != null) highlight.Off();
        if (EnemyTapDetail.IsOpen)
        {
            yield return new WaitForSecondsRealtime(1.2f);   // 詳細を読む間
            TutorialGate.Guide();   // 何もない所をタップして閉じるだけ
            HintHandle closeHint = StoryUI.ShowHint(Text.TapEmpty, null, new Vector2(0.5f, 0.25f));
            while (EnemyTapDetail.IsOpen) yield return null;
            closeHint.Dismiss();
        }
        TutorialGate.EndGuide();
        ArchersGuarded = false;   // 詳細を閉じた：ここからは普通に倒せる
        Focus(false);

        // 射程で負けている：少し撃たれるのを見せてから、溜め撃ち
        yield return new WaitForSeconds(1.5f);
        if (archer == null) { TutorialGate.RangedHoldLocked = false; yield break; }   // もう倒した
        StoryUI.Log(Text.OutOfRange);
        yield return Card(Text.ChargeTitle, Text.ChargeBody, stoneIcon);
        TutorialGate.RangedHoldLocked = false;   // 説明した：ここから溜め撃ちが使える
        GameObject chargeGuide = StoryUI.ShowGuide(Text.ChargeGuide);
        TutorialPointer chargePointer = TutorialPointer.OnWorld(PlayerTransform(), TutorialPointer.Mode.Hold);
        // ★ 2026-10-28：弓兵は溜め撃ちでしか倒れないので、倒すまで案内を出しておく（撃った後のオーバーヒートは知覚ログで）
        // ★ 2026-11-05 近接と同じく、押す所と「光った」所でスローにして、離す時を教える
        bool overheatLogged = false;
        HintHandle chargeHint = StoryUI.ShowHint(Text.Hold, PlayerTransform(), new Vector2(0.5f, 0.35f));
        Focus(true);
        while (archer != null && archer.GetCurrentHP() > 0f)
        {
            if (!overheatLogged && AnyWeaponOverheated()) { StoryUI.Log(Text.Overheat); overheatLogged = true; }
            if (!IsHolding()) { yield return null; continue; }
            Focus(false);   // 押した：時間を戻して溜まるのを見せる
            if (chargeHint != null) { chargeHint.Dismiss(); chargeHint = null; }
            HintHandle releaseHint = null;
            while (IsHolding() && archer != null && archer.GetCurrentHP() > 0f)
            {
                if (releaseHint == null && AnyShotReady())
                {
                    Focus(true);   // 光った：ここで離す
                    releaseHint = StoryUI.ShowHint(Text.Release, PlayerTransform(), new Vector2(0.5f, 0.35f));
                }
                yield return null;
            }
            if (releaseHint != null) releaseHint.Dismiss();
            Focus(false);
            yield return new WaitForSeconds(0.8f);   // 弾が届くのを待つ
            if (archer == null || archer.GetCurrentHP() <= 0f) break;
            // 撃った後のオーバーヒートが冷めてから、もう一度
            while (AnyWeaponOverheated() && archer != null && archer.GetCurrentHP() > 0f)
            {
                if (!overheatLogged) { StoryUI.Log(Text.Overheat); overheatLogged = true; }
                yield return null;
            }
            if (archer == null || archer.GetCurrentHP() <= 0f) break;
            chargeHint = StoryUI.ShowHint(Text.Hold, PlayerTransform(), new Vector2(0.5f, 0.35f));
            Focus(true);
        }
        if (chargeHint != null) chargeHint.Dismiss();
        Focus(false);
        chargePointer.Off();
        StoryUI.HideGuide(chargeGuide);
        // 弓の見回り兵は必ず弓を落とす（0章の決まり：持っていない物だけ必ず）
    }

    // ★ 2026-10-28：①の弓の見回り兵は、出てきた瞬間から、詳細を開いて閉じるまで無敵（先に倒すと説明が飛ぶ）
    //   敵がダメージを受ける時に見る（EnemyController.TakeDamage）。①が始まった時から立てておく
    public static bool ArchersGuarded;
    public static bool IsGuardedArcher(EnemyController e) => ArchersGuarded && e != null && e.name.StartsWith("見回り兵");

    // ★ 2026-10-28：①の弓の見回り兵は、石の溜め撃ちでしかとどめを刺せない（溜め撃ちを必ず試してもらう）
    public static bool ArchersNeedChargeShot;
    public static bool NeedsChargeShot(EnemyController e) => ArchersNeedChargeShot && e != null && e.name.StartsWith("見回り兵_弓");

    // ━━━ ② 外れ：回復スキル・敵のスキル・奪う ━━━
    bool dodgeShown, stealShown;

    IEnumerator Stage2()
    {
        BattleEvents.EnemyDodged += OnEnemyDodged;
        BattleEvents.Stolen += OnStolen;
        StartCoroutine(WatchOutOfRange());

        // HPが減ったら（減らなくても、しばらく戦ったら）回復スキルを教える
        float start = Time.time;
        PlayerController player = FindObjectOfType<PlayerController>();
        while (player != null && player.HPRatio > 0.6f && Time.time - start < 30f) yield return null;
        // ★ 2026-10-28：HPが満タンのままだと回復を試せないので、必ず20減らす
        if (player != null && player.HPRatio >= 0.999f) player.ForceDamage(20f);

        SkillButtonUI healButton = FindHealButton();
        if (healButton == null) yield break;
        RectTransform card = (RectTransform)healButton.transform;

        // ★ 2026-10-25：うさぎの説明のカードと同時に進まないよう、カードが閉じるのを待ってから始め、案内の間はカードを待たせる
        while (cardOpen) yield return null;
        guideBusy = true;

        // ① 画面を暗くして、スキルのカードだけ明るく。指がカードを押す
        Focus(true);
        TutorialGate.Guide(ui: healButton);   // 案内の間は、回復のカードと「どこかを押して使う」だけ
        TutorialSpotlight spot = TutorialSpotlight.On(card);
        UIHighlight frame = UIHighlight.On(card);
        GameObject guide = StoryUI.ShowGuide(Text.HealGuide);
        while (true)
        {
            TutorialPointer selectPointer = TutorialPointer.OnUI(card, TutorialPointer.Mode.Tap, withArrow: true);
            HintHandle select = StoryUI.ShowHintOnUI(Text.Select, card, avoidPointer: true);
            while (!SkillSelectionController.IsSelected(healButton)) yield return null;
            select.Dismiss();
            selectPointer.Off();
            if (spot != null) { spot.Off(); spot = null; }

            // ② 選んだら、指が画面の真ん中を押す
            TutorialPointer usePointer = TutorialPointer.AtViewport(new Vector2(0.5f, 0.55f), TutorialPointer.Mode.Tap);
            HintHandle use = StoryUI.ShowHint(Text.Use, null, new Vector2(0.5f, 0.62f));
            while (SkillSelectionController.IsSelected(healButton)) yield return null;
            use.Dismiss();
            usePointer.Off();

            // 使えた（クールタイムに入った）なら終わり。取り消した時は、もう一度
            if (healButton.skill != null && !healButton.skill.IsReady) break;
            spot = TutorialSpotlight.On(card);
            yield return new WaitForSecondsRealtime(0.3f);
        }
        Focus(false);
        TutorialGate.EndGuide();
        StoryUI.HideGuide(guide);
        if (frame != null) frame.Off();
        guideBusy = false;
        StoryUI.Log(Text.Repaired);
    }

    // 野うさぎが攻撃をかわした
    void OnEnemyDodged(EnemyController enemy)
    {
        if (dodgeShown || stageIndex != 1) return;
        dodgeShown = true;
        StartCoroutine(ShowCardAfter(0.4f, Text.DodgeTitle, Text.DodgeBody, null));
    }

    // スキルを奪った
    void OnStolen(StealResult steal)
    {
        if (stealShown || steal == null || steal.skill == null || stageIndex != 1) return;
        stealShown = true;
        StartCoroutine(ShowCardAfter(1.2f, Text.StealTitle, Text.StealBody, steal.skill.iconSprite));
    }

    // ━━━ ③ 岸辺：自動スキル・防御武器・ボス ━━━
    bool defenseShown, cardOpen;
    bool guideBusy;   // 回復スキルの案内の最中（ほかの説明のカードは待つ）

    IEnumerator Stage3()
    {
        BattleEvents.PlayerBlocked += OnPlayerBlocked;
        StartCoroutine(WatchBossWave());

        // 始めに：自動で使われるスキルの印
        yield return new WaitForSeconds(1.2f);
        AutoSkillBadge badge = AutoSkillBadge.First();
        if (badge != null)
        {
            RectTransform br = (RectTransform)badge.transform;
            Focus(true);
            TutorialGate.Guide(ui: badge);   // 案内の間は、この印と「ほかの所を押して閉じる」だけ
            TutorialSpotlight spot = TutorialSpotlight.On(br);
            UIHighlight frame = UIHighlight.On(br);
            GameObject guide = StoryUI.ShowGuide(Text.AutoSkillGuide);
            TutorialPointer p = TutorialPointer.OnUI(br, TutorialPointer.Mode.Tap, withArrow: true);
            while (!SkillSelectionController.IsAutoShown(badge.Skill)) yield return null;
            p.Off();
            if (spot != null) spot.Off();
            if (frame != null) frame.Off();
            StoryUI.HideGuide(guide);
            yield return new WaitForSecondsRealtime(1.5f);   // 読む間
            HintHandle close = StoryUI.ShowHint(Text.CloseDetail, null, new Vector2(0.5f, 0.25f));
            while (SkillSelectionController.IsAutoShown(badge.Skill)) yield return null;
            close.Dismiss();
            TutorialGate.EndGuide();
            Focus(false);
        }
    }

    void OnPlayerBlocked(Vector3 position)
    {
        if (defenseShown || cardOpen || stageIndex != 2) return;
        defenseShown = true;
        StoryUI.Log(Text.PlayerBlocked);
        Sprite shield = null;
        foreach (WeaponBase w in PlayerWeapons())
            if (w.weaponType == WeaponType.Defense && w.weaponData != null) { shield = w.weaponData.iconSprite; break; }
        StartCoroutine(ShowCardAfter(0.35f, Text.DefenseTitle, Text.DefenseBody, shield));
    }

    // 最後の波の弓の見回り兵を、ボスにする（大きく・硬く・登場の演出・上のHPの枠）
    IEnumerator WatchBossWave()
    {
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
        StageCinematics.BossEntrance(boss, force: true);
        BossHealthHUD.Focus(boss);
    }

    // ━━━ 共通 ━━━

    // 説明のカード（閉じるまで地面と敵の出現を止める）。閉じたら次へ
    IEnumerator Card(string title, string body, Sprite icon)
    {
        cardOpen = true;
        object owner = new object();   // ほかの止め（Focus・①の最初）とは別に止める
        briefSlowOwners.Add(owner);
        TutorialHold.Hold(owner);
        bool closed = false;
        StoryUI.ShowCard(title, body, icon, () => closed = true);
        while (!closed) yield return null;
        TutorialHold.Release(owner);
        briefSlowOwners.Remove(owner);
        cardOpen = false;
    }

    IEnumerator ShowCardAfter(float delay, string title, string body, Sprite icon)
    {
        while (cardOpen || guideBusy) yield return null;
        yield return new WaitForSecondsRealtime(delay);
        // 待っている間に、ほかのカードや案内が始まっていたら、それが終わるまで待つ（2つ同時に進まないように）
        while (cardOpen || guideBusy) yield return null;
        yield return Card(title, body, icon);
    }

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

    // 弓の見回り兵（遠距離）が、近接の届かない距離にしばらくいたら「射程外」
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

    static Sprite IconOf(WeaponPickup p)
    {
        if (p == null || p.Weapon == null) return null;
        return p.Weapon.iconSprite != null ? p.Weapon.iconSprite : p.Weapon.weaponSprite;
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
}
