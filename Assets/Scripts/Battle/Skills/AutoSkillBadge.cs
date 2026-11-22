using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ★ 自動で発動するスキル（黒羽の群れ・脱兎など）の小さな印（2026-10-22）
//   カードの列には入れず、列の左上に小さく並べる。「動いている」ことと、クールタイムだけ見せる
public class AutoSkillBadge : MonoBehaviour
{
    SkillBase skill;
    Image icon, shade;
    TextMeshProUGUI offMark;
    CanvasGroup group;
    float lastRatio, pulse;

    const float Size = BattleHUDLayout.AutoSkillSize;   // 2026-10-31 右の端に縦に並べるので小さく（以前は 170。カードの列の上）

    public static void Add(RectTransform bar, SkillBase skill, SkillData dataOverride = null)
    {
        if (bar == null || skill == null || bar.parent == null) return;
        // ★ 作った直後はスキルにデータがまだ入っていないことがあり、絵が出なかった。装備の側のデータを使う
        SkillData data = dataOverride != null ? dataOverride : skill.skillData;
        // ★ 2026-10-31 下の専用エリアの「状態の印の段」の右に並べる（HPBarUI.AutoRow）。まだ無ければ画面の右下に仮に置き、エリアができた時に移す
        Transform row = HPBarUI.AutoRow;
        float size = HPBarUI.AutoRow != null ? HPBarUI.AutoBadgeSize : Size;
        if (row == null)
        {
            Canvas canvas = bar.GetComponentInParent<Canvas>();
            Transform top = canvas != null ? canvas.rootCanvas.transform : bar.parent;
            row = top.Find("AutoSkillRow");
            if (row == null)
            {
                RectTransform r = UITheme.NewRect("AutoSkillRow", top);
                r.anchorMin = r.anchorMax = new Vector2(1f, 0f);
                r.pivot = new Vector2(1f, 0f);
                r.anchoredPosition = new Vector2(-14f, 400f);
                r.sizeDelta = new Vector2(Size * 4f, Size);
                HorizontalLayoutGroup h = r.gameObject.AddComponent<HorizontalLayoutGroup>();
                h.spacing = 8f; h.childAlignment = TextAnchor.MiddleRight;
                h.childControlWidth = h.childControlHeight = false;
                h.childForceExpandWidth = h.childForceExpandHeight = false;
                row = r;
            }
        }

        RectTransform root = UITheme.NewRect("AutoSkill_" + skill.skillName, row);
        root.sizeDelta = new Vector2(size, size);
        AutoSkillBadge b = root.gameObject.AddComponent<AutoSkillBadge>();
        b.skill = skill;
        if (HPBarUI.AutoRow != null) AddSocket(root);

        int rarity = data != null ? data.rarity : 0;
        Sprite frameSprite = RarityFrames.Frame(rarity);
        if (frameSprite != null)
        {
            // ★ 2026-10-23：スキルカードと同じレア度の枠を小さくした形（C＝木枠 … UR＝聖なる遺物）。SSR・URは光も同じ
            RarityFrames.Layout layout = RarityFrames.LayoutFor(rarity);
            Image win = UITheme.NewPanel(root, new Color(0.1f, 0.08f, 0.07f, 1f), "Window");
            win.sprite = null; win.type = Image.Type.Simple;
            RarityFrames.AnchorTo(win.rectTransform, layout.window, -2f);

            // 枠を先に描き、絵・暗幕はその上（枠の窓は塗られているため、後ろに置くと絵が隠れていた）
            Image frame = UIArt.Icon(root, frameSprite, "Frame");
            frame.preserveAspect = false;
            UITheme.Stretch(frame.rectTransform);
            CardShine.Attach(frame.rectTransform, rarity);
            b.icon = UITheme.NewPanel(root, Color.white, "Icon");
            b.icon.sprite = data != null ? data.iconSprite : null;
            b.icon.type = Image.Type.Simple;
            b.icon.preserveAspect = true;
            b.icon.enabled = b.icon.sprite != null;
            RarityFrames.AnchorTo(b.icon.rectTransform, layout.window, 2f);

            b.shade = UITheme.NewPanel(root, new Color(0f, 0f, 0f, 0.6f), "Shade");
            b.shade.sprite = GeneratedSprites.RoundedRect;   // 塗り（Filled）は絵が無いと効かない
            b.shade.type = Image.Type.Filled;
            b.shade.fillMethod = Image.FillMethod.Radial360;
            b.shade.fillOrigin = (int)Image.Origin360.Top;
            RarityFrames.AnchorTo(b.shade.rectTransform, layout.window, 0f);


            // 名前の帯に短い名前
            TextMeshProUGUI n = UITheme.NewText(root, skill.skillName, 18f, UITheme.Text, TextAlignmentOptions.Center, "Name");
            n.enableAutoSizing = true; n.fontSizeMin = 12f; n.fontSizeMax = 24f;
            n.textWrappingMode = TextWrappingModes.NoWrap;
            RarityFrames.AnchorTo(n.rectTransform, layout.name, 2f);
        }
        else
        {
            Image back = UITheme.NewPanel(root, UITheme.Window, "Back");
            back.sprite = GeneratedSprites.Circle; back.type = Image.Type.Simple;
            UITheme.Stretch(back.rectTransform);
            Image ring = UITheme.NewPanel(root, ItemCardView.RarityColor(rarity), "Ring");
            ring.sprite = GeneratedSprites.RoundedRectThickOutline; ring.type = Image.Type.Sliced;
            UITheme.Stretch(ring.rectTransform);
            b.icon = UITheme.NewPanel(root, Color.white, "Icon");
            b.icon.sprite = data != null ? data.iconSprite : null;
            b.icon.type = Image.Type.Simple;
            b.icon.preserveAspect = true;
            b.icon.enabled = b.icon.sprite != null;
            UITheme.Stretch(b.icon.rectTransform, 10f, 10f, 10f, 10f);
            b.shade = UITheme.NewPanel(root, new Color(0f, 0f, 0f, 0.6f), "Shade");
            b.shade.sprite = GeneratedSprites.Circle;
            b.shade.type = Image.Type.Filled;
            b.shade.fillMethod = Image.FillMethod.Radial360;
            b.shade.fillOrigin = (int)Image.Origin360.Top;
            UITheme.Stretch(b.shade.rectTransform);
        }
        if (b.icon.sprite == null)
        {
            TextMeshProUGUI t = UITheme.NewText(root, skill.skillName.Length > 2 ? skill.skillName.Substring(0, 2) : skill.skillName,
                22f, UITheme.LightText, TextAlignmentOptions.Center, "Short");
            UITheme.Stretch(t.rectTransform);
        }

        // 止めている時の印
        b.offMark = UITheme.NewText(root, "停止", 34f, Color.white, TextAlignmentOptions.Center, "Off");
        b.offMark.fontStyle = FontStyles.Bold;
        TextOutline.Set(b.offMark, 0.25f, new Color32(60, 10, 8, 255));
        UITheme.Stretch(b.offMark.rectTransform);
        b.group = root.gameObject.AddComponent<CanvasGroup>();

        // タップで詳細（ほかのスキルと同じ）と、自動で発動する・しないの切り替え
        Image hit = root.gameObject.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f);
        Button btn = root.gameObject.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(() =>
        {
            if (!TutorialGate.AllowsUI(root)) return;   // ★ チュートリアルの案内中は、案内している印だけ
            SkillSelectionController c = SkillSelectionController.Instance != null
                ? SkillSelectionController.Instance : SkillSelectionController.Ensure(root.GetComponentInParent<Canvas>());
            if (c != null) c.ToggleAutoDetail(skill);
        });
        foreach (Graphic g in root.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = g == hit;
        b.Refresh();

        // 「自動」の印（歯車）
        Image gear = UITheme.NewPanel(root, Color.white, "Auto");
        gear.sprite = RarityFrames.AutoMark; gear.type = Image.Type.Simple;
        gear.enabled = gear.sprite != null;
        RectTransform gr = gear.rectTransform;
        gr.anchorMin = gr.anchorMax = new Vector2(1f, 0f);
        gr.pivot = new Vector2(0.7f, 0.3f);
        gr.sizeDelta = new Vector2(56f, 56f);
    }

    // ★ 最初の印（0章③の説明で、光らせて押させる）
    public static AutoSkillBadge First()
    {
        foreach (AutoSkillBadge b in FindObjectsOfType<AutoSkillBadge>()) return b;
        return null;
    }
    public SkillBase Skill => skill;

    public static void RefreshAll()
    {
        foreach (AutoSkillBadge b in FindObjectsOfType<AutoSkillBadge>()) b.Refresh();
    }

    // 止めている時は灰色にして「停止」
    void Refresh()
    {
        bool off = skill != null && skill.AutoOff;
        if (offMark != null) offMark.gameObject.SetActive(off);
        if (icon != null) icon.color = off ? new Color(0.45f, 0.45f, 0.45f, 1f) : Color.white;
        if (group != null) group.alpha = off ? 0.75f : 1f;
    }

    public static void HideAll()
    {
        foreach (AutoSkillBadge b in FindObjectsOfType<AutoSkillBadge>())
            if (b.transform.parent != null) b.transform.parent.gameObject.SetActive(false);
    }

    TextMeshProUGUI cdText;

    // ━━━ ★ 2026-10-26：設定「自動スキルの印」（全部／まとめる／隠す）━━━
    static readonly System.Collections.Generic.List<AutoSkillBadge> all = new System.Collections.Generic.List<AutoSkillBadge>();
    void OnEnable() { if (!all.Contains(this)) all.Add(this); HitFeedback.SkillFlash += OnSkillHit; }
    void OnDisable() { HitFeedback.SkillFlash -= OnSkillHit; }
    void OnDestroy() => all.Remove(this);
    // ★ 2026-11-21 効き目の見分け：このスキルの当たりが入ったら、印の縁が一瞬光る
    void OnSkillHit(SkillBase s) { if (s != null && s == skill) CardFlash.Play((RectTransform)transform); }
    LayoutElement layoutElement;
    TextMeshProUGUI countText;

    object Key => skill != null && skill.skillData != null ? (object)skill.skillData : skill != null ? skill.skillName : null;

    // まとめる時：同じスキルの印のうち、いちばん前（最初に作られた物）だけ出す。数と、いちばん早く戻る物の時間を出す
    //   戻り値：この印に出すスキル（隠す印は null）、count：まとめた数
    SkillBase Shown(out int count)
    {
        count = 1;
        int mode = StoryProgress.TutorialDone ? GameSettings.AutoSkillIcon : 0;   // 0章の説明の間は全部出す（印を押させるため）
        if (mode == 2) return null;
        if (mode == 0) return skill;
        object key = Key;
        AutoSkillBadge leader = null;
        SkillBase fastest = skill;
        count = 0;
        foreach (AutoSkillBadge b in all)
        {
            if (b == null || b.skill == null || !Equals(b.Key, key)) continue;
            if (leader == null) leader = b;
            count++;
            if (b.skill.CooldownRatio * b.skill.cooldown < fastest.CooldownRatio * fastest.cooldown) fastest = b.skill;
        }
        return leader == this ? fastest : null;
    }

    // ★ 2026-10-31 専用エリアでは、印の後ろに真鍮のメダルの受けを敷く。発動した時は緑に光る版
    Image socket;
    static Sprite socketNormal, socketOn;
    public static void AddSocket(RectTransform root)
    {
        if (root == null || root.Find("Socket") != null) return;
        if (socketNormal == null) { socketNormal = UIArt.Get("HUD/Console/auto_socket"); socketOn = UIArt.Get("HUD/Console/auto_socket_on"); }
        if (socketNormal == null) return;
        Image s = UIArt.Icon(root, socketNormal, "Socket");
        s.preserveAspect = true;
        UITheme.Stretch(s.rectTransform, -10f, -10f, -10f, -10f);
        s.transform.SetAsFirstSibling();
        AutoSkillBadge b = root.GetComponent<AutoSkillBadge>();
        if (b != null) b.socket = s;
    }

    void Update()
    {
        if (skill == null) { Destroy(gameObject); return; }
        if (socket != null)
        {
            Sprite want = pulse > 0.05f && socketOn != null ? socketOn : socketNormal;
            if (socket.sprite != want) socket.sprite = want;
        }
        SkillBase shownSkill = Shown(out int count);
        bool visible = shownSkill != null;
        if (layoutElement == null) layoutElement = gameObject.AddComponent<LayoutElement>();
        if (layoutElement.ignoreLayout == visible) layoutElement.ignoreLayout = !visible;
        if (group != null)
        {
            group.alpha = !visible ? 0f : skill.AutoOff ? 0.75f : 1f;
            group.blocksRaycasts = visible;
        }
        if (!visible) return;
        if (countText == null && count > 1)
        {
            countText = UITheme.NewText(transform, "", 40f, Color.white, TextAlignmentOptions.TopRight, "Count");
            countText.fontStyle = FontStyles.Bold;
            countText.outlineWidth = 0.25f; countText.outlineColor = new Color32(0, 0, 0, 255);
            countText.raycastTarget = false;
            UITheme.Stretch(countText.rectTransform, 0f, 4f, 10f, 0f);
        }
        if (countText != null)
        {
            countText.gameObject.SetActive(count > 1);
            countText.text = "×" + count;
            countText.transform.SetAsLastSibling();
        }
        float ratio = shownSkill.CooldownRatio;
        if (shade != null)
        {
            shade.fillAmount = ratio;
            shade.color = new Color(0.02f, 0.02f, 0.05f, 0.72f);   // ★ 2026-10-25：ほかのスキルのカードと同じ暗さ
        }
        // ★ 残り秒数（ほかのスキルのカードと同じ）と、使えない間はアイコンをくすませる
        if (cdText == null && shade != null)
        {
            cdText = UITheme.NewText(shade.transform.parent, "", 46f, Color.white, TextAlignmentOptions.Center, "CooldownText");
            cdText.textWrappingMode = TextWrappingModes.NoWrap;
            cdText.enableAutoSizing = true; cdText.fontSizeMin = 14f; cdText.fontSizeMax = 46f;
            cdText.outlineWidth = 0.2f; cdText.outlineColor = new Color32(0, 0, 0, 255);
            cdText.raycastTarget = false;
            RectTransform cr = cdText.rectTransform;
            RectTransform sr = shade.rectTransform;
            cr.anchorMin = sr.anchorMin; cr.anchorMax = sr.anchorMax;
            cr.offsetMin = sr.offsetMin; cr.offsetMax = sr.offsetMax;
            cdText.transform.SetAsLastSibling();
        }
        if (cdText != null)
        {
            cdText.gameObject.SetActive(ratio > 0f);
            if (ratio > 0f)
            {
                // ★ 2026-11-22 強弱：ふだんは整数の秒を小さく・薄く（小数が動き続けて目を引いていた）。
                //   明るく大きくするのは変化の時だけ＝発動した直後と、もうすぐ戻る残り 1 秒
                float left = ratio * shownSkill.cooldown;
                bool soon = left <= 1f;
                string want = soon ? left.ToString("F1") : Mathf.CeilToInt(left).ToString();
                if (cdText.text != want) cdText.text = want;
                float bright = Mathf.Max(soon ? 1f : 0f, pulse);
                cdText.fontSizeMax = Mathf.Lerp(30f, 46f, bright);
                cdText.color = Color.Lerp(new Color(0.78f, 0.76f, 0.72f, 0.6f), Color.white, bright);
            }
        }
        if (icon != null && !skill.AutoOff)
        {
            float dim = ratio > 0f ? 0.45f : 1f;
            icon.color = new Color(dim, dim, dim, 1f);
        }
        // 発動した瞬間（クールタイムが始まった）にぽんと大きくなる
        if (ratio > 0f && lastRatio <= 0f) pulse = 1f;
        lastRatio = ratio;
        pulse = Mathf.Max(0f, pulse - Time.deltaTime * 3f);
        bool shown = SkillSelectionController.IsAutoShown(skill);
        transform.localScale = Vector3.one * (1f + 0.25f * pulse + (shown ? 0.08f : 0f));
    }
}
