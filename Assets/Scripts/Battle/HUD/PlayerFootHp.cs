using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 自機の足元の HP の弧（2026-12-26）
//   戦いの間、目は敵と自機を見ている。HP を読みに画面の隅へ行かなくて済むように、水面に寝た弧で残りを見せる
//   ・数字は出さない（目の端では読めない）。残りは明るく、減った所は暗く。減った瞬間だけ太く光る。3 割を切ると赤
//   HPBarUI が作る。絵は値が変わった時だけ描き直す
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class PlayerFootHp : MonoBehaviour
{
    const int W = 84, H = 40;
    const float PerUnit = 38.7f;      // 1 ドット＝背景・画面の部品と同じ見た目の粗さ
    const float From = 2.88f, To = 0.26f, Radius = 33f;
    PlayerController player;
    SpriteRenderer sr;
    Texture2D tex;
    readonly Color32[] px = new Color32[W * H];
    float lag = 1f, last = 1f, hurt;
    int key = -1;

    public static void Create(PlayerController p)
    {
        if (p == null) return;
        GameObject g = new GameObject("PlayerFootHp");
        PlayerFootHp f = g.AddComponent<PlayerFootHp>();
        f.player = p;
        f.tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        f.sr = g.AddComponent<SpriteRenderer>();
        f.sr.sprite = Sprite.Create(f.tex, new Rect(0, 0, W, H), new Vector2(0.5f, 1f), PerUnit);
        SpriteRenderer body = p.GetComponentInChildren<SpriteRenderer>();
        if (body != null) { RenderLayers.Set(f.sr, RenderLayers.Get(body)); f.sr.sortingOrder = body.sortingOrder - 2; }
        else RenderLayers.Set(f.sr, "Effect");
        f.last = f.lag = p.HPRatio;
    }

    void OnDestroy() { if (tex != null) { if (sr != null) Destroy(sr.sprite); Destroy(tex); } }

    void LateUpdate()
    {
        if (player == null) { Destroy(gameObject); return; }
        float hp = Mathf.Clamp01(player.HPRatio), dt = Time.unscaledDeltaTime;
        if (hp < last - 0.001f) hurt = 1.2f;
        last = hp;
        hurt = Mathf.Max(0f, hurt - dt);
        if (lag < hp) lag = hp;
        else if (hurt < 0.7f) lag = Mathf.MoveTowards(lag, hp, dt * 0.6f);
        sr.enabled = hp > 0f && !PlayerController.Downed && !StageCinematics.BossBusy;
        transform.position = player.transform.position;
        // 描く形が前と同じなら、絵はそのまま
        int now = Mathf.RoundToInt(hp * 150f) + Mathf.RoundToInt(lag * 150f) * 151 + (hurt > 0f ? 1 + (int)(Time.unscaledTime * 12f) % 2 : 0) * 23000;
        if (now != key) { key = now; Draw(hp); }
    }

    void Draw(float hp)
    {
        System.Array.Clear(px, 0, px.Length);
        bool hot = hurt > 0f, low = hp < 0.3f, blink = hot && (int)(Time.unscaledTime * 12f) % 2 == 0;
        int thick = hot ? 4 : 3;
        Color32 ink = BattleSkin.Ink, empty = new Color32(44, 34, 38, 255), cream = new Color32(244, 226, 180, 255);
        Color32 a = low ? new Color32(255, 106, 80, 255) : new Color32(76, 192, 80, 255), b = low ? new Color32(255, 150, 110, 255) : new Color32(166, 244, 134, 255);
        for (int i = 0; i <= 150; i++)
        {
            float u = i / 150f, ang = Mathf.Lerp(From, To, u), c = Mathf.Cos(ang), s = Mathf.Sin(ang);
            for (int r = -1; r <= thick; r++)
            {
                bool edge = r < 0 || r == thick || i < 2 || i > 148;
                Color32 col = edge ? ink : u <= hp ? (blink ? new Color32(255, 255, 255, 255) : r < 1 ? a : b) : u <= lag ? cream : empty;
                int x = Mathf.RoundToInt(W / 2f + c * (Radius + r)), y = Mathf.RoundToInt(3f + s * (Radius + r) * 0.6f);
                if (x >= 0 && x < W && y >= 0 && y < H) px[(H - 1 - y) * W + x] = col;
            }
        }
        tex.SetPixels32(px); tex.Apply();
    }
}
