# 武器の振り方・撃ち方の作り直しで足す絵（2026-12-08）

`docs/WEAPON_MOTION_PLAN.md` の動きを作るのに、今の絵では足りない物だけ。**コードで描ける物（弦・縄・土煙・光・残像・影）は作らない。**
`Tools/generate_art.py docs/WEAPON_MOTION_PROMPTS.md --list` で何が作られるか見られる（まだ無い絵だけ作る）。本番は `--quality high`。作風は `docs/ART_STYLE.md`（`<作風>` が共通の書き出しに置き換わり、`見本：` の絵を一緒に渡す）。作ってから `Tools/cut_weapon_sheets.py` と同じ手順で升ごとに切り出し、`Assets/assets/weapons/v2/` に置く。

> ★ 2026-12-08 取り込んだ：全部（粗末な弓と矢・狩猟弓の矢・鴉の羽根 2 コマ・ページ 2 コマ）。羽根の 2 コマ目（`ch1_beast_feather_f2`）はまだ使っていない（飛ぶ間に羽ばたかせるなら使う）。

## 足す絵と理由
| 名前 | 何に使う | 理由 |
|---|---|---|
| `ch0_crude_bow_v2` 升1 | 粗末な弓：弦の無い弓の本体 | 引き絞る動きで、弦をコードで描いて引くため（今の絵は弦が斜めに描き込まれていて消せない） |
| `ch0_crude_bow_v2` 升2 | 粗末な弓の矢 | 今の矢（練習の弓の矢）が世界観に合わない。素人の手作りの矢 |
| `ch1_hunting_arrow_v3` | 狩猟弓の矢 | 今の矢は紺色の細い軸で見えにくく、世界観にも合わない。太めで、羽と矢じりがはっきりした狩りの矢 |
| `ch1_beast_feather` 升1・2 | 獣使いの手引書の弾（鴉の黒い羽根）2 コマ | 今の弾（緑の小さな点・枯葉）は何か分からない。手引書の弾は物理なので、刃のように硬い鴉の黒羽根にする（獣使いが従える鴉・「黒羽の群れ」とつながる。2026-12-08 開発者が選んだ） |
| `ch1_beast_book_pages` 升1・2 | 手引書のページがめくれる途中 2 コマ | 撃つ時に本がぱらぱらめくれる動き（閉じた本・開いた本の間に入れる）。無くても動きは作れる（その時は開いた本を揺らすだけ） |

コードで済ませる物（絵は作らない）：
- 狩猟弓の弦：今の絵から弦の列だけ消した `ch1_hunting_bow_nostring.png`（2026-12-08。生成していない）を使い、弦は線で描く
- 漁師の銛の縄：今ある `ch1_fisher_harpoon_rope`
- 鍬の土・投石器のばね・盾の構え・鎌の残像・斧の回転の残像：光と粒とコードの動き
- 飛んでいる斧・槍・銛・熊手が見にくい：縁取りの光・残像の筋・地面の影・飛ぶ間だけ少し大きく（コード）

## 武器のシート
見本：ArtSource/raw/weapons/hand_axe.png, ArtSource/raw/weapons/v2/ch1_old_wooden_sword.png, ArtSource/raw/weapons/v2/ch1_beast_tamer_book.png
→ `ArtSource/raw/weapons/v2/<名前>.png`
```
<作風>
```
1. `ch0_crude_bow_v2`：2 cells. Cell 1: a crude self-made bow cut from a single bent tree branch, bark still on in patches, a lumpy knot in the middle wrapped with a rag as a grip, uneven thickness, drawn upright and curved like a ")" — IMPORTANT: draw the bow WITHOUT any bowstring, only the bare wooden bow, the two tips have small carved notches where a string would tie. Cell 2: a crude homemade arrow (projectile), a straight thin stick with bark scraped off, a sharpened grey flint stone tip tied on with twine, two scruffy brown feathers tied at the back, drawn upright with the tip up, clearly readable shape (wide enough to see).
2. `ch1_hunting_arrow_v3`：1 cell. Cell 1: a hunter's arrow (projectile), drawn upright with the tip up: a straight pale ash-wood shaft a little thicker than usual so it reads at small size, a leaf-shaped dark iron broadhead with a bright edge, a band of red-brown twine binding below the head, three long grey-and-white barred feathers at the back with a cream nock. Clear silhouette, high contrast against dark ground.
3. `ch1_beast_feather`：2 cells. A physical projectile flying to the RIGHT, shot from a beast tamer's handbook. Cell 1: a single stiff black crow feather hardened like a blade, glossy blue-black vanes with a sharp bone-white quill tip pointing to the right, a few frayed barbs at the back. Cell 2: the same feather slightly tilted with its back barbs fluttering (second animation frame). Rigid, not fluffy, clear silhouette with a light edge so it reads on dark ground. Same size in both cells.
4. `ch1_beast_book_pages`：2 cells. The same worn green leather handbook as the game's beast tamer book (green cover with a leaf emblem and a leather strap), seen from the front. Cell 1: the book half open with a stack of yellowed pages fanning and flipping from right to left, a faint smoky green glow between the pages. Cell 2: the book almost fully open with a few pages still standing up in mid-flip, the green glow stronger and rising. Same size as each other.
