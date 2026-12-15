using UnityEngine;

// ★ 2026-12-14 作り直し（開発者「発動を早く。今は発動してから効果を得るまでラグがある」「緑に光って視認性が少し悪い」）：
//   自分：ため 0.65 秒（共通の初期値 0.5×1.3）→ 無し。押した瞬間に回復し、演出は効いた後に出す（足元に小さな祈りの魔法陣がさっと描かれ、
//     白っぽい桃色の十字がいくつも昇り、結晶が光る）。緑の光（光の膨らみ・波紋）はやめた
//   敵：ため（予告）は今まで通り。回復の演出は同じ物を小さく
public class HealSkill : SkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Holy;   // ★ 2026-10-28 ための演出
    protected override float PlayerChargeTime => 0f;   // ★ 2026-12-14 すぐ効く
    static readonly Color HealTint = new Color(1f, 0.78f, 0.88f, 1f);   // ★ 2026-12-14 緑 → 白っぽい桃色（森の緑の中で見える）
    [Header("=== 回復演出 ===")]
    [Tooltip("光の膨らみのスプライト（Common/Glow流用可）")]
    public Sprite glowSprite;

    [Tooltip("回復の波紋（リング）のスプライト（Common/ShockwaveRing流用可）")]
    public Sprite ringSprite;

    [Tooltip("上昇する光の粒のスプライト（Common/Glow流用可）")]
    public Sprite sparkleSprite;

    [Tooltip("回復演出の色（回復らしい緑系）")]
    public Color healColor = new Color(0.4f, 1f, 0.5f, 0.85f);

    [Tooltip("光の膨らみの直径")]
    public float glowSize = 1.8f;

    [Tooltip("波紋（リング）の直径")]
    public float ringSize = 2.4f;

    // OnActivate はSkillBaseのTryActivate()から呼ばれる
    protected override void OnActivate()
    {
        // レベルデータを取得
        float healAmount = 0f;

        if (skillData != null)
        {
            SkillLevelData lvData =
                skillData.GetLevelData(currentLevel);
            // 基礎回復量 + 最大HPの参照率分を計算
            healAmount = CalculateHeal(lvData);
        }
        else
        {
            // skillDataが未設定の場合はSkillBaseのeffectValueを使う
            healAmount = 30f;
        }

        // ★ 使い手を回復する。敵が使う時は「誰に使うか」で周りの仲間も回復する
        //   回復量は使い手の最大HPで決める（以前の敵のスキルと同じ）
        float allyRadius = 2f * (LevelData != null ? LevelData.rangeMultiplier : 1f);
        float look = IsEnemyCast ? 0.7f : 1f; // 敵は少し小さく
        foreach (ISkillCaster target in SupportedAllies(allyRadius))
        {
            target.Heal(healAmount);

            // ★ 2026-12-14 回復の演出：魔法陣がさっと描かれ、十字が昇る
            StartCoroutine(HealFx(target.Position, look));
        }

        if (!IsEnemyCast && PlayerSlimeVisual.Current != null) { PlayerSlimeVisual.Current.FlashCrystal(0.7f); PlayerSlimeVisual.Current.Swell(0.5f); }
        Sound.Play("skill_release", 0.7f);
    }

    System.Collections.IEnumerator HealFx(Vector3 pos, float scale)
    {
        MagicCircleFx.Spawn(pos, 1.7f * scale, SkillFx.A(HealTint, 0.9f), MagicCircleTextures.Style.Holy, 1.1f, null, buildTime: 0.35f);
        SkillFx.Burst(pos + Vector3.up * 0.3f, 0.3f, 1.2f * scale, SkillFx.A(Color.white, 0.9f), 0.2f, SkillFx.Glow, "Effect", 12);
        SkillParticles.Burst(pos + Vector3.up * 0.3f, HealTint, 14, 1.8f * scale, 0.6f, 0.1f, -0.5f);
        // 十字が 6 つ、少しずつずれて昇る
        for (int i = 0; i < 6; i++)
        {
            Vector3 p = pos + new Vector3(Random.Range(-0.55f, 0.55f) * scale, Random.Range(-0.1f, 0.4f), 0f);
            StartCoroutine(Cross(p, (i % 2 == 0 ? 0.32f : 0.24f) * scale));
            yield return new WaitForSeconds(0.06f);
        }
    }

    System.Collections.IEnumerator Cross(Vector3 p, float size)
    {
        SpriteRenderer h = SkillFx.Make("HealCrossH", SkillFx.Square, p, 1f, HealTint, "Effect", 13);
        SpriteRenderer v = SkillFx.Make("HealCrossV", SkillFx.Square, p, 1f, HealTint, "Effect", 13);
        float nh = h.sprite.bounds.size.x;
        const float T = 0.7f;
        for (float t = 0f; t < T; t += Time.deltaTime)
        {
            float k = t / T;
            float s = size * (k < 0.15f ? Mathf.Lerp(0.3f, 1.15f, k / 0.15f) : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((k - 0.15f) / 0.1f)));
            Vector3 q = p + Vector3.up * (0.8f * k);
            Color c = Color.Lerp(Color.white, HealTint, Mathf.Clamp01(k * 3f)); c.a = 1f - k * k;
            h.transform.position = q; v.transform.position = q;
            h.transform.localScale = new Vector3(s / nh, s * 0.3f / nh, 1f);
            v.transform.localScale = new Vector3(s * 0.3f / nh, s / nh, 1f);
            h.color = c; v.color = c;
            yield return null;
        }
        Destroy(h.gameObject); Destroy(v.gameObject);
    }
}
