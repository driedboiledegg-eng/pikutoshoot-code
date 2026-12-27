using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ ボスの本当の姿の 1 枚（2026-12-25 開発者「黒塗りしたものを出し、ストーリーが進んだら黒塗りが剥げて本当の立ち絵が見える」）
//   敵の詳細（EnemyTapDetail）の奥に出す。絵は Assets/Resources/BossArt/<敵の名前>.png（docs/BOSS_ART_PROMPTS.md）
//   知覚の状態で見え方が変わる（docs/STORY_IMPL.md §1）：
//     Intact（〜6 章）  ＝ 黒塗り。輪郭だけ
//     Unstable（7〜8 章）＝ 黒塗りの所々が、ときどき一瞬だけ透ける
//     Broken（9 章の反転の後）＝ そのボスを初めて見た時に 1 度だけ黒が剥がれ落ち、次からは初めから見える
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
[RequireComponent(typeof(RawImage))]
public class BossPortrait : MonoBehaviour
{
    const float PeelDelay = 0.55f, PeelSeconds = 1.9f;
    const int Chips = 44;

    class Chip { public RectTransform r; public Image image; public Vector2 pos, speed; public float life; }

    RawImage picture;
    Material material;
    PerceptionState state;
    bool peeling;
    float shown, nextGlimpse, glimpseEnd, spawn;
    readonly List<Chip> chips = new List<Chip>();
    int nextChip;

    public static BossPortrait Create(RectTransform parent)
    {
        BossPortrait p = UITheme.NewRect("Art", parent).gameObject.AddComponent<RawImage>().gameObject.AddComponent<BossPortrait>();
        p.picture = p.GetComponent<RawImage>();
        p.material = new Material(Resources.Load<Shader>("Shaders/BossInk"));
        p.picture.material = p.material;
        return p;
    }

    public RectTransform Rect => picture.rectTransform;
    public static Texture2D Find(string enemyId) => Resources.Load<Texture2D>("BossArt/" + enemyId.Normalize());

    // 絵を替えて、初めの状態にする
    public void Show(string enemyId, Texture2D texture, Vector2 size, PerceptionState? view = null)
    {
        gameObject.SetActive(texture != null);
        foreach (Chip c in chips) { c.life = 0f; c.image.enabled = false; }
        if (texture == null) return;
        picture.texture = texture;
        Texture2D shade = Find(enemyId + "_影");   // ★ 2026-12-27 黒塗りの間の形（人の頭だと分からないように。Tools/make_boss_shade.py）
        material.SetTexture("_ShadeTex", shade != null ? shade : texture);
        Rect.sizeDelta = size;
        material.SetVector("_Cells", new Vector4(Mathf.Round(size.x / BattleSkin.Dot), Mathf.Round(size.y / BattleSkin.Dot), 0f, 0f));

        state = view ?? StoryProgress.CurrentStagePerception;   // 図鑑は、進んだ章での見え方
        shown = 0f; spawn = 0f;
        nextGlimpse = Random.Range(0.8f, 2f); glimpseEnd = 0f;
        string flag = "true_form_" + enemyId;
        peeling = state == PerceptionState.Broken && (StorySettings.Instance.debugOverride || !StoryProgress.HasFlag(flag));
        if (peeling) StoryProgress.SetFlag(flag);
        SetPeel(state == PerceptionState.Broken && !peeling ? 1f : 0f);
    }

    void SetPeel(float p) => material.SetFloat("_Peel", p);

    // 時間がほぼ止まっている間も動く
    public void Tick(float dt)
    {
        if (!gameObject.activeSelf) return;
        shown += dt;
        if (peeling)
        {
            float k = Mathf.Clamp01((shown - PeelDelay) / PeelSeconds);
            SetPeel(k * k * (3f - 2f * k));
            if (k > 0f && k < 1f) for (spawn += dt * 34f; spawn >= 1f; spawn -= 1f) Fall(k);
            if (k >= 1f) peeling = false;
        }
        else if (state == PerceptionState.Unstable)
        {
            if (shown >= nextGlimpse) { glimpseEnd = shown + Random.Range(0.07f, 0.16f); nextGlimpse = shown + Random.Range(2.5f, 7f); SetPeel(Random.Range(0.42f, 0.62f)); }
            else if (glimpseEnd > 0f && shown >= glimpseEnd) { glimpseEnd = 0f; SetPeel(0f); }
        }
        foreach (Chip c in chips)
        {
            if (c.life <= 0f) continue;
            c.life -= dt;
            c.speed.y -= 1100f * dt;
            c.pos += c.speed * dt;
            c.image.enabled = c.life > 0f;
            c.image.color = new Color(0.05f, 0.07f, 0.08f, Mathf.Clamp01(c.life * 3f));
            c.r.anchoredPosition = new Vector2(Snap(c.pos.x), Snap(c.pos.y));
        }
    }

    // 剥がれた黒の欠片が落ちる。今剥がれている辺り（初めは外側、終わりは顔の近く）から
    void Fall(float k)
    {
        Chip c;
        if (chips.Count < Chips)
        {
            c = new Chip { image = BattleSkin.Picture(Rect, BattleSkin.White, "Chip") };
            c.r = c.image.rectTransform; c.image.raycastTarget = false;
            c.r.anchorMin = c.r.anchorMax = Vector2.zero;
            chips.Add(c);
        }
        else c = chips[nextChip = (nextChip + 1) % chips.Count];
        Vector2 size = Rect.sizeDelta;
        float a = Random.Range(0f, Mathf.PI * 2f), far = Mathf.Lerp(0.42f, 0.05f, k) * Random.Range(0.6f, 1f);
        c.pos = new Vector2((0.5f + Mathf.Cos(a) * far * 0.6f) * size.x, Mathf.Clamp01(0.78f + Mathf.Sin(a) * far) * size.y);
        c.speed = new Vector2(Random.Range(-90f, 90f), Random.Range(20f, 160f));
        c.r.sizeDelta = new Vector2(Random.Range(2, 6), Random.Range(2, 7)) * BattleSkin.Dot;
        c.life = Random.Range(0.5f, 0.9f);
    }

    static float Snap(float v) => Mathf.Round(v / BattleSkin.Dot) * BattleSkin.Dot;

    void OnDestroy() { if (material != null) Destroy(material); }
}
