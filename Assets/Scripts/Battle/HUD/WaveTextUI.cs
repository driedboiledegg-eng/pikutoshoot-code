using UnityEngine;
using TMPro;
using System.Collections;

public class WaveTextUI : MonoBehaviour
{
    [Header("Wave数を表示するテキスト")]
    public TextMeshProUGUI waveText;

    [Header("StageScrollManager")]
    public StageScrollManager stageScrollManager;

    [Header("=== 演出設定 ===")]
    [Tooltip("ポップアップする時の最大スケール")]
    public float popScale = 1.4f;

    [Tooltip("フェードイン・ポップにかかる時間")]
    public float popDuration = 0.3f;

    [Tooltip("文字を表示しておく時間")]
    public float displayDuration = 1.2f;

    [Tooltip("フェードアウトにかかる時間")]
    public float fadeOutDuration = 0.4f;

    // 内部変数
    private int lastShownWaveIndex = -1;
    private CanvasGroup canvasGroup;
    private RectTransform rectTransform;

    void Start()
    {
        // CanvasGroupが無ければ追加する
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();

        rectTransform = GetComponent<RectTransform>();

        // 最初は非表示にしておく
        canvasGroup.alpha = 0f;
    }

    void Update()
    {
        if (stageScrollManager == null) return;
        if (waveText == null) return;

        int current = stageScrollManager.CurrentWaveIndex;

        // Waveが切り替わったタイミングだけ演出を再生
        if (current != lastShownWaveIndex)
        {
            lastShownWaveIndex = current;
            ShowWaveText(current);
        }
    }

    // Wave番号に応じてテキストを設定し、演出を再生する
    void ShowWaveText(int waveIndex)
    {
        if (waveIndex < 0 ||
            waveIndex >= stageScrollManager.waves.Count)
            return;

        WaveData wave = stageScrollManager.waves[waveIndex];
        int current = waveIndex + 1;
        int total = stageScrollManager.waves.Count;

        if (wave.isSpecialWave &&
            !string.IsNullOrEmpty(wave.specialWaveText))
        {
            // 特別演出：専用テキストと色
            waveText.text = wave.specialWaveText;
            waveText.color = wave.specialWaveColor;
        }
        else
        {
            // 通常演出：「Wave 1/3」表示
            waveText.text = $"Wave {current}/{total}";
            waveText.color = Color.white;
        }

        // ★ 2026-10-23：旗が降りてくる演出に変えた（StageCinematics）。前の文字だけの演出は出さない
        waveText.text = "";
        // ★ 2026-10-30：勝利条件（殲滅せよ・生き残れ・破壊せよ）も出す
        if (!Chapter0Tutorial.HidesWaveBanner(waveIndex)) StageCinematics.Wave(waveIndex, total,
            wave.isSpecialWave ? wave.specialWaveText : null,
            wave.isSpecialWave ? wave.specialWaveColor : (Color?)null,
            Chapter0.IsPlaying ? null : stageScrollManager.GoalText(waveIndex), wave.goal);
    }

    // スケールポップ＋フェードの演出本体
    IEnumerator PlayPopAnimation()
    {
        float timer = 0f;

        // ① フェードイン＋拡大（0→popScale→1.0）
        while (timer < popDuration)
        {
            timer += Time.deltaTime;
            float t = timer / popDuration;

            canvasGroup.alpha = Mathf.Lerp(0f, 1f, t);

            // 0→popScale→1.0 のカーブ（オーバーシュート）
            float scale = EvaluatePopCurve(t);
            rectTransform.localScale =
                new Vector3(scale, scale, 1f);

            yield return null;
        }

        rectTransform.localScale = Vector3.one;
        canvasGroup.alpha = 1f;

        // ② 表示維持
        yield return new WaitForSeconds(displayDuration);

        // ③ フェードアウト
        timer = 0f;
        while (timer < fadeOutDuration)
        {
            timer += Time.deltaTime;
            float t = timer / fadeOutDuration;
            canvasGroup.alpha = Mathf.Lerp(1f, 0f, t);
            yield return null;
        }

        canvasGroup.alpha = 0f;
    }

    // 0→popScale→1.0 と動く簡易カーブ
    float EvaluatePopCurve(float t)
    {
        if (t < 0.6f)
        {
            // 0 → popScale（前半で勢いよく拡大）
            float localT = t / 0.6f;
            return Mathf.Lerp(0f, popScale, localT);
        }
        else
        {
            // popScale → 1.0（後半で少し縮んで収まる）
            float localT = (t - 0.6f) / 0.4f;
            return Mathf.Lerp(popScale, 1f, localT);
        }
    }
}