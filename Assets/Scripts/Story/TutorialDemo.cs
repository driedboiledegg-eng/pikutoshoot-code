using UnityEngine;
using UnityEngine.UI;

// ★ 動く見本（2026-12-26）：長押し → 輪が白く溜まって金になる → 離す → 武器が一周して、囲む敵をまとめて倒す
//   案内役（TutorialCoach）の小さな札と、ポーズの「遊び方」（HowToPlayView）で同じ物を使う。ゲームの中の色・動きとそろえる
public class TutorialDemo : MonoBehaviour
{
    const float Loop = 3.6f, Press = 0.5f, Full = 1.9f, Release = 2.35f, Sweep = 0.4f;
    const float RingSize = 230f, Orbit = 78f, FoeAt = 104f;
    const int Foes = 5;

    static readonly Color Crystal = new Color32(0x6F, 0xD8, 0xFF, 0xFF);
    static readonly Color Foe = new Color32(0xD0, 0x48, 0x40, 0xFF);
    static readonly Color Gold = new Color32(0xFF, 0xD2, 0x5A, 0xFF);
    static readonly Color Wood = new Color32(0xC8, 0x9A, 0x62, 0xFF);

    Image track, fill, stick, hand;
    readonly Image[] foes = new Image[Foes];
    Sprite handUp, handPress;
    float time;

    // 画面の上の方に、小さな札で出す
    public static TutorialDemo ShowCard(bool skill = false, bool shot = false)
    {
        RectTransform root = UITheme.NewRect("TutorialDemo", StoryUI.Ensure().Root);
        root.anchorMin = root.anchorMax = shot ? new Vector2(0.2f, 0.62f) : new Vector2(0.5f, 0.8f);   // 溜め撃ち：奥の敵と矢の通り道を隠さない
        int d = Mathf.RoundToInt(340f / BattleSkin.Dot);
        root.sizeDelta = new Vector2(d, d) * BattleSkin.Dot;
        Image board = HomeKit.Picture(root, BattleSkin.Board(d, d), "Board");
        HomeKit.Fill(board.rectTransform);
        TutorialDemo demo = Attach(root, 1f, skill, shot);
        foreach (Graphic g in root.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        UiFx.FadeIn(root.gameObject, 0.25f);
        return demo;
    }

    public static TutorialDemo Attach(Transform parent, float scale, bool skill = false, bool shot = false)
    {
        RectTransform rt = HomeKit.Rect(parent, "Demo");
        HomeKit.Center(rt, 10f, 10f, 0f, 14f);
        rt.localScale = Vector3.one * scale;
        TutorialDemo demo = rt.gameObject.AddComponent<TutorialDemo>();
        demo.skill = skill;
        demo.shot = shot;
        if (skill) demo.BuildSkill(rt); else demo.Build(rt);
        return demo;
    }

    public void Close()
    {
        if (this != null) Destroy(transform.parent.gameObject);
    }

    void Build(RectTransform rt)
    {
        handUp = UIArt.Get("Tutorial/hand_up");
        handPress = UIArt.Get("Tutorial/hand_press");
        track = HomeKit.RingImage(rt, new Color(1f, 1f, 1f, 0.16f), RingSize, "Track");
        fill = HomeKit.RingImage(rt, Color.white, RingSize, "Fill");
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Radial360;
        if (shot) BuildPool(rt);
        for (int i = 0; i < Foes && !shot; i++)
        {
            foes[i] = HomeKit.Dot(rt, Foe, 30f, "Foe");
            float a = FoeAngle(i) * Mathf.Deg2Rad;
            HomeKit.Center(foes[i].rectTransform, 30f, 30f, Mathf.Cos(a) * FoeAt, Mathf.Sin(a) * FoeAt);
        }
        Image c = HomeKit.Dot(rt, Crystal, 34f, "Crystal");
        HomeKit.Center(c.rectTransform, 34f, 34f);
        stick = HomeKit.Flat(rt, Wood, "Stick");
        HomeKit.Center(stick.rectTransform, 46f, 10f);
        hand = HomeKit.Picture(rt, handUp != null ? handUp : PixIcons.Get("hand"), "Hand");
        hand.rectTransform.anchorMin = hand.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        hand.rectTransform.pivot = TutorialPointer.HandTip;
        hand.rectTransform.sizeDelta = new Vector2(64f, 64f);
        if (shot) AnimateShot(0f); else Animate(0f);
    }

    // ─── スキル：ボタンを押す → すべらせて列を狙う → 離す → 突進が列を貫いて、止まる ───
    bool skill;
    static readonly Vector2 Knob = new Vector2(88f, -112f), Me = new Vector2(-22f, -52f), Near = new Vector2(-92f, -22f), RowFrom = new Vector2(24f, 34f), RowStep = new Vector2(22f, 38f);
    static readonly Color Boar = new Color32(0xFF, 0x7A, 0x3C, 0xFF);
    Image knob, lane, boar;

    void BuildSkill(RectTransform rt)
    {
        handUp = UIArt.Get("Tutorial/hand_up");
        handPress = UIArt.Get("Tutorial/hand_press");
        lane = HomeKit.Flat(rt, Color.white, "Lane");
        lane.rectTransform.anchorMin = lane.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        lane.rectTransform.pivot = new Vector2(0f, 0.5f);
        lane.rectTransform.anchoredPosition = Me;
        for (int i = 0; i < 4; i++) foes[i] = HomeKit.Dot(rt, Foe, 30f, "Foe");
        HomeKit.Center(HomeKit.Dot(rt, Crystal, 34f, "Crystal").rectTransform, 34f, 34f, Me.x, Me.y);
        boar = HomeKit.Dot(rt, Boar, 38f, "Boar");
        fill = HomeKit.RingImage(rt, Gold, 84f, "KnobRing");
        HomeKit.Center(fill.rectTransform, 84f, 84f, Knob.x, Knob.y);
        knob = HomeKit.Dot(rt, Boar, 58f, "Knob");
        HomeKit.Center(knob.rectTransform, 58f, 58f, Knob.x, Knob.y);
        hand = HomeKit.Picture(rt, handUp != null ? handUp : PixIcons.Get("hand"), "Hand");
        hand.rectTransform.anchorMin = hand.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        hand.rectTransform.pivot = TutorialPointer.HandTip;
        hand.rectTransform.sizeDelta = new Vector2(64f, 64f);
        AnimateSkill(0f);
    }

    void AnimateSkill(float t)
    {
        const float Down = 0.4f, Slide = 0.8f, Set = 1.5f, Off = 1.9f, Run = 0.4f;
        bool down = t > Down && t < Off;
        float go = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - Slide) / (Set - Slide)));
        Vector2 way = RowStep.normalized;

        // 狙い：近くの敵 → 列へ
        Vector2 aim = Vector2.Lerp(Near, RowFrom + RowStep, go) - Me;
        lane.enabled = down;
        lane.color = go >= 1f ? new Color(1f, 0.82f, 0.35f, 0.6f) : new Color(1f, 1f, 1f, 0.4f);
        lane.rectTransform.sizeDelta = new Vector2(Mathf.Lerp(90f, 190f, go), 30f);
        lane.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg);

        float run = Mathf.Clamp01((t - Off) / Run);
        boar.enabled = run > 0f && run < 1f;
        HomeKit.Center(boar.rectTransform, 38f, 38f, Me.x + way.x * 200f * run, Me.y + way.y * 200f * run);

        float born = Mathf.Clamp01(t / 0.25f) * (1f - Mathf.Clamp01((t - Loop + 0.25f) / 0.25f));
        for (int i = 0; i < 4; i++)
        {
            Vector2 at = i == 3 ? Near : RowFrom + RowStep * i;
            float hit = i == 3 ? 0f : Mathf.Clamp01((run * 200f - Vector2.Distance(Me, at)) / 40f);
            Color c = Color.Lerp(Foe, Gold, hit);
            c.a = born;
            foes[i].color = c;
            HomeKit.Center(foes[i].rectTransform, 30f, 30f, at.x + way.x * 14f * hit, at.y + way.y * 14f * hit);
        }
        fill.enabled = !down;
        knob.rectTransform.localScale = Vector3.one * (down ? 0.88f : 1f);
        hand.sprite = down && handPress != null ? handPress : handUp != null ? handUp : hand.sprite;
        hand.rectTransform.anchoredPosition = Knob + new Vector2(16f, 34f) * go + new Vector2(0f, down ? 0f : -16f);
    }

    // ─── 溜め撃ち：押す → 溜まる → 離す → 金の矢が水たまりを越えて、遠くの 1 体に届く ───
    bool shot;
    Image arrow, trail;
    static readonly Vector2 Far = new Vector2(0f, 128f), Base = new Vector2(0f, -78f);
    static readonly Color Water = new Color32(0x4E, 0x78, 0x98, 0x90);

    void BuildPool(RectTransform rt)
    {
        Image pool = HomeKit.Dot(rt, Water, 100f, "Pool");
        HomeKit.Center(pool.rectTransform, 210f, 62f, 0f, 48f);
        trail = HomeKit.Flat(rt, Gold, "Trail");
        HomeKit.Center(trail.rectTransform, 5f, 10f);
        trail.rectTransform.pivot = new Vector2(0.5f, 0f);
        arrow = HomeKit.Flat(rt, Gold, "Arrow");
        HomeKit.Center(arrow.rectTransform, 8f, 26f);
        foes[0] = HomeKit.Dot(rt, Foe, 40f, "Foe");
        HomeKit.Center(foes[0].rectTransform, 40f, 40f, Far.x, Far.y);
    }

    void AnimateShot(float t)
    {
        bool down = t > Press && t < Release;
        float charge = down ? Mathf.Clamp01((t - Press) / (Full - Press)) : 0f;
        bool gold = down && charge >= 1f;
        foreach (Image i in new[] { track, fill }) i.rectTransform.anchoredPosition = Base;
        fill.fillAmount = charge;
        fill.color = gold ? Gold : Color.white;
        fill.enabled = track.enabled = down;
        Transform crystal = track.transform.parent.Find("Crystal");
        if (crystal != null) ((RectTransform)crystal).anchoredPosition = Base;

        // 弓（横に寝かせた棒）：溜めると下がり、離すと矢だけが飛ぶ
        float fly = t >= Release ? Mathf.Clamp01((t - Release) / 0.28f) : 0f;
        Vector2 bow = Base + new Vector2(0f, 40f - 9f * charge);
        stick.rectTransform.anchoredPosition = bow;
        stick.rectTransform.localRotation = Quaternion.identity;
        stick.color = gold ? Gold : Wood;
        Vector2 at = Vector2.Lerp(bow + new Vector2(0f, 8f), Far, fly);
        arrow.enabled = down || (fly > 0f && fly < 1f);
        arrow.color = gold || fly > 0f ? Gold : Color.white;
        arrow.rectTransform.anchoredPosition = at;
        trail.enabled = fly > 0f && fly < 1f;
        trail.rectTransform.anchoredPosition = bow;
        trail.rectTransform.sizeDelta = new Vector2(5f, Mathf.Max(1f, at.y - bow.y));

        float hit = Mathf.Clamp01((t - Release - 0.28f) / 0.3f);
        Color c = Color.Lerp(Foe, Gold, hit);
        c.a = Mathf.Clamp01(t / 0.25f) * (1f - hit);
        foes[0].color = c;
        foes[0].rectTransform.localScale = Vector3.one * (1f + 0.6f * hit);

        hand.sprite = down && handPress != null ? handPress : handUp != null ? handUp : hand.sprite;
        hand.rectTransform.anchoredPosition = new Vector2(44f, down ? -104f : -120f);
    }

    static float FoeAngle(int i) => 90f + 360f / Foes * i;

    void Update()
    {
        time += Time.unscaledDeltaTime;   // ポーズの画面でも動く
        if (skill) AnimateSkill(Mathf.Repeat(time, Loop)); else if (shot) AnimateShot(Mathf.Repeat(time, Loop)); else Animate(Mathf.Repeat(time, Loop));
    }

    void Animate(float t)
    {
        bool down = t > Press && t < Release;
        float charge = down ? Mathf.Clamp01((t - Press) / (Full - Press)) : 0f;
        bool gold = down && charge >= 1f;

        // 武器：ふだんはゆっくり回る。離すと一周する
        const float Start = 90f;
        float swept = t >= Release ? 1f - Mathf.Pow(1f - Mathf.Clamp01((t - Release) / Sweep), 2f) : 0f;
        float angle = Start - 40f * Mathf.Min(t, Press) / Press - 360f * swept;
        float r = angle * Mathf.Deg2Rad;
        stick.rectTransform.anchoredPosition = new Vector2(Mathf.Cos(r), Mathf.Sin(r)) * Orbit;
        stick.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle + 360f * charge);
        stick.color = gold || (swept > 0f && swept < 1f) ? Gold : Wood;

        fill.fillAmount = charge;
        fill.color = gold ? Gold : Color.white;
        fill.enabled = down;
        track.enabled = down;

        for (int i = 0; i < Foes; i++)
        {
            float passed = Mathf.Repeat(Start - 40f - FoeAngle(i), 360f) / 360f;   // この敵の所を武器が通る時
            float gone = swept > passed ? Mathf.Clamp01((t - Release - Sweep * passed) / 0.25f) : 0f;
            float born = Mathf.Clamp01(t / 0.25f);
            Color c = Color.Lerp(Foe, Gold, gone);
            c.a = born * (1f - gone);
            foes[i].color = c;
            foes[i].rectTransform.localScale = Vector3.one * (1f + 0.6f * gone);
        }

        hand.sprite = down && handPress != null ? handPress : handUp != null ? handUp : hand.sprite;
        hand.rectTransform.anchoredPosition = new Vector2(0f, down ? -14f : -30f);
    }
}
