# Windows の Unity で開く手順

2026-11-16：Mac で作った物（.meta・メニューで作った Prefab やデータ）を全部 GitHub に入れた。
Windows では **新しく clone した物** を開く（前に Windows にあった古いフォルダは使わない。GUID が違う .meta が残っていて、参照が切れる）。

## 1. 入れておく物
- Unity Hub と **Unity 2023.2.19f1**（`ProjectSettings/ProjectVersion.txt` と同じ版。違う版で開かない）
- Git for Windows と **Git LFS**（画像と音は LFS に入っている。Git for Windows に付いてくる）
- GitHub CLI（`C:\Program Files\GitHub CLI\gh.exe`）。`gh auth login` でログインしておく

## 2. 取ってくる
PowerShell で：

```
git lfs install
git config --global core.longpaths true
git clone https://github.com/driedboiledegg-eng/pikutoshoot.git
cd pikutoshoot
git lfs pull
git config user.name "driedboiledegg-eng"
git config user.email "342788794+driedboiledegg-eng@users.noreply.github.com"
```

- 名前とメールはこのフォルダだけの設定にする（個人のメールアドレスを履歴に入れない）。
- 画像が小さなテキスト（`version https://git-lfs...`）のままなら LFS が効いていない。`git lfs pull` をやり直す。

## 3. Unity で開く
1. Unity Hub →「Add」→ clone した `pikutoshoot` フォルダ → 2023.2.19f1 で開く。
2. 最初は取り込みに時間がかかる（`Library` を作る。10〜30 分くらい）。
3. 開いたら Console に赤いエラーが無いことを見る。
4. `Assets/Resources/Scenes/Title.unity` を開いて再生する（ほかに `Home.unity`・`main.unity`）。

セットアップのメニュー（「◯章のセットアップ」「スキルを作って敵に持たせる」など）は **やり直さなくてよい**。作った結果が GitHub に入っている。
数値やコードを変えた後だけ、その章のメニューをやり直す（今までと同じ）。

## 4. 開いた後に出るかもしれない物
- `Assets/Effects/Barrier.meta` が消える（中身の無いフォルダの .meta。消えてよい。そのままコミットしてよい）。
- TextMeshPro のフォント（`Assets/Resources/Fonts/DotGothic16-Regular SDF.asset`）が変わったと出る（文字を足した時に Unity が書き換える。今まで通りコミットしない）。
- 画面のボケ・絵が出ない：その画像の .meta が既定のままになっている。「Tools/ドット絵の取り込み設定を再適用」を押す。

## 5. これからの決まり（Mac と Windows の両方で使うため）
- 新しいファイルを作ったら、**.meta も一緒にコミットする**（スクリプト・画像・フォルダ全部）。
- メニューで作り直した Prefab・データも、その作業のコミットに入れる。
- 入れない物：`-h`、`ば.zip`、`ば.app`、`ProjectSettings/BurstAotSettings_*.json`、フォントの SDF、手元で確認用に変えた `StorySettings.asset` の Debug のスイッチ、鍵やパスワード。
- 片方で作業する前に `git pull`、終わったら `git push`。両方で同時に同じ Prefab・シーンを触らない（混ぜられない）。
- Python の道具（`Tools/*.py`）は Windows では `python3` の代わりに `python`（または `py -3`）で動かす。
- スマホ向けのビルド：iOS は Mac だけ。Windows では Android と Windows 向けだけ作れる。
