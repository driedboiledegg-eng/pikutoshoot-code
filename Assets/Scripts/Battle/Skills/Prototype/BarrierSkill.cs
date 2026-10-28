using UnityEngine;
using System.Collections;

public class BarrierSkill : SkillBase
{
    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Guard;   // ★ 2026-10-28 ための演出
    [Header("=== バリアスキル設定 ===")]
    public float barrierDuration = 5f;
    public float barrierRadius   = 1.5f;
    public GameObject barrierObject;

    [Tooltip("展開・持続・消滅の演出をまとめて再生するコンポーネント。" +
             "このGameObjectに付けてここへ割り当てる")]
    public BarrierEffectManager effectManager;

    private bool isBarrierActive = false;

    protected override void OnActivate()
    {
        if (isBarrierActive)
        {
            Debug.Log("すでにバリア中！");
            return;
        }
        StartCoroutine(ActivateBarrier());
    }

    IEnumerator ActivateBarrier()
    {
        isBarrierActive = true;

        ISkillCaster owner = caster;

        if (barrierObject != null)
        {
            // ★ バリアを使い手の子にする
            if (CasterAlive)
                barrierObject.transform.SetParent(CasterTransform);

            // ★ 位置をプレイヤーの中心にリセット
            barrierObject.transform.localPosition = Vector3.zero;

            // ★ サイズをbarrierRadiusに合わせる
            float diameter = barrierRadius * 2f;
            barrierObject.transform.localScale =
                new Vector3(diameter, diameter, 1f);

            barrierObject.SetActive(true);
        }

        if (owner != null)
            owner.SetGuard(true);

        // ★ ①展開リング・光の粒 ＋ ②持続中の明滅をまとめて再生
        if (effectManager != null && barrierObject != null)
        {
            effectManager.PlayDeploy(barrierObject.transform.position, barrierRadius);
            effectManager.PlayShieldPulse(
                barrierObject.GetComponent<SpriteRenderer>(), barrierDuration);
        }

        Debug.Log($"🛡️ バリア発動！ {barrierDuration}秒間");

        yield return new WaitForSeconds(barrierDuration);

        // ★ ③終了時に弾けて消える演出
        if (effectManager != null && barrierObject != null)
            effectManager.PlayBreak(barrierObject.transform.position);

        if (barrierObject != null)
        {
            barrierObject.SetActive(false);
            // ★ 親を元に戻す
            barrierObject.transform.SetParent(transform);
        }

        if (owner != null && owner.IsAlive)
            owner.SetGuard(false);

        isBarrierActive = false;
        Debug.Log("バリア終了");
    }
}