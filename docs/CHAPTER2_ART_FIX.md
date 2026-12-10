# 2章の絵の直し（2026-12-09〜）

2章を仕上げながら、絵のずれを直す（作風の決まり：`docs/ART_STYLE.md`）。できた絵は置き場所に置いてもらえれば、こちらで部品に切り出して取り込む。

## 1. 鷹（敵の鷹・急降下の光の鷹）

今の鷹（`ArtSource/raw/enemy_parts/hawk_sheet.png`）は正面向きで顔が丸く、ふくろうに見える。急降下で羽ばたかせたり突っ込ませたりすると、正面の顔が目立つ。
上から見た姿（細い頭・横を向いたくちばし・とがった長い羽）と、羽をたたんで突っ込む姿を描き直す。部品の切り方は今と同じ（頭・体・左右の羽・尾）。

見本：ArtSource/raw/enemy_parts/hawk_sheet.png, ArtSource/raw/enemy_parts/deer_sheet.png
→ `ArtSource/raw/enemy_parts/hawk_v2_sheet.png`

```
Pixel art game sprite sheet on a flat magenta (#FF00FF) background, 16-bit era, crisp 1-pixel dark outlines, a real animal drawn naturally, seen from above like the top-down camera of this game, flying, no text. Rustic, densely detailed 16-bit pixel art with dark warm colors and strong light from the upper left, matching the reference images.
Top row (centered): a sharp brown and cream hawk seen from above, long pointed wings spread wide, fanned tail, the narrow head turned slightly so the hooked beak shows in profile. It must read as a hawk, not an owl: no round face disc, no big front-facing eyes.
Second row (centered): the same hawk diving, wings folded back tight along the body like an arrow, talons reaching forward.
Bottom row, left to right, separated by wide gaps, parts must not touch: 1. head with hooked beak, 2. body with talons, 3. wing (hawk's left), 4. wing (right), 5. tail feathers.
```
