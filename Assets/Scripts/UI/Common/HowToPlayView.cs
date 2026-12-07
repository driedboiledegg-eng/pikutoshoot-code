using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ★ 2026-12-07 遊び方（ポーズの画面から開く。docs/TUTORIAL_DESIGN_STUDY.md §4-3）
//   札 4 枚：長押し・溜め撃ち・スキル・奪取。それぞれ小さな動き（指・結晶・敵）がくり返し動く。文は名前だけ。
//   全部コードで描く（指だけは今ある UI/Tutorial/hand_up・hand_press）。ポーズ中に動かすので、時間は unscaled
public class HowToPlayView : MonoBehaviour
{
    const float Loop = 2.8f;

    static readonly Color Crystal = new Color32(0x6F, 0xD8, 0xFF, 0xFF);
    static readonly Color Enemy = new Color32(0xD0, 0x48, 0x40, 0xFF);
    static readonly Color Ring = new Color32(0x7C, 0xE0, 0x8C, 0xFF);
    static readonly Color Shot = new Color32(0xFF, 0xE0, 0x80, 0xFF);

    enum Kind { Hold, Charge, Skill, Steal }

    class Card
    {
        public Kind kind;
        public RectTransform stage, crystal, ring, enemy, finger, extra, card;
        public Image fingerImage, enemyImage, glowImage, extraImage, cardImage;
    }

    readonly List<Card> cards = new List<Card>();
    Sprite handUp, handPress;

    public static HowToPlayView Open(Transform parent)
    {
        RectTransform root = HomeKit.Rect(parent, "HowToPlay");
        HomeKit.Fill(root);
        root.SetAsLastSibling();
        Image dim = HomeKit.Flat(root, new Color(0.02f, 0.03f, 0.07f, 0.85f), "Dim", true);
        HomeKit.Fill(dim.rectTransform);
        HowToPlayView v = root.gameObject.AddComponent<HowToPlayView>();
        v.Build(root);
        UiFx.FadeIn(root.gameObject, 0.15f);
        return v;
    }

    void Build(RectTransform root)
    {
        handUp = UIArt.Get("Tutorial/hand_up");
        handPress = UIArt.Get("Tutorial/hand_press");
        Image panel = HomeKit.Plate(root, Pix.Shape.Frame, UITheme.Panel, "Panel", true);
        HomeKit.Center(panel.rectTransform, 960f, 1240f);
        TextMeshProUGUI title = HomeKit.Text(panel.transform, "遊び方", 50f, UITheme.Text, TextAlignmentOptions.Center, "Title", true);
        HomeKit.Top(title.rectTransform, 28f, 70f, 24f, 24f);

        string[] names = { "長押し", "溜め撃ち", "スキル", "奪取" };
        for (int i = 0; i < 4; i++)
        {
            float x = (i % 2 == 0) ? 32f : 32f + 448f;
            float y = 118f + (i / 2) * 500f;
            Image frame = HomeKit.Plate(panel.transform, Pix.Shape.Well, UITheme.Window, "Card_" + names[i]);
            HomeKit.TL(frame.rectTransform, x, y, 432f, 484f);
            TextMeshProUGUI label = HomeKit.Text(frame.transform, names[i], 40f, UITheme.Text, TextAlignmentOptions.Center, "Name", true);
            HomeKit.Bottom(label.rectTransform, 14f, 60f, 8f, 8f);
            RectTransform stage = HomeKit.Rect(frame.transform, "Stage");
            HomeKit.Fill(stage, 8f, 8f, 8f, 80f);
            stage.gameObject.AddComponent<RectMask2D>();
            cards.Add(MakeCard((Kind)i, stage));
        }

        Button back = HomeKit.Button(panel.transform, "戻る", HomeKit.Btn.Normal, Close, 40f, "BackButton");
        HomeKit.Bottom((RectTransform)back.transform, 24f, 96f, 300f, 300f);
    }

    Card MakeCard(Kind kind, RectTransform stage)
    {
        Card c = new Card { kind = kind, stage = stage };
        c.ring = HomeKit.RingImage(stage, Ring, 170f, "Ring").rectTransform;
        c.glowImage = HomeKit.Picture(stage, GeneratedSprites.RadialGlow, "Glow");
        c.glowImage.color = new Color(1f, 1f, 1f, 0f);
        HomeKit.Center(c.glowImage.rectTransform, 120f, 120f, 0f, -40f);
        Image cr = HomeKit.Dot(stage, Crystal, 52f, "Crystal");
        c.crystal = cr.rectTransform;
        HomeKit.Center(c.crystal, 52f, 52f, 0f, -40f);
        HomeKit.Center(c.ring, 170f, 170f, 0f, -40f);

        c.enemyImage = HomeKit.Dot(stage, Enemy, 56f, "Enemy");
        c.enemy = c.enemyImage.rectTransform;
        HomeKit.Center(c.enemy, 56f, 56f);

        if (kind == Kind.Skill)
        {
            c.cardImage = HomeKit.Plate(stage, Pix.Shape.Raised, UITheme.PanelRaised, "SkillCard");
            c.card = c.cardImage.rectTransform;
            HomeKit.Center(c.card, 70f, 84f, -140f, -130f);
            Image ic = HomeKit.Picture(c.card, PixIcons.Get("bolt"), "Icon");
            ic.color = Shot;
            HomeKit.Center(ic.rectTransform, 44f, 44f);
        }
        if (kind == Kind.Charge || kind == Kind.Skill)
        {
            c.extraImage = HomeKit.Flat(stage, Shot, "Shot");
            c.extra = c.extraImage.rectTransform;
            HomeKit.Center(c.extra, 18f, 18f);
        }
        if (kind == Kind.Steal)
        {
            c.extraImage = HomeKit.Picture(stage, PixIcons.Get("sword"), "Loot");
            c.extraImage.color = new Color32(0xE8, 0xD6, 0xA8, 0xFF);
            c.extra = c.extraImage.rectTransform;
            HomeKit.Center(c.extra, 56f, 56f);
        }

        c.fingerImage = HomeKit.Picture(stage, handUp != null ? handUp : PixIcons.Get("hand"), "Finger");
        c.finger = c.fingerImage.rectTransform;
        c.finger.anchorMin = c.finger.anchorMax = new Vector2(0.5f, 0.5f);
        c.finger.pivot = new Vector2(0.35f, 1f);   // 指先が上
        c.finger.sizeDelta = new Vector2(130f, 130f);
        return c;
    }

    void Close()
    {
        Destroy(gameObject);
    }

    void Update()
    {
        float t = Mathf.Repeat(Time.unscaledTime, Loop);
        foreach (Card c in cards) Animate(c, t);
    }

    static Vector2 CrystalPos => new Vector2(0f, -40f);

    void SetFinger(Card c, Vector2 pos, bool pressed, bool visible = true)
    {
        c.finger.anchoredPosition = pos + (pressed ? new Vector2(0f, 6f) : Vector2.zero);
        c.fingerImage.enabled = visible;
        if (handPress != null) c.fingerImage.sprite = pressed ? handPress : handUp;
        float s = pressed ? 0.92f : 1f;
        c.finger.localScale = new Vector3(s, s, 1f);
    }

    static void SetRing(Card c, float d) => c.ring.sizeDelta = new Vector2(d, d);
    static void SetEnemy(Card c, Vector2 p, float alpha, float scale = 1f)
    {
        c.enemy.anchoredPosition = p;
        Color col = Enemy; col.a = alpha; c.enemyImage.color = col;
        c.enemy.localScale = new Vector3(scale, scale, 1f);
    }

    void Animate(Card c, float t)
    {
        Vector2 hold = new Vector2(40f, -105f);   // 指を置く所（画面の下の方）
        switch (c.kind)
        {
            case Kind.Hold:
            {
                // 押している間、輪が広がる → 離すと敵が吹き飛ぶ
                bool pressing = t > 0.3f && t < 1.6f;
                SetFinger(c, hold, pressing);
                float grow = Mathf.Clamp01((t - 0.3f) / 1.2f);
                SetRing(c, pressing ? Mathf.Lerp(170f, 320f, grow) : Mathf.Lerp(320f, 170f, Mathf.Clamp01((t - 1.6f) / 0.15f)));
                Vector2 near = new Vector2(120f, 60f);
                if (t < 1.6f) SetEnemy(c, Vector2.Lerp(new Vector2(160f, 140f), near, Mathf.Clamp01(t / 1.6f)), 1f);
                else
                {
                    float k = Mathf.Clamp01((t - 1.6f) / 0.5f);
                    SetEnemy(c, Vector2.Lerp(near, new Vector2(230f, 190f), 1f - (1f - k) * (1f - k)), 1f - k, 1f + 0.3f * k);
                }
                break;
            }
            case Kind.Charge:
            {
                // 押して溜める（光が大きくなる）→ 光ったら離す → 遠くの敵へ大きな弾
                bool pressing = t > 0.3f && t < 1.5f;
                SetFinger(c, hold, pressing);
                SetRing(c, 170f);
                float charge = Mathf.Clamp01((t - 0.3f) / 1.0f);
                float flash = t > 1.3f && t < 1.5f ? 1f : 0f;
                c.glowImage.color = new Color(1f, 0.95f, 0.7f, pressing ? 0.25f + 0.55f * charge + 0.2f * flash : 0f);
                float gs = pressing ? 80f + 80f * charge : 80f;
                c.glowImage.rectTransform.sizeDelta = new Vector2(gs, gs);
                Vector2 far = new Vector2(0f, 150f);
                float fly = Mathf.Clamp01((t - 1.5f) / 0.25f);
                bool flying = t >= 1.5f && t < 1.75f;
                c.extraImage.enabled = flying;
                c.extra.anchoredPosition = Vector2.Lerp(CrystalPos, far, fly);
                c.extra.sizeDelta = new Vector2(26f, 26f);
                float hit = Mathf.Clamp01((t - 1.75f) / 0.4f);
                SetEnemy(c, far, t < 1.75f ? 1f : 1f - hit, t < 1.75f ? 1f : 1f + 0.4f * hit);
                break;
            }
            case Kind.Skill:
            {
                // 札を押す → 敵を押す → そこへ技が飛ぶ
                Vector2 card = new Vector2(-140f, -130f), target = new Vector2(110f, 100f);
                SetRing(c, 170f);
                Vector2 fp;
                bool pressed = false;
                if (t < 0.6f) { fp = card + new Vector2(0f, -30f); pressed = t > 0.25f && t < 0.5f; }
                else if (t < 1.1f) fp = Vector2.Lerp(card + new Vector2(0f, -30f), target + new Vector2(0f, -30f), (t - 0.6f) / 0.5f);
                else { fp = target + new Vector2(0f, -30f); pressed = t > 1.15f && t < 1.35f; }
                SetFinger(c, fp, pressed, t < 1.7f);
                c.cardImage.color = t > 0.25f && t < 1.35f ? UITheme.Gold : UITheme.PanelRaised;
                float fly = Mathf.Clamp01((t - 1.35f) / 0.25f);
                bool flying = t >= 1.35f && t < 1.6f;
                c.extraImage.enabled = flying;
                c.extra.anchoredPosition = Vector2.Lerp(CrystalPos, target, fly);
                c.extra.sizeDelta = new Vector2(Mathf.Lerp(18f, 34f, fly), 18f);
                float hit = Mathf.Clamp01((t - 1.6f) / 0.4f);
                SetEnemy(c, target, t < 1.6f ? 1f : 1f - hit, t < 1.6f ? 1f : 1f + 0.4f * hit);
                break;
            }
            case Kind.Steal:
            {
                // 敵を倒す → 持っていた物が飛んでくる → 輪に加わって回る
                SetFinger(c, hold, false, false);
                SetRing(c, 170f);
                Vector2 ep = new Vector2(0f, 130f);
                float die = Mathf.Clamp01((t - 0.3f) / 0.3f);
                SetEnemy(c, ep, 1f - die, 1f + 0.3f * die);
                if (t < 0.5f) c.extra.anchoredPosition = ep + new Vector2(28f, 0f);
                else if (t < 1.2f)
                {
                    float k = (t - 0.5f) / 0.7f;
                    Vector2 orbit0 = CrystalPos + new Vector2(85f, 0f);
                    Vector2 mid = (ep + orbit0) * 0.5f + new Vector2(90f, 30f);
                    c.extra.anchoredPosition = Vector2.Lerp(Vector2.Lerp(ep, mid, k), Vector2.Lerp(mid, orbit0, k), k);
                }
                else
                {
                    float a = (t - 1.2f) * 3f;
                    c.extra.anchoredPosition = CrystalPos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 85f;
                }
                c.glowImage.color = new Color(0.62f, 0.3f, 1f, t > 1.15f && t < 1.5f ? 0.6f * (1f - (t - 1.15f) / 0.35f) : 0f);
                c.glowImage.rectTransform.sizeDelta = new Vector2(200f, 200f);
                break;
            }
        }
    }
}
