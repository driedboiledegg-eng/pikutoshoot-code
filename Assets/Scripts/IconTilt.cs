using UnityEngine;
using UnityEngine.UI;

// ★ アイコンとして出す時だけ、細長い武器の絵を斜め45度に傾けて大きく見せる（2026-10-23）
//   戦闘で回る武器の絵は縦に細長い（弓・槍・枝など）ので、四角い枠ではただの細い線に見える。
//   高さが幅の 2.2 倍以上の絵だけを傾ける（盾・鎌・釣り竿・石・スキルの絵などはそのまま）。
//   絵や大きさが変わったら自動で付け直すので、使い回すカードにも付けたままでよい。
[RequireComponent(typeof(Image))]
public class IconTilt : MonoBehaviour
{
    const float ThinRatio = 2.2f;   // 高さ ÷ 幅 がこれ以上なら傾ける
    const float Angle = -45f;       // 時計回り：穂先・刃が右上に来る
    const float MaxScale = 1.7f;

    Image image;
    Sprite appliedSprite;
    Vector2 appliedSize = new Vector2(-1f, -1f);
    bool applied;

    public static IconTilt Attach(Image image)
    {
        if (image == null) return null;
        IconTilt t = image.GetComponent<IconTilt>();
        if (t == null) t = image.gameObject.AddComponent<IconTilt>();
        t.Refresh();
        return t;
    }

    public static bool IsThin(Sprite s) => s != null && s.rect.height >= s.rect.width * ThinRatio;

    void LateUpdate() => Refresh();

    public void Refresh()
    {
        if (image == null) image = GetComponent<Image>();
        if (image == null) return;
        Vector2 size = image.rectTransform.rect.size;
        if (applied && image.sprite == appliedSprite && size == appliedSize) return;
        applied = true;
        appliedSprite = image.sprite;
        appliedSize = size;

        RectTransform t = image.rectTransform;
        if (!IsThin(appliedSprite))
        {
            t.localRotation = Quaternion.identity;
            t.localScale = Vector3.one;
            return;
        }

        // preserveAspect で枠に収まった絵の大きさ → 45度傾けた時に枠いっぱいになる倍率
        float r = appliedSprite.rect.width / appliedSprite.rect.height;   // 幅 ÷ 高さ（< 1）
        float w = size.x > 1f ? size.x : 100f, h = size.y > 1f ? size.y : 100f;
        float drawnH = Mathf.Min(h, w / r);
        float drawnW = drawnH * r;
        float extent = (drawnH + drawnW) * 0.7071f;            // 傾けた時の縦横の広がり
        float k = Mathf.Min(w, h) / Mathf.Max(0.01f, extent);
        k = Mathf.Clamp(k, 1f, MaxScale);
        t.localRotation = Quaternion.Euler(0f, 0f, Angle);
        t.localScale = new Vector3(k, k, 1f);
    }
}
