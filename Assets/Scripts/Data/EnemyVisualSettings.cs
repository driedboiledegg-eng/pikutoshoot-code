using UnityEngine;
using System.Collections.Generic;

// 敵を倒した時の見せ方（依頼書 3-2：序盤は霧散、後半は人が倒れる）
// 敵の重要度に合わせて、EnemyController の deathStyle で敵ごとに選べる
public enum EnemyDeathStyle
{
    Mist,     // 黒い霧＋小さな破片がいくつか飛ぶ（雑魚向け）
    Collapse, // 大きな塊に割れ、下の段から順に崩れ落ちて積み重なる（重要な敵向け）
    Shatter   // 体全体が塊に割れて外へ飛び散る
}

// 敵ごとの指定（Default なら共通設定 EnemyVisualSettings.deathStyle を使う）
public enum EnemyDeathStyleOption
{
    Default,
    Mist,
    Collapse,
    Shatter
}

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 敵の「魔物化フィルター」の共通設定
//
// 敵は職業に関係なく、全員この見せ方になる（依頼書 3-1）。
//   ・シルエットの色・陰影の残し方・輪郭の光
//   ・赤く光る目
//   ・色が戻る速さ
// Resources/EnemyVisualSettings.asset を読み込む。無ければ既定値で動く。
//
// 【確認用】debugOverride をONにして debugSilhouette を動かすと、
//  画面上の全部の敵のシルエットの強さがその場で変わる。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
[CreateAssetMenu(fileName = "EnemyVisualSettings", menuName = "Game/EnemyVisualSettings")]
public class EnemyVisualSettings : ScriptableObject
{
    const string ResourcePath = "EnemyVisualSettings";

    [Tooltip("Custom/SpriteColorAdjust。ここで参照しておくとビルドにも含まれる")]
    public Shader shader;

    [Header("=== 魔物化フィルター（単色化＋外側の輪郭）===")]
    [Tooltip("敵が出てきた時の魔物化の強さ（1=完全に魔物化、0=元の色）\n" +
             "図鑑の解放状況による切り替えはフェーズ2で追加する")]
    [Range(0f, 1f)] public float defaultSilhouette = 1f;

    [Tooltip("濃淡の暗い色（元の絵の暗い部分がこの色になる）")]
    public Color shadowColor = new Color(0.07f, 0.05f, 0.12f, 1f);

    [Tooltip("濃淡の明るい色（元の絵の明るい部分がこの色になる）")]
    public Color lightColor = new Color(0.59f, 0.47f, 0.75f, 1f);

    [Tooltip("濃淡の明るさ。大きいほど明るい部分が増えて見やすく、小さいほど暗く不気味になる")]
    [Range(0.5f, 2.5f)] public float toneGain = 1.25f;

    [Header("=== クラスごとの色味（危険度がひと目でわかるように）===")]
    [Tooltip("ONなら、物語データ（EnemyProfile）のクラスで濃淡の色を変える。OFFなら上の2色だけ")]
    public bool useClassTones = true;

    [Tooltip("クラスごとの濃淡の色。名もなき民（D）は灰色がかった紫 → C は今の紫 → B は赤紫 → ボスは黒に近い深紅")]
    public ClassTone[] classTones =
    {
        new ClassTone { enemyClass = EnemyClass.S, shadowColor = new Color(0.05f, 0.01f, 0.02f), lightColor = new Color(0.55f, 0.1f, 0.16f) },
        new ClassTone { enemyClass = EnemyClass.A, shadowColor = new Color(0.07f, 0.02f, 0.04f), lightColor = new Color(0.62f, 0.18f, 0.3f) },
        new ClassTone { enemyClass = EnemyClass.B, shadowColor = new Color(0.08f, 0.03f, 0.08f), lightColor = new Color(0.66f, 0.32f, 0.6f) },
        new ClassTone { enemyClass = EnemyClass.C, shadowColor = new Color(0.07f, 0.05f, 0.12f), lightColor = new Color(0.59f, 0.47f, 0.75f) },
        new ClassTone { enemyClass = EnemyClass.D, shadowColor = new Color(0.08f, 0.08f, 0.1f),  lightColor = new Color(0.56f, 0.54f, 0.62f) },
    };

    [System.Serializable]
    public class ClassTone
    {
        public EnemyClass enemyClass;
        public Color shadowColor = Color.black;
        public Color lightColor = Color.white;
    }

    // このクラスの濃淡の色（無ければ上の2色）
    public void GetTone(EnemyProfile profile, out Color shadow, out Color light)
    {
        shadow = shadowColor;
        light = lightColor;
        if (!useClassTones || profile == null || classTones == null) return;
        foreach (ClassTone t in classTones)
        {
            if (t == null || t.enemyClass != (profile.enemyClass == EnemyClass.SSS ? EnemyClass.S : profile.enemyClass)) continue;   // SSS は S の色
            shadow = t.shadowColor;
            light = t.lightColor;
            return;
        }
    }

    [Header("=== 本当の色で残す部分（ランタンなど持ち物の光）===")]
    [Tooltip("素材の隣に「名前_keep.png」がある敵だけ。R＝本当の色で残す、G＝暖かく光らせる\n0で残さない（全部魔物化の色）")]
    [Range(0f, 1f)] public float keepStrength = 1f;

    [Tooltip("残した部分の明るさ")]
    [Range(0.5f, 2f)] public float keepBoost = 1.15f;

    [Tooltip("光らせる部分（印のG）の色")]
    public Color keepGlowColor = new Color(1f, 0.72f, 0.35f, 1f);

    [Tooltip("光らせる強さ")]
    [Range(0f, 2f)] public float keepGlow = 0.6f;

    [Tooltip("外側の輪郭の色（αで強さ）。暗い地面の上でも形を浮かせる\n" +
             "武器を持たない敵はこの色。武器を持つ敵は下の属性ごとの色になる")]
    public Color outlineColor = new Color(0.78f, 0.16f, 0.27f, 0.86f);

    [Header("=== 輪郭の色：装備している武器の属性ごと ===")]
    [Tooltip("物理属性の武器を持つ敵の輪郭（αで強さ）")]
    public Color physicalOutlineColor = new Color(0.25f, 0.95f, 0.35f, 0.86f);

    [Tooltip("魔法属性の武器を持つ敵の輪郭（αで強さ）")]
    public Color magicOutlineColor = new Color(0.25f, 0.55f, 1f, 0.9f);

    [Tooltip("血属性の武器を持つ敵の輪郭（αで強さ）")]
    public Color bloodOutlineColor = new Color(1f, 0.2f, 0.25f, 0.86f);

    [Tooltip("属性の違う武器を2つ以上持つ敵が、1色を光らせる時間（秒）")]
    [Min(0.1f)] public float elementCycleSeconds = 1.2f;

    [Tooltip("次の色へ移り変わる時間の割合（0で一瞬で切り替わる、1でずっと混ざりながら移る）")]
    [Range(0f, 1f)] public float elementCrossfade = 0.35f;

    [Tooltip("外側の輪郭の太さ（素材のドット数）。素材の周りに同じ数以上の透明な余白が必要。\n" +
             "1より小さくすると、1ドットより細い線になる（画面では1ドットが数ピクセルに広がるため）")]
    [Range(0f, 4f)] public float outlineWidth = 0.33f;   // 2026-10-21：1 では太すぎた（部品に分けた敵は部品ごとに付くので特に）

    [Tooltip("輪郭が明滅する幅（0で一定）。敵ごとにタイミングをずらす")]
    [Range(0f, 1f)] public float outlinePulse = 0.35f;

    [Tooltip("輪郭の明滅の速さ（回/秒）")]
    public float outlinePulseSpeed = 0.9f;

    [Tooltip("絵に描かれた赤い目を、シルエットでも光らせたまま残す強さ（0で残さない）")]
    [Range(0f, 1f)] public float glowKeep = 1f;

    [Tooltip("魔物化⇔元の色が切り替わる速さ（1秒あたり）。0で一瞬")]
    [Min(0f)] public float transitionSpeed = 1.5f;

    [Header("=== 赤く光る目 ===")]
    public bool showEyes = true;

    [Tooltip("目の色")]
    public Color eyeColor = new Color(1f, 0.15f, 0.1f, 1f);

    [Tooltip("目の大きさ（ユニット）")]
    public float eyeSize = 0.11f;   // ★ 2026-12-15 0.14 → 0.11（開発者「赤い点をひと回り小さく」）

    [Tooltip("左右の目の間隔（ユニット）")]
    public float eyeSpacing = 0.12f;

    [Tooltip("目の位置。絵の範囲に対する割合（x：左0〜右1、y：下0〜上1）\n" +
             "敵ごとにずれる場合は、その敵のEnemyVisualControllerで上書きできる")]
    public Vector2 eyeAnchor = new Vector2(0.5f, 0.8f);

    [Tooltip("目のゆらめき（0で一定の明るさ）")]
    [Range(0f, 1f)] public float eyeFlicker = 0.2f;

    [Tooltip("絵に目が描かれている素材。この素材を使う敵には、自動の目を付けない")]
    public List<Sprite> spritesWithDrawnEyes = new List<Sprite>();

    [Header("=== 撃破演出 ===")]
    [Tooltip("敵ごとに指定が無い時の倒れ方\n" +
             "Mist：黒い霧＋小さな破片（雑魚向け）／Shatter：体全体がばらばらに割れて飛び散る／" +
             "Collapse：大きな塊に割れて下へなだれ落ちる（重要な敵向け）\n" +
             "敵ごとの指定は、各PrefabのEnemyControllerの「撃破演出」で行う")]
    public EnemyDeathStyle deathStyle = EnemyDeathStyle.Mist;

    [Tooltip("体が崩れて消えるまでの時間（秒）")]
    [Min(0.05f)] public float dissolveDuration = 0.55f;

    [Tooltip("崩れる縁の色")]
    public Color dissolveEdgeColor = new Color(0.25f, 0.08f, 0.3f, 1f);

    [Tooltip("霧の色（αで濃さ）")]
    public Color mistColor = new Color(0.06f, 0.04f, 0.09f, 0.85f);

    [Tooltip("霧の粒の数（体の大きさ1ユニットあたり）")]
    [Min(0)] public int mistParticlesPerUnit = 28;

    [Tooltip("目の光が最後に残る時間（秒）")]
    [Min(0f)] public float eyeLinger = 0.3f;

    [Tooltip("Collapse：体を割る数（横×縦）。大きな塊にして、下へなだれ落ちる")]
    public Vector2Int collapseGrid = new Vector2Int(2, 3);

    [Tooltip("Collapse：段ごとに崩れ落ちる時間差（秒）。下の段から順に落ちる")]
    [Min(0f)] public float collapseStagger = 0.12f;

    [Tooltip("Collapse：崩れ落ちる前に塊が震える幅（ユニット）")]
    [Min(0f)] public float collapseShake = 0.03f;

    [Header("=== 破片（Mistの小さな破片・Shatterの割れ方）===")]
    [Tooltip("Mist：飛び散る小さな破片の数（0で破片なし＝霧だけ）")]
    [Min(0)] public int mistDebrisCount = 4;

    [Tooltip("Mist：破片を切り出す細かさ（横×縦の分割数。大きいほど破片が小さい）")]
    public Vector2Int mistDebrisGrid = new Vector2Int(5, 6);

    [Tooltip("Shatter：体を割る数（横×縦）。絵の大きさに関係なく、この数の塊に割れる")]
    public Vector2Int shatterGrid = new Vector2Int(3, 4);

    [Tooltip("破片が飛び散る勢い")]
    public float debrisForce = 1.2f;

    [Tooltip("破片が地面に残ってから崩れて消え始めるまでの時間（秒）")]
    [Min(0f)] public float debrisLinger = 0.7f;

    [Header("=== 足元の黒い靄（生きている間）===")]
    public bool showFootMist = true;

    [Tooltip("1秒あたりに湧く靄の粒の数")]
    [Min(0f)] public float footMistRate = 5f;

    [Tooltip("靄の色（αで濃さ）")]
    public Color footMistColor = new Color(0.05f, 0.03f, 0.08f, 0.45f);

    [Header("=== 装備している武器の表示 ===")]
    [Tooltip("敵の横に、装備している武器（プレイヤーと同じ見た目）を浮かべて表示する")]
    public bool showHeldWeapons = true;

    [Tooltip("武器の大きさ（プレイヤーが持った時の大きさに対する倍率）")]
    [Range(0.2f, 1.5f)] public float heldWeaponScale = 0.85f;   // 2026-10-21：0.7 では小さかった（ひと回り大きく）

    [Tooltip("武器の画像の正面の向き補正（プレイヤーの武器Prefabと同じ180）")]
    public float heldWeaponAngleOffset = 180f;

    [Tooltip("武器を持つ横位置（体の中心から、体の幅の半分に対する割合）\n" +
             "0で体の真ん中、1で体の端。胴体に重ねて持たせるなら0.4〜0.6")]
    [Range(0f, 1.5f)] public float heldWeaponSide = 0.5f;

    [Tooltip("武器を持つ高さ（体の中心から、体の高さの半分に対する割合。マイナスで下）")]
    [Range(-1f, 1f)] public float heldWeaponHeight = -0.15f;

    [Tooltip("武器がゆらゆら上下する幅（ユニット）")]
    public float heldWeaponHover = 0.05f;

    [Header("=== 敵の近接攻撃の動き ===")]
    [Tooltip("攻撃する時に、体ごとプレイヤーへ踏み込む距離（ユニット）。振った後は元の位置へ下がる")]
    [Range(0f, 1.5f)] public float meleeLungeDistance = 0.5f;

    [Tooltip("踏み込んでも、プレイヤーとこの距離より近くには寄らない")]
    [Range(0f, 1.5f)] public float meleeLungeMinGap = 0.6f;

    [Tooltip("武器を体から伸ばせる距離（ユニット）。これより遠い時は、武器は手元で振り、斬撃の波を飛ばして届かせる")]
    [Range(0.2f, 2f)] public float meleeMaxReach = 0.8f;

    [Tooltip("盾などで弾を防ぐ時に、武器を体の前へ出す距離（ユニット）。防御では弾の方へ飛ばさない")]
    [Range(0f, 1f)] public float meleeDefendReach = 0.3f;


    [Header("=== 武器の奪取 ===")]
    [Tooltip("その武器と同じ属性の武器で止めを刺した時、奪う確率を何倍にするか")]
    [Min(1f)] public float stealSameElementMultiplier = 2f;

    [Tooltip("クリティカルで止めを刺した時、奪う確率に足す値")]
    [Range(0f, 1f)] public float stealCriticalBonus = 0.05f;   // 2026-10-26：0.1→0.05

    [Tooltip("奪う確率の上限")]
    [Range(0f, 1f)] public float stealMaxChance = 0.9f;

    [Tooltip("奪えた武器が地面に転がってから、光が集まり始めるまでの時間（秒）")]
    [Min(0f)] public float stealLandPause = 0.6f;

    [Tooltip("紫の光が集まって武器を包み、浮き上がるまでの時間（秒）。このあと光がレア度の色に変わって飛ぶ")]
    [Min(0f)] public float stealHoverTime = 0.5f;

    [Tooltip("奪った武器がプレイヤーへ飛ぶ速さ（ユニット/秒。だんだん加速する）")]
    public float stealFlySpeed = 6f;

    [Tooltip("奪えなかった武器が、地面に落ちてから割れるまでの時間（秒）。割れる直前に少し震える")]
    [Min(0f)] public float stealFailBreakTime = 0.9f;

    [Tooltip("奪えなかった武器が割れる数（横×縦）")]
    public Vector2Int weaponShatterGrid = new Vector2Int(3, 3);

    [Header("=== 確認用 ===")]
    [Tooltip("ONにすると、全部の敵が下の値のシルエットになる（再生中に動かして確認する）")]
    public bool debugOverride = false;

    [Range(0f, 1f)] public float debugSilhouette = 1f;

    // 属性ごとの輪郭の色
    public Color GetOutlineColor(WeaponElement element)
    {
        switch (element)
        {
            case WeaponElement.Magic: return magicOutlineColor;
            case WeaponElement.Blood: return bloodOutlineColor;
            default: return physicalOutlineColor;
        }
    }

    // Inspectorで値を変えたら、敵側がその場で反映するための目印
    public int EditVersion { get; private set; }

    void OnValidate()
    {
        EditVersion++;
    }

    static EnemyVisualSettings instance;

    public static EnemyVisualSettings Instance
    {
        get
        {
            if (instance != null) return instance;

            instance = Resources.Load<EnemyVisualSettings>(ResourcePath);
            if (instance == null)
            {
                instance = CreateInstance<EnemyVisualSettings>();
                Debug.LogWarning($"EnemyVisualSettings：Resources/{ResourcePath} が無いため既定値で動きます");
            }
            if (instance.shader == null)
                instance.shader = Shader.Find("Custom/SpriteColorAdjust");
            return instance;
        }
    }
}
