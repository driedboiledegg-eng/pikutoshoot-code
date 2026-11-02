import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from promptlib import Doc
import os
D = os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))), 'docs') + os.sep
# ━━━ 11章 ━━━
d = Doc(11, "大戦跡地", "docs/CHAPTER11_PLAN.md")
d.weapons([
 "unyielding spirit spear: an old rusted spear wrapped in pale cyan ghostly light",
 "heroic spirit holy shield: an ancient round holy shield with a faded emblem, glowing pale cyan",
 "chancellor's scepter: a royal scepter of black and gold with a crown top and a blood-red gem, faint purple aura",
 "hero's round shield: a round shield of white steel with a gold rim and a sunburst emblem, made for throwing",
 "sealing stone pillar: a cracked stone pillar carved with sealing runes and broken chains, used as a weapon",
 "heroic elf leaf bow: an elegant ancient bow shaped like leaves, glowing green with floating leaves",
], "Weapons of an ancient great war: rusted steel, old stone, ghostly pale cyan light, faded heroic emblems:")
d.skills([
 "Soldiers of the Dead: skeleton hands rising from the ground with purple light",
 "Curse: a dark purple mark jumping from one figure to another",
 "Weakness: a broken sword with a downward arrow",
 "Requiem Bell: a cracked bell ringing with ghostly waves",
 "Blessing of Heroic Spirits: a pale cyan ghost rising from a fallen body",
 "March of the Dead: an army of skeletons marching with purple light",
])
d.people("敵の部品（英霊＝水色の光をまとった骸骨）", [
 ("E-1","英霊の槍兵","skeleton_human","c11_spirit_spearman","",["a skull with a dented old open helmet","rusted chain mail and a torn tabard over the rib cage","bony arm with a rusted bracer","a bony hand, closed","a rusted belt buckle"]),
 ("E-2","英霊の聖騎士","skeleton_human","c11_spirit_paladin","",["a skull in an old crested great helm","faded holy plate armor over the rib cage","bony arm with plate","a bony gauntlet, closed","a faded holy symbol"]),
 ("E-3","英霊の弓兵","skeleton_elf","c11_spirit_archer","",["a slender skull with long bone ears and a leaf circlet","an old torn green cloak and quiver over the ribs","thin bony arm with a leather bracer","a thin bony hand, closed","a leaf-shaped clasp"]),
 ("E-4","英霊の重装兵","skeleton_dwarf","c11_spirit_heavy","",["a stout skull in a heavy horned helmet, beard remnants with rings","thick old plate armor over the ribs","thick bony arm with plate","a thick bony gauntlet, closed","a rusted ring of keys"]),
 ("E-5","英霊の魔術師","skeleton_human","c11_spirit_mage","",["a skull in an old pointed wizard hood","a tattered ancient robe with faded runes","bony arm in a torn sleeve","a bony hand, closed","an old cracked crystal"]),
 ("E-6","墓守の英霊","skeleton_dwarf","c11_spirit_gravekeeper","",["a stout skull with a hooded cowl, beard remnants","a ragged gravekeeper's coat with a lantern hook","thick bony arm","a thick bony hand, closed","a small lantern"]),
 ("E-7","呪術の亡霊","skeleton_elf","c11_spirit_hexer","",["a slender skull with long bone ears and a dark veil","a tattered dark robe with curse marks","thin bony arm with curse bands","a thin bony hand, closed","a curse doll"]),
 ("E-8","怨霊","skeleton_human","c11_spirit_wraith","",["a cracked skull with a torn hood","shredded rags hanging on the ribs","bony arm with shreds","a clawed bony hand, closed","a broken locket"]),
 ("E-9","鐘撞きの英霊","skeleton_dwarf","c11_spirit_bellringer","",["a stout skull with a bell-shaped hat, beard remnants","an old monk-like robe with a rope belt","thick bony arm","a thick bony hand, closed","a small bell"]),
 ("E-10","英霊の祈り手","skeleton_elf","c11_spirit_prayer","",["a slender skull with long bone ears and a white veil","a faded white prayer robe","thin bony arm","a thin bony hand, closed","prayer beads"]),
])
d.people("中ボス・三英傑の部品（水色の光をまとった骸骨）", [
 ("E-11","中ボス：英霊の将軍","skeleton_human","c11_spirit_general","A towering general of the great war, larger and more decorated.",["a skull in a grand crested general's helm","ornate old general's armor with a torn cape","bony arm with ornate plate","a bony gauntlet, closed","a general's medal"]),
 ("E-12","中ボス：英霊の旗手","skeleton_human","c11_spirit_bannerman","",["a skull with a plumed helmet","old armor with a banner harness on the back","bony arm","a bony hand, closed","a small horn"]),
 ("E-13","中ボス：大戦の大魔導士","skeleton_human","c11_spirit_archmage","A legendary archmage of the great war, larger and more decorated.",["a skull in a tall starry wizard hat","a grand tattered star robe with glowing runes","bony arm in a wide sleeve","a bony hand with rings, closed","a floating spellbook charm"]),
 ("E-14","ボス戦：勇者（三英傑）","skeleton_human","c11_spirit_hero","The legendary human hero who sealed the demon lord long ago, the ancestor of the final boss.",["a skull with a heroic winged circlet","faded white and gold hero armor with a sunburst emblem and a torn blue cape","bony arm with a gold bracer","a bony gauntlet, closed","a faded sun charm"]),
 ("E-15","ボス戦：豪傑のドワーフ（三英傑）","skeleton_dwarf","c11_spirit_dwarf_hero","The legendary dwarf hero of the great war, very stout and mighty.",["a stout skull in a massive crowned helmet, long beard remnants with gold rings","massive old armor with sealing rune engravings","massive bony arm with plate","a massive bony gauntlet, closed","a broken chain link"]),
 ("E-16","ボス戦：英傑のエルフ（三英傑）","skeleton_elf","c11_spirit_elf_hero","The legendary elf hero of the great war, graceful.",["a slender skull with long bone ears and a leaf crown","an elegant old green and silver armor with leaf patterns","thin bony arm with a silver bracer","a thin bony hand, closed","a leaf brooch"]),
])
d.people("ボスの部品（生きた半魔族。骸骨にしない）", [
 ("E-17","ボス：半魔族の宰相","halfdemon","c11_chancellor","The loyal chancellor of the royal kingdom (chapter 5), a half-demon necromancer: elegant dark noble clothes with the kingdom's colors, a purple necromantic aura.",["neat dark hair with short curved horns","an elegant black and royal blue chancellor's coat with gold chains of office","dark sleeve with gold cuffs","a black glove, closed fist","a small royal seal"]),
])
d.animals("魂と骸骨の兵", [
 ("H-1","魂（倒れた英霊が残す光）","c11_soul","a small floating pale cyan soul flame with a faint skull shape",["soul flame (bright)","soul flame (dim)","soul shattering into sparks","small spark","small spark","small spark","small spark"]),
 ("H-2","骸骨の兵（死者の兵で起き上がる姿・紫の光）","c11_skeleton_soldier","a plain skeleton soldier wrapped in purple light (not cyan), rising from the ground",["skull","rib cage","arm bone (left)","arm bone (right)","leg bone (left)","leg bone (right)","bony hand"]),
])
d.grounds([
 ("戦跡の野（1・2・9面）","battlefield","An old battlefield of dead grass with rusted swords and armor pieces stuck in the ground, even so it tiles without visible seams.",
  "Top row: 4 patches: dead grass, scorched earth, crater edge, ash.\nMiddle row: 4 tufts: a rusted sword stuck in the ground, a fallen helmet, a broken shield, a dead bush.\nBottom row: 6 details: a bone, an arrow, a rusted ring, a skull, a pebble, a crack."),
 ("砦（3・4・5面）","fort","Ruined fort ground of earth and broken stone, with trenches and wooden stakes, even so it tiles without visible seams.",
  "Top row: 4 patches: trench mud, broken stone, torn tent cloth, ash.\nMiddle row: 4 tufts: a wooden stake, a stone pile, a broken barrel, a torn flag.\nBottom row: 6 details: a bone, an arrow, a buckle, a skull, a nail, a crack."),
 ("墓地（6・10面）","graveyard","Misty graveyard ground with cracked tombstones and dead grass, even so it tiles without visible seams.",
  "Top row: 4 patches: mist, dead grass, grave dirt, cracked stone path.\nMiddle row: 4 tufts: a small tombstone, a wilted flower, a candle, a dead bush.\nBottom row: 6 details: a bone, a skull, a candle stub, a ring, a petal, a crack."),
 ("廃墟（7・8面）","ruins","Burned village ruins with collapsed houses and scorched earth, even so it tiles without visible seams.",
  "Top row: 4 patches: scorched earth, broken floorboards, rubble, ash.\nMiddle row: 4 tufts: a broken chair, a fallen beam, a burnt barrel, rubble pile.\nBottom row: 6 details: a broken cup, a doll, a nail, a bone, a pebble, a crack."),
 ("祭壇（11・12面）","altar","Black stone altar floor with faint purple necromantic magic circles, even so it tiles without visible seams.",
  "Top row: 4 patches: purple magic circle, black stone, bone dust, candle light.\nMiddle row: 4 tufts: a candle cluster, a skull pile, a broken coffin lid, a black brazier base.\nBottom row: 6 details: a bone, a soul spark, a gem, a candle stub, a petal, a crack."),
])
d.objects([
 ("戦跡の野","battlefield","an ancient battlefield: 1. a huge rusted greatsword stuck in the ground (big), 2. an empty suit of armor lying down, 3. a broken war banner, 4. a crater rock, 5. a dead tree, 6. a pile of shields, 7. a broken catapult."),
 ("砦","fort","a ruined fort: 1. a half-collapsed stone tower (big), 2. a torn command tent, 3. wooden stakes, 4. a broken wall, 5. a rusted cannon, 6. a weapon rack, 7. a lantern for calling the dead (intact)."),
 ("墓地","graveyard","a misty graveyard: 1. a leaning bell tower with a cursed bell (big), 2. a tombstone, 3. a stone angel statue, 4. a dead tree, 5. an iron fence, 6. a crypt door, 7. candles."),
 ("廃墟","ruins","burned village ruins: 1. a collapsed house (big), 2. a burnt well, 3. a broken fence, 4. a fallen cart, 5. a charred tree, 6. a broken magic tower base, 7. a barrier pillar (intact)."),
 ("祭壇","altar","a necromantic altar of the great war: 1. a black stone altar with purple flames (big), 2. a stone coffin, 3. a skull pillar, 4. a black brazier, 5. a broken seal stone, 6. candles, 7. a hero statue with a broken sword."),
])
d.special("""Row 1 (things to destroy, each drawn intact and then broken next to it):
1. a lantern that calls the dead, glowing pale cyan (intact), 2. the same lantern broken,
3. a cursed bell glowing purple in a small frame (intact), 4. the same bell cracked and fallen,
5. a barrier pillar of the archmage glowing blue (intact), 6. the same pillar shattered.
Row 2 (effects): 7. a pale cyan soul flame, 8. a purple skeleton hand rising from the ground.
Row 3 (small item icon, about 48x48 pixels):
9. Heroic Spirit Medal: an old bronze medal glowing pale cyan.""")
d.portraits([
 ("半魔族の宰相","chancellor","A half-demon chancellor of a royal kingdom: neat dark hair with short curved horns, an elegant black and royal blue coat with gold chains of office, holding a black and gold royal scepter with a blood-red gem, a purple necromantic aura and ghostly skeleton warriors behind him. Loyal, cold, determined expression."),
 ("勇者（三英傑）","ancient_hero","The skeleton of a legendary human hero wrapped in pale cyan ghostly light: faded white and gold hero armor with a sunburst emblem, a torn blue cape, a heroic winged circlet on the skull, holding a round white shield, flanked by a stout dwarf skeleton and a slender elf skeleton. Noble, tragic atmosphere."),
])
d.map("""The land is the ruined battlefield of an ancient great war where the hero sealed the demon lord, gloomy and grey.
South: a field of rusted swords and armor stuck in the ground, a plain of white bones.
West: a half-collapsed stone fort with trenches and a ruined general's camp.
Center: a misty graveyard, a burned village, and the ruins of a magic tower.
East: a huge crater battlefield and a leaning bell tower.
North: a hero's mausoleum and a black stone altar at the center of the great war.
A faint winding path connects them. Gloomy, sorrowful atmosphere: ash grey, rust brown, pale cyan ghost light, purple necromancy.""")
d.stages([
 ("rusted_field","","a field of rusted swords and armor stuck in the ground."),
 ("bone_plain","","a plain with white bones half buried."),
 ("ruined_fort","（灯籠を壊す）","a half-collapsed stone fort with lanterns glowing pale cyan."),
 ("general_camp","（中ボス：将軍と旗手）","a ruined war camp with torn tents and banners."),
 ("old_trenches","","old earth trenches with wooden stakes."),
 ("misty_graveyard","（生き残る）","a misty graveyard full of tombstones."),
 ("ruined_village","","a burned village with collapsed houses."),
 ("mage_tower_ruins","（中ボス：大魔導士）","the ruins of a collapsed magic tower with blue barrier pillars."),
 ("sealing_battlefield","","a huge crater battlefield with countless fallen weapons."),
 ("cursed_belfry","（鐘を壊す）","a leaning bell tower with cursed bells glowing purple."),
 ("hero_mausoleum","","a mausoleum with stone coffins in rows."),
 ("war_center_altar","（ボス：宰相と三英傑）","a black stone altar at the center of the great war, purple flames."),
])
print("ch11", d.save(D + "CHAPTER11_PROMPTS.md"))

# ━━━ 12章 ━━━
d = Doc(12, "空島", "docs/CHAPTER12_PLAN.md")
d.weapons(["sealing spirit sword: a radiant holy sword of white light and silver, a spirit's crystal in the hilt, faint sealing runes along the blade"],
          "The legendary sword that a spirit transforms into, the one that sealed the demon lord:")
d.skills(["Sealing Flash: a radiant sword slash freezing everything in chains of light"])
V = "Dressed as a guard of the hero's village (the same village as chapter 1), simple but well-made gear, sky-blue cloth."
d.people("敵の部品", [
 ("E-1","勇者の村の見張り役（槍）","human","c12_watch_spear",V+" The gear has the same shape as the chapter 0 patrol soldier, but finer.",["a polished open helmet with a small blue plume","a fine leather armor with a sky-blue tabard","sleeve with a steel bracer","a leather glove, closed fist","a small horn"]),
 ("E-2","勇者の村の見張り役（弓）","human","c12_watch_bow",V+" The gear has the same shape as the chapter 0 patrol archer, but finer.",["a sky-blue hood","a light leather jerkin with a quiver","light sleeve","a thin glove, closed fist","a bundle of arrows"]),
 ("E-3","中ボス：精霊の守り手","human","c12_spirit_guardian",V+" A guardian who serves the spirit, more decorated, faint white spirit light around.",["a white helmet with wing ornaments","white and sky-blue armor with spirit runes glowing faintly","sleeve with silver bracers","a white glove, closed fist","a spirit charm"]),
 ("E-4","ラスボス：勇者の子孫","human","c12_hero_descendant","The descendant of the hero, the son of the village chief of chapter 1: a young man in white and sky-blue armor based on the ancient hero's design, a sunburst emblem, a blue cape.",["short hair with a silver winged circlet","white and sky-blue armor with a sunburst emblem and a blue cape","sleeve with a gold bracer","a white gauntlet, closed fist","a village charm from his father"]),
 ("E-5","ラスボス：精霊（第1形態）","spirit","c12_spirit","The original spirit who fought beside the ancient hero (the model of the artificial spirits): a graceful female spirit of pure white light, long flowing hair like light, feather-like wings of light.",["a blank serene mask with flowing light hair","a flowing white dress of light with feather wings","flowing glowing arm","a glowing hand, closed","a sealing rune of light"]),
])
d.grounds([
 ("空島（1面）","sky_island","Old stone paving with grass on a floating island, clouds visible through gaps, even so it tiles without visible seams.",
  "Top row: 4 patches: old paving, grass, cloud gap, moss.\nMiddle row: 4 tufts: a small floating rock, a sky flower, a stone fragment, a bush.\nBottom row: 6 details: a feather, a pebble, a petal, a rune chip, a coin, a crack."),
 ("神殿（2・3面）","temple","White temple stone floor with glowing sealing patterns (the same patterns as the seal in chapter 0), even so it tiles without visible seams.",
  "Top row: 4 patches: glowing seal pattern, white marble, light beam, cloud mist.\nMiddle row: 4 tufts: a broken chain on the floor, a small pillar base, a feather of light, an offering bowl.\nBottom row: 6 details: a feather, a rune chip, a gem, a chain link, a petal, a crack."),
])
d.objects([
 ("空島","sky_island","a floating sky island: 1. a floating rock island piece (big), 2. an old stone archway, 3. a watch post of the hero's village, 4. a sky tree, 5. a stone lantern, 6. a broken bridge, 7. clouds."),
 ("神殿","temple","a sky temple of the spirit: 1. a cracked sealing stone pillar with broken chains (the same shape as chapter 0) (big), 2. a white temple pillar, 3. a spirit statue, 4. an altar of light, 5. a broken chain, 6. a stone with racial emblems (an elf leaf, a dwarf hammer), 7. a feather of light."),
])
d.portraits([
 ("勇者の子孫","hero_descendant","A young hero, the descendant of the ancient hero and the son of a village chief: short hair, a silver winged circlet, white and sky-blue armor with a sunburst emblem, a blue cape, holding a radiant holy sword of white light, a floating sky island behind him. Determined, kind but resolute expression."),
 ("精霊","original_spirit","The original spirit who fought beside the ancient hero: a graceful female spirit of pure white light, long flowing hair like light, feather-like wings of light, a serene blank mask, sealing runes floating around her, clouds below. Calm, ancient, sorrowful presence."),
])
d.map("""Floating sky islands above a sea of clouds, connected by old stone bridges, no continent below.
South: a floating island with an old cloud road and watch posts of the hero's village.
Center: a white temple of the spirit with glowing patterns.
North (top): the highest island with a sealing altar and cracked stone pillars with broken chains, the same as the seal ruins of chapter 0.
A faint winding path connects them. Sacred, quiet atmosphere: sky blue, cloud white, soft gold light.""")
d.stages([
 ("cloud_road","","an old stone road above the clouds with floating rocks."),
 ("spirit_temple","（中ボス：精霊の守り手）","a white temple with glowing patterns on a floating island."),
 ("sealing_altar","（ラスボス：勇者の子孫＋精霊）","a sealing altar at the top of the sky island with cracked stone pillars and broken chains."),
])
print("ch12", d.save(D + "CHAPTER12_PROMPTS.md"))
