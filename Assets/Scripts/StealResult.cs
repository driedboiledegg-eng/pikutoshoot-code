using UnityEngine;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 敵を倒した時の「奪取」の抽選結果（1つの武器・能力ぶん）
//
// EnemyController.Die で抽選し、撃破演出（EnemyDeathEffect）へ渡す。
//   success：奪えた → 持っていた武器が光ってプレイヤーへ飛ぶ
//            奪えなかった → 地面に落ちて、ひびが入って崩れる
//   handled：撃破演出側で見せたか（見た目の無い武器・能力は EnemyController が光らせる）
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public class StealResult
{
    public WeaponData enemyWeapon;  // 敵が持っていた武器（見た目の対応づけに使う）
    public WeaponData weapon;       // 奪って手に入る武器（スキルの時は null）
    public SkillData skill;         // 奪って手に入る能力（武器の時は null）
    public bool success;
    public bool isNew;
    public bool handled;

    public int Rarity => weapon != null ? (int)weapon.rarity : skill != null ? skill.rarity : 0;
    public string ItemName => weapon != null ? weapon.weaponName : skill != null ? skill.skillName : "";
    public string TypeLabel => weapon != null ? "武器" : "能力";

    public Sprite Icon
    {
        get
        {
            if (weapon != null) return weapon.iconSprite != null ? weapon.iconSprite : weapon.weaponSprite;
            return skill != null ? skill.iconSprite : null;
        }
    }

    // 奪った物がプレイヤーに届いた瞬間に呼ぶ：帯と効果音
    public void ShowCollected()
    {
        SkillBannerUI.ShowSteal(ItemName, Icon, Rarity, TypeLabel, isNew);
        StoryUI.OnSteal(this);   // 知覚ログ「武器を奪取」、初回はささやき

        // ★ 0章だけ：奪った武器がその場で公転軌道に加わる（本編はステージ後に受け取る）
        StageData stage = GameManager.Instance != null ? GameManager.Instance.currentStageData : null;
        if (weapon != null && Chapter0.Contains(stage) && WeaponSlotManager.Instance != null)
            WeaponSlotManager.Instance.AddWeaponNow(weapon);
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySkillSE();
    }
}
