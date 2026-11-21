using UnityEngine;
using TMPro;

public class DamageText : MonoBehaviour
{
    // ★ 2026-11-21 効き目の見分け（docs/ADVICE_SESSION_FEEDBACK.md §9）：数字の種類
    //   Normal＝武器（白）／Critical＝会心（金）／Skill＝スキル（紫＋丸）／Engrave＝刻印・紋（橙＋ひし形）／Combined＝重なった一撃（大きな金）
    public enum Kind { Normal, Critical, Skill, Engrave, Combined }

    [Header("=== 設定 ===")]
    public float floatSpeed   = 1.5f;  // 浮き上がる速さ
    public float fadeSpeed    = 1.5f;  // 消える速さ
    public float lifetime     = 0.8f;  // 表示時間（秒）

    [Header("=== 色設定 ===")]
    public Color normalColor   = Color.white;           // 通常ダメージ
    public Color criticalColor = new Color(1f, 0.8f, 0f); // クリティカル（金色）
    public Color skillColor    = new Color(0.78f, 0.61f, 1f);   // スキル（紫）
    public Color engraveColor  = new Color(1f, 0.63f, 0.25f);   // 刻印・紋（橙）

    private TextMeshPro tmp;
    private float timer = 0f;

    SpriteRenderer mark, markEdge;   // 数字の左の小さな印（丸・ひし形）と黒い縁
    bool combined;
    float baseScale = 1f;

    void Awake()
    {
        tmp = GetComponent<TextMeshPro>();
    }

    // 外から呼ぶ：ダメージ数値をセット
    public void Setup(float damage, bool isCritical) => Setup(damage, isCritical ? Kind.Critical : Kind.Normal, false);

    // ★ 種類つき。follow：効き目が生んだ追加の当たり（頭に +。少し小さい）
    public void Setup(float damage, Kind kind, bool follow)
    {
        if (tmp == null) return;
        string n = (follow ? "+" : "") + Mathf.RoundToInt(damage);
        baseScale = transform.localScale.x;

        switch (kind)
        {
            case Kind.Critical:   // 大きく金色
                tmp.text = $"<b>{n}</b>"; tmp.color = criticalColor; tmp.fontSize = 5f;
                break;
            case Kind.Skill:
                tmp.text = n; tmp.color = skillColor; tmp.fontSize = follow ? 3f : 3.5f;
                AddMark(false, skillColor);
                break;
            case Kind.Engrave:
                tmp.text = n; tmp.color = engraveColor; tmp.fontSize = follow ? 3f : 3.8f;
                AddMark(true, engraveColor);
                break;
            case Kind.Combined:   // 重なった一撃：一回り大きい金。上が白く下が橙の色の流れ、弾んで出て、長めに残る
                combined = true;
                tmp.text = $"<b>{n}</b>"; tmp.fontSize = 6.6f;
                tmp.color = Color.white;
                tmp.enableVertexGradient = true;
                tmp.colorGradient = new VertexGradient(
                    new Color(1f, 1f, 0.85f), new Color(1f, 1f, 0.85f),
                    new Color(1f, 0.62f, 0.1f), new Color(1f, 0.62f, 0.1f));
                lifetime = 1.15f;
                // 演出（光・輪・粒）より手前に出す
                Renderer r = tmp.GetComponent<Renderer>();
                if (r != null) r.sortingOrder = 30;
                break;
            default:
                tmp.text = n; tmp.color = normalColor; tmp.fontSize = 3.5f;
                break;
        }
    }

    // 数字の左に小さな印を付ける（文字ではなく形。丸＝スキル／ひし形＝刻印・紋）
    void AddMark(bool diamond, Color color)
    {
        tmp.ForceMeshUpdate();
        float size = tmp.fontSize * 0.036f;
        float x = -tmp.preferredWidth * 0.5f - size * 0.9f;
        Renderer tr = tmp.GetComponent<Renderer>();
        int order = tr != null ? tr.sortingOrder : 0;
        Sprite sp = diamond ? SkillFx.Square : GeneratedSprites.Circle;
        markEdge = MakeMark("MarkEdge", sp, x, size * 1.5f, Color.black, order, diamond);
        mark = MakeMark("Mark", sp, x, size, color, order + 1, diamond);
    }

    SpriteRenderer MakeMark(string name, Sprite sp, float x, float size, Color color, int order, bool diamond)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(transform, false);
        g.transform.localPosition = new Vector3(x, 0f, 0f);
        if (diamond) g.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
        sr.sprite = sp; sr.color = color;
        RenderLayers.Set(sr, "Effect");
        sr.sortingOrder = order;
        float native = sp != null ? Mathf.Max(0.0001f, sp.bounds.size.x) : 1f;
        float s = size / native / Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x));
        g.transform.localScale = new Vector3(s, s, 1f);
        return sr;
    }

    void Update()
    {
        timer += Time.deltaTime;

        // 上に浮かせる（重なった一撃は、はじめの 0.25 秒はその場で見せてから浮く）
        float speed = combined ? (timer < 0.25f ? 0.15f : floatSpeed * 0.7f) : floatSpeed;
        transform.position += Vector3.up * speed * Time.deltaTime;

        // 重なった一撃：大きく出て、行き過ぎて戻る
        if (combined)
        {
            float k = Mathf.Clamp01(timer / 0.22f);
            float s = k < 0.45f ? Mathf.Lerp(2.1f, 0.9f, k / 0.45f) : Mathf.Lerp(0.9f, 1f, (k - 0.45f) / 0.55f);
            transform.localScale = Vector3.one * baseScale * s;
        }

        // フェードアウト（重なった一撃は後ろの 4 割で消える）
        if (tmp != null)
        {
            float alpha = combined
                ? 1f - Mathf.Clamp01((timer / lifetime - 0.6f) / 0.4f)
                : Mathf.Lerp(1f, 0f, timer / lifetime);
            Color c = tmp.color;
            c.a = alpha;
            tmp.color = c;
            if (mark != null) { Color m = mark.color; m.a = alpha; mark.color = m; }
            if (markEdge != null) { Color m = markEdge.color; m.a = alpha; markEdge.color = m; }
        }

        // 時間が来たら自動削除
        if (timer >= lifetime)
            Destroy(gameObject);
    }
}
