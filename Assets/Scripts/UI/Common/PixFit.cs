using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 枠つきの板（Pix の Frame／Raised／Solid／Well／Slot）を、板の大きさに合うドットの大きさにする（2026-11-26）
//
//   9 スライスの縁は、板が縁より小さいとつぶれる。そこで板の短い辺を見て、ドットの大きさを選ぶ
//     44 以上＝1 ドット 4 単位 ／ 20 以上＝2 単位 ／ それより小さい＝1 単位
//   UITheme.NewPanel・HomeKit.Box など「色で面を選ぶ」入口が自動で付ける。
//   大きさを自分で決めたい所は Pix.Apply(…, small) を使い、これは付けない。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
[RequireComponent(typeof(Image))]
public class PixFit : UIBehaviour
{
    Image img;

    public static void Add(Image image)
    {
        if (image == null) return;
        PixFit f = image.GetComponent<PixFit>();
        if (f == null) f = image.gameObject.AddComponent<PixFit>();
        f.img = image;
        f.Fit();
    }

    protected override void OnEnable() { base.OnEnable(); Fit(); }
    protected override void OnRectTransformDimensionsChange() { Fit(); }

    public void Fit()
    {
        if (img == null) img = GetComponent<Image>();
        if (img == null || img.type != Image.Type.Sliced || !Pix.IsPlate(img.sprite)) return;
        Rect r = img.rectTransform.rect;
        float m = Mathf.Min(r.width, r.height);
        if (m <= 0.01f) return;
        float mul = m >= 44f ? 1f : m >= 20f ? 2f : 4f;
        if (!Mathf.Approximately(img.pixelsPerUnitMultiplier, mul)) img.pixelsPerUnitMultiplier = mul;
    }
}
