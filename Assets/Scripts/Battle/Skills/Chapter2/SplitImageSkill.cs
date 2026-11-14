using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2章：分身（エルフの王子の分身。2026-10-28）
//   プレイヤーが使う（2026-10-29 作り直し）：使った瞬間、装備している武器それぞれの幻影が、その武器の所に現れる。
//                     幻影は元の武器と同じ動きの武器で、強さは半分・元の武器と逆回り・溜めはしない（WeaponSlotManager.SpawnPhantom）。
//                     （前は、武器の絵が後ろに浮いて光の矢を撃つだけで、使っているか分かりにくかった）
//   敵が使う：自分の写し（光の姿）を周りに出す。写しは本体といっしょに、同時に光の矢を放つ。
//             放つ前に、射線が細く光る（見てかわす）
//   ★ 2026-10-28：敵の分身の敵（enemyClonePrefabs）が入っていれば、光の写しの代わりに、本物の分身を呼ぶ
//     （王子：2026-10-29 から、HPが75%を切ったら、対の近衛剣を持った分身を呼ぶ。enemyCallBelowHP）。1種類につき1体まで。
//     分身は倒しても奪えず・お金も無く・Wave の撃破数に数えない。本体が倒れると消える
//   Lv3：時間+30%　Lv5：分身・写しが1つ増える
//   【仮】写しは攻撃を受けない（時間で消える）。「一撃で消える写し」は、写しに当たり判定を付ける時に足す
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class SplitImageSkill : SkillBase
{
    protected override bool StunCancelsWindup => true;   // ★ 2026-11-14 2章 §0：予告の間にすくんだら取りやめ
    public override SkillChannel Channels => SkillChannel.Summon;   // ★ 2026-11-13 紋の経路

    protected override SkillCastFx.Motif CastMotif => SkillCastFx.Motif.Mirror;   // ★ 2026-10-28 ための演出
    public override bool PlayerUsesDuration => true;   // 強化の画面に「持続」を出す
    protected override EnemyPartsVisual.SkillPose EnemyPose => EnemyPartsVisual.SkillPose.Raise;
    protected override float DefaultEnemyWindup => 0.8f;
    protected override MagicCircleTextures.Style? CastCircle => MagicCircleTextures.Style.Hex;
    protected override Color SkillColor => color;

    [Header("=== 分身 ===")]
    [Tooltip("続く時間（秒。レベルの durationMultiplier を掛ける）")]
    public float duration = 12f;   // ★ 2026-11-14 8→12（希少3 なのに荒熊の怒りと同じ働きだった）
    [Tooltip("撃つ間隔（秒）")]
    public float fireInterval = 1.1f;
    [Tooltip("届く距離")]
    public float range = 7f;
    [Tooltip("敵が使う時の写しの数（HPが半分を切ると+1）")]
    public int enemyCopies = 2;
    [Tooltip("射線が光ってから放つまで（秒。敵が使う時）")]
    public float warnTime = 0.45f;
    [Tooltip("（前の作り）プレイヤーの分身1本あたりのダメージの倍率。2026-10-29 から使わない")]
    public float playerDamageScale = 0.6f;
    [Tooltip("プレイヤーの武器の幻影の強さ（元の武器の何倍か。2026-10-29）")]
    public float phantomScale = 0.5f;
    public Color color = new Color(0.95f, 0.9f, 0.45f, 0.85f);
    [Tooltip("敵が使う時に呼ぶ分身（敵の Prefab）。入っていれば、光の写しの代わりにこの敵を1体ずつ呼ぶ（いる間は呼ばない）")]
    public GameObject[] enemyClonePrefabs;
    [Tooltip("敵が分身を呼ぶのは、自分のHPがこの割合を切ってから（1 なら初めから。2026-10-29：王子は戦いの途中で呼ぶ）")]
    [Range(0f, 1f)] public float enemyCallBelowHP = 1f;

    readonly List<GameObject> clones = new List<GameObject>();
    bool CallsClones => IsEnemyCast && enemyClonePrefabs != null && enemyClonePrefabs.Length > 0;

    protected override bool AIWantsToCast()
    {
        if (CallsClones)
        {
            if (caster is EnemySkillCaster ec && ec.Enemy != null && ec.Enemy.HPRatio >= enemyCallBelowHP) return false;
            return MissingClone() >= 0 && NearestOpponent(range + 4f) != null;
        }
        return NearestOpponent(range + 2f) != null;
    }

    // まだいない分身の番号（全部いれば -1）
    int MissingClone()
    {
        while (clones.Count < enemyClonePrefabs.Length) clones.Add(null);
        for (int i = 0; i < enemyClonePrefabs.Length; i++)
            if (enemyClonePrefabs[i] != null && clones[i] == null) return i;
        return -1;
    }

    protected override void OnActivate()
    {
        SkillLevelData lv = LevelData;
        float d = duration * (lv != null ? lv.durationMultiplier : 1f) * (currentLevel >= 3 ? 1.3f : 1f) * Engrave.SummonLingerMul;   // ★ 2026-11-13 紋「居残り」
        float damage = lv != null ? CalculateDamage(lv) : 12f;
        int extra = currentLevel >= 5 ? 1 : 0;

        if (CallsClones) { StartCoroutine(CallClones()); return; }

        List<Sprite> sprites = new List<Sprite>();
        if (IsEnemyCast && caster is EnemySkillCaster ec && ec.Enemy != null)
        {
            Sprite body = ec.Enemy.encyclopedia != null ? ec.Enemy.encyclopedia.icon : null;
            int n = enemyCopies + extra + (ec.Enemy.HPRatio < 0.5f ? 1 : 0);
            for (int i = 0; i < n; i++) sprites.Add(body);
        }
        else if (caster is PlayerSkillCaster pc && pc.Player != null)
        {
            // ★ 2026-10-29：プレイヤーが使うと、装備している武器それぞれの幻影が、その場に現れる。
            //   幻影は元の武器と同じ動きをする武器で、強さは半分（phantomScale）、回る向きは元の武器と逆。時間がたつと消える
            //   Lv5：いちばん前の武器の幻影がもう1つ（反対側から）
            PlayerPhantoms(pc.Player, d, extra);
            return;
        }
        if (sprites.Count == 0) return;

        SkillFx.Burst(CasterPosition, 0.4f, 3f, color, 0.5f);
        SkillParticles.Burst(CasterPosition + Vector3.up * 0.3f, color, 30, 4f, 0.6f, 0.14f);
        StartCoroutine(Run(sprites, d, damage));
    }

    IEnumerator Run(List<Sprite> sprites, float d, float damage)
    {
        List<SpriteRenderer> ghosts = new List<SpriteRenderer>();
        // ★ 2026-10-28：敵の写しは、本体と同じ大きさにして、本体に重ならない距離の輪に並べる
        Bounds body = CasterBounds();
        float ringR = IsEnemyCast ? Mathf.Max(1.6f, Mathf.Max(body.size.x, body.size.y) + 0.35f) : 0.9f;
        for (int i = 0; i < sprites.Count; i++)
        {
            GameObject g = new GameObject("SplitImage_Ghost");
            SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
            sr.sprite = sprites[i];
            sr.color = new Color(1f, 0.97f, 0.75f, 0.55f);
            RenderLayers.Set(sr, "Effect");   // ★ 2026-10-29 層を決める（前は決めておらず、地面などの下に隠れて見えにくかった）
            sr.sortingOrder = 50;
            if (!IsEnemyCast)
            {
                g.transform.localScale = Vector3.one * 0.5f * WeaponBase.SizeMultiplier;   // ★ 2026-10-29 大きく（0.38 → 0.5）
                // 分身の後ろに光（どこに分身がいるか分かるように）
                SpriteRenderer halo = SkillFx.Make("GhostHalo", SkillFx.Glow, g.transform.position, 0.9f, SkillFx.A(color, 0.55f), "Effect", 49, g.transform);
                halo.transform.localPosition = Vector3.zero;
            }
            else if (sr.sprite != null && body.size.y > 0.01f)
                g.transform.localScale = Vector3.one * (body.size.y / Mathf.Max(0.01f, sr.sprite.bounds.size.y));
            g.transform.position = CasterPosition;
            ghosts.Add(sr);
        }

        // ★ 2026-10-29：プレイヤーが使っている間は、プレイヤーの周りに金色の光の輪（使っていると分かるように）
        if (!IsEnemyCast && caster is PlayerSkillCaster pcAura && pcAura.Player != null)
            RallyGlow.Attach(pcAura.Player.transform, d, SkillFx.A(color, 0.7f), 1.6f);
        float end = Time.time + d, next = Time.time + 0.4f;
        while (Time.time < end && CasterAlive)
        {
            // 写し・分身は、使い手の後ろで扇のように並んで浮く
            Vector3 center = CasterPosition;
            for (int i = 0; i < ghosts.Count; i++)
            {
                if (ghosts[i] == null) continue;
                Vector3 off;
                if (IsEnemyCast)
                {
                    // 左下〜上〜右下の輪（本体の真上・左右。真ん中＝本体の位置には置かない）
                    float t = ghosts.Count == 1 ? 0f : i / (ghosts.Count - 1f);
                    float a = (ghosts.Count == 1 ? 180f : Mathf.Lerp(200f, -20f, t)) * Mathf.Deg2Rad;
                    off = new Vector3(Mathf.Cos(a) * ringR, Mathf.Sin(a) * ringR * 0.8f, 0f);
                }
                else
                {
                    float spread = ghosts.Count == 1 ? 0f : (i / (ghosts.Count - 1f) - 0.5f) * 2f;
                    off = new Vector3(spread * ringR, -0.6f - Mathf.Abs(spread) * 0.3f, 0f);
                }
                off.y += Mathf.Sin(Time.time * 3f + i) * 0.08f;
                ghosts[i].transform.position = Vector3.Lerp(ghosts[i].transform.position, center + off, 0.2f);
                ghosts[i].color = IsEnemyCast
                    ? new Color(1f, 0.97f, 0.75f, 0.45f + 0.15f * Mathf.Sin(Time.time * 5f + i))
                    : new Color(1f, 0.97f, 0.8f, 0.8f + 0.15f * Mathf.Sin(Time.time * 5f + i));   // ★ プレイヤーの分身は濃く
            }

            if (Time.time >= next)
            {
                next = Time.time + fireInterval;
                Transform target = NearestOpponent(range);
                if (target != null) StartCoroutine(Volley(ghosts, target, damage));
            }
            yield return null;
        }

        foreach (SpriteRenderer g in ghosts)
            if (g != null)
            {
                SkillParticles.Burst(g.transform.position, color, 10, 2f, 0.4f, 0.12f);
                Destroy(g.gameObject);
            }
    }

    // ━━━ プレイヤー：武器の幻影（2026-10-29）━━━
    void PlayerPhantoms(PlayerController player, float d, int extra)
    {
        WeaponSlotManager slots = WeaponSlotManager.Instance;
        if (slots == null) return;
        List<WeaponBase> originals = new List<WeaponBase>();
        foreach (WeaponBase w in player.GetComponentsInChildren<WeaponBase>())
            if (w != null && w.weaponData != null && !w.isPhantom && w.holdSource == null) originals.Add(w);
        if (originals.Count == 0) return;

        SkillFx.Burst(CasterPosition, 0.4f, 3f, color, 0.5f);
        SkillParticles.Burst(CasterPosition + Vector3.up * 0.3f, color, 30, 4f, 0.6f, 0.14f);
        RallyGlow.Attach(player.transform, d, SkillFx.A(color, 0.7f), 1.6f);   // 続いている間、足元が光る
        Color tint = new Color(1f, 0.93f, 0.6f, 1f);
        foreach (WeaponBase w in originals)
        {
            SkillFx.Beam(CasterPosition, w.transform.position, SkillFx.A(color, 0.6f), 0.3f, 0.12f);   // 本体から光が分かれる
            slots.SpawnPhantom(w, phantomScale, d, tint);
        }
        for (int i = 0; i < extra; i++)
        {
            WeaponBase p = slots.SpawnPhantom(originals[0], phantomScale, d, tint);
            if (p != null) p.startAngle = originals[0].CurrentAngle + 180f;
        }
    }

    // ━━━ 本物の分身を呼ぶ（敵）━━━
    //   本体の左右（本体に重ならない距離）に魔法陣が開き、そこから分身が現れる
    IEnumerator CallClones()
    {
        EnemyController body = caster is EnemySkillCaster ec ? ec.Enemy : null;
        if (body == null) yield break;
        Bounds b = CasterBounds();
        float side = Mathf.Max(1.8f, Mathf.Max(b.size.x, b.size.y) + 0.6f);
        SkillParticles.Burst(CasterPosition + Vector3.up * 0.3f, color, 30, 4f, 0.6f, 0.14f);

        for (int n = 0; n < enemyClonePrefabs.Length; n++)
        {
            int i = MissingClone();
            if (i < 0 || !CasterAlive) yield break;
            // 1体目は左、2体目は右（それ以上は上）
            Vector3 off = i == 0 ? new Vector3(-side, 0.2f) : i == 1 ? new Vector3(side, 0.2f) : new Vector3(0f, side);
            Vector3 p = CasterPosition + off;
            MagicCircleFx.Spawn(p, 1.5f, color, MagicCircleTextures.Style.Hex, 0.9f, unfold: 0.3f);
            SkillParticles.Gather(p + Vector3.up * 0.3f, color, 0.9f, 0.35f);
            SkillFx.Beam(CasterPosition, p, SkillFx.A(color, 0.5f), 0.35f, 0.08f);   // 本体から光が分かれる
            yield return new WaitForSeconds(0.35f);
            if (!CasterAlive) yield break;

            GameObject obj = Instantiate(enemyClonePrefabs[i], p, Quaternion.identity);
            EnemyController e = obj.GetComponent<EnemyController>();
            if (e != null) { e.isSummoned = true; e.goldDrop = 0; }
            // 光の分身と分かるよう、少し金色に透けて光る
            foreach (SpriteRenderer sr in obj.GetComponentsInChildren<SpriteRenderer>(true))
                sr.color = new Color(1f, 0.95f, 0.75f, 0.85f);
            RallyGlow.Attach(obj.transform, 9999f, SkillFx.A(color, 0.6f), 1.3f);
            SummonTether.Bind(obj, body);
            clones[i] = obj;
            SkillParticles.Burst(p + Vector3.up * 0.2f, color, 20, 3f, 0.5f, 0.15f);
            yield return new WaitForSeconds(0.2f);
        }
    }

    // 使い手の絵の大きさ（敵：体の部品をまとめた大きさ。無ければ 1×1）
    Bounds CasterBounds()
    {
        Bounds b = new Bounds(CasterPosition, Vector3.one);
        if (caster is EnemySkillCaster ec && ec.Enemy != null)
        {
            bool first = true;
            foreach (SpriteRenderer r in ec.Enemy.GetComponentsInChildren<SpriteRenderer>())
            {
                if (r.sprite == null || !r.enabled) continue;
                if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
            }
        }
        return b;
    }

    // 写し・分身がいっせいに撃つ（敵が使う時は、射線が先に光る）
    IEnumerator Volley(List<SpriteRenderer> ghosts, Transform target, float damage)
    {
        if (IsEnemyCast)
        {
            foreach (SpriteRenderer g in ghosts)
                if (g != null) SkillFx.Beam(g.transform.position, target.position, SkillFx.A(color, 0.35f), warnTime, 0.06f);   // 細い射線
            yield return new WaitForSeconds(warnTime);
        }
        foreach (SpriteRenderer g in ghosts)
        {
            if (g == null || target == null) continue;
            Vector3 from = g.transform.position;
            Vector3 to = target.position;
            SkillFx.Beam(from, to + Vector3.up * 0.2f, color, 0.18f, 0.2f);
            SkillParticles.Burst(to + Vector3.up * 0.2f, color, 8, 2f, 0.3f, 0.1f);
            Component c = target.GetComponent<EnemyController>() as Component ?? target.GetComponent<PlayerController>();
            if (c != null) SkillEffects.Damage(caster, c, damage);
        }
    }

    public override void Describe(List<(string label, string value)> o, SkillLevelData lv, int level)
    {
        o.Add(("幻影", "装備している武器それぞれ" + (level >= 5 ? "＋1" : "")));
        o.Add(("強さ", "元の武器の" + Pct(phantomScale)));
        o.Add(("回り方", "元の武器と逆回り"));
        o.Add(("時間", Sec(duration * Dur(lv) * (level >= 3 ? 1.3f : 1f))));
    }
}
