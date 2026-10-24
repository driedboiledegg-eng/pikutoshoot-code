using UnityEngine;
using System.Collections;

// ★ 呼び寄せた味方の動物（獣の呼び声をプレイヤーが使った時。2026-10-23）
//   以前はペット召喚の狼の動きのままだったので、敵の動物の見た目・動き（足・羽の部品の動き）と速さで作り直した。
//   ・敵を見つけたら、敵の動物と同じ速さで近づき、身をかがめて（ため）→飛びかかって噛む→少し下がる、をくり返す
//   ・敵がいない時は、プレイヤーの周りをうろうろついて回る
//   ・時間がたつと煙になって消える（ステージの敵には数えない・敵からは狙われない）
public class AllyBeast : MonoBehaviour
{
    ISkillCaster owner;
    GameObject visual;
    EnemyPartsVisual parts;
    float speed, damage, life, age;
    Vector3 wander;
    float wanderTimer;
    Color glow;

    public static AllyBeast Spawn(ISkillCaster owner, GameObject animalPrefab, Vector3 pos, float damage, float life, Color glow)
    {
        if (animalPrefab == null) return null;
        GameObject root = new GameObject("AllyBeast_" + animalPrefab.name);
        root.transform.position = pos;
        root.tag = "AllyUnit";
        AllyBeast b = root.AddComponent<AllyBeast>();
        b.owner = owner;
        b.visual = EnemyVisualClone.Create(animalPrefab, pos, root.transform);   // 1フレーム後に表示される
        EnemyController ec = animalPrefab.GetComponent<EnemyController>();
        b.speed = (ec != null ? ec.moveSpeed : 2f) * 1.15f;   // 敵の動物の速さを基に、少しだけ速く
        b.damage = damage;
        b.life = life;
        b.glow = glow;
        RallyGlow.Attach(root.transform, 9999f, glow, 1.1f);
        return b;
    }

    IEnumerator Start()
    {
        parts = visual != null ? visual.GetComponent<EnemyPartsVisual>() : null;
        yield return null;
        yield return null;   // 見た目が表示されるのを待つ
        StartCoroutine(Brain());
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= life) { Vanish(); return; }
        // 消える前の数秒は点滅
        if (life - age < 2f && visual != null)
            EnemyVisualClone.Tint(visual, Mathf.Repeat(age * 6f, 1f) < 0.5f ? new Color(1f, 1f, 1f, 0.5f) : Color.white);
    }

    IEnumerator Brain()
    {
        yield return null;
        while (true)
        {
            Transform target = owner != null ? SkillTargeting.NearestOpponent(owner, transform.position, 7f) : null;
            if (target == null) { Follow(); yield return null; continue; }

            Vector3 to = target.position - transform.position;
            if (to.magnitude > 0.9f)
            {
                Move(to.normalized * speed);
                yield return null;
                continue;
            }

            // ため（身をかがめる）→ 飛びかかる → 噛む → 下がる
            if (parts != null) parts.PlaySkillPose(EnemyPartsVisual.SkillPose.Crouch, 0.3f, target.position);
            yield return new WaitForSeconds(0.25f);
            if (target == null) continue;
            Vector3 from = transform.position;
            Vector3 dir = (target.position - from).normalized;
            for (float t = 0f; t < 0.16f; t += Time.deltaTime)
            {
                Move(dir * speed * 4f);
                yield return null;
            }
            foreach (Component c in SkillEffects.OpponentsIn(owner, transform.position, 0.9f))
            {
                SkillEffects.Damage(c, damage);
                SkillEffects.Push(c, dir, 0.6f);
            }
            SkillParticles.Burst(transform.position + Vector3.up * 0.2f, glow, 10, 2.5f, 0.3f, 0.1f);
            for (float t = 0f; t < 0.2f; t += Time.deltaTime)
            {
                Move(-dir * speed * 1.5f);
                yield return null;
            }
            yield return new WaitForSeconds(0.45f);
        }
    }

    // プレイヤーの周りを、ときどき行き先を変えながらうろうろ
    void Follow()
    {
        Vector3 center = owner != null && owner.IsAlive ? owner.Position : transform.position;
        wanderTimer -= Time.deltaTime;
        if (wanderTimer <= 0f)
        {
            wanderTimer = Random.Range(0.8f, 1.6f);
            wander = (Vector3)(Random.insideUnitCircle * 1.6f) + Vector3.up * 0.6f;
        }
        Vector3 to = center + wander - transform.position;
        if (to.magnitude > 0.2f) Move(to.normalized * speed * Mathf.Clamp01(to.magnitude / 1.5f));
    }

    void Move(Vector3 v)
    {
        transform.position += v * Time.deltaTime;
        EnemyVisualClone.Face(visual, v.x);
    }

    void Vanish()
    {
        SkillParticles.Burst(transform.position + Vector3.up * 0.3f, new Color(0.9f, 0.9f, 0.95f, 0.6f), 18, 2f, 0.6f, 0.2f, -0.2f);
        Destroy(gameObject);
    }
}
