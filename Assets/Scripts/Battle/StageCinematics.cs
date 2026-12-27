using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;
using System.Collections.Generic;

// ★ ステージ中の演出（2026-10-23）：Waveの切り替え・ボスの登場
//   画面のいちばん上に専用の層（Canvas）を作って出す。押す操作は邪魔しない
//   ・Wave：中央寄りの上下に黒い帯（2026-10-30。以前は画面の端）→ 後ろで魔法陣が開く → 旗が上から揺れながら降りてきて「第一波」（最後は赤い「最終波」）→ 上へ戻る
//   ・ボス（脅威S・A。Bは短い版）：初めて出た時だけ。時間がゆっくりになり、帯・暗幕・大きな魔法陣、
//     赤い判子「脅威A」がどんと押され（画面が揺れる）、名前が1文字ずつ出て、墨の線が走る
public static class StageCinematics
{
    static Canvas canvas;
    static Runner runner;
    static readonly HashSet<string> introduced = new HashSet<string>();
    static bool hooked;

    class Runner : MonoBehaviour { }

    static RectTransform Root()
    {
        if (!hooked)
        {
            hooked = true;
            SceneManager.sceneLoaded += (s, m) => { introduced.Clear(); bossBusy = false; BossDoneAt = -10f; bossWaiting = 0; bossQueued = 0; inChain = false; SlowMotion.Release(chainFreeze); };   // ★ 2026-12-08 止めたまま画面を離れた時も戻す
        }
        if (canvas != null) return (RectTransform)canvas.transform;
        GameObject go = new GameObject("StageCinematics");
        canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;
        CanvasScaler sc = go.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1080f, 1920f);
        sc.matchWidthOrHeight = 0.5f;
        runner = go.AddComponent<Runner>();
        return (RectTransform)go.transform;
    }

    // ★ 2026-12-15 ボスの名前の魔法陣と暗幕は、敵より下（地面の影の層）に描く（開発者「魔法陣は敵のレイヤーより下にして欲しい」。
    //   守り人が巫女の名前の魔法陣に隠れていた）。カメラに付いた画面と同じ大きさのキャンバス。暗幕も背景だけを暗くする
    static Canvas underCanvas;
    static RectTransform UnderRoot()
    {
        Camera cam = Camera.main;
        if (underCanvas != null)
        {
            if (underCanvas.worldCamera == null) underCanvas.worldCamera = cam;
            return (RectTransform)underCanvas.transform;
        }
        GameObject go = new GameObject("StageCinematicsUnder");
        underCanvas = go.AddComponent<Canvas>();
        underCanvas.renderMode = RenderMode.ScreenSpaceCamera;
        underCanvas.worldCamera = cam;
        underCanvas.planeDistance = 1f;
        underCanvas.sortingLayerName = "Shadow";
        underCanvas.sortingOrder = 50;
        CanvasScaler sc = go.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1080f, 1920f);
        sc.matchWidthOrHeight = 0.5f;
        return (RectTransform)go.transform;
    }

    static readonly string[] Kanji = { "一", "二", "三", "四", "五", "六", "七", "八", "九", "十" };
    static string Num(int n) => n >= 1 && n <= Kanji.Length ? Kanji[n - 1] : n.ToString();

    // ━━━ Waveの切り替え ━━━
    // ★ 2026-10-30：goal（勝利条件の文）を、黒い帯に出す（2026-10-31 帯は1本・旗の下）。「勝利条件」の見出し → 判子がどんと押され → 文が1文字ずつ → 墨の線
    public static void Wave(int index, int total, string specialText = null, Color? specialColor = null,
                            string goal = null, WaveGoal kind = WaveGoal.Annihilate)
    {
        RectTransform root = Root();
        bool last = index == total - 1 && total > 1;
        string title = !string.IsNullOrEmpty(specialText) ? specialText : last ? "最終波" : $"第{Num(index + 1)}波";
        string sub = last ? "これが最後の群れ" : $"残り {total - index - 1} 波";
        Color tint = specialColor ?? (last ? new Color(1f, 0.55f, 0.5f) : Color.white);
        runner.StartCoroutine(WaveRoutine(root, title, sub, tint, last || specialColor.HasValue, goal, kind));
    }

    // 勝利条件の種類ごとの判子の字と色
    public static string GoalSeal(WaveGoal kind) => kind == WaveGoal.Survive ? "守" : kind == WaveGoal.Destroy ? "破" : kind == WaveGoal.TimeLimit ? "刻" : "討";
    public static Color GoalColor(WaveGoal kind) =>
        kind == WaveGoal.Survive ? new Color(0.55f, 0.85f, 1f) :
        kind == WaveGoal.Destroy ? new Color(1f, 0.66f, 0.3f) :
        kind == WaveGoal.TimeLimit ? new Color(1f, 0.45f, 0.4f) :
        new Color(1f, 0.88f, 0.6f);

    // 演出の途中か（ボスの登場は、Waveの演出が終わってから）
    static bool waveBusy;

    static IEnumerator WaveRoutine(RectTransform root, string title, string sub, Color tint, bool strong,
                                   string goal = null, WaveGoal kind = WaveGoal.Annihilate)
    {
        bool hasGoal = !string.IsNullOrEmpty(goal);
        waveBusy = true;
        RectTransform group = UITheme.NewRect("Wave", root);
        UITheme.Stretch(group);
        CanvasGroup cg = group.gameObject.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = false;

        // ★ 2026-10-30：帯を画面の端から中央寄りへ（端だと見逃すため）
        // ★ 2026-10-31 実機：下の帯が下の専用エリアと重なったので、帯は1本にする。帯の上の辺から下へ開き、
        //   旗の下に「勝利条件」・判子と文・「残り N 波」を順に並べる
        float bandH = hasGoal ? 430f : 320f;
        // ★ 2026-12-08 帯は自機に重ねる（プレイヤーは画面の少し下を見ているので、前の上寄り 0.76 は高すぎた）。帯の真ん中が自機の高さ
        float bandTop = BandTopFor(root, bandH);
        Image top = Bar(group, true, bandTop);

        // 旗：上の黒い帯の中に吊るす（2026-10-23：真ん中に出すとボスの名前などと重なるため）
        Sprite bannerSprite = UIArt.Get("HUD/wave_banner");
        Image banner = UIArt.Icon(group, bannerSprite != null ? bannerSprite : PaperSprites.Tag, "Banner");
        banner.color = tint;
        //   ★ 2026-11-27 絵が無い時は、紺の板（縁つき）。波の色は字に付ける。ドットの板は揺らさない
        bool plateBanner = bannerSprite == null;
        if (plateBanner) { banner.preserveAspect = false; Pix.Apply(banner, Pix.Shape.Frame, UITheme.Panel); }
        RectTransform br = banner.rectTransform;
        br.anchorMin = br.anchorMax = new Vector2(0.5f, bandTop);
        br.pivot = new Vector2(0.5f, 1f);   // 上の棒を支点に揺れる
        br.sizeDelta = new Vector2(600f, 600f * 52f / 145f);
        TextMeshProUGUI big = Text(br, title, 76f, Vector2.zero, plateBanner && tint != Color.white ? tint : UITheme.LightText);
        big.characterSpacing = 14f;
        if (plateBanner) { big.rectTransform.offsetMin = new Vector2(0f, 14f); big.rectTransform.offsetMax = new Vector2(0f, -14f); }
        // 小さな文字は下の黒い帯の中に
        TextMeshProUGUI small = UITheme.NewText(group, sub, 40f, UITheme.Text, TextAlignmentOptions.Center, "Sub");
        small.outlineWidth = 0.2f; small.outlineColor = InkEdge;
        RectTransform smr = small.rectTransform;
        smr.anchorMin = new Vector2(0f, bandTop); smr.anchorMax = new Vector2(1f, bandTop);
        smr.pivot = new Vector2(0.5f, 1f);
        smr.anchoredPosition = new Vector2(0f, -236f);
        smr.sizeDelta = new Vector2(0f, 70f);

        // ━━━ 勝利条件（帯の中、旗の下）━━━
        //   上の段：「― 勝利条件 ―」の小さな見出し
        //   中の段：左に朱の判子（討・守・破）、右に条件の文（1文字ずつ）。下を墨の線が走る
        //   下の段：今までの「残り N 波」を小さく
        TextMeshProUGUI head = null, goalText = null, seal = null;
        Image sealImg = null, goalInk = null;
        RectTransform goalRow = null;
        Color goalColor = GoalColor(kind);
        if (hasGoal)
        {
            small.fontSize = UITheme.Readable(28f);
            smr.anchoredPosition = new Vector2(0f, -372f);
            smr.sizeDelta = new Vector2(0f, 40f);
            small.color = new Color(UITheme.Text.r, UITheme.Text.g, UITheme.Text.b, 0.75f);

            head = UITheme.NewText(group, "― 勝利条件 ―", 30f, UITheme.Gold, TextAlignmentOptions.Center, "GoalHead");
            head.characterSpacing = 18f;
            RectTransform hr = head.rectTransform;
            hr.anchorMin = new Vector2(0f, bandTop); hr.anchorMax = new Vector2(1f, bandTop);
            hr.pivot = new Vector2(0.5f, 1f);
            hr.anchoredPosition = new Vector2(0f, -226f);
            hr.sizeDelta = new Vector2(0f, 40f);

            goalRow = UITheme.NewRect("GoalRow", group);
            goalRow.anchorMin = goalRow.anchorMax = new Vector2(0.5f, bandTop);
            goalRow.pivot = new Vector2(0.5f, 0.5f);
            goalRow.anchoredPosition = new Vector2(0f, -310f);
            goalRow.sizeDelta = new Vector2(980f, 90f);

            // 文の幅に合わせて、判子と文を真ん中にそろえる
            float fontSize = goal.Length > 12 ? 50f : 60f;
            goalText = UITheme.NewText(goalRow, goal, fontSize, goalColor, TextAlignmentOptions.Left, "Goal");
            goalText.textWrappingMode = TextWrappingModes.NoWrap;
            goalText.outlineWidth = 0.22f; goalText.outlineColor = InkEdge;
            goalText.characterSpacing = 6f;
            goalText.ForceMeshUpdate();
            float textW = Mathf.Min(820f, goalText.preferredWidth);
            const float sealW = 84f, gap = 22f;
            float left = -(sealW + gap + textW) * 0.5f;
            RectTransform gr = goalText.rectTransform;
            gr.anchorMin = gr.anchorMax = new Vector2(0.5f, 0.5f);
            gr.pivot = new Vector2(0f, 0.5f);
            gr.anchoredPosition = new Vector2(left + sealW + gap, 0f);
            gr.sizeDelta = new Vector2(textW + 40f, 90f);
            goalText.maxVisibleCharacters = 0;

            sealImg = UITheme.NewPanel(goalRow, new Color(0.9f, 0.18f, 0.12f, 0.95f), "Seal");
            Sprite ink = UIArt.Get("Stamps/stamp_rect");
            if (ink != null) { sealImg.sprite = ink; sealImg.type = Image.Type.Simple; }
            else Pix.Apply(sealImg, Pix.Shape.Flat, sealImg.color);
            RectTransform sr = sealImg.rectTransform;
            sr.anchorMin = sr.anchorMax = new Vector2(0.5f, 0.5f);
            sr.anchoredPosition = new Vector2(left + sealW * 0.5f, 0f);
            sr.sizeDelta = new Vector2(sealW, sealW);
            if (ink != null) sr.localRotation = Quaternion.Euler(0f, 0f, -8f);
            seal = Text(sr, GoalSeal(kind), 56f, Vector2.zero, ink != null ? new Color(0.95f, 0.16f, 0.1f, 1f) : UITheme.LightText);
            seal.fontStyle = FontStyles.Bold;
            seal.outlineWidth = 0.1f;
            sealImg.gameObject.SetActive(false);

            goalInk = UITheme.NewPanel(goalRow, new Color(goalColor.r, goalColor.g, goalColor.b, 0.9f), "GoalInk");
            goalInk.sprite = PaperSprites.Rule; goalInk.type = Image.Type.Sliced;
            RectTransform ir = goalInk.rectTransform;
            ir.anchorMin = ir.anchorMax = new Vector2(0.5f, 0.5f);
            ir.pivot = new Vector2(0f, 0.5f);
            ir.anchoredPosition = new Vector2(left + sealW + gap, -40f);
            ir.sizeDelta = new Vector2(0f, 6f);
            goalInk.transform.SetSiblingIndex(0);
        }

        float t = 0f;
        // ★ 2026-10-30 実機：帯がいきなり現れて違和感があったので、開くのを 0.25秒 → 0.6秒にし、薄い色から濃くする
        const float open = 0.6f;
        float drop = 0.6f, hold = hasGoal ? 1.75f : 1.15f, rise = 0.5f;
        bool sealed_ = false;
        float sealAt = drop + 0.05f, typeAt = drop + 0.25f;
        float homeY = -4f;
        if (strong) CameraShake.Shake(0.1f, 0.25f);
        while (t < drop + hold + rise)
        {
            t += Time.unscaledDeltaTime;
            float bars = t < open ? t / open : t > drop + hold ? 1f - (t - drop - hold) / rise : 1f;
            top.rectTransform.sizeDelta = new Vector2(0f, bandH * Ease(Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(bars))));

            // 旗：画面の上から降りて、少し行き過ぎて止まり、揺れが収まる
            float y;
            if (t < drop) y = Mathf.Lerp(140f, homeY, EaseOutBack(t / drop));
            else if (t < drop + hold) y = homeY;
            else y = Mathf.Lerp(homeY, 180f, Ease((t - drop - hold) / rise));
            br.anchoredPosition = new Vector2(0f, y);
            float swing = t < drop ? 0f : Mathf.Sin((t - drop) * 9f) * 6f * Mathf.Exp(-(t - drop) * 3f);
            br.localRotation = Quaternion.Euler(0f, 0f, plateBanner ? 0f : swing);

            small.alpha = Mathf.Clamp01((t - drop) / 0.25f) * (t > drop + hold ? 1f - (t - drop - hold) / rise : 1f);

            if (hasGoal)
            {
                float fadeOut = t > drop + hold ? 1f - Mathf.Clamp01((t - drop - hold) / rise) : 1f;
                // 見出し：帯が開いたら、字の間が詰まりながら現れる
                float hk = Mathf.Clamp01((t - 0.35f) / 0.35f);
                head.alpha = hk * fadeOut;
                head.characterSpacing = Mathf.Lerp(40f, 18f, Ease(hk));
                // 判子：大きく上から落ちてきて、どんと押される
                float sk = (t - sealAt) / 0.16f;
                if (sk > 0f)
                {
                    sealImg.gameObject.SetActive(true);
                    sealImg.rectTransform.localScale = Vector3.one * Mathf.Lerp(2.6f, 1f, Mathf.Clamp01(sk));
                    Color c = sealImg.color; c.a = 0.95f * Mathf.Clamp01(sk * 2f) * fadeOut; sealImg.color = c;
                    seal.alpha = Mathf.Clamp01(sk * 2f) * fadeOut;
                    if (sk >= 1f && !sealed_)
                    {
                        sealed_ = true;
                        CameraShake.Shake(0.06f, 0.15f);
                        Sound.Play(Sound.UiStamp, 0.8f);
                    }
                }
                // 条件の文：1文字ずつ。全部出たら、ぽんと少し大きくなって戻る
                int n = goalText.text.Length;
                int shown = Mathf.Clamp(Mathf.FloorToInt((t - typeAt) / 0.05f), 0, n);
                goalText.maxVisibleCharacters = shown;
                float doneT = typeAt + n * 0.05f;
                float pop = t > doneT ? Mathf.Sin(Mathf.Clamp01((t - doneT) / 0.2f) * Mathf.PI) : 0f;
                goalText.rectTransform.localScale = Vector3.one * (1f + 0.08f * pop);
                goalText.alpha = fadeOut;
                // 墨の線：文を追いかけて左から右へ
                float lk = Ease(Mathf.Clamp01((t - typeAt - 0.1f) / Mathf.Max(0.3f, n * 0.05f)));
                goalInk.rectTransform.sizeDelta = new Vector2(goalText.rectTransform.sizeDelta.x * lk, 6f);
                Color ic = goalInk.color; ic.a = 0.7f * fadeOut; goalInk.color = ic;
            }
            cg.alpha = t > drop + hold ? 1f - Mathf.Clamp01((t - drop - hold) / rise) : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.45f));
            yield return null;
        }
        Object.Destroy(group.gameObject);
        waveBusy = false;
    }

    // ━━━ ボスの登場 ━━━
    public static void BossEntrance(EnemyController e, bool force = false)
    {
        // ★ 登場の演出をするかは、敵の設定（EnemyProfile.entranceCinematic）で決める（2026-10-23）
        //   force：設定に関わらず出す（0章③の見回り兵など、その場でボスにした敵）
        if (e == null || e.profile == null || e.isSummoned || (!force && !e.profile.entranceCinematic)) return;
        e.hasEntrance = true;   // ★ 2026-11-13 登場の演出がある敵：倒れた時にボスの倒れる音を鳴らす（同じ敵の2体目で演出を省いても付ける）
        string key = force ? "force_" + e.GetInstanceID() : e.profile.name;
        if (introduced.Contains(key)) return;
        RectTransform root = Root();
        introduced.Add(key);
        // ★ 2026-12-08 芝居のあるボスは、出た瞬間から止める（波の旗が出ている間に、号令などのスキルや攻撃をしていた）
        if (e.profile.entranceAct != BossEntranceActKind.None) SlowMotion.Request(chainFreeze, 0.05f);
        BossEntranceAct.HideUntilAct(e);   // ★ 2026-12-15 魔法で現れるボスは、芝居まで見えない
        bossQueued++;
        runner.StartCoroutine(BossWithCamera(root, e));
    }

    // ★ 2026-11-13 作り直し：カメラはボスへ寄って拡大し、帯・暗幕（枠）は続けて出るボスの間は閉じない。
    //   枠は最初のボスで開き、最後のボスの後に閉じる。ボスごとに替わるのは魔法陣・判子・名前・説明だけ（名前が消えると同時に次の名前が出る）
    //   判子「脅威A」は名前の右上。判子の瞬間に白い閃光・波紋・強めの揺れ。合計の長さは、二つ名を読む時間と消える 0.6 秒の分だけ前より長い（2026-11-18）
    static bool bossBusy;
    public static bool BossBusy => bossBusy || bossWaiting > 0 || bossQueued > 0;   // ★ 2026-11-15 ボスの登場の演出の最中（0章③の案内は、終わってから始める）
    public static bool MoreBosses => bossWaiting + bossQueued > 0;   // この後に続けて出るボスがいる
    public static float BossDoneAt { get; private set; } = -10f;   // 登場の演出が終わった時刻
    public static bool BossOnStage => bossBusy;   // ★ 2026-12-25 カメラがボスへ寄ってから戻るまで（ほかの敵を薄くする）
    static int bossQueued;               // ★ 2026-12-08 出たが、まだ波の旗を待っているボス（この間もボスの HP の板は出さない）
    static int bossWaiting;              // 順番を待っているボスの数
    static bool inChain;                 // カメラがまだ元に戻っていない（続けて見せている途中）
    static Vector3 chainHome;
    static float chainBaseSize;
    static Frame frame;                  // 帯と暗幕（続けて見せる間は残す）

    class Frame
    {
        public RectTransform group, under;
        public Image dim, top, bottom;
        public float open;   // 0〜1
        public void Set(float k)
        {
            open = k;
            SetBars(top, bottom, k);
            dim.color = new Color(0.02f, 0.03f, 0.07f, 0.6f * k);
        }
    }

    static IEnumerator BossWithCamera(RectTransform root, EnemyController e)
    {
        yield return null;   // 出てきた位置が決まるのを待つ
        while (waveBusy) yield return null;
        bossQueued = Mathf.Max(0, bossQueued - 1);
        bossWaiting++;
        while (bossBusy) yield return null;
        bossWaiting--;
        bossBusy = true;
        try
        {
            if (e != null) yield return BossWithCameraBody(root, e);
            // 次に見せるボスがいなければ、元へ戻す
            if (bossWaiting == 0 && inChain) yield return ReturnCamera();
            if (bossWaiting == 0 && !inChain) SlowMotion.Release(chainFreeze);   // 見せる前にボスが消えた時も、止めを解く
        }
        finally { bossBusy = false; BossDoneAt = Time.time; }
    }

    static IEnumerator BossWithCameraBody(RectTransform root, EnemyController e)
    {
        Camera cam = Camera.main;
        bool chained = inChain;   // ★ 2026-12-08 続けて出る 2 体目から：寄りも芝居も名前も短め（1 体目と同じ長さだと長すぎた）
        if (!inChain)
        {
            chainHome = cam != null ? cam.transform.position : Vector3.zero;
            chainBaseSize = cam != null ? cam.orthographicSize : 5f;
            inChain = true;
            frame = MakeFrame(root);
        }
        // ★ 2026-12-08 芝居のあるボスは、カメラが寄る所から最後のボスの後にカメラが戻るまで、時間を止めたままにする
        //   （続けて出る 2 体目が、順番を待つ間に攻撃していた）
        if (e != null && e.profile != null && e.profile.entranceAct != BossEntranceActKind.None) SlowMotion.Request(chainFreeze, 0.05f);
        Vector3 home = chainHome;
        float baseSize = chainBaseSize;
        Vector3 start = cam != null ? cam.transform.position : home;
        float startSize = cam != null ? cam.orthographicSize : baseSize;
        // ★ 2026-11-13 流れ：先にカメラがぐっと寄り（0.45秒）、ボスが映ってから判子・名前の演出。演出の間もボスを追い続ける
        //   寄り：元の広さの 0.42 倍（2.2 より寄らない）。ボスは画面の高さの 0.7 の所、名前はその下
        BossEntranceAct.Framing(e, out float wide, out float lift);   // ★ 2026-12-26 背の高いボスは、少し引いて上へ
        float need = Mathf.Max(2.2f, baseSize * 0.42f) * wide;
        bool done = false;
        bool started = false;
        float t = 0f; Vector3 shift = BossEntranceAct.PairShift(e);   // ★ 2026-12-27 灯を待つ夫も一緒に映す
        while (!done && cam != null)
        {
            t += Time.unscaledDeltaTime;
            Vector3 boss = e != null ? e.transform.position + shift : home;
            Vector3 to = new Vector3(boss.x, boss.y - need * BossEntranceAct.CameraWide * 0.4f + BossEntranceAct.CameraLift + lift, home.z);   // ★ 2026-12-15 芝居がカメラを少し上げる（弓長の射ち上げ）   // 画面の中心は、ボスより 0.2×画面の高さ だけ下
            float k = Ease(Mathf.Clamp01(t / (chained ? 0.3f : 0.45f)));
            cam.transform.position = Vector3.Lerp(start, to, k);
            CameraAutoZoom.CinematicSize = Mathf.Lerp(startSize, need * BossEntranceAct.CameraWide, k);
            if (frame != null && frame.open < 1f) frame.Set(Mathf.Clamp01(t / 0.3f));
            if (!started && k >= 1f)
            {
                started = true;
                runner.StartCoroutine(ActThenName(root, e, chained, () => done = true));
            }
            yield return null;
        }
    }

    // ★ 2026-12-08 ボスごとの登場の芝居（BossEntranceAct）があれば先に始め、芝居の「決め」の瞬間に判子が押されるよう、名前の演出を遅らせて始める。
    //   芝居の間は時間をほぼ止める（ボス以外は動かない）。芝居が無いボスは今まで通りすぐ名前の演出
    static IEnumerator ActThenName(RectTransform root, EnemyController e, bool quick, System.Action onDone)
    {
        BossEntranceAct act = BossEntranceAct.Begin(e, quick ? 1.5f : 1f);
        if (act != null)
        {
            float wait = Mathf.Max(0f, act.StampIn - BossEntranceAct.StampLead);   // ★ 2026-12-15 2 人で 1 つの芝居（巫女と守り人）は、2 人目は続きの決めまで
            for (float w = 0f; w < wait && act != null; w += Time.unscaledDeltaTime) yield return null;
        }
        if (e == null || e.profile == null) { onDone?.Invoke(); yield break; }
        if (act == null || !act.KeepsCamera) { yield return BossRoutine(root, e.profile, e.profile.enemyClass, onDone, quick); yield break; }
        yield return BossRoutine(root, e.profile, e.profile.enemyClass, null, quick);   // ★ 2026-12-27 ルチア：翅をたたみ終わるまで、カメラを戻さない
        for (float w = 0f; w < 5f && act != null && act.KeepsCamera; w += Time.unscaledDeltaTime) yield return null;
        onDone?.Invoke();
    }

    // ゆっくり元へ（帯と暗幕も一緒に閉じる）
    static readonly object chainFreeze = new object();

    static IEnumerator ReturnCamera()
    {
        SlowMotion.Release(chainFreeze);
        Camera cam = Camera.main;
        Vector3 from = cam != null ? cam.transform.position : chainHome;
        float fromSize = cam != null ? cam.orthographicSize : chainBaseSize;
        Frame f = frame; frame = null;
        for (float r = 0f; r < 1f; r += Time.unscaledDeltaTime / 1.2f)
        {
            float k = r * r * (3f - 2f * r);
            if (cam != null)
            {
                cam.transform.position = Vector3.Lerp(from, chainHome, k);
                CameraAutoZoom.CinematicSize = Mathf.Lerp(fromSize, chainBaseSize, k);
            }
            if (f != null) f.Set(1f - Mathf.Clamp01(r / 0.4f));
            yield return null;
        }
        if (cam != null) cam.transform.position = chainHome;
        if (f != null && f.group != null) Object.Destroy(f.group.gameObject);
        if (f != null && f.under != null) Object.Destroy(f.under.gameObject);
        CameraAutoZoom.CinematicSize = 0f;
        inChain = false;
    }

    static Frame MakeFrame(RectTransform root)
    {
        Frame f = new Frame();
        f.group = UITheme.NewRect("BossFrame", root);
        UITheme.Stretch(f.group);
        f.group.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
        f.under = UITheme.NewRect("BossFrameUnder", UnderRoot());   // ★ 2026-12-15 暗幕は敵より下（背景だけ暗く、名前の魔法陣はその上）
        UITheme.Stretch(f.under);
        f.under.SetAsFirstSibling();
        f.dim = UITheme.NewPanel(f.under, new Color(0.02f, 0.03f, 0.07f, 0f), "Dim");
        f.dim.sprite = null; f.dim.type = Image.Type.Simple;
        UITheme.Stretch(f.dim.rectTransform);
        f.top = Bar(f.group, true); f.bottom = Bar(f.group, false);
        f.Set(0f);
        return f;
    }

    static IEnumerator BossRoutine(RectTransform root, EnemyProfile profile, EnemyClass c, System.Action onDone, bool quick = false)
    {
        bool major = c != EnemyClass.B;
        // ★ 2026-11-09：名前が出る時の音（ボスの登場の音は、Wave の旗が降りてくる時に鳴らす）。
        //   ボス（2.6秒）と中ボス（1.7秒）で演出の長さが違うので音も分ける。音は演出の中で消え切るように作ってあり、
        //   何体も続けて出ても次の音と重ならない。判子（0.53秒）に合わせるため、高さの揺れは小さく（±2%）
        string nameSe = !major && Sound.Has(Sound.BossNameMid) ? Sound.BossNameMid : Sound.BossName;
        Sound.Play(nameSe, 1f, null, 0.05f, 0.02f);
        Color theme = Threat.IsTop(c) ? new Color(1f, 0.8f, 0.3f) : c == EnemyClass.A ? new Color(0.85f, 0.25f, 0.35f) : new Color(1f, 0.6f, 0.25f);
        object slowOwner = new object();
        SlowMotion.Request(slowOwner, major ? 0.25f : 0.5f);

        RectTransform group = UITheme.NewRect("BossIntro", root);
        UITheme.Stretch(group);
        RectTransform under = UITheme.NewRect("BossIntroUnder", UnderRoot());   // 魔法陣は敵より下
        UITheme.Stretch(under);
        CanvasGroup cg = group.gameObject.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = false;
        if (frame != null && frame.group != null) frame.group.SetAsLastSibling();   // 枠は名前より後ろに
        group.SetAsLastSibling();

        // 魔法陣（3枚重ね）＋ 判子の瞬間に広がる波紋
        // 魔法陣は名前の真ん中（画面の高さの 0.46）
        Vector2 bossPos = new Vector2(0f, -root.rect.height * 0.04f);
        List<Image> circle = UICircle(under, bossPos, major ? 1000f : 760f, new Color(theme.r, theme.g, theme.b, 0.6f),
            major ? MagicCircleTextures.Style.Star : MagicCircleTextures.Style.Hex);
        Image ripple = UIArt.Icon(group, HomeKit.Ring, "Ripple");
        ripple.color = new Color(1f, 0.95f, 0.8f, 0f);
        RectTransform rr = ripple.rectTransform;
        rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 0.5f); rr.anchoredPosition = bossPos; rr.sizeDelta = new Vector2(300f, 300f);
        // 名前の後ろの光
        Image glow = UIArt.Icon(group, GeneratedSprites.RadialGlow, "Glow");
        glow.color = new Color(theme.r, theme.g, theme.b, 0f);
        RectTransform gr = glow.rectTransform;
        gr.anchorMin = gr.anchorMax = new Vector2(0.5f, 0.46f); gr.anchoredPosition = Vector2.zero; gr.sizeDelta = new Vector2(1400f, 520f);
        // 白い閃光（判子の瞬間）
        Image flash = UITheme.NewPanel(group, new Color(0.93f, 0.96f, 1f, 0f), "Flash");
        flash.sprite = null; flash.type = Image.Type.Simple;
        UITheme.Stretch(flash.rectTransform);

        // 名前（1文字ずつ）と墨の線
        string name = string.IsNullOrEmpty(profile.jobName) ? "???" : profile.jobName;
        float nameSize = major ? 120f : 92f;
        TextMeshProUGUI nameText = Text(group, name, nameSize, new Vector2(0f, -0.04f), Color.white);   // ボスの下
        nameText.maxVisibleCharacters = 0;
        nameText.characterSpacing = 10f;
        float nameWidth = nameText.GetPreferredValues(name).x;
        Image ink = UITheme.NewPanel(group, new Color(theme.r, theme.g, theme.b, 0.9f), "Ink");
        ink.sprite = PaperSprites.Rule; ink.type = Image.Type.Sliced;
        RectTransform ir = ink.rectTransform;
        ir.anchorMin = ir.anchorMax = new Vector2(0.5f, 0.5f);
        ir.anchoredPosition = new Vector2(0f, -0.04f * root.rect.height - 80f);
        ir.sizeDelta = new Vector2(0f, InkH);
        // ★ 2026-11-13 名前の下は二つ名（EnemyProfile.title）。無ければ所属、それも無ければ決まり文句
        string subLine = !string.IsNullOrEmpty(profile.title) ? profile.title : !string.IsNullOrEmpty(profile.affiliation) ? profile.affiliation : major ? "討伐せよ" : "立ちはだかる者";
        TextMeshProUGUI sub = Text(group, subLine, 40f, new Vector2(0f, -0.125f), UITheme.Text);
        sub.alpha = 0f;

        // 赤い判子「脅威A」：★ 名前の右上（名前の幅から位置を決める）
        //   ★ 2026-11-27 赤い板に白い字（ドットの板は傾けない）
        Image stamp = UITheme.NewPanel(group, UITheme.Danger, "Stamp");
        Pix.Apply(stamp, Pix.Shape.Flat, UITheme.Danger);
        RectTransform sr = stamp.rectTransform;
        sr.anchorMin = sr.anchorMax = new Vector2(0.5f, 0.46f);
        sr.sizeDelta = new Vector2(220f, 84f);
        sr.anchoredPosition = new Vector2(nameWidth * 0.5f + sr.sizeDelta.x * 0.35f, nameSize * 0.62f + 30f);
        TextMeshProUGUI stampText = Text(sr, $"脅威{c}", 46f, Vector2.zero, UITheme.LightText);
        Sprite inkStamp = UIArt.Get("Stamps/stamp_rect");
        if (inkStamp != null) sr.localRotation = Quaternion.Euler(0f, 0f, -12f);
        if (inkStamp != null)
        {
            Color red = new Color(0.95f, 0.16f, 0.1f, 0.95f);
            stamp.sprite = inkStamp; stamp.type = Image.Type.Simple; stamp.preserveAspect = false; stamp.color = red;
            sr.sizeDelta = new Vector2(236f, 100f);
            stampText.color = red;
            stampText.fontStyle = FontStyles.Bold;
            stampText.characterSpacing = 8f;
            stampText.outlineWidth = 0.12f;
        }
        stamp.gameObject.SetActive(false);

        float dur = major ? 2.3f : 1.5f;   // カメラが先に寄る 0.45秒 を足して、合計は前とほぼ同じ
        // ★ 2026-11-18 終わり方：ぱっと消えるのをやめ、0.6 秒かけてほどけるように消える。
        //   二つ名は名前が出切ったらすぐ出し、文字の数に合わせて読む時間を取ってから消し始める（二つ名が最後まで残る）
        float nameDone = 0.35f + name.Length * 0.07f;
        float subIn = Mathf.Max(0.7f, nameDone + 0.05f);
        float readTime = Mathf.Clamp(0.9f + 0.09f * subLine.Length, 1.2f, 2f);
        if (quick) { dur *= 0.7f; readTime *= 0.6f; }   // 続けて出る 2 体目から
        float outStart = Mathf.Max(dur - 0.35f, subIn + 0.3f + readTime);
        float outDur = quick ? 0.4f : 0.6f;
        float total = outStart + outDur;
        CanvasGroup stampCg = stamp.gameObject.AddComponent<CanvasGroup>();
        Color[] circleBase = new Color[circle.Count];
        for (int i = 0; i < circle.Count; i++) circleBase[i] = circle[i].color;
        Vector2 subBase = sub.rectTransform.anchoredPosition;
        Vector2 nameBase = nameText.rectTransform.anchoredPosition;
        bool slowReleased = false;
        float t = 0f;
        bool stamped = false;
        float stampAt = 0f;
        while (t < total)
        {
            t += Time.unscaledDeltaTime;
            float outK = Mathf.Clamp01((t - outStart) / outDur);
            float outE = Ease(outK);
            // 消え始めたら、ゆっくりの時間を戻す（戦いへなめらかに戻る）
            if (outK > 0f && !slowReleased) { slowReleased = true; SlowMotion.Release(slowOwner); }
            for (int i = 0; i < circle.Count; i++)
            {
                // 消える時：魔法陣は回りを速めながら広がって薄れる
                circle[i].rectTransform.localScale = Vector3.one * EaseOutBack(Mathf.Clamp01((t - 0.1f - i * 0.1f) / 0.5f)) * (1f + 0.3f * outE);
                circle[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 1 : -1) * (t * (35f + i * 30f) + outK * outK * 110f));
                Color cc = circleBase[i]; cc.a *= 1f - outK;
                circle[i].color = cc;
            }
            // 判子：上から大きく落ちてきて、どんと押される。押された瞬間に閃光・波紋・揺れ・名前が少しはねる
            float st = (t - 0.2f) / 0.18f;   // カメラが先に寄る分、判子は早めに
            if (st > 0f)
            {
                stamp.gameObject.SetActive(true);
                sr.localScale = Vector3.one * Mathf.Lerp(2.6f, 1f, Mathf.Clamp01(st));
                if (st >= 1f && !stamped) { stamped = true; stampAt = t; CameraShake.Shake(major ? 0.45f : 0.28f, 0.35f); }
            }
            stampCg.alpha = 1f - Mathf.Clamp01(outK / 0.5f);
            if (stamped)
            {
                float since = t - stampAt;
                flash.color = new Color(0.93f, 0.96f, 1f, Mathf.Clamp01(1f - since / 0.22f) * (major ? 0.7f : 0.5f));
                float rk = Mathf.Clamp01(since / 0.5f);
                rr.sizeDelta = Vector2.one * Mathf.Lerp(300f, major ? 1700f : 1300f, Ease(rk));
                ripple.color = new Color(1f, 0.95f, 0.8f, (1f - rk) * 0.8f);
                float punch = 1f + 0.25f * Mathf.Clamp01(1f - since / 0.25f);
                nameText.rectTransform.localScale = Vector3.one * punch;
            }
            // 名前：1文字ずつ。後ろの光は名前と一緒に強まり、脈打つ。消える時は字の間が広がりながら先に薄れる
            nameText.maxVisibleCharacters = Mathf.Clamp(Mathf.FloorToInt((t - 0.35f) / 0.07f), 0, name.Length);
            nameText.characterSpacing = 10f + 70f * outE;
            nameText.alpha = 1f - Mathf.Clamp01(outK / 0.65f);
            nameText.rectTransform.anchoredPosition = nameBase + new Vector2(0f, 14f * outE);
            glow.color = new Color(theme.r, theme.g, theme.b, Mathf.Clamp01((t - 0.35f) / 0.4f) * (0.45f + 0.15f * Mathf.Sin(t * 9f)) * (1f - outK));
            // 墨の線：左から右へ走る。消える時は真ん中へ縮む
            float inkIn = Ease(Mathf.Clamp01((t - 0.45f) / 0.35f));
            ir.sizeDelta = new Vector2(Mathf.Lerp(0f, 900f, inkIn) * (1f - Ease(Mathf.Clamp01(outK / 0.75f))), InkH);
            // 二つ名：名前が出切ったら下からすっと出る。消えるのは最後
            float subK = Mathf.Clamp01((t - subIn) / 0.3f);
            sub.alpha = subK * (1f - Mathf.Clamp01((outK - 0.45f) / 0.55f));
            sub.rectTransform.anchoredPosition = subBase + new Vector2(0f, -14f * (1f - Ease(subK)));
            yield return null;
        }
        if (!slowReleased) SlowMotion.Release(slowOwner);
        Object.Destroy(group.gameObject);
        if (under != null) Object.Destroy(under.gameObject);
        onDone?.Invoke();
    }

    // ─── 部品 ───
    // Waveの帯の上の辺（画面の高さの割合）。2026-10-31 下の帯はやめた（下の専用エリアと重なるため）
    //   ★ 2026-12-08 自機の高さに合わせる（帯の真ん中に自機）。自機が見つからない時は CameraAutoZoom の自機の高さ
    static float BandTopFor(RectTransform root, float bandH)
    {
        float playerY = 0.335f;
        Camera cam = Camera.main;
        PlayerController pc = PlayerController.Current;
        if (cam != null && pc != null) playerY = cam.WorldToViewportPoint(pc.transform.position).y;
        else if (cam != null && cam.GetComponent<CameraAutoZoom>() is CameraAutoZoom z) playerY = z.playerScreenY;
        float h = Mathf.Max(1f, root.rect.height);
        return Mathf.Clamp(playerY + bandH * 0.5f / h, 0.4f, 0.8f);
    }
    // 字の縁（暗い紺）と、名前の下の線の太さ
    static readonly Color32 InkEdge = new Color32(8, 11, 22, 255);
    const float InkH = 8f;

    // edge：帯の付け根の高さ（画面の割合）。省くと画面の端（ボスの登場）
    static Image Bar(RectTransform parent, bool top, float edge = -1f)
    {
        Image b = UITheme.NewPanel(parent, new Color(0.02f, 0.03f, 0.07f, 0.92f), top ? "BarTop" : "BarBottom");
        b.sprite = null; b.type = Image.Type.Simple;
        RectTransform r = b.rectTransform;
        float y = edge >= 0f ? edge : top ? 1f : 0f;
        r.anchorMin = new Vector2(0f, y); r.anchorMax = new Vector2(1f, y);
        r.pivot = new Vector2(0.5f, top ? 1f : 0f);
        r.sizeDelta = new Vector2(0f, 0f);
        return b;
    }

    static void SetBars(Image top, Image bottom, float k)
    {
        float h = 230f * Ease(k);
        top.rectTransform.sizeDelta = new Vector2(0f, h);
        bottom.rectTransform.sizeDelta = new Vector2(0f, h);
    }

    // コードで描いた魔法陣を、UIに3枚重ねで置く
    static List<Image> UICircle(RectTransform parent, Vector2 pos, float size, Color color, MagicCircleTextures.Style style)
    {
        List<Image> list = new List<Image>();
        MagicCircleTextures.Layer[] layers = { MagicCircleTextures.Layer.Outer, MagicCircleTextures.Layer.Middle, MagicCircleTextures.Layer.Core };
        foreach (var l in layers)
        {
            Image img = UIArt.Icon(parent, MagicCircleTextures.Get(style, l), "Circle_" + l);
            img.color = color;
            RectTransform r = img.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = pos;
            r.sizeDelta = new Vector2(size, size);
            r.localScale = Vector3.zero;
            list.Add(img);
        }
        return list;
    }

    static TextMeshProUGUI Text(RectTransform parent, string s, float size, Vector2 anchorY, Color color)
    {
        TextMeshProUGUI t = UITheme.NewText(parent, s, size, color, TextAlignmentOptions.Center, "Text");
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.outlineWidth = 0.22f;
        t.outlineColor = InkEdge;
        RectTransform r = t.rectTransform;
        r.anchorMin = new Vector2(0f, 0.5f + anchorY.y); r.anchorMax = new Vector2(1f, 0.5f + anchorY.y);
        if (parent.name == "Banner") { r.anchorMin = new Vector2(0f, 0f); r.anchorMax = new Vector2(1f, 1f); r.offsetMin = new Vector2(0f, 10f); r.offsetMax = new Vector2(0f, -40f); }
        else if (parent.GetComponent<Image>() != null) UITheme.Stretch(r);
        else r.sizeDelta = new Vector2(0f, size * 1.5f);
        return t;
    }

    static float Ease(float x) => 1f - (1f - x) * (1f - x);
    static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        x = Mathf.Clamp01(x);
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}
