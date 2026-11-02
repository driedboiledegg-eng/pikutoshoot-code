import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from promptlib import Doc
import os
D = os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))), 'docs') + os.sep
# ━━━ 7章 ━━━
d = Doc(7, "流刑の島", "docs/CHAPTER7_PLAN.md")
d.weapons([
 "demon-thorn club: a heavy wooden club studded with sharp black thorns and bone spikes",
 "sling: a braided leather sling with a round stone in the pouch",
 "mighty bow: a huge recurve war bow of dark wood and horn, very thick string",
 "poison blowgun: a long bamboo blowgun with a small green-tipped dart",
 "obsidian blood sword: a wooden sword lined with sharp black obsidian blades, glowing faint red",
 "beast-bone hex shield: a round shield made from a huge animal skull painted with glowing purple curse marks",
 "foresight twin blades: two light curved blades with feather tassels, one pointing up and one slightly crossed",
], "Weapons of a harsh island of exiles and warrior tribes: wood, bone, stone, obsidian, feathers, rope, tribal paint:")
d.skills([
 "Poison Mist: a green toxic cloud with a skull-shaped swirl",
 "Prison: a circle of iron bars rising from the ground",
 "Ink Veil: a black ink cloud stopping arrows",
 "Lava Pool: glowing lava bubbling in a ring",
 "Execution Ground: a circle with a heavy axe falling",
 "Mimicry: a lizard fading into the background pattern",
 "Swallow Whole: huge crocodile jaws closing",
 "Deadly Swamp: a purple swamp spreading with bubbles",
 "Table of Equals: a round stone table with two seats facing each other and a balanced scale",
])
I = "Dressed as a warrior of a harsh exile island tribe: tribal paint, bone and feather ornaments, rough leather, woven fiber."
P = "Dressed as a prisoner of an exile island: rough grey prison clothes, broken iron shackles still on the limbs."
d.people("敵の部品（島の戦士・囚人）", [
 ("E-1","棍棒の戦士","human","c7_club_warrior",I,["a mane of wild hair with a bone headdress","a bare chest with red tribal paint and a fur loincloth belt","muscular arm with bone bracelets","a wrapped fist","a bone trophy"]),
 ("E-2","投石の戦士","human","c7_slinger",I,["a feather headband and braided hair","a woven fiber vest with a pouch of stones","lean arm with paint lines","a wrapped hand, closed","a pouch of round stones"]),
 ("E-3","剛弓の戦士","elf","c7_mighty_archer",I,["long hair with eagle feathers","a leather chest guard with claw marks","strong arm with a bone arm guard","a leather glove, closed fist","a quiver of long arrows"]),
 ("E-4","吹き矢の狩人","human","c7_blowgun_hunter",I,["a leaf mask headpiece with green paint","a camouflage leaf cloak","thin arm with green paint","a wrapped hand, closed","a pouch of darts"]),
 ("E-5","黒曜の剣士","human","c7_obsidian_swordsman",I,["a black obsidian-studded headband, red paint","a black leather harness with obsidian plates","arm with red blood-like paint","a wrapped fist","an obsidian shard pendant"]),
 ("E-6","骨盾の呪い師","dwarf","c7_hex_shaman",I,["a horned skull mask headpiece, braided beard with beads","a robe of furs covered with curse charms","arm with purple curse marks","a bony glove, closed fist","a bundle of curse charms"]),
 ("E-7","牢番の囚人","human","c7_prison_warden",P,["a shaved head with an iron collar","grey prison clothes with a big ring of jail keys","arm with a broken shackle","a rough hand, closed fist","a ring of jail keys"]),
 ("E-8","首切り役人の囚人","dwarf","c7_executioner",P,["a black executioner's hood, braided beard showing below","a bare chest with a leather apron and chains","huge arm with a broken shackle","a thick hand, closed fist","a heavy broken iron shackle"]),
])
d.animals("原生生物（雑魚）", [
 ("F-1","毒沼の蛙（毒霧）","c7_poison_frog","a large warty swamp frog with bright purple and green warning colors",["head","body","front leg (left)","front leg (right)","hind leg (left)","hind leg (right)","poison sac"]),
 ("F-2","墨吐きの大蛸（墨の帳）","c7_ink_octopus","a big dark purple octopus crawling on land, ink dripping",["head","body","tentacle 1","tentacle 2","tentacle 3","tentacle 4","ink sac"]),
 ("F-3","火山とかげ（溶岩溜まり）","c7_volcano_lizard","a lizard with black rocky scales and glowing lava cracks",["head","body","front leg (left)","front leg (right)","hind leg (left)","hind leg (right)","glowing tail"]),
 ("F-4","擬態とかげ（擬態）","c7_mimic_lizard","a chameleon-like lizard whose skin copies the jungle leaves, half transparent at the edges",["head","body","front leg (left)","front leg (right)","hind leg (left)","hind leg (right)","curled tail"]),
])
d.animals("中ボス（原生生物・大きい絵）", [
 ("G-1","中ボス：大顎の主","c7_great_jaw","a gigantic ancient crocodile with a huge jaw full of jagged teeth, armored back plates covered with moss",["head with huge open jaws","armored body","front leg (left)","front leg (right)","hind leg (left)","hind leg (right)","massive tail"]),
 ("G-2","中ボス：毒沼の女王","c7_swamp_queen","a gigantic serpent queen of the poison swamp, purple scales, a crown-like crest, dripping venom",["head with a crest","upper coil","middle coil","lower coil","tail tip","venom fang","crest frill"]),
], giant=True)
d.people("ボスの部品", [
 ("E-9","ボス：島のリーダー","human","c7_island_leader","The clever leader of the exile island, a negotiator rather than a brute: light practical clothes, a feathered cloak, many trade tokens from other continents.",["neat hair with a single long feather and a thin gold circlet","a light leather coat with a feathered mantle and trade tokens","light sleeve with a bracer","a fingerless glove, closed fist","a pouch of foreign coins"]),
])
d.grounds([
 ("浜（1面）","beach","Black volcanic sand beach with driftwood and foam at the edges, even so it tiles without visible seams.",
  "Top row: 4 patches: wet black sand, foam, pebble beach, tide pool.\nMiddle row: 4 tufts: driftwood, seaweed, a beached rowboat end, a broken shackle.\nBottom row: 6 details: a shell, a crab, a bone, a rope end, a stone, a crack."),
 ("密林（2・4面）","jungle","Dense jungle floor of giant fern leaves, roots and moss, even so it tiles without visible seams.",
  "Top row: 4 patches: moss, mud, fallen leaves, root tangle.\nMiddle row: 4 tufts: a fern, a mushroom cluster, a vine, a jungle flower.\nBottom row: 6 details: a beetle, a feather, a bone, a fruit, a stone, a crack."),
 ("毒沼（3・8面）","swamp","Purple toxic swamp mud with bubbles and dead twigs, even so it tiles without visible seams.",
  "Top row: 4 patches: purple mud, toxic water, cracked dry mud, green slime.\nMiddle row: 4 tufts: a dead twig, swamp reeds, a toxic mushroom, a bubbling vent.\nBottom row: 6 details: a skull, a bubble, a bone, a dead leaf, a slime drop, a crack."),
 ("火山（6・7面）","volcano","Black volcanic rock ground with thin glowing lava cracks and obsidian shards, even so it tiles without visible seams.",
  "Top row: 4 patches: lava crack, cooled black rock, ash, obsidian field.\nMiddle row: 4 tufts: a smoking vent, an obsidian cluster, a charred tree stump, a sulfur crystal.\nBottom row: 6 details: an ember, an obsidian shard, a bone, ash pile, a stone, a crack."),
 ("集落（5・9〜12面）","village","Packed earth of a tribal village with stones and wooden stakes, even so it tiles without visible seams.",
  "Top row: 4 patches: packed earth, stone circle, campfire ash, quarry gravel.\nMiddle row: 4 tufts: a wooden stake, a pile of stones, a clay pot, a drum.\nBottom row: 6 details: a feather, a bead, a broken chain link, a bone, a stone tool, a crack."),
])
d.objects([
 ("浜","beach","an exile island beach: 1. a wrecked exile ship (big), 2. driftwood, 3. a black rock, 4. a palm tree, 5. an iron cage, 6. a broken anchor, 7. a crate."),
 ("密林","jungle","a jungle: 1. a giant fern, 2. a huge tree with roots (big), 3. hanging vines, 4. a mossy rock, 5. a carnivorous plant, 6. a fallen log, 7. a bush."),
 ("毒沼","swamp","a poison swamp: 1. a dead twisted tree (big), 2. a toxic vent (intact), 3. swamp reeds, 4. a sunken totem, 5. a giant mushroom, 6. bones in mud, 7. a rotten log."),
 ("火山","volcano","a volcano foothill: 1. a smoking vent, 2. an obsidian spire (big), 3. a lava rock, 4. a charred tree, 5. a beacon tower made of wood, 6. a boulder, 7. a sulfur rock."),
 ("集落","village","a warrior tribe village and prison ruins: 1. a carved totem pole (big), 2. a straw hut, 3. a watchtower, 4. a big drum, 5. a broken prison wall, 6. a quarry stone block, 7. a round stone negotiation table."),
])
d.special("""Row 1 (things to destroy, each drawn intact and then broken next to it):
1. a toxic swamp vent puffing purple gas (intact), 2. the same vent collapsed,
3. a wooden signal beacon tower with a fire (intact), 4. the same beacon broken and smoking.
Row 2 (skill effects): 5. a circle of iron prison bars, 6. a black ink cloud, 7. a glowing lava pool ring, 8. a heavy executioner's axe stuck in the ground.
Row 3 (small item icons, about 48x48 pixels each):
9. Prisoner's Shackle: a broken iron shackle with a chain, 10. Venom Fang: a big curved purple fang.""")
d.portraits([("島のリーダー","island_leader","The clever leader of an exile island: a lean man with a single long feather in neat hair, a thin gold circlet, a feathered cloak over light leather, trade tokens from many lands, holding two light curved blades loosely, a round stone table behind him. Calm, sharp, negotiating smile.")])
d.map("""The land is a harsh volcanic island in a stormy dark sea, where exiles were sent.
South: a black sand beach with a wrecked exile ship.
South-west: a dense jungle with a big muddy river.
Center: a warrior tribe village with a watchtower and totems.
West: a purple poison swamp with dead trees.
East: black obsidian cliffs and a smoking volcano with lava rivers.
North: ruins of a stone prison and a quarry, and in the center of the island a plaza with a big round stone table.
A faint winding path connects them. Harsh, wild atmosphere: black sand, jungle green, poison purple, lava orange.""")
d.stages([
 ("exile_beach","","a black sand beach with a wrecked exile ship and broken shackles."),
 ("jungle_edge","","the edge of a jungle of giant ferns and huge trees."),
 ("miasma_marsh","（噴き出し口を壊す）","a misty marsh with purple toxic vents puffing gas."),
 ("great_jaw_river","（中ボス：大顎の主）","a wide muddy jungle river with huge crocodile tracks."),
 ("warrior_village","","a tribal warrior village with a wooden fence and a watchtower."),
 ("obsidian_cliff","","black glittering obsidian cliffs above a dark sea."),
 ("volcano_foot","（狼煙台を壊す）","a volcano foothill with lava rivers and wooden beacon towers."),
 ("deep_swamp","（中ボス：毒沼の女王）","a deep purple poison swamp with dead twisted trees."),
 ("prison_quarry","","a stone quarry with chains and stone blocks worked by prisoners."),
 ("prison_ruins","（生き残る）","ruined stone prison walls with broken cells."),
 ("chief_plaza","","a plaza of carved totem poles."),
 ("table_of_equals","（ボス：島のリーダー）","a huge round stone table at the center of the island under a stormy sky."),
])
print("ch7", d.save(D + "CHAPTER7_PROMPTS.md"))

# ━━━ 8章 ━━━
d = Doc(8, "教皇国の岩場", "docs/CHAPTER8_PLAN.md")
d.weapons([
 "training knuckles: blood-red iron knuckle gauntlets wrapped in cloth",
 "great shield of salvation: a tall red and gold shield with a hand-and-sun holy emblem, glowing faint red",
 "giant-beast bone hammer: a huge hammer whose head is a giant creature's bone, red cloth wrapped",
 "vigil javelin: a slim red javelin with a small bell tied near the tip",
 "sandstorm chakram: a round bladed ring with sand swirling around it, red edges",
 "chain of oaths: a red chain with prayer beads and a hook at the end",
 "true giant-beast bone hammer: an even larger bone hammer with glowing red cracks and gold bands",
 "true great shield of salvation: a massive gold shield with a radiant red sun emblem",
 "fist of the war god: huge golden gauntlets with blood-red gems and a sun emblem",
], "Holy weapons of a desert theocracy that worships a war god: sandstone, gold, red cloth, bone, blood-red glow:")
d.skills([
 "Blood Pact: a drop of blood turning into a blue mana orb",
 "Blood Blade: a blade dripping red with a bleeding aura",
 "Vampiric Mist: a red mist drawing life streams toward a hand",
 "Descent of the War God: a giant golden fist descending from the sky",
 "Sleepless Vigil: an open eye with a burning candle and no sleep",
 "Salvation: a golden hand lifting a fallen figure with light",
 "Trial of the War God: a ring of fire with crossed fists in the center",
])
T = "Dressed as a member of a desert theocracy that worships a war god: sandstone-colored cloth, red sashes, gold sun emblems, strong trained bodies."
d.people("敵の部品（雑魚）", [
 ("E-1","修行僧","human","c8_monk",T,["a shaved head with a red headband","a bare muscular chest with a red sash and prayer beads","muscular arm with cloth wraps","a cloth-wrapped fist","prayer beads"]),
 ("E-2","守護僧","dwarf","c8_guardian_monk",T,["a sun-crested helmet, a grey braided beard","a red and gold robe over chain mail","thick arm with a gold cuff","a heavy glove, closed fist","a small holy relic"]),
 ("E-3","戦司祭","dwarf","c8_war_priest",T,["a bone-crowned hood, a red braided beard","a heavy robe decorated with giant creature bones","arm with bone bracers","a heavy glove, closed fist","a bone charm"]),
 ("E-4","修練院の鍛冶","dwarf","c8_temple_smith",T,["a leather cap with a sun badge, a black braided beard","a leather apron over a red robe, chains across the chest","sooty arm","a heavy glove, closed fist","a small hammer"]),
 ("E-5","巡回兵","human","c8_patrol",T,["a sand-colored turban with a face veil","a light sand armor with a red sash and a bell","sleeve with a bracer","a glove, closed fist","a small bell"]),
 ("E-6","砂漠の狩人","human","c8_desert_hunter",T,["a hooded desert scarf with goggles","a sand cloak with chakram holsters","wrapped sleeve","a wrapped hand, closed","a water skin"]),
 ("E-7","町の人（人間）","human","c8_townsman",T,["a simple head wrap","a plain tunic over a trained body with a red sash","bare arm","a wrapped fist","a basket"]),
 ("E-8","町の人（ドワーフ）","dwarf","c8_town_dwarf",T,["a cloth cap, a braided beard","a work tunic with a red sash","thick bare arm","a thick fist","a small toolbag"]),
 ("E-9","血の司祭","human","c8_blood_priest",T,["a red hood with a blood-drop emblem","a deep red priest robe with gold trim","red sleeve","a red glove, closed fist","a small chalice"]),
 ("E-10","血の司教","human","c8_blood_bishop",T,["a tall red mitre with a blood-drop","a heavy red and black bishop robe","wide sleeve","a red glove, closed fist","a censer with red smoke"]),
 ("E-11","血の祈り手","dwarf","c8_blood_supplicant",T,["a red veil, a braided beard","a red robe with blood-stained bandages","bandaged arm","a bandaged fist","a ritual knife sheath"]),
 ("E-12","武神の巫女","human","c8_war_shrine_maiden",T,["long hair with a golden sun crown","a white and red shrine robe with gold sun patterns","flowing sleeve","a white glove, closed fist","a golden bell"]),
 ("E-13","不眠の行者","human","c8_sleepless_ascetic",T,["a gaunt shaved head with wide-open black hole and dark rings","a thin ragged robe with a lit candle on the shoulder","thin arm","a thin hand, closed fist","a candle"]),
 ("E-14","救済の尼僧","dwarf","c8_salvation_nun",T,["a white veil, a short braided beard","a white nun robe with a gold hand emblem","white sleeve","a white glove, closed fist","a bandage roll"]),
])
d.people("中ボス・ボスの部品", [
 ("E-15","中ボス：修練院の長","dwarf","c8_training_head",T+" The huge head of the training temple, larger and more decorated.",["a great bone crown helmet, a long white braided beard","heavy gold and red armor with giant bones","massive arm with bone plates","a huge gauntlet, closed fist","a big bone relic"]),
 ("E-16","中ボス：枢機卿","human","c8_cardinal",T+" A tall, stern cardinal, more decorated.",["a red cardinal hat with a gold sun","a long red and gold cardinal robe with a large sun emblem","wide red sleeve","a gold-ringed glove, closed fist","a blood-red chalice"]),
 ("E-17","ボス：教皇","human","c8_pope",T+" The pope of the war god: a towering, extremely muscular figure in holy vestments, the strongest of all.",["a tall golden papal crown with a sun, a stern presence","massive bare muscular chest under a white and gold open vestment","huge muscular arm with gold bands","a huge golden gauntlet, closed fist","prayer beads of gold"]),
])
d.grounds([
 ("砂地（1面）","sand","Desert sand with scattered flat stones near a rock gate, even so it tiles without visible seams.",
  "Top row: 4 patches: rippled sand, flat stones, dry grass, footprints.\nMiddle row: 4 tufts: a desert shrub, a rock, a sand drift, a cactus-like plant.\nBottom row: 6 details: a bone, a bell, a coin, a broken pot shard, a pebble, a crack."),
 ("岩場（2・4・9面）","rocks","Red-brown rocky ground with cracks, even so it tiles without visible seams.",
  "Top row: 4 patches: red rock, gravel, cracked stone, red spring water.\nMiddle row: 4 tufts: a boulder, a dry bush, a rock spire base, a pile of stones.\nBottom row: 6 details: a pebble, a bone, a prayer bead, a feather, a blood drop, a crack."),
 ("荒野（3・7面）","wasteland","Cracked dry wasteland earth under harsh sun, even so it tiles without visible seams.",
  "Top row: 4 patches: cracked earth, dust, sun-bleached stone, giant bone fragment.\nMiddle row: 4 tufts: a dead shrub, a skull of a beast, a stone marker, a sand drift.\nBottom row: 6 details: a pebble, a bone, a feather, a broken bell, a coin, a crack."),
 ("町（5・6面）","town","Sun-dried brick streets of a desert town, even so it tiles without visible seams.",
  "Top row: 4 patches: brick paving, sand on bricks, shade under awning, training mat.\nMiddle row: 4 tufts: a clay pot, a pile of bricks, a water jar, a training dummy base.\nBottom row: 6 details: a date fruit, a coin, a bead, a cloth scrap, a nail, a crack."),
 ("大聖堂（8・10〜12面）","cathedral","White stone cathedral floor with gold sun patterns, even so it tiles without visible seams.",
  "Top row: 4 patches: gold sun mosaic, white marble, red carpet, candle light.\nMiddle row: 4 tufts: a candle stand base, a chalice altar base, a broken statue piece, a prayer cushion.\nBottom row: 6 details: a gold coin, a bead, a petal, a blood drop, a gem, a crack."),
])
d.objects([
 ("砂地","sand","a desert border: 1. a rock-carved border gate (big), 2. a sandstone pillar, 3. a camel-like cart, 4. a stone sign (no text), 5. a desert shrub, 6. a boulder, 7. a water well."),
 ("岩場","rocks","a rocky desert: 1. a red rock spire (big), 2. a cave entrance, 3. a boulder, 4. a red spring pool, 5. a prayer flag pole, 6. a dead tree, 7. stacked stones."),
 ("荒野","wasteland","a holy wasteland: 1. a giant beast skeleton rib cage (big), 2. a giant skull, 3. a stone pilgrimage marker, 4. a warning bell tower, 5. a dead shrub, 6. a stone altar, 7. a broken pillar."),
 ("町","town","a desert temple town: 1. a sun-dried brick house (big), 2. a market awning, 3. a forge and anvil, 4. a training dummy, 5. a water jar stack, 6. a palm tree, 7. a stone bench."),
 ("大聖堂","cathedral","a war god cathedral: 1. a giant war god statue (big), 2. a tall candle stand, 3. a chalice altar, 4. a gold pillar, 5. a red banner with a sun, 6. a prayer bench, 7. a brazier."),
])
d.special("""Row 1 (things to destroy, each drawn intact and then broken next to it):
1. a bronze warning bell hanging in a stone frame (intact), 2. the same bell cracked and fallen,
3. a stone chalice altar with a red glowing chalice (intact), 4. the same altar shattered.
Row 2 (skill and weapon effects): 5. a ground crack glowing red, 6. a red blood mist cloud, 7. a giant golden fist of light.
Row 3 (small item icons, about 48x48 pixels each):
8. Blood Chalice: a gold chalice filled with glowing red, 9. War God's Beads: gold prayer beads with a red sun bead.""")
d.portraits([("教皇","pope","The pope of a war god religion: a towering, extremely muscular man in a white and gold open vestment, a tall golden papal crown with a sun, huge golden gauntlets, standing before a giant war god statue. Stern, overwhelming, righteous presence.")])
d.map("""The land is a harsh desert theocracy of red rocks and sand under a blazing sun.
South: a rock-carved border gate in sandstone mountains.
South-west: a dry red canyon and a pilgrimage road with stone markers.
West: a temple of training on a rocky mountain.
Center: a sun-dried brick town with forges.
East: a sacred valley of giant beast skeletons.
North-east: a red spring in a rocky cave.
North: a huge white and gold cathedral with a giant war god statue.
A faint winding path connects them. Harsh, holy atmosphere: sand gold, rock red, white stone, blood red.""")
d.stages([
 ("sand_gate","","a border gate carved into sandstone mountains."),
 ("dry_canyon","","a dry red rock canyon road."),
 ("pilgrim_road","（生き残る）","a pilgrimage road with stone markers in a sandstorm."),
 ("training_temple","（中ボス：修練院の長）","a training temple built on a rocky mountain."),
 ("rock_town","","a sun-dried brick town with awnings."),
 ("forge_grounds","","temple forges and anvils with chains."),
 ("bone_valley","（警鐘を壊す）","a sacred valley of giant beast skeletons with warning bells."),
 ("cathedral_court","（中ボス：枢機卿）","a wide white stone cathedral forecourt."),
 ("blood_spring","","a red spring in a rocky cave."),
 ("chalice_hall","（聖杯の台を壊す）","a cave hall lined with chalice altars glowing red."),
 ("cathedral_corridor","","a cathedral corridor lined with war god statues."),
 ("war_god_hall","（ボス：教皇）","a grand hall before a giant war god statue."),
])
print("ch8", d.save(D + "CHAPTER8_PROMPTS.md"))
