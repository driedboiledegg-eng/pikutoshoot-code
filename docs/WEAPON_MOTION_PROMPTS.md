# 武器の振り方・撃ち方の作り直しで足す絵（2026-12-08）

`docs/WEAPON_MOTION_PLAN.md` の動きを作るのに、今の絵では足りない物だけ。**コードで描ける物（弦・縄・土煙・光・残像・影）は作らない。**
`Tools/generate_art.py docs/WEAPON_MOTION_PROMPTS.md --list` で何が作られるか見られる（まだ無い絵だけ作る）。作ってから `Tools/cut_weapon_sheets.py` と同じ手順で升ごとに切り出し、`Assets/assets/weapons/v2/` に置く。

## 足す絵と理由
| 名前 | 何に使う | 理由 |
|---|---|---|
| `ch0_crude_bow_v2` 升1 | 粗末な弓：弦の無い弓の本体 | 引き絞る動きで、弦をコードで描いて引くため（今の絵は弦が斜めに描き込まれていて消せない） |
| `ch0_crude_bow_v2` 升2 | 粗末な弓の矢 | 今の矢（練習の弓の矢）が世界観に合わない。素人の手作りの矢 |
| `ch1_hunting_arrow_v3` | 狩猟弓の矢 | 今の矢は紺色の細い軸で見えにくく、世界観にも合わない。太めで、羽と矢じりがはっきりした狩りの矢 |
| `ch1_beast_spirit` 升1・2 | 獣使いの手引書の弾（獣の霊）2 コマ | 今の弾（緑の小さな点）は何か分からない。本から飛び出す「緑の煙の狼の頭」にして、獣使いの武器だと分かるように |
| `ch1_beast_book_pages` 升1・2 | 手引書のページがめくれる途中 2 コマ | 撃つ時に本がぱらぱらめくれる動き（閉じた本・開いた本の間に入れる）。無くても動きは作れる（その時は開いた本を揺らすだけ） |

コードで済ませる物（絵は作らない）：
- 狩猟弓の弦：今の絵から弦の列だけ消した `ch1_hunting_bow_nostring.png`（2026-12-08。生成していない）を使い、弦は線で描く
- 漁師の銛の縄：今ある `ch1_fisher_harpoon_rope`
- 鍬の土・投石器のばね・盾の構え・鎌の残像・斧の回転の残像：光と粒とコードの動き
- 飛んでいる斧・槍・銛・熊手が見にくい：縁取りの光・残像の筋・地面の影・飛ぶ間だけ少し大きく（コード）

## 武器のシート
→ `ArtSource/raw/weapons/v2/<名前>.png`
```
Pixel art weapon sprite sheet on a flat magenta (#FF00FF) background. Style reference: rustic hand-crafted medieval gear in rich, densely detailed 16-bit pixel art, like the old weapons of this game (a plank shield bound with rope, a knotted branch hand axe, a cracked carved wooden sword): every surface is textured pixel by pixel (visible wood grain and knots, cracks and chips, rope and cloth wrappings with frayed ends, hammer marks and rust on iron), a thick dark 1-pixel outline, strong light from the top-left with deep shadows, a limited warm palette (old wood browns, dull iron grey, twine, leather, bone), realistic rugged proportions. NO cartoon shine, NO sparkles, NO stars, NO bright saturated colors, NO smooth rounded toy shapes; any magic glow is faint and smoky. No text, no hands, no characters. The sheet is ONE horizontal row of equal square cells with wide magenta gaps so nothing touches; each cell holds exactly one sprite centered, and each sprite fills most of its cell height so it can carry detail. Long weapons are drawn upright (tip up). Keep every sprite in the same style, palette and light direction so they match in game. Draw the cells in this exact order:
```
1. `ch0_crude_bow_v2`：2 cells. Cell 1: a crude self-made bow cut from a single bent tree branch, bark still on in patches, a lumpy knot in the middle wrapped with a rag as a grip, uneven thickness, drawn upright and curved like a ")" — IMPORTANT: draw the bow WITHOUT any bowstring, only the bare wooden bow, the two tips have small carved notches where a string would tie. Cell 2: a crude homemade arrow (projectile), a straight thin stick with bark scraped off, a sharpened grey flint stone tip tied on with twine, two scruffy brown feathers tied at the back, drawn upright with the tip up, clearly readable shape (wide enough to see).
2. `ch1_hunting_arrow_v3`：1 cell. Cell 1: a hunter's arrow (projectile), drawn upright with the tip up: a straight pale ash-wood shaft a little thicker than usual so it reads at small size, a leaf-shaped dark iron broadhead with a bright edge, a band of red-brown twine binding below the head, three long grey-and-white barred feathers at the back with a cream nock. Clear silhouette, high contrast against dark ground.
3. `ch1_beast_spirit`：2 cells. A spectral beast summoned from a beast tamer's handbook, used as a magic projectile flying to the RIGHT. Cell 1: the head and front paws of a wolf made of faint leaf-green smoke, mouth open in a snarl, two small pale yellow glowing eyes, wisps trailing back to the left, edges soft and smoky (no hard outline on the smoke, but a darker green core so it reads). Cell 2: the same smoke wolf one moment later, jaws wider and paws reaching forward, the trailing wisps curled differently (second animation frame). Same size and position in both cells.
4. `ch1_beast_book_pages`：2 cells. The same worn green leather handbook as the game's beast tamer book (green cover with a leaf emblem and a leather strap), seen from the front. Cell 1: the book half open with a stack of yellowed pages fanning and flipping from right to left, a faint smoky green glow between the pages. Cell 2: the book almost fully open with a few pages still standing up in mid-flip, the green glow stronger and rising. Same size as each other.
