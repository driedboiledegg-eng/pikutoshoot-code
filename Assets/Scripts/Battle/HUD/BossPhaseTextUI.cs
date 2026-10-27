using UnityEngine;
using TMPro;
using System.Collections;

// ボスのフェーズ移行時に表示するテキストの演出
// WaveTextUIと似た仕組みのスケールポップ演出
public class BossPhaseTextUI : MonoBehaviour
{
    [Header("=== 表示テキスト ===")]
    public TextMeshProUGUI phaseText;

    [Header("=== 演出設定 ===")]
    public float popScale = 1.4f;
    public float popDuration = 0.3f;
    public float displayDuration = 1.5f;
    public float fadeOutDuration = 0.4f;

    private CanvasGroup canvasGroup;
    private RectTransform rectTransform;

    void Start()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();

        rectTransform = GetComponent<RectTransform>();
        canvasGroup.alpha = 0f;
    }

    // フェーズテキストを表示する（BossControllerから呼ばれる）
    public void ShowPhaseText(string text, Color color)
    {
        if (phaseText == null) return;

        phaseText.text = text;
        phaseText.color = color;

        StopAllCoroutines();
        StartCoroutine(PlayPopAnimation());
    }

    IEnumerator PlayPopAnimation()
    {
        float timer = 0f;

        while (timer < popDuration)
        {
            timer += Time.deltaTime;
            float t = timer / popDuration;

            canvasGroup.alpha = Mathf.Lerp(0f, 1f, t);

            float scale = EvaluatePopCurve(t);
            rectTransform.localScale =
                new Vector3(scale, scale, 1f);

            yield return null;
        }

        rectTransform.localScale = Vector3.one;
        canvasGroup.alpha = 1f;

        yield return new WaitForSeconds(displayDuration);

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

    float EvaluatePopCurve(float t)
    {
        if (t < 0.6f)
        {
            float localT = t / 0.6f;
            return Mathf.Lerp(0f, popScale, localT);
        }
        else
        {
            float localT = (t - 0.6f) / 0.4f;
            return Mathf.Lerp(popScale, 1f, localT);
        }
    }
}