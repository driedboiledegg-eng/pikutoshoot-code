using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ スキルの「選ぶ → 使う」の2段階を受け持つ
//
// 【前の作り】
//  スキルカードを押した瞬間に発動していたので、
//  とっさの判断を迫られるうえ、誤爆も多かった。
//
// 【新しい作り】
//  ① カードをタップ → 選択状態になり、ゲームがスローモーションになる
//  ② 画面左にそのスキルの詳細（数値と効果説明）が出る
//  ③ カード以外の場所をタップ、またはドラッグして離すと発動
//  ④ 同じカードをもう一度タップすると選択解除
//
// 入力を受ける透明な膜は、ほかのUIより後ろに置く。
// こうすると、スキルカードやポーズボタンの方が先に反応するので、
// 「カード以外の場所」だけを拾える。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class SkillSelectionController : MonoBehaviour
{
    public static SkillSelectionController Instance { get; private set; }

    [Tooltip("選択中のゲーム速度（1=通常）")]
    public float slowScale = 0.25f;

    SkillButtonUI selected;
    Canvas canvas;

    // 入力を受ける透明な膜
    Image field;
    Vector2 downPos;

    // 左側の詳細パネル
    RectTransform detailRoot;
    Image detailIconGlow;
    Image detailIcon;
    Image detailFrame;
    Image detailRarityPill;
    TextMeshProUGUI detailRarity;
    TextMeshProUGUI detailName;
    TextMeshProUGUI detailLevel;
    TextMeshProUGUI detailDesc;
    TextMeshProUGUI detailHint;
    RectTransform statRoot;
    readonly List<GameObject> statRows = new List<GameObject>();

    static float defaultFixedDelta = -1f;
    float appliedScale = -1f;

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 入口
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public static SkillSelectionController Ensure(Canvas owner)
    {
        if (Instance != null) return Instance;
        if (owner == null) return null;

        GameObject obj = new GameObject("SkillSelectionController",
            typeof(RectTransform));
        obj.transform.SetParent(owner.transform, false);

        Instance = obj.AddComponent<SkillSelectionController>();
        Instance.canvas = owner;

        try
        {
            Instance.Build();
        }
        catch (System.Exception e)
        {
            Debug.LogError("スキル選択の部品作りで失敗：" + e);
        }

        return Instance;
    }

    public static bool IsSelected(SkillButtonUI button)
        => Instance != null && Instance.selected == button;

    void OnDestroy()
    {
        if (Instance == this)
        {
            RestoreTime();
            Instance = null;
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 部品づくり
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void Build()
    {
        RectTransform canvasRect = (RectTransform)canvas.transform;

        // ─── 入力を受ける膜（ほかのUIより後ろに置く）───
        field = UITheme.NewPanel(canvasRect, new Color(0f, 0f, 0f, 0f), "SkillField", true);
        field.sprite = null;
        field.type = Image.Type.Simple;
        UITheme.Stretch(field.rectTransform);
        field.transform.SetAsFirstSibling();
        field.gameObject.AddComponent<FieldCatcher>().owner = this;
        field.gameObject.SetActive(false);

        // ★ 飾りのUI（HPバーや数字）がタップを吸ってしまうと、
        //   その場所で発動できなくなるので当たり判定を切る
        string[] decorations =
        {
            "WaveText", "BossPhaseText", "GoldText",
            "HPBar_Background", "MPBar_Background", "AutoSkillNotifyText",
        };
        foreach (string name in decorations)
        {
            Transform t = canvasRect.Find(name);
            if (t == null) continue;
            foreach (Graphic g in t.GetComponentsInChildren<Graphic>(true))
                g.raycastTarget = false;
        }

        // ─── 左側の詳細パネル ───
        Image panel = UITheme.NewPanel(canvasRect,
            new Color(0.07f, 0.06f, 0.11f, 0.93f), "SkillDetail");
        detailRoot = panel.rectTransform;
        detailRoot.anchorMin = detailRoot.anchorMax = new Vector2(0f, 0.5f);
        detailRoot.pivot = new Vector2(0f, 0.5f);
        detailRoot.anchoredPosition = new Vector2(24f, 110f);
        detailRoot.sizeDelta = new Vector2(380f, 620f);

        detailFrame = UITheme.NewPanel(detailRoot, Color.gray, "Frame");
        detailFrame.sprite = GeneratedSprites.RoundedRectThickOutline;
        detailFrame.type = Image.Type.Sliced;
        UITheme.Stretch(detailFrame.rectTransform);

        // アイコン
        detailIconGlow = UITheme.NewPanel(detailRoot,
            new Color(1f, 1f, 1f, 0f), "IconGlow");
        detailIconGlow.sprite = GeneratedSprites.RadialGlow;
        detailIconGlow.type = Image.Type.Simple;
        UITheme.PlaceTopLeft(detailIconGlow.rectTransform, 6f, 6f, 124f, 124f);

        detailIcon = UITheme.NewPanel(detailRoot, Color.white, "Icon");
        detailIcon.sprite = null;
        detailIcon.type = Image.Type.Simple;
        detailIcon.preserveAspect = true;
        UITheme.PlaceTopLeft(detailIcon.rectTransform, 22f, 22f, 92f, 92f);

        // 名前
        detailName = UITheme.NewText(detailRoot, "", 30f, UITheme.Text,
            TextAlignmentOptions.TopLeft, "Name");
        detailName.textWrappingMode = TextWrappingModes.NoWrap;
        detailName.enableAutoSizing = true;
        detailName.fontSizeMin = 20f;
        detailName.fontSizeMax = 30f;
        UITheme.PlaceTopLeft(detailName.rectTransform, 126f, 24f, 238f, 44f);

        // レア度とレベル
        detailRarityPill = UITheme.NewPanel(detailRoot, Color.gray, "RarityPill");
        UITheme.PlaceTopLeft(detailRarityPill.rectTransform, 126f, 72f, 64f, 32f);
        detailRarity = UITheme.NewText(detailRarityPill.rectTransform, "", 20f,
            Color.white, TextAlignmentOptions.Center, "Label");
        UITheme.Stretch(detailRarity.rectTransform, 2f, 0f, 2f, 0f);

        detailLevel = UITheme.NewText(detailRoot, "", 22f, UITheme.Gold,
            TextAlignmentOptions.Left, "Level");
        UITheme.PlaceTopLeft(detailLevel.rectTransform, 198f, 72f, 160f, 32f);

        // 効果の説明
        detailDesc = UITheme.NewText(detailRoot, "", 21f, UITheme.SubText,
            TextAlignmentOptions.TopLeft, "Description");
        detailDesc.textWrappingMode = TextWrappingModes.Normal;
        detailDesc.enableAutoSizing = true;
        detailDesc.fontSizeMin = 16f;
        detailDesc.fontSizeMax = 21f;
        UITheme.PlaceTopStretch(detailDesc.rectTransform, 22f, 130f, 124f);

        Image divider = UITheme.NewPanel(detailRoot,
            new Color(0.4f, 0.36f, 0.5f, 0.6f), "Divider");
        UITheme.PlaceTopStretch(divider.rectTransform, 22f, 264f, 2f);

        // 数値の並び
        statRoot = UITheme.NewRect("Stats", detailRoot);
        UITheme.PlaceTopStretch(statRoot, 22f, 278f, 266f);

        VerticalLayoutGroup layout = statRoot.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 6f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        // 使い方のヒント
        detailHint = UITheme.NewText(detailRoot,
            "画面をタップ／ドラッグで発動\nもう一度カードを押すとやめる", 19f,
            new Color(0.75f, 0.72f, 0.85f), TextAlignmentOptions.Center, "Hint");
        detailHint.textWrappingMode = TextWrappingModes.Normal;
        UITheme.PlaceBottomStretch(detailHint.rectTransform, 16f, 14f, 66f);

        detailRoot.gameObject.SetActive(false);
        SetRaycastOff(detailRoot);
    }

    static void SetRaycastOff(Transform root)
    {
        foreach (Graphic g in root.GetComponentsInChildren<Graphic>(true))
            g.raycastTarget = false;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 選ぶ・やめる
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public void Toggle(SkillButtonUI button)
    {
        if (button == null) return;

        if (selected == button) Deselect("もう一度押された");
        else Select(button);
    }

    public void Select(SkillButtonUI button)
    {
        if (button == null || button.skill == null) return;

        // ★ 使えないスキルでも「選ぶ」ことはできる。
        //   中身を確かめたいだけのこともあるので、
        //   打てるかどうかは発動の瞬間に見る。
        if (selected != null) selected.SetSelected(false);

        selected = button;
        selected.SetSelected(true);

        // ★ 先に「発動できる状態」を作る。
        //   表示側でつまずいても、スキルが打てなくならないように。
        if (field != null) field.gameObject.SetActive(true);
        EnterSlowMotion();

        try
        {
            ShowDetail(button);
        }
        catch (System.Exception e)
        {
            Debug.LogError("スキル詳細の表示で失敗：" + e);
            if (detailRoot != null) detailRoot.gameObject.SetActive(false);
        }
    }

    public void Deselect(string reason = "")
    {

        if (selected != null)
        {
            // 狙いの表示が出たままにならないよう、途中なら取り消す
            DragSkillBase drag = selected.skill as DragSkillBase;
            if (drag != null) drag.CancelDrag();

            selected.SetSelected(false);
            selected = null;
        }

        if (field != null) field.gameObject.SetActive(false);
        if (detailRoot != null) detailRoot.gameObject.SetActive(false);
        RestoreTime();
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // スローモーション
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void EnterSlowMotion()
    {
        if (defaultFixedDelta < 0f) defaultFixedDelta = Time.fixedDeltaTime;

        appliedScale = Mathf.Clamp(slowScale, 0.05f, 1f);
        Time.timeScale = appliedScale;
        Time.fixedDeltaTime = defaultFixedDelta * appliedScale;
    }

    void RestoreTime()
    {
        if (appliedScale < 0f) return;

        // ポーズやリザルトが時間をいじっている時は触らない
        if (Mathf.Approximately(Time.timeScale, appliedScale))
            Time.timeScale = 1f;

        if (defaultFixedDelta > 0f) Time.fixedDeltaTime = defaultFixedDelta;
        appliedScale = -1f;
    }

    void Update()
    {
        if (selected == null) return;

        // ★ 以前は「timeScaleが0なら解除」にしていたが、
        //   ほかの処理が一瞬時間をいじっただけでも
        //   巻き込まれていた。ポーズ画面とリザル画面が
        //   実際に出ているかだけを見る。
        bool paused = PauseManager.Instance != null
            && PauseManager.Instance.IsPaused;

        bool result = ResultManager.Instance != null
            && ResultManager.Instance.resultPanel != null
            && ResultManager.Instance.resultPanel.activeInHierarchy;

        if (paused || result)
        {
            appliedScale = -1f; // 時間には触らない
            Deselect(paused ? "ポーズ" : "リザル");
        }
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 画面側の入力
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void OnFieldDown(PointerEventData eventData)
    {
        if (selected == null) return;

        downPos = eventData.position;

        DragSkillBase drag = selected.skill as DragSkillBase;
        if (drag != null) drag.OnDragStart(eventData.position);
    }

    void OnFieldDrag(PointerEventData eventData)
    {
        if (selected == null) return;

        DragSkillBase drag = selected.skill as DragSkillBase;
        if (drag != null) drag.OnDragUpdate(eventData.position);
    }

    void OnFieldUp(PointerEventData eventData)
    {
        if (selected == null) return;

        SkillBase skill = selected.skill;

        if (!selected.CanUseNow())
        {
            Debug.Log("[スキル] " + skill.skillName
                + " はまだ使えません（クールタイムまたはMP不足）");
            Deselect("まだ使えない");
            return;
        }

        Debug.Log("[スキル] 発動：" + skill.skillName);
        DragSkillBase drag = skill as DragSkillBase;

        if (drag != null)
        {
            float distance = Vector2.Distance(downPos, eventData.position);

            if (distance >= drag.minDragDistance)
                drag.OnDragEnd(eventData.position, false);
            else
                // 短いタップは「その場所へ撃つ」として扱う
                drag.FireTowards(eventData.position);
        }
        else
        {
            skill.TryActivate();
        }

        Deselect("発動した");
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 左側の詳細表示
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void ShowDetail(SkillButtonUI button)
    {
        SkillBase skill = button.skill;
        SkillData data = skill.skillData;

        int rarity = data != null ? data.rarity : 0;
        Color accent = ItemCardView.RarityColor(rarity);

        detailRoot.gameObject.SetActive(true);
        detailFrame.color = accent;
        detailRarityPill.color = accent;
        detailRarity.text = ItemCardView.RarityLabel(rarity);
        detailRarity.color = Luminance(accent) > 0.62f
            ? new Color(0.14f, 0.1f, 0.03f) : Color.white;

        detailIconGlow.color = new Color(accent.r, accent.g, accent.b, 0.3f);
        detailIcon.sprite = data != null ? data.iconSprite : null;
        detailIcon.enabled = detailIcon.sprite != null;
        detailIconGlow.enabled = detailIcon.sprite != null;

        detailName.text = skill.skillName;
        detailLevel.text = $"Lv {skill.currentLevel}";

        detailDesc.text = data != null && !string.IsNullOrEmpty(data.description)
            ? data.description : "（説明がまだ書かれていない）";

        BuildStats(skill, data, accent);
    }

    void BuildStats(SkillBase skill, SkillData data, Color accent)
    {
        foreach (GameObject row in statRows)
            if (row != null) { row.SetActive(false); Destroy(row); }
        statRows.Clear();

        AddStat("消費MP", skill.mpCost.ToString(), accent);
        AddStat("クールタイム", $"{skill.cooldown:0.#} 秒", accent);

        SkillLevelData lv = data != null
            ? data.GetLevelData(skill.currentLevel) : null;

        if (lv != null)
        {
            if (lv.baseDamage > 0f || lv.attackReferenceRate > 0f)
                AddStat("ダメージ", DamageLabel(lv), accent);

            if (lv.baseHeal > 0f || lv.hpReferenceRate > 0f)
                AddStat("回復量", HealLabel(lv), accent);

            if (!Mathf.Approximately(lv.rangeMultiplier, 1f))
                AddStat("範囲", $"×{lv.rangeMultiplier:0.##}", accent);

            if (!Mathf.Approximately(lv.durationMultiplier, 1f))
                AddStat("持続", $"×{lv.durationMultiplier:0.##}", accent);
        }

        // このレベルまでに解放されている特殊効果
        if (data != null)
        {
            int shown = 0;
            for (int level = 1; level <= skill.currentLevel && shown < 3; level++)
            {
                SkillLevelData step = data.GetLevelData(level);
                if (step == null || step.unlockedEffects == null) continue;

                foreach (SkillUniqueEffect effect in step.unlockedEffects)
                {
                    if (shown >= 3) break;
                    AddStat("効果", EffectLabel(effect.effectType, effect.effectValue),
                        accent);
                    shown++;
                }
            }
        }
    }

    void AddStat(string label, string value, Color accent)
    {
        Image row = UITheme.NewPanel(statRoot,
            new Color(1f, 1f, 1f, 0.05f), "Stat");

        LayoutElement element = row.gameObject.AddComponent<LayoutElement>();
        element.preferredHeight = 36f;
        element.minHeight = 36f;

        TextMeshProUGUI labelText = UITheme.NewText(row.rectTransform, label, 19f,
            UITheme.SubText, TextAlignmentOptions.Left, "Label");
        labelText.textWrappingMode = TextWrappingModes.NoWrap;
        UITheme.Stretch(labelText.rectTransform, 10f, 0f, 170f, 0f);

        TextMeshProUGUI valueText = UITheme.NewText(row.rectTransform, value, 19f,
            UITheme.Text, TextAlignmentOptions.Right, "Value");
        valueText.textWrappingMode = TextWrappingModes.NoWrap;
        valueText.overflowMode = TextOverflowModes.Ellipsis;
        UITheme.Stretch(valueText.rectTransform, 110f, 0f, 10f, 0f);

        statRows.Add(row.gameObject);
    }

    // ─── 表示用の文字づくり ───
    string DamageLabel(SkillLevelData lv)
    {
        if (lv.attackReferenceRate <= 0f) return $"{lv.baseDamage:0.#}";
        if (lv.baseDamage <= 0f) return $"攻撃力 ×{lv.attackReferenceRate:0.##}";
        return $"{lv.baseDamage:0.#} + 攻×{lv.attackReferenceRate:0.##}";
    }

    string HealLabel(SkillLevelData lv)
    {
        if (lv.hpReferenceRate <= 0f) return $"{lv.baseHeal:0.#}";
        if (lv.baseHeal <= 0f) return $"最大HP {lv.hpReferenceRate * 100f:0}%";
        return $"{lv.baseHeal:0.#} + HP{lv.hpReferenceRate * 100f:0}%";
    }

    static string EffectLabel(SkillEffectType type, float value)
    {
        switch (type)
        {
            case SkillEffectType.DurationUp: return $"持続+{value:0.#}秒";
            case SkillEffectType.DebuffDurationUp: return $"デバフ+{value:0.#}秒";
            case SkillEffectType.AreaDurationUp: return $"エリア+{value:0.#}秒";
            case SkillEffectType.ExtraProjectile: return $"発射+{(int)value}回";
            case SkillEffectType.SplashRadius: return $"範囲+{value:0.#}";
            case SkillEffectType.ChainCount: return $"連鎖+{(int)value}回";
            case SkillEffectType.SlowOnHit: return $"スロウ{value * 100f:0}%";
            case SkillEffectType.DefDownOnHit: return $"防御down{value * 100f:0}%";
            case SkillEffectType.HealBonus: return $"回復+{value:0}";
            case SkillEffectType.MPCostDown: return $"MP-{value * 100f:0}%";
            case SkillEffectType.CooldownDown: return $"CT-{value * 100f:0}%";
            case SkillEffectType.DoubleCast: return $"2回発動{value * 100f:0}%";
            case SkillEffectType.Piercing: return "貫通";
            default: return $"+{value:0.#}";
        }
    }

    static float Luminance(Color c)
        => c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 画面の膜（指の動きを受け取って親へ渡すだけ）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public class FieldCatcher : MonoBehaviour,
        IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public SkillSelectionController owner;

        public void OnPointerDown(PointerEventData eventData)
            => owner?.OnFieldDown(eventData);

        public void OnDrag(PointerEventData eventData)
            => owner?.OnFieldDrag(eventData);

        public void OnPointerUp(PointerEventData eventData)
            => owner?.OnFieldUp(eventData);
    }
}
