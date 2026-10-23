using UnityEngine;
using UnityEngine.UI;

// ★ タイトルのロゴ：ゆっくりふわっと現れて、静かに上下に揺れる
public class TitleLogoBob : MonoBehaviour
{
    Image img;
    Vector2 home;
    float t;

    void Start()
    {
        img = GetComponent<Image>();
        home = ((RectTransform)transform).anchoredPosition;
    }

    void Update()
    {
        t += Time.deltaTime;
        if (img != null) { Color c = img.color; c.a = Mathf.Clamp01(t / 1.5f); img.color = c; }
        ((RectTransform)transform).anchoredPosition = home + new Vector2(0f, Mathf.Sin(t * 1.2f) * 8f);
    }
}
