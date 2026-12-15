using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ステージ選択（にゃんこ大戦争風）
//
// ・今まで通り、ステージカードを横に並べてスライド／タップで選ぶ
// ・選んだステージに合わせて、下の大陸マップ画像自体がパン（移動）し、
//   選んだステージの位置がビューポート中央に来るようにする
//   （地図の上を歩くキャラクターではなく、地図そのものが動く）
//
// continentMapImageのRectTransformを「ビューポート（窓）」として使い、
// その中に実際の地図（元のスプライトをmapZoom倍で拡大表示）を
// 子オブジェクトとして生成してパンさせる。RectMask2Dで窓の外を隠す。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class StageSelectManager : MonoBehaviour
{
    [Header("=== 大陸データ ===")]
    public List<ContinentData> continents =
        new List<ContinentData>();

    [Tooltip("ONなら、Resources/StageData にある大陸データを全部読み込み、大陸の番号順に並べる\n" +
             "（12大陸を手で一覧に登録しなくてよい）")]
    public bool autoLoadContinents = true;

    [Header("=== 大陸セレクター ===")]
    public TextMeshProUGUI continentNameText;
    public Image continentMapImage;

    [Header("=== ステージカード一覧（スライド選択） ===")]
    public Transform stageListContent;
    public GameObject stageCardPrefab;

    [Header("=== マップパン演出 ===")]
    [Tooltip("ビューポートに対して地図を何倍の大きさで表示するか\n" +
             "大きいほどパンできる範囲が広がる")]
    public float mapZoom = 1.6f;

    [Tooltip("地図上のステージマーカーのサイズ")]
    public float markerSize = 46f;

    [Tooltip("地図が選択したステージへパンする時間（秒）")]
    public float panDuration = 0.6f;

    [Tooltip("選択中のマーカーの色")]
    public Color selectedMarkerColor = new Color(1f, 0.85f, 0.2f);

    [Header("=== ステージ詳細パネル ===")]
    public GameObject stageDetailPanel;
    public Image detailStageImage;
    public TextMeshProUGUI detailStageNameText;
    public Transform enemyListContent;
    public GameObject enemyInfoPrefab;
    public Button challengeButton;

    // 現在選択中の大陸インデックス
    private int currentContinentIndex = 0;

    // 現在選択中のステージ
    private StageData selectedStage;

    // 生成したUIリスト
    private List<GameObject> stageCardList = new List<GameObject>();
    private List<GameObject> enemyInfoList = new List<GameObject>();
    private List<GameObject> mapMarkerObjects = new List<GameObject>();
    private Dictionary<StageData, Image> markerBgByStage =
        new Dictionary<StageData, Image>();

    // ★ 選択中の表示を切り替えるため、ステージごとの
    //   カード・マーカーの表示クラスを覚えておく
    private Dictionary<StageData, StageCardUI> cardUIByStage =
        new Dictionary<StageData, StageCardUI>();
    private Dictionary<StageData, StageCardUI> markerUIByStage =
        new Dictionary<StageData, StageCardUI>();

    // Start()とRefreshCurrentView()で二重に構築しないためのフラグ
    private bool hasShownContinent = false;

    // 表示待ちの解放・クリア演出のコルーチン
    private Coroutine pendingEffectsCoroutine;

    // ステージカードが実際に画面に表示されているか
    bool IsStageSelectVisible()
    {
        return stageListContent != null &&
               stageListContent.gameObject.activeInHierarchy;
    }

    // マップのビューポート（枠）と、実際にパンする中身
    private RectTransform mapViewportRect;
    private RectTransform mapContentRect;
    private Image mapContentImage;
    private Coroutine panCoroutine;


    void Awake()
    {
        if (autoLoadContinents) LoadContinents();
    }

    void Start()
    {
        if (stageDetailPanel != null)
            stageDetailPanel.SetActive(false);

        EnsureWorldMapButton();

        // ★ タブを開いた時点でRefreshCurrentView()から既に構築済みなら
        //   もう一度作り直さない（演出が途中で消えてしまうのを防ぐ）
        //   最初は、前回挑戦したステージがある大陸から始める
        if (!hasShownContinent && continents.Count > 0)
            ShowContinent(InitialContinentIndex());
    }

    // ★ ホームのタブを開き直した時など、最新のセーブ状態で
    //   表示し直したい時に外部（HomeSceneManager）から呼ぶ
    public void RefreshCurrentView()
    {
        if (continents.Count > 0)
            ShowContinent(hasShownContinent ? currentContinentIndex : InitialContinentIndex());
        // ★ 魔物使いを倒した後、まだ地図を開いていなければ「世界地図」ボタンを光らせる
        Transform mapButton = continentMapImage != null && continentMapImage.transform.parent != null
            ? continentMapImage.transform.parent.Find("WorldMapButton") : null;
        WorldMapTutorial.HighlightButton(mapButton as RectTransform);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ★ 世界地図（12大陸）との連携
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━

    // Resources/StageData の大陸データを全部読み込み、番号順に並べる
    // （Inspectorの一覧にだけある大陸も残す）
    void LoadContinents()
    {
        List<ContinentData> all = new List<ContinentData>(Resources.LoadAll<ContinentData>("StageData"));
        foreach (ContinentData c in continents)
            if (c != null && !all.Contains(c)) all.Add(c);

        all.Sort((a, b) => a.continentNumber != b.continentNumber
            ? a.continentNumber.CompareTo(b.continentNumber)
            : string.CompareOrdinal(a.name, b.name));
        continents = all;
    }

    // 最初に開く大陸：前回挑戦したステージがある大陸。無ければ、解放済みの一番先の大陸
    int InitialContinentIndex()
    {
        StageData last = GameManager.Instance != null ? GameManager.Instance.currentStageData : null;
        if (last != null)
        {
            for (int i = 0; i < continents.Count; i++)
                if (continents[i] != null && continents[i].stages.Contains(last) &&
                    ContinentData.IsUnlocked(continents, i))
                {
                    // ★ 2026-12-07 章の最後のステージを倒して来て、その章を全部倒していて、次の章が開いていれば、次の章で開く
                    //   （世界の 4 段の案内をやめた代わり。途中のステージを遊び直した時は、その章のまま）
                    if (last == continents[i].stages[continents[i].stages.Count - 1] && AllCleared(continents[i]) && i + 1 < continents.Count && continents[i + 1] != null &&
                        continents[i + 1].stages.Count > 0 && ContinentData.IsUnlocked(continents, i + 1))
                        return i + 1;
                    return i;
                }
        }

        int latest = 0;
        for (int i = 0; i < continents.Count; i++)
            if (ContinentData.IsUnlocked(continents, i) && continents[i] != null && continents[i].stages.Count > 0)
                latest = i;
        return latest;
    }

    static bool AllCleared(ContinentData c)
    {
        foreach (StageData st in c.stages) if (st != null && !StageProgress.IsCleared(st)) return false;
        return true;
    }

    // 右上の「世界」ボタン（案内が指す。ボタンはこの部品の子ではなく、地図の親の下にある）
    public RectTransform WorldMapButtonRect
    {
        get
        {
            Transform t = continentMapImage != null && continentMapImage.transform.parent != null
                ? continentMapImage.transform.parent.Find("WorldMapButton") : null;
            return t != null && t.gameObject.activeInHierarchy ? (RectTransform)t : null;
        }
    }

    // ステージ選択画面に「世界地図」ボタンを付ける。大陸名のタップでも開ける
    void EnsureWorldMapButton()
    {
        if (continentMapImage != null && continentMapImage.transform.parent != null)
        {
            RectTransform rt = UITheme.NewRect("WorldMapButton", continentMapImage.transform.parent);
            rt.gameObject.AddComponent<Image>();
            Button button = rt.gameObject.AddComponent<Button>();
            TextMeshProUGUI label = UITheme.NewText(rt, "世界", 30f, UITheme.Text, TextAlignmentOptions.Center);
            UITheme.Stretch(label.rectTransform);
            UITheme.StyleButton(button, UITheme.PanelRaised, UITheme.Text, 36f, "世界");   // ★ 2026-11-26 「世界地図」→「世界」

            // ★ 看板の下の段の右（地図の絵には重ねない）
            UITheme.PlaceTopRight(rt, 24f, 126f, 220f, 80f);
            rt.SetAsLastSibling();
            button.onClick.AddListener(OpenWorldMap);
        }

        if (continentNameText != null && continentNameText.GetComponent<Button>() == null)
        {
            continentNameText.raycastTarget = true;
            Button nameButton = continentNameText.gameObject.AddComponent<Button>();
            nameButton.transition = Selectable.Transition.None;
            nameButton.onClick.AddListener(OpenWorldMap);
        }
    }

    // 世界地図を開く。大陸を決定したら、その大陸のステージ選択に切り替える
    public void OpenWorldMap()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;

        if (stageDetailPanel != null) stageDetailPanel.SetActive(false);

        WorldMapView.Open(canvas.rootCanvas.transform, continents, currentContinentIndex,
            index => ShowContinent(index));
        WorldMapTutorial.HighlightButton(null);
        WorldMapTutorial.OnMapOpened();   // ★ 魔物使いを倒した後、初めて開いた時に地図の説明
    }

    // ★ 指定したステージを選択した状態にする（図鑑から飛んできた時に使う）
    //   そのステージがある大陸に切り替え、地図もそのステージへ合わせる
    public void FocusStage(StageData stage)
    {
        if (stage == null) return;
        if (!StageProgress.IsUnlocked(stage)) return;   // ★ 2026-10-29 まだ行けないステージは選ばない（図鑑などから）

        for (int i = 0; i < continents.Count; i++)
        {
            if (continents[i] == null || !continents[i].stages.Contains(stage))
                continue;

            if (i != currentContinentIndex || !hasShownContinent)
                ShowContinent(i);

            selectedStage = stage;
            PanMapTo(stage, animate: false);
            ApplySelectionVisual(stage);
            if (route != null) route.Focus(stage);
            if (isActiveAndEnabled)
            {
                if (stripCenterCoroutine != null) StopCoroutine(stripCenterCoroutine);
                stripCenterCoroutine = StartCoroutine(CenterStripWhenShown(stage));
            }
            return;
        }
    }

    // 大陸を表示する
    void ShowContinent(int index)
    {
        if (continents.Count == 0) return;
        if (index < 0 || index >= continents.Count) return; // ← 追加

        currentContinentIndex = index;
        ContinentData continent = continents[index];
        if (continent == null) return; // ← 追加

        // 大陸名を更新
        // ★ 2026-11-26 章の名前とステージ n/12
        if (continentNameText != null)
        {
            int cleared = 0;
            foreach (StageData st in continent.stages) if (st != null && StageProgress.IsCleared(st)) cleared++;
            continentNameText.text = $"{continent.continentNumber}章　{continent.continentName}　{cleared}/{continent.stages.Count}";
            continentNameText.textWrappingMode = TextWrappingModes.NoWrap;
            if (!continentNameText.enableAutoSizing)
            {
                continentNameText.fontSizeMax = continentNameText.fontSize;
                continentNameText.fontSizeMin = 22f;
                continentNameText.enableAutoSizing = true;
            }
        }

        // ★ マップのビューポート／パン用コンテンツを準備し、
        //   地図スプライトを拡大表示側にセットする
        EnsureMapViewport();
        if (mapContentImage != null && continent.continentMapImage != null)
            mapContentImage.sprite = continent.continentMapImage;
        EnsureMapViewport();   // 地図の絵の縦横比で、大きさを決め直す

        // ステージカード一覧を更新
        RefreshStageList(continent);

        // マップ上のマーカーを更新
        RefreshMapMarkers(continent);

        // 初期選択ステージ（前回挑戦した場所、なければ一番進んだ場所）へ
        // アニメーションなしで地図を合わせておく
        StageData initialStage = DetermineInitialStage(continent);
        selectedStage = initialStage;
        PanMapTo(initialStage, animate: false);
        ApplySelectionVisual(initialStage);
        // ★ 2026-10-25：下の依頼書の並びも、選んでいるステージ（前回のステージ）が真ん中に来るように
        if (stripCenterCoroutine != null) StopCoroutine(stripCenterCoroutine);
        if (isActiveAndEnabled) stripCenterCoroutine = StartCoroutine(CenterStripWhenShown(initialStage));

        // ★ ステージ選択画面が実際に開かれたら、
        //   解放・クリアの演出を再生する
        if (pendingEffectsCoroutine != null)
            StopCoroutine(pendingEffectsCoroutine);
        pendingEffectsCoroutine =
            StartCoroutine(PlayPendingStageEffects(continent));

        hasShownContinent = true;

        UseRoute(continent, initialStage);
    }

    // ★ 2026-11-27 大陸の絵と横の依頼書は見せず、縦の道（StageRouteView）で選ぶ。
    //   古い地図と並びは消さずに見えなくするだけ（演出の待ち・案内がそこを見ているため）
    StageRouteView route;
    void UseRoute(ContinentData continent, StageData focus)
    {
        if (continentMapImage == null) return;
        Mute(continentMapImage.gameObject);
        ScrollRect strip = stageListContent != null ? stageListContent.GetComponentInParent<ScrollRect>(true) : null;
        if (strip != null) Mute(strip.gameObject);
        RectTransform panel = continentMapImage.transform.parent as RectTransform;
        if (panel == null) return;
        route = StageRouteView.Show(this, panel, continent, focus, 218f);
        if (stageDetailPanel != null && stageDetailPanel.activeSelf)
        {
            if (detailDim != null) detailDim.transform.SetAsLastSibling();
            stageDetailPanel.transform.SetAsLastSibling();
        }
    }

    static void Mute(GameObject go)
    {
        CanvasGroup g = go.GetComponent<CanvasGroup>();
        if (g == null) g = go.AddComponent<CanvasGroup>();
        g.alpha = 0f; g.blocksRaycasts = false; g.interactable = false;
    }

    // 道の札を押した：詳細を開く
    public void OpenFromRoute(StageData stage)
    {
        if (EffectsPlaying || stage == null || !StageProgress.IsUnlocked(stage)) return;
        selectedStage = stage;
        ShowStageDetail(stage);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ★ 解放・クリアの演出を、カードとマップマーカーの両方で再生する
    //
    // ステージ選択パネル（StageSelectPanel）は最初は非表示で、
    // 討伐タブのボタンを押して初めて表示される。
    // カードはその非表示のパネルの中に作られるので、
    // 表示されるまで待ってから演出を再生する。
    // （待たずに再生すると、非表示のカードでは演出を開始できない）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    IEnumerator PlayPendingStageEffects(ContinentData continent)
    {
        if (GameManager.Instance == null) yield break;

        // 再生する演出がなければ何もしない
        bool hasPending = false;
        EffectsPlaying = false;
        foreach (StageData stage in continent.stages)
        {
            if (stage == null) continue;
            if (GameManager.Instance.HasPendingUnlockAnim(stage.stageName) ||
                GameManager.Instance.HasPendingClearAnim(stage.stageName))
                hasPending = true;
        }
        if (!hasPending) yield break;

        // ★ ステージ選択画面が表示されるまで待つ
        yield return new WaitUntil(IsStageSelectVisible);

        // ★ 2026-10-26：演出の間はステージに挑めない（以前は見終わる前に挑むと、予約が残り、次のクリアの時にまとめて出ていた）
        EffectsPlaying = true;
        yield return new WaitForSeconds(0.35f); // 画面が開ききるのを少し待つ

        // ★ 2026-10-25：同時に全部出すのをやめ、順番に見せる。
        //   ① クリアしたステージ（初めてクリアした時だけ）に「討伐済」の判子 → ② 新しく解放されたステージの解放
        List<StageData> cleared = new List<StageData>(), unlocked = new List<StageData>();
        foreach (StageData stage in continent.stages)
        {
            if (stage == null) continue;
            if (GameManager.Instance.HasPendingClearAnim(stage.stageName)) cleared.Add(stage);
            if (GameManager.Instance.HasPendingUnlockAnim(stage.stageName)) unlocked.Add(stage);
        }
        // ★ 2026-10-26：始めた時点で見たことにする（途中で画面を閉じても、もう一度は出さない）
        GameManager.Instance.ClearPendingAnims();
        // ★ 2026-10-25：次のステージを自動で選ぶのはやめた（地図も並びも動かさず、その場で見せる）
        foreach (StageData stage in cleared)
        {
            if (cardUIByStage.TryGetValue(stage, out StageCardUI card) && card != null) card.PlayClearEffect();
            if (markerUIByStage.TryGetValue(stage, out StageCardUI marker) && marker != null) marker.PlayClearEffect();
            if (route != null) route.PlayClear(stage);
            yield return new WaitForSeconds(0.9f);
        }
        foreach (StageData stage in unlocked)
        {
            if (cardUIByStage.TryGetValue(stage, out StageCardUI card) && card != null) card.PlayUnlockEffect();
            if (markerUIByStage.TryGetValue(stage, out StageCardUI marker) && marker != null) marker.PlayUnlockEffect();
            if (route != null) route.PlayUnlock(stage);
            yield return new WaitForSeconds(0.8f);
        }
        yield return new WaitForSeconds(0.4f);   // 最後の演出が落ち着くまで
        EffectsPlaying = false;
    }

    // ★ 2026-10-26：判子・解放の演出の最中か（この間はステージを開けない・挑めない）
    public static bool EffectsPlaying { get; private set; }
    void OnDisable() => EffectsPlaying = false;

    // ━━━ ★ 2026-10-25：下の依頼書の並びを、そのステージの紙が真ん中に来るように送る ━━━
    Coroutine stripCenterCoroutine;

    IEnumerator CenterStripWhenShown(StageData stage)
    {
        yield return new WaitUntil(IsStageSelectVisible);
        yield return null;   // 並びの大きさが決まるのを待つ
        yield return CenterStripOn(stage, animate: false);
    }

    IEnumerator CenterStripOn(StageData stage, bool animate)
    {
        if (stage == null || stageListContent == null) yield break;
        if (!cardUIByStage.TryGetValue(stage, out StageCardUI card) || card == null) yield break;
        RectTransform content = stageListContent as RectTransform;
        ScrollRect scroll = content != null ? content.GetComponentInParent<ScrollRect>(true) : null;
        if (content == null || scroll == null) yield break;
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        RectTransform vp = scroll.viewport != null ? scroll.viewport : (RectTransform)content.parent;
        RectTransform cr = (RectTransform)card.transform;
        float cardX = content.InverseTransformPoint(cr.TransformPoint(cr.rect.center)).x - content.rect.xMin;
        float vw = vp.rect.width;
        float maxScroll = Mathf.Max(0f, content.rect.width - vw);
        float targetX = -Mathf.Clamp(cardX - vw * 0.5f, 0f, maxScroll);
        scroll.StopMovement();
        if (!animate)
        {
            content.anchoredPosition = new Vector2(targetX, content.anchoredPosition.y);
            yield break;
        }
        float startX = content.anchoredPosition.x;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.35f)
        {
            float k = 1f - (1f - t) * (1f - t);
            content.anchoredPosition = new Vector2(Mathf.Lerp(startX, targetX, k), content.anchoredPosition.y);
            yield return null;
        }
        content.anchoredPosition = new Vector2(targetX, content.anchoredPosition.y);
    }

    // ← ボタン
    public void OnLeftArrowButton() => StepContinent(-1);

    // → ボタン
    public void OnRightArrowButton() => StepContinent(1);

    // ★ 解放済みで、ステージがある大陸だけを順に切り替える（端まで行ったら反対側へ）
    void StepContinent(int direction)
    {
        int count = continents.Count;
        for (int n = 1; n < count; n++)
        {
            int index = ((currentContinentIndex + direction * n) % count + count) % count;
            if (continents[index] != null && continents[index].stages.Count > 0 &&
                ContinentData.IsUnlocked(continents, index))
            {
                ShowContinent(index);
                return;
            }
        }
    }

    // ステージカードリストを更新（今まで通り横並びでスライド／タップ選択）
    void RefreshStageList(ContinentData continent)
    {
        foreach (GameObject card in stageCardList)
            Destroy(card);
        stageCardList.Clear();
        cardUIByStage.Clear();

        EnsureStageListScrollable();

        int index = 0;
        foreach (StageData stage in continent.stages)
        {
            if (stageCardPrefab == null || stage == null) break;

            GameObject card = Instantiate(
                stageCardPrefab, stageListContent);

            StageCardUI cardUI =
                card.GetComponent<StageCardUI>();
            if (cardUI != null)
            {
                cardUI.Setup(stage, this);
                StageDocument.Apply(cardUI, index);   // ★ 討伐の依頼書の見た目（2026-10-22）
                cardUIByStage[stage] = cardUI;
            }
            index++;

            stageCardList.Add(card);
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ★ マップのビューポート／パン用コンテンツを用意する
    //
    // continentMapImage自身は「窓（ビューポート）」として使い、
    // RectMask2Dで中身をクリップする。実際に表示・パンする地図は
    // 子オブジェクト（mapContentRect）としてmapZoom倍の大きさで生成する。
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void EnsureMapViewport()
    {
        if (continentMapImage == null) return;

        mapViewportRect = continentMapImage.rectTransform;

        if (continentMapImage.GetComponent<RectMask2D>() == null)
            continentMapImage.gameObject.AddComponent<RectMask2D>();

        // ビューポート自体の画像は使わない（窓としてのみ使うため透明にする）
        continentMapImage.sprite = null;
        continentMapImage.color = new Color(1f, 1f, 1f, 0f);
        // ★ 2026-11-01 指で地図を動かせるように、透明なまま押せる面にする（MapDrag）
        continentMapImage.raycastTarget = true;
        MapDrag drag = continentMapImage.GetComponent<MapDrag>();
        if (drag == null) drag = continentMapImage.gameObject.AddComponent<MapDrag>();
        drag.owner = this;

        if (mapContentRect == null)
        {
            // ★ 2026-10-23：動く中身＝「掲示板（大きめ）」＋「ピンで留めた地図」。地図を動かすと掲示板も一緒に動く
            //   （以前は地図だけが動き、後ろの掲示板は止まっていて、地図が浮いて見えた）
            GameObject contentObj = new GameObject(
                "MapContent_Auto", typeof(RectTransform));
            contentObj.transform.SetParent(mapViewportRect, false);

            mapContentRect = contentObj.GetComponent<RectTransform>();
            mapContentRect.anchorMin = mapContentRect.anchorMax = new Vector2(0.5f, 0.5f);
            mapContentRect.pivot = new Vector2(0.5f, 0.5f);

            Sprite board = UIArt.Get("Backgrounds/board");
            if (board != null)
            {
                Image b = UIArt.Icon(mapContentRect, board, "Board");
                b.preserveAspect = false;
                boardRect = b.rectTransform;
                boardRect.anchorMin = boardRect.anchorMax = new Vector2(0.5f, 0.5f);   // 大きさは下で、地図より大きく決める
            }

            Image map = UIArt.Icon(mapContentRect, null, "PinnedMap");
            map.preserveAspect = false;
            map.raycastTarget = false;
            RectTransform mr = map.rectTransform;
            mr.anchorMin = Vector2.zero; mr.anchorMax = Vector2.one;
            mr.offsetMin = mr.offsetMax = Vector2.zero;
            mr.localRotation = Quaternion.Euler(0f, 0f, -0.8f);
            mapContentImage = map;

            // 四隅のピン
            foreach (Vector2 corner in new[] { new Vector2(0.03f, 0.97f), new Vector2(0.97f, 0.97f), new Vector2(0.03f, 0.03f), new Vector2(0.97f, 0.03f) })
            {
                Image pin = UITheme.NewPanel(mapContentRect, new Color(0.75f, 0.55f, 0.25f), "Pin");
                pin.sprite = GeneratedSprites.Circle; pin.type = Image.Type.Simple;
                RectTransform pr = pin.rectTransform;
                pr.anchorMin = pr.anchorMax = corner;
                pr.sizeDelta = new Vector2(34f, 34f);
                Image shine = UITheme.NewPanel(pr, new Color(1f, 0.9f, 0.6f), "Shine");
                shine.sprite = GeneratedSprites.Circle; shine.type = Image.Type.Simple;
                shine.rectTransform.anchorMin = shine.rectTransform.anchorMax = new Vector2(0.38f, 0.62f);
                shine.rectTransform.sizeDelta = new Vector2(10f, 10f);
            }

            // ★ 窓を、看板の下から画面の下まで広げる（依頼書の並びは、この上に重なる）
            mapViewportRect.anchorMin = Vector2.zero;
            mapViewportRect.anchorMax = Vector2.one;
            mapViewportRect.offsetMin = new Vector2(0f, StripHeight - 70f);   // ★ 下は依頼書の並び（掲示板の板の上）。地図の下の端に少し重ねる
            mapViewportRect.offsetMax = new Vector2(0f, -(120f + MapTopRow));   // 看板と、ボタンの段の下から
            mapViewportRect.SetAsFirstSibling();
        }

        // 地図の大きさ：地図の絵の縦横比のまま、窓より大きく（動かして見る）
        Vector2 viewportSize = mapViewportRect.rect.size;
        float aspect = 1f;
        if (mapContentImage != null && mapContentImage.sprite != null)
            aspect = mapContentImage.sprite.rect.width / Mathf.Max(1f, mapContentImage.sprite.rect.height);
        float h = Mathf.Max(viewportSize.y, viewportSize.x / aspect) * mapZoom;
        mapContentRect.sizeDelta = new Vector2(h * aspect, h);
        // 掲示板：絵の縦横比のまま、地図と窓の端が隠れる大きさ（地図は掲示板の真ん中あたりに貼る）
        if (boardRect != null)
        {
            Image bi = boardRect.GetComponent<Image>();
            float ba = bi != null && bi.sprite != null ? bi.sprite.rect.width / bi.sprite.rect.height : 0.56f;
            float bw = Mathf.Max(h * aspect + 800f, viewportSize.x * 2f);
            float bh = Mathf.Max(bw / ba, h + 1600f);
            boardRect.sizeDelta = new Vector2(bh * ba, bh);
            boardRect.anchoredPosition = new Vector2(0f, -bh * 0.08f);   // 掲示板の板（コルク）の真ん中に地図が来るよう少し下げる
        }
    }
    RectTransform boardRect;

    // ★ ステージ一覧（横スクロール）の中身の幅を、カードの数に合わせて広げる。
    //   以前は中身の幅が画面の幅に固定されていて、カードがはみ出してもスクロールできる幅が増えず、
    //   動かしても元の位置に引き戻されていた（1章が5ステージになって目立った）
    bool stageListFixed;
    void EnsureStageListScrollable()
    {
        if (stageListFixed || stageListContent == null) return;
        stageListFixed = true;

        RectTransform content = (RectTransform)stageListContent;
        // 左端を基準にして、幅は中身（カードの並び）に合わせる
        content.anchorMin = new Vector2(0f, content.anchorMin.y);
        content.anchorMax = new Vector2(0f, content.anchorMax.y);
        content.pivot = new Vector2(0f, content.pivot.y);
        content.anchoredPosition = new Vector2(0f, content.anchoredPosition.y);
        content.sizeDelta = new Vector2(0f, content.sizeDelta.y);

        // ★ 依頼書を少しずつ重ねて並べる（2026-10-22）
        HorizontalLayoutGroup row = content.GetComponent<HorizontalLayoutGroup>();
        if (row != null)
        {
            row.spacing = -36f;
            row.padding = new RectOffset(36, 36, 20, 20);
            row.childAlignment = TextAnchor.MiddleLeft;
        }
        StylePanelAsPaper();
        FitStageStrip(content, row);

        ContentSizeFitter fitter = content.GetComponent<ContentSizeFitter>();
        if (fitter == null) fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
    }

    // ★ 2026-10-23：依頼書の並び。カード（300x400）がまるごと入る高さにし、明るい下地は消して掲示板の板の上に直接貼った形に。
    //   上の端（地図との境目）には影を落として、地図の上に紙が重なって見えるように
    const float StripHeight = 480f;
    const float MapTopRow = 96f;   // 「閉じる」「世界地図」を置く段
    const float StripOverflow = 120f;   // 選んで大きく・傾いた紙が切れないよう、窓を上下に広げる分
    void FitStageStrip(RectTransform content, HorizontalLayoutGroup row)
    {
        // ★ 画面が非表示のうちに呼ばれるので、非表示の親も探す（true が無いと見つからず、この整え方が丸ごと効いていなかった）
        ScrollRect scroll = content.GetComponentInParent<ScrollRect>(true);
        if (scroll == null) return;
        RectTransform sv = (RectTransform)scroll.transform;
        sv.anchorMin = new Vector2(0f, 0f); sv.anchorMax = new Vector2(1f, 0f);
        sv.pivot = new Vector2(0.5f, 0f);
        sv.anchoredPosition = Vector2.zero;
        sv.sizeDelta = new Vector2(0f, StripHeight);
        Image svImage = sv.GetComponent<Image>();
        if (svImage != null) svImage.color = new Color(1f, 1f, 1f, 0f);   // 押せる範囲は残す
        // スクロールバーは出さない
        if (scroll.horizontalScrollbar != null) scroll.horizontalScrollbar.gameObject.SetActive(false);
        if (scroll.verticalScrollbar != null) scroll.verticalScrollbar.gameObject.SetActive(false);
        scroll.horizontalScrollbar = null; scroll.verticalScrollbar = null;
        scroll.vertical = false;

        RectTransform vp = scroll.viewport != null ? scroll.viewport : (RectTransform)content.parent;
        vp.anchorMin = Vector2.zero; vp.anchorMax = Vector2.one;
        // ★ 窓は並びの上下に余白を取って大きく（切り抜きの余白をマイナスにする方法では、下が切れたままだった）
        vp.offsetMin = new Vector2(0f, -StripOverflow);
        vp.offsetMax = new Vector2(0f, StripOverflow);
        // 上下は切らない（選んだ紙は少し大きく・傾くため）。左右だけ画面の端で切る
        Mask mask = vp.GetComponent<Mask>();
        if (mask != null) mask.enabled = false;
        Image vpImage = vp.GetComponent<Image>();
        if (vpImage != null) vpImage.color = new Color(1f, 1f, 1f, 0f);
        RectMask2D rm = vp.GetComponent<RectMask2D>();
        if (rm == null) rm = vp.gameObject.AddComponent<RectMask2D>();
        rm.padding = Vector4.zero;

        // 中身は窓の高さいっぱい、カードは縦の真ん中
        content.anchorMin = new Vector2(0f, 0f); content.anchorMax = new Vector2(0f, 1f);
        content.pivot = new Vector2(0f, 0.5f);
        content.offsetMin = new Vector2(content.offsetMin.x, 0f);
        content.offsetMax = new Vector2(content.offsetMax.x, 0f);
        if (row != null)
        {
            // 並びの高さ（StripHeight）の中で、カード（400）を上下の真ん中に
            //   全体を少し下げて、下の余白は小さく（掲示板の下の縁の近くまで）
            int top = Mathf.RoundToInt(StripOverflow + (StripHeight - 400f) - 16f);
            int bottom = Mathf.RoundToInt(StripOverflow + 16f);
            row.padding = new RectOffset(40, 40, top, bottom);
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlHeight = false; row.childControlWidth = false;
            row.childForceExpandHeight = false; row.childForceExpandWidth = false;
        }

        // 境目の影（上から下へ薄くなる）
        if (sv.Find("StripShadow") == null)
        {
            Image shadow = UIArt.Icon(sv, CommonEffectSprites.Glow, "StripShadow");
            shadow.preserveAspect = false;
            shadow.color = new Color(0.08f, 0.04f, 0.02f, 0.55f);
            RectTransform sr = shadow.rectTransform;
            sr.anchorMin = new Vector2(-0.2f, 1f); sr.anchorMax = new Vector2(1.2f, 1f);
            sr.pivot = new Vector2(0.5f, 0.5f);
            sr.anchoredPosition = new Vector2(0f, -70f);
            sr.sizeDelta = new Vector2(0f, 90f);
            shadow.transform.SetAsFirstSibling();
        }
    }

    // ★ ステージ選択の画面を古い紙の見た目に（2026-10-22）。下のメニューに重なっていた「閉じる」を地図の左上へ
    void StylePanelAsPaper()
    {
        if (continentMapImage == null || continentMapImage.transform.parent == null) return;
        GameObject panel = continentMapImage.transform.parent.gameObject;
        PaperSkin.Apply(panel);

        // ★ 2026-10-23：ギルドの掲示板の絵（依頼書が貼られている形）・大陸名の吊り看板・矢印
        Sprite board = UIArt.Get("Backgrounds/board");
        Image panelImage = panel.GetComponent<Image>();
        if (board != null && panelImage != null)
        {
            panelImage.sprite = board; panelImage.type = Image.Type.Simple; panelImage.color = Color.white;
            panelImage.preserveAspect = false;
        }
        Transform selector = panel.transform.Find("ContinentSelector");
        Sprite sign = UIArt.Get("Kit/signboard");
        if (selector != null && sign != null)
        {
            Image si = selector.GetComponent<Image>();
            if (si == null) si = selector.gameObject.AddComponent<Image>();
            si.sprite = sign; si.type = Image.Type.Sliced; si.pixelsPerUnitMultiplier = 0.3f; si.color = Color.white;
            if (continentNameText != null)
            {
                continentNameText.color = UITheme.LightText;
                continentNameText.rectTransform.anchoredPosition = new Vector2(0f, -10f);
            }
            foreach (string n in new[] { "LeftArrow", "RightArrow" })
            {
                Transform a = selector.Find(n);
                Sprite s = UIArt.Get(n == "LeftArrow" ? "Kit/arrow_left" : "Kit/arrow_right");
                Image ai = a != null ? a.GetComponent<Image>() : null;
                if (ai == null || s == null) continue;
                ai.sprite = s; ai.type = Image.Type.Simple; ai.preserveAspect = true; ai.color = Color.white;
                Button ab = a.GetComponent<Button>();
                if (ab != null) { ColorBlock c = ab.colors; c.normalColor = c.selectedColor = Color.white; ab.colors = c; }
                foreach (TextMeshProUGUI t in a.GetComponentsInChildren<TextMeshProUGUI>(true)) t.gameObject.SetActive(false);
                ((RectTransform)a).anchoredPosition = new Vector2(n == "LeftArrow" ? -330f : 330f, -10f);
            }
        }
        RectTransform close = panel.transform.Find("CloseButton") as RectTransform;
        if (close != null)
        {
            close.anchorMin = close.anchorMax = new Vector2(0f, 1f);
            close.pivot = new Vector2(0f, 1f);
            close.anchoredPosition = new Vector2(24f, -126f);   // ★ 看板の下の段（地図の絵には重ねない）
            close.sizeDelta = new Vector2(220f, 80f);
            Button cb = close.GetComponent<Button>();
            if (cb != null) UITheme.StyleButton(cb, UITheme.PanelRaised, UITheme.Text, 36f);
            close.SetAsLastSibling();
        }
    }

    // マップ上のステージマーカーを更新する
    void RefreshMapMarkers(ContinentData continent)
    {
        foreach (GameObject obj in mapMarkerObjects)
            if (obj != null) Destroy(obj);
        mapMarkerObjects.Clear();
        markerBgByStage.Clear();
        markerUIByStage.Clear();

        if (mapContentRect == null) return;

        DrawMapRoute(continent);
        foreach (StageData stage in continent.stages)
        {
            if (stage == null) continue;

            Vector2 anchoredPos = GetAnchoredPosition(mapContentRect, stage.mapPosition);
            CreateStageMarker(stage, anchoredPos);
        }
        PlacePlayerToken(continent);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ★ 2026-10-23：地図の印の絵（UI/Map）
    //   未解放＝霧の中の石積み、挑戦できる＝赤い旗のピン、クリア済み＝×の札、
    //   ボスのステージ＝黒い旗（髑髏）、ボスを倒した＝旗が落ちて×。選んだ印の足もとに金の輪。
    //   次に挑むステージの横に、自分（フードの駒）。ステージの間は点線の道でつなぐ
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    const float PinHeight = 96f;

    void CreatePinMarker(StageData stage, Vector2 pos)
    {
        bool boss = IsBossStage(stage);
        GameObject obj = new GameObject($"StageMarker_{stage.stageName}", typeof(RectTransform));
        obj.transform.SetParent(mapContentRect, false);
        RectTransform rt = (RectTransform)obj.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.12f);   // 足もとが、その場所
        rt.sizeDelta = new Vector2(PinHeight * 0.8f, PinHeight);
        rt.anchoredPosition = pos;

        Image hit = obj.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f);

        // 選んだ時の輪（いちばん後ろ）
        Image ring = Pin(rt, "Map/marker_selected", "Ring", PinHeight * 1.2f, PinHeight * 0.45f, -PinHeight * 0.02f);
        ring.gameObject.SetActive(false);

        Image open = Pin(rt, boss ? "Map/marker_boss" : "Map/marker_open", "Open", 0f, PinHeight, 0f);
        Image cleared = Pin(rt, boss ? "Map/marker_boss_cleared" : "Map/marker_cleared", "ClearedMark", 0f, PinHeight, 0f);
        Image locked = Pin(rt, "Map/marker_locked", "LockOverlay", 0f, PinHeight * 0.72f, 0f);

        Button btn = obj.AddComponent<Button>();
        btn.targetGraphic = hit;
        btn.transition = Selectable.Transition.None;

        StageCardUI markerUI = obj.AddComponent<StageCardUI>();
        btn.onClick.AddListener(markerUI.OnCardTapped);   // ★ 2026-11-01 押した時の動きがつながっていなかった（地図の印が押せなかった）
        markerUI.clearedMark = cleared.gameObject;
        markerUI.lockOverlay = locked.gameObject;
        markerUI.cardButton = btn;
        markerUI.selectionFrameSprite = null;
        markerUI.selectedFrameColor = new Color(0f, 0f, 0f, 0f);
        markerUI.selectedScale = 1.15f;
        obj.AddComponent<MapPinState>().Init(open, cleared.gameObject, locked.gameObject);
        markerUI.Setup(stage, this);

        markerBgByStage[stage] = ring;
        markerUIByStage[stage] = markerUI;
        mapMarkerObjects.Add(obj);
    }

    // 絵1枚を、足もと（下の真ん中）をそろえて置く。width 0 なら絵の縦横比から
    Image Pin(RectTransform parent, string sprite, string name, float width, float height, float y)
    {
        Sprite sp = UIArt.Get(sprite);
        Image img = UIArt.Icon(parent, sp, name);
        img.preserveAspect = false;
        RectTransform r = img.rectTransform;
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0f);
        r.pivot = new Vector2(0.5f, 0f);
        float w = width > 0f ? width : (sp != null ? height * sp.rect.width / sp.rect.height : height);
        r.sizeDelta = new Vector2(w, height);
        r.anchoredPosition = new Vector2(0f, y);
        return img;
    }

    public static bool IsBossStage(StageData stage) => StageInfo.BossOf(stage) != null;   // ★ 2026-11-28 判定は StageInfo.BossOf に

    // ステージの間の点線の道
    void DrawMapRoute(ContinentData continent)
    {
        Sprite dots = UIArt.Get("Map/marker_path");
        if (dots == null || mapContentRect == null) return;
        StageData prev = null;
        foreach (StageData stage in continent.stages)
        {
            if (stage == null) continue;
            if (prev != null)
            {
                Vector2 a = GetAnchoredPosition(mapContentRect, prev.mapPosition);
                Vector2 b = GetAnchoredPosition(mapContentRect, stage.mapPosition);
                Vector2 d = b - a;
                float len = d.magnitude;
                const float seg = 70f;
                int n = Mathf.Max(1, Mathf.FloorToInt((len - 60f) / seg));
                bool reached = StageProgress.IsUnlocked(stage);
                for (int i = 0; i < n; i++)
                {
                    float t = (30f + seg * (i + 0.5f)) / len;
                    if (t > 1f) break;
                    Image p = UIArt.Icon(mapContentRect, dots, "Route");
                    p.preserveAspect = false;
                    p.color = reached ? new Color(1f, 1f, 1f, 0.95f) : new Color(1f, 1f, 1f, 0.4f);
                    RectTransform r = p.rectTransform;
                    r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
                    r.sizeDelta = new Vector2(seg * 0.9f, seg * 0.9f * 14f / 78f);
                    r.anchoredPosition = a + d * t;
                    r.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                    mapMarkerObjects.Add(p.gameObject);
                }
            }
            prev = stage;
        }
    }

    // 次に挑むステージ（解放済みで、まだクリアしていない最初の物）の左に、自分の駒
    void PlacePlayerToken(ContinentData continent)
    {
        Sprite token = UIArt.Get("Map/marker_player");
        if (token == null || mapContentRect == null) return;
        StageData next = null, last = null;
        foreach (StageData s in continent.stages)
        {
            if (s == null || !StageProgress.IsUnlocked(s)) continue;
            last = s;
            if (next == null && !StageProgress.IsCleared(s)) next = s;
        }
        StageData at = next != null ? next : last;
        if (at == null) return;
        Image img = UIArt.Icon(mapContentRect, token, "PlayerToken");
        img.preserveAspect = true;
        RectTransform r = img.rectTransform;
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.pivot = new Vector2(0.5f, 0f);
        r.sizeDelta = new Vector2(PinHeight * 0.6f, PinHeight * 0.75f);
        r.anchoredPosition = GetAnchoredPosition(mapContentRect, at.mapPosition) + new Vector2(-PinHeight * 0.65f, -PinHeight * 0.1f);
        mapMarkerObjects.Add(img.gameObject);
    }

    // 正規化座標（0〜1）を、地図中心基準のanchoredPositionに変換する
    Vector2 GetAnchoredPosition(RectTransform rect, Vector2 normalized)
    {
        Vector2 size = rect.rect.size;
        return new Vector2(
            (normalized.x - 0.5f) * size.x,
            (normalized.y - 0.5f) * size.y);
    }

    // 地図上のステージマーカー（丸い点）を1つ作る
    // ロック・クリア演出はStageCardUIをそのまま使い回す
    void CreateStageMarker(StageData stage, Vector2 anchoredPos)
    {
        if (UIArt.Get("Map/marker_open") != null) { CreatePinMarker(stage, anchoredPos); return; }
        GameObject obj = new GameObject(
            $"StageMarker_{stage.stageName}", typeof(RectTransform));
        obj.transform.SetParent(mapContentRect, false);

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(markerSize, markerSize);
        rt.anchoredPosition = anchoredPos;

        // ★ 地図に押した封蝋（赤い丸）
        Image bg = obj.AddComponent<Image>();
        bg.sprite = CircleSprite();
        bg.color = UITheme.Accent;

        // ロックオーバーレイ
        GameObject lockObj = new GameObject("LockOverlay", typeof(RectTransform));
        lockObj.transform.SetParent(obj.transform, false);
        RectTransform lockRt = lockObj.GetComponent<RectTransform>();
        lockRt.anchorMin = Vector2.zero;
        lockRt.anchorMax = Vector2.one;
        lockRt.offsetMin = Vector2.zero;
        lockRt.offsetMax = Vector2.zero;
        Image lockImg = lockObj.AddComponent<Image>();
        lockImg.sprite = CircleSprite();
        lockImg.color = new Color(0f, 0f, 0f, 0.85f);

        // クリア済みマーク（★）
        GameObject clearObj = new GameObject("ClearedMark", typeof(RectTransform));
        clearObj.transform.SetParent(obj.transform, false);
        RectTransform clearRt = clearObj.GetComponent<RectTransform>();
        clearRt.anchorMin = clearRt.anchorMax = new Vector2(1f, 1f);
        clearRt.pivot = new Vector2(1f, 1f);
        clearRt.anchoredPosition = new Vector2(2f, 2f);
        clearRt.sizeDelta = new Vector2(20f, 20f);
        TextMeshProUGUI clearText = clearObj.AddComponent<TextMeshProUGUI>();
        clearText.text = "★"; // ★
        clearText.color = new Color(1f, 0.85f, 0.1f);
        clearText.fontSize = 18f;
        clearText.alignment = TextAlignmentOptions.Center;

        // タップ判定（地図上のマーカーを直接タップしても選択できるように）
        Button btn = obj.AddComponent<Button>();
        btn.targetGraphic = bg;

        // ★ ロック・クリア演出はステージカードと同じStageCardUIを使い回す
        //   （サムネイル・名前ラベルはマーカーには不要なのでnullのままでよい）
        StageCardUI markerUI = obj.AddComponent<StageCardUI>();
        markerUI.clearedMark = clearObj;
        markerUI.lockOverlay = lockObj;
        markerUI.cardButton = btn;

        // ★ マーカーは丸いので、選択枠も丸いスプライトにする
        markerUI.selectionFrameSprite = CircleSprite();
        markerUI.selectionFramePadding = markerSize * 0.18f;
        markerUI.selectedFrameColor = selectedMarkerColor;
        markerUI.selectedScale = 1.15f;

        markerUI.Setup(stage, this);

        markerBgByStage[stage] = bg;
        markerUIByStage[stage] = markerUI;
        mapMarkerObjects.Add(obj);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ★ 選択中のステージを、地図のマーカーとステージカードの
    //   両方でわかりやすく表示する
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void ApplySelectionVisual(StageData stage)
    {
        // 地図のマーカー：色を変えて、選択枠を出して、少し大きく
        foreach (var pair in markerBgByStage)
            if (pair.Value != null && pair.Value.sprite != null && pair.Value.sprite.name.StartsWith("marker_selected"))
                pair.Value.gameObject.SetActive(pair.Key == stage);   // ★ 印の絵：選んだ印の足もとに金の輪
            else if (pair.Value != null)
                pair.Value.color = (pair.Key == stage) ? selectedMarkerColor : UITheme.Accent;

        foreach (var pair in markerUIByStage)
            if (pair.Value != null)
                pair.Value.SetSelected(pair.Key == stage);

        // ステージカード：選択枠を出して、少し大きく
        foreach (var pair in cardUIByStage)
            if (pair.Value != null)
                pair.Value.SetSelected(pair.Key == stage);
    }

    // ★ 2026-11-26 ステージの番号（その大陸の中で何番目か。1 から。見つからなければ 0）
    public int StageNumber(StageData stage)
    {
        if (stage == null) return 0;
        foreach (ContinentData c in continents)
        {
            if (c == null || c.stages == null) continue;
            int i = c.stages.IndexOf(stage);
            if (i >= 0) return i + 1;
        }
        return 0;
    }

    // 初期表示するステージを決める
    // ⓪今挑戦中のステージ（行ける中で、まだクリアしていない最初のステージ。2026-11-26）
    // ①前回挑戦したステージ ②なければ一番進んでいる（クリア済みの先頭）
    // ③どちらもなければ最初のステージ
    StageData DetermineInitialStage(ContinentData continent)
    {
        foreach (StageData stage in continent.stages)
            if (stage != null && StageProgress.IsUnlocked(stage) && !StageProgress.IsCleared(stage))
                return stage;

        StageData refStage = GameManager.Instance != null
            ? GameManager.Instance.currentStageData : null;

        if (refStage != null && continent.stages.Contains(refStage))
            return refStage;

        StageData lastCleared = null;
        foreach (StageData stage in continent.stages)
            if (StageProgress.IsCleared(stage))
                lastCleared = stage;

        if (lastCleared != null) return lastCleared;

        return continent.stages.Count > 0 ? continent.stages[0] : null;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ★ 指定したステージの位置がビューポート中央に来るよう、
    //   地図コンテンツをパンする（にゃんこ大戦争風：地図そのものが動く）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void PanMapTo(StageData stage, bool animate)
    {
        if (mapContentRect == null || mapViewportRect == null || stage == null) return;

        Vector2 pointLocal = GetAnchoredPosition(mapContentRect, stage.mapPosition);

        Vector2 viewportSize = mapViewportRect.rect.size;
        Vector2 contentSize = mapContentRect.rect.size;
        Vector2 maxOffset = Vector2.Max((contentSize - viewportSize) * 0.5f, Vector2.zero);

        Vector2 targetPos = new Vector2(
            Mathf.Clamp(-pointLocal.x, -maxOffset.x, maxOffset.x),
            Mathf.Clamp(-pointLocal.y, -maxOffset.y, maxOffset.y));

        MapDrag drag = continentMapImage != null ? continentMapImage.GetComponent<MapDrag>() : null;
        if (drag != null) drag.Stop();   // ★ 2026-11-01 指で動かした後の滑りを止める
        if (animate)
        {
            if (panCoroutine != null) StopCoroutine(panCoroutine);
            panCoroutine = StartCoroutine(PanMapCoroutine(targetPos));
        }
        else
        {
            mapContentRect.anchoredPosition = targetPos;
        }
    }

    IEnumerator PanMapCoroutine(Vector2 targetPos)
    {
        Vector2 startPos = mapContentRect.anchoredPosition;
        float t = 0f;

        while (t < panDuration)
        {
            t += Time.deltaTime;
            float ratio = Mathf.Clamp01(t / panDuration);
            float eased = 1f - (1f - ratio) * (1f - ratio); // ease-out

            mapContentRect.anchoredPosition = Vector2.Lerp(startPos, targetPos, eased);
            yield return null;
        }

        mapContentRect.anchoredPosition = targetPos;
    }

    static Sprite CircleSprite() => GeneratedSprites.Circle;

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ★ ステージカード／マップマーカーがタップされた
    //
    // 1回目のタップ：そのステージを選択して、地図をそこまで移動させる
    // 2回目のタップ（既に選択中のステージ）：ステージ詳細を開く
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public void OnStageCardTapped(StageData stage)
    {
        if (EffectsPlaying) return;   // ★ 演出の最中は選べない
        if (stage == null) return;

        if (selectedStage == stage)
        {
            // 2回目：詳細を開く
            ShowStageDetail(stage);
            return;
        }

        // 1回目：選択を切り替えて、地図をそのステージまで移動させる（下の並びも、その紙を真ん中へ）
        selectedStage = stage;
        PanMapTo(stage, animate: true);
        ApplySelectionVisual(stage);
        StartCoroutine(CenterStripOn(stage, animate: true));
    }

    // ★ 2026-11-01 地図の印を押した：選んで地図を動かし、下の依頼書をそのステージまで送ってから、その紙を裏返して詳細を開く
    //   まだ行けないステージは何もしない
    public void OnMapMarkerTapped(StageData stage)
    {
        if (EffectsPlaying || stage == null || flipping) return;
        if (!StageProgress.IsUnlocked(stage)) return;
        selectedStage = stage;
        PanMapTo(stage, animate: true);
        ApplySelectionVisual(stage);
        if (stripCenterCoroutine != null) StopCoroutine(stripCenterCoroutine);
        stripCenterCoroutine = StartCoroutine(CenterThenOpen(stage));
    }

    IEnumerator CenterThenOpen(StageData stage)
    {
        yield return CenterStripOn(stage, animate: true);
        yield return new WaitForSecondsRealtime(0.05f);
        if (cardUIByStage.TryGetValue(stage, out StageCardUI card) && card != null) OpenStageFromCard(stage, card);
        else ShowStageDetail(stage);
    }

    // ★ 2026-11-01 指で地図を動かす（MapDrag から）。動かしている間は、自動で動かすのを止める
    public void DragMap(Vector2 delta)
    {
        if (mapContentRect == null || mapViewportRect == null) return;
        if (panCoroutine != null) { StopCoroutine(panCoroutine); panCoroutine = null; }
        Vector2 maxOffset = Vector2.Max((mapContentRect.rect.size - mapViewportRect.rect.size) * 0.5f, Vector2.zero);
        Vector2 p = mapContentRect.anchoredPosition + delta;
        mapContentRect.anchoredPosition = new Vector2(Mathf.Clamp(p.x, -maxOffset.x, maxOffset.x), Mathf.Clamp(p.y, -maxOffset.y, maxOffset.y));
    }

    public RectTransform MapViewport => mapViewportRect;

    // ★ 依頼書を押した：選んで地図を動かし、その紙が持ち上がりながら裏返って大きくなり、裏が詳細になる（2026-10-22）
    // ★ 2026-11-27 ホームの「出発」から：そのステージを選んで、詳細をすぐ開く（地図を挟まない）
    public void OpenDetailOf(StageData stage)
    {
        if (stage == null || !StageProgress.IsUnlocked(stage)) return;
        FocusStage(stage);
        if (EffectsPlaying) return;
        ShowStageDetail(stage);
    }

    public void OpenStageFromCard(StageData stage, StageCardUI card)
    {
        if (EffectsPlaying) return;   // ★ 演出の最中は開けない
        if (stage == null || flipping) return;
        selectedStage = stage;
        PanMapTo(stage, animate: true);
        ApplySelectionVisual(stage);
        ShowStageDetail(stage);   // ★ 2026-11-27 裏返す演出はやめた
    }

    bool flipping;
    StageCardUI openedFrom;
    Image detailDim;
    Vector2 detailHome;
    bool detailHomeSaved;

    // 紙の四隅をパネルの中の位置・大きさに直す
    static void RectIn(RectTransform target, RectTransform space, out Vector2 pos, out Vector2 size)
    {
        Vector3 world = target.TransformPoint(target.rect.center);
        Vector2 local = space.InverseTransformPoint(world);
        pos = local - space.rect.center;
        Vector3 ls = target.lossyScale, ps = space.lossyScale;
        size = new Vector2(target.rect.width * ls.x / ps.x, target.rect.height * ls.y / ps.y);
    }

    static float EaseOut(float t) => 1f - (1f - t) * (1f - t);
    static float EaseInOut(float t) => t * t * (3f - 2f * t);

    // 机の上を少し暗くして、詳細に目が行くように（押すと閉じる）
    void EnsureDim(RectTransform space)
    {
        if (detailDim != null) return;
        detailDim = UITheme.NewPanel(space, new Color(0.1f, 0.06f, 0.03f, 0f), "DetailDim", true);
        detailDim.sprite = null;
        detailDim.type = Image.Type.Simple;
        UITheme.Stretch(detailDim.rectTransform);
        Button b = detailDim.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.onClick.AddListener(OnCloseDetailButton);
    }

    // ★ 2026-10-23：裏返す途中に見える、依頼書の裏（UI/Docs/quest_back）。詳細の上に一番前で重ねる
    Image flipBack;
    Image FlipBackFace(RectTransform detail)
    {
        Sprite sp = UIArt.Get("Docs/quest_back");
        if (sp == null) return null;
        if (flipBack == null)
        {
            flipBack = UIArt.Icon(detail, sp, "FlipBack");
            flipBack.preserveAspect = false;
            UITheme.Stretch(flipBack.rectTransform);
        }
        flipBack.gameObject.SetActive(true);
        flipBack.transform.SetAsLastSibling();
        flipBack.color = Color.white;
        return flipBack;
    }

    System.Collections.IEnumerator FlipOpen(StageCardUI card)
    {
        RectTransform detail = (RectTransform)stageDetailPanel.transform;
        RectTransform space = (RectTransform)detail.parent;
        if (!detailHomeSaved) { detailHome = detail.anchoredPosition; detailHomeSaved = true; }
        if (card == null) { ShowStageDetail(selectedStage); yield break; }

        flipping = true;
        openedFrom = card;
        EnsureDim(space);
        detailDim.gameObject.SetActive(true);
        detailDim.transform.SetAsLastSibling();
        detail.SetAsLastSibling();   // ★ 世界地図・閉じるボタンより上に

        // 表：依頼書の写しを、元の紙の位置に重ねる（元の紙は隠す）
        RectIn((RectTransform)card.transform, space, out Vector2 startPos, out Vector2 startSize);
        GameObject ghostObj = Instantiate(card.gameObject, space);
        foreach (Selectable s in ghostObj.GetComponentsInChildren<Selectable>()) s.enabled = false;
        foreach (StageCardUI u in ghostObj.GetComponentsInChildren<StageCardUI>()) u.enabled = false;
        RectTransform ghost = (RectTransform)ghostObj.transform;
        ghost.anchorMin = ghost.anchorMax = ghost.pivot = new Vector2(0.5f, 0.5f);
        ghost.sizeDelta = startSize;
        ghost.anchoredPosition = startPos;
        ghost.localScale = Vector3.one;
        ghost.SetAsLastSibling();
        CanvasGroup cardGroup = card.GetComponent<CanvasGroup>();
        if (cardGroup == null) cardGroup = card.gameObject.AddComponent<CanvasGroup>();
        cardGroup.alpha = 0f;

        Vector2 endSize = detail.sizeDelta;
        Vector2 midPos = Vector2.Lerp(startPos, detailHome, 0.55f) + new Vector2(0f, 80f);
        float midScale = Mathf.Lerp(1f, endSize.y / Mathf.Max(1f, startSize.y), 0.45f);
        float startAngle = card.restAngle;

        // ① 持ち上げながら表を半分裏返す（横に縮む）
        const float half = 0.26f;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / half)
        {
            float e = EaseOut(t);
            ghost.anchoredPosition = Vector2.Lerp(startPos, midPos, e);
            float s = Mathf.Lerp(1f, midScale, e);
            ghost.localScale = new Vector3(s * Mathf.Cos(t * Mathf.PI * 0.5f), s, 1f);
            ghost.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(startAngle, 0f, e));
            detailDim.color = new Color(0.1f, 0.06f, 0.03f, 0.45f * e);
            yield return null;
        }
        Destroy(ghostObj);

        // ② 裏（詳細）が出てきて、大きく広がる。最初は依頼書の裏の絵で、広がりながら詳細に変わる
        stageDetailPanel.SetActive(true);
        Image back = FlipBackFace(detail);
        float fromScale = startSize.y * midScale / Mathf.Max(1f, endSize.y);
        const float rest = 0.32f;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / rest)
        {
            float e = EaseInOut(t);
            detail.anchoredPosition = Vector2.Lerp(midPos, detailHome, e);
            float s = Mathf.Lerp(fromScale, 1f, e);
            detail.localScale = new Vector3(s * Mathf.Sin(Mathf.Min(1f, t * 1.6f) * Mathf.PI * 0.5f), s, 1f);
            detailDim.color = new Color(0.1f, 0.06f, 0.03f, 0.45f + 0.15f * e);
            if (back != null) back.color = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01((t - 0.25f) / 0.5f));
            yield return null;
        }
        if (back != null) back.gameObject.SetActive(false);
        detail.anchoredPosition = detailHome;
        detail.localScale = Vector3.one;
        flipping = false;
    }

    // 閉じる：詳細が縮みながら裏返り、依頼書に戻って元の場所へ
    System.Collections.IEnumerator FlipClose()
    {
        RectTransform detail = (RectTransform)stageDetailPanel.transform;
        RectTransform space = (RectTransform)detail.parent;
        StageCardUI card = openedFrom;
        if (card == null || !card.gameObject.activeInHierarchy)
        {
            stageDetailPanel.SetActive(false);
            if (detailDim != null) detailDim.gameObject.SetActive(false);
            yield break;
        }
        flipping = true;
        RectIn((RectTransform)card.transform, space, out Vector2 endPos, out Vector2 endSize);
        Vector2 fullSize = detail.sizeDelta;
        Vector2 midPos = Vector2.Lerp(endPos, detailHome, 0.55f) + new Vector2(0f, 80f);
        float midScale = Mathf.Lerp(1f, fullSize.y / Mathf.Max(1f, endSize.y), 0.45f);
        float toScale = endSize.y * midScale / Mathf.Max(1f, fullSize.y);

        Image back = FlipBackFace(detail);
        const float half = 0.24f;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / half)
        {
            float e = EaseInOut(t);
            if (back != null) back.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t / 0.45f));
            detail.anchoredPosition = Vector2.Lerp(detailHome, midPos, e);
            float s = Mathf.Lerp(1f, toScale, e);
            detail.localScale = new Vector3(s * Mathf.Cos(t * Mathf.PI * 0.5f), s, 1f);
            if (detailDim != null) detailDim.color = new Color(0.1f, 0.06f, 0.03f, 0.6f * (1f - e));
            yield return null;
        }
        stageDetailPanel.SetActive(false);
        if (back != null) back.gameObject.SetActive(false);
        detail.localScale = Vector3.one;
        detail.anchoredPosition = detailHome;

        GameObject ghostObj = Instantiate(card.gameObject, space);
        foreach (Selectable s in ghostObj.GetComponentsInChildren<Selectable>()) s.enabled = false;
        foreach (StageCardUI u in ghostObj.GetComponentsInChildren<StageCardUI>()) u.enabled = false;
        CanvasGroup gg = ghostObj.GetComponent<CanvasGroup>();
        if (gg != null) gg.alpha = 1f;
        RectTransform ghost = (RectTransform)ghostObj.transform;
        ghost.anchorMin = ghost.anchorMax = ghost.pivot = new Vector2(0.5f, 0.5f);
        ghost.sizeDelta = endSize;
        ghost.SetAsLastSibling();
        float endAngle = card.transform.localEulerAngles.z;
        const float rest = 0.26f;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / rest)
        {
            float e = EaseOut(t);
            ghost.anchoredPosition = Vector2.Lerp(midPos, endPos, e);
            float s = Mathf.Lerp(midScale, 1f, e);
            ghost.localScale = new Vector3(s * Mathf.Sin(t * Mathf.PI * 0.5f), s, 1f);
            ghost.localRotation = Quaternion.Euler(0f, 0f, Mathf.LerpAngle(0f, endAngle, e));
            yield return null;
        }
        Destroy(ghostObj);
        CanvasGroup cg = card.GetComponent<CanvasGroup>();
        if (cg != null) cg.alpha = 1f;
        if (detailDim != null) detailDim.gameObject.SetActive(false);
        openedFrom = null;
        flipping = false;
    }

    // ステージ詳細を表示
    void ShowStageDetail(StageData stage)
    {
        // ★ 2026-11-27 依頼書を裏返す演出はやめた（道の札から、暗い幕の上へ下からすっと出す）
        if (stageDetailPanel == null) return;
        RectTransform detail = (RectTransform)stageDetailPanel.transform;
        bool wasOpen = stageDetailPanel.activeSelf;
        EnsureDim((RectTransform)detail.parent);
        detailDim.color = HomeKit.Dim;
        detailDim.gameObject.SetActive(true);
        detailDim.transform.SetAsLastSibling();
        detail.SetAsLastSibling();
        // ★ 中身づくりは StageDetailView に任せる（2026-11-28：先に組んでから滑らせる。組む時に紙の位置が変わるため）
        StageDetailView view =
            StageDetailView.Attach(stageDetailPanel, this);
        stageDetailPanel.SetActive(true);
        if (view != null) view.Show(stage);
        if (!wasOpen) UiFx.SlideIn(detail, new Vector2(0f, -90f), 0.2f);
    }

    // 出現敵リストを更新
    void RefreshEnemyList(StageData stage)
    {
        foreach (GameObject obj in enemyInfoList)
            Destroy(obj);
        enemyInfoList.Clear();

        foreach (EnemyAppearInfo enemy in stage.enemies)
        {
            if (enemyInfoPrefab == null) break;

            GameObject ui = Instantiate(
                enemyInfoPrefab, enemyListContent);

            EnemyInfoUI infoUI =
                ui.GetComponent<EnemyInfoUI>();
            if (infoUI != null)
                infoUI.Setup(enemy);

            enemyInfoList.Add(ui);
        }
    }

    // 詳細パネルを閉じる
    public void OnCloseDetailButton()
    {
        if (stageDetailPanel == null || flipping) return;
        if (openedFrom != null) { StartCoroutine(FlipClose()); return; }
        stageDetailPanel.SetActive(false);
        if (detailDim != null) detailDim.gameObject.SetActive(false);
    }

    // 挑戦ボタン
    public void OnChallengeButton()
    {
        if (EffectsPlaying) return;   // ★ 演出の最中は挑めない
        if (selectedStage == null) return;
        // ★ 2026-10-29：まだ行けないステージには挑めない（図鑑から選べてしまう不具合の、最後の守り）
        if (!StageProgress.IsUnlocked(selectedStage))
        {
            StoryUI.Ensure();
            StoryUI.Whisper("まだ行けない場所だ");
            return;
        }

        // ★ 選択したステージをGameManagerに保存
        if (GameManager.Instance != null)
            GameManager.Instance.currentStageData = selectedStage;
        HomeMenuView.NoteStageStart(selectedStage);   // ★ 2026-12-15 周回なら、ホームの「出発」は次も同じステージ

        Debug.Log($"ステージ挑戦：{selectedStage.stageName}");
        SceneManager.LoadScene(selectedStage.sceneName);
    }
}
