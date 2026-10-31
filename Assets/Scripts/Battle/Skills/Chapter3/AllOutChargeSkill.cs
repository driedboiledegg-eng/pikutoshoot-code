using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 3章：総掛かりの号令（ドワーフの王。2026-10-30）
//   プレイヤー：装備している武器が全部（守りの武器も）、射程・攻撃の間隔に関係なく、いっせいに攻撃する
//     近接：いちばん近い敵へ武器が飛んでいって斬り、元の所へ戻る　遠距離：いちばん近い敵へ撃つ
//   王（敵）：斧を掲げる溜めの後、王と周りのドワーフの武器が、いっせいにプレイヤーを攻撃する
//     近接：武器の所からプレイヤーへ光の筋が走って斬る　遠距離：撃つ
//   Lv3：ダメージ ×1.3　Lv5：もう1回続ける
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class AllOutChargeSkill : SkillBase
{
    // ★ 2026-10-31 選んでいる間に白く点滅させる相手（SkillTargetHighlight）
    public override void CollectHighlights(System.Collections.Generic.List<Component> into)
    {
        AddPlayerWeapons(into);   // 全部の武器がいっせいに攻撃する
    }

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Rally;
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 1.3f;
    protected override Color SkillColor => color;

    [Tooltip("王が使う時、号令が届く仲間の距離")]
    public float allyRadius = 7f;
    [Tooltip("1つずつ攻撃する間（秒）")]
    public float stagger = 0.06f;
    public Color color = new Color(1f, 0.78f, 0.35f, 0.9f);

    float Mul(int level) => level >= 3 ? 1.3f : 1f;
    int Times(int level) => level >= 5 ? 2 : 1;

    protected override bool AIWantsToCast() => NearestOpponent(9f) != null;

    protected override void OnActivate()
    {
        Vector3 p = CasterPosition;
        CameraShake.Shake(0.15f, 0.3f);
        MagicCircleFx.Spawn(p, 3f, SkillFx.A(color, 0.7f), MagicCircleTextures.Style.Star, 0.9f, unfold: 0.2f);
        SkillFx.Burst(p, 0.5f, 5f, SkillFx.A(color, 0.6f), 0.5f);
        SkillParticles.Burst(p + Vector3.up * 0.4f, color, 30, 4f, 0.6f, 0.14f);
        StartCoroutine(IsEnemyCast ? EnemyCharge() : PlayerCharge());
    }

    // ━━━ プレイヤー ━━━
    IEnumerator PlayerCharge()
    {
        float mul = Mul(currentLevel);
        for (int round = 0; round < Times(currentLevel); round++)
        {
            if (round > 0) yield return new WaitForSeconds(0.6f);
            WeaponSlotManager slots = WeaponSlotManager.Instance;
            if (slots == null) yield break;
            List<WeaponBase> weapons = new List<WeaponBase>(slots.ActiveWeapons);
            foreach (WeaponBase w in weapons)
            {
                if (w == null) continue;
                EnemyController target = NearestEnemy(w.transform.position);
                if (target == null) break;
                if (w.IsMeleeWeapon) StartCoroutine(FlyStrike(w, target, mul));
                else
                {
                    SkillFx.Burst(w.transform.position, 0.2f, 1f, SkillFx.A(color, 0.7f), 0.25f);
                    w.AllOutFire(target.gameObject, mul);
                }
                yield return new WaitForSeconds(stagger);
            }
        }
    }

    static EnemyController NearestEnemy(Vector3 from)
    {
        EnemyController best = null;
        float bestD = float.MaxValue;
        foreach (EnemyController e in EnemyController.Active)
        {
            if (e == null || e.IsDeadNow || e.IsCharmed) continue;
            float d = Vector2.Distance(from, e.transform.position);
            if (d < bestD) { bestD = d; best = e; }
        }
        return best;
    }

    // 近接の武器：武器の写しが敵へ飛んでいって斬り、戻ってくる（本物の武器は軌道に残る）
    IEnumerator FlyStrike(WeaponBase w, EnemyController target, float mul)
    {
        SpriteRenderer src = w.GetComponent<SpriteRenderer>();
        SpriteRenderer ghost = null;
        if (src != null && src.sprite != null)
        {
            ghost = new GameObject("AllOutGhost").AddComponent<SpriteRenderer>();
            ghost.sprite = src.sprite;
            RenderLayers.Set(ghost, "Effect");
            ghost.sortingOrder = 40;
            ghost.transform.position = w.transform.position;
            ghost.transform.rotation = w.transform.rotation;
            ghost.transform.localScale = w.transform.lossyScale;
            ghost.color = new Color(1f, 0.92f, 0.7f, 0.9f);
        }
        Vector3 from = w.transform.position;
        float t = 0f;
        const float go = 0.14f;
        while (t < go && target != null)
        {
            t += Time.deltaTime;
            Vector3 to = target.transform.position;
            if (ghost != null)
            {
                ghost.transform.position = Vector3.Lerp(from, to, Mathf.Clamp01(t / go));
                if (Random.value < 0.7f) SkillParticles.Burst(ghost.transform.position, SkillFx.A(color, 0.6f), 1, 0.5f, 0.2f, 0.08f);
            }
            yield return null;
        }
        if (target != null && !target.IsDeadNow && w != null)
        {
            float damage = w.AllOutDamage(out bool crit) * mul;
            Vector2 dir = target.transform.position - from;
            target.TakeDamage(damage, w.defenseBreakRate, crit, w.element);
            target.OnMeleeHit(dir, crit, 1.5f);
            MeleeImpactEffect.PlaySlash(target.transform.position + new Vector3(0f, 0.15f, 0f), dir, w.element, crit);
            w.AllOutRest();
        }
        if (ghost != null)
        {
            Vector3 hit = ghost.transform.position;
            t = 0f;
            while (t < 0.2f && ghost != null)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / 0.2f);
                if (w != null) ghost.transform.position = Vector3.Lerp(hit, w.transform.position, k);
                ghost.color = new Color(1f, 0.92f, 0.7f, 0.9f * (1f - k));
                yield return null;
            }
            if (ghost != null) Destroy(ghost.gameObject);
        }
    }

    // ━━━ 王（敵）━━━
    IEnumerator EnemyCharge()
    {
        for (int round = 0; round < Times(currentLevel); round++)
        {
            if (round > 0) yield return new WaitForSeconds(0.7f);
            if (!CasterAlive) yield break;   // 号令をかけた敵が倒れたら、そこで止める
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null) yield break;
            Vector3 center = CasterPosition;
            List<EnemyController> troop = new List<EnemyController>();
            foreach (EnemyController e in EnemyController.Active)
            {
                if (e == null || e.IsDeadNow || e.IsCharmed || e.isObjective) continue;
                if (Vector2.Distance(center, e.transform.position) <= allyRadius) troop.Add(e);
            }
            foreach (EnemyController e in troop)
            {
                if (!CasterAlive) yield break;
                if (e == null) continue;
                bool acted = false;
                foreach (EnemyMeleeWeapon mw in e.GetComponentsInChildren<EnemyMeleeWeapon>())
                {
                    Vector3 from = mw.WeaponPosition;
                    SkillFx.Beam(from, player.transform.position + Vector3.up * 0.2f, SkillFx.A(color, 0.8f), 0.2f, 0.22f);
                    acted |= mw.AllOutStrike();
                }
                foreach (EnemyWeapon rw in e.GetComponentsInChildren<EnemyWeapon>())
                    acted |= rw.AllOutFire();
                if (acted)
                {
                    SkillFx.Burst(e.transform.position, 0.2f, 1.2f, SkillFx.A(color, 0.6f), 0.3f);
                    yield return new WaitForSeconds(stagger * 2f);
                }
            }
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("攻撃", "装備している武器が全部（守りの武器も）、射程・攻撃の間隔に関係なく、いっせいに攻撃"));
        o.Add(("近接", "いちばん近い敵へ飛んでいって斬る"));
        o.Add(("遠距離", "いちばん近い敵へ撃つ"));
        if (level >= 3) o.Add(("Lv3", $"ダメージ {Mul(Mul(level))}"));
        if (level >= 5) o.Add(("Lv5", "もう1回続ける"));
    }
}
