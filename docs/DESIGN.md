# 設計メモ：2.5D サバイバー仕様への移行

元の依頼書（タイル4層・公転武器・魔物化シルエット・章によるストーリー解放）を、既存プロジェクトに段階的に取り込むための設計。
既存コードの全体像は `PROJECT_CONTEXT_PROMPT.md` を参照。

## 決定済みの方針（2026-10-10）
- **ステージ構造**：自動縦スクロール＋ウェーブ制（`StageScrollManager`）を維持。カメラは固定で背景が下へ流れる。背景の1枚絵のみタイル自動生成に置き換える。自由移動マップにはしない。
- **既存資産**：既存の敵Prefab・武器・スキル・ショップ・ゴールド経済は残す。全敵に「魔物化フィルター」を被せ、図鑑・ドロップを段階的に差し替える。
- **ズーム**：`CameraAutoZoom` の滑らかズームを継続。タイルはカメラの可視範囲に追従して生成。ちらつきはポイントフィルタ＋スプライトのピクセルスナップで抑える。
- **エンジン**：Unity 2023.2.19f1 / ビルトイン2D / C#。

## モジュール構成（新規は ★）

| モジュール | 責務 | 既存との関係 |
|---|---|---|
| ★ `HoldInputManager` | 長押し状態（`IsHolding`、`HoldRatio` 0〜1）を1か所で判定。UI上タッチは除外 | `WeaponBase.HandleRadius()` の入力判定をここへ移す |
| `WeaponBase`（改修） | 自転廃止・外側固定、攻撃時だけ敵を向く。ホバリング、速度補正フック（攻撃時加速・被弾時ブレ） | `UpdateIdleSpin()` を既定OFF／削除 |
| ★ `OrbitRingRenderer` | 軌道上の魔法陣リング表示。半径に追従 | `MagicCircle.png` を流用 |
| `CameraAutoZoom`（既存） | 半径→Orthographic Size | 変更なし。`VisibleWorldRect` を外部に公開する程度 |
| ★ `GroundTileGenerator` | L1〜L4 を Tilemap 4枚で描画。スクロール累計距離＋可視範囲から行を追加・削除（無限生成） | `ParallaxLayer` / `BackgroundWidthFitter` の地面部分を置き換え |
| ★ `GroundLayerSet`（SO） | 層ごとのタイル配列、ノイズのスケール・閾値・シード、回転反転の可否 | 後で `ContinentData` から参照 |
| ★ `GroundObjectPlacer` | 木・岩などをノイズ＋最小間隔で配置。スクロールで流し、画面外で回収（プール） | `SideDecorationLayer` を置き換え |
| ★ `GroundObjectSet`（SO） | 物体Prefab・出現率・密度 | |
| ★ `Sprites/Silhouette.shader` | `_Silhouette`(0〜1) で単色化、`_SilhouetteColor`、`_Saturation`、`_Hue`（パレットスワップ用） | 敵・背景・物体で共用 |
| ★ `EnemyVisualController` | シルエット強度、赤い目の光点、表示名、詳細版スプライト差し替え、消滅演出の選択 | `EnemyController` に追加。`Die()` から呼ぶ |
| ★ `EnemyDeathEffect` | 霧散（黒い霧）／倒れる（膝をつく・武器を落とす）の2種 | `HitEffectManager.PlayKillEffect` を置き換え |
| ★ `StoryProgress` | 章、敵ごとの正体解放フラグ、特別な敵の既読 | `EncyclopediaProgress` と同様に `SaveData` へ保存 |
| `EnemyEncyclopediaInfo`（拡張） | 職業、正体テキスト（名前・所属・故郷）、解放開始章、詳細版スプライト、後半ドロップ | |
| ★ `assets/` 前処理 `Tools/*.py` | 白→透過、縮小→ニアレストネイバー整数倍拡大 | Pillow |

### 地面生成の仕様
- タイル 32×32px、PPU=32（1タイル=1ユニット）。Filter Mode = Point、圧縮なし。
- 座標：`worldRow = floor(scrollDistance) + 画面内の行`。ノイズは `(x, worldRow)` でサンプリングするため、スクロールしても配置が連続する。
- L1：全面。差分2枚をハッシュで選択。
- L2：`noiseA` が中程度の帯（既定 0.45〜0.62、スケール0.08）。広めのスケール。
- L3：`noiseB` が高い所（既定 >0.66、スケール0.15）。狭めのスケール。
- L4：ハッシュ値が非常に小さい所だけ（密度 1〜2%）。
- 透過層（L2〜L4）は `Tile.transform` で 90°回転・左右反転をハッシュで付与。
- 遷移タイル（道・水・崖）は将来、専用 Tilemap＋RuleTile で追加する。全面を遷移タイルで網羅する方式は採らない。

### 敵の見た目制御
- 元絵はフルカラー1枚。シェーダーの `_Silhouette` で単色化（1=完全シルエット）。
- 強度の決定順：①詳細版スプライトがあり、正体が解放済み → 詳細版で `_Silhouette=0`；②図鑑ページが解放済み → 0；③それ以外 → 1。
- 目の光点は子SpriteRenderer（加算合成）。`_Silhouette` に合わせてフェードアウトさせる。
- 表示名は、正体が未解放なら「敵影A／脅威」、解放済みなら実名。
- 消滅演出：章が `deathStyleSwitchChapter` 未満なら霧散、以上かつ正体解放済みなら倒れる。

### ストーリーデータ（セーブ）
`SaveData` に追加する（`JsonUtility` で扱えるよう List で持つ）。

```json
{
  "currentChapter": 1,
  "revealedEnemyIds": ["農民"],
  "readIdentityIds": [],
  "specialEncounterSeen": false
}
```

敵ごとの設定は `EnemyEncyclopediaInfo` に持たせる：`job`、`identityName`、`affiliation`、`hometown`、`identityUnlockChapter`、`isSpecialFirstEnemy`、`detailedSprite`、`lateDrops`。

## 作業計画
各ステップごとにコミットする。Unityエディタでの動作確認は開発者が行う。

### フェーズ0：準備
- [x] Git導入（main、LFS）
- [x] 縦画面固定、Yソート（Custom Axis 0,1,0）、仮スプライト生成（`Tools/make_placeholders.py`）
- [x] `Tools/` の前処理スクリプト2本、`Assets/assets/{ground,objects,village,enemies,story_variants}`、取り込み設定の自動化（`Assets/Editor/PixelArtImportPostprocessor.cs`）

> 注意：Yソートは**同じソーティングレイヤー・同じOrder内**でしか効かない。
> 現状は Ground / Enemy / Player / Weapon がレイヤーで分かれているため、木の裏に敵やプレイヤーが隠れる表現をするには、
> フェーズ1-4で「地上物（木・岩）・敵・プレイヤー」を共通のソーティングレイヤー（例：`Actors`）にまとめる必要がある。

### フェーズ1：依頼書 §6 のプロトタイプ
1. [x] `GroundTileGenerator` で L1＋L2 → 確認：スクロールして継ぎ目がない、ズームアウトしても端が切れない
   - 完了（2026-10-13 動作確認済み）：`Scripts/GroundScripts/`、`Editor/GroundSetupMenu.cs`、`StageData.groundLayerSet`。
     層はL1〜L4を汎用配列で持つため、L3/L4は素材とInspectorの数値だけで追加できる
   - L1は大きなシームレス画像を `pixel_snap.py --split 32` で分割し「模様モード」で敷く（本番素材 dirt_a 導入済み）
   - スクロール位置は画面ピクセル単位でスナップ（素材ドット単位だとカクつくため）
   - L2〜L4・地上物の本番素材も導入済み（2026-10-13）。取り込みは `Tools/build_assets.py` のレシピで再現できる
   - 素材は斜め上視点のため、L2/L3は回転なし・左右反転のみ
2. [x] `HoldInputManager` → 確認：長押しで半径・ズーム・タイル範囲が連動する
   - 完了（2026-10-13）：`Scripts/HoldInputManager.cs`。武器（`WeaponBase.HandleRadius`）とチュートリアルが参照
3. [x] 公転武器の改修＋リング＋ホバリング → 確認：自転しない、攻撃時だけ敵を向く
   - 完了（2026-10-13）：`faceOutwardWhenIdle`（OFFで旧来のくるくる回転）、ホバリング、攻撃時の加速（角度の先行をばねで戻すので間隔は崩れない）、被弾時のブレ（`PlayerController.OnDamaged`）、`OrbitRingRenderer`（リングがある時はゴーストパスを出さない）。リングは `RuneGlyphs` のルーン文字帯＋逆回転の内輪＋明滅＋浮かび上がる文字のパーティクル、長押し中は強調
4. [x] `GroundObjectPlacer`（巨木・広葉樹・大岩）＋低彩度 → 確認：キャラの前後関係が正しい
   - 完了（2026-10-13）：`GroundObjectPlacer` / `GroundObjectSet` / `Shaders/SpriteColorAdjust.shader`。地上物は地面のGridの子で一緒に流れ、ソーティングレイヤーは `Enemy`（敵とYソート）。プレイヤーは `Player` レイヤーのままなので常に前面。シーンに配置が無ければ `GroundTileGenerator` が `Resources/GroundData/Objects_Continent01_Forest` で自動追加
5. [x] シルエットシェーダー＋`EnemyVisualController` → 確認：Inspectorで強度0〜1を動かすと色が戻る
   - 完了（2026-10-14）：`Shaders/SpriteColorAdjust.shader` に `_Silhouette` 等を追加、`EnemyVisualController`（EnemyController.Startで自動付与）、共通設定 `Resources/EnemyVisualSettings.asset`（`debugOverride` で全敵の強さを一括確認）。目は本体より sortingOrder+1 なので木の裏でも透けて見える
   - 敵の素材を魔物化デザイン3種に差し替え（2026-10-13〜14）：甲冑＝突撃兵・盾兵・門番（ボスは1.5倍）、魔女＝魔術師、弓使い＝弓兵・遊撃兵。身長31px（以前の敵と同じ大きさ）。縮めて消える目は `pixel_snap.py --accent-dots` で元画像の位置に1ドット描き足す。素材は周りに1ドットの透明な余白（`--pad 1`）と Full Rect メッシュ（外側の輪郭用）。Prefabの本体（Circle）は足元ピボットで、見た目の中心が当たり判定の中心に来るよう下へずらしている
   - 見せ方はC案（2026-10-14 決定）：黒い影だと暗い地面に沈んで判別しにくかったため、元の明暗を紫の濃淡に置き換える単色化＋外側1ドットの赤紫の輪郭（敵ごとに明滅）。絵に描かれた赤い目は `_GlowKeep` で光らせたまま残す
   - 輪郭の色は装備している武器の属性で変える（2026-10-14）：魔法＝蒼、物理＝緑、血＝赤、武器なし＝赤紫。属性の違う武器が複数あれば交互に光る（`EnemyVisualSettings.elementCycleSeconds`）。属性は EnemyWeapon / EnemyMeleeWeapon の `weaponData.element` から出現時に集める
6. [x] 霧散演出 → 確認：撃破時に黒い霧が散る
   - 完了（2026-10-15）：`EnemyDeathEffect`（体・目・武器を「亡骸」へ移して再生）、`MistParticles`（霧の粒・足元の靄）、シェーダーの `_Dissolve`（下からドット単位で崩れる）。
     倒れ方は3種：Mist（霧散＋小さな破片）／Shatter（体全体が塊に割れて飛び散る）／Collapse（大きな塊〔2×3〕に割れ、一瞬震えてから下の段から順に真下へなだれ落ちて積み重なる。重要な敵向け。2026-10-14 に「膝をつく」から変更：他の演出と見た目が揃わず浮いていたため）。
     敵ごとに `EnemyController.deathStyle` で指定（Default なら `EnemyVisualSettings.deathStyle`）。初期値：突撃兵・盾兵＝Shatter、門番＝Collapse、他＝Default。
     破片は敵の絵を横×縦のマス目で切り分けて作るので、どの見た目の敵にも使える
   - 敵の武器の表示（2026-10-14 追加）：敵が装備している武器を、プレイヤーと同じ `WeaponData.weaponSprite` で体の横に浮かべる（魔物化しない、プレイヤーの方を向く）。
     撃破時は地面に落ちて消える。敵の武器データの見た目：敵の弓＝練習の弓、敵の護符＝守りの札、敵の杖＝蒼の魔導書（プレイヤー側に杖の武器データが無いため画像のみ）

### フェーズ2：演出とストーリー
L3・L4／`StoryProgress`と章／正体欄・特別な敵／倒れる演出・詳細版スプライト／ドロップ差し替え／ログ文言／浮遊甲冑／村パーツと廃墟版

### フェーズ3：拡張
`ContinentData` にパレット・`GroundLayerSet`・出現確率を追加、色相シフト、背景の「色を戻す」演出

### 敵の武器・能力を奪う（2026-10-15 決定・実装済み、エディタ確認待ち）
- 奪った物は**ステージ後に受け取る**（ステージ中は演出のみ）。入手の登録は倒した瞬間（`ResultManager.AddDropItem(showBanner:false)`）
- 奪えるかは**確率＋条件**：`WeaponData.stealChance` × `EnemyController.stealChanceMultiplier` ×（同じ属性で止め：`stealSameElementMultiplier`）＋（クリティカルで止め：`stealCriticalBonus`）、上限 `stealMaxChance`。
  止めを刺した属性は `EnemyController.TakeDamage(..., sourceElement)` で受け取る（プレイヤーの近接・遠距離・弾・レーザーから渡す。範囲攻撃・スキルは属性なし）
- 敵の強さは敵用の武器データのまま、奪うと `WeaponData.stealResult`（プレイヤー用の武器）が手に入る。敵の弓→練習の弓、敵の護符→守りの札、敵の杖→蒼の魔導書（新規。跳弾銃の性能を流用）
- 能力（スキル）も `EnemySkillSlot.stealChance` で奪える
- 見せ方：**宝箱は廃止**。持っていた武器は、奪えたかどうかに関係なく**まず地面に落ちる**（2026-10-15 変更）。
  奪えた → 地面に転がって（`stealLandPause` 0.6秒）から、紫の光の粒が集まって武器を包み浮き上がる → 紫がレア度の色に変わる（火花）→
  紫とレア度の色が混ざり合いながらプレイヤーへ吸い寄せられ、届いたら「奪い取った！」（初入手はNEW）。光の柱は廃止（ゲームに合わなかったため）。
  レア度で強さを変える：C・Rはおとなしく、SR以上は粒・火花が増え、SSR以上は光の筋が回り、URは武器から光があふれ続ける（`StolenLoot.Looks`）。
  持っていない物（追加のドロップ：門番の血の大砲など）・能力も、敵の体の位置から出して同じように地面に落とす。
  奪えなかった → 少し震えてから、敵と同じように塊（`weaponShatterGrid` 3×3）に割れ、くすんだ色で飛び散って消える（使えないと分かるように）。
  追加のドロップ（`dropItems/dropSkills`）はアイコンで光って飛ぶ。コインは1枚・小さく・すぐ吸い込まれる
- 門番（ボス）は `stealChanceMultiplier: 3`

### 世界地図と大陸選択（2026-10-14 決定・実装済み、エディタ確認待ち）
- 画面の流れ：ホーム →（前回挑戦したステージを選んだ状態の）ステージ選択 →「世界地図」ボタン／大陸名タップ → 世界地図 → 大陸を決定 → その大陸のステージ選択
- 世界地図（`WorldMapView`、コードで組み立て）：地図を引き気味に拡大（横幅の50%が映る。`WorldMapView.VisibleWidthFraction`）し、選んだ大陸が中央に来るよう地図ごと動く。
  カーソル（金の輪＋▼）が大陸の上を移動。左右の矢印 or 地図タップで選択、選択中を再タップ or「この大陸へ」で決定（ズームインして暗転）
- 大陸は①〜⑫の順に解放（1つ前の大陸の全ステージをクリアで解放）。**未解放の大陸にはカーソルも移動できない**（暗く覆って「未解放」表示）
- 大陸データ：`ContinentData.continentNumber / worldMapPosition / worldMapRadius`。`Resources/StageData/Continent_01〜12_Data`。
  `StageSelectManager.autoLoadContinents` で全大陸を番号順に自動読み込み。世界地図の画像は `Resources/Map/WorldMap.png`
- 地図上の配置：①左下の村 ②左の巨木の森 ③中央左の鉱山 ④左上の雪国 ⑤中央の城の島 ⑥下中央の港町 ⑦右下の砂の島 ⑧右の赤い台地 ⑨右上の雪山と闘技場 ⑩中央上の小島 ⑪上の暗いクレーター ⑫最上部の浮遊島
- 前回挑戦したステージは `SaveData.lastStageName` に保存（再起動後もそのステージから始まる）
- 日本語フォント（DelaGothicOne）は固定の文字セットで、▼◀▶などの記号は入っていない。記号は画像で描くか、＜＞など入っている文字を使う

### 武器の個性（2026-10-17、値はすべて【仮】）
0章・1章のプレイヤー用の近接武器が、みな同じ軌道（半径1.7・楕円0.65）・同じ攻撃の間隔で個性が無く、盾は軌道が極端に小さかったので、差を付けた。
値は `Tools/武器/0章・1章の武器に個性を付ける`（`Assets/Editor/WeaponPersonalityMenu.cs`）で書き込む。
**敵とプレイヤーは同じ武器を使う**：鍬・手斧・門番の槍は、敵（農民・木こり・村の門番）も投げてくる（`Tools/ストーリー/1章の敵を整える`、`Assets/Editor/Chapter1BalanceMenu.cs`）。敵の弾はプレイヤーより遅く、間隔も長い。
**武器を持つ敵は少なくする**（奪える武器があふれていたため）：1章の各ステージで武器を持つ敵は2〜3体だけ。数合わせは武器を持たない「名もなき民」。序盤ほど敵の数も少ない（① 8体 → ⑤ 10体ほど）。

| 武器 | 種類 | 軌道 ふだん→長押し | 回る速さ | 形 | 切り替え(秒) | 攻撃の間隔（放つ+撃った後+構え） | 射程 | Lv1威力 | 弾の回転 |
|---|---|---|---|---|---|---|---|---|---|
| 粗末な弓 | 遠・引き絞る | 1.0→2.4 | 100 | 円 | 0.2 | 0.15+0.25+0.4（速い連射） | 4.5 | 8 | なし |
| 石 | 遠・投げる | 0.9→2.0 | 110 | 円 | 0.2 | 0.2+0.4+0.6 | 3.5 | 5 | 480 |
| 手斧 | 遠・投げる（近接から変更） | 1.1→2.3 | 80 | 楕円0.8・回転15 | 0.35 | 0.25+0.6+0.95 | 4.0 | 13 | 900 |
| 鍬 | 遠・投げる（近接から変更） | 1.3→2.6 | 50 | 円 | 0.7（ゆったり） | 0.45+1.0+1.75（遅いが重い） | 4.5 | 22 | 600 |
| 木の枝 | 近・振り抜き | 1.3→0.6 | 120 | 円 | 0.15 | 0.1+0.5+0.9 | 2.0 | 6 | － |
| 粗末な槍 | 近・突き（0章の遠近の説明のため近接のまま） | 2.1→1.0 | 45 | 楕円0.85・回転6 | 0.45 | 0.1+1.0+1.7 | 3.0 | 12 | － |
| 門番の槍 | 遠・投げる（近接から変更） | 1.4→2.8 | 50 | 楕円0.9・回転4 | 0.55 | 0.25+0.9+1.4（いちばん遠く重い） | 5.5 | 17 | なし（穂先が前） |
| 熊手 | 近・突き | 2.0→0.9 | 60 | 平たい楕円0.55・回転20（掃く） | 0.4 | 0.1+0.8+1.4、2連 | 2.6 | 11 | － |
| 草刈り鎌 | 近・振り抜き | 1.5→0.7 | 150（最速） | 円 | 0.12（一瞬） | 0.08+0.35+0.6、2連 | 2.0 | 7 | － |
| 村長の木剣 | 近・振り抜き | 1.8→0.8 | 75 | 楕円0.75・回転30（花びら） | 0.3 | 0.1+0.7+1.2、2連 | 2.5 | 14 | － |
| 粗末な木の盾 | 防 | 1.2→0.8（以前 0.7→0.35） | 120 | 楕円0.8・回転40 | 0.25 | － | － | － | － |

- 軌道を回る武器は、全体を 1.4 倍の大きさで表示する（`WeaponBase.SizeMultiplier`）。投げた武器の弾も同じ大きさ。
  茶色い地面で見分けやすいよう、白っぽい縁取りと足元の暗いかげを付ける（`WeaponOutline`）。
- 新しい設定：`WeaponData.projectileSpinSpeed`（弾が回る速さ。0なら進む方向を向く）、`WeaponData.radiusChangeTime`（長押しで軌道が切り替わる時間。軽い物は素早く、重い物はゆったり）。
- 軌道の大きさの変わり方（2026-10-19）：ゆっくり動き出して加速 → 手前から減速 → ゆっくり止まる（5次の曲線。速さも加速も0から始まり0で終わる）。かかる時間は `radiusChangeTime ×（1＋radiusEaseExtra 1.1）`（0.3なら約0.63秒）で、いちばん速い時はほぼ武器ごとの速さ。途中で離す・押し直すと、今の勢いから曲線を作り直して向きを変える（`WeaponBase.MoveRadius`）。魔法陣の回転・光は、この速さに合わせて強くなる
  近接武器は長押しで軌道が**縮む**（プレイヤーの近くを守る）、遠距離武器は**広がる**。これは以前からの仕様
- 魔法陣（`OrbitRingRenderer`）：武器の属性の色を暗くし、全体を半透明にした（`darken`・`opacity`）。文字の帯・内側の輪の流れを速くし、帯の内側をルーン文字の目印が回る（魔法陣からはみ出さない）。止まっている時も、光の筋・帯の呼吸・目印のまたたき・波紋で動く。長押しで軌道が変わる時は、行き先に薄い輪が先に出て、内側の輪が遅れて付いてくる。変わる速さに応じて目印が高速で回り（その場でも回る）、帯が光り、文字が湧く。

## 並行して行う整理
`Debug.Log` と `FindObjectOfType` の削減、`AccessoryEffectManager..cs` などファイル名の修正、`SampleScene` の要否確認
