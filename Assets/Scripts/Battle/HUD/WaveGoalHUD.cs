using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 戦闘中の勝利条件の札（2026-10-30）
//   「生き残れ」「破壊せよ」の Wave だけ、画面の左上に小さな札を出す（殲滅の Wave は今までどおり出さない）
//   ・Wave の演出（黒い帯）が終わる頃に、上から降りてくる
//   ・生き残れ：残りの時間「0:42」。残り10秒で赤くなって脈打つ
//   ・破壊せよ：「火薬の樽 1 / 3」。1つ壊すたびに、ぽんと跳ねる
//   ・満たした時：朱の「達成」の判子がどんと押されて、札ごと上へ消える
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class WaveGoalHUD : MonoBehaviour
{
    static WaveGoalHUD instance;
    static bool hooked;

    StageScrollManager stage;
    WaveData wave;
    RectTransform plate;
    CanvasGroup group;
    TextMeshProUGUI label, value, seal;
    Image stamp;
    float pulse, homeY, safeTop;
    int lastBroken;
    Coroutine routine;

    // ★ 2026-10-31 ボスのバーが出ている間は、その下へよける（演出の途中は動かさない）
    float bossShift;
    void LateUpdate()
    {
        if (plate == null) return;
        float want = BossHealthHUD.Visible ? BossHealthHUD.ShownHeight + 6f : 0f;
        bossShift = Mathf.MoveTowards(bossShift, want, Time.unscaledDeltaTime * 600f);
        if (routine == null && !completing) plate.anchoredPosition = new Vector2(PlateX, homeY - bossShift);
    }
    bool completing;

    const float PlateX = 16f;
    const float DelayAfterBanner = 1.9f;

    public static void Show(StageScrollManager s)
    {
        WaveData w = s != null ? s.CurrentWave : null;
        if (w == null || Chapter0.IsPlaying) { Hide(); return; }
        bool needs = w.goal == WaveGoal.Survive || w.goal == WaveGoal.TimeLimit || (w.goal == WaveGoal.Destroy && s.ObjectivesTotal > 0);
        if (!needs) { Hide(); return; }
        Ensure();
        if (instance.completing) { instance.StopAllCoroutines(); instance.completing = false; }
        instance.Begin(s, w);
    }

    public static void Hide()
    {
        if (instance == null || instance.completing) return;   // 「達成」の判子の途中なら、最後まで見せる
        if (instance.routine != null) instance.StopCoroutine(instance.routine);
        instance.routine = null;
        instance.wave = null;
        instance.group.alpha = 0f;
    }

    public static void Pulse()
    {
        if (instance != null) instance.pulse = 1f;
    }

    public static void Complete()
    {
        if (instance == null || instance.wave == null) return;
        if (instance.routine != null) instance.StopCoroutine(instance.routine);
        instance.completing = true;
        instance.routine = instance.StartCoroutine(instance.CompleteRoutine());
    }

    static void Ensure()
    {
        if (!hooked)
        {
            hooked = true;
            SceneManager.sceneLoaded += (sc, m) => instance = null;
        }
        if (instance != null) return;
        GameObject go = new GameObject("WaveGoalHUD");
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 55;   // Wave の演出（60）の下
        CanvasScaler sc = go.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1080f, 1920f);
        sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;   // 戦闘の画面と同じ広げ方（右上のボタンと並べるため）
        instance = go.AddComponent<WaveGoalHUD>();
        instance.Build(canvas);
    }

    void Build(Canvas canvas)
    {
        RectTransform root = (RectTransform)canvas.transform;
        group = gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.alpha = 0f;

        Canvas.ForceUpdateCanvases();
        float scale = canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
        safeTop = (Screen.height - Screen.safeArea.yMax) / scale;

        // 札：暗い木の板（右上の一時停止ボタンと重ならない幅）
        //   ★ 2026-12-26 左上（敵の板と同じ所・同じ鉄の枠）
        Image back = BattleSkin.Picture(root, BattleSkin.Board(154, 21, true), "GoalPlate");
        plate = back.rectTransform;
        plate.anchorMin = plate.anchorMax = plate.pivot = new Vector2(0f, 1f);
        plate.sizeDelta = new Vector2(616f, 84f);
        homeY = -safeTop - BattleHUDLayout.Row2Top;   // ★ 2026-10-31 いちばん上はプレイヤーのHP・MP
        plate.anchoredPosition = new Vector2(PlateX, homeY);

        // 左の小さな朱の判子（守・破）
        Image s = UITheme.NewPanel(plate, new Color(0.9f, 0.18f, 0.12f, 0.95f), "Seal");
        Sprite ink = UIArt.Get("Stamps/stamp_rect");
        if (ink != null) { s.sprite = ink; s.type = Image.Type.Simple; }
        else Pix.Apply(s, Pix.Shape.Flat, s.color);
        RectTransform sr = s.rectTransform;
        sr.anchorMin = sr.anchorMax = new Vector2(0f, 0.5f);
        sr.anchoredPosition = new Vector2(48f, 0f);
        sr.sizeDelta = new Vector2(56f, 56f);
        if (ink != null) sr.localRotation = Quaternion.Euler(0f, 0f, -8f);   // ドットの板は傾けない
        seal = UITheme.NewText(sr, "破", 36f, ink != null ? new Color(0.95f, 0.16f, 0.1f) : UITheme.LightText, TextAlignmentOptions.Center, "SealText");
        seal.fontStyle = FontStyles.Bold;
        UITheme.Stretch(seal.rectTransform);

        label = UITheme.NewText(plate, "", 34f, UITheme.Text, TextAlignmentOptions.Left, "Label");
        label.textWrappingMode = TextWrappingModes.NoWrap;
        RectTransform lr = label.rectTransform;
        lr.anchorMin = new Vector2(0f, 0f); lr.anchorMax = new Vector2(1f, 1f);
        lr.offsetMin = new Vector2(100f, 0f); lr.offsetMax = new Vector2(-170f, 0f);

        value = UITheme.NewText(plate, "", 46f, Color.white, TextAlignmentOptions.Right, "Value");
        value.textWrappingMode = TextWrappingModes.NoWrap;
        value.outlineWidth = 0.18f; value.outlineColor = new Color32(8, 11, 22, 255);
        RectTransform vr = value.rectTransform;
        vr.anchorMin = new Vector2(1f, 0f); vr.anchorMax = new Vector2(1f, 1f);
        vr.pivot = new Vector2(1f, 0.5f);
        vr.anchoredPosition = new Vector2(-26f, 0f);
        vr.sizeDelta = new Vector2(170f, 0f);

        // 満たした時の「達成」の判子（札の上に押す）
        //   ★ 2026-11-27 金の板に暗い字（ドットの板は傾けない）
        stamp = UITheme.NewPanel(plate, new Color(0.95f, 0.16f, 0.1f, 0.95f), "Done");
        if (ink != null) { stamp.sprite = ink; stamp.type = Image.Type.Simple; }
        else Pix.Apply(stamp, Pix.Shape.Flat, UITheme.Gold);
        RectTransform dr = stamp.rectTransform;
        dr.anchorMin = dr.anchorMax = new Vector2(0.5f, 0.5f);
        dr.sizeDelta = new Vector2(230f, 92f);
        if (ink != null) dr.localRotation = Quaternion.Euler(0f, 0f, -10f);
        TextMeshProUGUI dt = UITheme.NewText(dr, "達成", 56f, ink != null ? new Color(0.95f, 0.16f, 0.1f) : UITheme.DarkText, TextAlignmentOptions.Center, "DoneText");
        dt.fontStyle = FontStyles.Bold;
        dt.characterSpacing = 16f;
        UITheme.Stretch(dt.rectTransform);
        stamp.gameObject.SetActive(false);
    }

    void Begin(StageScrollManager s, WaveData w)
    {
        stage = s;
        wave = w;
        lastBroken = 0;
        pulse = 0f;
        stamp.gameObject.SetActive(false);
        seal.text = StageCinematics.GoalSeal(w.goal);
        label.text = w.goal == WaveGoal.TimeLimit ? "時間内に倒せ" : w.goal == WaveGoal.Survive ? "生き残れ" :
            (string.IsNullOrEmpty(w.goalTargetName) ? "標的" : w.goalTargetName);
        label.color = Color.Lerp(UITheme.Text, StageCinematics.GoalColor(w.goal), 0.5f);
        Refresh();
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(Enter());
    }

    // 黒い帯の演出が終わる頃に、上から降りてくる
    IEnumerator Enter()
    {
        group.alpha = 0f;
        plate.localScale = Vector3.one;
        yield return new WaitForSecondsRealtime(DelayAfterBanner);
        float t = 0f;
        while (t < 0.35f)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / 0.35f);
            plate.anchoredPosition = new Vector2(PlateX, Mathf.Lerp(homeY + 140f, homeY, EaseOutBack(k)));
            group.alpha = k;
            yield return null;
        }
        plate.anchoredPosition = new Vector2(PlateX, homeY);
        group.alpha = 1f;
        routine = null;
    }

    IEnumerator CompleteRoutine()
    {
        Refresh();
        group.alpha = 1f;
        plate.anchoredPosition = new Vector2(PlateX, homeY);
        stamp.gameObject.SetActive(true);
        RectTransform dr = stamp.rectTransform;
        float t = 0f;
        while (t < 0.2f)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / 0.2f);
            dr.localScale = Vector3.one * Mathf.Lerp(3f, 1f, k * k);
            yield return null;
        }
        dr.localScale = Vector3.one;
        CameraShake.Shake(0.12f, 0.2f);
        Sound.Play(Sound.UiStamp, 1f);
        yield return new WaitForSecondsRealtime(0.8f);
        t = 0f;
        while (t < 0.35f)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / 0.35f);
            plate.anchoredPosition = new Vector2(PlateX, Mathf.Lerp(homeY, homeY + 160f, k * k));
            group.alpha = 1f - k;
            yield return null;
        }
        group.alpha = 0f;
        wave = null;
        routine = null;
        completing = false;
    }

    void Update()
    {
        if (wave == null || stage == null) return;
        Refresh();
        pulse = Mathf.Max(0f, pulse - Time.unscaledDeltaTime * 3f);
        float s = 1f + 0.12f * Mathf.Sin(pulse * Mathf.PI);
        value.rectTransform.localScale = Vector3.one * s;
    }

    void Refresh()
    {
        if (wave == null || stage == null) return;
        if (wave.goal == WaveGoal.Survive || wave.goal == WaveGoal.TimeLimit)
        {
            float left = stage.SurviveLeft;
            int sec = Mathf.CeilToInt(left);
            value.text = $"{sec / 60}:{sec % 60:00}";
            bool hurry = left <= 10f && left > 0f;
            float beat = hurry ? 0.5f + 0.5f * Mathf.Sin(Time.time * 10f) : 0f;
            value.color = hurry ? Color.Lerp(Color.white, new Color(1f, 0.35f, 0.25f), 0.6f + 0.4f * beat) : Color.white;
        }
        else
        {
            int broken = stage.ObjectivesBroken, total = stage.ObjectivesTotal;
            if (broken != lastBroken) { lastBroken = broken; pulse = 1f; }
            value.text = $"{broken} / {total}";
            value.color = broken >= total ? new Color(1f, 0.85f, 0.4f) : Color.white;
        }
    }

    static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        x = Mathf.Clamp01(x);
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }
}
