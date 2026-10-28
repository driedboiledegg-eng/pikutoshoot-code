using System.Collections.Generic;
using TMPro;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 小さい文字を太くする（2026-10-28）
//   ドットのフォント（DotGothic16）は線が細く、小さい文字が読みにくかった。
//   この大きさ（MaxSize）以下の文字を、太字にする。ドットの形はそのまま、線だけ太くなる。
//   太字はフォントの決まりで字の間が少し広がる（boldSpacing）ので、その分を詰めて、文字の幅は変えない。
//   後から作られる画面の文字にも、ゲームの間ずっと付けていく。見出しなど大きい文字はそのまま
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class SmallTextBold : MonoBehaviour
{
    public const float MaxSize = 32f;
    const float ScanInterval = 0.5f;
    static SmallTextBold instance;
    readonly HashSet<int> done = new HashSet<int>();
    float next;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (instance != null) return;
        GameObject go = new GameObject("SmallTextBold");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<SmallTextBold>();
    }

    void Update()
    {
        if (Time.unscaledTime < next) return;
        next = Time.unscaledTime + ScanInterval;
        TMP_FontAsset dot = GameFonts.Japanese;
        if (dot == null) return;
        foreach (TextMeshProUGUI t in FindObjectsOfType<TextMeshProUGUI>())
        {
            if (t.font != dot) continue;
            float size = t.enableAutoSizing ? t.fontSizeMax : t.fontSize;
            if (size > MaxSize) continue;
            if (!done.Add(t.GetInstanceID())) continue;
            if ((t.fontStyle & FontStyles.Bold) != 0) continue;
            t.fontStyle |= FontStyles.Bold;
            t.characterSpacing -= dot.boldSpacing;   // 太字で広がる字の間を戻す
        }
        if (done.Count > 20000) done.Clear();
    }
}
