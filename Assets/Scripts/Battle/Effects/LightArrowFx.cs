using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-15 曙光の王弓の構え（エルフの王子の分身・奪った自分）：矢を持たずに弦を引くと、指（弦の真ん中）から弓の握りへ、
//   金の光が伸びて光の矢になる。引くほど長く明るく、ちらちら揺れる → 放つ瞬間に弾けて消える（Pop）
//   弓（bow）の向き・弦の引き（BowString.pull）について回る。矢の絵（WeaponData.partSprites[0]＝光の矢の絵）を金色に光らせ、後ろにぼんやりした金の光
//   ★ 2026-12-15 ただの棒だと弱く見えた（開発者「光の矢は矢の素材を金色に発光させたものに」）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class LightArrowFx : MonoBehaviour
{
    public static readonly Color Gold = new Color(1f, 0.88f, 0.5f, 1f);
    SpriteRenderer bow, core, glow, tip;
    BowString str;
    Vector4 ends;
    float t, life, size;
    bool popped;
    public bool unscaled;   // 登場の芝居（時間を止めている間）は実際の時間で伸びる

    bool art;
    public static LightArrowFx Spawn(SpriteRenderer bow, float duration, bool enemy, Vector4 ends, Sprite arrowArt = null)
    {
        if (bow == null || bow.sprite == null) return null;
        GameObject o = new GameObject("LightArrow");
        LightArrowFx f = o.AddComponent<LightArrowFx>();
        f.bow = bow; f.life = Mathf.Max(0.15f, duration); f.size = enemy ? 1.2f : 1f; f.ends = ends;
        f.str = bow.GetComponentInChildren<BowString>();
        string layer = SortingLayer.IDToName(bow.sortingLayerID);
        f.glow = SkillFx.Make("ArrowGlow", SkillFx.Glow, bow.transform.position, 1f, SkillFx.A(Gold, 0f), layer, bow.sortingOrder + 2, o.transform);
        f.art = arrowArt != null;
        f.core = SkillFx.Make("ArrowCore", arrowArt != null ? arrowArt : SkillFx.Square, bow.transform.position, 1f, new Color(1f, 1f, 0.92f, 0f), layer, bow.sortingOrder + 3, o.transform);
        f.tip = SkillFx.Make("ArrowTip", SkillFx.Glow, bow.transform.position, 0.1f, SkillFx.A(Color.white, 0f), layer, bow.sortingOrder + 4, o.transform);
        return f;
    }

    // 弓の絵の上の点（ドット）→ ワールド
    Vector3 Local(float x, float y)
    {
        Bounds b = bow.sprite.bounds;
        float ppu = bow.sprite.pixelsPerUnit > 0f ? bow.sprite.pixelsPerUnit : 32f;
        float sx = bow.flipX ? -1f : 1f;
        return new Vector3((b.min.x + x / ppu) * sx, b.max.y - y / ppu, 0f);
    }

    void LateUpdate()
    {
        if (bow == null || bow.sprite == null) { Destroy(gameObject); return; }
        t += unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
        if (!popped && t > life + 1.5f) { Destroy(gameObject); return; }   // 放たれずに終わった時
        Bounds b = bow.sprite.bounds;
        float ppu = bow.sprite.pixelsPerUnit > 0f ? bow.sprite.pixelsPerUnit : 32f;
        float p = Mathf.Clamp01(str != null && str.pull != null ? str.pull() : Mathf.Clamp01(t / life));
        // 弦の真ん中（引いた所）＝矢の後ろ。握り（絵の左）の少し先＝矢の先
        float sx = bow.flipX ? -1f : 1f;
        Vector3 nockL = ends != Vector4.zero ? Local((ends.x + ends.z) * 0.5f, (ends.y + ends.w) * 0.5f) : new Vector3((b.max.x - 0.5f / ppu) * sx, b.center.y, 0f);
        nockL.x += sx * p * b.size.y * 0.22f;
        Vector3 headL = new Vector3((b.min.x - 4f / ppu) * sx, nockL.y, 0f);
        Transform bt = bow.transform;
        Vector3 nock = bt.TransformPoint(nockL), head = bt.TransformPoint(headL);
        float k = Mathf.Clamp01(t / life);
        float grow = k * k * (3f - 2f * k);
        Vector3 from = nock, to = art ? head : Vector3.Lerp(nock, head, 0.25f + 0.75f * grow);   // 絵の矢は初めから全長（光が満ちていく）。棒は指から先へ伸びる
        Vector3 d = to - from;
        float len = Mathf.Max(0.01f, d.magnitude);
        float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        float flick = 0.85f + 0.15f * Mathf.Sin(t * 47f);
        Place(glow, (from + to) * 0.5f, ang, len * 1.15f, 0.16f * size * (0.6f + 0.4f * grow), SkillFx.A(Gold, 0.75f * grow * flick));
        if (art)   // 矢の絵（上向き）を矢の向きへ。縦横の比はそのまま、金色に光らせる（光が満ちるほど白っぽく明るく）
        {
            core.transform.position = (from + to) * 0.5f;
            core.transform.rotation = Quaternion.Euler(0f, 0f, ang - 90f);
            float sy = core.sprite.bounds.size.y > 0f ? len / core.sprite.bounds.size.y : 1f;
            core.transform.localScale = new Vector3(sy, sy, 1f);
            core.color = Color.Lerp(new Color(1f, 0.62f, 0.12f, 0f), new Color(1f, 0.84f, 0.32f, 1f), Mathf.Clamp01(grow * 1.3f)) * new Color(1f, 1f, 1f, flick);   // 絵が白っぽいので濃い金を掛ける
        }
        else Place(core, (from + to) * 0.5f, ang, len, (1f / 16f) * size, new Color(1f, 1f, 0.92f, 0.95f * Mathf.Clamp01(grow * 1.5f)));
        tip.transform.position = to;
        SkillFx.SetDiameter(tip, (0.12f + 0.16f * grow) * size * flick);
        tip.color = SkillFx.A(Color.white, 0.9f * grow);
    }

    static void Place(SpriteRenderer sr, Vector3 pos, float ang, float len, float width, Color c)
    {
        sr.transform.position = pos;
        sr.transform.rotation = Quaternion.Euler(0f, 0f, ang);
        Vector2 n = sr.sprite != null ? (Vector2)sr.sprite.bounds.size : Vector2.one;
        sr.transform.localScale = new Vector3(len / n.x, width / n.y, 1f);
        sr.color = c;
    }

    // 放つ瞬間：光の矢が弾ける（閃光そのものは弾が飛ぶ）
    public void Pop()
    {
        if (popped) return;
        popped = true;
        if (tip != null)
        {
            SkillFx.Burst(tip.transform.position, 0.6f * size, 0.12f, SkillFx.A(Color.white, 0.95f), 0.16f, SkillFx.Glow, "Effect", 9);
            SkillFx.Burst(tip.transform.position, 0.15f, 0.9f * size, SkillFx.A(Gold, 0.8f), 0.22f, SkillFx.Ring, "Effect", 9);
        }
        Destroy(gameObject);
    }
}
