using UnityEngine;

// ★ 2026-12-27 村長の体から落ちた上着（CoatFigure の絵）。落ちて山になり、少し暗くなって、その場に残る。敵より下に描く
public class FallenCoat : MonoBehaviour
{
    const float Seconds = 0.62f;
    CoatFigure figure; Texture2D texture; SpriteRenderer sr; float age, last = -1f; bool landed, quiet; Vector3 from, to;

    public static FallenCoat Drop(Vector3 at, Vector3 land, int kind, float facing, string layer, int order, float ppu, float size, bool lying)
    {
        FallenCoat c = new GameObject("FallenCoat").AddComponent<FallenCoat>(); c.figure = new CoatFigure { Kind = kind }; c.from = at; c.to = land;
        c.texture = new Texture2D(CodeFigure.W, CodeFigure.H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        c.sr = c.gameObject.AddComponent<SpriteRenderer>(); c.sr.sprite = Sprite.Create(c.texture, new Rect(0, 0, CodeFigure.W, CodeFigure.H), new Vector2(CodeFigure.CenterX / (float)CodeFigure.W, (CodeFigure.H - CodeFigure.GroundY) / (float)CodeFigure.H), ppu);
        RenderLayers.Set(c.sr, layer); c.sr.sortingOrder = order; c.transform.localScale = new Vector3(facing * size, size, 1f); if (lying) { c.age = Seconds; c.quiet = true; } c.Tick(); return c;
    }
    void Update() { if (!landed) { age += Time.deltaTime; Tick(); } else if (age < 3f) { age += Time.deltaTime; sr.color = Color.Lerp(Color.white, new Color(0.93f, 0.9f, 0.94f), Mathf.Clamp01((age - Seconds) / 1.4f)); } }
    void Tick()
    {
        float u = Mathf.Clamp01(age / Seconds); transform.position = Vector3.Lerp(from, to, u);
        if (u - last > 0.045f || u >= 1f) { last = u; figure.Fall = u; figure.Draw(default); texture.LoadRawTextureData(figure.Pixels); texture.Apply(false, false); }
        if (u < 1f) return; landed = true; figure = null; if (quiet) return;
        WildDots.Kick(to + Vector3.up * 0.04f, Vector2.up * 0.3f, 9, 1.3f, 0.9f); Sound.Play(Sound.EnemyWindup, 0.3f, null, 0.08f, 0.05f);
    }
    void OnDestroy() { if (sr != null && sr.sprite != null) Destroy(sr.sprite); if (texture != null) Destroy(texture); }
}
