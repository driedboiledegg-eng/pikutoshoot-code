using UnityEngine;

// ★ 本のページがめくれる途中の絵を一瞬はさむ（2026-12-08。獣使いの手引書。WeaponData.pageFrames）
//   Show(絵, 途中の絵, 最後の絵, 秒)：途中の絵を出し、秒が過ぎたら最後の絵へ。続けて呼ばれたら、最後の絵を差し替える
//   時間は止めた演出の中でも進むよう、実際の秒で数える
public class PageFlip : MonoBehaviour
{
    SpriteRenderer sr;
    Sprite final;
    float until;

    public static void Show(SpriteRenderer sr, Sprite interim, Sprite finalSprite, float seconds)
    {
        if (sr == null) return;
        PageFlip f = sr.GetComponent<PageFlip>();
        if (f == null) f = sr.gameObject.AddComponent<PageFlip>();
        f.sr = sr;
        f.final = finalSprite;
        f.until = Time.unscaledTime + seconds;
        if (interim != null) sr.sprite = interim;
        f.enabled = true;
    }

    // めくっている途中なら、行き先の絵（無ければ null）
    public static Sprite Pending(SpriteRenderer sr)
    {
        PageFlip f = sr != null ? sr.GetComponent<PageFlip>() : null;
        return f != null && f.enabled ? f.final : null;
    }

    public static void Cancel(SpriteRenderer sr)
    {
        PageFlip f = sr != null ? sr.GetComponent<PageFlip>() : null;
        if (f != null) f.enabled = false;
    }

    void LateUpdate()
    {
        if (Time.unscaledTime < until) return;
        if (sr != null && final != null) sr.sprite = final;
        enabled = false;
    }
}
