using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 11章（大戦跡地）の仕組み（2026-11-02）：起き上がる
//   ・RisesAgain が付いた敵（英霊）は、倒れると魂（Soul）が残り、riseAfter 秒後に一度だけ起き上がる（HPは半分）
//   ・魂はプレイヤーの武器（回る武器・弾）が触れると砕ける（起き上がらない）
//   ・宰相は、砕かれずに起き上がった魂の数だけ強くなる。三英傑もその数で強くなる（HeroPower）
//   ・鎮魂の鐘（RequiemBell）は魂を全部砕く。呪いの鐘楼（10ステージ）は鐘がある間すぐ起き上がる【仮：riseAfter を短くするだけ】
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class Chapter11Field
{
    public static int SoulsCollected { get; private set; }
    public static int EnemiesDiedThisBattle { get; private set; }
    static bool hooked;
    static StageScrollManager scroll;

    public static float HeroPower => 1f + 0.05f * Mathf.Min(SoulsCollected, 20);

    static void Hook()
    {
        if (hooked) return;
        hooked = true;
        Chapter6Field.EnemyDied += OnDied;
    }

    static void OnDied(EnemyController e)
    {
        EnemiesDiedThisBattle++;
        if (e == null) return;
        RisesAgain r = e.GetComponent<RisesAgain>();
        if (r == null || r.used || r.prefab == null || e.isSummoned && !r.evenIfSummoned) return;
        Soul.Spawn(e.transform.position, r.prefab, RiseAfter(r.riseAfter), r.soulSprite);
    }

    public static void OnSoulRevived() => SoulsCollected++;

    // 呪いの鐘楼：壊す物（鐘）が残っている Wave の間は短い
    static float RiseAfter(float normal)
    {
        if (scroll == null) scroll = Object.FindObjectOfType<StageScrollManager>();
        WaveData w = scroll != null ? scroll.CurrentWave : null;
        if (w == null || w.soulRiseAfter <= 0f) return normal;
        foreach (GameObject o in GameObject.FindGameObjectsWithTag("Enemy")) if (o != null && o.GetComponent<ObjectiveTarget>() != null) return w.soulRiseAfter;
        return normal;
    }

    // 宰相の王笏：近くの魂を吸ってダメージが増える
    public static void SoulDrainHit(EnemyController enemy, float damage, WeaponElement element)
    {
        if (enemy == null) return;
        int n = 0;
        for (int i = Soul.all.Count - 1; i >= 0; i--)
        {
            Soul s = Soul.all[i];
            if (s == null || Vector2.Distance(s.transform.position, enemy.transform.position) > 3.5f) continue;
            s.Shatter(false);
            n++;
        }
        if (n == 0) return;
        enemy.TakeDamage(damage * 0.5f * n, 0f, true, element);
        SkillFx.Burst(enemy.transform.position, 0.3f, 1.6f + 0.3f * n, new Color(0.6f, 0.95f, 1f, 0.8f), 0.4f, SkillFx.Glow);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() { SoulsCollected = 0; EnemiesDiedThisBattle = 0; scroll = null; hooked = false; Hook(); }

    // 場面が始まった後でも必ず聞いているように
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void HookLate() => Hook();
}
