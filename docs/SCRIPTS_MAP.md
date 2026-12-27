# スクリプトの地図（2026-10-26 に整理）

`Assets/Scripts` を役割ごとのフォルダに分けた。ファイルの中身・名前・GUID（.meta）は変えていないので、シーン・Prefab・データの参照はそのまま。
新しいスクリプトは、下の役割に合うフォルダに置く。

## 探し方の早見

| 探したい物 | 場所 |
|---|---|
| 武器の動き・ダメージ | `Battle/Weapons`（WeaponBase・MeleeWeapon・RangedWeapon・WeaponProjectile） |
| 武器・スキルの数値の型 | `Data`（WeaponData・SkillData） |
| 敵の動き・攻撃 | `Battle/Enemy`（EnemyController・EnemyWeapon・EnemyMeleeWeapon） |
| スキルの中身 | `Battle/Skills/Chapter1`・`Battle/Skills/Chapter2`（2章：BlessingSkill・VineBindSkill・SplitImageSkill） |
| バフ・デバフ | `Battle/Skills/SkillStatus`、印は `Battle/HUD/StatusIcons` |
| 戦闘の画面の表示 | `Battle/HUD` |
| セーブ・設定 | `Core`（SaveManager・SaveData・GameSettings） |
| ホーム・装備・強化・ショップ | `UI/Home`・`UI/Equipment`・`UI/Upgrade`・`UI/Shop` |
| 画面の色・紙・フォント | `UI/Common`（UITheme・PaperSkin・GameFonts） |
| エディタのメニュー | `Assets/Editor`（素材の組み立て・データの一括設定） |

## フォルダの一覧

### Battle
戦闘の流れ（スクロール・敵の出現・一時停止と自動・倍速・リザルト／ゲームオーバー・カメラ・奪う／拾う）

AttackPowerCalc、BattleControls、CameraAutoZoom、CameraShake、CollectRing、DamageDistributionHelper、EnemySpawner、GameOverAdvice、GameOverManager、HoldInputManager、PauseManager、ResultManager、RisingSpark、SlowMotion、StageCinematics、StageScrollManager、StealResult、StolenLoot、WeaponPickup

### Battle/Effects
当たった時の光・斬撃・影・霧などの見た目

CommonEffectSprites、DepthOverlayController、DepthOverlayGenerator、HitEffectManager、HitSlashEffect、MistParticles、ShadowController、ShadowSpriteGenerator、SlashEffect、SpriteFrameLoop

### Battle/Enemy
敵（動き・武器・スキル・見た目・ボス）。ボスだけの動きは `BossMovement`（1章）と `BossMovementElf`（2章。同じクラスの続き）、どのボスにどの動きを付けるかは `BossMoves`（名前で決める）

BossController、EnemyController、EnemyDeathEffect、EnemyMeleeWeapon、EnemyNaturalAttack、EnemyPartsVisual、EnemySkillController、EnemySkillEffect、EnemySpriteVariants、EnemyTargets、EnemyVisualClone、EnemyVisualController、EnemyWeapon

### Battle/HUD
戦闘中の画面の表示（HP・MPのバー、ボスのHPの枠、バフ・デバフの印、ダメージの数字、Wave、スキル・敵を選んでいる間のカメラと右側の姿）

BattleHUDArt、BattleAside、BattleHudFade、BossHealthHUD、BossPhaseTextUI、DamageText、EnemyHPBar、FocusPanel、GoldTextUI、HPBarUI、SelectionFocus、StatusIcons、WaveBannerFollow、WaveTextUI

### Battle/Player
プレイヤー（コア）とアクセサリの効果

AccessoryEffectManager、PlayerController、PlayerDeathFx、PlayerSlimeVisual

### Battle/Skills
スキルの土台・使う人・効果（SkillStatus）・戦闘中のスキルカード

AllyBeast、AllyBeastBody、AutoSkillBadge、AutoSkillBase、AutoSkillNotifier、DragSkillBase、SkillAimPreview、SkillBannerUI、SkillBase、SkillButtonUI、SkillCaster、SkillFrameCard、SkillHandLayout、SkillMimicGhost、SkillSelectionController、SkillSlotManager、SkillStatus

### Battle/Skills/Chapter1
1章のスキル（獣の呼び声・号令・半魔・脱兎など）と、その演出

BearRageSkill、BeastCallSkill、BeastTalkSkill、BoarChargeSkill、CrowFlockSkill、CrowPeck、FeatherHideSkill、FoxTrickSkill、HalfDemonSkill、HareDodgeSkill、HowlSkill、MagicCircleFx、MagicCircleTextures、PhantomBoar、PrayerLightSkill、PrayerLightZone、ProxyHerdSkill、RallyGlow、RallySkill、SkillBeamFade、SkillDecoy、SkillFx、SkillFxAnim、SkillParticles、SkillStatusVisual、StarFireMark、StarFireSkill

### Battle/Skills/Prototype
初期の試作のスキル（火球・レーザー・バリアなど）。今は RetiredContent で外しているが、データが参照しているので残す

AttackSpeedEffectManager、AttackSpeedSkill、AutoHealSkill、BarrierEffectManager、BarrierSkill、DroneController、ExplosionEffectManager、ExplosionSkill、FireballProjectile、FireballSkill、GigantSwordProjectile、GigantSwordSkill、HealEffectHelper、HealSkill、IaidoSlashSkill、InterceptDroneSkill、LaserEffectManager、LaserSkill、MagicCircleEffect、MagicCircleEffectManager、MagicCircleSpinner、PetBase、PetSummonSkill、ProjectileTrailHelper、SpiralLanceProjectile、SpiralLanceSkill、WeaponWindEffectHelper、WolfPet

### Battle/Weapons
武器（軌道・近接・遠距離・弾・狙う敵・溜め・防ぐ）

ArcFlight（曲射）、LeafVortex（葉の渦）、Flamearea、InstantLaserWeapon、KeepUpright、MeleeImpactEffect、MeleeMotionRunner、MeleeParry、MeleeWeapon、OrbitRingRenderer、ProjectileFall、RangedWeapon、ReleaseRangePreview、WeaponArt（自機の武器の絵。コードで描く）、WeaponBase、WeaponChargeFx、WeaponLook（その絵を出す・画面用に書き出す）、SwingSlashFx（近距離の斬撃の光と、飛ぶ軌跡）、ShotTail（自機の弾の尾）、WeaponOutline、WeaponProjectile、WeaponSlotManager、WeaponTargeting

### Core
ゲーム全体（GameManager・セーブ・設定・速さ・ログ・音・所持品・合成）

AudioManager、AutoDecompose、GameDataReset、GameLog、GameManager、GameSettings、GameSpeed、Haptics、InventoryManager、LevelCaps、RenderLayers、RetiredContent、SafeAreaFitter、SaveData、SaveManager、SceneLoader、SkillInventoryItem、SortingLayerFallback、Sound、StageProgress、StealPity、Synthesis

### Data
ScriptableObject の型（武器・スキル・アクセサリ・ステージ・Wave・ショップ）

AccessoryData、AccessoryLevelData、AccessoryUniqueEffect、ContinentData、DeathShopItemData、DropItem、EnemyVisualSettings、ShopItemEntry、SkillData、SkillLevelData、SkillUniqueEffect、StageData、WaveData、WeaponAttribute、WeaponData、WeaponLevelData、WeaponPreviewSettings、WeaponUniqueEffect

### Stage
背景（奥行き・横の飾り）

BackgroundWidthFitter、ParallaxLayer、SideDecorationLayer

### Stage/Ground
地面のタイル・置物・ステージの決まった物

GroundLayerSet、GroundObjectPlacer、GroundObjectSet、GroundTileGenerator、StageSetPieces

### Story
ストーリー・チュートリアル・敵の札（知覚）

BattleNotices、BossPortrait、Chapter0、Chapter0Tutorial、EnemyMemoTemplate、EnemyProfile、EnemyTapDetail、HintHandle、HomeGuide、HomeTutorial、PrologueView、StoryEnums、StoryIcon、StoryProgress、StorySettings、StoryText、StoryUI、TutorialGate、TutorialHighlight、TutorialHold、TutorialInputBlock、TutorialPointer、TutorialProgress、TutorialSpotlight、TutorialWorldRect、UIHighlight、UISeen、WorldFollower、WorldMapTutorial

### UI/Common
画面の共通部品（色・紙の見た目・フォント・カード・枠・並べ替え・設定）

AutoDecomposePanel、CardRarityEffect、CardShine、DetailKit、GameFonts、GeneratedSprites、GridFitWidth、IconTilt、ItemCardView、ItemDetailOverlay、ItemSortBar、LongPressDetail、LongPressTip、PaperSkin、PaperSprites、RarityFrameFitter、RarityFrames、RuneGlyphs、RuneText、SettingsPanel、TextOutline、UIArt、UITheme

### UI/Encyclopedia
図鑑

EncyclopediaDatabase、EncyclopediaProgress、EncyclopediaUI、EnemyEncyclopediaInfo、EnemyInfoUI、EnemyRecordCard

### UI/Equipment
装備の変更・クイック装備・武器／スキル／アクセサリの詳細・刻印

AccessoryDetailPanelUI、EquipItemUI、EquipmentPanelUI、InscriptionSlotUI、QuickEquipItemUI、QuickEquipUI、SkillDetailPanelUI、SkillEquipItemUI、WeaponDetailPanelUI、WeaponPreview

### UI/Home
ホーム・世界地図・ステージ選択

HomeExpeditionView、HomeSceneManager、HomeUIStyler、MapPinState、StageCardUI、StageDetailView、StageDocument、StageSelectManager、WorldMapView

### UI/Result
リザルト画面

DropItemCardUI、ResultPanelView

### UI/Shop
ショップ・死神ショップ

DeathShopManager、DeathShopPanelUI、ShopCardView、ShopItemCardUI、ShopManager、ShopPanelUI

### UI/Title
タイトル画面

TitleLogoBob、TitleSceneManager

### UI/Upgrade
強化（合成）・分解

DecomposePanelUI、SynthesisPicker、UpgradeItemUI、UpgradePanelUI、UpgradeWorkbench

## 削除した物（2026-10-26）

シーン・Prefab・データ・コードのどこからも使われていなかった物。git の履歴（コミット 8632d29 の1つ前）から戻せる。

- AreaAttackExecutor・AreaAttackWeapon・EnemyAreaAttack（範囲攻撃の武器・敵。どこにも付いていなかった）
- BackgroundScroller（背景の2枚ループ。今は ParallaxLayer）
- SlashWave（斬撃の波。呼ぶ所が無くなっていた）
- `Prefab/Effects` の AreaWarning・AreaAttackEffect（範囲攻撃の演出）

## 削除した素材（2026-10-26）

シーン・Prefab・データ・コードのどこからも参照されていなかった素材56個。git の履歴から戻せる。
エディタのメニューやツールが場所の名前で読む物（`assets/enemies`・`ground_gate` など）は残した。

- `Assets/Image/test_Enemy`（16枚。試作の敵の絵。フォルダごと）
- `Assets/Image/Backgrounds`（7枚。古い背景・地図の絵）
- `Assets/Image/Weapons`（使われていない16枚）・`Assets/Image/Misc`（2枚。フォルダごと）・`Assets/Image/UI`（スキルバー・宝箱）・`Assets/Image/Pets` のペット狼・`Assets/Image/Skills` の回復スキル
- `Assets/Prototype/WeaponImage`（見習いの魔導書・サビた鉄検）・`Assets/Prototype/BulletPrefab`（MagicBullet・MagicBarrier）。※ `Assets/Prototype` は 2026-11-17 に `Assets/Prototype` へ移した（使っていない弾の絵 2 枚は消した）。`Arrow.prefab` は 0〜12 章の遠距離武器の弾なので消さない
- `Assets/Prefab/test_Bullet`（Arrow 1〜3）・`Assets/Prefab/Projectile` の Projectile_HandAxe
- `Assets/Effects/MagicCrcle/SpeedAura.png`（フォルダごと）・`Assets/Fonts/YujiSyuku-Regular SDF.asset`
- `Assets/Resources/Scenes/SampleScene.unity`（ビルドの一覧からも外した）
- 空だったフォルダ `Assets/Effects/Barrier/Textures`
