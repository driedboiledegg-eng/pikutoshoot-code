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
            r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0f, 0f);
            r.sizeDelta = new Vector2(500f, 44f);
            r.anchoredPosition = new Vector2(8f, 6f);
        }
    }

    void Update()
    {
        if (player == null) return;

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
