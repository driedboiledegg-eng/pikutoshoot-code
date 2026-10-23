using UnityEngine;
using UnityEngine.UI;

// ★ Waveの旗：文字と一緒に、ぽんと大きくなって消える（文字の透明度・大きさをまねる）
public class WaveBannerFollow : MonoBehaviour
{
    public RectTransform target;
    public Image banner;
    CanvasGroup group;

    void LateUpdate()
    {
        if (target == null || banner == null) return;
        if (group == null) group = target.GetComponent<CanvasGroup>();
        transform.localScale = target.localScale;
        Color c = banner.color;
        c.a = group != null ? group.alpha : 1f;
        banner.color = c;
    }
}
