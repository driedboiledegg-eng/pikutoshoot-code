import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from promptlib import Doc
import os
D = os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))), 'docs') + os.sep
# ━━━ 9章 ━━━
d = Doc(9, "巨大生物の大陸", "docs/CHAPTER9_PLAN.md")
d.weapons([
 "great horn battering ram: a huge curved horn of a giant beast bound to a thick log handle",
 "storm eagle flight feather: a giant feather shaped like a blade, crackling with wind",
 "ancient turtle shell: a large mossy turtle shell used as a shield with leather straps",
 "thunder stag antler sword: a sword made from a branching antler with lightning sparks",
], "Weapons made from parts of giant creatures, given as proof of acknowledgment: horn, feather, shell, antler, leather, natural colors:")
d.skills([
 "Roar: a beast's open jaws with sound waves erasing arrows",
 "Molt: a lizard shedding old skin with a fresh glow",
 "Giant Stomp: a huge foot stomping with a ground ripple",
 "Dragon Breath: a cone of fire from a dragon's mouth",
 "Giant Slayer's Blessing: a small arrow aimed at a huge silhouette",
 "March of Giants: a giant beast shadow crossing the land",
 "Mountain Collapse: a giant turtle foot cracking a mountain",
 "Storm: swirling wind arrows blowing sideways",
 "Great Dragon Breath: a huge wave of fire covering half the frame",
 "Dragon's Wisdom: a glowing dragon eye with ancient runes around it",
])
d.animals("動物（道中）", [
 ("F-1","牙猪（咆哮）","c9_tusk_boar","a large wild boar with huge curved tusks and bristly brown fur",["head","body","front leg (left)","front leg (right)","hind leg (left)","hind leg (right)","short tail"]),
 ("F-2","大とかげ（脱皮）","c9_big_lizard","a large green monitor lizard with peeling old skin",["head","body","front leg (left)","front leg (right)","hind leg (left)","hind leg (right)","long tail"]),
 ("F-3","狩猟の鷲（巨獣の加護）","c9_hunting_eagle","a brown hunting eagle with sharp talons and a leather hood strap",["head","body","left wing","right wing","left talon","right talon","tail feathers"]),
])
d.animals("巨大生物（ウェーブの最後・中ボス・ボス。大きい絵）", [
 ("G-1","岩角の巨獣","c9_rock_horn_beast","a giant rhinoceros-like beast with a huge rocky horn and stone-plated hide",["head with the great horn","stone-plated body","front leg (left)","front leg (right)","hind leg (left)","hind leg (right)","short heavy tail"]),
 ("G-2","雷を呼ぶ大鹿","c9_thunder_stag","a giant stag with huge branching antlers crackling with lightning, white and grey fur",["head with lightning antlers","body","front leg (left)","front leg (right)","hind leg (left)","hind leg (right)","tail"]),
 ("G-3","群れの長の大猿","c9_great_ape","a giant silverback ape with long arms and scars, the leader of the herd",["head","massive body","long arm (left)","long arm (right)","leg (left)","leg (right)","big fist"]),
 ("G-4","中ボス：山のような大亀","c9_mountain_turtle","a gigantic turtle whose shell is like a mountain with trees and rocks growing on it",["head","mountain shell","front leg (left)","front leg (right)","hind leg (left)","hind leg (right)","short tail"]),
 ("G-5","中ボス：嵐を呼ぶ大鷲","c9_storm_eagle","a gigantic eagle with storm-grey feathers crackling with wind, huge talons",["head","body","left wing (huge)","right wing (huge)","left talon","right talon","tail feathers"]),
 ("G-6","ボス：ドラゴン","c9_dragon","an ancient wise dragon with deep green-gold scales, long horns, a long beard-like frill and huge wings, calm and majestic",["head with horns","long neck","body","left wing","right wing","front claw (left and right as one piece)","long tail"]),
], giant=True)
R = "Dressed as a member of a people who serve a dragon: earthy robes, dragon-scale ornaments, bone and green-gold jewelry."
d.people("竜に仕える民（4人・1人1枚）", [
 ("E-1","竜の民の戦士","human","c9_dragon_warrior",R,["a dragon-head helmet with horns","a green-gold scale armor with a dragon emblem","arm with scale plates","a scale glove, closed fist","a dragon tooth charm"]),
 ("E-2","竜の民の射手","elf","c9_dragon_archer",R,["long hair with dragon-scale clips","a light green tunic with scale patches and a quiver","sleeve with a scale bracer","a thin glove, closed fist","a bundle of arrows"]),
 ("E-3","竜の民の守り手","dwarf","c9_dragon_guardian",R,["a heavy scale helmet, a green-dyed braided beard","thick scale armor with a dragon crest","thick arm with scale plates","a heavy glove, closed fist","a small dragon idol"]),
 ("E-4","竜の巫女","human","c9_dragon_priestess",R,["long hair with a golden dragon-horn crown","a white and green-gold priestess robe with flame patterns","flowing sleeve","a white glove, closed fist","a dragon fire charm"]),
])
d.grounds([
 ("森（1・7面）","forest","A forest floor of giant tree roots and moss, light rays, even so it tiles without visible seams.",
  "Top row: 4 patches: moss, giant root, leaf litter, sunlight patch.\nMiddle row: 4 tufts: a huge mushroom, a fern, a fallen branch, a flower.\nBottom row: 6 details: a giant footprint, a feather, an acorn, a pebble, a beetle, a crack."),
 ("草原（2・6面）","grassland","Tall grass plains swaying, with paths of trampled grass, even so it tiles without visible seams.",
  "Top row: 4 patches: tall grass, trampled grass, wild flowers, scorched grass from lightning.\nMiddle row: 4 tufts: a grass tuft, a rock, a bush, a lone wildflower.\nBottom row: 6 details: a hoof print, a feather, a bone, a pebble, a scorch mark, a crack."),
 ("岩山（3・5・8面）","rocky_mountain","Grey rocky mountain ground with gravel and wind-swept stone, even so it tiles without visible seams.",
  "Top row: 4 patches: grey rock, gravel, cliff edge, claw marks.\nMiddle row: 4 tufts: a boulder, a mountain shrub, a rock pillar base, a nest of twigs.\nBottom row: 6 details: a giant feather, a pebble, a bone, a horn chip, a stone, a crack."),
 ("湖畔（4・9面）","lakeside","Sandy lakeside with water plants and shallow water edges, even so it tiles without visible seams.",
  "Top row: 4 patches: wet sand, shallow water, water lilies, giant bone half buried.\nMiddle row: 4 tufts: reeds, a smooth rock, a driftwood, a shell.\nBottom row: 6 details: a fish, a pebble, a feather, a bone, a lily pad, a crack."),
 ("竜の巣（10〜12面）","dragon_nest","Scorched rock with old shed dragon scales and ancient carvings, even so it tiles without visible seams.",
  "Top row: 4 patches: scorched rock, scattered scales, gold coins, carved stone.\nMiddle row: 4 tufts: a big shed scale, a pile of bones, a dragon statue base, a burnt tree.\nBottom row: 6 details: a gold coin, a scale, a gem, a bone, an ember, a crack."),
])
d.objects([
 ("森","forest","a forest of giants: 1. a giant tree trunk (big), 2. a huge mushroom, 3. a mossy boulder, 4. a dragon statue of the people, 5. a fern, 6. a fallen log, 7. a wooden hut."),
 ("草原","grassland","giant grasslands: 1. a lone huge tree (big), 2. a lightning-collecting stone pillar (intact), 3. a big rock, 4. a giant footprint, 5. a bush, 6. a tall grass clump, 7. a scorched stump."),
 ("岩山","rocky_mountain","giant rocky mountains: 1. a tall rock pillar (big), 2. a giant nest, 3. a boulder, 4. a cliff edge, 5. a mountain shrub, 6. a cave entrance, 7. a horn-scarred rock."),
 ("湖畔","lakeside","a giant lakeside: 1. a giant bone rib cage (big), 2. a huge skull, 3. reeds, 4. a smooth rock, 5. a driftwood pile, 6. a small island rock, 7. water lilies."),
 ("竜の巣","dragon_nest","a dragon's nest: 1. a giant dragon statue (big), 2. a horn-shaped signal stand with a big horn (intact), 3. a pile of treasure, 4. a huge shed scale, 5. a stone gate pillar, 6. a burnt tree, 7. bones."),
])
d.special("""Row 1 (things to destroy, each drawn intact and then broken next to it):
1. a tall stone pillar collecting lightning at the top (intact), 2. the same pillar broken and sparking,
3. a stone stand holding a huge horn used to call the dragon (intact), 4. the same stand smashed.
Row 2 (skill effects): 5. a cone of dragon fire, 6. a ground ripple from a giant stomp, 7. a swirl of storm wind.
Row 3 (small item icons, about 48x48 pixels each):
8. Giant's Fang: a huge white fang on a cord, 9. Dragon Scale: a single green-gold dragon scale glowing faintly.""")
d.portraits([("ドラゴン","dragon","An ancient wise dragon: deep green-gold scales, long curved horns, a long beard-like frill, huge folded wings, calm golden eyes full of wisdom, resting on a mountain peak with people bowing far below. Majestic, wise, kind but overwhelming presence.")])
d.map("""The land is a vast wild continent of giant creatures ruled by a dragon.
South: a forest of enormous trees.
South-east: endless tall grasslands and a valley marked by giant horns.
Center-west: a big lake with a turtle as large as an island sleeping in it.
Center: rocky mountains with stone pillars, a high plateau struck by lightning, and a village with dragon statues.
East: windy cliffs with a giant eagle's nest.
North: a graveyard of giant bones, a stone road lined with dragon statues, a huge gate carved into a mountain, and a dragon's nest at the peak.
A faint winding path connects them. Grand, ancient atmosphere: deep green, stone grey, sky blue, dragon gold.""")
d.stages([
 ("giant_forest","","a forest of trees bigger than houses."),
 ("beast_grassland","","tall grass plains with a trampled beast path."),
 ("horn_valley","（生き残る）","a valley with giant horn scars and a stampede of beasts."),
 ("turtle_lake","（中ボス：大亀）","a lake with a turtle as large as an island sleeping in it."),
 ("ape_mountain","","rocky mountains with tall stone pillars."),
 ("thunder_plateau","（石柱を壊す）","a high plateau struck by lightning with tall stone pillars."),
 ("dragon_village","","a village of people who serve the dragon with dragon statues."),
 ("storm_cliff","（中ボス：大鷲）","windy cliffs with a giant eagle's nest."),
 ("giant_graveyard","","a valley of giant creature bones."),
 ("dragon_road","（角笛の台を壊す）","a stone road lined with dragon statues and horn stands."),
 ("dragon_gate","","a huge gate carved into the mountain."),
 ("dragon_nest","（ボス：ドラゴン）","a huge dragon nest at the mountain peak."),
])
print("ch9", d.save(D + "CHAPTER9_PROMPTS.md"))

# ━━━ 10章 ━━━
d = Doc(10, "魔力の大陸", "docs/CHAPTER10_PLAN.md")
d.weapons([
 "blood-mana greatsword: a greatsword with a crimson blade glowing with blue mana veins",
 "blood chant grimoire: a red grimoire with glowing blood runes and a floating red orb",
 "comet tail spear: a spear with a bright comet head and a long glowing tail",
 "twin satellite orbs: two small glowing orbs orbiting a tiny planet core",
 "azure sea trident: a deep blue trident with blood-red wave patterns",
 "tilted ice ring: a large ring of ice tilted on its side, blood-red edges",
 "gravity ring: a ring of floating rubble pieces orbiting a dark red core",
 "solar greatsword: a radiant golden greatsword with a sun disc at the hilt and blood-red flames",
], "Weapons of artificial spirits on a continent of mana, themed on celestial bodies: crystal, light, blood-red glow, blue mana veins:")
d.skills([
 "Magic Sword Flash: a glowing sword slashing in a line and back",
 "Magic Bullet Downpour: a rain of glowing magic bolts falling in an area",
 "Meteor Drop: a line of meteors falling one after another",
 "Satellite Burst: three small orbs exploding in a ring",
 "Mana Overload: a cracked crystal bursting with uncontrolled blue energy",
 "Spirit Summon: a small fire spirit appearing from a magic circle",
 "Blood to Mana: a blood drop turning into a blue mana orb in a cycle",
 "Ebb and Flow: two halves of a circle, red and blue, swapping",
 "Gravity Well: rubble and arrows pulled into a dark vortex",
 "Noon Sunlight: a blazing sun at its zenith over burning ground",
])
S = "Each artificial spirit has a celestial motif."
d.people("敵の部品（人工精霊・研究者）", [
 ("E-1","剣の精霊兵","spirit","c10_sword_spirit",S+" This one is a soldier spirit with a meteor motif.",["a blank mask with a small meteor crest","white plate body with red glowing lines","glowing plated arm","a glowing hand, closed","a small meteor shard"]),
 ("E-2","術の精霊","spirit","c10_chant_spirit",S+" This one is a caster spirit with a small red star motif.",["a blank mask with a red star circlet","a flowing robe of light with red runes","sleeve of light","a glowing hand, closed","a floating rune"]),
 ("E-3","彗星の精霊","spirit","c10_comet_spirit",S+" This one has a comet motif: a long glowing tail of hair.",["a blank mask with a long comet-tail hair","a slim white body with blue trails","slim glowing arm","a glowing hand, closed","a small comet charm"]),
 ("E-4","衛星の精霊","spirit","c10_satellite_spirit",S+" This one has a satellite motif: small orbs orbit around it.",["a blank mask with a ring of tiny orbs","a round white body with a planet-like core","round glowing arm","a glowing hand, closed","a tiny orbiting orb"]),
 ("E-5","血の術の精霊","spirit","c10_blood_spirit",S+" This one is a blood mage spirit with a red moon motif.",["a blank mask with a red crescent","a dark red robe of light with blood drops","red glowing sleeve","a red glowing hand, closed","a blood crystal"]),
 ("E-6","癒しの精霊","spirit","c10_healing_spirit",S+" This one is a healer spirit with a green aurora motif.",["a blank mask with a green aurora veil","a soft white robe with green light","soft glowing sleeve","a glowing hand, closed","a leaf of light"]),
 ("E-7","暴走の研究員","human","c10_overload_researcher","A human researcher who created artificial spirits: a lab coat scorched by experiments, crystal tools.",["goggles over the black hole, burnt hair","a scorched white lab coat with cracked crystal vials","scorched sleeve","a thick glove, closed fist","a cracked mana crystal"]),
 ("E-8","精霊の呼び手","human","c10_spirit_caller","A human researcher who calls artificial spirits: elegant robe, summoning circles.",["a hood with a summoning circle emblem","a long violet robe with glowing circle patterns","violet sleeve","a glove, closed fist","a summoning crystal"]),
])
d.people("中ボス・ボスの部品（惑星と太陽の精霊）", [
 ("E-9","中ボス：海王星の精霊","spirit","c10_neptune_spirit",S+" A tall planet spirit with the motif of Neptune: deep blue body, waves, a trident crown.",["a blank mask with a trident crown and wave hair","deep blue body with swirling storm patterns","blue glowing arm","a glowing hand, closed","a wave-shaped charm"]),
 ("E-10","中ボス：天王星の精霊","spirit","c10_uranus_spirit",S+" A planet spirit with the motif of Uranus: pale cyan ice body, a ring tilted on its side around it.",["a blank mask with a tilted ring halo","pale cyan ice body","icy arm","a glowing hand, closed","an ice ring charm"]),
 ("E-11","中ボス：土星の精霊","spirit","c10_saturn_spirit",S+" A heavy planet spirit with the motif of Saturn: golden-brown body, big rings of rubble around the waist.",["a blank mask with a ringed crown","golden-brown heavy body with a rubble ring","heavy glowing arm","a big glowing hand, closed","a floating rubble piece"]),
 ("E-12","ボス：太陽の精霊","spirit","c10_sun_spirit",S+" The male spirit of the sun, the strongest: a radiant golden body, a blazing sun crown, flowing flame-like hair and a red-gold mantle.",["a blank golden mask with a blazing sun crown","radiant golden plate body with a sun disc on the chest","golden glowing arm with flames","a golden glowing hand, closed","a small sun disc"]),
])
d.grounds([
 ("平原（1・4面）","plain","Plains of violet grass with small glowing mana crystals, even so it tiles without visible seams.",
  "Top row: 4 patches: violet grass, crystal cluster ground, glowing mana puddle, blue lake edge.\nMiddle row: 4 tufts: a crystal shard cluster, a glowing flower, a floating stone base, a violet bush.\nBottom row: 6 details: a crystal chip, a glowing seed, a feather, a pebble, a rune stone, a crack."),
 ("都市（2・5面）","city","Blue glowing stone streets of a magic city with magic circle lines, even so it tiles without visible seams.",
  "Top row: 4 patches: magic circle, blue cobbles, floating lamp light, water channel.\nMiddle row: 4 tufts: a lamp post base, a crystal planter, a pile of scrolls, a bench base.\nBottom row: 6 details: a rune chip, a coin, a lens, a feather, a glowing dust, a crack."),
 ("工房（3・7・10面）","workshop","Metal workshop floor with glowing mana conduits and pipes, even so it tiles without visible seams.",
  "Top row: 4 patches: metal plate, glowing conduit, spilled mana, grate.\nMiddle row: 4 tufts: a cable coil, broken glass, a crystal crate, a toolbox.\nBottom row: 6 details: a screw, a vial, a crystal chip, a spark, a wire, a crack."),
 ("天文台（6・8・9面）","observatory","Observatory floor with a star chart mosaic, even so it tiles without visible seams.",
  "Top row: 4 patches: star chart, dark marble, floating rubble shadow, moonlight.\nMiddle row: 4 tufts: a telescope base, a pile of rubble, a globe stand, an astrolabe.\nBottom row: 6 details: a star chip, a lens, a gear, a rubble piece, a feather, a crack."),
 ("祭壇（11・12面）","altar","Gold and white stone altar floor near the sky with sun patterns, even so it tiles without visible seams.",
  "Top row: 4 patches: gold sun mosaic, white stone, cloud mist, sunburst light.\nMiddle row: 4 tufts: a golden brazier base, a broken pillar piece, a cloud wisp, an offering bowl.\nBottom row: 6 details: a gold chip, a gem, an ember, a feather, a petal, a crack."),
])
d.objects([
 ("平原","plain","mana plains: 1. a giant mana crystal (big), 2. a floating rock, 3. a glowing tree, 4. a crystal cluster, 5. a stone monolith with runes, 6. a lake rock, 7. a violet bush."),
 ("都市","city","a magic city: 1. a floating lamp, 2. a spire tower (big), 3. a magic fountain, 4. a crystal planter, 5. a bench, 6. a rune sign (no text), 7. a floating book stand."),
 ("工房","workshop","a spirit workshop: 1. a spirit incubation tank with a glowing figure (intact), 2. a mana conduit pipe junction (intact), 3. a big furnace (big), 4. a work table, 5. a crystal crate, 6. blueprint stand (no text), 7. a cable spool."),
 ("天文台","observatory","an observatory: 1. a giant telescope (big), 2. an armillary sphere, 3. a globe, 4. floating rubble pieces, 5. a star chart stand, 6. a broken pillar, 7. a lens rack."),
 ("祭壇","altar","a sky altar of the sun: 1. a golden sun altar (big), 2. a white pillar, 3. a golden brazier, 4. a long white staircase piece, 5. a cloud bank, 6. an offering bowl, 7. a sun banner."),
])
d.special("""Row 1 (things to destroy, each drawn intact and then broken next to it):
1. a glass spirit incubation tank with a glowing figure inside (intact), 2. the same tank shattered,
3. a thick glowing mana conduit pipe (intact), 4. the same conduit broken and sparking.
Row 2 (effects): 5. a floating rubble chunk (for Saturn), 6. a ring of floating rubble, 7. a small fire spirit, 8. a blue mana orb above an enemy's head (a gauge).
Row 3 (small item icon, about 48x48 pixels):
9. Spirit Core: a glowing white-gold sphere with a small sun inside.""")
d.portraits([("太陽の精霊","sun_spirit","The male artificial spirit of the sun: a radiant golden body of light and plates, a blazing sun crown, flowing flame-like hair, a red-gold mantle, a smooth blank golden mask, holding a radiant greatsword with a sun disc at the hilt, a huge sun behind him. Proud, blinding, overwhelming presence.")])
d.map("""The land is a continent overflowing with mana where humans created artificial spirits.
South: plains of violet grass and glowing crystals.
South-west: a city of blue glowing stone with floating lamps, and a workshop with spirit tanks.
West: two lakes side by side, one deep blue and one frozen pale cyan.
Center: an observatory with a giant telescope, a mana furnace, and a round garden where rubble floats in the air.
East: a research tower.
North: a long white staircase rising toward the sky and a golden altar near the sun at the top.
A faint winding path connects them. Mystic, celestial atmosphere: violet, blue mana, star silver, sun gold.""")
d.stages([
 ("mana_plain","","plains of violet grass and glowing crystals."),
 ("city_outer_wall","","blue glowing city walls with floating lamps."),
 ("spirit_workshop","（培養槽を壊す）","a workshop full of glass tanks with glowing spirits inside."),
 ("twin_lakes","（中ボス：海王星・天王星）","a deep blue lake and a frozen pale cyan lake side by side."),
 ("magic_avenue","","a main street with magic circles drawn on the ground."),
 ("star_observatory","（生き残る）","an observatory with a giant telescope under a meteor shower."),
 ("mana_furnace","","a room with a glowing mana furnace and conduits."),
 ("ring_garden","（中ボス：土星。時間内に倒す）","a round garden where rubble floats in rings in the air."),
 ("star_corridor","","a corridor with floating star charts."),
 ("research_tower","（導管を壊す）","a tower with spirit blueprints and glowing conduits."),
 ("sunrise_stairs","","a long white staircase at sunrise."),
 ("zenith_altar","（ボス：太陽の精霊）","a golden altar near the sky with a blazing sun overhead."),
])
# 2026-11-02：docs/CHAPTER10_PROMPTS.md は手で書き直した（朽ちた集落と魔力の森・白陽と褐羽）ので、ここからは保存しない
print("ch10", "手書きのため保存しない（docs/CHAPTER10_PROMPTS.md）")
