using UnityEngine;
using System.Collections.Generic;

public class SkillSlotManager : MonoBehaviour
{
    public static SkillSlotManager Instance;

    [Header("=== スキルボタンエリア ===")]
    public Transform skillButtonParent;

    [Header("=== スキルボタンPrefab ===")]
    public GameObject skillButtonPrefab;

    [Header("=== スキルPrefabリスト ===")]
    public GameObject healSkillPrefab;
    public GameObject barrierSkillPrefab;
    public GameObject laserSkillPrefab;
    public GameObject fireballSkillPrefab;
    public GameObject explosionSkillPrefab;
    public GameObject autoHealSkillPrefab;
    public GameObject attackSpeedSkillPrefab;
    public GameObject gigantSwordSkillPrefab;
    public GameObject interceptDroneSkillPrefab;
    public GameObject spiralLanceSkillPrefab;
    public GameObject petSummonSkillPrefab;
    public GameObject iaidoSlashSkillPrefab; // ★ 追加：居合斬り

    int spawnIndex;

    private List<GameObject> spawnedButtons =
        new List<GameObject>();

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    void Start()
    {
        SetupEquippedSkills();
    }

    // ★ 2026-11-03 自動・常時のスキルか（カードにならず、印だけになる物）。本体の Prefab から調べる。装備の画面のプレビューが使う
    public static bool IsAutoOrPassive(SkillData data)
    {
        if (data == null || data.skillPrefab == null) return false;
        SkillBase b = data.skillPrefab.GetComponent<SkillBase>();
        return b != null && (b.IsAuto || b.IsPassive);
    }

    public void SetupEquippedSkills()
    {
        spawnIndex = 0;
        foreach (GameObject btn in spawnedButtons)
            Destroy(btn);
        spawnedButtons.Clear();

        if (InventoryManager.Instance == null) return;

        List<SkillInventoryItem> equipped =
            InventoryManager.Instance.SkillInventory
                .FindAll(i => i.isEquipped);
        // ★ 装備した順に左から並べる（2026-10-22）
        equipped = System.Linq.Enumerable.ToList(System.Linq.Enumerable.OrderBy(equipped, i => i.equipOrder));   // 同じ順なら今までの並び（安定した並べ替え）
        if (skillButtonParent != null) SkillHandLayout.Attach(skillButtonParent as RectTransform);

        Debug.Log($"装備中スキル：{equipped.Count}個");

        SkillMimicGhost.Prepare();   // ★ スキルを真似る幽霊のために、どの敵のスキルかを先に調べておく（2026-10-23）
        primaries.Clear();
        foreach (SkillInventoryItem item in equipped)
        {
            if (item.skillData == null) continue;
            spawnSlotMul = SlotLevels.Mul(SlotLevels.Kind.Skill);   // ★ 2026-11-09 枠のレベル
            SpawnSkillButton(item);
        }
        spawnSlotMul = 1f;
    }

    // ★ 2026-12-26 戦いの途中で、奪ったスキルのボタンを足す（0 章②）。並びの最後に入る
    public SkillButtonUI JoinNow(SkillData data)
    {
        if (data == null) return null;
        foreach (GameObject b in spawnedButtons)
        {
            SkillButtonUI ui = b != null ? b.GetComponent<SkillButtonUI>() : null;
            if (ui != null && ui.skill != null && ui.skill.skillData == data) return ui;
        }
        if (skillButtonParent != null) SkillHandLayout.Attach(skillButtonParent as RectTransform);
        SkillInventoryItem item = InventoryManager.Instance != null ? InventoryManager.Instance.SkillInventory.Find(i => i.skillData == data) : null;
        spawnSlotMul = SlotLevels.Mul(SlotLevels.Kind.Skill);
        SpawnSkillButton(item ?? new SkillInventoryItem(data));
        spawnSlotMul = 1f;
        GameObject last = spawnedButtons.Count > 0 ? spawnedButtons[spawnedButtons.Count - 1] : null;
        return last != null ? last.GetComponent<SkillButtonUI>() : null;
    }

    void SpawnSkillButton(SkillInventoryItem item)
    {
        SkillData data = item.skillData;
        GameObject skillObj = CreateSkillObject(item);
        if (skillObj == null)
        {
            Debug.Log($"スキルPrefabが未設定：{data.skillName}");
            return;
        }

        SkillBase sbase = skillObj.GetComponent<SkillBase>();
        bool isAutoSkill = sbase != null && (sbase.IsAuto || sbase.IsPassive);   // ★ 2026-10-28：常時のスキルも印だけ
        // ★ 2026-11-14 同じスキルを 2 つ以上装備した時は札を 1 枚にまとめ、ストック（ため回数）を合わせる（自動・常時は今まで通り別々）
        if (!isAutoSkill && sbase != null)
        {
            if (primaries.TryGetValue(data, out SkillBase primary) && primary != null)
            {
                primary.AddSibling(sbase);
                spawnedButtons.Add(skillObj);
                Debug.Log($"スキルを重ねた（札は 1 枚）：{data.skillName}");
                return;
            }
            primaries[data] = sbase;
        }
        if (isAutoSkill)
        {
            Debug.Log($"自動スキル生成（ボタンなし）：{data.skillName}");
            spawnedButtons.Add(skillObj);
            // ★ カードの列には入れず、列の左上に小さな印を出す（2026-10-22）
            AutoSkillBadge.Add(skillButtonParent as RectTransform, skillObj.GetComponent<SkillBase>(), data);
            return;
        }

        if (skillButtonPrefab == null || skillButtonParent == null)
            return;

        GameObject btnObj = Instantiate(
            skillButtonPrefab, skillButtonParent);

        SkillButtonUI btnUI =
            btnObj.GetComponent<SkillButtonUI>();

        if (btnUI != null)
        {
            SkillBase skillComponent =
                skillObj.GetComponent<SkillBase>();
            btnUI.skill = skillComponent;
            btnUI.order = spawnIndex++;   // ★ 並び順（装備した順に並べた後の番号）

            bool hasSkill = skillComponent != null;
            Debug.Log("SkillButton生成："
                + data.skillName
                + " skill=" + hasSkill);

            if (data.iconSprite != null)
            {
                UnityEngine.UI.Image iconImage =
                    btnObj.transform.Find("Icon")
                        ?.GetComponent<UnityEngine.UI.Image>();
                if (iconImage != null)
                    iconImage.sprite = data.iconSprite;
            }
        }

        spawnedButtons.Add(btnObj);
        Debug.Log($"スキルボタン生成：{data.skillName}");
    }

    float spawnSlotMul = 1f;   // ★ 2026-11-09 いま作っているスキルの枠の倍率
    readonly Dictionary<SkillData, SkillBase> primaries = new Dictionary<SkillData, SkillBase>();   // ★ 2026-11-14 札を持つ本体（同じスキルの重ね合わせ）

    GameObject CreateSkillObject(SkillInventoryItem item)
    {
        SkillData data = item.skillData;
        // ★ スキルデータに本体のPrefabがあればそれを使う（敵と同じもの）。無ければ以前の一覧から
        GameObject prefab = data.skillPrefab;

        if (prefab == null)
        switch (data.skillType)
        {
            case SkillType.Heal:
                prefab = healSkillPrefab; break;
            case SkillType.Barrier:
                prefab = barrierSkillPrefab; break;
            case SkillType.Laser:
                prefab = laserSkillPrefab; break;
            case SkillType.Fireball:
                prefab = fireballSkillPrefab; break;
            case SkillType.Explosion:
                prefab = explosionSkillPrefab; break;
            case SkillType.AutoHeal:
                prefab = autoHealSkillPrefab; break;
            case SkillType.AttackSpeed:
                prefab = attackSpeedSkillPrefab; break;
            case SkillType.GigantSword:
                prefab = gigantSwordSkillPrefab; break;
            case SkillType.InterceptDrone:
                prefab = interceptDroneSkillPrefab; break;
            case SkillType.SpiralLance:
                prefab = spiralLanceSkillPrefab; break;
            case SkillType.PetSummon:
                prefab = petSummonSkillPrefab; break;
            case SkillType.IaidoSlash: // ★ 追加
                prefab = iaidoSlashSkillPrefab; break;
        }

        if (prefab == null) return null;

        GameObject obj = Instantiate(prefab);

        // ★ 使い手はプレイヤー
        PlayerController playerCtrl = FindObjectOfType<PlayerController>();
        SkillBase caster = obj.GetComponent<SkillBase>();
        SkillEngraveRuntime engrave = SkillEngraveRuntime.From(item);   // ★ 2026-11-13 紋
        if (caster != null && playerCtrl != null)
            caster.SetCaster(new PlayerSkillCaster(playerCtrl) { Engrave = engrave }, byAI: false);

        SkillBase skill = obj.GetComponent<SkillBase>();
        if (skill != null)
        {
            skill.skillName    = data.skillName;
            skill.skillData    = data;
            skill.currentLevel = item.level;
            skill.slotMul      = spawnSlotMul;   // ★ 2026-11-09 枠のレベル

            SkillLevelData lvData =
                data.GetLevelData(item.level);

            if (lvData != null)
            {
                skill.cooldown = lvData.cooldown;
                skill.mpCost   = lvData.mpCost;
            }
            else
            {
                skill.cooldown = data.cooldown;
                skill.mpCost   = data.mpCost;
            }
            // ★ 2026-11-13 便利の紋（節約・早戻り・手際）
            skill.cooldown *= engrave.CooldownMul(skill.IsAuto);
            skill.mpCost = Mathf.RoundToInt(skill.mpCost * engrave.MpMul);
        }

        FireballSkill fireball =
            obj.GetComponent<FireballSkill>();
        if (fireball != null)
        {
            fireball.skillData    = data;
            fireball.currentLevel = item.level;
        }

        AutoSkillBase autoSkill =
            obj.GetComponent<AutoSkillBase>();
        if (autoSkill != null)
        {
            autoSkill.skillData    = data;
            autoSkill.currentLevel = item.level;

            SkillLevelData autoLvData =
                data.GetLevelData(item.level);

            if (autoLvData != null)
            {
                autoSkill.cooldown = autoLvData.cooldown;
                autoSkill.mpCost   = autoLvData.mpCost;
            }
            else
            {
                autoSkill.cooldown = data.cooldown;
                autoSkill.mpCost   = data.mpCost;
            }
            autoSkill.cooldown *= engrave.CooldownMul(true);   // ★ 2026-11-13 便利の紋
            autoSkill.mpCost = Mathf.RoundToInt(autoSkill.mpCost * engrave.MpMul);
        }

        return obj;
    }
}