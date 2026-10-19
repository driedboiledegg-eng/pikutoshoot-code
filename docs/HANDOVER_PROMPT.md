# 引き継ぎ用プロンプト（2026-10-17 時点・Mac への移行と iOS 実機テストを反映）

> 新しいAIセッションの最初に、このファイルを丸ごと渡してください。
> 「このプロジェクトの作業を引き継いでください。まず CLAUDE.md・docs/STORY_IMPL.md・このファイルを読んでから、現在地を要約して、次に何をするか提案してください。」

---

## 1. あなたの役割と、開発者との約束

- あなたは Unity 製のスマホ向けサバイバー系シューティング「pikutoshoot」の開発を手伝う。開発者は1人。
- **回答はすべて日本語**。専門用語は避け、平易に説明する。開発者がデザイン・方針を決め、あなたが実装する。
- **Unityエディタの操作・動作確認は開発者が行う**。コードを変えたら、毎回「Unityでの確認手順」（メニューの実行・遊んで見る点）を番号付きで添える。
- 仕様が決まっていない所は、勝手に決めずに【仮】と書いて進めるか、選択肢と推奨を示して質問する。大きな方針（デザイン・ゲームの流れ）は必ず確認する。
- 1つの作業が終わるたびに **コミットして `git push`**（リモート `origin`＝GitHub 非公開 `driedboiledegg-eng/pikutoshoot`）。コミットの名前・メールはリポジトリ設定（`driedboiledegg-eng` / GitHub の noreply）を使い、**個人のメールアドレスを履歴に入れない**。ローカルのタグ `backup/before-email-rewrite` は個人アドレスを含むので絶対に push しない。
- 開発者が手元で確認用に変えている設定（例：`Assets/Resources/StorySettings.asset` の Debug 系のスイッチ）は、勝手にコミットしない。
- コミットメッセージの末尾には指示された共著者表記を付ける。

### 作業のコツ（過去にはまった点）
- **C# をスクリプト（sed / Python）で書き換えたら、改行入りの文字列リテラル（CS1010）が混ざっていないか必ず検査**してからコミットする（Python の `"\\n"` の書き方を間違えると、本物の改行が入る）。前のセッションでは検査用の小さなスクリプトを用意していた（文字列の中に改行が無いかを行単位で調べる）。無ければ作り直す。
- 複雑な置換は heredoc ではなく、作業用フォルダに Python ファイルを書いてから実行する。`newline="\n"` で書き出す。置換は「対象がちょうど1回出てくるか」を assert してから行う。
- Windows では Python は `py -3`。GitHub CLI は `C:\Program Files\GitHub CLI\gh.exe`。Mac に移る場合は `python3`、Pillow・NumPy・SciPy が必要。
- 画像は Git LFS で管理（`*.png` `*.ttf` など）。
- 新しい MonoBehaviour は **クラス名と同じ名前の1ファイルに1つ**（AddComponent するため）。
- Unity は **2023.2.19f1**。TextMeshPro は ugui に同梱。
- **描画の層（Sorting Layer）をコードで決める時は、必ず `RenderLayers.Set(renderer, "Effect")` を使う**。`renderer.sortingLayerName = ...` / `sortingLayerID = ...` は書かない。
  iOS の実機のビルドでは、レンダラーの層をコードで変えても Default のままになる（エディタ・プレハブで決めた層・SortingGroup は効く）。
  `RenderLayers` は、効かない時に `SortingLayerFallback`（SortingGroup）で層と順番を決める。別のレンダラーと同じ層にする時は `RenderLayers.Set(copy, RenderLayers.Get(source))`。
- **コードで `Shader.Find` するシェーダーを足したら、`Assets/Editor/AlwaysIncludedShaders.cs` の一覧にも足す**（ビルドに入らず実機で消える）。ビルドの前に自動で Always Included Shaders へ入る。
- **新しい画像は、`.png` と `.meta` を必ず一緒にコミットする**。`.meta` が無いと、別の PC で取り込んだ時にドット絵用の設定が付かず、セットアップのメニューが「画像が見つかりません」になる。
- エディタ（1080×1920）と実機（iPhone 15 は縦長、UI の横幅は 1000 ちょうど）で見え方が違う。UI は Canvas Scaler の **Expand**、カメラは横幅をそろえる（`CameraAutoZoom.AspectScale`）。列の数が決まったカードの並びは `GridFitWidth` で縮めて収める。画面上の切り欠きは `Screen.safeArea` で避ける（ホームの上の帯）。
- 実機だけで起きる不具合は、Mac から `xcrun devicectl device process launch --console --terminate-existing --device <UDID> com.driedboiledegg.pikutoshoot` でアプリを起動すると、`Debug.Log` を Mac で受け取れる（`DEVELOPER_DIR=/Applications/Xcode.app/Contents/Developer` を付ける）。

---

## 2. 必ず読む資料
| ファイル | 内容 |
|---|---|
| `CLAUDE.md` | プロジェクトの約束（上の内容の元） |
| `PROJECT_CONTEXT_PROMPT.md` | プロジェクトの全体像と規約 |
| `docs/DESIGN.md` | 地面タイル・敵の魔物化など、フェーズ0〜1の移行設計と作業計画 |
| `docs/story_spec.md` | 物語と見せ方の仕様（開発者が書いた原典） |
| `docs/STORY_IMPL.md` | 物語の実装仕様。**決定事項・実装メモ・未決事項（§12）はここに追記していく**。最新の状態はここが正 |
| `Tools/README.md` | 素材の取り込み手順（マゼンタ背景の生成画像 → ドット絵へ） |

---

## 3. ゲームと物語の要点
- 縦画面。プレイヤー（魔王）は画面下で動かず、地面が自動でスクロールする。武器が公転軌道を回って自動で攻撃し、長押しで軌道が広がる。スキルはカードを選んで画面をタップ。
- 敵の武器・スキルを**奪う**のが中心の体験（倒すと確率で奪える。光って飛んできて、ステージ後に受け取る）。
- 物語：封印から目覚めた魔王の視点。敵は「魔物」に見えているが、実は人間（村人など）。**9章で知覚が崩れ、正体が見える**のが転換点。
  - 魔物化フィルター（紫の濃淡＋外側の輪郭＋赤い目）、知覚ログ（無機質な文言）、図鑑Lv・文字化けと黒塗りのメモ、などで表現する。
  - 章＝大陸番号。0章はチュートリアル、1章は「深い森と小さな村（勇者の家系の村）」。

---

## 4. 現在の進捗

### 完了・開発者が確認済み
- **フェーズ0〜1（docs/DESIGN.md）**：タイル地面の自動生成（L1〜L4）、地上物、長押し入力、公転武器の演出、敵の魔物化フィルター、撃破演出（霧散・砕ける・崩れ落ちる）、敵の武器を体の横に浮かべる、奪取の演出、世界地図。
- **物語 S1〜S3（docs/STORY_IMPL.md §11）**：物語の土台（`StoryProgress`・`EnemyProfile`・図鑑Lv・メモ）、知覚の状態と見え方の連動、戦闘中の画面（知覚ログ・本能の囁き・操作ヒント・敵のタップ詳細＋スロー・断末魔）。
- **0章（S4の大部分）**：3ステージ＋ホームの案内まで。
  - プロローグ（村に伝わるおとぎ話、`PrologueView`）→ ①封印跡（目の前の敵を、拾った武器が自動で倒す → 撃退で地面が流れ出す → 長押しの案内 → 弓の見回り兵が撃ってきたらスローで「タップして持ち物を確認」→ 何もない所をタップで閉じる）。
  - ホームで奪った武器を装備する案内（`HomeTutorial`：開く→外す→装備→閉じる→出発）。
  - ②（遠近の違い・回復スキルの案内）→ ③岸辺（敵の盾・自分の盾で防御の説明カード、スキルを必ず落とすボス）。
  - 0章を終えて初めてホームに来た時の案内（`HomeIntro`）。
  - 台本の詳細：`docs/STORY_IMPL.md` の「0章のチュートリアルの台本」。
- **戦闘の手触り**：武器の攻撃の動き（近接＝振り抜き・突き・叩きつけ・押し出し、遠距離＝引き絞る・投げる・念じる・反動。`WeaponData.meleeMotion / rangedMotion`、動きは `MeleeMotionRunner` で敵と共通）、当たりの演出（`MeleeImpactEffect`：斬った火花・弾いた光）、ヒットストップ・敵ののけぞり・会心で画面の揺れ。
- **敵の近接攻撃**：体ごと踏み込み、武器は体の近くで振る。届かない分は斬撃の波（`SlashWave`）。盾の防御はその場で構える。
- **敵の見た目の差別化（試作）**：クラスごとの色味（D灰紫〜S深紅）、持ち物の光を本当の色で残す（`名前_keep.png`、R＝残す・G＝光らせる）。
- **フォント**：DotGothic16（`Tools/フォント/DotGothic16 に差し替え`）。ライセンス文 OFL.txt を `Assets/Fonts/` に置く必要あり（公開前の確認事項）。
  `Assets/Resources/Fonts/DotGothic16-Regular SDF.asset` は、遊ぶたびに使った文字が書き足されて変わるので、普段はコミットしない。
- **iOS の実機テスト（2026-10-17、iPhone 15・iOS 27）**：起動・表示・エフェクトまで確認済み。
  - `Assets/Editor/IosBuildPostprocess.cs`：新しい macOS で IL2CPP の準備スクリプト（`ln -sF`）が失敗するのを直す／Info.plist にシーン（UIScene）の設定を足す。
  - `Assets/Plugins/iOS/UnitySceneSupport.mm`：iOS 27 で起動直後に落ちる問題の応急処置（UIScene 対応）。**Unity をシーン対応の版（Unity 6 の新しい版）に上げたら、この2つのシーン関係の処理は消す**。
  - Bundle Identifier `com.driedboiledegg.pikutoshoot`、対応 iOS 15.0、自動署名（Team は Xcode で Personal Team を選ぶ）。
  - 手順：Unity で Build（出力先はプロジェクトの外、例 `~/Unity build`、2回目からは Replace）→ Xcode で ▶。
- **設定画面**（ホームの上の帯の「設定」、`SettingsPanel`）：BGM・効果音の音量、フレームレート（30／60、既定 60）、画面の揺れ、一番下に「データを削除」（`GameDataReset`。テスト用に最初から遊べる）。設定は `GameSettings`（PlayerPrefs）。

### 作ったが、開発者の確認がまだ／途中のもの
- **1章は12ステージで作り直す（2026-10-18 決定）**。構成・必要な素材・足りない素材は `docs/CHAPTER1_ASSETS.md`。以下は以前の5ステージ版（仮）の内容：
- 1章（以前の5ステージ版）：`Tools/ストーリー/1章を作成（敵・武器・ステージ）`。
  - ①森の入口 ②石橋の関 ③大門〔村の門番・B〕 ④村の広場〔村長・B〕 ⑤森の奥〔魔族の動物使い・A〕。
  - 敵：農民（鍬）・草刈り（鎌）・牧夫（熊手）・木こり（手斧）・占い師（ファイヤーボール）・聖職者（ヒール）・村の門番（槍）・村長（木剣）・動物使い（狼を呼ぶ・黒塗りの立ち絵）。
  - **デザイン・性能・Waveはすべて仮**。開発者は「1章が完成したら敵と武器のデザインを見直す」と言っている。
- 直近の修正（確認待ち）：敵のスキルにプレイヤーと同じ発動の演出（`EnemySkillSlot.visualSkillPrefab`）、敵が呼んだペットを武器が攻撃、ファイヤーボールを一回り小さく、敵のスキルの使う間隔（`cooldownOverride / activationRate / firstUseDelay`）、ステージ選択の一覧のスクロール修正、斬撃の波のエラー修正。
- 1章のデータ（敵の Prefab・武器・5ステージ）は、Mac でメニューから作り直してコミット済み。

---

## 5. これからやること（優先順の目安）

1. **1章の仕上げ**
   - 村の門番・村長のスキル、動物使いの武器・スキル・**アクセサリ**を決める（敵にアクセサリを持たせる仕組みはまだ無い → 作る）。
   - 門番の槍・村長の木剣の性能を決める。Waveと強さの調整。
   - 「村長の息子（勇者の子孫）を1章で一度だけ見せる」の見せ方（`docs/STORY_IMPL.md` §8、未決）。
   - 1章が完成したら、敵・武器のデザインを見直す（開発者が素材を作り直す。素材生成用のプロンプトは「共通の指示」＋キャラごとの指示の形で用意してきた。マゼンタ #FF00FF 背景、武器は持たせない、黒く塗りつぶしても職業がわかるシルエット）。
2. **0章の残り**：①と③の締めの演出、ラストの遠くの灯り（数・配置）、チュートリアルの文字の背景（開発者が素材を作る）、プロローグ・案内文の文面の確定（今は仮）。
3. **S5**：ボス前の会話（A・Sクラス、初回のみ）、遺品（ドロップ・図鑑の遺品タブ・キャラごとの物語の解放）。
4. **2章**：魔法を使う敵が出る章。**属性の相性の説明はここで行う**（0章では扱わない決定）。
5. **S6**：予兆（7〜8章）、9章の転換演出、9章の後の0章の再入場。**S7**：11・12章、人間視点モード。
6. 整理：`docs/DESIGN.md` のチェックリストを最新に、`Debug.Log` の削減、図鑑のアイコンをクラスごとの色味に合わせる。

### 未決事項（`docs/STORY_IMPL.md` §12 より、主なもの）
- Q4 崩壊後の「脅威」表記をどう変えるか／Q5 2章以降のステージ数とボスの置き場所／Q6 Dクラスは何も落とさないか（仮：ゴールドのみ）／Q7 断末魔が開く章（仮：5章）／Q10 文章で「…」を使うか／Q11・Q12 遺品まわり。

---

## 6. 主な仕組みとファイル（探す時の手がかり）
| 用途 | ファイル |
|---|---|
| 物語の状態・章・フラグ | `Assets/Scripts/StoryScripts/StoryProgress.cs`、`StorySettings.cs`（確認用：`debugOverride`・`debugPlayChapter0`・`debugPlayHomeIntro`） |
| 0章の入口・進行役 | `StoryScripts/Chapter0.cs`、`Chapter0Tutorial.cs`、`HomeTutorial.cs`、`HomeIntro.cs`、`PrologueView.cs`、`TutorialHold.cs`（地面・出現を止める＋`BattleEvents`） |
| 戦闘中の文字・ヒント | `StoryScripts/StoryUI.cs`（ログ・囁き・ヒント・案内文・説明カード・暗転）、`HintHandle.cs`、`UIHighlight.cs`、`TutorialHighlight.cs`、`EnemyTapDetail.cs` |
| 0章・1章のデータ作成メニュー | `Assets/Editor/Chapter0SetupMenu.cs`、`Chapter1SetupMenu.cs`、`GroundSetupMenu.cs`、`FontSetupMenu.cs`、`StorySettingsMenu.cs`（セーブ削除もここ） |
| 武器 | `WeaponData.cs`、`WeaponBase.cs`、`MeleeWeapon.cs`、`WeaponScripts/RangedWeapon.cs`、`MeleeMotionRunner.cs`、`MeleeImpactEffect.cs`、`WeaponSlotManager.cs`（`AddWeaponNow`、`maxWeaponsInBattle`） |
| 敵 | `EnemyController.cs`、`EnemyVisualController.cs`・`EnemyVisualSettings.cs`（見た目・クラスの色味・近接攻撃の踏み込み）、`EnemyMeleeWeapon.cs`、`EnemyWeapon.cs`、`EnemySkillController.cs`、`SlashWave.cs`、`Shaders/SpriteColorAdjust.shader` |
| 素材の取り込み | `Tools/build_assets.py`（レシピ）、`Tools/pixel_snap.py`、`Tools/remove_bg.py`、`Assets/Editor/PixelArtImportPostprocessor.cs` |

---

## 7. 作業の環境（2026-10-17 に Mac へ移行済み）
- **今は Mac で作業している**（`~/Projects/pikutoshoot`）。GitHub から clone し、Unity 2023.2.19f1（iOS Build Support 入り）・Xcode で開発・実機テストしている。
  Mac では、このリポジトリだけにコミット用の名前・メール（noreply）を設定済み。Python の道具は `python3`（Pillow・NumPy・SciPy は入れ済み）。
- Windows の PC には、push していない古い変更（1章のデータ・画像の `.meta` など）が残っている可能性がある。**Windows で作業を再開する時は、手元の変更を捨ててから `git pull` する**（そのまま push すると、画像の GUID が衝突する）。
