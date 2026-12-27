using UnityEngine;
using System.Collections.Generic;

// ★ 2026-12-26 自分が笛で呼んだ獣の、コードで描いた体（AllyBeast が動かす）
//   敵の狼・猪・鴉と同じ形で、毛が明るく、クルトの面と同じ葉の首輪と白い花を付ける（BallFigure.Friend。2＝群れの長）
//   絵は足元が基準。どちらへ動いたかは自分で見て、歩き・駆け足・向きを決める
public class AllyBeastBody : MonoBehaviour
{
    const float DotsPerUnit = 48f, FeetBelow = 0.28f, DrawEvery = 1f / 31f;
    static readonly Dictionary<string, BallFigure> figures = new Dictionary<string, BallFigure>();
    BallFigure figure; int friend;
    readonly CodeFigure.Mover mover = new CodeFigure.Mover();
    CodeFigure.Input input;
    Texture2D texture;
    SpriteRenderer body, shadow;
    readonly List<SpriteRenderer> pieces = new List<SpriteRenderer>();
    Vector3 last;
    float clock, timer, speed, side = 1f, howledAt = -10f, chargeAt = -10f, chargeFor, rushUntil = -10f, biteAt = -10f, wind, dash, rest;
    long key; bool drawn;

    static BallFigure FigureFor(string prefab)
    {
        if (figures.TryGetValue(prefab, out BallFigure f)) return f;
        f = prefab == "狼" ? new WolfFigure() : prefab == "猪" ? new BoarFigure() : prefab == "鴉" ? (BallFigure)new CrowFigure() : null;
        figures[prefab] = f;
        return f;
    }

    // コードで描く獣でなければ null（傭兵・骸骨などは、前の作り方のまま）
    public static AllyBeastBody Create(GameObject prefab, Transform parent, bool lord)
    {
        BallFigure f = CodeFigureView.Preview != 0 ? FigureFor(prefab.name) : null;
        if (f == null) return null;
        AllyBeastBody b = new GameObject("AllyBody_" + prefab.name).AddComponent<AllyBeastBody>();
        b.transform.SetParent(parent, false);
        b.transform.localPosition = new Vector3(0f, -FeetBelow, 0f);
        b.figure = f; b.friend = lord ? 2 : 1;
        b.texture = new Texture2D(CodeFigure.W, CodeFigure.H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        b.body = b.gameObject.AddComponent<SpriteRenderer>();
        b.body.sprite = Sprite.Create(b.texture, new Rect(0, 0, CodeFigure.W, CodeFigure.H), new Vector2(CodeFigure.CenterX / (float)CodeFigure.W, (CodeFigure.H - CodeFigure.GroundY) / (float)CodeFigure.H), DotsPerUnit, 0, SpriteMeshType.FullRect);
        SpriteRenderer from = prefab.GetComponentInChildren<SpriteRenderer>(true);
        if (from != null) { RenderLayers.Set(b.body, RenderLayers.Get(from)); b.body.sortingOrder = from.sortingOrder + 1; }
        b.shadow = new GameObject("Shadow").AddComponent<SpriteRenderer>();   // 体と一緒に動かさない（せり上がる・震える間も地面に残る）
        b.shadow.transform.SetParent(parent, false);
        b.shadow.transform.localPosition = new Vector3(0f, -FeetBelow, 0f);
        b.shadow.sprite = StolenLoot.GlowSprite();
        RenderLayers.Set(b.shadow, "Shadow");
        float w = f.ShadowWidth * (lord ? 1.4f : 1f) / DotsPerUnit / Mathf.Max(0.01f, b.shadow.sprite.bounds.size.x);
        b.shadow.transform.localScale = new Vector3(w * 1.25f, w * 0.45f, 1f);
        b.shadow.color = Color.clear;
        b.input.dead = b.input.bite = b.input.grip = b.input.enter = -1;
        b.input.sinceTrick = b.input.sinceHop = b.input.sinceRush = b.input.sinceCaw = b.input.sinceHowl = b.input.sinceRear = 10;
        b.last = parent.position; b.clock = Random.value * 3f; b.timer = -Random.value * DrawEvery;
        b.Draw(0f);
        b.body.enabled = false;   // 現れる演出が始まるまで見せない（Show・Join）
        return b;
    }

    // ─── AllyBeast からの合図 ───
    public void Show() => body.enabled = true;
    public void Howl() => howledAt = clock;
    public void Charge(float seconds) { chargeAt = clock; chargeFor = seconds; }
    public void Rush(float seconds) => rushUntil = clock + seconds;
    // かむ・つつく：溜める秒・跳びつく秒・戻る秒
    public void Bite(float w, float d, float r) { biteAt = clock; wind = w; dash = d; rest = r; }
    public void Face(float x)
    {
        float to = x > 0f ? -1f : 1f;   // 絵は左向き
        if (Mathf.Abs(x) < 0.05f || to == side) return;
        side = to; mover.Turned(figure.TurnYaw);
        transform.localScale = new Vector3(side, 1f, 1f);
    }

    // 組み上がる演出（AllyBeast.Assemble）のために、今の絵を 6 つほどに切り分ける。終わったら Join
    public List<SpriteRenderer> Split()
    {
        int l = CodeFigure.W, r = -1, b = CodeFigure.H, t = -1;
        Color32[] dots = texture.GetPixels32();
        for (int y = 0; y < CodeFigure.H; y++) for (int x = 0; x < CodeFigure.W; x++)
            if (dots[y * CodeFigure.W + x].a != 0) { if (x < l) l = x; if (x > r) r = x; if (y < b) b = y; if (y > t) t = y; }
        for (int cy = 0; cy < 2; cy++) for (int cx = 0; cx < 3; cx++)
        {
            int x0 = l + (r + 1 - l) * cx / 3, x1 = l + (r + 1 - l) * (cx + 1) / 3, y0 = b + (t + 1 - b) * cy / 2, y1 = b + (t + 1 - b) * (cy + 1) / 2;
            int n = 0; for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) if (dots[y * CodeFigure.W + x].a != 0) n++;
            if (n < 12) continue;
            SpriteRenderer p = new GameObject("Piece").AddComponent<SpriteRenderer>();
            p.transform.SetParent(transform, false);
            p.transform.localPosition = new Vector3(((x0 + x1) * 0.5f - CodeFigure.CenterX) / DotsPerUnit, ((y0 + y1) * 0.5f - (CodeFigure.H - CodeFigure.GroundY)) / DotsPerUnit, 0f);
            p.sprite = Sprite.Create(texture, new Rect(x0, y0, x1 - x0, y1 - y0), new Vector2(0.5f, 0.5f), DotsPerUnit, 0, SpriteMeshType.FullRect);
            RenderLayers.Set(p, RenderLayers.Get(body)); p.sortingOrder = body.sortingOrder;
            pieces.Add(p);
        }
        body.enabled = false;
        return pieces;
    }
    public void Join()
    {
        foreach (SpriteRenderer p in pieces) if (p != null) { Destroy(p.sprite); Destroy(p.gameObject); }
        pieces.Clear(); body.enabled = true;
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        Vector3 at = transform.parent.position;
        float moved = (at - last).magnitude; last = at;
        Color sc = ActorShadow.ShadowColor; sc.a *= body.enabled && body.maskInteraction == SpriteMaskInteraction.None ? body.color.a : 0f;
        shadow.color = Color.Lerp(shadow.color, sc, 1f - Mathf.Exp(-10f * dt));
        if (pieces.Count > 0) return;   // 切り分けている間は、絵を変えない
        clock += dt;
        speed = Mathf.Lerp(speed, moved / dt, 1f - Mathf.Exp(-12f * dt));
        bool walking = speed > (input.walking ? 0.12f : 0.3f);
        if (!walking && input.walking) input.idle = 0;
        input.walking = walking; input.idle += dt; input.time = clock;
        input.rush = clock < rushUntil;
        input.distance += (input.walking || input.rush) ? moved * DotsPerUnit : 0f;
        input.pace = speed; input.climb = 0; if (input.walking || input.rush) input.phase += moved * DotsPerUnit / figure.Cycle(speed);
        input.sinceHowl = clock - howledAt;
        float c = clock - chargeAt; input.charge = c < chargeFor && !input.rush ? Mathf.Clamp01(c / chargeFor) + 0.01f : 0f;
        float a = clock - biteAt;
        input.bite = a >= wind + dash + rest ? -1 : a < wind ? 0.55f * a / wind : a < wind + dash ? 0.55f + 0.21f * (a - wind) / dash : 0.76f + 0.24f * (a - wind - dash) / rest;
        timer += dt;
        Draw(dt);
    }

    void Draw(float dt)
    {
        CodeFigure.Shot shot = mover.Step(figure.Motion(input), dt);
        if (drawn && timer < DrawEvery) return;
        long k = shot.Key();
        if (drawn && k == key) return;
        key = k; timer = 0f; drawn = true;
        figure.Friend = friend;   // 同じ筆を、普通の仲間と群れの長で使い回す
        figure.Draw(shot);
        texture.LoadRawTextureData(figure.Pixels);
        texture.Apply(false, false);
    }

    void OnDestroy()
    {
        foreach (SpriteRenderer p in pieces) if (p != null) Destroy(p.sprite);
        if (body != null) Destroy(body.sprite);
        Destroy(texture);
    }
}
