using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ コードで描く敵の、見せるための 1 体（2026-12-25。敵の詳細 EnemyTapDetail）
//   戦いの体とは別に、立ち姿（待っている時の動き）を自分の時計で描く。時間を止めても息をして、
//   戦いの途中の形・傷の点滅・縁の光は写らない
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class CodeFigurePortrait
{
    readonly CodeFigure figure;
    readonly CodeFigure.Mover mover = new CodeFigure.Mover();
    readonly Texture2D texture;
    readonly bool awake;
    double clock; float wait; long key; bool drawn;

    public Sprite Sprite { get; }
    public RectInt Body { get; private set; }   // 開いた時に描かれている所（絵の左下から。ドット）

    public CodeFigurePortrait(CodeFigure figure, bool awake)
    {
        this.figure = figure; this.awake = awake;
        texture = new Texture2D(CodeFigure.W, CodeFigure.H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
        Sprite = Sprite.Create(texture, new Rect(0, 0, CodeFigure.W, CodeFigure.H), new Vector2(CodeFigure.CenterX / (float)CodeFigure.W, (CodeFigure.H - CodeFigure.GroundY) / (float)CodeFigure.H), 1f, 0, SpriteMeshType.FullRect);
        Sprite.hideFlags = HideFlags.DontSave;
        Draw(0f);
        figure.Bounds(out int x, out int y, out int w, out int h);
        Body = new RectInt(x, y, w, h);
    }

    public void Tick(float dt)
    {
        clock += dt; wait += dt;
        if (wait < 1f / 31f) return;
        Draw(wait); wait = 0f;
    }

    void Draw(float dt)
    {
        CodeFigure.Input i = new CodeFigure.Input { time = clock, idle = clock, awake = awake, dead = -1, bite = -1, grip = -1, enter = -1 };
        i.sincePuff = i.sinceTrick = i.sinceCaw = i.sinceHowl = i.sinceRear = i.sinceHop = i.sinceRush = i.sinceAim = i.sinceRelease = i.sinceLower = i.sinceVolley = i.sinceStrike = 10 + clock;
        CodeFigure.Shot shot = mover.Step(figure.Motion(i), dt);
        long k = shot.Key();
        if (drawn && k == key) return;
        key = k; drawn = true;
        figure.Draw(shot);
        texture.LoadRawTextureData(figure.Pixels);
        texture.Apply(false, false);
    }

    public void Dispose() { Object.Destroy(Sprite); Object.Destroy(texture); }
}
