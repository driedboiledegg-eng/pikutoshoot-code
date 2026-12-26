using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 0章のチュートリアル（戦闘中の進行役）。2026-11-15 作り直し（説明のカードをやめた）
//
// 案内は 3 つだけ：押す所を示す指／操作ヒントの札（2〜8 文字）／無機質な知らせ（1 行・自動で消える）。
// ① は 2026-12-26 に作り直し：時間を止めず、できない人にだけ助ける（TutorialCoach）。③は、まだ前の作り（時間を止めて押してもらう）。
//   ① 封印跡：木の枝を拾う → 枝が勝手に倒す → 5 体に囲まれる：長押し → 離す（一周して全員に当たる）→ もう一度（案内なし）
//              → 弓の見回り兵が、枝の届かない所から 2 回撃つ → 近づいてきて倒せる →「弓を奪取」（弓が輪に加わる）→ 遠い 3 体を弓が倒す
//   ② 外れ  ：割れた難破船の間から猪（突進を 1 回受ける → 倒す → 左右どちらかを押すと、そこがスキルのボタンになる）
//              → 1 列の敵（ボタンが光る。押して離すだけで当たる）→ 近くに 1 体・離れた所に 1 列（すべらせて狙う）
//              野うさぎが初めてかわす →「回避」／倒す →「脱兎を奪取」／最後の敵 →「槍を奪取」「盾を奪取」
//   ③ 岸辺  ：回復スキルを持って始まる（HP が半分を切ったら、ボタンが光るだけ）
//              盾が初めて打ち消す・脱兎が初めて自動で発動（BattleNotices。どのステージでも一度だけ）
//              ボスの弓の見回り兵は、こちらの射程の外から撃つ →【止める 4】（2026-12-07「敵をタップ」「外をタップ」はやめた）
//              →「長押し」→ 光ったら「離す」（溜め撃ち。知らせ「溜め撃ちの後：しばらく撃てない」）→ 倒す →「脅威を排除」
// 一度きりの案内は印（BattleNotices.Take）で覚える。済んでいれば止めずに普通に遊べる。
// 敵のタップと溜め撃ちは、③の案内が出るまで③では使えない。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class Chapter0Tutorial : MonoBehaviour
{
    // ─── 文言 ───
    static class Text
    {
        // 操作ヒント（短い指示）
        // ★ 2026-12-07 目的の言葉に（長押しの操作は指の「押したまま」の動きで見せる）
        public const string Charge = "溜めて撃つ";
        public const string Release = "離す";

        // 知らせ（体言止め・1 行）
        public const string GotStick = "木の枝を取得";
        public const string Dodge = "回避";
        public const string Stolen = "を奪取";
        public const string Overheat = "溜め撃ちの後：しばらく撃てない";
        public const string Cleared = "脅威を排除";
    }

    // 一度きりの印
    const string HoldFlag = "ch0_hold";
    const string HealFlag = "ch0_heal";
    const string BoarFlag = "ch0_boar";
    const string DodgeFlag = "ch0_dodge";
    const string BossFlag = "ch0_boss_lesson";

    const float FocusTimeScale = 0.15f;   // 止める場面の時間の速さ（ほぼ止まる）
    const float Darkness = 0.6f;          // 暗幕の濃さ

    int stageIndex;
    bool focused;
    bool holdLesson;   // ①：長押しができるまで見守る（まだ済んでいない）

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
            TutorialHold.Hold(tutorial);
            tutorial.PrepareDemoEnemy();
        }
    }

    // ① 最初の敵：灯りを持って上から近づき、プレイヤーの少し前（木の枝の届く所）で止まる。枝が勝手に倒す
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
    }

    void Start()
    {
        current = this;
        notYet = null;
        StoryUI.Ensure();
        TutorialGate.ResetAll();
        BattleEvents.Stolen += OnStolen;
        // 敵のタップは、③のボスの案内まで使えない。溜め撃ちは、③の案内の直前まで鍵をかけるだけ（★ 2026-12-26 ①②では自由に試せる）
        bool bossLesson = !BattleNotices.Done(BossFlag);
        EnemyTapDetail.Locked = bossLesson;
        TutorialGate.RangedHoldLocked = bossLesson && stageIndex == 2;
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
        notYet = null;
        if (current == this) current = null;
        TutorialGate.ResetAll();
        EnemyTapDetail.Locked = false;
        Focus(false);
        TutorialHold.Release(this);
        BattleEvents.EnemyDodged -= OnEnemyDodged;
        BattleEvents.Stolen -= OnStolen;
    }

    // ━━━ ① 封印跡：木の枝・長押し（囲まれる）・弓を奪う（2026-12-26 作り直し。docs/CHAPTER0_REWORK.md §3-2・§3-6）━━━
    //   時間を止めない・操作に鍵をかけない。敵の並び方と待ち方で「長押ししたい」「弓が欲しい」場面を作り、
    //   できない人にだけ案内役（TutorialCoach）が助ける。波の順番は Chapter0RebuildMenu と合わせる
    const int WaveOneByOne = 1, WaveRing = 2, WaveAgain = 3, WaveBow = 4, WaveFar = 5;
    const float RingRadius = 1.6f;    // 囲む敵の立つ所（木の枝の薙ぎ払いが届き、敵の体当たりは届かない）
    const float FarRadius = 4.1f;     // 木の枝の届かない所（枝 3.3・弓 5.9）

    // 場面の途中に「第三波」の旗が重なるので、①と、②のスキルの場面では波の旗を出さない
    public static bool HidesWaveBanner(int wave)
    {
        if (GameManager.Instance == null || Chapter0.Continent == null) return false;
        int stage = Chapter0.Continent.stages.IndexOf(GameManager.Instance.currentStageData);
        return stage == 0 || (stage == 1 && wave <= WaveAim);
    }

    StageScrollManager scroll;
    bool OnWave(int wave) => scroll != null && !scroll.StageFinished && scroll.CurrentWaveIndex == wave;
    IEnumerator UntilWave(int wave)
    {
        while (scroll != null && !scroll.StageFinished && scroll.CurrentWaveIndex < wave) yield return null;
    }

    IEnumerator Stage1()
    {
        scroll = FindObjectOfType<StageScrollManager>();
        yield return null;

        // プロローグ（初めての時だけ）→ 暗転から明ける
        PrologueView prologue = PrologueView.StartIfNeeded();
        while (prologue != null && !prologue.Finished) yield return null;
        StoryUI.FadeFromBlack(1.6f);
        yield return new WaitForSecondsRealtime(1.0f);

        // 灯りが揺れながら近づいてくる（最初の敵）→ 木の枝が飛んできて、輪で回り始める → 枝が勝手に倒す
        if (demoEnemy != null) yield return LanternApproach();
        WeaponPickup stick = FindObjectOfType<WeaponPickup>();
        if (stick != null)
        {
            stick.Pick();
            StoryUI.Notice(Text.GotStick);
        }
        while (Alive(demoEnemy)) yield return null;
        yield return new WaitForSeconds(0.6f);
        TutorialHold.Release(this);

        yield return UntilWave(WaveOneByOne);
        while (OnWave(WaveOneByOne)) { HurryIn(); yield return null; }

        yield return UntilWave(WaveRing);
        yield return RingScene(WaveRing, holdLesson);
        yield return UntilWave(WaveAgain);
        yield return RingScene(WaveAgain, false);
        yield return UntilWave(WaveBow);
        yield return BowScene();
        yield return UntilWave(WaveFar);
        yield return FarScene();
    }

    static bool Alive(EnemyController e) => e != null && !e.IsDeadNow;

    // 1 体ずつ来る敵：枝の届く所までは早足（待つだけの時間を短く）
    void HurryIn()
    {
        Transform player = PlayerTransform();
        if (player == null) return;
        foreach (EnemyController e in EnemyController.Active)
            if (Alive(e)) e.moveSpeed = Vector2.Distance(e.transform.position, player.position) > 2.6f ? 1.7f : 0.6f;
    }

    // ─── 囲まれる：輪になって待つ敵。枝が 1 体ずつ倒しても、また 1 体来る。長押しして離すと、まとめて倒れる ───
    //   lesson：できるまで補充し、案内役が見守る。2 回目（lesson ではない）は補充も案内も無し＝自分でできるかの確かめ
    IEnumerator RingScene(int wave, bool lesson)
    {
        const float GiveUp = 45f;   // できないまま経ったら補充をやめる（枝が倒し切って先へ進める）
        int size = wave == WaveRing ? 5 : 4;
        EnemyController[] ring = new EnemyController[size];
        float[] emptyFor = new float[size];
        List<EnemyController> known = new List<EnemyController>();
        StageData stage = GameManager.Instance.currentStageData;
        GameObject prefab = stage.waves[wave].enemyEntries[0].enemyPrefab;
        TutorialHold.HoldScroll(this);

        TutorialCoach coach = null;
        bool done = false, pressed = false, full = false, started = false;
        int before = 0;
        float releasedFor = -1f, clock = 0f;
        while (OnWave(wave))
        {
            // 出てきた敵を、輪の空いている所へ
            foreach (EnemyController e in new List<EnemyController>(EnemyController.Active))
            {
                if (!Alive(e) || known.Contains(e)) continue;
                int slot = System.Array.FindIndex(ring, r => !Alive(r));
                if (slot < 0) break;
                known.Add(e);
                ring[slot] = e;
                emptyFor[slot] = 0f;
                e.sweepFells = true;
                StartCoroutine(StepIn(e, 90f + 360f / size * slot, RingRadius, 2.2f));
            }
            int alive = 0;
            foreach (EnemyController e in ring) if (Alive(e)) alive++;

            // 囲み終わったら、見守り始める
            if (!started && known.Count >= size && alive > 0 && System.Array.TrueForAll(ring, r => !Alive(r) || InPlace(r))) started = true;
            if (started && coach == null && !done)
                coach = TutorialCoach.Watch(lesson ? "長押し" : "長押し（もう一度）", AnyMeleeFull, AnyMeleeRecovering, lesson ? 3f : 8f, lesson ? 12f : 999f);

            // 離した一撃で、まとめて倒れたか
            bool holding = IsHolding();
            if (holding) { pressed = true; full |= AnyMeleeFull(); before = alive; releasedFor = -1f; }
            else if (pressed) { pressed = false; releasedFor = 0f; }
            if (releasedFor >= 0f)
            {
                int fell = before - alive;
                if (full && fell >= 2) done = true;   // 金まで溜めて、まとめて倒した
                releasedFor += Time.deltaTime;
                if (releasedFor > 0.9f) { releasedFor = -1f; full = false; }
            }
            if (done && coach != null) { coach.Finish(true); coach = null; }

            // 倒れた所へ、次の 1 体（できるまで）
            clock += Time.deltaTime;
            if (lesson && !done && releasedFor < 0f && alive > 0 && clock < GiveUp)
                for (int k = 0; k < size; k++)
                {
                    if (Alive(ring[k])) continue;
                    emptyFor[k] += Time.deltaTime;
                    if (emptyFor[k] < 0.8f) continue;
                    emptyFor[k] = 0f;
                    scroll.AddEnemies(1);
                    Instantiate(prefab, new Vector3(0f, 30f, 0f), Quaternion.identity);
                    break;
                }
            yield return null;
        }
        if (coach != null) coach.Finish(done);
        if (lesson) BattleNotices.Take(HoldFlag);
        TutorialHold.Release(this);
    }

    static bool InPlace(EnemyController e)
    {
        Transform player = PlayerTransform();
        return e != null && player != null && Vector2.Distance(e.transform.position, player.position) < RingRadius + 0.15f;
    }

    // 画面の外から歩いてきて、決めた所で止まって待つ（待つ間は攻撃しない）
    IEnumerator StepIn(EnemyController e, float angleDeg, float radius, float seconds)
    {
        Transform player = PlayerTransform();
        Camera cam = Camera.main;
        if (player == null || cam == null) yield break;
        e.PauseMovement(9999f);
        SkillStatus.Of(e).HoldAttacks(9999f);
        Vector3 at = player.position + new Vector3(Mathf.Cos(angleDeg * Mathf.Deg2Rad), Mathf.Sin(angleDeg * Mathf.Deg2Rad), 0f) * radius;
        float halfW = cam.orthographicSize * cam.aspect;
        at.x = Mathf.Clamp(at.x, cam.transform.position.x - halfW + 0.5f, cam.transform.position.x + halfW - 0.5f);
        // 横の敵は近い方の端から、真ん中の敵は上から
        float dx = at.x - player.position.x;
        Vector3 from = Mathf.Abs(dx) < 0.4f
            ? new Vector3(at.x, cam.transform.position.y + cam.orthographicSize + 0.8f, 0f)
            : new Vector3(cam.transform.position.x + Mathf.Sign(dx) * (halfW + 0.8f), at.y + (at.y - player.position.y) * 0.5f, 0f);
        e.transform.position = from;
        for (float t = 0f; t < 1f && Alive(e); t += Time.deltaTime / seconds)
        {
            e.transform.position = Vector3.Lerp(from, at, 1f - Mathf.Pow(1f - t, 1.6f));
            yield return null;
        }
    }

    // ─── 弓の見回り兵：枝の届かない所から 2 回撃つ → 近づいてきて、枝で倒せる → 弓だけが残る ───
    IEnumerator BowScene()
    {
        EnemyController archer = null;
        while (archer == null && OnWave(WaveBow))
        {
            foreach (EnemyController e in EnemyController.Active) if (Alive(e)) { archer = e; break; }
            yield return null;
        }
        if (archer == null) yield break;
        TutorialHold.HoldScroll(this);
        int shots = 0;
        System.Action<EnemyController> onFired = e => { if (e == archer) shots++; };
        BattleEvents.EnemyFired += onFired;
        Transform player = PlayerTransform();
        archer.keepDistanceRange = FarRadius;
        archer.MakeBoss(0.5f, 1f);   // 体力を半分に（近づいた後、長く待たせない。大きさはそのまま）
        float shotAt = 0f;
        for (float t = 0f; Alive(archer) && t < 16f; t += Time.deltaTime)
        {
            bool far = Vector2.Distance(archer.transform.position, player.position) > FarRadius + 0.1f;
            archer.moveSpeed = far ? 2f : 0.6f;
            if (shots >= 2 && (shotAt += Time.deltaTime) > 0.9f) break;
            yield return null;
        }
        BattleEvents.EnemyFired -= onFired;
        // 近づく間は撃たない。枝で 2〜3 回叩けば倒れる
        if (Alive(archer))
        {
            archer.keepDistanceRange = 1.5f;
            archer.moveSpeed = 1.5f;
            archer.sweepFells = true;
            SkillStatus.Of(archer).HoldAttacks(9999f);
        }
        while (OnWave(WaveBow)) yield return null;
        TutorialHold.Release(this);
    }

    // ─── 遠い 3 体：枝の届かない所で止まる。奪った弓が倒す（弓が無い・時間がかかる時は、近づいてくる）───
    IEnumerator FarScene()
    {
        TutorialHold.HoldScroll(this);
        float[] angles = { 90f, 52f, 128f };
        List<EnemyController> far = new List<EnemyController>();
        for (float t = 0f; OnWave(WaveFar); t += Time.deltaTime)
        {
            foreach (EnemyController e in new List<EnemyController>(EnemyController.Active))
            {
                if (!Alive(e) || far.Contains(e)) continue;
                StartCoroutine(StepIn(e, angles[far.Count % angles.Length], FarRadius, 1.8f));
                far.Add(e);
            }
            if (t > 18f)
                foreach (EnemyController e in far)
                    if (Alive(e) && e.MovementPaused) { e.PauseMovement(0f); e.moveSpeed = 1.2f; SkillStatus.Of(e).ReleaseAttacks(); }
            yield return null;
        }
        TutorialHold.Release(this);
    }

    // 灯り（ランタンの光）が、画面の上から揺れながら近づく。最初の敵をその下に連れてくる
    IEnumerator LanternApproach()
    {
        Transform player = PlayerTransform();
        if (player == null) yield break;
        bool own = CodeFigureView.For(demoEnemy) != null;   // ★ 2026-12-26 コードで描く名もなき民は、自分の灯りを下げている
        GameObject lantern = new GameObject("Lantern");
        SpriteRenderer glow = lantern.AddComponent<SpriteRenderer>();
        glow.sprite = StolenLoot.GlowSprite();
        RenderLayers.Set(glow, "Effect");
        Color warm = new Color(1f, 0.8f, 0.45f, 0.55f);
        glow.color = warm;
        glow.enabled = !own;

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
        while (!own && fade < 1f && demoEnemy != null)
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

    // ★ ③のボス：案内の「溜め撃ち」が当たるまでは、とどめを刺せない（EnemyController.TakeDamage が見る）
    static EnemyController chargeTarget;
    public static bool NeedsChargeShot(EnemyController e) => chargeTarget != null && e == chargeTarget;

    // ━━━ ② 外れ：スキル（2026-12-26 作り直し。docs/CHAPTER0_REWORK.md §3-7）━━━
    //   割れた難破船の間から猪が 1 頭 → 突進を 1 回受ける → 倒すと赤い光が残る → 左右どちらかを押すと、そこがボタンになる
    //   → 船の間に 1 列の敵（押して離すだけで当たる）→ 近くに 1 体・離れた所に 1 列（すべらせて列を狙う）→ 野うさぎ → 槍と盾
    //   時間を止めない・鍵をかけない。できない人にだけ SkillCoach が助ける。波の順番は Chapter0RebuildMenu と合わせる
    const int WaveBoar = 0, WaveLine = 1, WaveAim = 2;
    static EnemyController notYet;   // 突進を 1 回見せるまで倒れない猪
    public static bool NotYet(EnemyController e) => notYet != null && e == notYet;

    IEnumerator Stage2()
    {
        BattleEvents.EnemyDodged += OnEnemyDodged;
        scroll = FindObjectOfType<StageScrollManager>();
        bool lesson = !BattleNotices.Done(BoarFlag);
        TutorialGate.AutoSkillsHeld = lesson;   // スキル自動モードに先に使われると、自分で試せない
        TutorialHold.HoldScroll(this);          // 船の前で止まっている（列の場面が終わるまで）
        yield return BoarScene();
        yield return UntilWave(WaveLine);
        yield return LineScene(WaveLine, lesson);
        yield return UntilWave(WaveAim);
        yield return LineScene(WaveAim, lesson);
        BattleNotices.Take(BoarFlag);
        TutorialGate.AutoSkillsHeld = false;
        TutorialHold.Release(this);
    }

    // ─── 猪：船の間から出てきて、すぐ突進する。1 回受けたら、ふらつく間に倒せる ───
    IEnumerator BoarScene()
    {
        EnemyController boar = null;
        while (boar == null && OnWave(WaveBoar))
        {
            foreach (EnemyController e in EnemyController.Active) if (Alive(e)) { boar = e; break; }
            yield return null;
        }
        if (boar == null) yield break;
        notYet = boar;
        EnemySkillController skills = boar.GetComponent<EnemySkillController>();
        bool charged = false;
        System.Action<SkillBase> onCast = k => { if (k is BoarChargeSkill) charged = true; };
        SkillBase.EnemySkillActivated += onCast;
        void Ready(bool now)
        {
            if (skills == null) return;
            foreach (EnemySkillSlot slot in skills.skillSlots) { slot.activationRate = 1f; slot.cooldownTimer = now ? 999f : 0f; }
        }
        Ready(false);
        StartCoroutine(StepIn(boar, 90f, 3.6f, 1.6f));
        for (float t = 0f; t < 1.7f && Alive(boar); t += Time.deltaTime) { Ready(false); yield return null; }
        Ready(true);
        PlayerController player = PlayerController.Current;
        float hp = player != null ? player.CurrentHP : 0f;
        for (float t = 0f; t < 9f && Alive(boar); t += Time.deltaTime)
        {
            if (charged && player != null && player.CurrentHP < hp - 1f && Vector2.Distance(boar.transform.position, player.transform.position) < 1.6f) break;   // 受けた
            yield return null;
        }
        SkillBase.EnemySkillActivated -= onCast;
        notYet = null;
        while (Alive(boar)) { Ready(false); yield return null; }   // もう突進しない
    }

    // ─── 奪ったスキル：手の側を選ぶ → 光が飛んでボタンになる ───
    HandPick pick;
    static Chapter0Tutorial current;
    public static void CatchSkill(SkillData skill, StolenLoot loot)
    {
        Chapter0Tutorial c = current;
        SkillBase body = skill != null && skill.skillPrefab != null ? skill.skillPrefab.GetComponent<SkillBase>() : null;
        if (c == null || loot == null || body == null || body.IsAuto || body.IsPassive) return;   // ボタンになるのは、自分で使うスキルだけ
        c.pick = HandPick.Show(skill);
        loot.LandOnButton(() => c == null || c.pick == null || c.pick.Done ? ButtonPoint() : (Vector3?)null);
    }

    // 最初のボタンの場所（世界の位置）
    static Vector3? ButtonPoint()
    {
        Camera cam = Camera.main;
        Transform layer = SkillHandLayout.Layer;
        if (cam == null || layer == null) return Vector3.zero;
        Canvas canvas = layer.GetComponentInParent<Canvas>().rootCanvas;
        Vector2 at = SkillHandLayout.Slot(SkillHandLayout.Current.Count) * canvas.scaleFactor;
        if (!GameSettings.LeftHand) at.x = canvas.pixelRect.width - at.x;
        Vector3 w = cam.ScreenToWorldPoint(new Vector3(at.x, at.y, -cam.transform.position.z));
        w.z = 0f;
        return w;
    }

    // ─── 1 列の敵：前の敵が倒れたら詰め、後ろにまた 1 体来る（使えるまで）。突進で止まった所を、武器が倒す ───
    class Row
    {
        public Vector2[] spots;
        public readonly List<EnemyController> who = new List<EnemyController>();
        public int lost;
        public bool Full => who.Count >= spots.Length;
    }

    static Row Column(float angleDeg, float from, float gap, int n)
    {
        Vector2 d = new Vector2(Mathf.Cos(angleDeg * Mathf.Deg2Rad), Mathf.Sin(angleDeg * Mathf.Deg2Rad));
        Row r = new Row { spots = new Vector2[n] };
        for (int i = 0; i < n; i++) r.spots[i] = d * (from + gap * i);
        return r;
    }

    IEnumerator LineScene(int wave, bool lesson)
    {
        const float GiveUp = 45f;   // できないまま経ったら補充をやめる（武器が倒し切って先へ進める）
        bool aim = wave == WaveAim;
        Row line = aim ? Column(60f, 3.1f, 0.95f, 3) : Column(90f, 2.9f, 0.95f, 4);
        Row near = aim ? new Row { spots = new[] { new Vector2(-1.45f, 0.9f) } } : null;   // いちばん近い敵（狙いは、まずここに付く）
        Row[] rows = aim ? new[] { near, line } : new[] { line };
        List<EnemyController> known = new List<EnemyController>();
        GameObject prefab = GameManager.Instance.currentStageData.waves[wave].enemyEntries[0].enemyPrefab;
        Transform player = PlayerTransform();
        Camera cam = Camera.main;
        if (player == null || cam == null) yield break;
        if (aim) TutorialHold.Release(this);   // 船の間を抜けて進む

        SkillButtonUI button = null;
        SkillCoach coach = null;
        List<Component> aimedAt = new List<Component>();
        bool started = false, done = false;
        int uses = 0, seen = 0;
        float clock = 0f, sinceUse = -1f, before = 0f;
        System.Action<SkillBase> onUsed = k => { if (k is BoarChargeSkill) uses++; };
        SkillBase.PlayerSkillUsed += onUsed;

        bool AimedAtLine()
        {
            if (button == null || button.skill == null) return false;
            aimedAt.Clear();
            button.skill.CollectHighlights(aimedAt);
            return aimedAt.Count(c => c != null && line.who.Contains(c.GetComponentInParent<EnemyController>())) >= 2;
        }
        Vector2 Slide()
        {
            if (!aim || line.who.Count == 0 || near.who.Count == 0 || !Alive(near.who[0])) return new Vector2(0f, Screen.height * 0.05f);
            return (Vector2)(cam.WorldToScreenPoint(line.who[line.who.Count / 2].transform.position) - cam.WorldToScreenPoint(near.who[0].transform.position)) / DragSkillBase.AimGain;
        }

        while (OnWave(wave))
        {
            before += Time.deltaTime;
            float top = cam.transform.position.y + cam.orthographicSize + 0.8f;
            foreach (EnemyController e in new List<EnemyController>(EnemyController.Active))
            {
                if (!Alive(e) || known.Contains(e)) continue;
                known.Add(e);
                Row r = aim && !near.Full ? near : line;
                r.who.Add(e);
                e.PauseMovement(9999f);
                SkillStatus.Of(e).HoldAttacks(9999f);
                Vector2 spot = r.spots[Mathf.Min(r.who.Count, r.spots.Length) - 1];
                // 列は列の向きのまま、近くの敵は横から入ってくる
                Vector2 way = r == near ? Vector2.left : spot.normalized;
                float far = r == near ? cam.orthographicSize * cam.aspect + 0.8f : (top - player.position.y) / Mathf.Max(0.3f, way.y) + (started ? 0f : 0.95f * r.who.Count);
                if (!started) far += 8f;   // 始まるまでは、弓の届かない所で待つ
                e.transform.position = player.position + (Vector3)(r == near ? new Vector2(-far, spot.y) : way * far);
            }
            foreach (Row r in rows) r.lost += r.who.RemoveAll(e => !Alive(e));

            // 始まり：ボタンがあり、使えるようになってから入ってくる
            if (button == null) button = FindBoarButton();
            if (!started)
            {
                bool ready = button != null && button.skill != null && button.skill.IsReady;
                bool noSkill = button == null && pick == null && before > 6f;   // 持っていない（外して来た）時は、そのまま戦う
                if (noSkill || (ready && (!aim || before > 5f)))
                {
                    started = true;
                    foreach (Row r in rows)
                        foreach (EnemyController e in r.who) e.transform.position += (Vector3)(((Vector2)(player.position - e.transform.position)).normalized * 8f);
                    if (noSkill) lesson = false;
                    if (aim) TutorialHold.HoldScroll(this);
                    PlayerController p = PlayerController.Current;
                    if (ready && p != null && p.CurrentMP < button.skill.mpCost) p.RecoverMPInstant(button.skill.mpCost - p.CurrentMP + 1f);
                }
                yield return null;
                continue;
            }

            // それぞれの場所へ（前が空いたら詰める）。すくんでいる間は動かない
            bool arrived = true;
            foreach (Row r in rows)
                for (int i = 0; i < r.who.Count && i < r.spots.Length; i++)
                {
                    EnemyController e = r.who[i];
                    if (e.Status != null && e.Status.Stunned) continue;
                    Vector3 at = player.position + (Vector3)r.spots[i];
                    float d = Vector2.Distance(e.transform.position, at);
                    e.transform.position = Vector3.MoveTowards(e.transform.position, at, (d > 0.8f ? 4.2f : 1.1f) * Time.deltaTime);
                    if (d > 0.3f && i < 2) arrived = false;
                }

            if (lesson && !done && coach == null && arrived && button != null)
                coach = SkillCoach.Watch(aim ? "スキル（狙う）" : "スキル（使う）", button, Slide, AimedAtLine, 3f);

            // 使った一撃で、列の 2 体以上が止まったか
            if (uses != seen) { seen = uses; sinceUse = 0f; }
            if (sinceUse >= 0f)
            {
                sinceUse += Time.deltaTime;
                if (line.who.Count(e => e.Status != null && e.Status.Stunned) >= 2) done = true;
                if (sinceUse > 1.6f || done)
                {
                    if (!done && coach != null) coach.Missed();
                    sinceUse = -1f;
                }
            }
            if (done && coach != null) { coach.Finish(true); coach = null; }

            // できるまで、倒れた分だけ後ろに足す
            clock += Time.deltaTime;
            if (lesson && !done && clock < GiveUp)
                foreach (Row r in rows)
                    if (r.lost > 0 && !r.Full && known.Count >= rows.Sum(x => x.spots.Length))
                    {
                        r.lost--;
                        scroll.AddEnemies(1);
                        Instantiate(prefab, new Vector3(0f, 30f, 0f), Quaternion.identity);
                        break;
                    }
            yield return null;
        }
        SkillBase.PlayerSkillUsed -= onUsed;
        if (coach != null) coach.Finish(done);
    }

    // ─── ③ 回復：初めて HP が半分を切った時、回復のボタンが光るだけ（使うか 10 秒で消える）───
    IEnumerator HealGlow()
    {
        while (true)
        {
            PlayerController p = PlayerController.Current;
            SkillButtonUI heal = p != null && !PlayerController.Downed && p.HPRatio < 0.5f ? FindHealButton() : null;
            if (heal != null && heal.CanUseNow())
            {
                BattleNotices.Take(HealFlag);
                for (float t = 0f; t < 10f && heal != null && heal.CanUseNow() && !PlayerController.Downed; t += Time.deltaTime) { heal.Beckon = true; yield return null; }
                if (heal != null) heal.Beckon = false;
                yield break;
            }
            yield return new WaitForSeconds(0.3f);
        }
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
        // ★ 2026-12-07 奪った武器は、届いたその場で輪に加わる（ホームで付け替えなくてよい。枠が埋まっていれば木の枝と入れ替わる）
        // ★ 2026-12-26 自分で使うスキルは、届いた所でボタンになる
        SkillBase body = steal.skill != null && steal.skill.skillPrefab != null ? steal.skill.skillPrefab.GetComponent<SkillBase>() : null;
        if (body != null && !body.IsAuto && !body.IsPassive && SkillSlotManager.Instance != null)
        {
            SkillButtonUI made = SkillSlotManager.Instance.JoinNow(steal.skill);
            if (made != null) UiFx.Punch(made.transform, 0.5f, 0.35f);
        }
        if (steal.weapon != null && WeaponSlotManager.Instance != null &&
            WeaponSlotManager.Instance.JoinOrbit(steal.weapon, HomeTutorial.OffFor(steal.weapon)))
        {
            Sound.Play(Sound.Pickup, 0.8f, AudioManager.Instance != null ? AudioManager.Instance.skillSE : null);
            StartCoroutine(JoinFlash(WeaponSlotManager.Instance.ActiveWeapons.FirstOrDefault(w => w != null && w.weaponData == steal.weapon)));
        }
    }

    // 輪に加わった時：加わった武器の所に光が広がる
    IEnumerator JoinFlash(WeaponBase joined)
    {
        Transform player = joined != null ? joined.transform : PlayerTransform();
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
            float s = k * Mathf.Lerp(0.6f, 2.4f, 1f - (1f - t) * (1f - t));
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
        if (!BattleNotices.Done(HealFlag)) StartCoroutine(HealGlow());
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

        // ★ 2026-12-07 「敵をタップ」→「外をタップ」（敵の詳細）の案内はやめた（知らなくても進める。docs/TUTORIAL_REVIEW.md §3-3）。
        //   ここから敵のタップは使える。すぐ溜め撃ちの案内へ
        EnemyTapDetail.Locked = false;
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
            float lessonStart = Time.unscaledTime;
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
            HomeTutorial.LogStep(Text.Charge, Time.unscaledTime - lessonStart);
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
            TutorialHold.Release(this);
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

    // 近接が満タン（輪が金。今離せば一周する）
    static bool AnyMeleeFull()
    {
        foreach (WeaponBase w in PlayerWeapons()) if (w.SweepsAround && w.HasPlayerHold && w.Charge01 >= 1f) return true;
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
