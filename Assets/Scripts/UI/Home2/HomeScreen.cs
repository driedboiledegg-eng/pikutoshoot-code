using UnityEngine;

// ★ 新しいホームUIの画面の親（2026-11-04）。タブの画面・押して開く画面（装備の変更・ステージ選択）が継ぐ
public class HomeScreen : MonoBehaviour
{
    public RectTransform Root => (RectTransform)transform;
    protected bool built;

    public void Show()
    {
        gameObject.SetActive(true);
        if (!built) { built = true; Build(); }
        OnShow();
    }

    public void Hide()
    {
        if (!gameObject.activeSelf) return;
        OnHide();
        gameObject.SetActive(false);
    }

    protected virtual void Build() { }
    protected virtual void OnShow() { }
    protected virtual void OnHide() { }

    protected static Transform ModalLayer => HomeShell.Instance != null ? HomeShell.Instance.ModalLayer : null;
}
