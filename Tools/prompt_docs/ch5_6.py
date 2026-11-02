import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from promptlib import Doc
import os
D = os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))), 'docs') + os.sep
# ━━━ 5章 ━━━
d = Doc(5, "学問の大陸", "docs/CHAPTER5_PLAN.md")
d.weapons([
 "fire staff: a student's wooden staff topped with a red crystal wrapped in a small flame",
 "ice staff: a slender silver staff topped with a pale blue ice crystal and frost",
 "beam staff: a straight white staff with a glowing lens at the tip that shoots light",
 "orbiting star grimoire: an open spellbook with three small glowing orbs circling above it",
 "lance: a long knight's jousting lance with a steel tip and a cone-shaped hand guard",
 "monk's ringed staff: a priest's staff with metal rings on top and a small holy symbol",
 "taunting great shield: a large kite shield painted with a bold red target emblem",
 "barrier grimoire: a thick book with a glowing hexagon barrier panel floating above it",
 "gale sword: a slim swift longsword with wind lines along the blade",
 "inferno staff: an ornate staff with a large burning red crystal and fire spiraling around it",
 "saint's ringed staff: a gold ringed staff with a halo-shaped top and a bright holy glow",
 "immovable great shield: a huge tower shield of white steel with a gold anchor emblem",
 "commander's lance: a royal lance with gold trim, a blue pennant and a crest on the guard",
 "star-reading grimoire: a dark blue grimoire covered in constellations with six glowing orbs connected by lines",
 "crimson great scythe: a huge scythe with a curved blood-red blade and a black handle, dripping red glow",
], "Fantasy kingdom weapons of a scholarly royal land: polished steel, white and blue cloth, gold trim, magic crystals:")
d.skills([
 "Silence: a closed mouth sealed with a glowing lock rune over a scroll",
 "Dispel: a shattering magic circle with fragments flying away",
 "Freezing Chant: a magic circle with ice crystals growing and a frozen figure",
 "Double Chant: two identical magic circles stacked, one echoing the other",
 "Chant Chain: a chain of small glowing runes linked in a loop",
 "Mana Spring: a glowing blue fountain overflowing with sparkling mana",
 "Mana Reflect: a glowing mirror bouncing a magic bolt back",
 "Sword Volley: many swords striking forward together in a fan",
 "Gun Volley: many arrows and bolts flying together in a wave",
 "Waxing and Waning: a moon half full and half new, glowing silver and dark",
])
K5 = "Dressed in the style of a scholarly fantasy kingdom (blue and white cloth, polished steel, books, gold trim)."
d.people("敵の部品（雑魚）", [
 ("E-1","王国の兵（剣）","human","c5_soldier_sword",K5,["a round steel kettle helmet with a blue plume","a blue tabard with a white tower emblem over chain mail","blue sleeve with a steel shoulder plate","a leather gauntlet, closed fist","a small belt pouch"]),
 ("E-2","王国の兵（槍）","human","c5_soldier_spear",K5,["an open steel helmet with cheek guards","a padded blue gambeson with a white tower emblem","padded sleeve","a leather glove, closed fist","a water flask"]),
 ("E-3","王国の兵（盾）","human","c5_soldier_shield",K5,["a full steel helmet with a narrow visor","heavy plate breastplate with a blue sash","steel arm plate","a steel gauntlet, closed fist","a small horn on a strap"]),
 ("E-4","王国の兵（弓）","human","c5_soldier_bow",K5,["a blue feathered cap","a light leather jerkin with a blue cape and a quiver strap","light sleeve with a bracer","a thin archer's glove, closed fist","a bundle of arrows"]),
 ("E-5","学院の学生（炎）","human","c5_student_fire",K5,["a short student's cap with a red tassel","a red-trimmed academy robe with a crest","wide robe sleeve","a fingerless glove, closed fist","a small book on a chain"]),
 ("E-6","学院の学生（氷）","elf","c5_student_ice",K5,["silver hair in a braid with a blue student's cap","a blue-trimmed academy robe with a snowflake pin","wide robe sleeve","a fingerless glove, closed fist","a vial of frost"]),
 ("E-7","学院の研究者","human","c5_researcher",K5,["round spectacles-like lenses over the black hole, messy hair","a long white lab robe over a vest, a pocket full of pens","rolled-up sleeve","a thin glove, closed fist","a measuring compass"]),
 ("E-8","上級の学生","elf","c5_senior_student",K5,["long hair with a star-shaped hair clip","an elegant navy academy robe with silver stars","star-embroidered sleeve","a silver glove, closed fist","a tiny orrery charm"]),
 ("E-9","学院の守衛","dwarf","c5_academy_guard",K5,["a square helmet with the academy crest, grey braided beard","heavy blue coat with brass buttons and a big key ring","thick sleeve","a heavy glove, closed fist","a lantern"]),
 ("E-10","騎士","human","c5_knight",K5,["a great helm with a blue crest plume","full plate armor with a blue surcoat and a white tower emblem","plated arm","a plate gauntlet, closed fist","a small shield emblem badge"]),
 ("E-11","僧侶の冒険者","human","c5_adventurer_priest",K5,["a white hood with a holy symbol","a white priest robe with a travel cloak","robe sleeve","a white glove, closed fist","a small prayer book"]),
 ("E-12","重装の冒険者","dwarf","c5_adventurer_tank",K5,["a battered horned helmet, red braided beard","dented mismatched plate armor with adventurer's straps","thick arm plate","a big iron gauntlet, closed fist","a bedroll"]),
 ("E-13","沈黙の司書","elf","c5_librarian",K5,["a dark hood, a finger raised to the black hole as if to say hush","a dark green librarian robe with many keys","robe sleeve","a glove, closed fist","a heavy chained book"]),
 ("E-14","解呪師","human","c5_dispeller",K5,["a pointed grey hat with a broken-circle emblem","a grey robe with talismans pinned on it","sleeve with talismans","a glove, closed fist","a pouch of salt"]),
 ("E-15","氷結の術士","elf","c5_frost_mage",K5,["a white hood rimmed with frost","a pale blue robe with ice crystal patterns","frosted sleeve","a white glove, closed fist","an ice crystal pendant"]),
 ("E-16","詠唱の研究者","human","c5_chant_researcher",K5,["a tall hat with two small magic circles floating around it","a purple robe covered with written runes","rune sleeve","a glove, closed fist","a scroll case"]),
 ("E-17","魔力の研究者","elf","c5_mana_researcher",K5,["long hair with a small glowing blue crystal circlet","a blue robe with a bubbling mana flask holder","sleeve with flask straps","a glove, closed fist","a glowing mana flask"]),
 ("E-18","反射の研究者","human","c5_reflect_researcher",K5,["a mirror-like visor over the black hole","a silver robe with small round mirrors sewn on","mirrored sleeve","a silver glove, closed fist","a hand mirror"]),
 ("E-19","剣術の門下生","human","c5_sword_pupil",K5,["a headband with the academy crest","a white training gi-like tunic with a blue sash","bare forearm with wraps","a wrapped fist","a wooden practice sword charm"]),
 ("E-20","射撃の門下生","human","c5_shooting_pupil",K5,["a short cap with goggles","a fitted blue shooting jacket with a quiver","sleeve with an arm guard","a shooting glove, closed fist","a bundle of bolts"]),
])
d.people("中ボス・ボスの部品", [
 ("E-21","中ボス：冒険者パーティの剣士","human","c5_party_swordsman",K5+" A confident hero-like adventurer, more decorated than ordinary soldiers.",["windswept hair with a red headband","a light blue breastplate over a red scarf and travel coat","sleeve with a steel vambrace","a fingerless leather glove, closed fist","a small adventurer's guild badge"]),
 ("E-22","中ボス：冒険者パーティの魔法使い","elf","c5_party_mage",K5+" A proud adventurer mage.",["a big pointed witch hat with a red ribbon","a deep red robe with gold embroidery and round glasses hanging on a chain","wide red sleeve","a red glove, closed fist","a pair of wise-looking spectacles"]),
 ("E-23","中ボス：冒険者パーティの僧侶","human","c5_party_priest",K5+" A gentle adventurer cleric.",["a white and gold mitre-like hood","a white and gold cleric robe with a large holy symbol","gold-trimmed sleeve","a white glove, closed fist","a censer"]),
 ("E-24","中ボス：冒険者パーティの重装","dwarf","c5_party_tank",K5+" A giant veteran adventurer tank.",["a massive full helmet with an anchor crest, a huge braided beard","enormous white steel plate armor","huge arm plate","a huge gauntlet, closed fist","a big tankard"]),
 ("E-25","中ボス：騎士団長","human","c5_knight_commander",K5+" The proud commander of the royal knights, larger and more decorated than ordinary knights.",["a gold-crested great helm with a long blue plume","ornate blue and gold plate armor with a royal cape","gold-trimmed plated arm","a gold-trimmed gauntlet, closed fist","a commander's medal"]),
])
d.people("ボス：人工精霊の少女（2枚）", [
 ("E-26","ボス：人工精霊の少女（第1段階）","spirit","c5_moon_girl","A small girl-shaped artificial spirit with the motif of the moon: silver-white glowing body, long silver hair, a crescent moon halo, a flowing dark blue dress with star patterns.",["silver hair with a crescent moon halo, a blank faceless mask","a dark blue starry dress top with a glowing crescent on the chest","slender glowing arm","small glowing hand, closed","a tiny moon charm"]),
 ("E-27","ボス：人工精霊の少女（第2段階・片腕を失った姿）","spirit","c5_moon_girl_broken","The same moon spirit girl after a fierce battle: her left arm is lost at the shoulder (only a broken glowing stump with cracks of red light), the dress torn, the halo cracked and tinted crimson.",["silver hair with a cracked crimson crescent halo, a cracked blank mask","a torn dark blue dress top with the left shoulder broken and red cracks","the remaining right arm, glowing","small glowing hand, closed","a broken moon charm (the left arm part is missing, draw only one arm for parts 3 and 5; for parts 4 and 6 draw a broken shoulder stump and nothing)"]),
], note="少女は第1段階と第2段階で別の絵。第2段階は片腕を失った姿（部品の4と6は、折れた肩の付け根だけにする）。")
d.animals("動物", [("F-1","使い魔の梟（小さな灯）","c5_familiar_owl","a wise grey owl with a tiny glowing lantern charm around its neck, wings spread",["head","body","left wing","right wing","left foot","right foot","tail feathers"])])
d.grounds([
 ("街道（1・2・5・8面）","road","A stone road through golden wheat fields seen from above: worn flagstones, wheat at the edges, even so it tiles without visible seams.",
  "Top row: 4 broad patches: wheat field, packed dirt, worn flagstones, sandy training ground.\nMiddle row: 4 tufts: wheat sheaf, wildflowers, a small stone, a cart rut.\nBottom row: 6 details: a horseshoe, a dropped arrow, a coin, a feather, a milestone chip, a puddle."),
 ("町（3・4面）","town","Dirt streets and wooden boardwalks of a lively town seen from above, even so it tiles without visible seams.",
  "Top row: 4 broad patches: wooden boardwalk, muddy street, straw, lantern light pool.\nMiddle row: 4 tufts: a small crate, a hay pile, a barrel lid, flowers in a pot.\nBottom row: 6 details: a dropped mug, a playing card, a nail, a cork, a coin, a crack."),
 ("学院（6・7面）","academy","Academy courtyard stone tiles with faint glowing magic circle lines, even so it tiles without visible seams.",
  "Top row: 4 broad patches: faint magic circle, mossy tiles, polished marble, spilled ink.\nMiddle row: 4 tufts: a stack of books, a broken staff, a potted magic plant, crystal shards.\nBottom row: 6 details: a quill, a torn page (no text), a lens, a chalk mark, a candle stub, a rune stone."),
 ("城下町（9・10面）","capital","White stone streets of a royal capital with blue banners' shadows, even so it tiles without visible seams.",
  "Top row: 4 broad patches: white cobblestones, market awning shade, flower bed, fountain water.\nMiddle row: 4 tufts: a fruit basket, a flower pot, a small statue base, a pile of sacks.\nBottom row: 6 details: an apple, a ribbon, a coin, a dropped glove, a petal, a crack."),
 ("王城（11・12面）","castle","Royal castle floor of polished marble with a red carpet strip, even so it tiles without visible seams.",
  "Top row: 4 broad patches: red carpet, marble with gold inlay, moonlit window light, dark stone.\nMiddle row: 4 tufts: a candelabra base, a fallen banner, a vase, a suit-of-armor base.\nBottom row: 6 details: a gold thread, a gem, a broken glass, a rose petal, a key, a crack."),
])
d.objects([
 ("街道","road","a kingdom road: 1. a milestone, 2. a wheat sheaf stack, 3. a wooden signpost (no text), 4. a stone bridge rail, 5. a watchtower (big), 6. an oak tree, 7. a broken cart."),
 ("町","town","an adventurer town: 1. a tavern sign (no text), 2. a hay cart, 3. a well, 4. barrels, 5. a quest board with blank papers, 6. a timber house (big), 7. a lantern post."),
 ("学院","academy","a magic academy: 1. a tall bookshelf, 2. a fountain with a magic crystal, 3. a lecture podium, 4. a telescope, 5. a statue of a scholar, 6. an academy tower (big), 7. a floating rune stone."),
 ("城下町","capital","a royal capital: 1. a market stall with fruit, 2. a flower cart, 3. a lamp post with a blue banner, 4. a stone fountain, 5. a bench, 6. a white townhouse (big), 7. a royal guard post."),
 ("王城","castle","a royal castle: 1. a suit of armor on a stand, 2. a tall candelabra, 3. a portrait frame (blank), 4. a throne-like chair, 5. a pillar with a blue banner, 6. a castle gate portcullis (big), 7. a vase of roses."),
])
d.special("""Row 1 (things to destroy, each drawn intact and then broken next to it):
1. a tall forbidden bookshelf chained shut with glowing purple runes (intact), 2. the same bookshelf broken with scattered books,
3. a portcullis winch: a big wooden wheel with chains on a stone frame (intact), 4. the same winch smashed.
Row 2 (skill and weapon effects):
5. a floating hexagon barrier panel of light, 6. a glowing red-and-dark crescent moon emblem, 7. three small glowing star orbs linked by lines.
Row 3 (small item icons, about 48x48 pixels each):
8. Sage's Spectacles: round gold spectacles with a small blue gem,
9. Mana Crystal: a glowing blue crystal on a silver chain.""")
d.portraits([
 ("人工精霊の少女","moon_girl","A small artificial spirit girl with the motif of the moon: silver-white glowing body, long silver hair, a crescent moon halo, a dark blue starry dress, a smooth blank faceless mask, holding a dark blue grimoire with six glowing orbs around her. Quiet, cold, lonely atmosphere."),
 ("騎士団長","knight_commander","The proud commander of the royal knights: ornate blue and gold plate armor, a royal cape, a gold-crested great helm held under one arm (the face hidden in shadow), a long lance planted beside him. Noble, stern atmosphere."),
])
d.map("""The land is a green royal kingdom of scholars and knights, surrounded by a calm blue sea.
South: golden wheat fields crossed by a stone road, a border checkpoint with a watchtower.
South-west: a lively adventurer town with a wooden arena.
Center: a white walled royal capital with blue banners, and beside it a magic academy with many towers and a tall library tower.
Center-east: a sandy knights' training ground with flags.
North: a white royal castle on a hill with a very tall moon-viewing tower under a big full moon.
A faint winding path connects the fields, the town, the capital, the academy and the castle. Bright, noble atmosphere: wheat gold, royal blue, white stone, silver moonlight.""")
d.stages([
 ("royal_road","","a stone road between golden wheat fields, a milestone and distant white walls."),
 ("border_gate","","a stone border checkpoint with a watchtower and a lowered barrier."),
 ("night_inn_town","（生き残る）","a small inn town at night with warm lanterns and shadows of attackers."),
 ("guild_arena","（中ボス：冒険者パーティ）","a wooden-fenced adventurer guild arena with banners and cheering stands."),
 ("capital_wall","","tall white city walls with a drawbridge and blue banners."),
 ("academy_gate","","the gate of a magic academy with many towers and a fountain."),
 ("library_tower","（書架を壊す）","a tall library tower full of bookshelves and chained forbidden books glowing purple."),
 ("training_ground","（中ボス：騎士団長）","a sandy knights' training ground with flags, practice dummies and lances on racks."),
 ("capital_street","","a white stone main street with market stalls and blue banners."),
 ("castle_gate","（巻き上げ機を壊す）","the huge royal castle gate with a lowered portcullis and big winches."),
 ("castle_corridor","","a royal corridor with a red carpet, portraits and suits of armor."),
 ("moon_tower","（ボス：人工精霊の少女）","the top of a tall castle tower under a huge full moon and stars."),
])
print("ch5", d.save(D + "CHAPTER5_PROMPTS.md"))

# ━━━ 6章 ━━━
d = Doc(6, "商人の大陸", "docs/CHAPTER6_PLAN.md")
d.weapons([
 "twin swords: a pair of short curved swords crossed, simple and fast",
 "iaito: a katana-like sword in a black lacquered scabbard, the blade half drawn",
 "magic halberd: a halberd with an axe blade and spear tip glowing faint blue runes",
 "parrying buckler: a small round steel buckler with a spiked center",
 "coin bag: a fat leather pouch of gold coins tied with a cord, coins spilling",
 "hidden dagger: a slim black throwing dagger with a curved hooked tip",
 "binding chain: a heavy chain with a shackle at each end",
 "long spear: a very long plain spear with a leaf-shaped steel tip and a red tassel",
 "twin conqueror greatswords: two huge greatswords crossed, red hilts with fist emblems",
 "shadow dagger: a black dagger trailing dark smoke, an eye emblem on the hilt",
 "chains of judgment: heavy white chains with three shackles and a scale-of-justice lock",
 "spiral spear: a spear with a twisted drill-like spiral tip and blue star emblem",
], "Weapons of a rich merchant continent and its mercenary companies: steel, brass, leather, gold coins, colored cloth:")
d.skills([
 "Hire Mercenaries: a hand dropping gold coins and two mercenary silhouettes appearing",
 "Golden Shield: a shield made of stacked gold coins blocking a blow",
 "Jackpot: a spinning gold coin with sparkles and doubled coins",
 "Proof of Strength: a red fist emblem growing larger with each stack",
 "Shadow Stitch: dark needles pinning a shadow to the ground",
 "Execution of Justice: a white scale of justice tipping with a falling blade",
 "Elite Few: three sharp blue stars in a tight formation",
 "Lavish Feast: a gold coin rain over a banquet with raised goblets",
])
M = "Dressed as a sea-port mercenary of a merchant continent (leather, cloth, steel)."
def comp(color, emblem): return f"{M} The mercenary company colors are {color} with a {emblem} emblem."
R = comp("red", "clenched fist"); B = comp("blue", "four-pointed star"); K = comp("black", "single open eye"); W = comp("white", "scale of justice")
d.people("敵の部品（雑魚＝4つの傭兵団の団員）", [
 ("E-1","実力主義の双剣の団員","human","c6_red_twinblade",R,["a red bandana and scarred bare head","a red sleeveless vest with a fist emblem over bare arms","muscular bare arm with a red wrap","a wrapped fist","a coin purse"]),
 ("E-2","実力主義の博徒の団員","human","c6_red_gambler",R,["a red wide-brim hat with a playing card tucked in","a flashy red coat with a fist emblem and dice charms","red sleeve with gold buttons","a ringed glove, closed fist","a pair of dice"]),
 ("E-3","実力主義の勧誘係","human","c6_red_recruiter",R,["a red cap with a feather","a red waistcoat with a fist emblem and a rolled contract","red sleeve","a glove, closed fist","a rolled contract scroll"]),
 ("E-4","少数精鋭の居合の団員","elf","c6_blue_iai",B,["long hair tied high with a blue ribbon","a blue fitted coat with a star emblem, calm and precise","blue sleeve with a wrist guard","a thin glove, closed fist","a small whetstone"]),
 ("E-5","少数精鋭の魔法剣士の団員","elf","c6_blue_spellblade",B,["short silver hair with a blue star hairpin","a blue light armor coat with glowing star runes","rune sleeve","a blue glove, closed fist","a rune charm"]),
 ("E-6","隠密の掏摸の団員","human","c6_black_pickpocket",K,["a black hood and mask with an eye emblem","a black close-fitting jacket with many small pockets","black sleeve","a black glove, closed fist","a stolen coin pouch"]),
 ("E-7","隠密の短剣使いの団員","human","c6_black_knifer",K,["a black hood with a red eye emblem","black leather armor with knife sheaths across the chest","black sleeve with straps","a black glove, closed fist","a small smoke bomb"]),
 ("E-8","正義の盾の団員","dwarf","c6_white_shield",W,["a white helmet with a scale emblem, a red braided beard","white tabard over chain mail with a scale emblem","white sleeve with a steel cuff","a steel glove, closed fist","a small prayer bead"]),
 ("E-9","正義の金庫番の団員","dwarf","c6_white_vaultkeeper",W,["a white cap with a key emblem, a grey braided beard","a heavy white coat with a huge ring of keys","thick sleeve","a heavy glove, closed fist","a ledger book"]),
 ("E-10","正義の鼓手の団員","human","c6_white_drummer",W,["a white shako hat with a plume","a white marching jacket with a scale emblem and a drum strap","white sleeve with braids","a white glove, closed fist","drumsticks"]),
])
d.people("中ボス・ボスの部品（幹部4・団長4・会長）", [
 ("E-11","中ボス：実力主義の幹部","human","c6_red_officer",R+" A big muscular officer.",["a red horned helmet, scarred","a red heavy coat with a big fist emblem and fur collar","huge bare arm with red wraps","a huge wrapped fist","a trophy belt"]),
 ("E-12","中ボス：少数精鋭の幹部","elf","c6_blue_officer",B+" A cool, elegant officer.",["long silver hair with a blue star circlet","a blue long coat with silver star embroidery","elegant blue sleeve","a silver glove, closed fist","a small hourglass"]),
 ("E-13","中ボス：隠密の幹部","human","c6_black_officer",K+" A mysterious officer.",["a black hood and a mask with a large eye emblem","a black long coat lined with hidden knives","black sleeve with straps","a black glove, closed fist","a ring of lock picks and keys"]),
 ("E-14","中ボス：正義の幹部","dwarf","c6_white_officer",W+" A stern officer.",["a white great helm with a scale crest, a white braided beard","white plate armor with a large scale emblem","white plated arm","a white gauntlet, closed fist","a small mirror pendant"]),
 ("E-15","ボス戦：実力主義の団長","human","c6_red_leader",R+" The towering leader of the company, more decorated than anyone in it.",["a crowned red horned helmet","red and gold heavy armor with a huge fist emblem and a fur mantle","massive red-armored arm","a huge gauntlet, closed fist","a champion's belt"]),
 ("E-16","ボス戦：隠密の団長","human","c6_black_leader",K+" The shadowy leader of the company.",["a black hood with a glowing eye emblem and a smoke-like scarf","a black cloak that seems to melt into smoke","shadowy sleeve","a black clawed glove, closed fist","a vial of black smoke"]),
 ("E-17","ボス戦：正義の団長","dwarf","c6_white_leader",W+" The grim leader of the company, with a twisted sense of justice.",["a white executioner-like hood with a scale crest, a white braided beard","white and gold armor with chains wrapped around","white plated arm with chains","a white gauntlet, closed fist","a judge's gavel"]),
 ("E-18","ボス戦：少数精鋭の団長","elf","c6_blue_leader",B+" The calm master of the company.",["long hair with a blue star crown","a blue and silver master's coat with a big star emblem","elegant sleeve with silver stars","a silver glove, closed fist","a blue star medal"]),
 ("E-19","ボス：商会の会長","human","c6_guild_master","Dressed as the richest merchant of the continent: a plump figure in luxurious clothes, rings on every finger, a gold chain of office.",["a tall velvet hat with a gold coin badge","a purple and gold velvet coat with a fur collar and a heavy gold chain","velvet sleeve with gold cuffs","a ringed glove, closed fist","a jeweled necklace"]),
])
d.animals("動物", [
 ("F-1","港の番犬（遠吠え）","c6_harbor_dog","a big scruffy harbor guard dog with a spiked collar",["head","body","front leg (left)","front leg (right)","hind leg (left)","hind leg (right)","tail"]),
 ("F-2","かもめ（黒羽の群れ）","c6_seagull","a big white and grey seagull with spread wings",["head","body","left wing","right wing","left foot","right foot","tail feathers"]),
])
d.grounds([
 ("港（1面）","harbor","Wooden harbor boardwalk planks over dark sea water at the edges, ropes and salt stains, even so it tiles without visible seams.",
  "Top row: 4 patches: wet planks, sea water gap, coiled rope area, fishing net.\nMiddle row: 4 tufts: a crate, a pile of nets, a fish basket, a barrel.\nBottom row: 6 details: a fish, a shell, a rusty hook, a coin, a feather, a crack."),
 ("市場（2・3・4面）","market","Busy market ground of packed dirt and stone with straw, even so it tiles without visible seams.",
  "Top row: 4 patches: straw, stone pavement, spilled grain, wet fish stall floor.\nMiddle row: 4 tufts: a sack of grain, a fruit crate, a pile of cabbages, a stack of baskets.\nBottom row: 6 details: an apple core, a coin, a broken pot shard, a ribbon, a nail, a crack."),
 ("運河（5・6面）","canal","Stone streets beside narrow canals with water strips, even so it tiles without visible seams.",
  "Top row: 4 patches: canal water, mossy stone edge, clean cobbles, bridge stones.\nMiddle row: 4 tufts: a mooring post, a flower box, a small boat end, a pile of crates.\nBottom row: 6 details: a lily pad, a coin, a rope end, a lost glove, a cork, a crack."),
 ("裏通り（7・8・9面）","backstreet","Dark narrow backstreet cobbles with puddles and dim lantern light, even so it tiles without visible seams.",
  "Top row: 4 patches: puddle, dark grime, lantern light pool, drain grate.\nMiddle row: 4 tufts: trash pile, broken barrel, rats' nest, empty bottles.\nBottom row: 6 details: a playing card, a dagger mark, a coin, a cigarette-like stick, a bone, a crack."),
 ("屋敷（10・11・12面）","mansion","Luxurious mansion floor of polished marble with gold inlay and red carpet, even so it tiles without visible seams.",
  "Top row: 4 patches: red carpet, gold inlay marble, garden gravel, fountain water.\nMiddle row: 4 tufts: a potted plant, a gold vase, a trimmed hedge, a pile of treasure coins.\nBottom row: 6 details: a gem, a gold coin, a pearl, a rose petal, a key, a crack."),
])
d.objects([
 ("港","harbor","a merchant harbor: 1. a moored sailing ship bow (big), 2. a crane with a hanging crate, 3. stacked crates, 4. a lighthouse lamp post, 5. a mooring post with rope, 6. barrels, 7. a fishing net rack."),
 ("市場","market","a merchant market: 1. a fruit stall with an awning, 2. a fish stall, 3. a warehouse door, 4. a pile of sacks, 5. a scale for weighing goods, 6. a tavern building (big), 7. a hand cart."),
 ("運河","canal","a canal city: 1. a small stone bridge (big), 2. a gondola-like boat, 3. a money changer's booth, 4. a street lamp, 5. a flower box, 6. a tall narrow house, 7. a mooring post."),
 ("裏通り","backstreet","dark backstreets: 1. a gallows frame (big), 2. a shady stall, 3. a broken cart, 4. a pile of trash, 5. a dim lantern, 6. a locked iron door, 7. barrels."),
 ("屋敷","mansion","a merchant mansion: 1. a fountain with a gold statue (big), 2. a trimmed hedge, 3. a treasure chest, 4. a gold statue, 5. a grand chandelier base, 6. a huge desk with ledgers, 7. a vase of flowers."),
])
d.special("""Row 1 (things to destroy, each drawn intact and then broken next to it):
1. a wooden smuggling crate with a black seal (intact), 2. the same crate broken with gold coins spilling,
3. a giant iron vault door safe with a dial (intact), 4. the same vault cracked open.
Row 2 (company emblems for decoration): 5. a red fist banner, 6. a blue star banner, 7. a black eye banner, 8. a white scale banner.
Row 3 (small item icons, about 48x48 pixels each):
9. Mercenary Medal: a bronze medal with crossed swords, 10. Hourglass: a small gold hourglass, 11. Key Ring: a ring of old keys,
12. Mirror Pendant: a round silver mirror on a chain, 13. Jeweled Necklace: a gold necklace with gems, 14. Contract: a rolled parchment with a red wax seal,
15. Merchant's Purse: a fat purple purse, 16. Lucky Coin: a shining gold coin with a four-leaf clover.""")
d.portraits([("商会の会長","guild_master","The richest merchant of the continent: a plump man in a purple and gold velvet coat with a fur collar, a heavy gold chain of office, rings on every finger, sitting behind a huge desk piled with gold coins and ledgers, four mercenary leaders' banners behind him. Smiling, greedy, calculating atmosphere.")])
d.map("""The land is a rich merchant continent on a sunny sea, with many harbors and ships.
South: a busy harbor with sailing ships, piers and a lighthouse, a fish market and warehouses.
Center-west: a big tavern town of mercenaries.
Center: a canal city with stone bridges and money changers.
Center-east: dark backstreets with a gallows square and a black market.
North: a huge luxurious merchant guild mansion with gardens, fountains and gold roofs.
A faint winding path connects the harbor, the canal city, the backstreets and the mansion. Wealthy, lively atmosphere: sea blue, gold, warm stone, colorful awnings.""")
d.stages([
 ("harbor_pier","","a wooden harbor pier with moored sailing ships and seagulls."),
 ("fish_market","","a crowded fish market with awnings and baskets."),
 ("warehouses","（木箱を壊す）","rows of warehouses with stacked smuggling crates sealed in black."),
 ("mercenary_tavern","（中ボス：実力主義・少数精鋭の幹部）","a big mercenary tavern with long tables, barrels and red and blue banners."),
 ("canal_city","","a canal city with stone bridges and narrow houses."),
 ("money_street","","a street of money changers and lenders with gold signs (no text)."),
 ("vault_basement","（大金庫を壊す）","an underground vault room with a giant iron safe door."),
 ("judgment_square","（中ボス：隠密・正義の幹部）","a night square with a gallows, white and black banners."),
 ("black_market","","a dim black market in a backstreet with shady stalls."),
 ("guild_garden","（生き残る）","a luxurious mansion garden with fountains and hedges, alarm bells ringing."),
 ("treasure_corridor","","a corridor decorated with gold and silver treasures."),
 ("grand_hall","（ボス：会長と団長）","a grand gold-decorated hall with a huge desk and four company banners."),
])
print("ch6", d.save(D + "CHAPTER6_PROMPTS.md"))
