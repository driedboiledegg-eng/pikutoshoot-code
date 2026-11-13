using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using System.Text;

// ★ 2026-11-13 一覧の札の大きさを調べる（再生中に実行。強化タブを開いてから）
public static class UiProbeMenu
{
    [MenuItem("Tools/デバッグ/一覧の札の大きさをログ")]
    static void Probe()
    {
        foreach (LazyGrid g in Object.FindObjectsOfType<LazyGrid>(true))
        {
            RectTransform content = (RectTransform)g.transform;
            StringBuilder sb = new StringBuilder();
            GridLayoutGroup grid = content.GetComponent<GridLayoutGroup>();
            sb.AppendLine($"[LazyGrid] {Path(content)} active={content.gameObject.activeInHierarchy} rect={content.rect.size} scale={content.lossyScale} grid={(grid != null ? grid.cellSize.ToString() + " cols " + grid.constraintCount : "none")} children={content.childCount}");
            ScrollRect sr = content.GetComponentInParent<ScrollRect>(true);
            if (sr != null) sb.AppendLine($"  viewport={(sr.viewport != null ? sr.viewport.rect.size.ToString() : "-")} scrollRect={((RectTransform)sr.transform).rect.size}");
            int n = 0;
            foreach (Transform t in content)
            {
                if (n++ > 14) { sb.AppendLine("  ..."); break; }
                RectTransform r = (RectTransform)t;
                sb.AppendLine($"  {t.name} active={t.gameObject.activeSelf} anchors={r.anchorMin}-{r.anchorMax} pivot={r.pivot} pos={r.anchoredPosition} size={r.rect.size} sizeDelta={r.sizeDelta} scale={r.localScale}");
                Transform art = t.Find("CardArt");
                if (art != null)
                {
                    RectTransform a = (RectTransform)art;
                    AspectRatioFitter f = art.GetComponent<AspectRatioFitter>();
                    sb.AppendLine($"     CardArt anchors={a.anchorMin}-{a.anchorMax} size={a.rect.size} sizeDelta={a.sizeDelta} fitter={(f != null ? f.aspectMode + " " + f.aspectRatio : "none")} enabled={(f != null && f.enabled)}");
                    foreach (Transform c in art) { RectTransform cr = (RectTransform)c; Image im = c.GetComponent<Image>(); if (im != null && im.sprite != null && (im.sprite.name.StartsWith("quick_") || im.sprite.name.StartsWith("card_"))) sb.AppendLine($"     frame {im.sprite.name} anchors={cr.anchorMin}-{cr.anchorMax} size={cr.rect.size}"); }
                }
            }
            Debug.Log(sb.ToString());
        }
    }

    static string Path(Transform t) { string s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
}
