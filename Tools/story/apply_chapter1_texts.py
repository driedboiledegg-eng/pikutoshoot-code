# 1 章（と 0 章の武器）の決まった文章を、ゲームのデータへ入れる（docs/CHAPTER1_STORY_TEXT_PROMPT.md）
#   python3 Tools/story/apply_chapter1_texts.py   （リポジトリの一番上で実行。何度実行しても同じ結果になる）
# 入れる所：Assets/Resources/StoryData/Profile_*.asset（呼び名・名前・所属・二つ名・タップ詳細の言葉・倒れる時の一言・図鑑のメモ・記録）、
#           Memo_C1_Villager / Memo_C1_Animal（1 章の共通のメモ）、WeaponData/Chapter0・1 と SkillData/Chapter1 の説明
import json, os, re
SD = 'Assets/Resources/StoryData'
def q(s): return json.dumps(s, ensure_ascii=False)
def block(key, value):
    """インデント 2 の 1 項目を作る。value：文字列／(章, 文) のリスト（メモ）／文字列のリスト／そのままの文字"""
    if isinstance(value, str): return f'  {key}: {value}\n'
    if not value: return f'  {key}: []\n'
    out = f'  {key}:\n'
    for v in value:
        out += f'  - fromChapter: {v[0]}\n    text: {q(v[1])}\n' if isinstance(v, tuple) else f'  - {q(v)}\n'
    return out
def set_field(s, key, value):
    new = block(key, value)
    m = re.search(r'^  ' + key + r':.*\n(?:(?:  - |   ).*\n)*', s, re.M)
    if m: return s[:m.start()] + new + s[m.end():]
    return s.rstrip('\n') + '\n' + new      # 無い項目は最後に足す
def write(path, s):
    old = open(path, encoding='utf-8').read() if os.path.exists(path) else None
    if old != s:
        open(path, 'w', encoding='utf-8').write(s); print('更新', path)

# ---- 1 章の共通のメモ（新しい入れ物）
TEMPLATE = '''%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!114 &11400000
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: 0}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: 5ea7c382ff1a4f0fb75a93a75e7ad1b4, type: 3}}
  m_Name: {name}
  m_EditorClassIdentifier: 
'''
META = '''fileFormatVersion: 2
guid: {guid}
NativeFormatImporter:
  externalObjects: {{}}
  mainObjectFileID: 11400000
  userData: 
  assetBundleName: 
  assetBundleVariant: 
'''
TEMPLATES = {
    'Memo_C1_Villager': ('c1a0b2d4e6f84a1c9b3d5e7f90a1b2c3', [(1, '村の大人。子どもたちを逃がすため、残った。')]),
    'Memo_C1_Animal': ('c1a0b2d4e6f84a1c9b3d5e7f90a1b2c4', [(1, '森の獣。村の子に、よくなついていた。'), (9, 'みな、[n:クルト]に呼ばれて来た。')]),
}
for name, (guid, memos) in TEMPLATES.items():
    write(f'{SD}/{name}.asset', TEMPLATE.format(name=name) + block('memos', memos))
    if not os.path.exists(f'{SD}/{name}.asset.meta'): write(f'{SD}/{name}.asset.meta', META.format(guid=guid))
def tmpl(name): return '{fileID: 11400000, guid: %s, type: 2}' % TEMPLATES[name][0] if name else '{fileID: 0}'

# ---- 敵（プロフィール）
#   タップ詳細の言葉の「村長」は [n:…] の印を付けない（2026-11-15。印があると最後まで黒塗りになるので、ほかの言葉と同じ速さで読めるようにした）
V, A = 'Memo_C1_Villager', 'Memo_C1_Animal'
PROFILES = {
    # ボス・中ボス
    'VillageGatekeeper': dict(trueName='ホルスト', affiliation='村', title='門を預かる者',
        tapLines=['ここは通さん。[e:子らが森を抜けるまで]は。', '鐘は鳴らした。あとは村長に任せる。'], dyingLine='……鐘は、届いたか',
        memos=[(1, '村の門を、二十年守ってきた男。'), (1, '潮の満ち引きで時を読む。槍もそれにならう。'), (9, '最後まで、相手が何者かを知らなかった。')],
        fragments=['装備：門番の槍、門の鍵の束']),
    'VillageChief': dict(trueName='ガレス', affiliation='村', title='剣と太陽の家',
        tapLines=['二人なら、まだ立っていられる。', '[n:ウィン]を頼んだぞ、[n:クルト]。'], dyingLine='……走れ',
        memos=[(1, '村をまとめる男。古い木剣を代々受け継ぐ。'), (1, '家紋の剣と太陽の意味は、本人も知らない。'),
               (12, '[n:ウィン]には、まだ何も話していなかった。'), (12, '家紋の太陽は、古い盟約の印だった。')],
        fragments=['装備：木剣、剣と太陽の家紋']),
    'Beastmaster': dict(jobName='半魔族の獣使い', trueName='クルト', affiliation='村', title='蝕む友情',
        tapLines=['みんな、もう少しだけ力を貸して。', 'あいつのところへは、[e:行かせない]。', '村長、約束は半分しか守れなかった。'], dyingLine='……逃げきれよ',
        memos=[(1, '村長に拾われた、魔族と人のあいだの子。'), (1, '動物の言葉が分かる。村では、それを隠さずにすんだ。'),
               (1, '村の子どもの中で、いちばん年上だった。'), (1, '一緒に逃げるはずだった。[e:足りない]のは時間だった。')],
        fragments=['装備：獣の頭骨の杖、角笛']),
    # 村の大人（格 C）：共通のメモ＋その敵だけの 1 行
    'Fisher': dict(t=V, memos=[(1, '海が遠のいてから、銛は壁の飾りになっていた。')], fragments=['装備：熊手、魚籠']),
    'Patrol': dict(t=V, memos=[(1, '夜ごと、海のあった方へ灯りを持って歩く。わけは知らない。'), (9, 'その夜、灯りの先にいたものを、最初に見た。')],
        dyingLine='', fragments=['装備：粗末な槍、粗末な弓、ランタン']),
    'Hunter': dict(t=V, memos=[(1, '森の獣道を、だれよりも知っている。')], fragments=['装備：粗末な弓、矢筒']),
    'Woodcutter': dict(t=V, memos=[(1, '村の家の柱は、ほとんど彼が切り出した木だ。')], fragments=['装備：手斧、運搬用の革帯']),
    'ShieldVillager': dict(t=V, memos=[(1, 'その盾は、昨日まで納屋の戸だった。')], fragments=['装備：板切れの盾']),
    'Watchman': dict(t=V, memos=[(1, 'やぐらの上から、子らの列が森へ消えるのを見届けた。')]),
    'Farmer': dict(t=V, memos=[(1, '畑を捨てて逃げろと言われ、鍬を持って残った。')], fragments=['装備：鍬、背負い籠']),
    'Shepherd': dict(t=V, memos=[(1, '羊は先に森へ放した。石を投げる腕は確かだ。')]),
    'SickleGirl': dict(t=V, memos=[(1, '逃げる子らの列に入るには、少し大人すぎた。')], fragments=['装備：草刈り鎌、刈った草の束']),
    'FortuneTeller': dict(t=V, memos=[(1, '星は、三日前から同じ凶を告げていた。')], fragments=['携行物：水晶玉、星の刺繍の頭巾']),
    # 聖職者：8 面の村長戦の個体（ルチア）は別の敵「聖職者_礼拝堂」（下の ChapelCleric）。ここは「村長戦以外の個体」の文
    'Cleric': dict(t=V, memos=[(1, '礼拝堂の祈りは、村のだれのためにもあった。')], fragments=['携行物：木の聖印、祈祷書']),
    # ルチア（8 面の村長戦だけに出る聖職者。別の敵・別の図鑑の項目。格 B＝中ボス・登場の演出あり。HP・防御は聖職者と同じ）
    'ChapelCleric': dict(t=None, enemyClass=2, entranceCinematic=1, trueName='ルチア', affiliation='村', title='礼拝堂の灯',
        tapLines=['あなたの剣は、わたしが支える。', '[e:あの子たちに、灯りを]。'], dyingLine='……あの子に、灯りを',
        memos=[(1, '村の小さな礼拝堂を守る女。村長の妻。'), (1, '見回りの灯りは、いつも彼女がともしていた。')], fragments=[]),
    # 名もなき民（格 D）：共通のメモは付けない
    'Nameless': dict(memos=[(1, '村の人。')]),
    # 動物
    'Boar': dict(t=A, memos=[(1, '畑を荒らすなと、よく言い聞かされていた。')]),
    'Crow': dict(t=A, memos=[(1, '村の屋根から、子らの遊びを見下ろしていた。')]),
    'Fox': dict(t=A, memos=[(1, '人を化かすというが、村では誰も化かされなかった。')]),
    'Hare': dict(t=A, memos=[(1, '臆病で、危ないものからはまっ先に逃げる。')]),
    'Wolf': dict(t=A, memos=[(1, '森の群れの長。村とは、昔から約束がある。')]),
    'Bear': dict(t=A, memos=[(1, '冬ごもりの前だった。呼ばれなければ、来なかった。')]),
}
# ---- ルチア：聖職者を写して、別の敵「聖職者_礼拝堂」を作る（無い時だけ。プレハブとプロフィール）
LUCIA_PROFILE_GUID, LUCIA_PREFAB_GUID = 'c1a0b2d4e6f84a1c9b3d5e7f90a1b2c5', 'c1a0b2d4e6f84a1c9b3d5e7f90a1b2c6'
CLERIC_PROFILE_GUID, CLERIC_PREFAB_GUID = 'dd833108b05642b88676fcc936cc92fb', 'd43fc4c7720fb4343922d373f519f549'
PE = 'Assets/Prefab/Enemy'
def uni(t): return ''.join(c if ord(c) < 128 else '\\u%04X' % ord(c) for c in t)
if not os.path.exists(f'{SD}/Profile_ChapelCleric.asset'):
    t = open(f'{SD}/Profile_Cleric.asset', encoding='utf-8').read()
    assert t.count('m_Name: Profile_Cleric') == 1
    write(f'{SD}/Profile_ChapelCleric.asset', t.replace('m_Name: Profile_Cleric', 'm_Name: Profile_ChapelCleric'))
    write(f'{SD}/Profile_ChapelCleric.asset.meta', META.format(guid=LUCIA_PROFILE_GUID))
if not os.path.exists(f'{PE}/聖職者_礼拝堂.prefab'):
    t = open(f'{PE}/聖職者.prefab', encoding='utf-8').read()
    a, b = 'm_Name: "%s"' % uni('聖職者'), 'profile: {fileID: 11400000, guid: %s, type: 2}' % CLERIC_PROFILE_GUID
    assert t.count(a) == 1 and t.count(b) == 1
    t = t.replace(a, 'm_Name: "%s"' % uni('聖職者_礼拝堂')).replace(b, b.replace(CLERIC_PROFILE_GUID, LUCIA_PROFILE_GUID))
    write(f'{PE}/聖職者_礼拝堂.prefab', t)
    m = open(f'{PE}/聖職者.prefab.meta', encoding='utf-8').read()
    write(f'{PE}/聖職者_礼拝堂.prefab.meta', m.replace(CLERIC_PREFAB_GUID, LUCIA_PREFAB_GUID))
# 8 面の「村長と聖職者」の波に出る聖職者だけを、ルチアに替える（増援とほかの波はそのまま）
st = 'Assets/Resources/StageData/C1_Stage08_Data.asset'
t = open(st, encoding='utf-8').read()
m = re.search(r'  - waveName: "%s"\n    enemyEntries:\n(?:    (?:- |  ).*\n)*' % uni('村長と聖職者').replace('\\', '\\\\'), t)
assert m, '8 面に「村長と聖職者」の波が無い'
write(st, t[:m.start()] + m.group(0).replace(CLERIC_PREFAB_GUID, LUCIA_PREFAB_GUID) + t[m.end():])

for name, d in PROFILES.items():
    path = f'{SD}/Profile_{name}.asset'
    if not os.path.exists(path): print('無い（Unity のメニューで作ってから、もう一度実行）', path); continue
    s = open(path, encoding='utf-8').read()
    for key, v in d.items():
        if key == 't': s = set_field(s, 'memoTemplate', tmpl(v))
        elif key in ('memos', 'fragments', 'tapLines'): s = set_field(s, key, v)
        elif isinstance(v, int): s = set_field(s, key, str(v))
        else: s = set_field(s, key, q(v))
    write(path, s)

# ---- 武器・スキルの説明：ひとこと（世界観）＋改行＋効果（今までの効果の文はそのまま）
def set_desc(path, text):
    if not os.path.exists(path): print('無い', path); return
    write(path, set_field(open(path, encoding='utf-8').read(), 'description', q(text)))
W0, W1, S1 = 'Assets/Resources/WeaponData/Chapter0', 'Assets/Resources/WeaponData/Chapter1', 'Assets/Resources/SkillData/Chapter1'
WEAPONS = [   # (ファイル（プレイヤー用, 敵用）, ひとこと, 効果)
    ((f'{W0}/P_CrudeBow', f'{W0}/E_CrudeBow'), '枝と紐で作った弓。見回り兵が持っていた。', ''),
    ((f'{W0}/P_CrudeShield', f'{W0}/E_CrudeShield'), '大工が板を鉄帯で留めた盾。', '癖のない守りで、軽いので弾を迎えに行くのが速い。'),
    ((f'{W0}/P_CrudeSpear', f'{W0}/E_CrudeSpear'), '棒の先に石を縛りつけた槍。見回り兵が持っていた。', ''),
    ((f'{W0}/P_Stick',), '封印跡に落ちていた木の枝。振り回すしかない。', ''),
    ((f'{W0}/P_Stone',), '封印跡に落ちていた石。投げるしかない。', ''),
    ((f'{W1}/P1_FisherHarpoon', f'{W1}/E1_FisherHarpoon'), '海があった頃の銛。今は川魚を突いていた。', '投げて当てた敵を少し手元へ引き寄せる。威力は低い。'),
    ((f'{W1}/P1_HuntingBow', f'{W1}/E1_HuntingBow'), '村の狩人が、冬を越すために引いてきた弓。', '遠い敵ほど威力が上がる（射程いっぱいで1.5倍）。'),
    ((f'{W1}/P1_Sling', f'{W1}/E1_Sling'), '羊飼いが、群れに寄る野犬を追い払ってきた紐。', '撃たずに待つほど力がたまり、待った時間で威力が上がる（5秒で約3倍）。'),
    ((f'{W1}/P1_SlingStaff', f'{W1}/E1_SlingStaff'), '物見やぐらに据えられていた投石器。', '石を1発ずつ弾に向けて撃つ、癖のない基本の迎撃。'),
    ((f'{W1}/P_BeastGrimoire', f'{W1}/E_BeastGrimoire'), '[n:クルト]が、獣たちと交わした約束を書きとめた帳面。', '葉の球を2発続けて放つ、癖のない基本の連射。'),
    ((f'{W1}/P_GateSpear', f'{W1}/E_GateSpear'), '門番が、潮の満ち引きで時を読みながら振るってきた槍。', '3本に1本が大きな槍になり、威力が高く敵を貫く（潮の満ち引きのリズム）。'),
    ((f'{W1}/P_HandAxe', f'{W1}/E_HandAxe'), '村の柱を切り出してきた手斧。', '投げて使う。飛ぶ距離が短いかわりに一撃が重い。'),
    ((f'{W1}/P_Hoe', f'{W1}/E_Hoe'), '村の畑を耕してきた鍬。土の匂いが染みている。', '重く振り下ろし、当てた敵を土ごと自分の方へかき寄せる。'),
    ((f'{W1}/P_Pitchfork', f'{W1}/E_Pitchfork'), '干し草をすくう熊手。', 'まっすぐ突く。'),
    ((f'{W1}/P_Sickle', f'{W1}/E_Sickle'), '何度も研ぎ直した、草刈りの娘の鎌。', '素早く3回振り抜き、広く当たる。小さい敵（小動物・村人）には威力2倍。'),
    ((f'{W1}/P_WoodenSword', f'{W1}/E_WoodenSword'), '村長の家に代々伝わる木剣。剣と太陽の家紋が彫られている。', '弾を払う一振りが敵にも当たる。防ぐ力は低い。'),
]
SKILLS = [   # (ファイル, ひとこと, 効果)
    ('BearRage', '眠りを妨げられた熊の怒り。', '最大HPの2割を払って怒る。攻撃が上がり、殴られるたびにさらに上がる（上限あり）。怒っている間はすくみ・遅さが効かない'),
    ('BeastLord', '獣の言葉を知る者の角笛。最後の夜、いちばん長く鳴った。', '笛で獣の群れ（狼・猪・鴉）を呼んで一緒に戦う。Lv3 から画面の中の敵の動物も少しの間味方に。Lv5 は群れの長が加わる'),
    ('BoarCharge', '猪のまぼろし。走り出したら止まらない。', '狙った方向へ幻の猪を走らせる。通った敵を押し返してすくませる（一直線に止める）'),
    ('CrowFlock', '影のような鴉の群れ。見張りの目でもある。', '敵が予告を始めた時か近づいた時、影の鴉が飛んでつつく（遅くする＋予告を延ばす）'),
    ('FeatherHide', '舞い散る羽に、身を隠す。', '羽に紛れて姿を隠す。どんな攻撃も当たらないが、自分の武器も攻撃しない。Lv3 から現れる時に羽返しで周りを切る'),
    ('FoxTrick', '狐火のまぼろし。村の子らは、これで遊んだ。', '自動：敵が 3 体以上寄るか、続けてダメージを受けると、敵の多い方へ狐火が飛んで分身を出す。分身は敵を引き寄せ、何回か攻撃を耐え、消える時に周りの敵をすくませる'),
    ('HalfDemon', '隠してきた魔族の血。追いつめられた時だけ目をさます。', 'HPが減ると魔族の血が目覚める（自動・1ステージに1回）。目覚めた瞬間にHPを2割回復し、攻撃と速さが上がる。代わりに受けるダメージ1.5倍'),
    ('HareDodge', '野うさぎの逃げ足。生きのびる者の知恵。', '常時：受けた攻撃を 5% の確率でまるごとよける（MP を使わない）。レベルが上がると、よけた後しばらくダメージを受けない。2 つ付けても確率は増えない'),
    ('Howl', '森の狼の狩り。群れは、同じ獲物を囲んで追う。', '常時：武器が当たった敵に爪の印が付く（2 秒）。前と別の武器が当たると印が増え、印 1 つごとにその敵が受けるダメージが増える（MP を使わない）'),
    ('PrayerLight', '礼拝堂の灯。夜の見回りに、いつも分けられていた。', '自動：HPが 40% 以下になると祈りの灯がともり、しばらく毎秒回復する（Lv3 から受けるダメージも減る）。2 つ付けた時、2 つ目は半分'),
    ('ProxyHerd', '獣たちが、自分から前に出る。', 'しばらくの間、受けるダメージを呼んだ仲間・分身が代わりに受ける'),
    ('Rally', '村の男たちは、この声で集まった。', '号令で武器が速く・強くなる。Lv5 はかかっている間に敵を倒すたびに少し延びる'),
    ('StarFire', '占い師が読んできた星。最後に一度だけ、落とした。', '画面の中の敵に小さな星が次々と降り、最後に大きな星が敵の固まった所に落ちる（外れない）'),
]
def join(flavor, effect): return flavor + ('\n' + effect if effect else '')
for files, flavor, effect in WEAPONS:
    for f in files: set_desc(f + '.asset', join(flavor, effect))
for f, flavor, effect in SKILLS: set_desc(f'{S1}/{f}_Data.asset', join(flavor, effect))
