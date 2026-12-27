using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 戦闘中の物語の文言（docs/STORY_IMPL.md §5-1）
//
//   魔王の知覚：画面上部に小さく流れる無機質なログ（「脅威B 魔術師 接近」「武器を奪取」）
//   本能の囁き：画面中央に大きく、ゆっくり消える片言（今は使っていない。0章の演出で使う予定）
//   操作ヒント：暗紫の細線の枠＋淡い発光。対象の周りで一度だけ脈動し、成功したら消す（「長押し」「タップ」）
//   倒す直前のセリフ：敵の頭上の小さな吹き出し
// 操作ヒントの見た目・文体は、知覚の状態に関係なく最後まで変えない（壊れるのは知覚の側だけ）。
// 戦闘シーンで最初に使われた時に、専用のキャンバスごと自動で作られる（シーンを離れると消える）。
// このキャンバスはタップを受け取らない（戦闘の操作の邪魔をしない）。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class StoryUI : MonoBehaviour
{
    static StoryUI instance;

    // 文言の色
    static readonly Color PerceptionColor = new Color(0.78f, 0.74f, 0.86f, 1f);   // 知覚：くすんだ白紫
    static readonly Color WhisperColor = new Color(0.86f, 0.74f, 1f, 1f);         // 本能：淡い紫
    static readonly Color GuideTextColor = new Color(0.97f, 0.93f, 1f, 1f);      // ★ 2026-10-28 案内の文字：明るく（紫の上で読みやすく）
    static readonly Color HintFrameColor = new Color(0.55f, 0.35f, 0.85f, 1f);    // 操作ヒント：暗紫の線
    static readonly Color HintFillColor = new Color(0.07f, 0.04f, 0.12f, 0.82f);
    // ★ 薄紫の文字が背景に紛れて読みにくいので、文字の後ろに敷く薄い黒（案内・囁き・ログ）
    static readonly Color TextBackColor = new Color(0f, 0f, 0f, 0.55f);
    static readonly Vector2 GuideBackPadding = new Vector2(96f, 44f);   // ★ 2026-10-28：ひと回り大きく
    static readonly Vector2 WhisperBackPadding = new Vector2(80f, 24f);
    const float LogBackPadding = 24f;

    const int MaxLogLines = 4;
    const float LogLifetime = 2.4f;   // ★ 2026-11-22 強弱：ログは脇役。小さく・薄く・短く（以前は 30px・3 秒）
    const float LogFont = 23f, LogLineH = 32f, LogAlpha = 0.72f;
    const float LogMergeTime = 0.8f;   // この時間内に同じ文言が来たら「×n」にまとめる

    public RectTransform Root { get; private set; }
    Canvas canvas;

    class LogLine
    {
        public TextMeshProUGUI text;
        public Image back;
        public string message;
        public int count;
        public float time;
    }
    readonly List<LogLine> logLines = new List<LogLine>();
    RectTransform logRoot;

    TextMeshProUGUI whisperText;
    Image whisperBack;
    float whisperTime = -1f;
    const float WhisperIn = 0.4f, WhisperHold = 1.2f, WhisperOut = 1.0f;

    readonly HashSet<string> announcedEnemies = new HashSet<string>();

    // ━━━ 作る ━━━
    public static StoryUI Ensure()
    {
        if (instance != null) return instance;

        GameObject obj = new GameObject("StoryUI");
        instance = obj.AddComponent<StoryUI>();
        instance.Build();
        obj.AddComponent<EnemyTapDetail>();
        return instance;
    }

    void Build()
    {
        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 400;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        // ★ どんな形の画面でも、基準の大きさを画面の中に収める（縦長の iPhone で左右が見切れない）
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        Root = (RectTransform)transform;

        // 知覚のログ：画面上部の左
        logRoot = UITheme.NewRect("PerceptionLog", Root);
        logRoot.anchorMin = logRoot.anchorMax = new Vector2(0f, 1f);
        logRoot.pivot = new Vector2(0f, 1f);
        logRoot.anchoredPosition = new Vector2(28f, -190f);
        logRoot.sizeDelta = new Vector2(760f, 200f);

        // 本能の囁き：画面中央（後ろに薄い黒を敷く）
        whisperBack = NewTextBack(Root, "InstinctWhisperBack");
        whisperBack.rectTransform.anchorMin = whisperBack.rectTransform.anchorMax = new Vector2(0.5f, 0.58f);
        whisperBack.gameObject.SetActive(false);
        whisperText = UITheme.NewText(Root, "", 110f, WhisperColor, TextAlignmentOptions.Center, "InstinctWhisper");
        RectTransform w = whisperText.rectTransform;
        w.anchorMin = w.anchorMax = new Vector2(0.5f, 0.58f);
        w.sizeDelta = new Vector2(1000f, 200f);
        whisperText.characterSpacing = 12f;
        whisperText.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    // ━━━ 魔王の知覚：ログ ━━━
    // ★ 2026-12-07 その部品を描いているキャンバスのカメラ（重ねて描く＝null）。画面の点から部品の中の位置へ直す時に使う
    //   （前は null 決め打ちで、カメラで描くキャンバスに置いた時に位置がずれた）
    public static Camera CamOf(Transform t)
    {
        Canvas c = t != null ? t.GetComponentInParent<Canvas>() : null;
        if (c != null) c = c.rootCanvas;
        return c != null && c.renderMode != RenderMode.ScreenSpaceOverlay ? c.worldCamera : null;
    }

    public static void Log(string message)
    {
        if (string.IsNullOrEmpty(message)) return;
        Ensure().AddLog(message);
    }

    void AddLog(string message)
    {
        // 直前と同じ文言が続いたら、新しい行を足さずに「×n」でまとめる
        if (logLines.Count > 0)
        {
            LogLine last = logLines[logLines.Count - 1];
            if (last.message == message && Time.unscaledTime - last.time < LogMergeTime)
            {
                last.count++;
                last.time = Time.unscaledTime;
                last.text.text = $"＞ {message}　×{last.count}";
                FitLogBack(last);
                return;
            }
        }

        Image back = NewTextBack(logRoot, "LogLineBack");
        RectTransform br = back.rectTransform;
        br.anchorMin = br.anchorMax = new Vector2(0f, 1f);
        br.pivot = new Vector2(0f, 1f);

        TextMeshProUGUI text = UITheme.NewText(logRoot, $"＞ {message}", LogFont, PerceptionColor,
            TextAlignmentOptions.Left, "LogLine");
        RectTransform rt = text.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.sizeDelta = new Vector2(760f, LogLineH);

        LogLine line = new LogLine { text = text, back = back, message = message, count = 1, time = Time.unscaledTime };
        FitLogBack(line);
        logLines.Add(line);
        while (logLines.Count > MaxLogLines)
        {
            DestroyLogLine(logLines[0]);
            logLines.RemoveAt(0);
        }
    }

    // ログの行の後ろの黒：文字の長さに合わせる（左に少しはみ出させる）
    void FitLogBack(LogLine line)
    {
        float width = Mathf.Min(line.text.GetPreferredValues(line.text.text).x, 760f);
        line.back.rectTransform.sizeDelta = new Vector2(width + LogBackPadding, LogLineH - 2f);
    }

    static void DestroyLogLine(LogLine line)
    {
        Destroy(line.text.gameObject);
        if (line.back != null) Destroy(line.back.gameObject);
    }

    // ★ 2026-10-28：案内の枠の後ろに、ゆっくり明滅する紫の光（目に留まるように）
    static void AddPurpleGlow(RectTransform frame, float spread)
    {
        // 枠より後ろに描くため、枠と同じ親に、枠のすぐ前の順で置く（位置と大きさは枠に合わせ続ける）
        Image glow = UITheme.NewPanel(frame.parent, new Color(HintFrameColor.r, HintFrameColor.g, HintFrameColor.b, 0.5f), "PurpleGlow");
        glow.sprite = StolenLoot.GlowSprite();
        glow.type = Image.Type.Simple;
        glow.raycastTarget = false;
        glow.transform.SetSiblingIndex(frame.GetSiblingIndex());
        TutorialGlowPulse pulse = glow.gameObject.AddComponent<TutorialGlowPulse>();
        pulse.follow = frame;
        pulse.spread = spread;
        pulse.LateUpdate();
    }

    // 文字の後ろに敷く、薄い黒の角丸
    static Image NewTextBack(Transform parent, string name)
    {
        Image back = UITheme.NewPanel(parent, TextBackColor, name);
        back.raycastTarget = false;
        return back;
    }

    // 文字の大きさ（改行を含む）に余白を足した大きさ
    static Vector2 BackSize(TextMeshProUGUI label, float maxWidth, Vector2 padding)
    {
        Vector2 size = label.GetPreferredValues(label.text, maxWidth, 0f);
        return new Vector2(Mathf.Min(size.x, maxWidth) + padding.x, size.y + padding.y);
    }

    // ━━━ 本能の囁き ━━━
    public static void Whisper(string message)
    {
        if (string.IsNullOrEmpty(message)) return;
        StoryUI ui = Ensure();
        ui.whisperText.text = message;
        ui.whisperText.gameObject.SetActive(true);
        ui.whisperBack.rectTransform.sizeDelta = BackSize(ui.whisperText, 1000f, WhisperBackPadding);
        ui.whisperBack.gameObject.SetActive(true);
        ui.whisperTime = Time.unscaledTime;
    }

    void Update()
    {
        float now = Time.unscaledTime;

        // ログ：古い順に下へ並べ、時間が経ったら薄れて消える
        for (int i = logLines.Count - 1; i >= 0; i--)
        {
            LogLine line = logLines[i];
            float age = now - line.time;
            if (age > LogLifetime)
            {
                DestroyLogLine(line);
                logLines.RemoveAt(i);
                continue;
            }
            float fadeIn = Mathf.Clamp01(age / 0.15f);
            float fadeOut = 1f - Mathf.Clamp01((age - (LogLifetime - 0.6f)) / 0.6f);
            Color c = PerceptionColor;
            c.a = fadeIn * fadeOut * LogAlpha;
            line.text.color = c;
            line.back.color = new Color(TextBackColor.r, TextBackColor.g, TextBackColor.b, TextBackColor.a * c.a * 0.7f);
        }
        for (int i = 0; i < logLines.Count; i++)
        {
            logLines[i].text.rectTransform.anchoredPosition = new Vector2(0f, -i * (LogLineH + 2f));
            logLines[i].back.rectTransform.anchoredPosition = new Vector2(-LogBackPadding / 2f, -i * (LogLineH + 2f));
        }

        // 囁き：ゆっくり現れて、少し留まり、ゆっくり消える
        if (whisperTime >= 0f)
        {
            float t = now - whisperTime;
            float a = t < WhisperIn ? t / WhisperIn
                : t < WhisperIn + WhisperHold ? 1f
                : 1f - (t - WhisperIn - WhisperHold) / WhisperOut;
            Color c = WhisperColor;
            c.a = Mathf.Clamp01(a);
            whisperText.color = c;
            whisperText.rectTransform.localScale = Vector3.one * (1f + 0.04f * Mathf.Clamp01(t / 2f));
            whisperBack.color = new Color(TextBackColor.r, TextBackColor.g, TextBackColor.b, TextBackColor.a * c.a);
            whisperBack.rectTransform.localScale = whisperText.rectTransform.localScale;
            if (a <= 0f)
            {
                whisperText.gameObject.SetActive(false);
                whisperBack.gameObject.SetActive(false);
                whisperTime = -1f;
            }
        }
    }

    // ━━━ 戦闘の出来事から、知覚の文言を出す ━━━

    // 敵が画面に入った：クラスC以上を、そのステージで種類ごとに一度だけ（チュートリアルだけ）
    public static void OnEnemyAppear(EnemyController enemy)
    {
        if (!StoryProgress.IsTutorialStage) return;
        if (enemy == null || enemy.profile == null) return;
        bool showC = enemy.profile.enemyClass == EnemyClass.C;   // チュートリアルでは見回り兵（C）も知らせる
        if (Threat.Rank(enemy.profile.enemyClass) < 2 && !showC) return;   // C・D（SSS を足したので数字で比べない）

        StoryUI ui = Ensure();
        string id = EncyclopediaDatabase.GetEnemyId(enemy.gameObject);
        if (!ui.announcedEnemies.Add(id)) return;

        Log($"{DisplayName(enemy)} 接近");
    }

    // 敵を倒した：知覚の状態で文言が変わる
    //   正常・予兆：何も出さない
    //   崩壊後    ：名もなき民は「名もなき民　◯◯人」、図鑑Lv4 は名前・所属・故郷、それ以外は「◯◯を排除」
    public static void OnEnemyKilled(EnemyController enemy)
    {
        if (enemy == null) return;
        EnemyProfile p = enemy.profile;
        // ★「脅威を排除」は出さない（2026-10-15。別の演出にする）
        if (p == null || StoryProgress.CurrentStagePerception != PerceptionState.Broken) return;

        int kills = EncyclopediaProgress.GetKills(EncyclopediaDatabase.GetEnemyId(enemy.gameObject));
        if (p.IsNameless)
        {
            Log($"名もなき民　{TotalNamelessKills()}人");
            return;
        }
        if (StoryText.GetLevel(p, kills) >= 4 && !string.IsNullOrEmpty(p.trueName))
        {
            Log($"{p.trueName}　{p.affiliation}／{p.hometown}");
            return;
        }
        Log($"{DisplayName(enemy)}を排除");
    }

    // 武器・能力を奪った：知覚のログ
    public static void OnSteal(StealResult steal)
    {
        if (steal == null) return;
        if (!Chapter0.IsPlaying) Log($"{steal.TypeLabel}を奪取");   // ★ 2026-12-26 0 章は「弓を奪取」の札だけ（Chapter0Tutorial.OnStolen）
        BattleEvents.RaiseStolen(steal);
        // ★ 奪った時の「もっと」は出さない（2026-10-15。別の演出にする）
    }

    static string DisplayName(EnemyController enemy)
    {
        string id = EncyclopediaDatabase.GetEnemyId(enemy.gameObject);
        string fallback = enemy.encyclopedia != null && !string.IsNullOrEmpty(enemy.encyclopedia.displayName)
            ? enemy.encyclopedia.displayName : id;
        return StoryText.GetDisplayName(enemy.profile, fallback, EncyclopediaProgress.GetKills(id));
    }

    // 名もなき民の累計（図鑑と同じく、まとめた敵の合計）
    static int TotalNamelessKills()
    {
        // 戦闘中は図鑑の集計がまだ無いことがあるので、必要な時に一度だけ集計する
        if (EncyclopediaDatabase.Enemies.Count == 0) EncyclopediaDatabase.Build();
        EncyclopediaDatabase.EnemyEntry e = EncyclopediaDatabase.GetEnemy(EncyclopediaDatabase.NamelessId);
        return e != null ? EncyclopediaDatabase.GetKills(e) : 0;
    }

    // ━━━ 倒す直前のセリフ：敵の頭上の小さな吹き出し ━━━
    public static void ShowDyingLine(Transform enemy, string text) => ShowDyingLine(enemy, text, 0f, 1.4f);
    public static void ShowDyingLine(Transform enemy, string text, float delay, float lifetime, float height = 0.9f)
    {
        if (enemy == null || string.IsNullOrEmpty(text)) return;
        StoryUI ui = Ensure();

        Image bubble = UITheme.NewPanel(ui.Root, new Color(0.05f, 0.04f, 0.08f, 0.85f), "DyingLine");
        TextMeshProUGUI label = UITheme.NewText(bubble.rectTransform, text, 30f, new Color(0.92f, 0.9f, 0.96f),
            TextAlignmentOptions.Center);
        UITheme.Stretch(label.rectTransform, 14f, 6f, 14f, 6f);
        bubble.rectTransform.sizeDelta = new Vector2(Mathf.Clamp(label.preferredWidth + 40f, 120f, 640f), 60f);

        WorldFollower follower = bubble.gameObject.AddComponent<WorldFollower>();
        follower.Init(enemy, new Vector3(0f, height, 0f), lifetime, delay);
    }

    // ━━━ 知らせ（2026-11-15）：体言止めの 1 行。押さなくても数秒で消える。時間は止めない ━━━
    //   戦闘中の知らせは Log（左上）。ここはホームなど、ログの無い画面の中央に出す物
    static GameObject noticeNow;
    static float noticeUntil;
    public static void Notice(string text, float viewportY = 0.66f, float lifetime = 2.6f)
    {
        if (string.IsNullOrEmpty(text)) return;
        StoryUI ui = Ensure();
        ui.StartCoroutine(ui.NoticeRoutine(text, viewportY, lifetime));
    }

    System.Collections.IEnumerator NoticeRoutine(string text, float viewportY, float lifetime)
    {
        // 前の知らせが出ている間は待つ（続けて呼ぶと、順に 1 つずつ出る）
        float wait = Mathf.Max(0f, noticeUntil - Time.unscaledTime);
        noticeUntil = Time.unscaledTime + wait + lifetime * 0.7f;
        if (wait > 0f) yield return new WaitForSecondsRealtime(wait);
        if (noticeNow != null) Destroy(noticeNow);

        Image back = NewTextBack(Root, "Notice");
        back.color = new Color(0.04f, 0.03f, 0.07f, 0.82f);
        RectTransform rt = back.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, viewportY);
        TextMeshProUGUI label = UITheme.NewText(rt, $"＞ {text}", 40f, PerceptionColor, TextAlignmentOptions.Center, "NoticeText");
        UITheme.Stretch(label.rectTransform);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        rt.sizeDelta = new Vector2(Mathf.Clamp(label.GetPreferredValues(label.text).x + 72f, 240f, 1000f), 72f);
        BattleBoard(back, label, text);
        CanvasGroup group = back.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        noticeNow = back.gameObject;
        for (float t = 0f; t < lifetime && group != null; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Clamp01(t / 0.2f) * (1f - Mathf.Clamp01((t - (lifetime - 0.4f)) / 0.4f));
            yield return null;
        }
        if (group != null) Destroy(group.gameObject);
    }

    // ★ 2026-12-26 戦闘の中の知らせは、ほかの部品と同じ木の札に載せる
    static void BattleBoard(Image back, TextMeshProUGUI label, string text)
    {
        if (PlayerController.Current == null) return;
        RectTransform rt = back.rectTransform;
        int w = Mathf.CeilToInt((label.GetPreferredValues(text).x + 56f) / BattleSkin.Dot), h = Mathf.RoundToInt(rt.sizeDelta.y / BattleSkin.Dot);
        back.gameObject.AddComponent<PaperSkinned>();
        back.sprite = BattleSkin.Board(w, h); back.type = Image.Type.Simple; back.color = Color.white;
        rt.sizeDelta = new Vector2(w, h) * BattleSkin.Dot;
        label.text = text; label.color = BattleSkin.Text;
    }

    // 敵・盾などの横に出す知らせ（頭の上の小さな吹き出しと同じ形。自動で消える）
    public static void NoticeAt(Transform target, string text, float lifetime = 2.2f)
        => NoticeAt(target, text, new Vector3(0f, 0.9f, 0f), lifetime);
    public static void NoticeAt(Transform target, string text, Vector3 worldOffset, float lifetime)
    {
        if (target == null || string.IsNullOrEmpty(text)) return;
        StoryUI ui = Ensure();
        Image bubble = UITheme.NewPanel(ui.Root, new Color(0.05f, 0.04f, 0.08f, 0.88f), "NoticeAt");
        bubble.raycastTarget = false;
        TextMeshProUGUI label = UITheme.NewText(bubble.rectTransform, text, 32f, PerceptionColor, TextAlignmentOptions.Center);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        UITheme.Stretch(label.rectTransform, 14f, 6f, 14f, 6f);
        bubble.rectTransform.sizeDelta = new Vector2(Mathf.Clamp(label.GetPreferredValues(text).x + 48f, 120f, 760f), 62f);
        BattleBoard(bubble, label, text);
        WorldFollower follower = bubble.gameObject.AddComponent<WorldFollower>();
        follower.Init(target, worldOffset, lifetime, 0f);
    }

    // ━━━ 操作ヒント ━━━
    // target：ヒントを出す対象（ワールドの物）。null なら画面上の位置 viewportPos に出す
    // UIの部品（ボタン・カード）の上に操作ヒントを出す
    public static HintHandle ShowHintOnUI(string text, RectTransform target, bool avoidPointer = false)
    {
        HintHandle handle = ShowHint(text, null, new Vector2(0.5f, 0.5f));
        handle.avoidPointer = avoidPointer;
        handle.InitOnUI(target);
        return handle;
    }

    // ━━━ 説明カード：画面中央の短い説明。タップで閉じる（開いている間は時間がほぼ止まる）━━━
    //   onClosed：閉じた時に呼ぶ
    public static void ShowCard(string title, string body, System.Action onClosed = null)
        => ShowCard(title, body, null, onClosed);

    // icon：説明する物の絵（武器・スキル）。枠の左に丸い額で出す
    public static void ShowCard(string title, string body, Sprite icon, System.Action onClosed)
    {
        StoryUI ui = Ensure();
        ui.StartCoroutine(ui.CardRoutine(title, body, icon, onClosed));
    }

    // ★ 2026-10-23：チュートリアルの案内の素材（UI/Tutorial）。無ければ以前のコードで描いた枠
    static Sprite Art(string name) => UIArt.Get("Tutorial/" + name);

    System.Collections.IEnumerator CardRoutine(string title, string body, Sprite icon, System.Action onClosed)
    {
        // 時間をほぼ止める（タップ詳細・スキル選択と同じ仕組み）
        object owner = new object();
        SlowMotion.Request(owner, 0.05f);

        // 画面を少し暗くして、文字に集中できるようにする
        Image dim = UITheme.NewPanel(Root, new Color(0f, 0f, 0f, 0.55f), "CardDim");
        dim.sprite = null;
        dim.type = Image.Type.Simple;
        UITheme.Stretch(dim.rectTransform);

        Image panel = UITheme.NewPanel(dim.rectTransform, HintFillColor, "Card");
        RectTransform rt = panel.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.55f);
        rt.sizeDelta = new Vector2(1000f, 600f);   // ★ 2026-10-28：ひと回り大きく（文字も大きく）
        Sprite panelArt = Art("panel");
        if (panelArt != null)
        {
            panel.sprite = panelArt; panel.type = Image.Type.Sliced; panel.pixelsPerUnitMultiplier = 0.22f; panel.color = Color.white;
        }
        else
        {
            Outline line = panel.gameObject.AddComponent<Outline>();
            line.effectColor = HintFrameColor;
            line.effectDistance = new Vector2(2f, -2f);
        }
        AddPurpleGlow(rt, 70f);

        float textLeft = 60f;
        if (icon != null)
        {
            // 説明する物の絵：左に丸い額
            Image ringImg = UIArt.Icon(rt, Art("icon_ring") != null ? Art("icon_ring") : StolenLoot.GlowSprite(), "IconRing");
            RectTransform rr = ringImg.rectTransform;
            rr.anchorMin = rr.anchorMax = new Vector2(0f, 0.5f);
            rr.pivot = new Vector2(0f, 0.5f);
            rr.anchoredPosition = new Vector2(56f, 0f);
            rr.sizeDelta = new Vector2(230f, 230f);
            Image ic = UIArt.Icon(rr, icon, "Icon");
            UITheme.Inset(ic.rectTransform, 36f, 36f, 36f, 36f);
            IconTilt.Attach(ic);
            ic.transform.SetAsFirstSibling();
            textLeft = 310f;
        }

        TextMeshProUGUI titleText = UITheme.NewText(rt, title, 60f, GuideTextColor, TextAlignmentOptions.Center, "Title");
        titleText.fontStyle = FontStyles.Bold;
        titleText.outlineWidth = 0.2f;
        titleText.outlineColor = new Color(0.05f, 0.03f, 0.08f, 1f);
        UITheme.PlaceTopStretch(titleText.rectTransform, 60f, 56f, 80f);
        titleText.rectTransform.offsetMin = new Vector2(textLeft, titleText.rectTransform.offsetMin.y);
        TextMeshProUGUI bodyText = UITheme.NewText(rt, body, 42f, new Color(0.97f, 0.95f, 1f), TextAlignmentOptions.Center, "Body");
        bodyText.enableAutoSizing = true; bodyText.fontSizeMin = 28f; bodyText.fontSizeMax = 42f;
        UITheme.Inset(bodyText.rectTransform, textLeft, 150f, 60f, 130f);
        TextMeshProUGUI next = UITheme.NewText(rt, "タップで閉じる", 32f, PerceptionColor, TextAlignmentOptions.Right, "Next");
        UITheme.PlaceBottomStretch(next.rectTransform, 150f, 50f, 46f);
        Sprite seal = Art("next_seal");
        if (seal != null)
        {
            Image s = UIArt.Icon(rt, seal, "NextSeal");
            RectTransform sr = s.rectTransform;
            sr.anchorMin = sr.anchorMax = new Vector2(1f, 0f);
            sr.pivot = new Vector2(1f, 0f);
            sr.anchoredPosition = new Vector2(-40f, 30f);
            sr.sizeDelta = new Vector2(100f, 96f);
        }

        CanvasGroup group = dim.gameObject.AddComponent<CanvasGroup>();
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.2f)
        {
            group.alpha = t;
            yield return null;
        }
        group.alpha = 1f;

        // 誤って閉じないよう、少し待ってからタップを受け付ける。
        // ★ 2026-10-25：カードが出る前から押していた指を離しただけで閉じていたので、出た後に押し直したタップでだけ閉じる
        yield return new WaitForSecondsRealtime(0.6f);
        bool pressedAfterShown = false;
        while (true)
        {
            next.alpha = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 4f);
            bool down = Input.GetMouseButtonDown(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began);
            bool up = Input.GetMouseButtonUp(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Ended);
            if (down) pressedAfterShown = true;
            if (up && pressedAfterShown) break;
            yield return null;
        }

        for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime / 0.15f)
        {
            group.alpha = t;
            yield return null;
        }
        Destroy(dim.gameObject);
        SlowMotion.Release(owner);
        onClosed?.Invoke();
    }

    // ━━━ 案内の文：画面の上の方に出し続ける（チュートリアルで、何をすればよいかを示す）━━━
    // viewportY：画面の下から何割の高さに出すか（いつもは 0.74。敵に重なる場面では下げる）
    public static GameObject ShowGuide(string text, float viewportY = 0.74f)
    {
        StoryUI ui = Ensure();
        // 後ろに薄い黒を敷き、その中に文字を置く（消す時は黒ごと消える）
        Image back = NewTextBack(ui.Root, "Guide");
        RectTransform rt = back.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, viewportY);
        // ★ 2026-10-28：分かりにくい・文字が小さいとのことで、ひと回り大きく、明るい文字・太い枠・後ろに紫の光
        TextMeshProUGUI label = UITheme.NewText(rt, text, 52f, GuideTextColor, TextAlignmentOptions.Center, "GuideText");
        UITheme.Stretch(label.rectTransform);
        label.fontStyle = FontStyles.Bold;
        label.outlineWidth = 0.22f;
        label.outlineColor = new Color(0.05f, 0.03f, 0.08f, 1f);
        rt.sizeDelta = BackSize(label, 860f, GuideBackPadding);   // 枠を足しても画面（1080）に収まる幅
        Sprite panelArt = Art("panel");
        if (panelArt != null)
        {
            back.sprite = panelArt; back.type = Image.Type.Sliced; back.pixelsPerUnitMultiplier = 0.24f; back.color = Color.white;
            rt.sizeDelta += new Vector2(90f, 70f);
        }
        AddPurpleGlow(rt, 60f);
        CanvasGroup group = back.gameObject.AddComponent<CanvasGroup>();
        ui.StartCoroutine(ui.FadeGroup(group, 0f, 1f, 0.25f, false));
        return back.gameObject;
    }

    public static void HideGuide(GameObject guide)
    {
        if (guide == null) return;
        CanvasGroup group = guide.GetComponent<CanvasGroup>();
        if (group == null || instance == null) { Destroy(guide); return; }
        instance.StartCoroutine(instance.FadeGroup(group, group.alpha, 0f, 0.25f, true));
    }

    System.Collections.IEnumerator FadeGroup(CanvasGroup group, float from, float to, float duration, bool destroy)
    {
        for (float t = 0f; t < 1f && group != null; t += Time.unscaledDeltaTime / duration)
        {
            group.alpha = Mathf.Lerp(from, to, t);
            yield return null;
        }
        if (group == null) yield break;
        group.alpha = to;
        if (destroy) Destroy(group.gameObject);
    }

    // ━━━ 暗転から明ける（0章の目覚め）━━━
    public static void FadeFromBlack(float duration)
    {
        StoryUI ui = Ensure();
        ui.StartCoroutine(ui.FadeRoutine(duration));
    }

    System.Collections.IEnumerator FadeRoutine(float duration)
    {
        Image black = UITheme.NewPanel(Root, Color.black, "FadeFromBlack");
        black.sprite = null;
        black.type = Image.Type.Simple;
        UITheme.Stretch(black.rectTransform);
        black.transform.SetAsFirstSibling();
        // 最初は真っ暗のまま少し置いてから、ゆっくり明ける
        yield return new WaitForSecondsRealtime(0.4f);
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / Mathf.Max(duration, 0.01f))
        {
            black.color = new Color(0f, 0f, 0f, 1f - t * t);
            yield return null;
        }
        Destroy(black.gameObject);
    }

    public static HintHandle ShowHint(string text, Transform target, Vector2 viewportPos)
    {
        StoryUI ui = Ensure();
        RectTransform root = UITheme.NewRect("OperationHint", ui.Root);
        root.sizeDelta = new Vector2(Mathf.Clamp(text.Length * 56f + 80f, 180f, 960f), 100f);   // ★ 2026-10-28：ひと回り大きく

        // 淡い発光（後ろ）
        Image glow = UITheme.NewPanel(root, new Color(HintFrameColor.r, HintFrameColor.g, HintFrameColor.b, 0.55f), "Glow");
        glow.sprite = StolenLoot.GlowSprite();
        glow.type = Image.Type.Simple;
        UITheme.Stretch(glow.rectTransform, -40f, -40f, -40f, -40f);

        // 暗紫の細線の枠（素材があれば札の絵）
        Image frame = UITheme.NewPanel(root, HintFillColor, "Frame");
        UITheme.Stretch(frame.rectTransform);
        Sprite tag = Art("hint_tag");
        bool battle = PlayerController.Current != null;
        if (battle)   // ★ 2026-12-26 戦闘の中では、ほかの部品と同じ木の札
        {
            int w = Mathf.RoundToInt(root.sizeDelta.x / BattleSkin.Dot), h = Mathf.RoundToInt(root.sizeDelta.y / BattleSkin.Dot);
            root.sizeDelta = new Vector2(w, h) * BattleSkin.Dot;
            frame.gameObject.AddComponent<PaperSkinned>();
            frame.sprite = BattleSkin.Board(w, h); frame.type = Image.Type.Simple; frame.color = Color.white;
            glow.color = new Color(1f, 0.85f, 0.45f, 0.4f);
        }
        else if (tag != null)
        {
            frame.sprite = tag; frame.type = Image.Type.Sliced; frame.pixelsPerUnitMultiplier = 0.22f; frame.color = Color.white;
            UITheme.Stretch(frame.rectTransform, -34f, -14f, -34f, -14f);
        }
        else
        {
            Outline line = frame.gameObject.AddComponent<Outline>();
            line.effectColor = HintFrameColor;
            line.effectDistance = new Vector2(2f, -2f);
        }

        TextMeshProUGUI label = UITheme.NewText(root, text, 50f, GuideTextColor, TextAlignmentOptions.Center);
        label.fontStyle = FontStyles.Bold;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.enableAutoSizing = true; label.fontSizeMin = 30f; label.fontSizeMax = 50f;   // 長い文は少し小さく
        label.outlineWidth = 0.22f;
        label.outlineColor = new Color(0.05f, 0.03f, 0.08f, 1f);
        if (battle) label.color = BattleSkin.Text;
        UITheme.Stretch(label.rectTransform);

        HintHandle handle = root.gameObject.AddComponent<HintHandle>();
        handle.Init(target, viewportPos, glow);
        return handle;
    }
}

// ★ 2026-10-28：案内の枠の後ろの紫の光。ゆっくり明るくなったり暗くなったりし、枠が消えたら一緒に消える
public class TutorialGlowPulse : MonoBehaviour
{
    public RectTransform follow;
    public float spread;
    Image image;
    float baseAlpha = -1f;

    public void LateUpdate()
    {
        if (follow == null) { Destroy(gameObject); return; }
        if (image == null) image = GetComponent<Image>();
        if (baseAlpha < 0f) baseAlpha = image != null ? image.color.a : 0.5f;
        RectTransform rt = (RectTransform)transform;
        rt.anchorMin = follow.anchorMin;
        rt.anchorMax = follow.anchorMax;
        rt.pivot = follow.pivot;
        rt.anchoredPosition = follow.anchoredPosition;
        rt.sizeDelta = follow.sizeDelta + Vector2.one * spread * 2f;
        rt.localScale = follow.localScale;
        CanvasGroup g = follow.GetComponentInParent<CanvasGroup>();
        float a = g != null ? g.alpha : 1f;
        if (image != null)
        {
            Color c = image.color;
            c.a = baseAlpha * a * (0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 3f));
            image.color = c;
            image.enabled = follow.gameObject.activeInHierarchy;
        }
    }
}
