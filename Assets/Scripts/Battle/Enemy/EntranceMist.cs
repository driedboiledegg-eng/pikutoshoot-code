using UnityEngine;

// ★ 2026-12-26 ボスの登場の霧（浅瀬の弓長。docs/WORLD_DECISIONS.md「弓長の演出を作る順番」）
//   敵の後ろと前に 1 枚ずつ、カメラに付いて動く霧の絵を出す。止めた時間の中でも流れる。模様は MistField が計算する
public class EntranceMist : MonoBehaviour
{
    const float Ppu = 16f, DrawEvery = 1f / 31f;
    MistField field;
    Texture2D back, front;
    SpriteRenderer backSr, frontSr;
    Camera cam;
    float clock, timer = 1f;
    [System.NonSerialized] public Vector3 feet;
    [System.NonSerialized] public float amount, open = -1f;   // 濃さ・退き始めてからの秒（まだなら負）

    public static EntranceMist Spawn(Vector3 feet)
    {
        EntranceMist m = new GameObject("EntranceMist").AddComponent<EntranceMist>();
        m.cam = Camera.main; m.feet = feet;
        float h = (m.cam != null ? m.cam.orthographicSize : 7.6f) * 2f + 1f, w = h * (m.cam != null ? m.cam.aspect : 0.5f) + 0.5f;
        m.field = new MistField(Mathf.Clamp(Mathf.CeilToInt(w * Ppu), 32, 256), Mathf.Clamp(Mathf.CeilToInt(h * Ppu), 32, 320), 1f / Ppu);
        m.backSr = m.Layer("Back", -50, out m.back); m.frontSr = m.Layer("Front", 200, out m.front);
        m.LateUpdate();
        return m;
    }
    SpriteRenderer Layer(string name, int order, out Texture2D tex)
    {
        tex = new Texture2D(field.W, field.H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        SpriteRenderer sr = new GameObject(name).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(transform, false);
        sr.sprite = Sprite.Create(tex, new Rect(0, 0, field.W, field.H), Vector2.zero, Ppu, 0, SpriteMeshType.FullRect);
        RenderLayers.Set(sr, "Enemy");
        sr.sortingOrder = order;
        return sr;
    }

    void LateUpdate()
    {
        clock += Time.unscaledDeltaTime; timer += Time.unscaledDeltaTime;
        if (timer < DrawEvery) return;   // 絵と置き場所は一緒に変える（模様は世界に貼り付いて見える）
        timer = 0f;
        Vector3 c = cam != null ? cam.transform.position : feet;
        Vector3 at = new Vector3(Mathf.Floor(c.x * Ppu) / Ppu - field.W * 0.5f / Ppu, Mathf.Floor(c.y * Ppu) / Ppu - field.H * 0.5f / Ppu, 0f);
        transform.position = at;
        // 映る所だけ計算する（寄っている間は 4 分の 1 ほど）。揺れ・寄りの動きの分、少し広め
        float halfH = (cam != null ? cam.orthographicSize : 99f) * Ppu + 12f, halfW = halfH * (cam != null ? cam.aspect : 1f) + 12f;
        int mx = field.W / 2, my = field.H / 2, rx = Mathf.CeilToInt(halfW), ry = Mathf.CeilToInt(halfH);
        field.Fill(at.x - feet.x, at.y - feet.y, clock, Mathf.Clamp01(amount), open, mx - rx, my - ry, mx + rx, my + ry);
        back.LoadRawTextureData(field.Back); back.Apply(false, false);
        front.LoadRawTextureData(field.Front); front.Apply(false, false);
    }

    void OnDestroy()
    {
        if (backSr != null && backSr.sprite != null) Destroy(backSr.sprite);
        if (frontSr != null && frontSr.sprite != null) Destroy(frontSr.sprite);
        if (back != null) Destroy(back);
        if (front != null) Destroy(front);
    }
}
