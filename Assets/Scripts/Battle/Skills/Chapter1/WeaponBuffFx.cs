using UnityEngine;
using System.Collections.Generic;

// ★ 2026-11-14 強化がかかった武器の見せ方（docs/CHAPTER1_SKILL_REDESIGN.md §1-10）
//   その色の縁取り（WeaponOutline の色を替える）と、動く向きの後ろに残る火の尾（絵の写しを短く残す）。
//   SkillStatusVisual（プレイヤー）が、強化の間だけ付けて、終わったら外す
public class WeaponBuffFx : MonoBehaviour
{
    WeaponBase weapon;
    WeaponOutline outline;
    SpriteRenderer body;
    Color color, outlineDefault;
    bool hadOutline;
    float tick, fade = 1f;
    bool ending;
    Vector3 lastPos;
    const float Gap = 0.045f;

    public static WeaponBuffFx Attach(WeaponBase w, Color color)
    {
        if (w == null) return null;
        WeaponBuffFx fx = w.GetComponent<WeaponBuffFx>();
        if (fx == null) fx = w.gameObject.AddComponent<WeaponBuffFx>();
        fx.SetColor(color);
        fx.ending = false; fx.fade = 1f;
        return fx;
    }

    public void SetColor(Color c) { color = c; }
    public void End() { ending = true; }

    void Awake()
    {
        weapon = GetComponent<WeaponBase>();
        body = GetComponent<SpriteRenderer>();
        outline = GetComponent<WeaponOutline>();
        if (outline != null) { outlineDefault = outline.outlineColor; hadOutline = true; }
        lastPos = transform.position;
    }

    void LateUpdate()
    {
        if (ending)
        {
            fade -= Time.deltaTime * 2.5f;
            if (fade <= 0f) { Restore(); Destroy(this); return; }
        }
        // 縁取り：その色（終わる時は元へ戻っていく）
        if (outline != null) outline.outlineColor = Color.Lerp(outlineDefault, SkillFx.A(color, 0.95f), fade * (0.75f + 0.25f * Mathf.Sin(Time.time * 8f)));
        // 火の尾：動いた分だけ、後ろに写しを残す（薄い色、短い命）
        Vector3 p = transform.position;
        float moved = (p - lastPos).magnitude;
        lastPos = p;
        if (body == null || body.sprite == null || !body.enabled || moved < 0.01f) return;
        tick -= Time.deltaTime;
        if (tick > 0f) return;
        tick = Gap;
        SpriteRenderer a = SkillFx.Afterimage(body, 0.35f * fade, 0.18f, Color.Lerp(color, Color.white, 0.25f), -1);
        if (a != null) a.transform.localScale = body.transform.lossyScale * 0.9f;
        if (Random.value < 0.5f)
            SkillParticles.Burst(p, SkillFx.A(color, 0.9f), 1, 0.6f, 0.3f, 0.07f, -0.3f);
    }

    void Restore() { if (outline != null && hadOutline) outline.outlineColor = outlineDefault; }
    void OnDestroy() { Restore(); }
}
