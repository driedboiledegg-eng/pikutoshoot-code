# 刻印の宝石の絵（2026-11-12。刻印の作り直しで増えた分）

場所：`Assets/Resources/UI/Gems/gem_*.png`。1枚 16x16 くらい、丸いカットの宝石の中に小さな印。
今ある宝石（`docs/UI_PROMPTS_2026-10-23.md` §4-2）と同じ雰囲気で、**4枚のシート**に分けて作る。切り出しは `Tools/split_sheet.py`（magenta 抜きは `Tools/key_magenta.py`）。
引退した刻印の宝石（gem_triple・gem_bounce・gem_reflect・gem_boomerang・gem_multilock）は、絵ができるまで近い刻印に使い回している（`ItemCardView.GemFor`）。絵ができたら GemFor の対応を書き換える。

共通の書き出し（4枚とも同じ。2026-11-12 2回目：1回目はポップで明るすぎ、今ある宝石と合わなかったので、金の台座・くすんだ宝石の色・内側から光る印に寄せた。参考に今ある宝石の一覧 `docs/store/gems_reference.png` を一緒に渡す）：
```
Pixel art icon sheet on a flat magenta (#FF00FF) background, 16 round gems in a 4x4 grid, each about 48x48 pixels, clearly separated, no text.
Match the attached reference gems exactly: each gem is a round cabochon set in an antique brass bezel ring with small rivets around the rim. The gem colors are deep and muted (dark ruby, forest green, steel blue, smoky grey, dark amber, dusty purple), never candy-bright. The symbol is engraved into the gem and glows faintly from inside in a pale version of the gem's own color, drawn with thin pixel lines, no thick cream outlines. Antique medieval fantasy RPG feel, dim and a little worn. Crisp 1-pixel outlines, limited palette, 16-bit era. No sparkles, no glow outside the bezel, no cute or rounded cartoon shapes. Cells marked EMPTY stay plain magenta.
```

## シート1：メインの刻印（15個）
| 番号 | ファイル名 | 刻印 | 印 | 色 |
|---|---|---|---|---|
| 1 | gem_followshot | 追い撃ち | a small arrow chasing right behind a larger arrow | amber |
| 2 | gem_sideshot | 副弾 | three arrows fanning out: one center, two diagonal | gold |
| 3 | gem_retarget | 狙い直し／追い消し | an arrow that curves back around toward a small dot | green |
| 4 | gem_shieldbreak | 盾砕き／盾割り | a hammer striking a cracked shield | white |
| 5 | gem_stock | ストック | a quiver holding three stacked arrows | yellow |
| 6 | gem_quickdraw | 早撃ち | an arrow with three speed lines behind it | orange |
| 7 | gem_overkill | 余力斬り／余力払い | a slash mark continuing past a small figure to a second one | silver |
| 8 | gem_slashwave | 斬撃波 | a crescent-shaped wave flying forward | cyan |
| 9 | gem_missrecover | 空振り返し／払い直し | a circular arrow around a sword, "try again" | lime |
| 10 | gem_focus | 一点集中 | a single dot inside a crosshair | red |
| 11 | gem_stance | 構え | a sword with two expanding rings around it | violet |
| 12 | gem_devour | 喰らい | an open fanged mouth swallowing a small dot | purple |
| 13 | gem_doubleguard | 二重 | two small shields side by side | blue |
| 14 | gem_riposte | 返礼 | a shield with an arrow bouncing back out of it | gold |
| 15 | gem_chainblock | 続け払い | two shields linked by a short chain | steel blue |
| 16 | — | EMPTY | (leave the cell empty) | — |

```
[共通の書き出し]
1. a small arrow chasing right behind a larger arrow – amber
2. three arrows fanning out, one center and two diagonal – gold
3. an arrow curving back around toward a small dot – green
4. a hammer striking a cracked shield – white
5. a quiver holding three stacked arrows – yellow
6. an arrow with three speed lines behind it – orange
7. a slash mark continuing past a small figure to a second figure – silver
8. a crescent-shaped wave flying forward – cyan
9. a circular arrow around a sword – lime
10. a single dot inside a crosshair – red
11. a sword with two expanding rings around it – violet
12. an open fanged mouth swallowing a small dot – purple
13. two small shields side by side – blue
14. a shield with an arrow bouncing back out of it – gold
15. two shields linked by a short chain – steel blue
16. EMPTY
```

## シート2：便利の刻印（13個）
| 番号 | ファイル名 | 刻印 | 印 | 色 |
|---|---|---|---|---|
| 1 | gem_reverseorbit | 逆回り | a counter-clockwise circular arrow | teal |
| 2 | gem_wideorbit | 広い軌道 | a circle with small arrows pointing outward | green |
| 3 | gem_fastorbit | 速い公転 | a circle with speed lines along its rim | lime |
| 4 | gem_rangeup | 射程アップ | an arrow above a long ruler line | white |
| 5 | gem_stepin | 踏み込み | a boot print with an arrow forward | brown |
| 6 | gem_rapidfire | 連射アップ | three short arrows stacked vertically, all flying right | orange |
| 7 | gem_intercept | 先回り | a shield with speed lines, rushing forward | blue |
| 8 | gem_aimfar | 遠狙い | a crosshair with a tiny distant dot far away | grey |
| 9 | gem_aimweak | 弱狙い | a crosshair over a cracked heart | pink |
| 10 | gem_aimbig | 大狙い | a crosshair over a large circle | red |
| 11 | gem_aimshooter | 弾狙い | a crosshair over a small bow | amber |
| 12 | gem_preferbig | 大弾優先 | a shield facing a large round bullet | navy |
| 13 | gem_prefernear | 近弾優先 | a shield right next to a small standing figure | sky blue |
| 14〜16 | — | EMPTY | | |

```
[共通の書き出し]
1. a counter-clockwise circular arrow – teal
2. a circle with small arrows pointing outward – green
3. a circle with speed lines along its rim – lime
4. an arrow above a long ruler line – white
5. a boot print with an arrow pointing forward – brown
6. three short arrows stacked vertically, all flying right – orange
7. a shield with speed lines, rushing forward – blue
8. a crosshair with a tiny dot far away in the corner – grey
9. a crosshair over a cracked heart – pink
10. a crosshair over a large circle – red
11. a crosshair over a small bow – amber
12. a shield facing a large round bullet – navy
13. a shield standing right next to a small figure – sky blue
14. EMPTY
15. EMPTY
16. EMPTY
```

## シート3：サブの刻印（16個）
| 番号 | ファイル名 | 刻印 | 印 | 色 |
|---|---|---|---|---|
| 1 | gem_critup | 会心 | a four-pointed star burst | gold |
| 2 | gem_firststrike | 初撃 | a full heart with an arrow striking it | rose |
| 3 | gem_finisher | 止め | a nearly empty heart outline with an arrow through it | dark red |
| 4 | gem_antishooter | 対弾 | a bow with a cross over it | brown |
| 5 | gem_manaonhit | 魔力の吸収 | a blue water drop with a small star inside | blue |
| 6 | gem_goldonhit | 金運 | a round coin | yellow |
| 7 | gem_desperation | 背水 | a half-empty heart with a small flame above it | crimson |
| 8 | gem_castspeed | 詠唱の加速 | an hourglass with small wings | violet |
| 9 | gem_sync | 同調 | two interlocking rings | green |
| 10 | gem_bulwark | 堅守 | a thick heavy shield with a bold rim | grey |
| 11 | gem_healguard | 癒しの守り | a shield with a heart on it | pink |
| 12 | gem_persist | 持続 | a shield with a small clock face | bronze |
| 13 | gem_blockstack | 連防 | three shields stacked in a column | steel |
| 14 | gem_tenacity | 粘り | a cracked shield with a small flame still burning | orange |
| 15 | gem_stasis | 静止 | a snowflake over a small dot | ice blue |
| 16 | gem_repel | 反発 | a shield with arrows pushing outward on both sides | lime |

```
[共通の書き出し]
1. a four-pointed star burst – gold
2. a full heart with an arrow striking it – rose
3. a nearly empty heart outline with an arrow through it – dark red
4. a bow with a cross drawn over it – brown
5. a blue water drop with a small star inside – blue
6. a round coin – yellow
7. a half-empty heart with a small flame above it – crimson
8. an hourglass with small wings – violet
9. two interlocking rings – green
10. a thick heavy shield with a bold rim – grey
11. a shield with a heart on it – pink
12. a shield with a small clock face – bronze
13. three shields stacked in a column – steel
14. a cracked shield with a small flame still burning – orange
15. a snowflake over a small dot – ice blue
16. a shield with arrows pushing outward on both sides – lime
```

## シート4：サブの残り1個 ＋ 血の刻印（8個）
| 番号 | ファイル名 | 刻印 | 印 | 色 |
|---|---|---|---|---|
| 1 | gem_manaonblock | 守りの吸収 | a shield with a blue water drop on it | blue |
| 2 | gem_retribution | 報復 | a blood drop with an arrow shooting back out of it | crimson |
| 3 | gem_bloodpact | 血の盟約 | a blood drop with a small heart inside | red |
| 4 | gem_bloodfrenzy | 血の昂り | a blood drop with three small upward arrows | dark red |
| 5 | gem_bloodcontract | 血の契約 | a blood drop on a small rolled scroll | wine red |
| 6 | gem_bloodthrift | 血の節約 | a small blood drop with a minus sign | pale red |
| 7 | gem_bloodreturn | 血の還元 | a blood drop turning into a blue drop (half red, half blue) | purple |
| 8 | gem_bloodrecover | 血の回収 | a blood drop with a circular arrow around it | red |
| 9 | gem_bloodhaste | 血の加速 | a blood drop with speed lines | orange red |
| 10〜16 | — | EMPTY | | |

```
[共通の書き出し]
1. a shield with a blue water drop on it – blue
2. a blood drop with an arrow shooting back out of it – crimson
3. a blood drop with a small heart inside – red
4. a blood drop with three small upward arrows – dark red
5. a blood drop resting on a small rolled scroll – wine red
6. a small blood drop with a minus sign – pale red
7. a drop that is half red blood and half blue water – purple
8. a blood drop with a circular arrow around it – red
9. a blood drop with speed lines behind it – orange red
10. EMPTY
11. EMPTY
12. EMPTY
13. EMPTY
14. EMPTY
15. EMPTY
16. EMPTY
```

## 取り込み（2026-11-12 完了）
- 2回目の生成（4枚）を切り出して `Assets/Resources/UI/Gems/` に入れ、`ItemCardView.GemFor` の対応を書き換えた（48x48。マゼンタ抜きは縁を半透明に）
- 引退した宝石（triple・bounce・reflect・boomerang・multilock）は敵の武器の表示で使うので残す
