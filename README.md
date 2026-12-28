# pikutoshoot

縦持ちスマホ向けの、ドット絵のサバイバー系シューティング（Unity 2023.2 / C#）。個人で企画・プログラム・絵の仕組み・曲づくりの道具まで作っています。

> A vertical mobile survivor-style shooter in pixel art, built solo in Unity (C#). This repository is a **code-only showcase**: scripts, editor tools, Python tools and design documents with their full commit history. Art, sound and fonts are not included, so the project does not open as a playable game.

![画面](readme/screens.png)

## どんなゲームか
- 自機（封印から覚めた魔王）のまわりを、装備した武器が**それぞれ公転**し、近づく敵を自動で攻撃する。自機は動かない。プレイヤーは武器とスキルの組み合わせ、スキルを使う時と狙う相手を考える
- 敵を倒すと、その敵が持っていた**武器やスキルを奪える**。武器は攻／防・近接／遠距離／光線・物理／魔法／血の組み合わせで、1 本ずつ個性がある
- 0 章＋12 章、1 章に 12 ステージ。ボスごとに登場の芝居・専用の動き・段階・倒れる芝居がある
- 物語の核：画面に来る敵は、実は人間（勇者の側）。演出の変化と任意の物語で気づかせる

![ボス戦（3 章のボス）](readme/boss.png)

## 規模（2026-12-27 時点）
| | |
|---|---|
| 期間 | 2026-10-10 〜（約 2.5 か月・ほぼ毎日） |
| コミット | 約 1,700（このリポジトリに残っているのはコード・道具・文書に触れた物） |
| C# | 727 ファイル・約 15.5 万行（`Assets/Scripts`・`Assets/Editor`） |
| Python の道具 | 104 ファイル・約 4.4 万行（`Tools`） |
| 設計の文書 | 約 140（`docs`） |

## 技術の見どころ
| 何を | どこを見ると分かるか |
|---|---|
| **敵をコードで描く**：衣装の絵を元に、体・頭・腕を部品として描き、決めの形の間を滑らかにつなぐ。同じ姿勢の絵は仲間と共有し、出る敵のよく使う姿勢を先に描いてコマ落ちを防ぐ | `Assets/Scripts/Battle/Enemy/CodeFigure.cs`・`CodeFigureCache.cs`・`ArcherFigure.cs` |
| **ボスの動きと演出**：1 体ずつ違う戦闘中の動き（partial class で分けた状態機械）、登場の芝居、崩し（隙で溜まるゲージ）、HP の段階、倒れる芝居 | `Battle/Enemy/BossMovement*.cs`・`BossEntranceAct.cs`・`BossBreak.cs`・`EnemyDeathEffect.cs` |
| **武器の公転と狙い**：武器ごとの軌道・狙う相手の決まり・弾どうしの打ち消し・奪う確率 | `Battle/Weapons/WeaponBase.cs`・`WeaponTargeting.cs`・`Data/WeaponData.cs` |
| **スキルと魔法陣**：ため→開始→効き目→終わりの共通の流れ、組み上がる魔法陣、ダメージ・状態・回復は共通の入口を通す | `Battle/Skills/`・`docs/SKILL_FX_PLAN.md`・`docs/MAGIC_CIRCLE_PLAN.md` |
| **UI を素材なしでコードだけで描く**：ドットの枠・ボタン・アイコン・演出の部品 | `Assets/Scripts/UI/Common/Pix.cs`・`PixIcons.cs`・`UiFx.cs`・`UI/Home/HomeKit.cs` |
| **エディタ拡張でデータを作る**：章ごとの敵・武器・ステージをメニュー 1 つで作り直す | `Assets/Editor/Chapter*SetupMenu.cs`・`ChapterKit.cs` |
| **Python の道具**：ゲームのデータから一覧の文書を書き出す（名前の正本・敵と武器の役割）、生成した絵の色合わせと外れ探し、背景の書き出し、曲と効果音を合成で作る | `Tools/list_*.py`・`normalize_art.py`・`audit_art.py`・`Tools/scenery/`・`Tools/audio/` |
| **設計の文書**：決めたこととその理由を残してから作る | `docs/DESIGN.md`（作業のチェックリスト）・`docs/BOSS_ACTS_PLAN.md`・`docs/VISUAL_REBOOT_PLAN.md` など |

## このリポジトリについて
- 本体のリポジトリ（非公開）から、コード・道具・文書だけを履歴ごと抜き出した物です。絵・音・フォントは入っていません
- 文書とコメントは日本語です
- AI（Claude Code）と一緒に開発しています。企画・仕様・見た目の判断は自分で行い、実装と検証を AI と分担しています
