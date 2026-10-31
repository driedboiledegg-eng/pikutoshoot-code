using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ プレイヤーのHP・MP（2026-10-31 作り直し。並びは BattleHUDLayout）
//   目は敵が来る画面の上を見ているので、いちばん上に置く（以前はキャラクターの足元に付いて動いていた）
//   ・HP：横長のバー。50%・25%の節目の印（1回の攻撃ではそこを越えて減らない。PlayerController）、減った分を少しの間白く残す
//   ・MP：左の端の球。下から溜まる。装備しているスキルの消費MPの所に印
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class HPBarUI : MonoBehaviour
{
    [Header("HPバーの画像")]
    public Image hpBarFill;

    [Header("MPバーの画像")]
    public Image mpBarFill;

    [Header("プレイヤー")]
    public PlayerController player;

    RectTransform hpFrame;
    Vector2 hpHome;
    Image hpLag;
    float lagValue = 1f, lagWait;
    float lastHP, shakeT;
    const float ShakeTime = 0.25f;

    // MPの球
    Image orbFill;
    RectTransform orbTicks;
    TextMeshProUGUI orbNumber;
    readonly List<RectTransform> ticks = new List<RectTransform>();
    float tickRefresh;

    void Start()
    {
        BattleHUDArt.Apply(this);   // 枠の絵・一時停止ボタン
        hpFrame = hpBarFill != null ? hpBarFill.transform.parent as RectTransform : null;
        PlaceTop();

        // HPのバーのすぐ下に、バフ・デバフの印を左から並べる
        if (hpFrame != null)
        {
            HPBarUI self = this;
            StatusIconRow row = StatusIconRow.Create(hpFrame, 40f, 6f, true,
                () => self != null && self.player != null ? self.player.gameObject : null);
            RectTransform r = row.Rect;
            r.anchorMin = r.anchorMax = new Vector2(0f, 0f);
            r.pivot = new Vector2(0f, 1f);
            r.sizeDelta = new Vector2(560f, 40f);
            r.anchoredPosition = new Vector2(6f, -6f);
        }
        lastHP = player != null ? player.CurrentHP : 0f;
        LowHPWarning.Create(this);
    }

    // ━━━ いちばん上に置く ━━━
    void PlaceTop()
    {
        Canvas canvas = hpFrame != null ? hpFrame.GetComponentInParent<Canvas>() : null;
        if (canvas == null) return;
        Transform root = canvas.rootCanvas.transform;
        float safeTop = BattleHUDLayout.SafeTop(canvas);

        // HPの枠を、画面全体の入れ物（いちばん外の Canvas）に移す。描く順は元のHUDのすぐ上（ポーズ画面より下）
        int index = SiblingUnderRoot(hpFrame, root) + 1;
        hpFrame.SetParent(root, false);
        hpFrame.SetSiblingIndex(Mathf.Min(index, root.childCount - 1));
        hpFrame.anchorMin = new Vector2(0f, 1f);
        hpFrame.anchorMax = new Vector2(1f, 1f);
        hpFrame.pivot = new Vector2(0f, 1f);
        hpFrame.offsetMin = new Vector2(BattleHUDLayout.HpLeft, -safeTop - BattleHUDLayout.Row1Top - BattleHUDLayout.HpHeight);
        hpFrame.offsetMax = new Vector2(-BattleHUDLayout.HpRight, -safeTop - BattleHUDLayout.Row1Top);
        hpHome = hpFrame.anchoredPosition;

        // 減った分を白く残す棒（中身の後ろ）と、節目の印（中身の前）
        if (hpBarFill != null)
        {
            hpLag = Instantiate(hpBarFill.gameObject, hpBarFill.transform.parent).GetComponent<Image>();
            hpLag.name = "Lag";
            foreach (Transform c in hpLag.transform) Destroy(c.gameObject);
            hpLag.transform.SetSiblingIndex(hpBarFill.transform.GetSiblingIndex());
            hpLag.color = new Color(1f, 0.96f, 0.9f, 0.9f);
            hpLag.raycastTarget = false;

            foreach (float r in new[] { 0.5f, 0.25f })
            {
                Image n = UITheme.NewPanel(hpBarFill.transform.parent, new Color(1f, 0.84f, 0.35f, 0.95f), "Notch" + r);
                n.raycastTarget = false;
                RectTransform nr = n.rectTransform;
                RectTransform fr = hpBarFill.rectTransform;
                // 中身の棒と同じ範囲の中の r の位置
                nr.anchorMin = new Vector2(Mathf.Lerp(fr.anchorMin.x, fr.anchorMax.x, r), fr.anchorMin.y);
                nr.anchorMax = new Vector2(nr.anchorMin.x, fr.anchorMax.y);
                float w = hpFrame.rect.width > 0f ? hpFrame.rect.width : 800f;
                float x = Mathf.Lerp(fr.offsetMin.x, w + fr.offsetMax.x, r) - w * nr.anchorMin.x;
                nr.offsetMin = new Vector2(x - 2f, -6f);
                nr.offsetMax = new Vector2(x + 2f, 6f);
            }
        }

        // MPの棒は使わず、球にする
        RectTransform mpFrame = mpBarFill != null ? mpBarFill.transform.parent as RectTransform : null;
        if (mpFrame != null) mpFrame.gameObject.SetActive(false);
        BuildOrb(root, safeTop, index);

        // ゴールドの数字は、以前は左上（球と同じ所）だったので、球の下へ
        GameObject gold = GameObject.Find("GoldText");
        if (gold != null && gold.transform is RectTransform g)
        {
            g.anchorMin = g.anchorMax = new Vector2(0f, 1f);
            g.pivot = new Vector2(0f, 1f);
            g.anchoredPosition = new Vector2(BattleHUDLayout.OrbLeft, -safeTop - BattleHUDLayout.OrbTop - BattleHUDLayout.OrbSize - 6f);
        }
    }

    static int SiblingUnderRoot(Transform t, Transform root)
    {
        Transform a = t;
        while (a.parent != null && a.parent != root) a = a.parent;
        return a.parent == root ? a.GetSiblingIndex() : root.childCount - 1;
    }

    void BuildOrb(Transform root, float safeTop, int index)
    {
        RectTransform orb = UITheme.NewRect("MPOrb", root);
        orb.SetSiblingIndex(Mathf.Min(index, root.childCount - 1));
        orb.anchorMin = orb.anchorMax = new Vector2(0f, 1f);
        orb.pivot = new Vector2(0f, 1f);
        orb.sizeDelta = new Vector2(BattleHUDLayout.OrbSize, BattleHUDLayout.OrbSize);
        orb.anchoredPosition = new Vector2(BattleHUDLayout.OrbLeft, -safeTop - BattleHUDLayout.OrbTop);

        Image rim = UITheme.NewPanel(orb, new Color(0.78f, 0.62f, 0.32f, 1f), "Rim");
        rim.sprite = GeneratedSprites.Circle; rim.type = Image.Type.Simple;
        UITheme.Stretch(rim.rectTransform);
        Image back = UITheme.NewPanel(orb, new Color(0.05f, 0.05f, 0.1f, 0.92f), "Back");
        back.sprite = GeneratedSprites.Circle; back.type = Image.Type.Simple;
        UITheme.Stretch(back.rectTransform, 6f, 6f, 6f, 6f);
        orbFill = UITheme.NewPanel(orb, new Color(0.3f, 0.52f, 1f, 1f), "Fill");
        orbFill.sprite = GeneratedSprites.Circle;
        orbFill.type = Image.Type.Filled;
        orbFill.fillMethod = Image.FillMethod.Vertical;
        orbFill.fillOrigin = (int)Image.OriginVertical.Bottom;
        UITheme.Stretch(orbFill.rectTransform, 10f, 10f, 10f, 10f);
        // 上の方を少し明るく（球らしく）
        Image shine = UITheme.NewPanel(orb, new Color(1f, 1f, 1f, 0.16f), "Shine");
        shine.sprite = GeneratedSprites.Circle; shine.type = Image.Type.Simple;
        RectTransform sr = shine.rectTransform;
        sr.anchorMin = new Vector2(0.22f, 0.55f); sr.anchorMax = new Vector2(0.62f, 0.86f);
        sr.offsetMin = sr.offsetMax = Vector2.zero;

        orbTicks = UITheme.NewRect("Ticks", orb);
        UITheme.Stretch(orbTicks, 10f, 10f, 10f, 10f);

        orbNumber = UITheme.NewText(orb, "", 34f, Color.white, TextAlignmentOptions.Center, "Number");
        orbNumber.outlineWidth = 0.25f;
        orbNumber.outlineColor = new Color32(10, 10, 30, 255);
        UITheme.Stretch(orbNumber.rectTransform);
        foreach (Graphic g in orb.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
    }

    // 装備しているスキルの消費MPの所に、球の右の縁へ短い横線
    void RefreshTicks()
    {
        if (orbTicks == null || player == null || player.MaxMP <= 0f) return;
        List<int> costs = new List<int>();
        foreach (SkillButtonUI b in FindObjectsOfType<SkillButtonUI>())
            if (b != null && b.skill != null && b.skill.mpCost > 0 && !costs.Contains(b.skill.mpCost)) costs.Add(b.skill.mpCost);
        while (ticks.Count < costs.Count)
        {
            Image t = UITheme.NewPanel(orbTicks, new Color(1f, 1f, 1f, 0.85f), "Tick");
            t.raycastTarget = false;
            ticks.Add(t.rectTransform);
        }
        for (int i = 0; i < ticks.Count; i++)
        {
            bool on = i < costs.Count && costs[i] <= player.MaxMP;
            ticks[i].gameObject.SetActive(on);
            if (!on) continue;
            float h = costs[i] / player.MaxMP;
            // 円の右の縁の、その高さの所
            float y = h * 2f - 1f;
            float x = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
            RectTransform r = ticks[i];
            r.anchorMin = r.anchorMax = new Vector2(0.5f + x * 0.5f, h);
            r.pivot = new Vector2(1f, 0.5f);
            r.sizeDelta = new Vector2(22f, 4f);
            r.anchoredPosition = new Vector2(6f, 0f);
        }
    }

    void Update()
    {
        if (player == null) return;

        if (player.CurrentHP < lastHP - 0.01f)
        {
            shakeT = ShakeTime;
            lagWait = 0.45f;
            LowHPWarning.Hit(lastHP - player.CurrentHP, player.MaxHP);
        }
        lastHP = player.CurrentHP;

        // 攻撃を受けた時に少し揺らす
        if (hpFrame != null)
        {
            float shake = 0f;
            if (shakeT > 0f)
            {
                shakeT -= Time.unscaledDeltaTime;
                shake = Mathf.Sin(shakeT * 90f) * 10f * Mathf.Clamp01(shakeT / ShakeTime);
            }
            hpFrame.anchoredPosition = hpHome + new Vector2(shake, 0f);
        }

        // HP
        if (hpNumber == null) hpNumber = MakeNumber(hpBarFill);
        SetHpNumber(player.CurrentHP, player.MaxHP);
        float ratio = player.HPRatio;
        if (hpBarFill != null)
        {
            hpBarFill.fillAmount = ratio;
            if (ratio > 0.5f) hpBarFill.color = new Color(0.36f, 0.78f, 0.3f);
            else if (ratio > 0.25f) hpBarFill.color = new Color(0.95f, 0.75f, 0.2f);
            else hpBarFill.color = new Color(0.85f, 0.2f, 0.15f);
        }
        // 減った分：少し待ってから追いかけて縮む。回復した時はすぐ合わせる
        if (ratio >= lagValue) lagValue = ratio;
        else if ((lagWait -= Time.unscaledDeltaTime) <= 0f) lagValue = Mathf.MoveTowards(lagValue, ratio, Time.unscaledDeltaTime * 0.5f);
        if (hpLag != null) hpLag.fillAmount = lagValue;

        // MP
        if (orbFill != null) orbFill.fillAmount = player.MPRatio;
        if (orbNumber != null)
        {
            int mp = Mathf.FloorToInt(Mathf.Max(0f, player.CurrentMP));
            if (mp != shownMp) { shownMp = mp; orbNumber.text = mp.ToString(); }
        }
        if ((tickRefresh -= Time.unscaledDeltaTime) <= 0f) { tickRefresh = 1f; RefreshTicks(); }
    }

    TextMeshProUGUI hpNumber;
    int shownHp = -1, shownMaxHp = -1, shownMp = -1;

    static TextMeshProUGUI MakeNumber(Image fill)
    {
        if (fill == null || fill.transform.parent == null) return null;
        GameObject go = new GameObject("Number", typeof(RectTransform));
        RectTransform r = (RectTransform)go.transform;
        r.SetParent(fill.transform.parent, false);
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(52f, 0f); r.offsetMax = new Vector2(-28f, 0f);   // 左のハートを避ける
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        if (GameFonts.Japanese != null) t.font = GameFonts.Japanese;
        t.fontSize = 30f;
        t.alignment = TextAlignmentOptions.Right;
        t.color = Color.white;
        t.outlineWidth = 0.25f;
        t.outlineColor = new Color32(20, 12, 8, 255);
        t.raycastTarget = false;
        return t;
    }

    void SetHpNumber(float value, float max)
    {
        if (hpNumber == null) return;
        int v = Mathf.CeilToInt(Mathf.Max(0f, value)), m = Mathf.RoundToInt(max);
        if (v == shownHp && m == shownMaxHp) return;
        shownHp = v; shownMaxHp = m;
        hpNumber.text = v + " / " + m;
    }
}
