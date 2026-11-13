using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ★ 強化画面の詳細（武器・スキル・アクセサリ）を、ほかの画面の上に借りて出す（2026-10-23）
//   詳細の画面は強化タブの中にあるので、開いている間だけ中身の画面（MainContent）のいちばん上へ移し、
//   閉じたら元の場所に戻す。元の画面（装備の変更など）が隠れたら、一緒に閉じる
public class ItemDetailOverlay : MonoBehaviour
{
    Transform homeParent;
    int homeIndex;
    GameObject origin;
    bool lifted;
    GameObject equipBar;   // ★ 2026-11-13 ビルド画面から開いた時だけ出す「装備する／外す」
    object currentItem;
    static ItemDetailOverlay last;

    // ★ 2026-11-13 案内（チュートリアル）が指す：その物の紙が開いていて「装備する／外す」が出ていれば、そのボタン（item が null なら、どの物でも）
    public static RectTransform EquipButtonFor(object item)
    {
        if (last == null || last.equipBar == null || !last.gameObject.activeInHierarchy) return null;
        if (item != null && !ReferenceEquals(last.currentItem, item)) return null;
        return (RectTransform)last.equipBar.transform;
    }

    public static void Open(object item, Transform from) => Open(item, from, null, null);

    //   onEquip：渡すと紙の下に「装備する／外す」のボタンを出し、押したら呼んでから紙を閉じる（ビルド画面から）
    public static void Open(object item, Transform from, System.Action onEquip, string equipLabel)
    {
        UpgradePanelUI up = FindObjectOfType<UpgradePanelUI>(true);
        if (up == null) { Debug.Log("強化画面が見つからないので、詳細を出せません"); return; }

        MonoBehaviour panel =
            item is InventoryItem ? (MonoBehaviour)up.detailPanelUI :
            item is SkillInventoryItem ? up.skillDetailPanelUI :
            item is AccessoryInventoryItem ? (MonoBehaviour)up.accessoryDetailPanelUI : null;
        if (panel == null) return;

        // 移す先：強化タブと同じ大きさの、中身の画面
        Transform tab = TabOf(panel.transform);
        Transform stage = tab != null ? tab.parent : null;
        if (stage == null) return;

        ItemDetailOverlay o = panel.GetComponent<ItemDetailOverlay>();
        if (o == null) o = panel.gameObject.AddComponent<ItemDetailOverlay>();
        Returner.Ensure();   // ★ 2026-11-13 戻す係は開く時に作る（閉じる時に作るとシーンを閉じる最中に物を作る警告が出た）
        if (!o.lifted)
        {
            o.homeParent = panel.transform.parent;
            o.homeIndex = panel.transform.GetSiblingIndex();
            panel.transform.SetParent(stage, false);
            o.lifted = true;
        }
        Transform originTab = TabOf(from);
        o.origin = originTab != null ? originTab.gameObject : null;
        panel.transform.SetAsLastSibling();

        if (item is InventoryItem w) up.detailPanelUI.OpenDetail(w, up);
        else if (item is SkillInventoryItem s) up.skillDetailPanelUI.OpenDetail(s, up);
        else if (item is AccessoryInventoryItem a) up.accessoryDetailPanelUI.OpenDetail(a, up);
        o.ShowEquipBar(panel, onEquip, equipLabel);
        o.currentItem = item; last = o;
    }

    // ★ 2026-11-13 紙の下の帯（強化・合成）のすぐ上に、大きな「装備する」「外す」。紙の子にして、紙と一緒に消える
    void ShowEquipBar(MonoBehaviour panel, System.Action onEquip, string label)
    {
        if (equipBar != null) Destroy(equipBar);
        equipBar = null;
        if (onEquip == null) return;
        RectTransform rt = HomeKit.Rect(panel.transform, "EquipBar");
        rt.anchorMin = new Vector2(0.5f, 0f); rt.anchorMax = new Vector2(0.5f, 0f); rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 162f);
        rt.sizeDelta = new Vector2(460f, 96f);
        bool off = label == "外す";
        Button b = HomeKit.Button(rt, label, off ? HomeKit.Btn.Dark : HomeKit.Btn.Gold, () =>
        {
            onEquip();
            panel.gameObject.SetActive(false);
        }, 36f, "EquipButton");
        HomeKit.Fill((RectTransform)b.transform);
        HomeKit.Outline(b.transform, off ? HomeKit.Gold : HomeKit.Ink, "Edge", true);
        equipBar = rt.gameObject;
        rt.SetAsLastSibling();
    }

    // 中身の画面（MainContent）の、すぐ下の子（各タブ）
    static Transform TabOf(Transform t)
    {
        while (t != null && t.parent != null && t.parent.name != "MainContent") t = t.parent;
        return t != null && t.parent != null ? t : null;
    }

    void Update()
    {
        // 元の画面が隠れた（タブを切り替えた）ら閉じる
        if (lifted && origin != null && !origin.activeInHierarchy) gameObject.SetActive(false);
    }

    void OnDisable()
    {
        currentItem = null;
        if (equipBar != null) { Destroy(equipBar); equipBar = null; }   // 強化タブから開いた時に残らないように
        if (!lifted || homeParent == null) return;
        // 消える最中は親を変えられないので、次のフレームで戻す
        Returner.Run(this);
    }

    void ReturnHome()
    {
        if (!lifted || gameObject.activeSelf) return;
        transform.SetParent(homeParent, false);
        transform.SetSiblingIndex(Mathf.Min(homeIndex, homeParent.childCount - 1));
        lifted = false;
        origin = null;
    }

    // 戻す係（いつも動いている物に付ける）
    class Returner : MonoBehaviour
    {
        ItemDetailOverlay target;
        static Returner instance;
        public static void Ensure()
        {
            if (instance != null) return;
            GameObject g = new GameObject("ItemDetailOverlayReturner");
            instance = g.AddComponent<Returner>();
            instance.enabled = false;
        }
        public static void Run(ItemDetailOverlay o)
        {
            if (instance == null) return;   // シーンが閉じる最中（係も消えている）：戻す必要が無い
            instance.target = o;
            instance.enabled = true;
        }
        void LateUpdate()
        {
            if (target != null) target.ReturnHome();
            target = null;
            enabled = false;
        }
    }
}
