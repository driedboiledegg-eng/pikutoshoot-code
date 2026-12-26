using UnityEngine;

// ★ 2026-12-26 黒羽の群れの小さな影の鴉（CrowPeck）。コードで描いた鴉（CrowFigure）の羽ばたき 1 回分を最初に 1 度だけ絵にして、使い回す
//   本物の鴉と見分けられるように、紫がかった影の色にする
public class SmallCrow : MonoBehaviour
{
    const int Frames = 8, Wide = 80, Tall = 72, Middle = 23;   // Middle：体の真ん中の、足元からの高さ
    const float Beat = 0.42f, DotsPerUnit = 32f;
    static readonly Sprite[] sprites = new Sprite[Frames];
    SpriteRenderer picture;
    float phase;

    public static GameObject Create(Transform parent)
    {
        if (sprites[0] == null) Make();
        GameObject g = new GameObject("SmallCrow");
        g.transform.SetParent(parent, false);
        SmallCrow c = g.AddComponent<SmallCrow>();
        c.picture = g.AddComponent<SpriteRenderer>();
        c.phase = Random.value;
        c.picture.sprite = sprites[0];
        return g;
    }

    void Update() { picture.sprite = sprites[(int)((Time.time / Beat + phase) * Frames) % Frames]; }

    static void Make()
    {
        CrowFigure f = new CrowFigure();
        CodeFigure.Input i = new CodeFigure.Input { dead = -1, bite = -1, grip = -1, enter = -1, sinceCaw = 9 };
        int left = CodeFigure.CenterX - Wide / 2, low = CodeFigure.H - CodeFigure.GroundY + Middle - Tall / 2;
        for (int n = 0; n < Frames; n++)
        {
            CodeFigure.Mover m = new CodeFigure.Mover();
            i.time = CrowFigure.FlapTime * n / Frames;
            f.Draw(m.Step(f.Motion(i), 0.1));
            Color32[] dots = new Color32[Wide * Tall];
            for (int y = 0; y < Tall; y++) for (int x = 0; x < Wide; x++)
            {
                int o = ((low + y) * CodeFigure.W + left + x) * 4;
                dots[y * Wide + x] = new Color32((byte)(f.Pixels[o] * 0.95f), (byte)(f.Pixels[o + 1] * 0.62f), f.Pixels[o + 2], f.Pixels[o + 3]);
            }
            Texture2D t = new Texture2D(Wide, Tall, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            t.SetPixels32(dots); t.Apply(false, true);
            sprites[n] = Sprite.Create(t, new Rect(0, 0, Wide, Tall), new Vector2(0.5f, 0.5f), DotsPerUnit);
            sprites[n].hideFlags = HideFlags.DontSave;
        }
    }
}
