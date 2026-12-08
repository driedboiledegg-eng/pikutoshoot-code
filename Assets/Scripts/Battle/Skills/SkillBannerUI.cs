using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ スキル発動・アイテム入手の演出
//
// 【直した点】
//  ・画面のまん中だと戦闘が見えなくなるので、上の方に寄せた
//  ・同時にいくつ発動しても見られるように、新しいものが下に出て、
//    古いものが上へ押し上がっていく積み上げ式にした
//  ・武器やスキルを手に入れた時も、同じ見た目で知らせる
//
// どのシーンでも使えるように、自前のCanvasを作って一番手前に出す。
// 時間は unscaledDeltaTime を使うので、スロー演出中でも同じ速さで動く。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class SkillBannerUI : MonoBehaviour
{
    // ★ 画面左下（スキルボタンの少し上）に出す。
    //   中央だと戦闘が見えなくなるため。
    //   左下から上へ積み上がっていく。
    const float LeftMargin = 24f;
    const float BaseY = 580f;   // 画面下端からの高さ（スキルバーの上）
    const float StepY = 112f;
    const int MaxVisible = 4;

    const float PlateWidth = 560f;
    const float PlateHeight = 96f;

    static SkillBannerUI instance;
    static SkillBannerUI instanceRight;   // ★ 2026-10-23：手に入れた知らせは右側に積む（スキルの知らせと分ける）
    bool right;

    public struct Request
    {
        public string title;
        public string sub;
        public Sprite icon;
        public Color accent;
        public float scale;   // 1=通常、0.7=控えめ
        public float hold;
        public bool right;    // 右側に出す（手に入れた知らせ）
        public Style style;   // ★ 2026-10-23：奪った（紫の帯）／手に入れた（羊皮紙の帯）
        public bool isNew;    // 初めて手に入れた（封蝋の印）
        public string typeLabel;
    }

    // 帯の見た目。絵（UI/Loot）が無ければ以前の板（Plain）
    public enum Style { Plain, Steal, Gain }
    static readonly Color GainTitle = new Color(0.25f, 0.15f, 0.08f, 1f);
    static readonly Color GainSub = new Color(0.45f, 0.28f, 0.12f, 1f);
    static readonly Color StealSub = new Color(0.85f, 0.7f, 1f, 1f);

    static string TypeArt(string label)
    {
        if (string.IsNullOrEmpty(label)) return null;
        if (label.Contains("武器")) return "Loot/type_weapon";
        if (label.Contains("アクセ")) return "Loot/type_accessory";
        return "Loot/type_skill";
    }

    readonly List<BannerView> active = new List<BannerView>();
    readonly List<BannerView> pool = new List<BannerView>();
    RectTransform root;

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 外から呼ぶ入口
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public static void Show(string skillName, SkillData data)
    {
        Sprite icon = data != null ? data.iconSprite : null;
        int rarity = data != null ? data.rarity : 0;
        Show(skillName, icon, rarity);
    }

    public static void Show(string skillName, Sprite icon, int rarity)
    {
        Push(new Request
        {
            title = skillName,
            sub = "SKILL",
            icon = icon,
            accent = ItemCardView.RarityColor(Mathf.Clamp(rarity, 0, 4)),
            scale = 1f,
            hold = 0.9f,
        });
    }

    // 武器・スキル・アクセサリを手に入れた時
    public static void ShowGain(string itemName, Sprite icon, int rarity,
        string typeLabel)
    {
        Push(new Request
        {
            title = itemName,
            sub = string.IsNullOrEmpty(typeLabel)
                ? "手に入れた！" : typeLabel + " を手に入れた！",
            icon = icon,
            accent = ItemCardView.RarityColor(Mathf.Clamp(rarity, 0, 4)),
            scale = 1f,
            hold = 1.3f,
            right = true,
            style = Style.Gain,
            typeLabel = typeLabel,
        });
    }

    // ★ 敵から武器・能力を奪った時（奪った物がプレイヤーに届いた瞬間に出す）
    //   初めて手に入れた物には「NEW」を付ける
    public static void ShowSteal(string itemName, Sprite icon, int rarity,
        string typeLabel, bool isNew)
    {
        Push(new Request
        {
            title = isNew && !HasArt ? "NEW  " + itemName : itemName,
            sub = typeLabel + "を奪い取った！",
            icon = icon,
            accent = ItemCardView.RarityColor(Mathf.Clamp(rarity, 0, 4)),
            // ★ 2026-11-22 強弱：持っている物は小さく短く。初めての物は帯に加えて大きな知らせ（NewStealSpotlight）
            scale = isNew ? 1.1f : 0.82f,
            hold = isNew ? 1.6f : 1.0f,
            right = true,
            style = Style.Steal,
            isNew = isNew,
            typeLabel = typeLabel,
        });
    }

    static bool HasArt => UIArt.Get("Loot/banner_steal") != null;

    // ★ 落ちている武器を拾った時（0章の木の枝・石）
    public static void ShowPickup(string itemName, Sprite icon, int rarity,
        string typeLabel, bool isNew)
    {
        Push(new Request
        {
            title = isNew && !HasArt ? "NEW  " + itemName : itemName,
            sub = typeLabel + "を手に入れた",
            icon = icon,
            accent = ItemCardView.RarityColor(Mathf.Clamp(rarity, 0, 4)),
            scale = isNew ? 1.1f : 1f,
            hold = 1.5f,
            right = true,
            style = Style.Gain,
            isNew = isNew,
            typeLabel = typeLabel,
        });
    }

    // 「効果終了」のような短い知らせ（控えめに出す）
    public static void ShowMessage(string message)
    {
        Push(new Request
        {
            title = message,
            sub = "",
            icon = null,
            accent = new Color(0.62f, 0.66f, 0.8f),
            scale = 0.72f,
            hold = 0.7f,
        });
    }

    static void Push(Request request)
    {
        if (string.IsNullOrEmpty(request.title)) return;
        Ensure();
        SkillBannerUI target = request.right ? instanceRight : instance;
        if (target != null) target.Spawn(request);
    }

    static void Ensure()
    {
        if (instance != null) return;

        GameObject obj = new GameObject("SkillBannerUI");
        DontDestroyOnLoad(obj);

        Canvas canvas = obj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500; // 何よりも手前に出す

        CanvasScaler scaler = obj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1000f, 1920f);
        // ★ どんな形の画面でも、基準の大きさを画面の中に収める（縦長の iPhone で左右が見切れない）
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        instance = obj.AddComponent<SkillBannerUI>();

        instance.root = NewRect("Stack", obj.transform);
        instance.root.anchorMin = instance.root.anchorMax = new Vector2(0f, 0f);
        instance.root.pivot = new Vector2(0f, 0f);
        instance.root.anchoredPosition = new Vector2(LeftMargin, 0f);
        instance.root.sizeDelta = Vector2.zero;

        instanceRight = obj.AddComponent<SkillBannerUI>();
        instanceRight.right = true;
        instanceRight.root = NewRect("StackRight", obj.transform);
        instanceRight.root.anchorMin = instanceRight.root.anchorMax = new Vector2(1f, 0f);
        instanceRight.root.pivot = new Vector2(1f, 0f);
        instanceRight.root.anchoredPosition = new Vector2(-LeftMargin, 0f);
        instanceRight.root.sizeDelta = Vector2.zero;
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // 1枚出す（古いものを1段ずつ上へ押し上げる）
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    void Spawn(Request request)
    {
        // 出しすぎると画面が埋まるので、一番古いものから片付ける
        while (active.Count >= MaxVisible)
        {
            BannerView oldest = active[active.Count - 1];
            active.RemoveAt(active.Count - 1);
            oldest.Dismiss();
        }

        BannerView view = TakeFromPool();
        active.Insert(0, view);
        Relayout();

        view.Play(request, this);
    }

    BannerView TakeFromPool()
    {
        foreach (BannerView view in pool)
            if (view.IsFree) return view;

        BannerView created = BannerView.Create(root, right);
        pool.Add(created);
        return created;
    }

    public void Release(BannerView view)
    {
        if (active.Remove(view)) Relayout();
    }

    void Relayout()
    {
        for (int i = 0; i < active.Count; i++)
            active[i].SetSlot(BaseY + i * StepY);
    }

    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    // バナー1枚ぶんの見た目と動き
    // ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
    public class BannerView : MonoBehaviour
    {
        const int SparkleCount = 8;
        const int StreakCount = 4;

        public bool IsFree { get; private set; } = true;

        RectTransform self;      // 段の位置を受け持つ
        RectTransform plate;     // 横から滑り込む板
        Image plateImage, plateFrame, edgeBar, iconGlow, iconImage, flash, shine;
        Image burst, socket, seal, typeBadge;   // ★ 帯の絵（UI/Loot）を使う時だけ
        Style style;
        TextMeshProUGUI titleText, subText;
        RectTransform[] streaks, sparkles;
        Image[] streakImages, sparkleImages;

        float targetY;
        bool moving;

        bool fromRight;

        public static BannerView Create(Transform parent, bool fromRight = false)
        {
            RectTransform rt = NewRect("Banner", parent);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(fromRight ? 1f : 0f, 0f);
            rt.sizeDelta = new Vector2(PlateWidth, PlateHeight);

            BannerView view = rt.gameObject.AddComponent<BannerView>();
            view.self = rt;
            view.fromRight = fromRight;
            view.Build();
            rt.gameObject.SetActive(false);
            return view;
        }

        void Build()
        {
            // 斜めの線（滑り込みの勢い）
            streaks = new RectTransform[StreakCount];
            streakImages = new Image[StreakCount];
            for (int i = 0; i < StreakCount; i++)
            {
                Image s = NewImage(self, GeneratedSprites.SoftBand);
                Center(s.rectTransform);
                s.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -18f);
                streaks[i] = s.rectTransform;
                streakImages[i] = s;
            }

            // 板
            plate = NewRect("Plate", self);
            Center(plate);
            plate.sizeDelta = new Vector2(PlateWidth, PlateHeight);

            plateImage = plate.gameObject.AddComponent<Image>();
            plateImage.sprite = GeneratedSprites.RoundedRect;
            plateImage.type = Image.Type.Sliced;
            plateImage.color = new Color(0.07f, 0.06f, 0.11f, 0.94f);
            plateImage.raycastTarget = false;

            // 板の上を光が横切る（板の形に切り抜く）
            RectTransform shineMask = NewRect("ShineMask", plate);
            shineMask.anchorMin = Vector2.zero;
            shineMask.anchorMax = Vector2.one;
            shineMask.offsetMin = shineMask.offsetMax = Vector2.zero;
            shineMask.gameObject.AddComponent<RectMask2D>();

            shine = NewImage(shineMask, GeneratedSprites.SoftBand);
            Center(shine.rectTransform);
            shine.rectTransform.sizeDelta = new Vector2(130f, PlateHeight * 2.4f);
            shine.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -22f);

            // 左端の色帯
            edgeBar = NewImage(plate, GeneratedSprites.RoundedRect);
            edgeBar.type = Image.Type.Sliced;
            RectTransform edgeRect = edgeBar.rectTransform;
            edgeRect.anchorMin = new Vector2(0f, 0f);
            edgeRect.anchorMax = new Vector2(0f, 1f);
            edgeRect.pivot = new Vector2(0f, 0.5f);
            edgeRect.anchoredPosition = Vector2.zero;
            edgeRect.sizeDelta = new Vector2(16f, 0f);

            // アイコンと後光
            iconGlow = NewImage(plate, GeneratedSprites.RadialGlow);
            PlaceLeft(iconGlow.rectTransform, 64f, 112f);

            // ★ 奪った時の紫の弾ける光と、アイコンの丸い台（絵がある時）
            burst = NewImage(plate, null);
            burst.preserveAspect = true;
            socket = NewImage(plate, null);
            socket.preserveAspect = true;

            iconImage = NewImage(plate, null);
            iconImage.preserveAspect = true;
            IconTilt.Attach(iconImage);
            PlaceLeft(iconImage.rectTransform, 64f, 70f);

            // 名前
            titleText = NewText(plate, "", 36f, Color.white, TextAlignmentOptions.Left);
            titleText.textWrappingMode = TextWrappingModes.NoWrap;
            titleText.enableAutoSizing = true;
            titleText.fontSizeMin = 20f;
            titleText.fontSizeMax = 36f;
            RectTransform titleRect = titleText.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 0.36f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.offsetMin = new Vector2(112f, 0f);
            titleRect.offsetMax = new Vector2(-18f, -10f);

            // 小さい方の文字（SKILL / 手に入れた！）
            subText = NewText(plate, "", 19f, Color.white, TextAlignmentOptions.Left);
            subText.textWrappingMode = TextWrappingModes.NoWrap;
            RectTransform subRect = subText.rectTransform;
            subRect.anchorMin = new Vector2(0f, 0f);
            subRect.anchorMax = new Vector2(1f, 0.36f);
            subRect.offsetMin = new Vector2(114f, 8f);
            subRect.offsetMax = new Vector2(-18f, 0f);

            // ★ 封蝋（初めて手に入れた）と種類の印
            seal = NewImage(plate, null);
            seal.preserveAspect = true;
            typeBadge = NewImage(plate, null);
            typeBadge.preserveAspect = true;

            // 板のふち
            plateFrame = NewImage(plate, GeneratedSprites.RoundedRectThickOutline);
            plateFrame.type = Image.Type.Sliced;
            plateFrame.rectTransform.anchorMin = Vector2.zero;
            plateFrame.rectTransform.anchorMax = Vector2.one;
            plateFrame.rectTransform.offsetMin = Vector2.zero;
            plateFrame.rectTransform.offsetMax = Vector2.zero;

            // 閃光
            flash = NewImage(self, GeneratedSprites.SoftBand);
            Center(flash.rectTransform);

            // 火花
            sparkles = new RectTransform[SparkleCount];
            sparkleImages = new Image[SparkleCount];
            for (int i = 0; i < SparkleCount; i++)
            {
                Image s = NewImage(self, GeneratedSprites.Sparkle);
                Center(s.rectTransform);
                sparkles[i] = s.rectTransform;
                sparkleImages[i] = s;
            }
        }

        // 段の位置へなめらかに移動する（古いものが上へ押し上がる動き）
        public void SetSlot(float y)
        {
            targetY = y;

            // ★ まだ出していない（非アクティブな）板はコルーチンを回せないので、
            //   その場で位置だけ合わせる。
            //   これを忘れると「Coroutine couldn't be started」が出る。
            if (!gameObject.activeInHierarchy)
            {
                self.anchoredPosition = new Vector2(0f, targetY);
                return;
            }

            if (!moving) StartCoroutine(MoveToSlot());
        }

        IEnumerator MoveToSlot()
        {
            moving = true;
            while (Mathf.Abs(self.anchoredPosition.y - targetY) > 0.5f)
            {
                float y = Mathf.Lerp(self.anchoredPosition.y, targetY,
                    1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
                self.anchoredPosition = new Vector2(0f, y);
                yield return null;
            }
            self.anchoredPosition = new Vector2(0f, targetY);
            moving = false;
        }

        public void Play(Request request, SkillBannerUI owner)
        {
            IsFree = false;
            StopAllCoroutines();
            moving = false;
            gameObject.SetActive(true);
            self.anchoredPosition = new Vector2(0f, targetY);
            StartCoroutine(Sequence(request, owner));
        }

        // 押し出されて消える
        public void Dismiss()
        {
            StopAllCoroutines();
            moving = false;
            gameObject.SetActive(false);
            IsFree = true;
        }

        IEnumerator Sequence(Request request, SkillBannerUI owner)
        {
            float width = PlateWidth * request.scale;
            float height = PlateHeight * request.scale;
            self.sizeDelta = new Vector2(width, height);
            plate.sizeDelta = new Vector2(width, height);

            Apply(request);

            // ─── ① 滑り込み ───
            const float inTime = 0.26f;
            float t = 0f;
            while (t < inTime)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / inTime);
                float eased = EaseOutBack(p);

                plate.anchoredPosition = new Vector2(
                    Mathf.Lerp((fromRight ? 1f : -1f) * width * 1.3f, 0f, eased), 0f);
                SetAlphas(request, p);

                float scale = Mathf.Lerp(1.3f, 1f, p);
                titleText.rectTransform.localScale = new Vector3(scale, scale, 1f);

                UpdateFlash(p, request.accent, width, height);
                UpdateBurst(t);
                UpdateStreaks(p, request.accent, width, height);
                UpdateSparkles(p, request.accent, width, height);
                yield return null;
            }

            plate.anchoredPosition = Vector2.zero;
            titleText.rectTransform.localScale = Vector3.one;
            SetAlpha(flash, 0f);
            for (int i = 0; i < StreakCount; i++) SetAlpha(streakImages[i], 0f);

            // ─── ② 見せる（板の上を光が横切る）───
            float shown = 0f;
            while (shown < request.hold)
            {
                shown += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(shown / 0.5f);
                shine.rectTransform.anchoredPosition =
                    new Vector2(Mathf.Lerp(-width * 0.8f, width * 0.8f, p), 0f);
                SetAlpha(shine, Mathf.Sin(p * Mathf.PI) * 0.32f);
                UpdateBurst(inTime + shown);

                UpdateSparkles(1f + shown, request.accent, width, height);
                yield return null;
            }

            // ─── ③ 送り出す ───
            const float outTime = 0.22f;
            t = 0f;
            while (t < outTime)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / outTime);
                plate.anchoredPosition = new Vector2(p * p * width * 1.1f, 0f);
                SetAlphas(request, 1f - p);
                yield return null;
            }

            for (int i = 0; i < SparkleCount; i++) SetAlpha(sparkleImages[i], 0f);
            SetAlpha(shine, 0f);

            gameObject.SetActive(false);
            IsFree = true;
            if (owner != null) owner.Release(this);
        }

        void Apply(Request request)
        {
            ApplyStyle(request);
            titleText.text = request.title;
            titleText.fontSizeMax = 36f * request.scale;
            titleText.fontSizeMin = 19f * request.scale;

            subText.text = request.sub;
            subText.gameObject.SetActive(!string.IsNullOrEmpty(request.sub));
            subText.fontSize = UITheme.Readable(19f) * request.scale;

            iconImage.sprite = request.icon;
            iconImage.enabled = request.icon != null;
            iconGlow.enabled = request.icon != null;

            float left = request.icon != null ? 112f * request.scale : 32f;
            if (request.icon != null)
            {
                PlaceLeft(iconGlow.rectTransform, 64f * request.scale, 112f * request.scale);
                PlaceLeft(iconImage.rectTransform, 64f * request.scale, 70f * request.scale);
            }
            titleText.rectTransform.offsetMin =
                new Vector2(left, titleText.rectTransform.offsetMin.y);
            subText.rectTransform.offsetMin =
                new Vector2(left + 2f, subText.rectTransform.offsetMin.y);
        }

        void SetAlphas(Request request, float a)
        {
            a = Mathf.Clamp01(a);
            bool art = style != Style.Plain;
            SetAlpha(plateImage, art ? a : a * 0.94f);
            plateFrame.color = WithAlpha(request.accent, art ? 0f : a);
            edgeBar.color = WithAlpha(request.accent, art ? 0f : a);
            iconGlow.color = WithAlpha(request.accent, a * 0.5f);
            SetAlpha(iconImage, request.icon != null ? a : 0f);
            titleText.color = WithAlpha(style == Style.Gain ? GainTitle : Color.white, a);
            subText.color = style == Style.Gain ? WithAlpha(GainSub, a)
                : style == Style.Steal ? WithAlpha(StealSub, a) : WithAlpha(request.accent, a * 0.95f);
            if (socket.enabled) SetAlpha(socket, a);
            if (seal.enabled) SetAlpha(seal, a);
            if (typeBadge.enabled) SetAlpha(typeBadge, a);
            if (burst.enabled && a < 1f && style == Style.Steal) SetAlpha(burst, Mathf.Min(burst.color.a, a));
        }

        // ★ 帯の絵（UI/Loot）：奪った＝紫の破れた羊皮紙、手に入れた＝羊皮紙。台・封蝋・種類の印
        void ApplyStyle(Request request)
        {
            Sprite plateArt = request.style == Style.Steal ? UIArt.Get("Loot/banner_steal")
                : request.style == Style.Gain ? UIArt.Get("Loot/banner_gain") : null;
            style = plateArt != null ? request.style : Style.Plain;
            bool art = style != Style.Plain;
            float s = request.scale;

            plateImage.sprite = art ? plateArt : GeneratedSprites.RoundedRect;
            plateImage.type = Image.Type.Sliced;
            // 小さな絵を大きな帯に伸ばすので、ふちの太さを帯の高さに合わせる
            plateImage.pixelsPerUnitMultiplier = art ? plateArt.rect.height / (PlateHeight * s) : 1f;
            plateImage.color = art ? Color.white : new Color(0.07f, 0.06f, 0.11f, 0.94f);

            Sprite socketArt = art ? UIArt.Get(style == Style.Steal ? "Loot/socket_steal" : "Loot/socket_gain") : null;
            socket.sprite = socketArt;
            socket.enabled = socketArt != null && request.icon != null;
            if (socket.enabled) PlaceLeft(socket.rectTransform, 62f * s, 112f * s);

            Sprite burstArt = style == Style.Steal ? UIArt.Get("Loot/burst") : null;
            burst.sprite = burstArt;
            burst.enabled = burstArt != null && request.icon != null;
            if (burst.enabled) { PlaceLeft(burst.rectTransform, 62f * s, 170f * s); SetAlpha(burst, 0f); }

            Sprite sealArt = art && request.isNew ? UIArt.Get("Loot/seal_new") : null;
            seal.sprite = sealArt;
            seal.enabled = sealArt != null;
            if (seal.enabled) PlaceLeft(seal.rectTransform, 22f * s, 46f * s, 30f * s);

            Sprite typeArt = art && request.icon != null ? UIArt.Get(TypeArt(request.typeLabel)) : null;
            typeBadge.sprite = typeArt;
            typeBadge.enabled = typeArt != null;
            if (typeBadge.enabled) PlaceLeft(typeBadge.rectTransform, 100f * s, 38f * s, -30f * s);

            iconGlow.gameObject.SetActive(!art);   // 絵の台がある時は、丸い光は出さない
        }

        // 奪った時：紫の光が弾けて広がり、消える
        void UpdateBurst(float t)
        {
            if (!burst.enabled) return;
            float p = Mathf.Clamp01(t / 0.7f);
            float k = Mathf.Lerp(0.6f, 1.25f, 1f - (1f - p) * (1f - p));
            burst.rectTransform.localScale = new Vector3(k, k, 1f);
            burst.rectTransform.localRotation = Quaternion.Euler(0f, 0f, p * 40f);
            SetAlpha(burst, p < 0.2f ? p / 0.2f : 1f - (p - 0.2f) / 0.8f);
        }

        void UpdateFlash(float p, Color accent, float width, float height)
        {
            float grow = Mathf.Clamp01(p / 0.45f);
            flash.rectTransform.sizeDelta = new Vector2(
                Mathf.Lerp(100f, width * 1.4f, grow), height * 1.5f);
            flash.color = WithAlpha(Color.Lerp(accent, Color.white, 0.7f),
                Mathf.Clamp01(1f - p * 1.6f) * 0.7f);
        }

        void UpdateStreaks(float p, Color accent, float width, float height)
        {
            for (int i = 0; i < StreakCount; i++)
            {
                float offset = (i - (StreakCount - 1) * 0.5f) / StreakCount;
                float travel = Mathf.Lerp(-width * 0.7f, width * 0.75f,
                    Mathf.Clamp01(p * 1.5f + Mathf.Abs(offset)));

                streaks[i].sizeDelta = new Vector2(Mathf.Lerp(220f, 50f, p), 8f + i * 3f);
                streaks[i].anchoredPosition = new Vector2(travel, offset * height * 1.6f);
                streakImages[i].color = WithAlpha(
                    Color.Lerp(accent, Color.white, 0.5f),
                    Mathf.Clamp01(1f - p * 1.4f) * 0.5f);
            }
        }

        void UpdateSparkles(float p, Color accent, float width, float height)
        {
            for (int i = 0; i < SparkleCount; i++)
            {
                float angle = i * (Mathf.PI * 2f / SparkleCount) + p * 0.6f;
                float spread = Mathf.Clamp01(p) * (70f + (i % 3) * 30f);

                sparkles[i].anchoredPosition = new Vector2(
                    -width * 0.38f + Mathf.Cos(angle) * spread * 1.4f,
                    Mathf.Sin(angle) * spread);

                float size = Mathf.Lerp(22f, 7f, Mathf.Clamp01(p));
                sparkles[i].sizeDelta = new Vector2(size, size);
                sparkles[i].localRotation =
                    Quaternion.Euler(0f, 0f, p * 180f + i * 30f);
                sparkleImages[i].color = WithAlpha(
                    Color.Lerp(accent, Color.white, 0.4f),
                    Mathf.Clamp01(1f - p) * 0.85f);
            }
        }

        static void Center(RectTransform rt)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
        }

        static void PlaceLeft(RectTransform rt, float x, float size, float y = 0f)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(size, size);
        }
    }

    // ─── 小物 ───
    static float EaseOutBack(float t)
    {
        const float c1 = 1.8f;
        const float c3 = c1 + 1f;
        float x = t - 1f;
        return 1f + c3 * x * x * x + c1 * x * x;
    }

    static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

    static void SetAlpha(Graphic g, float a)
    {
        if (g == null) return;
        g.color = WithAlpha(g.color, a);
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return (RectTransform)obj.transform;
    }

    static Image NewImage(Transform parent, Sprite sprite)
    {
        RectTransform rt = NewRect("Image", parent);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        img.color = new Color(1f, 1f, 1f, 0f);
        return img;
    }

    static TextMeshProUGUI NewText(Transform parent, string text, float size,
        Color color, TextAlignmentOptions align)
    {
        RectTransform rt = NewRect("Text", parent);
        TextMeshProUGUI tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (GameFonts.Japanese != null) tmp.font = GameFonts.Japanese;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        return tmp;
    }
}
