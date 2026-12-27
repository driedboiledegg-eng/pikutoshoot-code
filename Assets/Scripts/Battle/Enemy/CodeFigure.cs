using System;

// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
// ★ 2026-12-24 コードで描く人型の敵の土台（docs/WORLD_DECISIONS.md「敵の見せ方」「動きの付け方」）
//
//   ・中身は人の骨組み。外套や蓑と姿勢で生き物に見せる。外套や蓑を外した姿は描かない（開発者「ゲームでは人型の状態は出さない」）
//   ・向きは「斜め前」：横向きの動きのまま、体を少し手前へ回す（Yaw）
//   ・動き：決めの形と、そこへ向かう速さを選ぶ（Motion の pose・speed）。間は Mover が滑らかにつなぐ：ゆっくり構える → 止まる → 一気に放つ → ゆっくり戻る
//     （★ 2026-12-25 開発者「急緩をつけるけど動きは滑らか」。前は間を埋めず、1 秒 8〜12 枚だった）
//   Unity の部品を使わない（絵を書き出して確かめられるように）。ゲームに出すのは CodeFigureView。
//   f は前（絵では左）、h は地面からの高さ、z は手前側。どれもドット。
// ━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━
public abstract class CodeFigure
{
    public const int W = 200, H = 240, GroundY = 200, CenterX = 114;
    public readonly byte[] Pixels = new byte[W * H * 4];   // RGBA。下の行から（Texture2D の並び）
    public readonly byte[] Keep = new byte[W * H];         // 魔物化しても元の色を残す所（弓・節の光・留め具・結び布）
    protected bool keep;

    // 姿勢。値の並びは Lerp のために配列で持つ
    public struct Pose
    {
        public double hx, hy, lean, head, nx, ny, fx, fy, bx, by, dx, dy, ba, open, draw, jump, light, drop, wear, great, stow, book;   // great：大槍（1＝持っている、2＝体の後ろから引き抜く途中）　wear：傷み（門番の鐘。0＝無傷、1＝ひびが広がった、2＝ふちが欠けた）

        public static Pose Lerp(in Pose a, in Pose b, double u)
        {
            Pose p;
            p.hx = Mix(a.hx, b.hx, u); p.hy = Mix(a.hy, b.hy, u); p.lean = Mix(a.lean, b.lean, u); p.head = Mix(a.head, b.head, u);
            p.nx = Mix(a.nx, b.nx, u); p.ny = Mix(a.ny, b.ny, u); p.fx = Mix(a.fx, b.fx, u); p.fy = Mix(a.fy, b.fy, u);
            p.bx = Mix(a.bx, b.bx, u); p.by = Mix(a.by, b.by, u); p.dx = Mix(a.dx, b.dx, u); p.dy = Mix(a.dy, b.dy, u);
            p.ba = Mix(a.ba, b.ba, u); p.open = Mix(a.open, b.open, u); p.draw = Mix(a.draw, b.draw, u);
            p.jump = Mix(a.jump, b.jump, u); p.light = Mix(a.light, b.light, u); p.drop = Mix(a.drop, b.drop, u); p.wear = Mix(a.wear, b.wear, u); p.great = Mix(a.great, b.great, u); p.stow = Mix(a.stow, b.stow, u); p.book = Mix(a.book, b.book, u);
            return p;
        }

        // 腕・弓・外套の開きだけを混ぜる（脚と腰は a のまま。跳んだ後の片膝で弓を引く時に使う）
        public static Pose LerpUpper(in Pose a, in Pose b, double u)
        {
            Pose p = a;
            p.lean = Mix(a.lean, b.lean, u); p.head = Mix(a.head, b.head, u);
            p.bx = Mix(a.bx, b.bx, u); p.by = Mix(a.by, b.by, u); p.dx = Mix(a.dx, b.dx, u); p.dy = Mix(a.dy, b.dy, u);
            p.ba = Mix(a.ba, b.ba, u); p.open = Mix(a.open, b.open, u);
            return p;
        }
    }


    // ─── ゲームの今の状態（CodeFigureView が入れる）───
    public struct Input
    {
        public double time, idle;                       // 時計、何もせず立っている秒
        public bool walking; public double distance;    // 歩いた長さ（ドット。前が正）
        public double pace, phase, climb; public bool away;    // 四本足の動物：速さ（1 秒のユニット）・足の運び（1 で 1 周り。Cycle）・上へ進む割合（-1〜1）・噛んで跳びのいている間
        public bool aiming; public double pull, want;   // 弓を構えているか・引き（0〜1）・狙う向き（下が正。ラジアン）
        public double sinceAim, sinceRelease, sinceLower;   // 構え始め・放った・弓を下ろした時からの秒
        public bool leap, kneel;                        // 跳んでいる・片膝
        public bool volley, volleyFired; public double volleyWind, sinceVolley;   // 矢雨
        public bool melee; public double sinceStrike;   // 近接の攻撃の最中・一撃が当たる瞬間からの秒
        public bool entering; public double enter;      // ボスの登場の芝居の最中か・始まってからの秒
        public double puff, sincePuff;                  // ほおをふくらませるスキル：ふくらみ（0〜1）・吐いてからの秒
        public double trick, sinceTrick;                // 化かし：構えの進み（0〜1）・発動してからの秒
        public double caw, sinceCaw;                    // 黒羽の群れ：鳴く構えの進み（0〜1）・放ってからの秒
        public double charge;                           // 幻猪の突進：地面をかく構えの進み（0〜1）
        public double rear, sinceRear;                  // 荒熊の怒り：構えの進み（0〜1）・叩きつけてからの秒
        public double pack;                             // 群猟：連携のたまり具合（0〜1）
        public double rage, sinceRage;                  // 荒熊の怒り：怒っている間 1 へ近づく・怒りが解けてからの秒
        public bool back; public double skid, daze;     // 猪：後ずさり・外れて踏ん張る残り秒・ふらつく残り秒
        public double sinceHowl;                        // 群猟：吠え始めてからの秒
        public double sinceHop, ear;                    // 脱兎：よけて跳んでからの秒・耳（1＝ぴんと立つ、-1＝寝る）
        public double lunge; public bool thrust; public double sinceThrust, sinceStop, sinceKnock; public bool knockHeavy; public bool stopped, broken;   // sinceStop・stopped：構えを止められてからの秒・よろけている間、broken：崩れている間。門番の踏み込み：構え（0〜1）・走っている間は 2（していない間は 0）・突いた所か・突いてからの秒
        public double windT, windLen, wear; public int tolls; public bool great;   // 門番：大技の構えに入ってからの秒・構えの長さ・この構えで鐘を打つ数（続けての 2 回目は 0）、wear：鐘の傷み（0〜2）、great：今の投げが 3 本目の大槍
        public double whirl, spin;                      // 投石紐：待った分の溜まり（0〜1）・回っている角度（ラジアン）
        public double bite;                             // 武器を持たない攻撃の進み（0〜1。していない間は -1。0.58 で当たる）
        public bool rush; public double sinceRush;      // 突進しているか・始め（終わった後は終わり）からの秒
        public double grip; public bool awake;          // ボスの構え直し：0〜0.6＝握ってうつむく、1〜＝立ち直る（していない間は -1）・その後ずっと
        public double rally, sinceRally, pray, sincePray;   // 村長の号令・聖職者の祈りの灯：構えの進み（0〜1。していない間は 0）・放ってからの秒
        public double flute, sinceFlute, burst, sinceBurst; public bool demon;   // 獣使いの笛・半魔の目覚め：構えの進み（0〜1。していない間は 0）・放ってからの秒・目覚めた後
        public double grief;    // 村長・ルチア：相手が先に倒れてからの秒（芝居をしていない間は -1）
        public double reeled;   // 村長・ルチア：崩されて動けない間の秒（していない間は -1）
        public double guardWind, sinceGuard, guardAim; public int guards;   // 村長：矢を弾く構えの秒（していない間は -1）・弾いてからの秒・矢の来る向き（want と同じ）・何度目か
        public bool hail, iai; public double sinceLamp;     // 村長：登場で剣を掲げたまま妻の灯を待つ・今の踏み込みが居合か・灯が剣に届いてからの秒（届く前は負）
        public double kin; public bool widowed;         // 村長：妻の祈りの明るさ（0〜1）・妻が先に倒れたか
        public int strikes;                             // 近接の攻撃：この攻撃で当てた数（三連の何太刀目か）
        public double low, stuck, reload, fumble; public bool shiver, flinch, stagger, open;   // 1 章の村人（EnemyFolkMoves）：沈み・鍬が刺さっている進み（していない間は -1）・震え・すくみ・よろけ
        public double dead;                             // 倒れてからの秒（生きている間は -1）
    }
    // 描く 1 枚。同じなら描き直さない。speed：この形へ向かう速さ（大きいほど一気に。0 なら Normal）
    public struct Shot
    {
        public Pose pose; public double yaw, sway, release, speed, phase;   // phase：足の運び（1 で 1 周り。つながずにそのまま使う）
        // 絵が同じになる姿勢は同じ番号（目に見えない差はまとめる）
        public long Key()
        {
            ulong k = 14695981039346656037UL;
            void A(double v, double unit) { unchecked { k = (k ^ (ulong)(long)Math.Round(v / unit)) * 1099511628211UL; k ^= k >> 29; } }
            A(pose.hx, .5); A(pose.hy, .5); A(pose.lean, .02); A(pose.head, .02); A(pose.jump, 1);
            A(pose.nx, .5); A(pose.ny, .5); A(pose.fx, .5); A(pose.fy, .5); A(pose.bx, .5); A(pose.by, .5); A(pose.dx, .5); A(pose.dy, .5);
            A(pose.ba, .02); A(pose.open, .04); A(pose.draw, .03); A(pose.light, .1); A(pose.drop, .5); A(pose.wear, .1); A(pose.great, 1); A(pose.stow, .04); A(pose.book, .05); A(yaw, .03); A(sway, .5); A(release, .1); A(phase - Math.Floor(phase), .03);
            return unchecked((long)k);
        }
    }
    protected const double Slow = 9, Normal = 20, Quick = 34, Snap = 75;   // だいたい 4 ÷ speed 秒で着く（0.45・0.2・0.12・0.05 秒）

    // ─── 決めの形の間を滑らかにつなぐ（体ごとに 1 つ）。行き過ぎないばね。外套の揺れ（sway）だけは行き過ぎて、遅れて止まる ───
    public class Mover
    {
        Shot now, v; bool ready;
        public Shot Step(in Shot goal, double dt)
        {
            if (!ready) { ready = true; now = goal; v = default; return now; }
            if (now.yaw - goal.yaw > Math.PI) now.yaw -= 2 * Math.PI; else if (goal.yaw - now.yaw > Math.PI) now.yaw += 2 * Math.PI;   // くるっと 1 周した後は、逆に回って戻らない
            double w = goal.speed > 0 ? goal.speed : Normal, e = Math.Exp(-w * dt);
            void S(ref double x, ref double u, double g) { double d = x - g, t = (u + w * d) * dt; x = g + (d + t) * e; u = (u - w * t) * e; }
            ref Pose p = ref now.pose; ref Pose q = ref v.pose; Pose o = goal.pose;
            S(ref p.hx, ref q.hx, o.hx); S(ref p.hy, ref q.hy, o.hy); S(ref p.lean, ref q.lean, o.lean); S(ref p.head, ref q.head, o.head);
            S(ref p.nx, ref q.nx, o.nx); S(ref p.ny, ref q.ny, o.ny); S(ref p.fx, ref q.fx, o.fx); S(ref p.fy, ref q.fy, o.fy);
            S(ref p.bx, ref q.bx, o.bx); S(ref p.by, ref q.by, o.by); S(ref p.dx, ref q.dx, o.dx); S(ref p.dy, ref q.dy, o.dy);
            S(ref p.ba, ref q.ba, o.ba); S(ref p.open, ref q.open, o.open); S(ref p.jump, ref q.jump, o.jump); S(ref p.light, ref q.light, o.light); S(ref p.wear, ref q.wear, o.wear); S(ref p.stow, ref q.stow, o.stow); S(ref p.book, ref q.book, o.book);
            S(ref now.yaw, ref v.yaw, goal.yaw); S(ref now.release, ref v.release, goal.release);
            if (o.draw < p.draw - .3) { p.draw = o.draw; q.draw = 0; } else S(ref p.draw, ref q.draw, o.draw);   // 弦は放った瞬間に戻る
            p.drop = o.drop; p.great = o.great; now.phase = goal.phase;
            for (double left = Math.Min(dt, .1); left > 1e-6; left -= .01) { double h = Math.Min(left, .01); v.sway += ((goal.sway - now.sway) * 260 - v.sway * 13) * h; now.sway += v.sway * h; }
            return now;
        }
        public void Reset() { ready = false; }   // 次の形へ、つながずに切り替える（登場の芝居の始まり）
        // 左右の向きが変わった：正面を通って振り向く
        public void Turned(double front) { if (ready) { now.yaw = front; v.yaw = 0; } }
        // 左右が同じ体：絵を裏返すのと同時に向きも裏返すと、つながったまま振り向ける
        public void Mirror() { if (ready) { now.yaw = Math.PI - now.yaw; v.yaw = -v.yaw; } }
    }
    public abstract Shot Motion(in Input i);
    public abstract void Draw(in Shot shot);
    public abstract float ShadowWidth { get; }        // 足元の影の幅（ドット）
    public virtual bool HasDeathAct => false;         // 倒れる芝居を自分で持つ（無ければその場で崩れて消える）

    public virtual float DropAt => 1.6f;              // 倒れる芝居：武器が手から落ちる秒・消え始める秒（EnemyDeathEffect の芝居と合わせる）
    public virtual float FadeFrom => 2.5f;
    public virtual bool OwnSize => false;             // 絵の大きさをこちらで決めている（Prefab の倍率で引き伸ばさない）

    // ─── 作り込みの重さ（docs/WORLD_DECISIONS.md「脅威度ごとの作り込み」）───
    public virtual bool Heavy => false;       // S・A・B：描く順番を待たせない
    public virtual double TurnYaw => 1.45;    // 振り向く途中の向き（π/2 で真正面）
    public virtual bool SoftTurn => false;    // 振り向く時、正面を通ってから裏返す（持ち物が飛ばない。獣使い）
    public virtual bool Flies => false;       // 宙に浮いている（影の位置を、前の絵の羽ばたきで揺らさない）
    public virtual float ThrownSize => 1f;    // 投げた武器の絵の大きさ（当たりは変えない）
    public virtual bool Symmetric => false;   // 左右が同じ体（武器を持たない動物）
    public double StepLength => Stride;
    protected abstract double Stride { get; } // 1 歩の長さ（ドット）
    public virtual double Cycle(double pace) => 40;   // 四本足の動物：足が 1 周りする間に進む長さ（ドット）
    public virtual bool FacesTravel => false;         // 走っている間は、自機ではなく進む方を向く

    // 絵のある所（下の行から。まわりに 2 ドットの余白）
    public void Bounds(out int x0, out int y0, out int w, out int h)
    {
        int l = W, r = -1, b = H, t = -1;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                if (Pixels[(y * W + x) * 4 + 3] != 0) { if (x < l) l = x; if (x > r) r = x; if (y < b) b = y; if (y > t) t = y; }
        if (r < 0) { l = r = CenterX; b = t = H - GroundY; }
        x0 = Math.Max(0, l - 2); y0 = Math.Max(0, b - 2); w = Math.Min(W, r + 3) - x0; h = Math.Min(H, t + 3) - y0;
    }

    // ─── 動きの共通の道具 ───
    protected static double Ease(double q) { q = Clamp(q); return q * q * (3 - 2 * q); }   // ゆっくり始まり、ゆっくり止まる

    // 下の自機を狙う時は、弓だけを下げず、体ごと手前へ回す。残りを弓の傾きにする
    protected void Aim(double want, out double yaw, out double rest)
    {
        yaw = want > 0 ? Clamp(Math.Atan(Math.Tan(want) / Depth), .45, .85) : .61;
        rest = want > 0 ? want - Math.Atan(Depth * Math.Tan(yaw)) : want;
    }

    // 歩く足：付いている足は地面から動かさない（進んだ長さの分だけ、体から見て後ろへ下がる）。u は 1 歩の中の進み（0〜1）
    //   上げた足は、ゆっくり離れて、すっと前へ出て、着く前に緩む
    protected double Feet(double distance, double front, double lift, ref Pose p)
    {
        double stride = Stride, s = distance / stride, n = Math.Floor(s), u = s - n, stand = front - stride * u;
        double x = front - stride + stride * Ease((u - .08) / .8), y = lift * Ease(u / .38) * Ease((1 - u) / .34);
        if (((long)n & 1) == 0) { p.nx = x; p.ny = y; p.fx = stand; p.fy = 0; } else { p.fx = x; p.fy = y; p.nx = stand; p.ny = 0; }
        return u;
    }

    // 弓の向き（下が正。ラジアン）へ、腕と弓をまとめて回す
    public static Pose Turn(Pose p, double angle)
    {
        double a = angle * p.open, c = Math.Cos(a), s = Math.Sin(a), f = p.bx, h = p.by;
        p.bx = f * c + h * s; p.by = h * c - f * s;
        f = p.dx; h = p.dy;
        p.dx = f * c + h * s; p.dy = h * c - f * s;
        p.ba += a; p.lean += a * .15 * p.open; p.head += a * .35 * p.open;
        return p;
    }


    // ─── 描いた後に使う位置（絵の左上からのドット）───
    public P Eye { get; protected set; }
    public P Eye2 { get; protected set; }
    public P Loose { get; protected set; }    // ★ 2026-12-25 倒れる時に落ちる布の結び目（浅瀬の弓長）
    public P Muzzle { get; protected set; }   // ★ 2026-12-25 弾が出る所（矢の先・杖の先。構えていない時は弓を持つ手）

    public struct P { public double x, y, z; public P(double x, double y, double z = 0) { this.x = x; this.y = y; this.z = z; } }
    protected double Yaw = .61;
    protected const double Depth = .5, Tall = .95;   // 地面の奥行きは Depth 倍で上下に出る

    protected enum Look { Cloak, Hood, Flat }
    protected struct Rgb { public double r, g, b; public Rgb(double r, double g, double b) { this.r = r; this.g = g; this.b = b; } public Rgb Mul(double k) => new Rgb(r * k, g * k, b * k); }

    // 布の織り（lx・ly は骨組みに固定した点からのドット。fromLeft・toRight は布の端までの長さ）。明るさを返す
    protected abstract double Weave(double lx, double ly, double fromLeft, double toRight, int y);

    int anchorX, anchorY; double shear;
    protected void Anchor(P at, double k = 0) { P a = At(at.x, at.y, at.z); anchorX = Round(a.x); anchorY = Round(a.y); shear = Math.Round(k / .05) * .05; }

    // 目に見えない細かい差は、段にそろえる
    protected Pose Begin(in Shot s, out double sway)
    {
        Pose p = s.pose; Yaw = s.yaw; keep = false; count = 0; Weapon = default;
        p.lean = Math.Round(p.lean / .02) * .02; p.head = Math.Round(p.head / .02) * .02; p.hx = Math.Round(p.hx * 2) / 2; p.hy = Math.Round(p.hy * 2) / 2;
        sway = Math.Round(s.sway * 2) / 2;
        Array.Clear(Pixels, 0, Pixels.Length); Array.Clear(Keep, 0, Keep.Length);
        return p;
    }

    readonly P[] pts = new P[48];
    int count;
    readonly double[] cross = new double[48];

    protected static double Mix(double a, double b, double t) => a + (b - a) * t;
    protected static double Clamp(double v, double a = 0, double b = 1) => v < a ? a : v > b ? b : v;
    protected static int Round(double v) => (int)Math.Floor(v + .5);
    protected static double Hash(double x, double y) { double s = Math.Sin(x * 127.1 + y * 311.7) * 43758.5453; return s - Math.Floor(s); }
    protected P At(double f, double h, double z = 0) { double c = Math.Cos(Yaw), n = Math.Sin(Yaw); return new P(CenterX - f * c + z * n, GroundY - h * Tall + (f * n + z * c) * Depth); }
    protected void Add(double f, double h, double z = 0) { pts[count++] = At(f, h, z); }

    protected static byte B(double v) => (byte)(v < 0 ? 0 : v > 255 ? 255 : Math.Round(v));
    protected void Put(int x, int y, Rgb c)
    {
        if (x < 0 || y < 0 || x >= W || y >= H) return;
        int i = ((H - 1 - y) * W + x) * 4;
        Pixels[i] = B(c.r); Pixels[i + 1] = B(c.g); Pixels[i + 2] = B(c.b); Pixels[i + 3] = 255; Keep[i / 4] = (byte)(keep ? 255 : 0);
    }

    protected void Fill(Rgb color, Look look)
    {
        double top = double.MaxValue, bottom = double.MinValue;
        for (int i = 0; i < count; i++) { top = Math.Min(top, pts[i].y); bottom = Math.Max(bottom, pts[i].y); }
        int y1 = Math.Min(H - 1, (int)Math.Ceiling(bottom));
        for (int y = Math.Max(0, (int)Math.Floor(top)); y <= y1; y++)
        {
            double Y = y + .5; int n = 0;
            for (int i = 0; i < count; i++)
            {
                P a = pts[i], b = pts[(i + 1) % count];
                if ((a.y <= Y) != (b.y <= Y)) cross[n++] = a.x + (Y - a.y) / (b.y - a.y) * (b.x - a.x);
            }
            Array.Sort(cross, 0, n);
            for (int i = 0; i + 1 < n; i += 2)
            {
                double x0 = cross[i], w = cross[i + 1] - x0; if (w == 0) w = 1;
                for (int x = Round(x0); x < Round(cross[i + 1]); x++)
                {
                    double u = (x - x0) / w, l = 1;
                    if (look == Look.Cloak)
                    {
                        double ly = y - anchorY, lx = x - anchorX - ly * shear;
                        l = Weave(lx, ly, x - x0, x0 + w - x, y);
                        l = l < .62 ? .52 : l < .86 ? .74 : l < 1.15 ? 1 : 1.32;   // 明るさは 4 段だけ
                    }
                    else if (look == Look.Hood) l = u > .75 ? .74 : 1;
                    Put(x, y, color.Mul(l));
                }
            }
        }
        count = 0;
    }

    protected void Limb(P a, P b, double r1, double r2, Rgb c)
    {
        P p = At(a.x, a.y, a.z), q = At(b.x, b.y, b.z);
        double dx = q.x - p.x, dy = q.y - p.y, len = dx * dx + dy * dy, R = Math.Max(r1, r2) + 1;
        if (len == 0) len = 1;
        for (int y = (int)Math.Floor(Math.Min(p.y, q.y) - R); y <= Math.Max(p.y, q.y) + R; y++)
            for (int x = (int)Math.Floor(Math.Min(p.x, q.x) - R); x <= Math.Max(p.x, q.x) + R; x++)
            {
                double u = Clamp(((x + .5 - p.x) * dx + (y + .5 - p.y) * dy) / len);
                double ex = x + .5 - p.x - dx * u, ey = y + .5 - p.y - dy * u, r = Mix(r1, r2, u);
                if (ex * ex + ey * ey > r * r) continue;
                double k = (ex + ey * .5) / r;
                Put(x, y, c.Mul(k < -.35 ? 1.25 : k > .4 ? .68 : 1));
            }
    }

    // ★ 2026-12-26 武器を 1 ドットずつ描き込む（絵は FolkArms）。o＝武器の (0,0)、d10・w10＝柄に沿って・横へ 10 ドット進んだ点。まわりに暗い縁
    // ★ 2026-12-26 今描いた武器の位置（SwingGhost が、振りの残像に使う）。in・out＝刃の根元と先。thrust＝突く武器
    public struct Held
    {
        public double x, y, ax, ay, bx, by, d0, d1, w0, w1, inD, inW, outD, outW; public bool thrust; public FolkArms.Paint paint;
        public void Point(double d, double w, out double px, out double py) { px = x + ax * d + bx * w; py = y + ay * d + by * w; }
        public static Held Between(in Held a, in Held b, double u)   // 位置はまっすぐ、向きは回しながら
        {
            Held h = b; h.x = Mix(a.x, b.x, u); h.y = Mix(a.y, b.y, u); Turn(a.ax, a.ay, b.ax, b.ay, u, out h.ax, out h.ay); Turn(a.bx, a.by, b.bx, b.by, u, out h.bx, out h.by); return h;
        }
        static void Turn(double x0, double y0, double x1, double y1, double u, out double x, out double y)
        {
            double p = Math.Atan2(y0, x0), q = Math.Atan2(y1, x1) - p; while (q > Math.PI) q -= 2 * Math.PI; while (q < -Math.PI) q += 2 * Math.PI;
            double l = Mix(Math.Sqrt(x0 * x0 + y0 * y0), Math.Sqrt(x1 * x1 + y1 * y1), u), a = p + q * u; x = Math.Cos(a) * l; y = Math.Sin(a) * l;
        }
    }
    public Held Weapon { get; private set; }
    protected void Reaches(double inD, double inW, double outD, double outW, bool thrust = false) { Held h = Weapon; h.inD = inD; h.inW = inW; h.outD = outD; h.outW = outW; h.thrust = thrust; h.paint = lastPaint; Weapon = h; }
    FolkArms.Paint lastPaint;
    // 自分で描いた武器（村長の木剣）の位置も、残像に使う。a＝先への向き
    protected void Track(P o, double ax, double ay, double d1, double wide, double inD, double outD, bool thrust, FolkArms.Paint paint) { Weapon = paint == null ? default : new Held { x = o.x, y = o.y, ax = ax, ay = ay, bx = -ay, by = ax, d0 = -9, d1 = d1, w0 = -wide, w1 = wide, inD = inD, outD = outD, thrust = thrust, paint = paint }; }

    static readonly FolkArms.Ink[] carved = new FolkArms.Ink[W * H];
    protected void Carve(P o, P d10, P w10, double d0, double d1, double w0, double w1, FolkArms.Paint paint)
    {
        P q = At(o.x, o.y, o.z), a = At(d10.x, d10.y, d10.z), b = At(w10.x, w10.y, w10.z);
        double ax = (a.x - q.x) / 10, ay = (a.y - q.y) / 10, bx = (b.x - q.x) / 10, by = (b.y - q.y) / 10, det = ax * by - ay * bx;
        double al = Math.Sqrt(ax * ax + ay * ay) + 1e-6, bl = Math.Sqrt(bx * bx + by * by) + 1e-6;
        if (Math.Abs(det) < .3 * al * bl || bl < .45) { double k = (det < 0 ? -1 : 1) * Math.Max(.62, bl); bx = -ay / al * k; by = ax / al * k; det = ax * by - ay * bx; bl = Math.Abs(k); }   // 真横から見て薄くつぶれる時も、少し面を見せる
        if (al < .12) return;
        lastPaint = paint; Weapon = new Held { x = q.x, y = q.y, ax = ax, ay = ay, bx = bx, by = by, d0 = d0, d1 = d1, w0 = w0, w1 = w1 };
        double ld = (-.55 * ax - .83 * ay) / al, lw = (-.55 * bx - .83 * by) / bl;
        double l = 1e9, r = -1e9, t = 1e9, u = -1e9;
        for (int i = 0; i < 4; i++) { double d = (i & 1) == 0 ? d0 : d1, w = (i & 2) == 0 ? w0 : w1, x = q.x + ax * d + bx * w, y = q.y + ay * d + by * w; l = Math.Min(l, x); r = Math.Max(r, x); t = Math.Min(t, y); u = Math.Max(u, y); }
        int x0 = Math.Max(1, (int)l - 1), x1 = Math.Min(W - 2, (int)r + 2), y0 = Math.Max(1, (int)t - 1), y1 = Math.Min(H - 2, (int)u + 2);
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { double X = x + .5 - q.x, Y = y + .5 - q.y; carved[y * W + x] = paint((X * by - Y * bx) / det, (Y * ax - X * ay) / det, ld, lw); }
        Rgb edge = new Rgb(20, 18, 24);
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
        {
            int i = y * W + x; FolkArms.Ink c = carved[i];
            if (c.a != 0) Put(x, y, new Rgb(c.r, c.g, c.b));
            else if (x > x0 && carved[i - 1].a != 0 || x < x1 && carved[i + 1].a != 0 || y > y0 && carved[i - W].a != 0 || y < y1 && carved[i + W].a != 0) Put(x, y, edge);
        }
    }
    // 割れた石（投げる石と同じ絵）
    protected void Pebble(P at, double r) => Carve(at, new P(at.x, at.y + r * 10 / Tall, at.z), new P(at.x - r * 10, at.y, at.z), -1.3, 1.3, -1.3, 1.3, FolkArms.Stone);

    protected void Line(P a, P b, Rgb c)
    {
        P p = At(a.x, a.y, a.z), q = At(b.x, b.y, b.z);
        int n = Math.Max(1, (int)Math.Ceiling(Math.Max(Math.Abs(q.x - p.x), Math.Abs(q.y - p.y))));
        for (int i = 0; i <= n; i++) Put(Round(Mix(p.x, q.x, i / (double)n)), Round(Mix(p.y, q.y, i / (double)n)), c);
    }

    // 2 本の骨（l1・l2）で a から b へ届かせる。side：曲がる向き
    protected static void Reach(P a, P b, double l1, double l2, double side, out P joint, out P end)
    {
        double dx = b.x - a.x, dy = b.y - a.y, d = Math.Sqrt(dx * dx + dy * dy); if (d == 0) d = .01;
        double m = Math.Min(d, l1 + l2 - .05);
        dx /= d; dy /= d;
        end = new P(a.x + dx * m, a.y + dy * m);
        m = Math.Max(m, .01);
        double u = (m * m + l1 * l1 - l2 * l2) / (2 * m), v = Math.Sqrt(Math.Max(0, l1 * l1 - u * u)) * side;
        joint = new P(a.x + dx * u - dy * v, a.y + dy * u + dx * v);
    }

    // 腕を隠す翼：外套が腕に掛かって垂れる
    protected void Veil(P sh, P h, Rgb color, double len, double flare, double open, double sway, double release)
    {
        Anchor(sh);
        double v = Clamp(open * 1.4), L = len * (.35 + .65 * v), k = 1 - release * .36, d = flare > 0 ? 1 : -1;
        double tx = Mix(sh.x, h.x + flare, k), ty = Mix(sh.y, h.y, k) + 3;
        P M(double u) => new P(Mix(sh.x, tx, u), Mix(sh.y + 3, ty, u) + Math.Sin(u * Math.PI) * 4 * v, Mix(sh.z, h.z, u));
        void AddM(double u) { P m = M(u); Add(m.x, m.y, m.z); }
        Add(sh.x, sh.y + 4, sh.z); AddM(.3); AddM(.55); AddM(.8); AddM(1); Add(tx + d * 1.5, ty - 4, h.z);
        for (int i = 0; i < 6; i++)
        {
            double u = 1 - i / 6.0, drop = L * (1.12 - Math.Abs(u - .86) * .85), z = sway * (.4 + i * .12) - d * 3 * v;
            P a = M(u), b = M(u - .09);
            Add(a.x + z + d * 1.5, a.y - drop, a.z); Add(b.x + z * .5, b.y - drop * (u > .4 ? .52 : .8), b.z);
        }
        Add(sh.x + (flare > 0 ? 3 : -3), sh.y - L * .8, sh.z);
        Fill(color, Look.Cloak);
        for (int i = 1; i < 5; i++)
        {
            P a = M(i / 5.0 + .05);
            Line(new P(a.x, a.y - L * .3, a.z), new P(a.x + sway * .4 - d * 2 * v, a.y - L * .78, a.z), color.Mul(.62));
        }
    }
}
