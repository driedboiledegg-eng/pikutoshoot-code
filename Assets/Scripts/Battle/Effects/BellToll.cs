using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-26 門番の鐘（docs/CHAPTER1_REWORK.md §35。「鐘が鳴ったら、来る」）
//   Ring：石突きで鐘を打った瞬間。音・揺れ・鐘から落ちる錆・肩から散る藁・地面を這う土ぼこり
//   Choke：大技を止められた瞬間。響きがつぶれ、藁が飛ぶ　　Glide：すべって来る間に落ちる藁　　Stab：槍が地面に刺さった土
//   光の輪・ぼんやりした光は使わない
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class BellToll
{
    static readonly Vector3 Bell = new Vector3(0f, 2.45f, 0f), Shoulder = new Vector3(0f, 2.05f, 0f);

    public static void Ring(CodeFigureView who, float power)
    {
        Vector3 feet = who.Feet;
        Sound.Play(Sound.BellToll, Mathf.Lerp(0.7f, 1f, power), null, 0.1f, 0.015f);
        CameraShake.Shake(Mathf.Lerp(0.06f, 0.2f, power), Mathf.Lerp(0.18f, 0.3f, power));
        WildDots.Kick(feet + Bell + Vector3.down * 0.3f, Vector2.down * 0.3f, power > 0.5f ? 14 : 10, 1.3f, 1f);
        WildDots.Burst(WildDots.Kind.Straw, feet + Shoulder, power > 0.5f ? 34 : 24, power > 0.5f ? 3.2f : 2.8f, 0.9f, 0.6f);
        WildDots.Wave(feet + Vector3.up * 0.05f, power > 0.5f ? 64 : 52, power > 0.5f ? 2.6f : 2.1f);
        if (power > 0.5f) Haptics.Medium();
    }
    // 登場：槍の石突きを地面に叩きつけた瞬間（鐘は、その揺れで鳴る）
    public static void Slam(CodeFigureView who, Vector3 butt)
    {
        Sound.Play(Sound.GateSlam, 1f, null, 0.1f, 0f);
        CameraShake.Shake(0.3f, 0.34f);
        WildDots.Kick(butt, Vector2.up * 0.9f, 26, 2.6f, 1.1f);
        WildDots.Wave(butt, 44, 2.2f);
        Ring(who, 1f);
    }
    public static void Choke(CodeFigureView who)
    {
        Vector3 feet = who.Feet;
        Sound.Play(Sound.BellChoke, 1f, null, 0.1f, 0.03f);
        CameraShake.Shake(0.1f, 0.16f);
        WildDots.Burst(WildDots.Kind.Straw, feet + Shoulder, 24, 3.2f, 0.9f, 0.4f);
        WildDots.Kick(feet + Bell, Vector2.up * 0.4f, 12, 2.2f, 1f);
    }
    public static void Glide(CodeFigureView who)
    {
        WildDots.Burst(WildDots.Kind.Straw, who.Feet + new Vector3(Random.Range(-0.4f, 0.4f), 0.25f, 0f), 1, 0.7f, 0.6f, 0.2f);
        WildDots.Kick(who.Feet + new Vector3(Random.Range(-0.35f, 0.35f), 0.02f, 0f), Vector2.up * 0.3f, 1, 0.7f, 0.5f);
    }
    public static void Stab(Vector3 tip) => WildDots.Kick(tip, Vector2.up, 14, 2f, 0.9f);
}
