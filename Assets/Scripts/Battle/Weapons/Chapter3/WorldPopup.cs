using TMPro;
using UnityEngine;

// ★ 2026-10-30：戦場に短い文字を浮かべる（「砕けた！」など）。少し跳ねて上がり、消える
public class WorldPopup : MonoBehaviour
{
    TextMeshPro text;
    float born;
    Vector3 start;
    const float Life = 0.9f;

    public static void Show(Vector3 pos, string message, Color color, float size = 3.2f)
    {
        GameObject go = new GameObject("Popup_" + message);
        go.transform.position = pos;
        TextMeshPro t = go.AddComponent<TextMeshPro>();
        if (GameFonts.Japanese != null)
        {
            t.font = GameFonts.Japanese;
            if (GameFonts.Japanese.material != null) t.fontSharedMaterial = GameFonts.Japanese.material;
        }
        t.text = message;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.outlineWidth = 0.25f;
        t.outlineColor = new Color32(30, 15, 8, 255);
        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        if (mr != null) { RenderLayers.Set(mr, "Effect"); mr.sortingOrder = 80; }
        WorldPopup p = go.AddComponent<WorldPopup>();
        p.text = t;
        p.born = Time.time;
        p.start = pos;
    }

    void Update()
    {
        float k = (Time.time - born) / Life;
        if (k >= 1f) { Destroy(gameObject); return; }
        float pop = k < 0.15f ? Mathf.Lerp(1.6f, 1f, k / 0.15f) : 1f;
        transform.localScale = Vector3.one * pop;
        transform.position = start + new Vector3(0f, 0.5f * Mathf.Sqrt(k), 0f);
        if (text != null) text.alpha = k > 0.6f ? 1f - (k - 0.6f) / 0.4f : 1f;
    }
}
