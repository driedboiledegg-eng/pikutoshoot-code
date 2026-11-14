# スキルの紋の絵（2026-11-14）

場所（予定）：`Assets/Resources/UI/Seals/seal_*.png`。1 枚 48x48、丸い銅の印章。武器の刻印の宝石（`UI/Gems/gem_*.png`）と並んだ時に別物と分かるように、**宝石ではなく「封蝋の印章」**にする。
- 今は紋の絵が無く、名前の頭文字の丸で代用している（`SkillDetailPanelUI.BuildEngraveCard`・`SkillEngravePicker`・`UpgradeWorkbench`）。絵ができたら `SkillEngravings.SealFor(type)` を足して、その 3 か所と紋のカケラの表示で使う。
- 枠の種類で台座の金属を変える：**便利＝緑青の銅**、**型＝金**、**補＝鈍い銀**。宝石の「金の台座」と区別が付く。
- 2 枚のシートに分けて作る（4x4）。切り出しは `Tools/split_sheet.py`、magenta 抜きは `Tools/key_magenta.py`。参考に宝石の一覧 `docs/store/gems_reference.png` を一緒に渡し、「これと並ぶ物。でも宝石ではなく印章」と伝える。
- 型「覚悟」「二度目」はまだ作っていないが、絵は先に作っておく（シート2 の 8・9）。

共通の書き出し（2 枚とも同じ）：
```
Pixel art icon sheet on a flat magenta (#FF00FF) background, 16 round seals in a 4x4 grid, each about 48x48 pixels, clearly separated, no text.
Each icon is a round wax-seal style medallion: a flat disc of dark wax with a slightly uneven rim, set on a thin metal ring. The metal of the ring is given per icon (verdigris copper, old gold, or dull silver). The symbol is stamped into the wax as a raised crest and glows faintly from inside in a pale warm color, drawn with thin pixel lines. The wax color is deep and muted (dark wine, moss, slate, umber, dusty plum), never candy-bright. Antique medieval fantasy RPG feel, dim and a little worn, matching the attached reference gems in palette and rendering, but these are stamped seals, not faceted gems. Crisp 1-pixel outlines, limited palette, 16-bit era. No sparkles, no glow outside the ring, no cute or rounded cartoon shapes. Cells marked EMPTY stay plain magenta.
```

## シート1：便利（6）＋型（9）
| 番号 | ファイル名 | 紋 | 効き目 | 印 | 台座・蝋の色 |
|---|---|---|---|---|---|
| 1 | seal_thrift | 節約 | MP −20% | a small water drop with a short minus mark beside it | copper ring, slate wax |
| 2 | seal_quickreturn | 早戻り | クールタイム −15% | an hourglass with a curved arrow going back around it | copper ring, moss wax |
| 3 | seal_instant | 即応 | ためる時間が半分 | a lightning bolt over a small magic circle | copper ring, umber wax |
| 4 | seal_light | 身軽 | 装備のコスト −2 | a single feather | copper ring, moss wax |
| 5 | seal_sense | 気配 | 自動で使う条件がゆるい | an open eye with three short rays above it | copper ring, slate wax |
| 6 | seal_momentum | 弾み | 使った直後 3 秒、武器が速い | a small sword with speed lines behind it | copper ring, umber wax |
| 7 | seal_intimidate | 威圧 | 発動時、周りの敵がすくむ | a fanged skull with two rings expanding outward | gold ring, dark wine wax |
| 8 | seal_brace | 備え | 発動時、シールド | a small shield inside a magic circle | gold ring, slate wax |
| 9 | seal_echo | 残響 | 当てた敵にもう一度、半分の威力 | two overlapping impact bursts, the second smaller and fainter | gold ring, dusty plum wax |
| 10 | seal_hunt | 追い込み | 当てた敵は受けるダメージ +15% | a running stag with an arrow mark on its flank | gold ring, moss wax |
| 11 | seal_firstblow | 初撃 | 最初に当てた 1 体に 1.5 倍 | a single large arrow striking a full heart, "1" shape implied by one bold line | gold ring, dark wine wax |
| 12 | seal_contagion | 伝染 | すくみ・遅さが隣にもうつる | three small dots linked by thin lines, the center one glowing | gold ring, dusty plum wax |
| 13 | seal_afterglow | 余韻 | 回復した相手は受けるダメージ −20% | a heart with a soft halo ring around it | gold ring, umber wax |
| 14 | seal_overflow | 溢れ | 越えた回復がシールドに | a cup overflowing with light, a small shield below it | gold ring, slate wax |
| 15 | seal_reinforce | 増員 | 呼び出す数 +1 | two small standing figures with a plus mark | gold ring, moss wax |
| 16 | — | EMPTY | — | (leave the cell empty) | — |

```
[共通の書き出し]
1. a small water drop with a short minus mark beside it – verdigris copper ring, slate wax
2. an hourglass with a curved arrow going back around it – verdigris copper ring, moss wax
3. a lightning bolt over a small magic circle – verdigris copper ring, umber wax
4. a single feather – verdigris copper ring, moss wax
5. an open eye with three short rays above it – verdigris copper ring, slate wax
6. a small sword with speed lines behind it – verdigris copper ring, umber wax
7. a fanged skull with two rings expanding outward – old gold ring, dark wine wax
8. a small shield inside a magic circle – old gold ring, slate wax
9. two overlapping impact bursts, the second smaller and fainter – old gold ring, dusty plum wax
10. a running stag with an arrow mark on its flank – old gold ring, moss wax
11. a single large arrow striking a full heart – old gold ring, dark wine wax
12. three small dots linked by thin lines, the center one glowing – old gold ring, dusty plum wax
13. a heart with a soft halo ring around it – old gold ring, umber wax
14. a cup overflowing with light with a small shield below it – old gold ring, slate wax
15. two small standing figures with a plus mark – old gold ring, moss wax
16. EMPTY
```

## シート2：補（8）＋まだ作っていない型（2）
| 番号 | ファイル名 | 紋 | 効き目 | 印 | 台座・蝋の色 |
|---|---|---|---|---|---|
| 1 | seal_power | 力 | 威力 +15% | a clenched fist | silver ring, dark wine wax |
| 2 | seal_reach | 広がり | 範囲 +20% | a circle with four small arrows pointing outward | silver ring, moss wax |
| 3 | seal_lasting | 長持ち | 持続 +25% | a candle with a tall steady flame | silver ring, umber wax |
| 4 | seal_bind | 縛り | すくみ・遅さの時間 +30% | a coil of rope tied in a knot | silver ring, slate wax |
| 5 | seal_mend | 癒し | 回復 +20% | a heart with a small leaf sprouting from the top | silver ring, moss wax |
| 6 | seal_thick | 厚み | シールド +20% | a shield with a bold double rim | silver ring, slate wax |
| 7 | seal_linger | 居残り | 呼び出した物が残る時間 +25% | a small standing figure with a clock face beside it | silver ring, dusty plum wax |
| 8 | seal_deft | 手際 | 自動の再発動 −10% | a gear with a small lightning mark | silver ring, umber wax |
| 9 | seal_resolve | 覚悟（型・予定） | — | a heart with a crack and a small flame inside | gold ring, dark wine wax |
| 10 | seal_second | 二度目（型・予定） | — | the number two formed by two stacked arcs, with a faint ghost copy behind it | gold ring, dusty plum wax |
| 11〜16 | — | EMPTY | — | (leave the cells empty) | — |

```
[共通の書き出し]
1. a clenched fist – dull silver ring, dark wine wax
2. a circle with four small arrows pointing outward – dull silver ring, moss wax
3. a candle with a tall steady flame – dull silver ring, umber wax
4. a coil of rope tied in a knot – dull silver ring, slate wax
5. a heart with a small leaf sprouting from the top – dull silver ring, moss wax
6. a shield with a bold double rim – dull silver ring, slate wax
7. a small standing figure with a clock face beside it – dull silver ring, dusty plum wax
8. a gear with a small lightning mark – dull silver ring, umber wax
9. a heart with a crack and a small flame inside – old gold ring, dark wine wax
10. two stacked arcs forming a "2" with a faint ghost copy behind it – old gold ring, dusty plum wax
11. EMPTY
12. EMPTY
13. EMPTY
14. EMPTY
15. EMPTY
16. EMPTY
```

## できた後（2026-11-14 済み：2 枚とも生成 → `docs/store/seals_sheet1/2.png` → 25 枚を `UI/Seals/` に。`SkillEngravings.Seal(type)` で詳細の紋の札と付け替えの一覧に出している）
1. シートを `docs/store/` に置き、`Tools/split_sheet.py` で 16 個に切る → `Tools/key_magenta.py` で magenta を抜く → `Assets/Resources/UI/Seals/seal_*.png`（import は宝石と同じ：Point・圧縮なし・Sprite）
2. `SkillEngravings.SealFor(SkillEngraveType)` を足し、`SkillDetailPanelUI.BuildEngraveCard`・`SkillEngravePicker`・`UpgradeWorkbench` の頭文字の丸を絵に替える（宝石の `ItemCardView.GemFor` と同じ使い方）
3. 紋のカケラの表示（分解・材料の知らせ）にも同じ絵
