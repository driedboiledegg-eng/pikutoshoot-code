using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ バフ・デバフの小さい印（2026-10-26）
//   敵の頭の上のHPバーの上、ボスの大きいHPバーの下、プレイヤーのHPバーの上に、いまかかっている効果の印を並べる。
//   ・効果は SkillStatus（スキルの効果）と、敵の武器の刻印（鈍足・防御ダウン）から読む
//   ・絵は Assets/Resources/UI/Status/status_<名前>.png（例：status_attack_up）。
//     絵が無い間は、色の付いた丸に1文字（攻・鈍など）で代わりに出す
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public enum StatusKind
{
    // よい効果
    AttackUp, SpeedUp, DefenseUp, Regen, Steadfast, Dodge, Hidden, Charm,
    // 悪い効果
    AttackDown, Slow, DefenseDown, Stun,
    Bound,   // ★ 2026-11-14 縛る（大樹の怒り）
    PackMark,   // ★ 2026-12-14 群猟の印（絵は群猟のスキルのアイコン）
}

public static class StatusIcons
{
    // 絵のファイル名（Assets/Resources/UI/Status/status_<これ>.png）
    public static string FileName(StatusKind k)
    {
        switch (k)
        {
            case StatusKind.AttackUp: return "attack_up";
            case StatusKind.SpeedUp: return "speed_up";
            case StatusKind.DefenseUp: return "defense_up";
            case StatusKind.Regen: return "regen";
            case StatusKind.Steadfast: return "steadfast";
            case StatusKind.Dodge: return "dodge";
            case StatusKind.Hidden: return "hidden";
            case StatusKind.Charm: return "charm";
            case StatusKind.AttackDown: return "attack_down";
            case StatusKind.Slow: return "slow";
            case StatusKind.DefenseDown: return "defense_down";
            case StatusKind.Bound: return "bound";
            case StatusKind.PackMark: return "pack_mark";
            default: return "stun";
        }
    }

    // ★ 2026-12-14 群猟の印も、ほかの印と同じ丸い絵（status_pack_mark。赤い縁＝悪い効果、中は群猟のアイコンの狼）。無い時だけスキルのアイコン
    public static Sprite Icon(StatusKind k)
    {
        Sprite s = UIArt.Get("Status/status_" + FileName(k));
        return s == null && k == StatusKind.PackMark ? PackHuntSkill.IconSprite : s;
    }

    // 絵が無い間の代わり：1文字と丸の色
    public static string Letter(StatusKind k)
    {
        switch (k)
        {
            case StatusKind.AttackUp: return "攻";
            case StatusKind.SpeedUp: return "速";
            case StatusKind.DefenseUp: return "守";
            case StatusKind.Regen: return "癒";
            case StatusKind.Steadfast: return "不";
            case StatusKind.Dodge: return "避";
            case StatusKind.Hidden: return "隠";
            case StatusKind.Charm: return "魅";
            case StatusKind.AttackDown: return "弱";
            case StatusKind.Slow: return "鈍";
            case StatusKind.DefenseDown: return "脆";
            case StatusKind.Bound: return "縛";
            case StatusKind.PackMark: return "狼";
            default: return "竦";
        }
    }

    public static bool IsBad(StatusKind k) => k >= StatusKind.AttackDown;

    public static Color Tint(StatusKind k)
    {
        switch (k)
        {
            case StatusKind.AttackUp: return new Color(0.85f, 0.35f, 0.2f);
            case StatusKind.SpeedUp: return new Color(0.3f, 0.65f, 0.3f);
            case StatusKind.DefenseUp: return new Color(0.4f, 0.55f, 0.75f);
            case StatusKind.Regen: return new Color(0.35f, 0.75f, 0.45f);
            case StatusKind.Steadfast: return new Color(0.55f, 0.42f, 0.28f);
            case StatusKind.Dodge: return new Color(0.75f, 0.75f, 0.7f);
            case StatusKind.Hidden: return new Color(0.4f, 0.4f, 0.45f);
            case StatusKind.Charm: return new Color(0.85f, 0.45f, 0.65f);
            case StatusKind.AttackDown: return new Color(0.45f, 0.25f, 0.2f);
            case StatusKind.Slow: return new Color(0.25f, 0.35f, 0.6f);
            case StatusKind.DefenseDown: return new Color(0.5f, 0.25f, 0.55f);
            case StatusKind.Bound: return new Color(0.45f, 0.32f, 0.15f);
            default: return new Color(0.75f, 0.65f, 0.15f);
        }
    }

    // いまかかっている効果（よい効果が先、悪い効果が後）
    public static void Collect(GameObject who, List<StatusKind> into)
    {
        into.Clear();
        if (who == null) return;
        SkillStatus s = who.GetComponent<SkillStatus>();
        EnemyController e = who.GetComponent<EnemyController>();
        bool player = who.GetComponent<PlayerController>() != null;

        if (s != null)
        {
            if (s.PowerMul > 1.01f) into.Add(StatusKind.AttackUp);
            if (s.SpeedMul > 1.01f) into.Add(StatusKind.SpeedUp);
            if (s.DamageTakenMul < 0.99f || s.Shield > 0f || s.Invincible) into.Add(StatusKind.DefenseUp);   // ★ 2026-10-29 シールド・無敵も
            if (s.Regen > 0f) into.Add(StatusKind.Regen);
            if (s.KnockbackImmune) into.Add(StatusKind.Steadfast);
            if (s.DodgeCharges > 0) into.Add(StatusKind.Dodge);
            if (s.Charmed) into.Add(StatusKind.Charm);
        }
        if (player && SkillStatus.PlayerHidden) into.Add(StatusKind.Hidden);

        if (s != null && s.PowerMul < 0.99f) into.Add(StatusKind.AttackDown);
        if ((s != null && s.SpeedMul < 0.99f) || (e != null && e.IsSlowed)) into.Add(StatusKind.Slow);
        // ★ 2026-12-14 群猟の印は自分の印で出す（受けるダメージが増えるのが群猟の分だけなら、防御ダウンの印は出さない）
        bool pack = e != null && PackHuntSkill.IsMarked(e);
        float packMul = pack ? PackHuntSkill.MarkMul(e) : 1f;
        if ((s != null && s.DamageTakenMul > packMul * 1.01f) || (e != null && e.IsDefenseDown)) into.Add(StatusKind.DefenseDown);
        if (pack) into.Add(StatusKind.PackMark);
        if (s != null && s.Stunned) into.Add(StatusKind.Stun);
        if (s != null && s.Bound) into.Add(StatusKind.Bound);
    }
}

// 印を横に並べる行（画面のUIにも、敵の頭の上の小さいキャンバスにも使う）
public class StatusIconRow : MonoBehaviour
{
    System.Func<GameObject> target;
    float size, gap;
    bool alignLeft;
    float timer;
    readonly List<StatusKind> now = new List<StatusKind>(), shown = new List<StatusKind>();
    readonly List<GameObject> icons = new List<GameObject>();

    // parent の中に行を作る。pivot・anchor は呼んだ側で置き直してよい（行の高さは size）
    public static StatusIconRow Create(RectTransform parent, float size, float gap, bool alignLeft, System.Func<GameObject> target)
    {
        RectTransform r = UITheme.NewRect("StatusIcons", parent);
        r.sizeDelta = new Vector2(size, size);
        StatusIconRow row = r.gameObject.AddComponent<StatusIconRow>();
        row.size = size; row.gap = gap; row.alignLeft = alignLeft; row.target = target;
        return row;
    }

    public RectTransform Rect => (RectTransform)transform;
    public int Count => shown.Count;   // ★ 2026-10-31 出している印の数（専用エリアで、無い時は溝ごと隠す）

    // ★ 2026-11-22 強弱：新しく付いた印だけ、付いた瞬間に大きく・光らせる（0.35 秒）。付いた後は静かに並ぶ
    readonly List<(RectTransform icon, Image glow, float start)> pops = new List<(RectTransform, Image, float)>();
    readonly List<StatusKind> before = new List<StatusKind>();
    const float PopTime = 0.35f;

    void Update()
    {
        for (int i = pops.Count - 1; i >= 0; i--)
        {
            var p = pops[i];
            if (p.icon == null) { pops.RemoveAt(i); continue; }
            float t = (Time.unscaledTime - p.start) / PopTime;
            if (t >= 1f)
            {
                p.icon.localScale = Vector3.one;
                if (p.glow != null) Destroy(p.glow.gameObject);
                pops.RemoveAt(i);
                continue;
            }
            float k = 1f - t;
            p.icon.localScale = Vector3.one * (1f + 0.6f * k * k);
            if (p.glow != null) { Color c = p.glow.color; c.a = 0.9f * k; p.glow.color = c; }
        }

        timer -= Time.unscaledDeltaTime;
        if (timer > 0f) return;
        timer = 0.2f;   // 毎フレームは調べない
        StatusIcons.Collect(target != null ? target() : null, now);
        if (Same()) return;
        before.Clear(); before.AddRange(shown);
        shown.Clear(); shown.AddRange(now);
        Rebuild();
    }

    // ★ 2026-12-26 コードで描く背の高い敵：印が顔に重ならないよう、描いた頭の上まで上げる（下げることはない）
    EnemyController owner; bool lookedUp;
    void LateUpdate()
    {
        if (alignLeft || shown.Count == 0) return;
        if (!lookedUp) { lookedUp = true; GameObject g = target != null ? target() : null; if (g != null) owner = g.GetComponent<EnemyController>(); home = Rect.anchoredPosition; }
        if (owner == null) return;
        Rect.anchoredPosition = home;
        float head = CodeFigureView.HeadOf(owner); if (head <= 0f) return;
        Vector3 p = transform.position; float y = owner.transform.position.y + head + 0.05f;
        if (p.y < y) transform.position = new Vector3(p.x, y, p.z);
    }
    Vector2 home;

    bool Same()
    {
        if (now.Count != shown.Count) return false;
        for (int i = 0; i < now.Count; i++) if (now[i] != shown[i]) return false;
        return true;
    }

    void Rebuild()
    {
        foreach (GameObject g in icons) if (g != null) Destroy(g);
        icons.Clear();
        pops.Clear();
        int n = shown.Count;
        float total = n * size + Mathf.Max(0, n - 1) * gap;
        for (int i = 0; i < n; i++)
        {
            StatusKind k = shown[i];
            float x = alignLeft ? i * (size + gap) + size * 0.5f : -total * 0.5f + i * (size + gap) + size * 0.5f;
            GameObject icon = MakeIcon(k, x);
            icons.Add(icon);
            if (!before.Contains(k)) AddPop(icon, k);
        }
    }

    void AddPop(GameObject icon, StatusKind k)
    {
        RectTransform r = (RectTransform)icon.transform;
        Image glow = UIArt.Icon(r, GeneratedSprites.RadialGlow, "PopGlow");
        glow.raycastTarget = false; glow.preserveAspect = false;
        // よい効果＝金、悪い効果＝赤（強調の色の決まり）
        glow.color = StatusIcons.IsBad(k) ? new Color(1f, 0.3f, 0.25f, 0.9f) : new Color(1f, 0.85f, 0.4f, 0.9f);
        UITheme.Stretch(glow.rectTransform, -size * 0.45f, -size * 0.45f, -size * 0.45f, -size * 0.45f);
        r.SetAsLastSibling();   // 大きくなる間、となりの印の上に出す
        pops.Add((r, glow, Time.unscaledTime));
    }

    GameObject MakeIcon(StatusKind k, float x)
    {
        RectTransform r = UITheme.NewRect("Status_" + StatusIcons.FileName(k), transform);
        r.anchorMin = r.anchorMax = new Vector2(alignLeft ? 0f : 0.5f, 0.5f);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.sizeDelta = new Vector2(size, size);
        r.anchoredPosition = new Vector2(x, 0f);
        Image img = r.gameObject.AddComponent<Image>();
        img.raycastTarget = false;
        Sprite art = StatusIcons.Icon(k);
        if (art != null)
        {
            img.sprite = art;
            img.preserveAspect = true;
            return r.gameObject;
        }
        // 絵が無い間：色の付いた丸に1文字（悪い効果は縁を赤く）
        img.sprite = GeneratedSprites.Circle;
        img.color = StatusIcons.IsBad(k) ? new Color(0.75f, 0.15f, 0.12f) : new Color(0.95f, 0.85f, 0.55f);
        RectTransform innerR = UITheme.NewRect("Inner", r);
        UITheme.Stretch(innerR, size * 0.1f, size * 0.1f, size * 0.1f, size * 0.1f);
        Image inner = innerR.gameObject.AddComponent<Image>();
        inner.sprite = GeneratedSprites.Circle;
        inner.color = StatusIcons.Tint(k);
        inner.raycastTarget = false;
        TextMeshProUGUI t = UITheme.NewText(r, StatusIcons.Letter(k), size * 0.6f, Color.white, TextAlignmentOptions.Center, "Letter");
        t.raycastTarget = false;
        t.enableWordWrapping = false;
        t.overflowMode = TextOverflowModes.Overflow;
        UITheme.Stretch(t.rectTransform);
        return r.gameObject;
    }
}
