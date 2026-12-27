using System.Collections.Generic;
using UnityEngine;

// ★ 2026-12-27 火の粉（村長とルチア）：1〜3 ドットの四角。飛んで、ふわっと昇りながら暗くなって消える。止めた時間の中でも WildDots.RealUntil までは動く
public class EmberDots : MonoBehaviour
{
    class Dot { public SpriteRenderer sr; public Vector2 at, v; public float age, life; }
    readonly List<Dot> dots = new List<Dot>();
    static Sprite one;
    static readonly Color[] Fade = { new Color(1f, .92f, .72f), new Color(1f, .74f, .38f), new Color(.88f, .46f, .18f), new Color(.5f, .2f, .12f) };

    public static void Burst(Vector3 at, int count, float speed)
    {
        if (one == null) { Texture2D t = new Texture2D(1, 1) { filterMode = FilterMode.Point, hideFlags = HideFlags.DontSave }; t.SetPixel(0, 0, Color.white); t.Apply(); one = Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f), 48f); one.hideFlags = HideFlags.DontSave; }
        EmberDots e = new GameObject("EmberDots").AddComponent<EmberDots>();
        for (int i = 0; i < count; i++)
        {
            SpriteRenderer sr = new GameObject("Ember").AddComponent<SpriteRenderer>(); sr.transform.SetParent(e.transform, false); sr.sprite = one; RenderLayers.Set(sr, "Effect"); sr.sortingOrder = 21; sr.transform.localScale = Vector3.one * (1 + i % 3);
            float a = (i + Random.value) * Mathf.PI * 2f / count; e.dots.Add(new Dot { sr = sr, at = at, v = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.8f + 0.25f) * speed * Random.Range(0.35f, 1f), life = Random.Range(0.4f, 0.8f) });
        }
        e.Update();
    }
    void Update()
    {
        float dt = Time.unscaledTime < WildDots.RealUntil ? Time.unscaledDeltaTime : Time.deltaTime; bool any = false;
        foreach (Dot d in dots)
        {
            if (d.sr == null) continue; d.age += dt; if (d.age >= d.life) { Destroy(d.sr.gameObject); d.sr = null; continue; }
            any = true; d.v *= Mathf.Exp(-3.5f * dt); d.v.y += 0.9f * dt; d.at += d.v * dt; d.sr.color = Fade[Mathf.Min(3, (int)(d.age / d.life * 4f))];
            d.sr.transform.position = new Vector3(Mathf.Round(d.at.x * 48f) / 48f, Mathf.Round(d.at.y * 48f) / 48f, 0f);
        }
        if (!any) Destroy(gameObject);
    }
}
