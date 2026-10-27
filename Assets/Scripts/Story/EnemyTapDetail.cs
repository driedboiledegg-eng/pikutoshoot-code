using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 敵のタップ詳細（docs/STORY_IMPL.md §5-2）
//
// 敵を短くタップすると、スキル選択と同じスローモーションになり、詳細が出る。
// ★ 2026-10-26：左のカードをやめ、カメラが上がって空いた画面の上に「名前・HP・状態の印・能力とクールタイム」、
//   画面の右に敵の姿（立ち絵があれば奥に）を出す（SelectionFocus）。
//   ・押してすぐ離した時だけ（長押しは軌道拡大なので区別する）。UIの上は除く
//   ・同じ敵をもう一度タップ、または敵以外の場所をタップで閉じる。敵が倒れたら自動で閉じる
//   ・スキルカードを選んだら閉じる（同じ場所に出るので、同時に1つだけ）。ポーズ・リザルト中も閉じる
// 表示：呼び名（クラス付き）、残りHP、バフ・デバフ、持っている武器・能力とクールタイム（スキルは残りが減っていく）。
//       見た目（S・Aは黒塗りの立ち絵。予兆の章ではときどき一瞬透ける）は SelectionFocus。
// StoryUI と一緒に自動で作られる。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class EnemyTapDetail : MonoBehaviour
{
    static EnemyTapDetail instance;

    const float TapMaxDuration = 0.25f;   // これより長く押したら長押し（タップではない）
    const float TapMaxMove = 30f;         // 指がこれ以上動いたらタップではない（ピクセル）
    const float PickRadius = 0.6f;        // タップした位置からこの距離までの敵を選ぶ（ユニット）
    const float TapPadding = 0.3f;        // 敵の体の絵より、この分だけ広くタップを受け付ける（ユニット）
    const float SlowScale = 0.25f;        // スキル選択と同じ速さ

    static readonly Color PanelColor = new Color(0f, 0f, 0f, 0.6f);
    static readonly Color FrameColor = new Color(0.55f, 0.35f, 0.85f, 1f);

    EnemyController target;

    // 入力
    bool pressing;
    bool pressOnUI;
    float pressTime;
    Vector2 pressPos;

    // 画面（画面の上の帯。敵の姿は右側に SelectionFocus が出す）
    RectTransform panel;
    CanvasGroup panelGroup;
    float panelY, openTime;
    TextMeshProUGUI classText;
    TextMeshProUGUI nameText;
    TextMeshProUGUI hpText;
    Image hpFill;
    RectTransform abilityList;
    TextMeshProUGUI noAbility;
    SpriteRenderer marker;

    class Ability
    {
        public GameObject root;
        public EnemySkillSlot slot;   // スキル（武器は null）
        public Image shade;
        public TextMeshProUGUI time;
    }
    readonly List<Ability> abilities = new List<Ability>();
    static readonly Color LightSub = new Color(0.78f, 0.74f, 0.86f);

    public static bool IsOpen => instance != null && instance.target != null;

    // スキル選択などから呼ぶ：開いていたら閉じる
    public static void CloseIfOpen()
    {
        if (instance != null) instance.Close();
    }

    void Awake()
    {
        instance = this;
        Build();
        panel.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (instance == this)
        {
            SlowMotion.Release(this);
            instance = null;
        }
        if (marker != null) Destroy(marker.gameObject);
    }

    // ━━━ 入力：短いタップだけを拾う ━━━
    void Update()
    {
        if (IsBlocked())
        {
            if (target != null) Close();
            pressing = false;
            return;
        }

        ReadTap();

        if (target != null)
        {
            // 敵が倒れた・消えたら閉じる
            if (!target.gameObject.activeInHierarchy || target.GetCurrentHP() <= 0f) Close();
            else Refresh();
        }
    }

    void LateUpdate()
    {
        if (marker == null) return;
        marker.enabled = target != null;
        if (target == null) return;
        marker.transform.position = target.transform.position;
        float pulse = 1f + 0.08f * Mathf.Sin(Time.unscaledTime * 6f);
        marker.transform.localScale = Vector3.one * pulse;
    }

    // ★ チュートリアルが「敵をタップして持ち物を確かめる」を教えるまでは使えない（0章①。2026-10-23）
    public static bool Locked;

    // ポーズ・リザルト中は使えない
    static bool IsBlocked()
    {
        if (Locked) return true;
        bool paused = PauseManager.Instance != null && PauseManager.Instance.IsPaused;
        bool result = ResultManager.Instance != null && ResultManager.Instance.resultPanel != null &&
                      ResultManager.Instance.resultPanel.activeInHierarchy;
        return paused || result;
    }

    void ReadTap()
    {
        bool began, ended;
        Vector2 pos;
        int fingerId = -1;

        if (Input.touchCount > 0)
        {
            Touch t = Input.GetTouch(0);
            began = t.phase == TouchPhase.Began;
            ended = t.phase == TouchPhase.Ended;
            pos = t.position;
            fingerId = t.fingerId;
        }
        else
        {
            began = Input.GetMouseButtonDown(0);
            ended = Input.GetMouseButtonUp(0);
            pos = Input.mousePosition;
        }

        if (began)
        {
            pressing = true;
            pressTime = Time.unscaledTime;
            pressPos = pos;
            EventSystem es = EventSystem.current;
            pressOnUI = es != null && (fingerId >= 0 ? es.IsPointerOverGameObject(fingerId) : es.IsPointerOverGameObject());
        }

        if (ended && pressing)
        {
            pressing = false;
            bool isTap = !pressOnUI &&
                         Time.unscaledTime - pressTime < TapMaxDuration &&
                         (pos - pressPos).sqrMagnitude < TapMaxMove * TapMaxMove;
            if (isTap) OnTap(pos);
        }
    }

    void OnTap(Vector2 screenPos)
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        Vector3 world = cam.ScreenToWorldPoint(screenPos);
        EnemyController hit = PickEnemy(world);

        if (hit == null || hit == target)
        {
            Close();   // 敵以外、または同じ敵をもう一度タップ
            return;
        }
        Open(hit);
    }

    // タップした位置の敵。当たり判定に入っていなければ、近くの一番近い敵
    static EnemyController PickEnemy(Vector2 world)
    {
        // ★ 敵の体の絵より一回り大きい範囲（TapPadding）を当たりにする。重なっていたら中心が近い方
        EnemyController hit = null;
        float hitDistance = float.MaxValue;
        foreach (EnemyController ec in FindObjectsOfType<EnemyController>())
        {
            if (ec.GetCurrentHP() <= 0f) continue;
            Bounds b = BodyBounds(ec);
            b.Expand(TapPadding * 2f);
            if (!b.Contains(new Vector3(world.x, world.y, b.center.z))) continue;
            float d = Vector2.Distance(world, b.center);
            if (d < hitDistance)
            {
                hitDistance = d;
                hit = ec;
            }
        }
        if (hit != null) return hit;

        foreach (Collider2D col in Physics2D.OverlapPointAll(world))
        {
            EnemyController ec = col.GetComponentInParent<EnemyController>();
            if (ec != null && ec.GetCurrentHP() > 0f) return ec;
        }

        EnemyController best = null;
        float bestDistance = PickRadius;
        foreach (EnemyController ec in FindObjectsOfType<EnemyController>())
        {
            if (ec.GetCurrentHP() <= 0f) continue;
            float d = Vector2.Distance(world, ec.transform.position);
            if (d < bestDistance)
            {
                bestDistance = d;
                best = ec;
            }
        }
        return best;
    }

    // 敵の体の絵の範囲（浮かべている武器・HPバーは除く）
    static Bounds BodyBounds(EnemyController ec)
    {
        bool found = false;
        Bounds bounds = new Bounds(ec.transform.position, Vector3.one * 0.5f);
        foreach (SpriteRenderer sr in ec.GetComponentsInChildren<SpriteRenderer>())
        {
            if (!sr.enabled || sr.sprite == null) continue;
            if (sr.gameObject.name.StartsWith("HeldWeapon")) continue;
            if (sr.GetComponentInParent<Canvas>() != null) continue;
            if (!found) { bounds = sr.bounds; found = true; }
            else bounds.Encapsulate(sr.bounds);
        }
        return bounds;
    }

    // ━━━ 開く・閉じる ━━━
    void Open(EnemyController enemy)
    {
        // スキル選択と同時には出さない
        if (SkillSelectionController.Instance != null) SkillSelectionController.Instance.Deselect("敵のタップ詳細");

        target = enemy;
        BossHealthHUD.Focus(enemy);   // ★ 詳細を見た敵（脅威B以上）のHPを、上の枠に出す
        PlacePanel();
        panel.gameObject.SetActive(true);
        SlowMotion.Request(this, SlowScale);
        SelectionFocus.ShowEnemy(enemy);   // ★ 2026-10-26：カメラが上がり、右側に敵の姿が出る
        BuildContent();
        Refresh();
        openTime = Time.unscaledTime;
    }

    void Close()
    {
        if (target == null && !panel.gameObject.activeSelf) return;
        target = null;
        panel.gameObject.SetActive(false);
        SlowMotion.Release(this);
        SelectionFocus.Hide();
    }

    // ━━━ 中身 ━━━
    void BuildContent()
    {
        EnemyProfile p = target.profile;
        string id = EncyclopediaDatabase.GetEnemyId(target.gameObject);
        int kills = EncyclopediaProgress.GetKills(id);
        string fallback = target.encyclopedia != null && !string.IsNullOrEmpty(target.encyclopedia.displayName)
            ? target.encyclopedia.displayName : id;

        classText.text = p != null ? $"脅威{p.enemyClass}" : "脅威";
        nameText.text = StoryText.GetDisplayName(p, fallback, kills);

        // 持っている武器・能力とクールタイム（横に並べる）
        foreach (Ability a in abilities) if (a.root != null) Destroy(a.root);
        abilities.Clear();

        foreach (EnemyWeapon w in target.GetComponentsInChildren<EnemyWeapon>(true))
            if (w.weaponData != null) AddWeapon(w.weaponData);
        foreach (EnemyMeleeWeapon w in target.GetComponentsInChildren<EnemyMeleeWeapon>(true))
            if (w.weaponData != null) AddWeapon(w.weaponData);

        EnemySkillController skills = target.GetComponent<EnemySkillController>();
        if (skills != null)
            foreach (EnemySkillSlot slot in skills.skillSlots)
                if (slot != null && slot.skillData != null)
                    AddAbility(slot.skillData.iconSprite, slot.skillData.skillName, slot, 0f);

        noAbility.gameObject.SetActive(abilities.Count == 0);
    }

    // 武器：奪うと手に入る武器の名前・見た目で出す（敵用のデータ名は見せない）
    void AddWeapon(WeaponData enemyWeapon)
    {
        WeaponData shown = enemyWeapon.stealResult != null ? enemyWeapon.stealResult : enemyWeapon;
        Sprite icon = shown.iconSprite != null ? shown.iconSprite : shown.weaponSprite;
        float cycle = enemyWeapon.firingDuration + enemyWeapon.postFireDuration + enemyWeapon.chargingDuration;
        AddAbility(icon, shown.weaponName, null, cycle);
    }

    // 能力の印：アイコン、残りのクールタイム（暗い扇形が減っていく）、秒数、名前
    void AddAbility(Sprite icon, string name, EnemySkillSlot slot, float cycle)
    {
        const float Size = 76f, Gap = 128f;
        RectTransform cell = UITheme.NewRect("Ability", abilityList);
        cell.anchorMin = cell.anchorMax = new Vector2(0f, 1f);
        cell.pivot = new Vector2(0f, 1f);
        cell.sizeDelta = new Vector2(Gap - 8f, Size + 30f);
        cell.anchoredPosition = new Vector2(abilities.Count * Gap, 0f);

        Image back = UITheme.NewPanel(cell, new Color(1f, 1f, 1f, 0.08f), "Back");
        back.sprite = GeneratedSprites.Circle;
        back.type = Image.Type.Simple;
        PlaceTopCenter(back.rectTransform, Size);

        Ability a = new Ability { root = cell.gameObject, slot = slot };
        if (icon != null)
        {
            Image img = UITheme.NewPanel(back.rectTransform, Color.white, "Icon");
            img.sprite = icon;
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            UITheme.Stretch(img.rectTransform, 8f, 8f, 8f, 8f);
        }

        a.shade = UITheme.NewPanel(back.rectTransform, new Color(0f, 0f, 0f, 0.62f), "Cooldown");
        a.shade.sprite = GeneratedSprites.Circle;
        a.shade.type = Image.Type.Filled;
        a.shade.fillMethod = Image.FillMethod.Radial360;
        a.shade.fillOrigin = (int)Image.Origin360.Top;
        a.shade.fillClockwise = false;
        a.shade.fillAmount = 0f;
        UITheme.Stretch(a.shade.rectTransform);

        a.time = UITheme.NewText(back.rectTransform, slot == null ? $"{cycle:0.0}秒" : "", 24f, Color.white,
            TextAlignmentOptions.Center, "Time");
        a.time.outlineWidth = 0.25f;
        a.time.outlineColor = Color.black;
        UITheme.Stretch(a.time.rectTransform);
        if (slot == null) { a.time.fontSize = 20f; UITheme.Stretch(a.time.rectTransform, 0f, -4f, 0f, Size * 0.6f); }   // 武器は周期を下に小さく

        TextMeshProUGUI label = UITheme.NewText(cell, name, 19f, LightSub, TextAlignmentOptions.Top, "Name");
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.rectTransform.anchorMin = new Vector2(0f, 0f);
        label.rectTransform.anchorMax = new Vector2(1f, 0f);
        label.rectTransform.pivot = new Vector2(0.5f, 0f);
        label.rectTransform.sizeDelta = new Vector2(0f, 26f);
        label.rectTransform.anchoredPosition = Vector2.zero;

        foreach (Graphic g in cell.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        abilities.Add(a);
    }

    static void PlaceTopCenter(RectTransform r, float size)
    {
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 1f);
        r.pivot = new Vector2(0.5f, 1f);
        r.sizeDelta = new Vector2(size, size);
        r.anchoredPosition = Vector2.zero;
    }

    // 毎フレーム変わる物：残りHP、スキルの残りのクールタイム
    void Refresh()
    {
        float hp = Mathf.Max(0f, target.GetCurrentHP());
        hpText.text = $"HP {hp:0} / {target.maxHP:0}";
        hpFill.fillAmount = target.maxHP > 0f ? hp / target.maxHP : 0f;

        foreach (Ability a in abilities)
        {
            if (a.slot == null || a.shade == null) continue;
            float ct = Mathf.Max(a.slot.GetCooldown(), 0.01f);
            float left = a.slot.readyToCast ? 0f : Mathf.Max(0f, ct - a.slot.cooldownTimer);
            a.shade.fillAmount = left / ct;
            a.time.text = a.slot.readyToCast ? "!" : left > 0.05f ? $"{left:0.0}" : "";
        }

        // 現れる時：上から少し下りながら、ふわっと
        float k = Mathf.Clamp01((Time.unscaledTime - openTime) / 0.3f);
        k = 1f - (1f - k) * (1f - k);
        panelGroup.alpha = k;
        panel.anchoredPosition = new Vector2(0f, panelY + 30f * (1f - k));
    }

    // 画面の上（切り欠き・ボスのHPの枠の下）に置く
    void PlacePanel()
    {
        Canvas canvas = panel.GetComponentInParent<Canvas>();
        float scale = canvas != null && canvas.rootCanvas.scaleFactor > 0f ? canvas.rootCanvas.scaleFactor : 1f;
        float safeTop = (Screen.height - Screen.safeArea.yMax) / scale;
        panelY = -safeTop - TopMargin;
        panel.anchoredPosition = new Vector2(0f, panelY);
    }

    // ━━━ 組み立て：画面の上の、半透明の黒い帯 ━━━
    const float TopMargin = 150f;   // 画面の上から（ボスのHPの枠・一時停止ボタンの下）

    void Build()
    {
        RectTransform root = StoryUI.Ensure().Root;

        Image bg = UITheme.NewPanel(root, PanelColor, "EnemyTapDetail");
        bg.sprite = null;
        bg.type = Image.Type.Simple;
        panel = bg.rectTransform;
        panel.anchorMin = new Vector2(0f, 1f);
        panel.anchorMax = new Vector2(1f, 1f);
        panel.pivot = new Vector2(0.5f, 1f);
        panel.sizeDelta = new Vector2(-48f, 300f);
        panel.anchoredPosition = new Vector2(0f, -TopMargin);
        panelGroup = bg.gameObject.AddComponent<CanvasGroup>();
        panelGroup.blocksRaycasts = false;
        Outline line = bg.gameObject.AddComponent<Outline>();
        line.effectColor = FrameColor;
        line.effectDistance = new Vector2(2f, -2f);

        classText = UITheme.NewText(panel, "", 26f, FrameColor, TextAlignmentOptions.Left, "Class");
        UITheme.PlaceTopLeft(classText.rectTransform, 24f, 16f, 130f, 44f);

        nameText = UITheme.NewText(panel, "", 36f, UITheme.LightText, TextAlignmentOptions.Left, "Name");
        nameText.textWrappingMode = TextWrappingModes.NoWrap;
        nameText.overflowMode = TextOverflowModes.Ellipsis;
        UITheme.PlaceTopStretch(nameText.rectTransform, 24f, 12f, 48f);
        nameText.rectTransform.offsetMin = new Vector2(150f, nameText.rectTransform.offsetMin.y);

        // HPバー（数字はバーの上に重ねる）
        Image hpBg = UITheme.NewPanel(panel, new Color(0f, 0f, 0f, 0.6f), "HPBar");
        hpBg.sprite = null;
        UITheme.PlaceTopStretch(hpBg.rectTransform, 24f, 68f, 34f);
        hpFill = UITheme.NewPanel(hpBg.rectTransform, UITheme.Danger, "Fill");
        hpFill.type = Image.Type.Filled;
        hpFill.sprite = null;
        hpFill.fillMethod = Image.FillMethod.Horizontal;
        UITheme.Stretch(hpFill.rectTransform, 3f, 3f, 3f, 3f);
        hpText = UITheme.NewText(hpBg.rectTransform, "", 24f, Color.white, TextAlignmentOptions.Center, "HP");
        hpText.outlineWidth = 0.25f;
        hpText.outlineColor = Color.black;
        UITheme.Stretch(hpText.rectTransform);

        // 状態（バフ・デバフの印）
        TextMeshProUGUI statusTitle = UITheme.NewText(panel, "状態", 22f, LightSub, TextAlignmentOptions.Left, "StatusTitle");
        UITheme.PlaceTopLeft(statusTitle.rectTransform, 24f, 116f, 80f, 52f);
        StatusIconRow row = StatusIconRow.Create(panel, 48f, 6f, true, () => target != null ? target.gameObject : null);
        RectTransform rr = row.Rect;
        rr.anchorMin = rr.anchorMax = new Vector2(0f, 1f);
        rr.pivot = new Vector2(0f, 0.5f);
        rr.sizeDelta = new Vector2(600f, 48f);
        rr.anchoredPosition = new Vector2(104f, -142f);

        // 能力（武器・スキルとクールタイム）
        TextMeshProUGUI abilityTitle = UITheme.NewText(panel, "能力", 22f, LightSub, TextAlignmentOptions.Left, "AbilityTitle");
        UITheme.PlaceTopLeft(abilityTitle.rectTransform, 24f, 178f, 80f, 40f);
        abilityList = UITheme.NewRect("Abilities", panel);
        UITheme.Inset(abilityList, 104f, 178f, 24f, 8f);
        noAbility = UITheme.NewText(abilityList, "なし", 24f, LightSub, TextAlignmentOptions.TopLeft, "None");
        UITheme.Stretch(noAbility.rectTransform);

        foreach (Graphic g in panel.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;

        // 選んだ敵の足元の印（紫の輪）
        GameObject markerObj = new GameObject("EnemyTapMarker");
        marker = markerObj.AddComponent<SpriteRenderer>();
        marker.sprite = MarkerSprite();
        marker.color = new Color(FrameColor.r, FrameColor.g, FrameColor.b, 0.9f);
        RenderLayers.Set(marker, "Effect");
        marker.sortingOrder = 5;
        marker.enabled = false;
    }

    // 印の輪（白。色は使う側で付ける）。直径1ユニット
    static Sprite markerSprite;
    static Sprite MarkerSprite()
    {
        if (markerSprite != null) return markerSprite;
        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Point,
            name = "EnemyTapMarker"
        };
        Color[] pixels = new Color[size * size];
        float c = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                pixels[y * size + x] = new Color(1f, 1f, 1f, d > 0.82f && d < 0.97f ? 1f : 0f);
            }
        tex.SetPixels(pixels);
        tex.Apply();
        markerSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return markerSprite;
    }
}
