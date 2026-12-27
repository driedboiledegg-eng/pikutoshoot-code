using System.Collections.Generic;
using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ やられた敵の記録（2026-11-19。負けた画面の主役＝敵の札。docs/ADVICE_SESSION_FEEDBACK.md §6）
//   ボスのウェーブで倒れた → そのウェーブのボス全員（倒したボスも残す）。
//   ボスがいないウェーブで倒れた → 最後に自分を攻撃した敵 1 体。
//   ボスは出てきた時（BossHealthHUD.Register）に名前・絵・武器・スキルを写しておく（倒すと消えるため）。
//   倒れた瞬間（PlayerController.Die）に残りHPを写し、これまでのいちばん良い記録（StageStats）と比べる
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public static class DefeatRecord
{
    public class Ability
    {
        public Sprite icon;
        public string name;
        public string sub;        // 武器：近接／遠距離／防御　スキル：CT の秒数
        public bool isSkill;
        public WeaponData weapon; // 奪うと手に入る武器（見せる方）
        public SkillData skill;
    }

    public class Foe
    {
        public string id, name;
        public Sprite icon;
        public Color accent = Color.white;
        public float hp = 1f;     // 残りHP（0〜1）
        public bool dead;
        public float best = -1f;  // これまでのいちばん良い時の残りHP（無ければ -1）
        public int wave;
        public List<Ability> abilities = new List<Ability>();
        public EnemyController live;
    }

    public const int MaxFoes = 4;

    public static readonly List<Foe> Foes = new List<Foe>();
    public static bool Captured { get; private set; }
    public static bool BossWave { get; private set; }
    public static int Wave { get; private set; }        // 0 始まり
    public static int WaveCount { get; private set; }

    static readonly List<Foe> noted = new List<Foe>();
    static Foe lastAttacker;
    static StageScrollManager scroll;

    // 戦いの始め（StageScrollManager.Start）
    public static void Begin(StageScrollManager manager)
    {
        scroll = manager;
        noted.Clear();
        Foes.Clear();
        lastAttacker = null;
        Captured = false;
        BossWave = false;
        PlayerController.HitByEnemy -= OnHit;
        PlayerController.HitByEnemy += OnHit;
    }

    // ボスが出てきた（BossHealthHUD.Register）
    public static void Note(EnemyController e)
    {
        if (e == null || noted.Exists(f => f.live == e)) return;
        Foe f = Snapshot(e);
        if (f != null) noted.Add(f);
    }

    static void OnHit(EnemyController e)
    {
        if (e == null || (lastAttacker != null && lastAttacker.live == e)) return;
        Foe f = noted.Find(x => x.live == e);
        lastAttacker = f ?? Snapshot(e);
    }

    // 倒れた瞬間（PlayerController.Die）
    public static void Capture()
    {
        Foes.Clear();
        Captured = true;
        if (scroll == null) scroll = Object.FindObjectOfType<StageScrollManager>();
        Wave = scroll != null ? scroll.CurrentWaveIndex : 0;
        WaveCount = scroll != null && scroll.waves != null ? scroll.waves.Count : 0;

        foreach (Foe f in noted)
            if (f.wave == Wave && Foes.Count < MaxFoes) Foes.Add(f);
        BossWave = Foes.Count > 0;

        if (!BossWave)
        {
            Foe f = lastAttacker;
            if (f == null)
                foreach (EnemyController e in EnemyController.Active)
                    if (e != null && !e.IsDeadNow) { f = Snapshot(e); break; }
            if (f != null) Foes.Add(f);
        }

        foreach (Foe f in Foes)
        {
            bool alive = f.live != null && !f.live.IsDeadNow;
            f.dead = !alive;
            f.hp = alive ? Mathf.Clamp01(f.live.HPRatio) : 0f;
            f.best = -1f;
        }

        StageData stage = GameManager.Instance != null ? GameManager.Instance.currentStageData : null;
        if (stage == null) return;
        try
        {
            List<string> ids = new List<string>();
            List<float> hps = new List<float>();
            if (BossWave) foreach (Foe f in Foes) { ids.Add(f.id); hps.Add(f.hp); }
            List<float> before = StageStats.NoteProgress(stage, Wave, ids, hps);
            if (before != null)
                for (int i = 0; i < Foes.Count && i < before.Count; i++) Foes[i].best = before[i];
        }
        catch (System.Exception ex) { Debug.LogWarning("負けた時の記録を残せなかった：" + ex.Message); }
    }

    // みんなの残りHPの平均（「あと n%」）
    public static float Left
    {
        get
        {
            if (Foes.Count == 0) return 1f;
            float sum = 0f;
            foreach (Foe f in Foes) sum += f.hp;
            return sum / Foes.Count;
        }
    }

    static Foe Snapshot(EnemyController e)
    {
        if (e == null) return null;
        Foe f = new Foe { live = e };
        EnemyProfile p = e.profile;
        f.id = EncyclopediaDatabase.GetEnemyId(e.gameObject);
        int kills = EncyclopediaProgress.GetKills(f.id);
        string fallback = e.encyclopedia != null && !string.IsNullOrEmpty(e.encyclopedia.displayName)
            ? e.encyclopedia.displayName : f.id;
        f.name = StoryText.GetDisplayName(p, fallback, kills);
        if (string.IsNullOrEmpty(f.name)) f.name = p != null && !string.IsNullOrEmpty(p.jobName) ? p.jobName : "？？？";
        f.accent = FocusPanel.ThreatColor(p != null ? p.enemyClass : EnemyClass.D);
        f.wave = scroll != null ? scroll.CurrentWaveIndex : 0;

        EncyclopediaDatabase.EnemyEntry entry = EncyclopediaDatabase.GetEnemy(f.id);
        Sprite drawn = EnemyBookHero.Icon(entry);   // ★ 2026-12-27 今の戦いの姿
        if (drawn != null) f.icon = drawn;
        else if (p != null && p.portrait != null) f.icon = p.portrait;
        else
        {
            SpriteRenderer sr = e.GetComponentInChildren<SpriteRenderer>();
            f.icon = sr != null ? sr.sprite : null;
        }

        foreach (EnemyWeapon w in e.GetComponentsInChildren<EnemyWeapon>(true))
            if (w.weaponData != null) f.abilities.Add(WeaponAbility(w.weaponData));
        foreach (EnemyMeleeWeapon w in e.GetComponentsInChildren<EnemyMeleeWeapon>(true))
            if (w.weaponData != null) f.abilities.Add(WeaponAbility(w.weaponData));
        EnemySkillController skills = e.GetComponent<EnemySkillController>();
        if (skills != null && skills.skillSlots != null)
            foreach (EnemySkillSlot slot in skills.skillSlots)
                if (slot != null && slot.skillData != null)
                {
                    float ct = slot.cooldownOverride > 0f ? slot.cooldownOverride : slot.skillData.cooldown;
                    f.abilities.Add(new Ability
                    {
                        icon = slot.skillData.iconSprite, name = slot.skillData.skillName,
                        sub = $"CT {ct:0.#}秒", isSkill = true, skill = slot.skillData,
                    });
                }
        return f;
    }

    // 武器：奪うと手に入る武器の見た目で出す（EnemyTapDetail と同じ）
    static Ability WeaponAbility(WeaponData enemyWeapon)
    {
        WeaponData shown = enemyWeapon.stealResult != null ? enemyWeapon.stealResult : enemyWeapon;
        string sub = shown.weaponType == WeaponType.Defense ? "防御"
            : shown.moveType == WeaponMoveType.Melee ? "近接" : "遠距離";
        return new Ability
        {
            icon = shown.iconSprite != null ? shown.iconSprite : shown.weaponSprite,
            name = shown.weaponName, sub = sub, weapon = shown,
        };
    }
}
