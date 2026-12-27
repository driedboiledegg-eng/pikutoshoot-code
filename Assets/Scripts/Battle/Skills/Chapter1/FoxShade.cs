using UnityEngine;

// ★ 2026-12-26 化かしの写しの狐の絵（SkillDecoy）。コードで描いた狐（FoxFigure）の駆け足 1 回分と首かしげを、最初に 1 度だけ絵にして使い回す（毎コマ描かないので軽い）
//   本物との見分け方：少し色が沈み、目の光が無い（影も無い）
public class FoxShade : MonoBehaviour
{
    const int Run = 8, Wide = 96, Tall = 84, Low = 8;   // Low：足元より下に取る余白
    const float Dots = 48f;
    static readonly Sprite[] sprites = new Sprite[Run + 2];
    public SpriteRenderer Picture { get; private set; }
    float phase, tilt;

    public static FoxShade Create(Transform parent, SpriteRenderer like, Vector3 feet, float side)
    {
        if (sprites[0] == null) Make();
        FoxShade f = new GameObject("FoxShade").AddComponent<FoxShade>();
        f.transform.SetParent(parent, false); f.transform.localPosition = feet;
        f.Picture = f.gameObject.AddComponent<SpriteRenderer>();
        f.Picture.sortingLayerID = like.sortingLayerID; f.Picture.sortingOrder = like.sortingOrder; f.Picture.sprite = sprites[Run];
        f.Face(side);
        return f;
    }
    void Face(float side) => transform.localScale = new Vector3(side, 1f, 1f);

    // step：この間に進んだ分（ユニット）。0 なら止まって首をかしげる
    public void Move(Vector2 step, float dt)
    {
        if (step.sqrMagnitude > 1e-7f)
        {
            if (Mathf.Abs(step.x) > Mathf.Abs(step.y) * 0.25f) Face(step.x < 0f ? 1f : -1f);
            phase = (phase + step.magnitude * Dots / 52f) % 1f; tilt = 0f; Picture.sprite = sprites[(int)(phase * Run) % Run];
        }
        else { tilt += dt; Picture.sprite = sprites[Run + (tilt % 1.1f < 0.6f ? 0 : 1)]; }
    }

    static void Make()
    {
        FoxFigure f = new FoxFigure();
        int left = CodeFigure.CenterX - Wide / 2, low = CodeFigure.H - CodeFigure.GroundY - Low;
        for (int n = 0; n < sprites.Length; n++)
        {
            CodeFigure.Input i = new CodeFigure.Input { dead = -1, bite = -1, grip = -1, enter = -1, sinceTrick = 9, time = 1, pace = 2.1, walking = n < Run, phase = n / (double)Run, idle = n == Run ? .8 : 2 };
            CodeFigure.Shot shot = new CodeFigure.Mover().Step(f.Motion(i), 0.1); shot.pose.light = 1;   // 目の光を消す
            f.Draw(shot);
            Color32[] dots = new Color32[Wide * Tall];
            for (int y = 0; y < Tall; y++) for (int x = 0; x < Wide; x++)
            {
                int o = ((low + y) * CodeFigure.W + left + x) * 4; byte a = f.Pixels[o + 3];
                dots[y * Wide + x] = new Color32((byte)(f.Pixels[o] * 0.72f + 6), (byte)(f.Pixels[o + 1] * 0.74f + 8), (byte)(f.Pixels[o + 2] * 0.82f + 14), a);
            }
            Texture2D t = new Texture2D(Wide, Tall, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            t.SetPixels32(dots); t.Apply(false, true);
            sprites[n] = Sprite.Create(t, new Rect(0, 0, Wide, Tall), new Vector2(0.5f, Low / (float)Tall), Dots, 0, SpriteMeshType.FullRect); sprites[n].hideFlags = HideFlags.DontSave;
        }
    }
}
