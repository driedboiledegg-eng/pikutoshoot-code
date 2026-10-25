using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 敵のタップ詳細（docs/STORY_IMPL.md §5-2）
//
// 敵を短くタップすると、スキル選択と同じスローモーションになり、画面の左に詳細が出る。
//   ・押してすぐ離した時だけ（長押しは軌道拡大なので区別する）。UIの上は除く
//   ・同じ敵をもう一度タップ、または敵以外の場所をタップで閉じる。敵が倒れたら自動で閉じる
//   ・スキルカードを選んだら閉じる（同じ場所に出るので、同時に1つだけ）。ポーズ・リザルト中も閉じる
// 表示：呼び名（クラス付き）、残りHP、見た目（S・Aは黒塗りの立ち絵、他は紫の濃淡）、
//       持っている武器・能力とクールタイム。予兆の章では、黒塗りの立ち絵がときどき一瞬透ける。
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

    static readonly Color PanelColor = new Color(0.08f, 0.06f, 0.12f, 0.92f);
    static readonly Color FrameColor = new Color(0.55f, 0.35f, 0.85f, 1f);
    static readonly Color PortraitBlack = new Color(0.05f, 0.04f, 0.08f, 1f);

    EnemyController target;

    // 入力
    bool pressing;
    bool pressOnUI;
    float pressTime;
    Vector2 pressPos;

    // 画面
    RectTransform panel;
    TextMeshProUGUI classText;
    TextMeshProUGUI nameText;
    Image portrait;
    bool portraitIsSecret;
    TextMeshProUGUI hpText;
    Image hpFill;
    RectTransform itemList;
    readonly List<GameObject> itemRows = new List<GameObject>();
    SpriteRenderer marker;
    float nextPeekTime;
    float peekEndTime;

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
        panel.gameObject.SetActive(true);
        SlowMotion.Request(this, SlowScale);
        BuildContent();
        Refresh();
        nextPeekTime = Time.unscaledTime + Random.Range(1f, 3f);
    }

    void Close()
    {
        if (target == null && !panel.gameObject.activeSelf) return;
        target = null;
        panel.gameObject.SetActive(false);
        SlowMotion.Release(this);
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

        // 見た目：S・Aは黒塗りの立ち絵。それ以外は戦闘中と同じ紫の濃淡のアイコン
        portraitIsSecret = p != null && p.portrait != null &&
                           (p.enemyClass == EnemyClass.S || p.enemyClass == EnemyClass.A);
        portrait.material = null;
        if (portraitIsSecret)
        {
            portrait.sprite = p.portrait;
            portrait.color = PortraitBlack;
        }
        else
        {
            SpriteRenderer body = target.GetComponentInChildren<SpriteRenderer>();
            portrait.sprite = body != null ? body.sprite : null;
            portrait.color = Color.white;
            StoryIcon.Apply(portrait, StoryText.GetMonsterTone(p, kills, StoryProgress.CurrentStagePerception));
        }
        portrait.enabled = portrait.sprite != null;

        // 持っている武器・能力とクールタイム
        foreach (GameObject row in itemRows) Destroy(row);
        itemRows.Clear();

        foreach (EnemyWeapon w in target.GetComponentsInChildren<EnemyWeapon>(true))
            if (w.weaponData != null) AddWeaponRow(w.weaponData);
        foreach (EnemyMeleeWeapon w in target.GetComponentsInChildren<EnemyMeleeWeapon>(true))
            if (w.weaponData != null) AddWeaponRow(w.weaponData);

        EnemySkillController skills = target.GetComponent<EnemySkillController>();
        if (skills != null)
            foreach (EnemySkillSlot slot in skills.skillSlots)
                if (slot != null && slot.skillData != null)
                    AddRow(slot.skillData.iconSprite, slot.skillData.skillName, $"CT {slot.GetCooldown():0.0}秒");

        if (itemRows.Count == 0) AddRow(null, "なし", "");
    }

    // 武器：奪うと手に入る武器の名前・見た目で出す（敵用のデータ名は見せない）
    void AddWeaponRow(WeaponData enemyWeapon)
    {
        WeaponData shown = enemyWeapon.stealResult != null ? enemyWeapon.stealResult : enemyWeapon;
        Sprite icon = shown.iconSprite != null ? shown.iconSprite : shown.weaponSprite;
        float cycle = enemyWeapon.firingDuration + enemyWeapon.postFireDuration + enemyWeapon.chargingDuration;
        AddRow(icon, shown.weaponName, $"CT {cycle:0.0}秒");
    }

    void AddRow(Sprite icon, string name, string sub)
    {
        RectTransform row = UITheme.NewRect("Item", itemList);
        row.anchorMin = new Vector2(0f, 1f);
        row.anchorMax = new Vector2(1f, 1f);
        row.pivot = new Vector2(0.5f, 1f);
        row.sizeDelta = new Vector2(0f, 64f);
        row.anchoredPosition = new Vector2(0f, -itemRows.Count * 70f);

        if (icon != null)
        {
            RectTransform iconRect = UITheme.NewRect("Icon", row);
            iconRect.anchorMin = iconRect.anchorMax = new Vector2(0f, 0.5f);
            iconRect.pivot = new Vector2(0f, 0.5f);
            iconRect.sizeDelta = new Vector2(56f, 56f);
            Image img = iconRect.gameObject.AddComponent<Image>();
            img.sprite = icon;
            img.preserveAspect = true;
            img.raycastTarget = false;
            IconTilt.Attach(img);
        }

        TextMeshProUGUI label = UITheme.NewText(row, name, 26f, UITheme.Text, TextAlignmentOptions.Left);
        UITheme.Stretch(label.rectTransform, 66f, 22f, 0f, 0f);
        TextMeshProUGUI subLabel = UITheme.NewText(row, sub, 22f, UITheme.SubText, TextAlignmentOptions.Left);
        UITheme.Stretch(subLabel.rectTransform, 66f, 0f, 0f, 30f);

        itemRows.Add(row.gameObject);
    }

    // 毎フレーム変わる物：残りHP、予兆の章の立ち絵の透け
    void Refresh()
    {
        float hp = Mathf.Max(0f, target.GetCurrentHP());
        hpText.text = $"残りHP {hp:0} / {target.maxHP:0}";
        hpFill.fillAmount = target.maxHP > 0f ? hp / target.maxHP : 0f;

        // ★ 予兆（7〜8章）：黒塗りの立ち絵が一瞬だけ透ける
        if (portraitIsSecret)
        {
            bool unstable = StoryProgress.CurrentStagePerception == PerceptionState.Unstable;
            if (unstable && Time.unscaledTime >= nextPeekTime)
            {
                peekEndTime = Time.unscaledTime + Random.Range(0.06f, 0.12f);
                nextPeekTime = peekEndTime + Random.Range(1.5f, 4f);
            }
            portrait.color = unstable && Time.unscaledTime < peekEndTime
                ? new Color(0.7f, 0.66f, 0.74f, 1f) : PortraitBlack;
        }
    }

    // ━━━ 組み立て（スキル選択の詳細と同じ位置・大きさ）━━━
    void Build()
    {
        RectTransform root = StoryUI.Ensure().Root;

        Image bg = UITheme.NewPanel(root, PanelColor, "EnemyTapDetail");
        panel = bg.rectTransform;
        panel.anchorMin = panel.anchorMax = new Vector2(0f, 0.5f);
        panel.pivot = new Vector2(0f, 0.5f);
        panel.anchoredPosition = new Vector2(24f, 110f);
        panel.sizeDelta = new Vector2(380f, 620f);
        Outline line = bg.gameObject.AddComponent<Outline>();
        line.effectColor = FrameColor;
        line.effectDistance = new Vector2(2f, -2f);

        classText = UITheme.NewText(panel, "", 24f, FrameColor, TextAlignmentOptions.Left, "Class");
        UITheme.PlaceTopStretch(classText.rectTransform, 22f, 16f, 30f);

        nameText = UITheme.NewText(panel, "", 34f, UITheme.Text, TextAlignmentOptions.Left, "Name");
        UITheme.PlaceTopStretch(nameText.rectTransform, 22f, 46f, 44f);

        Image portraitBg = UITheme.NewPanel(panel, new Color(0f, 0f, 0f, 0.35f), "PortraitBg");
        UITheme.PlaceTopStretch(portraitBg.rectTransform, 22f, 100f, 200f);
        // ★ 2026-10-25：姿は真鍮の額の中に（Kit/frame_brass）
        Sprite brass = UIArt.Get("Kit/frame_brass");
        if (brass != null)
        {
            portraitBg.sprite = brass;
            portraitBg.type = Image.Type.Sliced;
            portraitBg.pixelsPerUnitMultiplier = 0.25f;
            portraitBg.color = Color.white;
        }
        portrait = UITheme.NewPanel(portraitBg.rectTransform, Color.white, "Portrait");
        portrait.type = Image.Type.Simple;
        portrait.preserveAspect = true;
        UITheme.Stretch(portrait.rectTransform, 10f, 10f, 10f, 10f);

        hpText = UITheme.NewText(panel, "", 24f, UITheme.SubText, TextAlignmentOptions.Left, "HP");
        UITheme.PlaceTopStretch(hpText.rectTransform, 22f, 310f, 32f);

        Image hpBg = UITheme.NewPanel(panel, new Color(0f, 0f, 0f, 0.5f), "HPBar");
        UITheme.PlaceTopStretch(hpBg.rectTransform, 22f, 344f, 18f);
        hpFill = UITheme.NewPanel(hpBg.rectTransform, UITheme.Danger, "Fill");
        hpFill.type = Image.Type.Filled;
        hpFill.sprite = null;
        hpFill.fillMethod = Image.FillMethod.Horizontal;
        UITheme.Stretch(hpFill.rectTransform);

        TextMeshProUGUI itemsTitle = UITheme.NewText(panel, "所持", 24f, FrameColor, TextAlignmentOptions.Left, "ItemsTitle");
        UITheme.PlaceTopStretch(itemsTitle.rectTransform, 22f, 374f, 30f);

        itemList = UITheme.NewRect("Items", panel);
        UITheme.Inset(itemList, 22f, 410f, 22f, 20f);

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
