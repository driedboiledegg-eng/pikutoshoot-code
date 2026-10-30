using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HPBarUI : MonoBehaviour
{
    [Header("HPバーの画像")]
    public Image hpBarFill;

    [Header("MPバーの画像")]
    public Image mpBarFill;

    [Header("プレイヤー")]
    public PlayerController player;

    // ★ 枠の絵を、生成AIの部品に差し替える（2026-10-22）
    void Start()
    {
        BattleHUDArt.Apply(this);

        // ★ 2026-10-26：HPバーの上に、バフ・デバフの印を左から並べる
        RectTransform frame = hpBarFill != null ? hpBarFill.transform.parent as RectTransform : null;
        if (frame != null)
        {
            HPBarUI self = this;
            StatusIconRow row = StatusIconRow.Create(frame, 44f, 6f, true,
                () => self != null && self.player != null ? self.player.gameObject : null);
            RectTransform r = row.Rect;
            // ★ 2026-10-30：バーをキャラクターの足元へ寄せたので、印は MP バーの下へ（上だとキャラクターに重なる）
            r.anchorMin = r.anchorMax = new Vector2(0f, 0f);
            r.pivot = new Vector2(0f, 1f);
            r.sizeDelta = new Vector2(500f, 44f);
            r.anchoredPosition = new Vector2(8f, -(BattleHUDArt.BarHeight + BattleHUDArt.BarGap) - 6f);
        }
        hpFrame = frame;
        mpFrame = mpBarFill != null ? mpBarFill.transform.parent as RectTransform : null;
        lastHP = player != null ? player.CurrentHP : 0f;
        LowHPWarning.Create(this);
    }

    // ━━━ キャラクターの足元に付いて動く（2026-10-30）━━━
    //   実機で「HP・MPを見逃す」と言われたため。画面に固定の位置だと、カメラが引くとキャラクターから離れていた
    [Header("足元に付ける")]
    [Tooltip("キャラクターの中心から、HPバーの上の辺までの距離（世界の単位。結晶と足元の光の下）")]
    public float feetOffset = 0.55f;
    [Tooltip("スキルボタンの上の辺（画面の下から）。バーはこれより下へは行かない")]
    public float skillBarTop = 560f;

    RectTransform hpFrame, mpFrame;
    float lastHP, shakeT;
    const float ShakeTime = 0.25f;

    void FollowPlayer()
    {
        if (hpFrame == null || player == null) return;
        RectTransform parent = hpFrame.parent as RectTransform;
        Camera cam = Camera.main;
        if (parent == null || cam == null) return;
        Vector3 feet = player.transform.position + Vector3.down * feetOffset;
        Vector2 screen = cam.WorldToScreenPoint(feet);
        Canvas c = parent.GetComponentInParent<Canvas>();
        Camera uiCam = c != null && c.renderMode != RenderMode.ScreenSpaceOverlay ? c.worldCamera : null;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, uiCam, out Vector2 local)) return;

        // 親（Canvas）の真ん中からの位置にする（バーの anchor は真ん中）
        Vector2 center = parent.rect.center;
        float top = local.y - center.y;
        // スキルボタン・状態の印と重ならない高さまで
        float lowest = -parent.rect.height * 0.5f + skillBarTop + BattleHUDArt.BarsHeight + 56f;
        top = Mathf.Max(top, lowest);

        // 攻撃を受けた時に少し揺らす
        float shake = 0f;
        if (shakeT > 0f)
        {
            shakeT -= Time.unscaledDeltaTime;
            shake = Mathf.Sin(shakeT * 90f) * 10f * Mathf.Clamp01(shakeT / ShakeTime);
        }
        hpFrame.anchoredPosition = new Vector2(shake, top);
        if (mpFrame != null) mpFrame.anchoredPosition = new Vector2(0f, top - BattleHUDArt.BarHeight - BattleHUDArt.BarGap);
    }

    void Update()
    {
        if (player == null) return;

        if (player.CurrentHP < lastHP - 0.01f)
        {
            shakeT = ShakeTime;
            LowHPWarning.Hit(lastHP - player.CurrentHP, player.MaxHP);
        }
        lastHP = player.CurrentHP;
        FollowPlayer();

        // HPバー更新
        // ★ 数字（バーの上に「152 / 200」）。2026-10-23：バーだけでは残りが分かりにくかった
        if (hpNumber == null) hpNumber = MakeNumber(hpBarFill);
        if (mpNumber == null) mpNumber = MakeNumber(mpBarFill);
        SetNumber(hpNumber, player.CurrentHP, player.MaxHP);
        SetNumber(mpNumber, player.CurrentMP, player.MaxMP);

        if (hpBarFill != null)
        {
            hpBarFill.fillAmount = player.HPRatio;

            // 枠（木と真鍮）に合う、少し落ち着いた色
            if (player.HPRatio > 0.5f)
                hpBarFill.color = new Color(0.36f, 0.78f, 0.3f);
            else if (player.HPRatio > 0.25f)
                hpBarFill.color = new Color(0.95f, 0.75f, 0.2f);
            else
                hpBarFill.color = new Color(0.85f, 0.2f, 0.15f);
        }

        // MPバー更新
        if (mpBarFill != null)
        {
            mpBarFill.fillAmount = player.MPRatio;
            mpBarFill.color = new Color(0.3f, 0.5f, 1f);
        }
    }

    TextMeshProUGUI hpNumber, mpNumber;
    int shownHp = -1, shownMaxHp = -1, shownMp = -1, shownMaxMp = -1;

    static TextMeshProUGUI MakeNumber(Image fill)
    {
        if (fill == null || fill.transform.parent == null) return null;
        GameObject go = new GameObject("Number", typeof(RectTransform));
        RectTransform r = (RectTransform)go.transform;
        r.SetParent(fill.transform.parent, false);
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(52f, 0f); r.offsetMax = new Vector2(-28f, 0f);   // 左のハート・宝石を避ける
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        if (GameFonts.Japanese != null) t.font = GameFonts.Japanese;
        t.fontSize = 30f;
        t.alignment = TextAlignmentOptions.Center;
        t.color = Color.white;
        t.outlineWidth = 0.25f;
        t.outlineColor = new Color32(20, 12, 8, 255);
        t.raycastTarget = false;
        return t;
    }

    void SetNumber(TextMeshProUGUI t, float value, float max)
    {
        if (t == null) return;
        int v = Mathf.CeilToInt(Mathf.Max(0f, value)), m = Mathf.RoundToInt(max);
        bool hp = t == hpNumber;
        if (hp ? (v == shownHp && m == shownMaxHp) : (v == shownMp && m == shownMaxMp)) return;
        if (hp) { shownHp = v; shownMaxHp = m; } else { shownMp = v; shownMaxMp = m; }
        t.text = v + " / " + m;
    }
}
