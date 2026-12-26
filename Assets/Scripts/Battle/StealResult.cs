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
    public AccessoryData accessory; // ★ 2026-10-28：奪って手に入るアクセサリ（身に付けていた物）
    public bool success;
    public bool isNew;
    public bool loan;               // ★ 2026-12-26 もう持っている物を、この戦いの間だけ輪に加える（0 章①のやり直し。持ち物は増えない）
    public bool handled;

    public int Rarity => weapon != null ? (int)weapon.rarity : skill != null ? skill.rarity : accessory != null ? accessory.rarity : 0;
    public string ItemName => weapon != null ? weapon.weaponName : skill != null ? skill.skillName : accessory != null ? accessory.accessoryName : "";
    public string TypeLabel => weapon != null ? "武器" : accessory != null ? "アクセサリ" : "能力";

    public Sprite Icon
    {
        get
        {
            if (weapon != null) return weapon.iconSprite != null ? weapon.iconSprite : weapon.weaponSprite;
            if (accessory != null) return accessory.iconSprite;
            return skill != null ? skill.iconSprite : null;
        }
    }

    // 奪った物がプレイヤーに届いた瞬間に呼ぶ：帯と効果音
    public void ShowCollected()
    {
        if (!Chapter0.IsPlaying) SkillBannerUI.ShowSteal(ItemName, Icon, Rarity, TypeLabel, isNew);
        // ★ 2026-11-22：初めての物の時だけ、大きな知らせ（0 章はチュートリアルの知らせが同じ所に出るので出さない）
        if (isNew && Object.FindObjectOfType<Chapter0Tutorial>() == null) NewStealSpotlight.Show(ItemName, Icon, Rarity);
        StoryUI.OnSteal(this);   // 知覚ログ「武器を奪取」、初回はささやき
        Sound.Play(Sound.Steal, 1f, AudioManager.Instance != null ? AudioManager.Instance.skillSE : null);
    }
}
