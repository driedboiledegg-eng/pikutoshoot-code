using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class ResultManager : MonoBehaviour
{
    public static ResultManager Instance;

    [Header("=== パネル ===")]
    public GameObject resultPanel;

    [Header("=== 結果テキスト ===")]
    public TextMeshProUGUI resultTitleText;
    public TextMeshProUGUI goldRewardText;
    public TextMeshProUGUI deathCoinRewardText;

    [Header("=== ドロップ品リスト ===")]
    public Transform dropItemContent;
    public GameObject dropItemCardPrefab;

    [Header("=== 色設定 ===")]
    public Color clearColor = new Color(1f, 0.85f, 0f);   // 金色
    public Color gameOverColor = new Color(0.8f, 0.1f, 0.1f); // 赤

    [Header("=== ステージクリア演出 ===")]
    [Tooltip("クリアしてからリザルト画面を出すまでの待ち時間（秒）\n" +
             "この間にボスのドロップ品が散らばってプレイヤーに回収される")]
    public float clearToResultDelay = 3f;
    const float LootReadTime = 1.4f, LootMaxWait = 12f;   // ★ 2026-12-19 奪った物が届いてから帯を読む間・待つ長さの上限

    [Tooltip("トドメの瞬間のスローモーションの速さ（1で通常速度）")]
    public float finishSlowMotionScale = 0.25f;

    [Tooltip("トドメのスローモーションの長さ（実時間・秒）")]
    public float finishSlowMotionDuration = 0.7f;

    [Tooltip("「STAGE CLEAR!」の文字サイズ")]
    public float clearBannerFontSize = 110f;

    // 今回のリザルトデータ
    private int goldEarned = 0;
    private int deathCoinsEarned = 0;

    // 報酬を渡したかどうか（二重取得を防ぐ）
    private bool rewardsGranted = false;
    private List<WeaponData> droppedItems = new List<WeaponData>();
    private List<SkillData> droppedSkills = new List<SkillData>(); // ★追加
    private List<AccessoryData> droppedAccessories = new List<AccessoryData>(); // ★ 2026-10-28 敵から奪ったアクセサリ
    private bool isCleared = false;
    // ★ 2026-11-19 結果の画面の主役：初めてのクリアか・初めて手に入れた物（1 つ）
    private bool firstClearNow = false, heroPicked = false;
    // ★ 2026-12-08 初めて手に入れた物は全部（前は 1 つだけで、2 つ目からは下の一覧に NEW の印なしで混ざっていた）
    private readonly List<object> heroes = new List<object>();

    // ★ クリア演出の最中かどうか
    //   （この間にプレイヤーが倒されてもゲームオーバーにしない）
    private bool isClearSequenceRunning = false;
    public bool IsClearSequenceRunning => isClearSequenceRunning;

    // クリア演出中に一時的に表示するUI（リザルト表示前に片付ける）
    private List<GameObject> clearEffectObjects = new List<GameObject>();

    // 生成したUIリスト
    private List<GameObject> dropCardList = new List<GameObject>();

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        if (resultPanel != null)
            resultPanel.SetActive(false);
    }

    // ドロップ品を追加する（EnemyControllerから呼ぶ）
    // showBanner=false：帯は奪った物がプレイヤーに届いた時に、演出側（StolenLoot）が出す
    public void AddDropItem(WeaponData item, bool showBanner = true)
    {
        if (item == null) return;

        droppedItems.Add(item);

        // ★ 落ちた瞬間に「手に入れた！」を出す
        if (showBanner)
            SkillBannerUI.ShowGain(item.weaponName,
                item.iconSprite != null ? item.iconSprite : item.weaponSprite,
                (int)item.rarity, "武器");
    }

    // ★ スキルドロップ品を追加する（EnemyControllerから呼ぶ）
    public void AddDropSkill(SkillData skill, bool showBanner = true)
    {
        if (skill == null) return;

        droppedSkills.Add(skill);

        if (showBanner)
            SkillBannerUI.ShowGain(skill.skillName, skill.iconSprite,
                skill.rarity, "スキル");
    }

    // ★ 2026-10-28：奪ったアクセサリ（帯は奪った物が届いた時に出す）
    public void AddDropAccessory(AccessoryData accessory)
    {
        if (accessory != null) droppedAccessories.Add(accessory);
    }
    public bool HasDropped(AccessoryData a) => a != null && droppedAccessories.Contains(a);

    // ★ このプレイ中に、既に同じ物を手に入れているか（NEW表示の判定用）
    public bool HasDropped(WeaponData item) => item != null && droppedItems.Contains(item);
    public bool HasDropped(SkillData skill) => skill != null && droppedSkills.Contains(skill);

    // ゴールドを加算する
    public void AddGold(int amount)
    {
        goldEarned += amount;
    }

    // ステージクリア時に呼ぶ
    public void ShowClearResult()
    {
        if (isClearSequenceRunning) return;
        if (PlayerController.Downed) return;   // ★ 2026-10-28：倒れた後は、クリア（次のステージの解放）にしない

        isCleared = true;
        isClearSequenceRunning = true;
        if (GameManager.Instance != null) StageStats.OnClear(GameManager.Instance.currentStageData);   // ★ 2026-10-29 記録

        // ★ 進行状況の記録は、演出より先に済ませておく
        //   （演出中にアプリを閉じられてもクリアが記録されるように）
        UnlockNextStage();

        // ★ ステージクリアでショップを自動更新する（予約は残る）
        if (ShopManager.Instance != null)
            ShopManager.Instance.OnStageClear();

        StartCoroutine(ClearSequence());
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ★ ステージクリア演出 → リザルト画面
    //
    // ① 画面上の敵の弾を一掃する
    // ② トドメの瞬間をスローモーションにする
    // ③ ファンファーレ・画面フラッシュ・「STAGE CLEAR!」・衝撃波
    // ④ ドロップ品が散らばってプレイヤーに回収されるのを待つ
    // ⑤ リザルト画面を表示する
    //
    // スローモーション中もきちんと時間を計れるよう、
    // 待ち時間はすべて実時間（Realtime）で数える
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    IEnumerator ClearSequence()
    {
        // ① 敵の弾を一掃（クリア後に被弾してしまわないように）
        ClearEnemyProjectiles();

        // ② トドメのスローモーション
        Time.timeScale = finishSlowMotionScale;
        yield return new WaitForSecondsRealtime(finishSlowMotionDuration);
        Time.timeScale = 1f;

        // ★ 2026-12-25 ボスが倒れる芝居の間は待つ（白い光と「STAGE CLEAR!」が芝居に重なっていた。実機）
        for (float w = 0f; w < 5f && EnemyDeathEffect.AnyActPlaying(); w += Time.unscaledDeltaTime) yield return null;

        // ③ クリア演出
        if (AudioManager.Instance != null)
            Sound.Play(Sound.JingleClear, 1f, AudioManager.Instance.clearSE);

        PlayClearScreenFlash();
        PlayClearShockwave();
        StartCoroutine(PlayClearBanner());

        // ④ ドロップ品の回収を待つ（2026-10-25：いつも3秒待つのをやめ、拾い終えたら次へ。最低 1.2 秒・最大 clearToResultDelay）
        // ★ 2026-12-19 ボスは倒れる芝居の後に武器・スキルが落ちるので、前は落ちる前に結果の画面へ進んでいた。
        //   奪った物があれば、亡骸から落ちて → 吸い寄せられて届き → 「手に入れた」の帯が読めるまで待つ（届いてから LootReadTime。最大 LootMaxWait）
        float waited = 0f, lastLoot = -1f;
        while (true)
        {
            waited += Time.unscaledDeltaTime;
            bool loot = FindObjectOfType<StolenLoot>() != null || EnemyDeathEffect.AnyPendingLoot();
            if (loot) lastLoot = waited;
            bool coins = FindObjectOfType<DropItem>() != null;
            bool sawLoot = lastLoot >= 0f;
            if (waited >= 1.2f && !loot && !coins && (!sawLoot || waited - lastLoot >= LootReadTime)) break;
            if (waited >= (sawLoot ? LootMaxWait : clearToResultDelay)) break;
            yield return null;
        }

        // ⑤ リザルト画面へ
        foreach (GameObject obj in clearEffectObjects)
            if (obj != null) Destroy(obj);
        clearEffectObjects.Clear();

        // 死神コインを計算（今は仮でゴールドの1%）
        // ★ 演出中に回収したゴールドも含めるため、ここで計算する
        deathCoinsEarned = Mathf.Max(1, goldEarned / 100);

        isClearSequenceRunning = false;
        ShowResult();
    }

    // ─── ① 敵の弾を一掃する ───────────────────
    void ClearEnemyProjectiles()
    {
        foreach (WeaponProjectile proj in
                 FindObjectsOfType<WeaponProjectile>())
        {
            if (!proj.isEnemyProjectile) continue;
            HitEffectManager.PlayClashEffect(proj.transform.position);
            Destroy(proj.gameObject);
        }

        foreach (FireballProjectile proj in
                 FindObjectsOfType<FireballProjectile>())
        {
            if (!proj.isEnemyProjectile) continue;
            HitEffectManager.PlayClashEffect(proj.transform.position);
            Destroy(proj.gameObject);
        }
    }

    // ─── ③ プレイヤーを中心に広がる衝撃波 ───────
    void PlayClearShockwave()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj == null) return;

        Vector3 pos = playerObj.transform.position;

        HitEffectManager.PlayKillEffect(pos);

        MagicCircleEffectManager.Spawn(
            CommonEffectSprites.ShockwaveRing,
            pos,
            new Vector2(3f, 3f),
            rotateAngle: 0f,
            rotateSpeed: 0f,
            color: new Color(1f, 0.85f, 0.3f, 0.9f),
            growDuration: 0.25f,
            holdDuration: 0f,
            fadeOutDuration: 0.5f,
            sortingOrder: 20,
            fadeOutExpandMultiplier: 3f);
    }

    // ─── ③ 画面全体が一瞬白く光るフラッシュ ─────
    void PlayClearScreenFlash()
    {
        Canvas canvas = GetEffectCanvas();
        if (canvas == null) return;

        GameObject obj = new GameObject("ClearFlash_Auto", typeof(RectTransform));
        obj.transform.SetParent(canvas.transform, false);
        obj.transform.SetAsLastSibling();

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Image img = obj.AddComponent<Image>();
        img.raycastTarget = false;
        img.color = new Color(1f, 1f, 0.9f, 0.8f);

        clearEffectObjects.Add(obj);
        StartCoroutine(FadeOutImage(img, 0.5f));
    }

    IEnumerator FadeOutImage(Image img, float duration)
    {
        Color start = img.color;
        float t = 0f;

        while (t < duration && img != null)
        {
            t += Time.unscaledDeltaTime;
            img.color = new Color(start.r, start.g, start.b,
                Mathf.Lerp(start.a, 0f, t / duration));
            yield return null;
        }

        if (img != null) img.gameObject.SetActive(false);
    }

    // ─── ③ 「STAGE CLEAR!」の文字が弾むように出る ───
    IEnumerator PlayClearBanner()
    {
        Canvas canvas = GetEffectCanvas();
        if (canvas == null) yield break;

        GameObject obj = new GameObject("ClearBanner_Auto", typeof(RectTransform));
        obj.transform.SetParent(canvas.transform, false);
        obj.transform.SetAsLastSibling();

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0.5f);
        rt.anchorMax = new Vector2(1f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, 120f);
        rt.sizeDelta = new Vector2(0f, clearBannerFontSize * 1.6f);

        TextMeshProUGUI text = obj.AddComponent<TextMeshProUGUI>();
        text.text = "STAGE CLEAR!";
        text.fontSize = clearBannerFontSize;
        text.alignment = TextAlignmentOptions.Center;
        text.color = clearColor;
        text.fontStyle = FontStyles.Bold;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;

        // リザルトのタイトルと同じフォントを使う
        if (resultTitleText != null && resultTitleText.font != null)
            text.font = resultTitleText.font;

        text.outlineWidth = 0.2f;
        text.outlineColor = new Color32(80, 40, 0, 255);

        clearEffectObjects.Add(obj);

        // 0 → 1.3倍 → 1倍 に弾むように出現
        float popTime = 0.35f;
        float t = 0f;
        while (t < popTime && obj != null)
        {
            t += Time.unscaledDeltaTime;
            float ratio = Mathf.Clamp01(t / popTime);
            float scale = ratio < 0.6f
                ? Mathf.Lerp(0f, 1.3f, ratio / 0.6f)
                : Mathf.Lerp(1.3f, 1f, (ratio - 0.6f) / 0.4f);
            obj.transform.localScale = Vector3.one * scale;
            yield return null;
        }

        // リザルトが出るまでゆっくり脈打たせる
        float pulse = 0f;
        while (obj != null)
        {
            pulse += Time.unscaledDeltaTime;
            obj.transform.localScale =
                Vector3.one * (1f + Mathf.Sin(pulse * 4f) * 0.04f);
            yield return null;
        }
    }

    // 演出用のUIを出すキャンバス（リザルト画面と同じもの）
    Canvas GetEffectCanvas()
    {
        if (resultPanel == null) return null;
        return resultPanel.GetComponentInParent<Canvas>(true);
    }

    // 次のステージを解放する
    void UnlockNextStage()
    {
        if (GameManager.Instance == null) return;
        if (GameManager.Instance.currentStageData == null)
            return;

        StageData currentStage =
            GameManager.Instance.currentStageData;

        // 現在のステージをクリア済みにする
        // ★ StageData（アセット）には書き込まず、StageProgressに記録する
        bool firstClear = !StageProgress.IsCleared(currentStage);   // ★ 判子の演出は初めてクリアした時だけ（2026-10-25）
        firstClearNow = firstClear;
        StageProgress.MarkCleared(currentStage);
        HomeMenuView.NoteStageWon(currentStage);   // ★ 2026-12-26 ホームの背景＝最後に倒した面
        // ★ 2026-11-30 章クリアの強化は、実績の「踏破」を受け取った時に入る（結果の画面の上の札。ShowResult → AchievementClaimCard）

        // ★ 0章のステージをクリア（最後のステージなら0章を終えた）
        if (Chapter0.Contains(currentStage)) Chapter0.OnStageCleared(currentStage);

        // ★ ステージ選択画面でクリア演出を再生できるよう予約しておく
        if (firstClear) GameManager.Instance.QueueClearAnim(currentStage.stageName);

        // 全大陸データを読み込む
        ContinentData[] allContinents =
            Resources.LoadAll<ContinentData>("StageData");

        bool foundCurrent = false;

        foreach (ContinentData continent in allContinents)
        {
            for (int i = 0; i < continent.stages.Count; i++)
            {
                if (continent.stages[i] == currentStage)
                {
                    foundCurrent = true;

                    // 次のステージが同じ大陸内にあれば解放
                    if (i + 1 < continent.stages.Count)
                    {
                        // ★ 2026-10-26：もう解放済みなら演出しない（以前はクリアするたびに解放の演出を予約していた）
                        bool wasUnlocked = StageProgress.IsUnlocked(continent.stages[i + 1]);

                        // ★ こちらもアセットではなくStageProgressに記録する
                        StageProgress.MarkUnlocked(
                            continent.stages[i + 1]);

                        // ★ ステージ選択画面で解放演出を
                        //   再生できるよう予約しておく（初めて解放された時だけ）
                        if (!wasUnlocked)
                            GameManager.Instance.QueueUnlockAnim(
                                continent.stages[i + 1].stageName);

                        Debug.Log("★ 次のステージ解放：" +
                            continent.stages[i + 1]
                                .stageName);
                    }
                    break;
                }
            }
            if (foundCurrent) break;
        }

        // セーブする
        if (SaveManager.Instance != null)
            SaveManager.Instance.Save();
    }

    // ゲームオーバー時に呼ぶ
    public void ShowGameOverResult()
    {
        // ★ クリア演出中はゲームオーバーにしない
        if (isClearSequenceRunning) return;

        isCleared = false;
        deathCoinsEarned = 0;
        // ★ 2026-10-29 記録と、初めて負けた印（FeatureUnlock。2026-11-17 亡者のメダルは渡さない）
        if (GameManager.Instance != null)
        {
            StageStats.OnDefeat(GameManager.Instance.currentStageData);
            FeatureUnlock.OnDefeat(GameManager.Instance.currentStageData);
        }
        ShowResult();
    }

    // リザルト画面を表示する
    bool claimsShown;

    void ShowResult()
    {
        // ★ クリアのファンファーレはクリア演出（ClearSequence）で鳴らすので、
        //   ここでは鳴らさない（以前はゲームオーバー時にも鳴ってしまっていた）

        if (resultPanel == null) return;

        // 時間を止める
        Time.timeScale = 0f;

        resultPanel.SetActive(true);

        // ★ 2026-11-19 主役にする「初めて手に入れた物」は、報酬を渡す前（まだ持っていない間）に決める
        if (!heroPicked) { heroPicked = true; PickHero(); }

        // ゴールド表示
        if (goldRewardText != null)
            goldRewardText.text = $" {goldEarned}";

        // 死神コイン表示
        if (deathCoinRewardText != null)
            deathCoinRewardText.text = $" {deathCoinsEarned}";

        // ドロップ品を表示（主役の物は 1 つ抜く）
        RefreshDropList();

        // ★ 報酬を実際に渡す（1回だけ）
        if (!rewardsGranted)
        {
            rewardsGranted = true;
            GrantRewards();
        }

        // ★ 画面の体裁を整える（見出しの帯・主役・稼ぎ・カードの並び・ボタン）
        ResultPanelView view = ResultPanelView.Attach(resultPanel);
        if (view != null)
        {
            view.Apply(BuildSummary(), dropCardList.Count);
            PlaceHeroCard(view.HeroCardSlot);
        }

        // ★ 2026-11-30 実績：満たした物を「受け取る」の札で出す（ボス・踏破。後ろは押せない）
        if (isCleared && !claimsShown && !StorySettings.Instance.debugOverride)
        {
            claimsShown = true;
            List<Achievements.Def> ready = Achievements.Ready();
            if (ready.Count > 0) AchievementClaimCard.Show(ready, null, 0.6f);
        }

        // タイトルテキスト
        if (resultTitleText != null)
        {
            resultTitleText.text = isCleared
                ? "STAGE CLEAR!" : "GAME OVER";
            resultTitleText.color = isCleared
                ? clearColor : gameOverColor;
        }

        Debug.Log($"リザルト表示：" +
                  $"クリア={isCleared} " +
                  $"Gold={goldEarned} " +
                  $"ドロップ={droppedItems.Count}個");
    }

    // ━━━ ★ 2026-11-19 結果の画面の主役と行き先（docs/ADVICE_SESSION_FEEDBACK.md §6）━━━
    // 初めて手に入れた物を全部選ぶ（武器 → スキル → アクセサリ、それぞれレアな順。同じ物は 1 つ）。勝った時だけ
    void PickHero()
    {
        heroes.Clear();
        if (!isCleared) return;
        List<WeaponData> ws = droppedItems.FindAll(w => w != null && !ItemTips.IsOwned(w));
        ws.Sort((a, b) => ((int)b.rarity).CompareTo((int)a.rarity));
        foreach (WeaponData w in ws) if (!heroes.Contains(w)) heroes.Add(w);
        List<SkillData> ss = droppedSkills.FindAll(k => k != null && !ItemTips.IsOwned(k));
        ss.Sort((a, b) => ((int)b.rarity).CompareTo((int)a.rarity));
        foreach (SkillData k in ss) if (!heroes.Contains(k)) heroes.Add(k);
        foreach (AccessoryData a in droppedAccessories) if (a != null && !ItemTips.IsOwned(a) && !heroes.Contains(a)) heroes.Add(a);
    }

    // 解放されている次のステージ（同じ大陸の次 → 次の大陸の最初）。無ければ null
    static StageData NextStage(StageData current)
    {
        ContinentData c = StageInfo.ContinentOf(current);
        if (c == null) return null;
        int i = StageInfo.IndexIn(c, current);
        StageData next = null;
        if (i >= 0 && i + 1 < c.stages.Count) next = c.stages[i + 1];
        else
        {
            int ci = StageInfo.Continents.IndexOf(c);
            if (ci >= 0 && ci + 1 < StageInfo.Continents.Count)
            {
                ContinentData nc = StageInfo.Continents[ci + 1];
                if (nc != null && nc.stages != null && nc.stages.Count > 0 && StageInfo.IsContinentUnlocked(nc)) next = nc.stages[0];
            }
        }
        return next != null && StageProgress.IsUnlocked(next) ? next : null;
    }

    ResultSummary BuildSummary()
    {
        StageData stage = GameManager.Instance != null ? GameManager.Instance.currentStageData : null;
        bool tutorial = StoryProgress.IsTutorialStage;
        ResultSummary s = new ResultSummary
        {
            cleared = isCleared,
            firstClear = firstClearNow,
            tutorial = tutorial,
            gold = goldEarned,
            coins = deathCoinsEarned,
        };
        s.heroCount = heroes.Count;
        if (heroes.Count > 0)
        {
            object h = heroes[0];
            if (h is WeaponData hw) { s.heroName = hw.weaponName; s.heroKind = "武器"; }
            else if (h is SkillData hs) { s.heroName = hs.skillName; s.heroKind = "スキル"; }
            else if (h is AccessoryData ha) { s.heroName = ha.accessoryName; s.heroKind = "アクセサリ"; }
        }
        if (tutorial || stage == null) return s;

        if (isCleared)
        {
            StageData next = NextStage(stage);
            s.nextStage = next;
            if (next != null) s.onNext = () =>
            {
                // ★ 2026-12-26 初めて新しい物を持ち帰った時の 1 回だけは、詳細へ直行せずホームへ（装備の付け替えの案内を見られるように）
                if (HomeGuide.ShouldStopAtHome) LeaveToHome(ResultReturn.Kind.None, null);
                else LeaveToHome(ResultReturn.Kind.StageDetail, next);
            };   // 次のステージの詳細を開く（2026-11-22 正式に決定）
        }
        else
        {
            s.onEquip = () => LeaveToHome(ResultReturn.Kind.Build, stage);
            if (FeatureUnlock.IsOpen(FeatureUnlock.Feature.Strengthen))
                s.onStrengthen = () => LeaveToHome(ResultReturn.Kind.Strengthen, stage);
            s.onSlotLevel = () => LeaveToHome(ResultReturn.Kind.SlotLevel, stage);   // ★ 2026-12-15 強くなるには
        }
        return s;
    }

    // 初めて手に入れた物の札を、主役の枠に入れる（2 つ以上なら横に並べる。札は枠の高さに合わせて小さく）
    void PlaceHeroCard(RectTransform slot)
    {
        if (slot == null || dropItemCardPrefab == null || heroes.Count == 0) return;
        LayoutRebuilder.ForceRebuildLayoutImmediate(slot);
        float w = slot.rect.width, h = slot.rect.height;
        const float Gap = 16f, Ratio = 196f / 306f;
        int n = heroes.Count;
        float cw = Mathf.Min(h * Ratio, (w - Gap * (n - 1)) / n);
        float ch = cw / Ratio;
        for (int i = 0; i < n; i++)
        {
            GameObject card = Instantiate(dropItemCardPrefab, slot);
            RectTransform rt = card.transform as RectTransform;
            if (rt != null)
            {
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.sizeDelta = new Vector2(cw, ch);
                rt.anchoredPosition = new Vector2(i * (cw + Gap), 0f);
                rt.localScale = Vector3.one;
            }
            SetupCard(card, heroes[i]);
        }
    }

    // 札の中身・長押しの説明・押した時の「装備 ＞」
    void SetupCard(GameObject card, object item)
    {
        DropItemCardUI cardUI = card.GetComponent<DropItemCardUI>();
        if (item is WeaponData w)
        {
            if (cardUI != null) cardUI.Setup(w);
            AddTip(card, () => ItemTips.Weapon(w, true, false));
            AddEquipTap(card, w.iconSprite != null ? w.iconSprite : w.weaponSprite, w.weaponName, w);
        }
        else if (item is SkillData sk)
        {
            if (cardUI != null) cardUI.SetupSkill(sk);
            AddTip(card, () => ItemTips.Skill(sk, true, false));
            AddEquipTap(card, sk.iconSprite, sk.skillName, sk);
        }
        else if (item is AccessoryData ac)
        {
            if (cardUI != null) cardUI.SetupAccessory(ac);
            AddTip(card, () => ItemTips.Accessory(ac, true, false));
            AddEquipTap(card, ac.iconSprite, ac.accessoryName, ac);
        }
    }

    // 結果の画面からホームへ（行き先つき：装備の画面・強化のタブ・次のステージの詳細）
    void LeaveToHome(ResultReturn.Kind kind, StageData target)
    {
        Time.timeScale = 1f;
        ResetResult();
        if (SaveManager.Instance != null)
            SaveManager.Instance.Save();
        ResultReturn.Set(kind, target);
        SceneManager.LoadScene("Home");
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 報酬を渡す
    //
    // ★ 死神コインはこれまで「リザルトに出す」だけで、
    //   所持数に足されていなかった。
    //   ゴールドは敵を倒した瞬間に加算されるので、
    //   そこだけ抜け落ちていた。
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void GrantRewards()
    {
        HomeHaul.Add(goldEarned, deathCoinsEarned);   // ★ 2026-11-27 拠点に帰った時の演出で見せる
        if (deathCoinsEarned > 0 && GameManager.Instance != null)
        {
            GameManager.Instance.deathCoins += deathCoinsEarned;

            Debug.Log($"死神コイン +{deathCoinsEarned}" +
                      $"（所持：{GameManager.Instance.deathCoins}）");
        }

        if (InventoryManager.Instance != null)
        {
            List<object> brought = new List<object>();   // ★ 2026-11-15 今回 持ち帰った物（自動分解はこの分だけ）
            foreach (WeaponData item in droppedItems)
                brought.Add(InventoryManager.Instance.AddWeapon(item, 1));

            foreach (SkillData skill in droppedSkills)
                brought.Add(InventoryManager.Instance.AddSkill(skill));

            foreach (AccessoryData a in droppedAccessories)
                brought.Add(InventoryManager.Instance.AddAccessory(a));

            // ★ 2026-11-15 自動分解（設定で入れている時だけ）。結果は一覧の最後の札で見せる（長押しで中身）
            AutoDecompose.Result auto = AutoDecompose.ApplyToLoot(brought);
            if (auto != null) AddAutoDecomposeCard(auto);

            // ★ 2026-11-27 拠点で見せる分を覚える（HomeHaul。自動分解で消えた物は入れない）
            InventoryManager inv = InventoryManager.Instance;
            foreach (object o in brought)
            {
                bool kept = o is InventoryItem w ? inv.WeaponInventory.Contains(w)
                    : o is SkillInventoryItem s ? inv.SkillInventory.Contains(s)
                    : o is AccessoryInventoryItem a && inv.AccessoryInventory.Contains(a);
                if (!kept) continue;
                var d = Synthesis.Describe(o);
                HomeHaul.AddItem(d.icon, d.rarity, d.name);
            }
            HomeHaul.Add(auto != null ? auto.gold : 0, 0);
        }

        // ★ 受け取ったすぐに保存する。
        //   ホームへ戻らずにアプリを閉じても消えないように。
        if (SaveManager.Instance != null)
            SaveManager.Instance.Save();
    }

    // ドロップ品リストを表示
    void RefreshDropList()
    {
        // 既存のカードを削除
        foreach (GameObject card in dropCardList)
            Destroy(card);
        dropCardList.Clear();

        // ★ 2026-11-19：ゴールド・亡者のメダルは「稼ぎ」の 1 行で見せる（一覧の札にしない）。主役の物は一覧から 1 つずつ抜く
        List<object> heroLeft = new List<object>(heroes);

        foreach (WeaponData item in droppedItems)
        {
            if (dropItemCardPrefab == null) break;
            if (heroLeft.Remove(item)) continue;

            GameObject card = Instantiate(
                dropItemCardPrefab, dropItemContent);

            DropItemCardUI cardUI =
                card.GetComponent<DropItemCardUI>();
            if (cardUI != null)
                cardUI.Setup(item);
            WeaponData w = item;
            AddTip(card, () => ItemTips.Weapon(w, true, false));   // ★ 2026-11-01 長押しで中身
            AddEquipTap(card, w.iconSprite != null ? w.iconSprite : w.weaponSprite, w.weaponName, w);

            dropCardList.Add(card);
        }

        // ★ スキルのドロップカードも表示
        foreach (SkillData skill in droppedSkills)
        {
            if (dropItemCardPrefab == null) break;
            if (heroLeft.Remove(skill)) continue;

            GameObject card = Instantiate(
                dropItemCardPrefab, dropItemContent);

            DropItemCardUI cardUI =
                card.GetComponent<DropItemCardUI>();
            if (cardUI != null)
                cardUI.SetupSkill(skill); // ★ スキル用のSetupを呼ぶ
            SkillData sk = skill;
            AddTip(card, () => ItemTips.Skill(sk, true, false));   // ★ 2026-11-01 長押しで中身
            AddEquipTap(card, sk.iconSprite, sk.skillName, sk);

            dropCardList.Add(card);
        }

        // ★ 2026-10-28：アクセサリのカード
        foreach (AccessoryData a in droppedAccessories)
        {
            if (dropItemCardPrefab == null) break;
            if (heroLeft.Remove(a)) continue;
            GameObject card = Instantiate(dropItemCardPrefab, dropItemContent);
            DropItemCardUI cardUI = card.GetComponent<DropItemCardUI>();
            if (cardUI != null) cardUI.SetupAccessory(a);
            AccessoryData ac = a;
            AddTip(card, () => ItemTips.Accessory(ac, true, false));   // ★ 2026-11-01 長押しで中身
            AddEquipTap(card, ac.iconSprite, ac.accessoryName, ac);
            dropCardList.Add(card);
        }
    }

    // ★ 2026-12-07 手に入れた物の札を押すと「装備 ＞」の帯（ResultEquipChip）。押すとホームの装備の画面でその物を選ぶ。
    //   下のボタンは、勝って次がある時「次へ ＞」（次のステージ）、ほかは「もう一度」（同じステージ）
    void AddEquipTap(GameObject card, Sprite icon, string itemName, object data)
    {
        if (card == null || StoryProgress.IsTutorialStage) return;
        StageData stage = GameManager.Instance != null ? GameManager.Instance.currentStageData : null;
        if (stage == null) return;
        bool cleared = isCleared;
        ResultEquipChip.AttachTap(card, icon, itemName, data, d =>
        {
            StageData next = cleared ? NextStage(stage) : null;
            ResultReturn.SetPick(d, next != null ? "次へ ＞" : null);
            LeaveToHome(ResultReturn.Kind.Build, next ?? stage);
        });
    }

    // ★ 2026-11-01 手に入れた物のカードを長押しすると、説明の吹き出しを出す
    static void AddTip(GameObject card, System.Func<string> text)
    {
        if (card == null) return;
        Graphic g = card.GetComponent<Graphic>();
        if (g == null) g = card.GetComponentInChildren<Graphic>();
        if (g != null) LongPressTip.Add(g, text);
    }

    // ★ 2026-11-15 自動分解の結果の札（「n個　自動分解」。長押しで、分解した物ともらった物）
    void AddAutoDecomposeCard(AutoDecompose.Result r)
    {
        if (r == null || dropItemCardPrefab == null || dropItemContent == null) return;
        GameObject card = Instantiate(dropItemCardPrefab, dropItemContent);
        ItemCardView.Attach(card).Set(new ItemCardView.Info
        {
            icon = UIArt.Get("Icons/icon_shard"),
            name = $"{r.count}個",
            subLabel = "自動分解",
            rarity = 0,
        });
        string tip = $"自動分解　{r.count}個\n{string.Join("、", r.names)}\n{r.Line}";
        AddTip(card, () => tip);
        dropCardList.Add(card);
        Debug.Log($"自動分解：{r.count}個　{r.Line}");
    }

    // もう一度ボタン
    public void OnRetryButton()
    {
        Time.timeScale = 1f;
        ResetResult();
        SceneManager.LoadScene(
            SceneManager.GetActiveScene().name);
    }

    // ホームへ戻るボタン
public void OnHomeButton()
{
    Time.timeScale = 1f;
    ResetResult();

    // ★ セーブしてからホームへ
    if (SaveManager.Instance != null)
        SaveManager.Instance.Save();

    // ★ 2026-12-07 0章の間は、ホームを通さず次の（負けた時は同じ）ステージへ
    if (StoryProgress.IsTutorialStage && Chapter0.LoadNextStage()) return;

    SceneManager.LoadScene("Home");
}

    // リザルトデータをリセット
    void ResetResult()
    {
        goldEarned = 0;
        deathCoinsEarned = 0;
        droppedItems.Clear();
        droppedSkills.Clear(); // ★追加
        droppedAccessories.Clear();
        isCleared = false;
        isClearSequenceRunning = false;
        rewardsGranted = false;
        firstClearNow = false; heroPicked = false;
        heroes.Clear();
    }
}