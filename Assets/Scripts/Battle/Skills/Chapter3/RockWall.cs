using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 3章：大落盤の岩の壁（2026-11-16 作り直し：docs/CHAPTER3_SKILL_REDESIGN.md §8）
//   プレイヤーの壁：敵は通れない（押し戻す）。敵の弾を止める（スキルは止めない）。自分の弾は通る
//                   耐久：敵の弾 1 発・詰まった敵の 1 撃で 1 減る。中ボス・ボスは 1 撃で砕く。0 か時間切れで砕ける
//   敵（親方）の壁：プレイヤーの弾を止め、敵の側の弾は通す。プレイヤーの弾で耐久が減る
//   見た目：岩に刻まれた文字が鈍く茶色に光る・隣の岩と薄い光の線・当たるたびにひびが増えて光が弱まる・残り 1 で震えて砂・最後の 1 秒で光が消える
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class RockWall : MonoBehaviour
{
    public static readonly List<RockWall> Active = new List<RockWall>();

    // 【仮】詰まった敵が岩を殴る間：触れてから最初の 1 撃まで・その後の間隔、体の分の余白
    const float FirstStrike = 0.5f, StrikeEvery = 1.0f, Body = 0.22f;
    static readonly Color Earth = new Color(0.7f, 0.58f, 0.45f, 0.9f);
    static readonly Color RuneGlow = new Color(0.95f, 0.66f, 0.34f, 1f);

    public bool EnemySide { get; private set; }
    public Vector3 Outward { get; private set; }
    public float Radius { get; private set; }
    public Vector3 Center => home;

    int durability, maxDurability;
    float until, flash, nextSand;
    bool burstOut, gone;
    Vector3 home;
    System.Action<RockWall, bool> onGone;
    SpriteRenderer body, rune, link;
    RockWall neighbor;
    // 触れている敵：x＝次に殴る時刻、y＝最後に触れた時刻
    readonly Dictionary<EnemyController, Vector2> jam = new Dictionary<EnemyController, Vector2>();

    public static RockWall Spawn(Vector3 at, Vector3 outward, float radius, int durability, float life, bool enemySide,
                                 Sprite sprite, bool burstOut, System.Action<RockWall, bool> onGone)
    {
        at.z = 0f;
        GameObject g = new GameObject("RockWall_Auto");
        g.transform.position = at;
        RockWall w = g.AddComponent<RockWall>();
        w.home = at; w.Outward = outward.sqrMagnitude > 0.0001f ? outward.normalized : Vector3.up;
        w.Radius = radius; w.durability = w.maxDurability = Mathf.Max(1, durability);
        w.until = Time.time + life; w.EnemySide = enemySide; w.burstOut = burstOut; w.onGone = onGone;
        w.body = SkillFx.Make("Rock", sprite != null ? sprite : SkillFx.Glow, at, radius * 2.1f, sprite != null ? Color.white : Earth, "Enemy", 0, g.transform);
        SkillFx.SetLongestSide(w.body, radius * 2.1f);
        w.rune = SkillFx.Make("Rune", MagicCircleTextures.Get(MagicCircleTextures.Style.Rune, MagicCircleTextures.Layer.Core), at + Vector3.up * 0.05f,
            radius * 1.35f, SkillFx.A(RuneGlow, 0f), "Enemy", 1, g.transform);
        return w;
    }

    // 隣の岩（薄い光の線でつなぐ）
    public void LinkTo(RockWall other)
    {
        neighbor = other;
        if (other == null || link != null) return;
        link = SkillFx.Make("Link", SkillFx.Square, home, 0.1f, SkillFx.A(RuneGlow, 0f), "Shadow", 6, transform);
    }

    void OnEnable() { Active.Add(this); }
    void OnDisable() { Active.Remove(this); }

    void LateUpdate()
    {
        if (gone) return;
        float left = until - Time.time;
        StopBullets();
        if (!EnemySide) BlockEnemies();
        if (gone) return;
        if (left <= 0f) { Break(true); return; }
        Look(left);
    }

    // 弾を止める：プレイヤーの壁は敵の弾、敵の壁はプレイヤーの弾
    void StopBullets()
    {
        for (int i = WeaponProjectile.Active.Count - 1; i >= 0 && !gone; i--)
        {
            WeaponProjectile p = WeaponProjectile.Active[i];
            if (p == null || p.isEnemyProjectile == EnemySide) continue;
            Vector3 at = p.transform.position;
            if (Vector2.Distance(at, home) > Radius) continue;
            bool heavy = !EnemySide && p.ownerEnemy != null && SkillEffects.IsElite(p.ownerEnemy);
            Destroy(p.gameObject);
            // カツン：小石が跳ねる
            SkillParticles.Burst(at, Earth, 5, 2.2f, 0.25f, 0.07f, 4f);
            Sound.PlayFirst("rock_tick", Sound.Block, 0.45f, null, 0.06f);
            Hit(heavy ? durability : 1);
        }
    }

    // 敵は通れない：触れたら岩の外へ戻す。詰まった敵は岩を殴る
    void BlockEnemies()
    {
        float reach = Radius + Body;
        for (int i = EnemyController.Active.Count - 1; i >= 0 && !gone; i--)
        {
            EnemyController e = EnemyController.Active[i];
            if (e == null || e.IsDeadNow || e.isObjective) continue;
            Vector3 p = e.transform.position;
            float d = Vector2.Distance(p, home);
            if (d > reach) continue;
            Vector3 dir = d > 0.01f ? new Vector3(p.x - home.x, p.y - home.y, 0f) / d : Outward;
            Vector3 to = home + dir * reach; to.z = p.z;
            e.transform.position = to;
            if (!Strikes(e)) continue;
            float now = Time.time;
            if (!jam.TryGetValue(e, out Vector2 j) || now - j.y > 0.3f)
            {
                j = new Vector2(now + FirstStrike, now);
                flash = Mathf.Max(flash, 0.6f);   // ぶつかると文字がぱっと光る
            }
            j.y = now;
            if (now >= j.x)
            {
                j.x = now + StrikeEvery;
                jam[e] = j;
                SkillParticles.Burst(home + dir * Radius, Earth, 6, 2f, 0.3f, 0.08f, 4f);
                Sound.PlayFirst("rock_thud", Sound.EnemyHit, 0.5f, null, 0.08f);
                Hit(SkillEffects.IsElite(e) ? durability : 1);
                continue;
            }
            jam[e] = j;
        }
    }

    // 殴って来る敵か（弾だけを撃つ敵は殴らない。その弾が岩に当たる）
    static bool Strikes(EnemyController e) =>
        e.GetComponentInChildren<EnemyMeleeWeapon>() != null || e.GetComponentInChildren<EnemyWeapon>() == null;

    void Hit(int amount)
    {
        if (gone) return;
        durability -= Mathf.Max(1, amount);
        flash = 1f;
        AddCrack();
        if (durability <= 0) Break(false);
    }

    // ひびが一段増える
    void AddCrack()
    {
        if (body == null) return;
        float a = Random.Range(0f, 180f);
        SpriteRenderer c = SkillFx.Make("Crack", SkillFx.Square, home + (Vector3)Random.insideUnitCircle * (Radius * 0.35f), 0.1f,
            new Color(0.12f, 0.08f, 0.06f, 0.85f), "Enemy", 2, transform);
        float native = Mathf.Max(0.01f, c.sprite.bounds.size.x);
        c.transform.localScale = new Vector3(Radius * Random.Range(0.7f, 1.1f) / native, 0.045f / native, 1f);
        c.transform.rotation = Quaternion.Euler(0f, 0f, a);
    }

    void Look(float left)
    {
        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 3f);
        float health = (float)durability / maxDurability;
        float fade = Mathf.Clamp01(left);   // 最後の 1 秒で光が消える
        if (rune != null)
        {
            float glow = (0.3f + 0.25f * health + 0.06f * Mathf.Sin(Time.time * 3f)) * fade + flash * 0.5f;
            rune.color = SkillFx.A(Color.Lerp(RuneGlow, Color.white, flash * 0.6f), Mathf.Clamp01(glow));
        }
        // 残り 1 回・最後の 1 秒：小刻みに震えて砂がこぼれる
        bool weak = (durability <= 1 && maxDurability > 1) || left < 1f;
        transform.position = weak ? home + new Vector3(Random.Range(-0.02f, 0.02f), Random.Range(-0.015f, 0.015f), 0f) : home;
        if (Time.time >= nextSand)
        {
            nextSand = Time.time + (weak ? 0.08f : 0.5f);
            SkillParticles.Burst(home + new Vector3(Random.Range(-Radius, Radius) * 0.7f, Random.Range(-0.1f, 0.3f), 0f), Earth, 1, 0.3f, 0.45f, Random.Range(0.04f, 0.08f), 6f);
        }
        if (link != null)
        {
            bool on = neighbor != null && !neighbor.gone;
            if (on)
            {
                Vector3 a = home, b = neighbor.home;
                float native = Mathf.Max(0.01f, link.sprite.bounds.size.x);
                link.transform.position = (a + b) * 0.5f + Vector3.down * 0.15f;
                link.transform.localScale = new Vector3(Vector2.Distance(a, b) / native, 0.05f / native, 1f);
                link.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
            }
            link.color = SkillFx.A(RuneGlow, on ? (0.28f + 0.1f * Mathf.Sin(Time.time * 4f)) * fade : 0f);
        }
    }

    // 砕ける（timedOut：時間切れ。耐久切れは「ガラッ」と崩れる）
    void Break(bool timedOut)
    {
        if (gone) return;
        gone = true;
        Sound.PlayFirst("rock_break", Sound.EnemyHit, timedOut ? 0.5f : 0.8f, null, 0.05f);
        SkillParticles.Burst(home, Earth, timedOut ? 14 : 22, timedOut ? 1.6f : 3f, 0.6f, 0.13f, 5f);
        SkillParticles.Burst(home + Vector3.down * 0.1f, new Color(0.85f, 0.78f, 0.68f, 0.7f), 10, 1.2f, 0.9f, 0.2f, -0.3f);
        if (!timedOut) CameraShake.Shake(0.06f, 0.12f);
        if (burstOut)
        {
            // Lv5 崩れ落ち：外へ弾けて砕ける
            Vector3 edge = home + Outward * Radius;
            for (int i = 0; i < 5; i++)
            {
                Vector3 d = Quaternion.Euler(0f, 0f, Random.Range(-55f, 55f)) * Outward;
                SkillFx.Beam(edge, edge + d * Random.Range(0.5f, 0.9f), SkillFx.A(Earth, 0.8f), 0.22f, 0.12f);
            }
            SkillParticles.Burst(edge + Outward * 0.3f, Earth, 16, 3.4f, 0.45f, 0.12f, 4f);
            SkillFx.Burst(edge, 0.4f, 1.6f, SkillFx.A(RuneGlow, 0.6f), 0.25f);
            CameraShake.Shake(0.08f, 0.14f);
        }
        onGone?.Invoke(this, timedOut);
        Destroy(gameObject);
    }
}
