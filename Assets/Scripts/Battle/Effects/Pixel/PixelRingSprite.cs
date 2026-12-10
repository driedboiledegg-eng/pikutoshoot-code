using UnityEngine;

// ★ 2026-12-09 ドットの輪の絵を、今の大きさに合った絵へ差し替える（SkillFx.SetDiameter が付ける）
//   大きさ：lossyScale から。縦横の比が違えば（地面に寝かせた輪）その比の絵にする。Dash は回る絵のコマを進める
public class PixelRingSprite : MonoBehaviour
{
    SpriteRenderer sr;

    public static void Fit(SpriteRenderer r, float worldDiameter)
    {
        if (r == null || !PixelRing.TryInfo(r.sprite, out PixelRing.Info i)) { Plain(r); return; }
        if (r.GetComponent<PixelRingSprite>() == null) r.gameObject.AddComponent<PixelRingSprite>();
        int px = PixelRing.Quantize(worldDiameter);
        if (px != i.px) r.sprite = PixelRing.Get(i.style, px, i.aspect, i.frame);
    }

    // 輪でない絵に戻した時：伸ばし方を元に戻す
    public static void Plain(SpriteRenderer r)
    {
        if (r != null && r.drawMode != SpriteDrawMode.Simple && r.GetComponent<PixelRingSprite>() != null) r.drawMode = SpriteDrawMode.Simple;
    }

    void LateUpdate()
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        if (sr == null || !PixelRing.TryInfo(sr.sprite, out PixelRing.Info i)) { Plain(sr); return; }
        Vector3 s = transform.lossyScale;
        float sx = Mathf.Abs(s.x), sy = Mathf.Abs(s.y);
        if (sx < 0.0001f) return;
        int px = PixelRing.Quantize(2f * sx);
        int aspect = Mathf.Abs(sy / sx - 1f) < 0.04f ? 100 : Mathf.Clamp(Mathf.RoundToInt(sy / sx * 20f) * 5, 10, 100);
        int frame = i.style == PixelRing.Style.Dash ? (int)(Time.unscaledTime * 10f) % PixelRing.DashFrames : 0;
        if (px != i.px || aspect != i.aspect || frame != i.frame) sr.sprite = PixelRing.Get(i.style, px, aspect, frame);
        // 寝かせた輪は、縦が短い絵を正方形に伸ばして置く（縦も横も同じドットの細かさになる）
        if (aspect != 100) { if (sr.drawMode != SpriteDrawMode.Sliced) sr.drawMode = SpriteDrawMode.Sliced; sr.size = new Vector2(2f, 2f); }
        else if (sr.drawMode != SpriteDrawMode.Simple) sr.drawMode = SpriteDrawMode.Simple;
    }
}
