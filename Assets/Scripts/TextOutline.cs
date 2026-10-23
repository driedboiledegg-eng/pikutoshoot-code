using UnityEngine;
using TMPro;

// ★ 文字の縁取りを安全に付ける（2026-10-23）
//   作ったばかり・非表示のままの文字は、まだ材質（マテリアル）が無く、縁取りを設定すると止まる（NullReference）。
//   その時は印だけ付けておき、表示された時に付ける
public class TextOutline : MonoBehaviour
{
    float width;
    Color32 color;

    public static void Set(TMP_Text text, float width, Color32 color)
    {
        if (text == null) return;
        if (text.fontSharedMaterial != null && text.isActiveAndEnabled)
        {
            Apply(text, width, color);
            return;
        }
        TextOutline o = text.GetComponent<TextOutline>();
        if (o == null) o = text.gameObject.AddComponent<TextOutline>();
        o.width = width;
        o.color = color;
        if (o.isActiveAndEnabled) o.TryApply();
    }

    static void Apply(TMP_Text text, float width, Color32 color)
    {
        text.outlineWidth = width;
        text.outlineColor = color;
    }

    void OnEnable() { TryApply(); }
    void Start() { TryApply(); }

    void TryApply()
    {
        TMP_Text t = GetComponent<TMP_Text>();
        if (t == null || t.fontSharedMaterial == null) return;
        Apply(t, width, color);
        Destroy(this);
    }
}
