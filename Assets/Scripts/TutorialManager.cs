using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System;
using System.Collections;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ チュートリアル（初回のバトルで1度だけ表示する）
//
// ①武器の操作編：
//   ・武器は自動で戦うこと
//   ・画面を長押しすると武器が外へ広がること（実際に試してもらう）
//
// シーンに何も置かなくても動くよう、ゲーム起動時に自分で生成され、
// バトルシーン（StageScrollManagerがあるシーン）でのみ動く。
// 見終えたかどうかはTutorialProgressに記録され、セーブされる。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class TutorialManager : MonoBehaviour
{
    public const string WeaponControlId = "weapon_control";
    public const string ElementMatchupId = "element_matchup";

    // 長押しを続けてもらう時間（秒）
    const float HoldGoalSeconds = 1.5f;

    static TutorialManager instance;

    // いずれかのチュートリアルを再生中か（重なって出ないようにする）
    bool isRunning = false;

    Canvas canvas;
    GameObject dimmer;
    GameObject cardRoot;
    TextMeshProUGUI cardText;
    TextMeshProUGUI cardButtonLabel;
    GameObject bannerRoot;
    TextMeshProUGUI bannerText;
    Image holdGauge;

    TMP_FontAsset font;

    bool buttonPressed = false;
    bool skipped = false;
    bool pausedByTutorial = false;

    readonly Color headerColor = new Color(0.42f, 0.2f, 0.06f);
    readonly Color cardColor = new Color(1f, 0.96f, 0.85f);
    readonly Color textColor = new Color(0.25f, 0.14f, 0.06f);

    // ゲーム起動時に自動で作られる
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (instance != null) return;

        GameObject obj = new GameObject("TutorialManager_Auto");
        instance = obj.AddComponent<TutorialManager>();
        DontDestroyOnLoad(obj);

        SceneManager.sceneLoaded += instance.OnSceneLoaded;
        instance.TryStart();
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode) => TryStart();

    void TryStart()
    {
        StopAllCoroutines();

        // 前のシーンで止めたままになっていたら元に戻す
        if (pausedByTutorial)
        {
            pausedByTutorial = false;
            Time.timeScale = 1f;
        }

        skipped = false;
        buttonPressed = false;
        isRunning = false;

        if (canvas != null)
        {
            Destroy(canvas.gameObject);
            canvas = null;
        }

        StartCoroutine(TryStartRoutine());
    }

    IEnumerator TryStartRoutine()
    {
        // シーンの中身がそろうのを待つ
        yield return null;

        if (TutorialProgress.IsCompleted(WeaponControlId)) yield break;

        // バトルシーンでなければ何もしない
        if (FindObjectOfType<StageScrollManager>() == null) yield break;

        yield return StartCoroutine(RunWeaponControlTutorial());
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ①武器の操作編
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    IEnumerator RunWeaponControlTutorial()
    {
        isRunning = true;
        BuildUI();

        // 画面が動き出すのを少し待ってから始める
        yield return new WaitForSecondsRealtime(0.8f);

        SetPaused(true);

        yield return ShowCard(
            "武器はプレイヤーの周りを回り、\n敵を見つけると自動で攻撃します。",
            "つぎへ");
        if (skipped) { Finish(WeaponControlId); yield break; }

        yield return ShowCard(
            "あなたが操作できるのは武器の距離です。\n" +
            "画面を長押しすると、武器が外側へ広がります。",
            "やってみる");
        if (skipped) { Finish(WeaponControlId); yield break; }

        HideCard();
        SetPaused(false);

        yield return WaitForHold();
        if (skipped) { Finish(WeaponControlId); yield break; }

        SetPaused(true);

        yield return ShowCard(
            "広げると遠くの敵に届き、\n離すと近くを守れます。\n" +
            "場面に合わせて使い分けましょう。",
            "はじめる");

        Finish(WeaponControlId);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // ②属性・攻防の相性編
    //
    // 弾同士がぶつかった瞬間に呼ばれ、その場で何が起きたかを説明する
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public static void NotifyProjectileClash(CollisionResult result)
    {
        if (instance != null) instance.OnProjectileClash(result);
    }

    void OnProjectileClash(CollisionResult result)
    {
        if (isRunning) return;
        if (TutorialProgress.IsCompleted(ElementMatchupId)) return;

        // 武器の操作編を見てから出す
        if (!TutorialProgress.IsCompleted(WeaponControlId)) return;

        isRunning = true;
        StartCoroutine(RunElementMatchupTutorial(result));
    }

    IEnumerator RunElementMatchupTutorial(CollisionResult result)
    {
        BuildUI();
        SetPaused(true);

        string whatHappened = result == CollisionResult.Cancel
            ? "今、弾と弾がぶつかって\nお互いに打ち消し合いました。（相殺）"
            : "今、弾がぶつからずに\nすり抜けていきました。（貫通）";

        yield return ShowCard(whatHappened, "つぎへ");
        if (skipped) { Finish(ElementMatchupId); yield break; }

        yield return ShowCard(
            "武器には「攻」と「防」があります。\n" +
            "敵の弾を受け止められるのは\n「防」の武器の弾だけです。",
            "つぎへ");
        if (skipped) { Finish(ElementMatchupId); yield break; }

        yield return ShowCard(
            "さらに属性の相性があります。\n\n" +
            "・物理の防 → 物理の弾を受け止める\n" +
            "・魔法の防 → 魔法の弾を受け止める\n" +
            "・血の防 → すべての弾を受け止める",
            "つぎへ");
        if (skipped) { Finish(ElementMatchupId); yield break; }

        yield return ShowCard(
            "相性が合わない弾は、受け止められず\nすり抜けてしまいます。\n" +
            "とくに血の攻撃は、血の防以外を\nすべて貫通します。\n\n" +
            "装備の属性と攻防を考えて編成しましょう。",
            "はじめる");

        Finish(ElementMatchupId);
    }

    // 長押しを試してもらう
    IEnumerator WaitForHold()
    {
        bannerRoot.SetActive(true);
        holdGauge.fillAmount = 0f;

        float held = 0f;
        while (held < HoldGoalSeconds && !skipped)
        {
            if (IsHolding()) held += Time.unscaledDeltaTime;
            else held = Mathf.Max(0f, held - Time.unscaledDeltaTime * 0.5f);

            holdGauge.fillAmount = Mathf.Clamp01(held / HoldGoalSeconds);
            bannerText.text = held > 0f
                ? "そのまま長押し！　武器が広がっています"
                : "画面を長押ししてみましょう";

            yield return null;
        }

        bannerRoot.SetActive(false);
    }

    static bool IsHolding()
    {
        if (Input.touchCount > 0)
        {
            TouchPhase phase = Input.GetTouch(0).phase;
            return phase == TouchPhase.Stationary || phase == TouchPhase.Moved ||
                   phase == TouchPhase.Began;
        }
        return Input.GetMouseButton(0);
    }

    // カードを1枚表示して、ボタンが押されるまで待つ
    IEnumerator ShowCard(string message, string buttonLabel)
    {
        dimmer.SetActive(true);
        cardRoot.SetActive(true);
        cardText.text = message;
        cardButtonLabel.text = buttonLabel;

        buttonPressed = false;
        while (!buttonPressed && !skipped)
            yield return null;
    }

    void HideCard()
    {
        dimmer.SetActive(false);
        cardRoot.SetActive(false);
    }

    void Finish(string tutorialId)
    {
        TutorialProgress.MarkCompleted(tutorialId);
        if (SaveManager.Instance != null)
            SaveManager.Instance.Save();

        SetPaused(false);

        if (canvas != null) Destroy(canvas.gameObject);
        canvas = null;
        isRunning = false;
    }

    void SetPaused(bool pause)
    {
        if (pause)
        {
            if (pausedByTutorial) return;
            pausedByTutorial = true;
            Time.timeScale = 0f;
        }
        else
        {
            if (!pausedByTutorial) return;
            pausedByTutorial = false;
            Time.timeScale = 1f;
        }
    }

    // 途中でシーンが変わった場合などに、時間が止まったままにならないようにする
    void OnDestroy()
    {
        if (pausedByTutorial) Time.timeScale = 1f;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 画面の組み立て
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void BuildUI()
    {
        // ★ 日本語が表示できるフォントを使う
        //   （シーンから適当に拾うと英語専用フォントを掴んで文字化けする）
        font = GameFonts.Japanese;

        GameObject canvasObj = new GameObject("TutorialCanvas");
        canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500; // 他のUIより手前に出す

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1000f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();

        RectTransform root = (RectTransform)canvasObj.transform;

        // 背景を暗くする膜（カード表示中だけ出す）
        Image dim = CreateImage(root, new Color(0f, 0f, 0f, 0.6f));
        Stretch(dim.rectTransform, 0f, 0f, 0f, 0f);
        dim.raycastTarget = true; // カード表示中は後ろを触れないようにする
        dimmer = dim.gameObject;
        dimmer.SetActive(false);

        // 説明カード（画面下）
        Image card = CreateImage(root, cardColor);
        card.sprite = GeneratedSprites.RoundedRect;
        card.type = Image.Type.Sliced;
        RectTransform cardRect = card.rectTransform;
        cardRect.anchorMin = new Vector2(0f, 0f);
        cardRect.anchorMax = new Vector2(1f, 0f);
        cardRect.pivot = new Vector2(0.5f, 0f);
        cardRect.anchoredPosition = new Vector2(0f, 200f);
        cardRect.sizeDelta = new Vector2(-80f, 540f);
        cardRoot = card.gameObject;

        // ★ 文章が長いと文字がボタンにかぶさっていたので、
        //   枠を高くし、入りきらない時は文字が自動で縮むようにする
        cardText = CreateText(cardRect, "", 38f, textColor, TextAlignmentOptions.Center);
        Stretch(cardText.rectTransform, 40f, 166f, 40f, 36f);
        cardText.enableAutoSizing = true;
        cardText.fontSizeMin = 24f;
        cardText.fontSizeMax = 38f;

        Button next = CreateButton(cardRect, "つぎへ", () => buttonPressed = true,
            headerColor, Color.white);
        RectTransform nextRect = (RectTransform)next.transform;
        nextRect.anchorMin = new Vector2(0.5f, 0f);
        nextRect.anchorMax = new Vector2(0.5f, 0f);
        nextRect.pivot = new Vector2(0.5f, 0f);
        nextRect.anchoredPosition = new Vector2(0f, 42f);
        nextRect.sizeDelta = new Vector2(400f, 100f);
        cardButtonLabel = next.GetComponentInChildren<TextMeshProUGUI>();

        // スキップ（いつでも押せる）
        Button skip = CreateButton(root, "スキップ", () => skipped = true,
            new Color(0f, 0f, 0f, 0.5f), Color.white);
        RectTransform skipRect = (RectTransform)skip.transform;
        skipRect.anchorMin = new Vector2(1f, 1f);
        skipRect.anchorMax = new Vector2(1f, 1f);
        skipRect.pivot = new Vector2(1f, 1f);
        skipRect.anchoredPosition = new Vector2(-30f, -30f);
        skipRect.sizeDelta = new Vector2(200f, 80f);

        // 長押しを促す帯（画面上）
        Image banner = CreateImage(root, new Color(0f, 0f, 0f, 0.65f));
        banner.sprite = GeneratedSprites.RoundedRect;
        banner.type = Image.Type.Sliced;
        RectTransform bannerRect = banner.rectTransform;
        bannerRect.anchorMin = new Vector2(0f, 1f);
        bannerRect.anchorMax = new Vector2(1f, 1f);
        bannerRect.pivot = new Vector2(0.5f, 1f);
        bannerRect.anchoredPosition = new Vector2(0f, -140f);
        bannerRect.sizeDelta = new Vector2(-80f, 180f);
        banner.raycastTarget = false; // 帯ごしに画面を長押しできるようにする
        bannerRoot = banner.gameObject;

        bannerText = CreateText(bannerRect, "", 34f, Color.white, TextAlignmentOptions.Center);
        Stretch(bannerText.rectTransform, 24f, 64f, 24f, 14f);
        bannerText.enableAutoSizing = true;
        bannerText.fontSizeMin = 22f;
        bannerText.fontSizeMax = 34f;

        Image gaugeBg = CreateImage(bannerRect, new Color(1f, 1f, 1f, 0.25f));
        gaugeBg.sprite = GeneratedSprites.RoundedRect;
        gaugeBg.type = Image.Type.Sliced;
        RectTransform gaugeBgRect = gaugeBg.rectTransform;
        gaugeBgRect.anchorMin = new Vector2(0f, 0f);
        gaugeBgRect.anchorMax = new Vector2(1f, 0f);
        gaugeBgRect.pivot = new Vector2(0.5f, 0f);
        gaugeBgRect.anchoredPosition = new Vector2(0f, 24f);
        gaugeBgRect.sizeDelta = new Vector2(-48f, 24f);

        holdGauge = CreateImage(gaugeBgRect, new Color(1f, 0.82f, 0.25f));
        holdGauge.sprite = GeneratedSprites.RoundedRect;
        holdGauge.type = Image.Type.Filled;
        holdGauge.fillMethod = Image.FillMethod.Horizontal;
        holdGauge.fillAmount = 0f;
        Stretch(holdGauge.rectTransform, 0f, 0f, 0f, 0f);

        bannerRoot.SetActive(false);
    }

    // ─── UI部品 ───
    static void Stretch(RectTransform rt, float left, float bottom, float right, float top)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
    }

    static Image CreateImage(Transform parent, Color color)
    {
        GameObject obj = new GameObject("Image", typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        Image img = obj.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    TextMeshProUGUI CreateText(Transform parent, string text, float size, Color color,
                               TextAlignmentOptions align)
    {
        GameObject obj = new GameObject("Text", typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        TextMeshProUGUI t = obj.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        return t;
    }

    Button CreateButton(Transform parent, string label, Action onClick,
                        Color bgColor, Color labelColor)
    {
        GameObject obj = new GameObject("Button", typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        Image bg = obj.AddComponent<Image>();
        bg.sprite = GeneratedSprites.RoundedRect;
        bg.type = Image.Type.Sliced;
        bg.color = bgColor;

        Button button = obj.AddComponent<Button>();
        button.targetGraphic = bg;
        button.onClick.AddListener(() => onClick());

        TextMeshProUGUI t = CreateText((RectTransform)obj.transform, label, 34f,
            labelColor, TextAlignmentOptions.Center);
        Stretch(t.rectTransform, 0f, 0f, 0f, 0f);

        return button;
    }
}
