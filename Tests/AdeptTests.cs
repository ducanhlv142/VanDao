using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao.Core;

/// <summary>People who cultivate: how far they are, what they can do, and whether somebody with ordinary hands can still beat them.</summary>
static partial class CoreTests
{
    /// <summary>What an eye saw a moment ago. The hands act on this and never on now.</summary>
    sealed class Glimpse { public ShadePhase Phase; public string Move; public Vec2 Foe, Facing, Aim; public float Range, Arc; public long LeftMs; public List<(Vec2 at, float radius, long left)> Marks; public List<(Vec2 at, Vec2 way, float speed, float radius)> Shots; }

    /// <summary>Somebody who sees everything lateMs too late and steps to the emptiest side. Good enough to win, never perfect.</summary>
    static Func<World, PlayerInput> Sparrer(int lateMs, int seed = 0, int blind = 0)
    {
        var seen = new Queue<Glimpse>(); var luck = new Random(seed); int missed = 0; Vec2 way = Vec2.Zero; long thinkMs = -1;
        return w =>
        {
            seen.Enqueue(new Glimpse
            {
                Phase = w.Shade, Move = w.Foe.Move, Foe = w.ShadePos, Facing = w.ShadeFacing, Aim = w.ShadeAim, Range = w.Foe.Range, Arc = w.Foe.Arc, LeftMs = w.Foe.TelegraphMs - w.ShadeElapsedMs,
                Marks = w.FoeMarks.ConvertAll(m => (m.Position, m.Radius, m.StrikeMs - w.TimeMs)), Shots = w.FoeShots.ConvertAll(s => (s.Position, s.Direction, s.Speed, s.Radius))
            });
            var input = new PlayerInput { AimPoint = w.ShadePos };
            if (seen.Count <= lateMs / World.TickMs) return input;
            Glimpse g = seen.Dequeue(); float late = lateMs / 1000f; Vec2 me = w.PlayerPos;
            float Danger(Vec2 p, float ahead)
            {
                float bad = 0;
                foreach (var (at, radius, left) in g.Marks) { float t = left / 1000f - late; if (t > -0.05f && t < 1 && Vec2.Distance(at, p) < radius + 0.25f) bad += 3 - t; }
                foreach (var s in g.Shots) for (float t = 0; t <= 0.7f; t += 0.1f) { Vec2 at = s.at + s.way * (s.speed * (late + t)), then = me + (p - me) * Math.Min(1, t / ahead); if (Vec2.Distance(at, then) < s.radius + tuning.PlayerRadius + 0.2f) { bad += 3 - t; break; } }
                if (g.Phase == ShadePhase.Telegraph || g.Phase == ShadePhase.Rush)
                {
                    Vec2 to = p - g.Foe; float along = Vec2.Dot(to, g.Facing), aside = Math.Abs(to.X * g.Facing.Y - to.Y * g.Facing.X);
                    if (g.Move == "charge" ? along > -0.5f && along < g.Range + 0.5f && aside < 1.1f : g.Move == "burst" || g.Move == "nova" ? Vec2.Distance(g.Aim, p) < g.Range + 0.3f : g.Move == "cut" || g.Move == "slam" ? Geometry.InArc(g.Foe, g.Facing, g.Range + 0.4f, Math.Min(360, g.Arc + 20), p) : g.Move == "row" ? along > 0 && aside < 1.3f : (g.Move == "wave" || g.Move == "fan" && g.Arc < 200) && along > 0 && aside < 0.7f && to.Length > 1.2f) bad += 2.5f;
                }
                return bad;
            }
            float want = g.Phase == ShadePhase.Recover || g.Move == "wave" || g.Move == "fan" || g.Move == "rain" || g.Move == "ring" ? 1.3f : g.Phase == ShadePhase.Telegraph ? 3.2f : 2.2f;
            if (w.TimeMs >= thinkMs)
            {
                thinkMs = w.TimeMs + 120; float best = float.MaxValue;
                if (luck.Next(100) < blind) missed = 4; else if (missed > 0) missed--;
                for (int i = 0; i <= 16; i++)
                {
                    double a = i * Math.PI / 8; Vec2 d = i == 16 ? Vec2.Zero : new Vec2((float)Math.Cos(a), (float)Math.Sin(a)), p = me + d * (tuning.PlayerSpeed * 0.35f);
                    float cost = (missed > 0 ? 0 : Danger(p, 0.35f) * 4) + Math.Abs(Vec2.Distance(p, w.ShadePos) - want) + (p.X < 0.7f || p.Y < 0.7f || p.X > w.Floor.X - 0.7f || p.Y > w.Floor.Y - 0.7f ? 3 : 0);
                    if (cost < best) { best = cost; way = d; }
                }
            }
            input.Move = way;
            float here = missed > 0 ? 0 : Danger(me, 0.35f);
            if (Vec2.Distance(me, w.ShadePos) < tuning.SlashRange - 0.1f && w.Action == PlayerAction.None && here < 1) input.Press = Command.Slash;
            else if (here > 2.4f && w.Action == PlayerAction.None && way.LengthSq > 0) input.Press = Command.Dash;
            return input;
        };
    }

    /// <summary>A bout against one of them at a realm, on open ground. True when it was won.</summary>
    static bool Bout(string who, Realm theirs, Realm mine, Func<World, PlayerInput> hands, out World w, Action<World> watch = null)
    {
        GameFlow f = Started(); MakePeace(f); w = f.World; w.LearnOfVein(); w.TravelTo(Place.Reeds); w.PlayerPos = new Vec2(9, 3.4f);
        Grow(w, mine); w.PlayerHp = w.MaxHp; w.RehearseBout(who, theirs);
        World x = w; watch?.Invoke(x);
        return RunUntil(w, v => !v.InTrial, v => { watch?.Invoke(v); return hands(v); }, 150000).LastOrDefault(e => e.Kind == EventKind.TrialEnded).Tag?.Contains("won") ?? false;
    }
    static readonly string[] Fighters = { "swordsman", "talismanist", "tinker", "anchorer", "cranekeeper", "seeker" };

    static void AdeptKits()
    {
        GameFlow f = Started(); World w = f.World; AdeptsDef d = w.Wilds.Adepts;
        foreach (Element e in Enum.GetValues(typeof(Element))) Check(d.Moves.Where(m => m.Element == e).Select(m => m.Shape).Distinct().Count() >= 3, "the same thing again for " + e);
        foreach (AdeptMove m in d.Moves) Whole(f.T("ui.adept." + m.Id));
        foreach (string who in Fighters)
            foreach (Realm r in new[] { Realm.Qi, Realm.Foundation, Realm.Core, Realm.Soul })
            {
                var used = new HashSet<string>(); int most = 0; bool two = false;
                Bout(who, r, r, v => { v.PlayerHp = v.MaxHp; if (v.FoeArt != null) used.Add(v.FoeArt.Id); most = Math.Max(most, v.FoeShield); if (v.TimeMs % 400 == 0 && v.TimeMs > 60000) v.DamageShade(6); two |= v.FoeDoubled; return Idle(v); }, out World x);
                Equal((int)r + 1, used.Count, who + " at " + r + " knows one thing more than below"); Equal(d.Shield[(int)r], most, "qi round the body"); Equal(r == Realm.Soul, two, "a second one");
                Check(x.FoeShots.Count == 0 && x.FoeMarks.Count == 0 && x.FoeRealm == null && x.FoeShield == 0, "something still flying"); Check(x.IsSafePoint, "never came to rest");
            }
        // They hold back for whoever stands lower, and each thing they do has a nature that can be answered.
        Bout("swordsman", Realm.Soul, Realm.Soul, Idle, out World _, v => { if (v.FoeArt != null) Equal((Element?)Element.Metal, v.FoeNature, "metal"); });
    }

    static void AdeptHands()
    {
        var told = new List<string>();
        foreach (Realm r in new[] { Realm.Qi, Realm.Foundation, Realm.Core, Realm.Soul })
        {
            int good = 0, slow = 0, n = 0; double secs = 0, still = 0; double left = 0, tired = 0, least = 0;
            Action<World> Watch(Action<double> set) => v => { if (v.InTrial) set(v.PlayerHp / (double)v.MaxHp); };
            foreach (string who in Fighters)
                for (int i = 0; i < 3; i++)
                {
                    n++; if (Bout(who, r, r, Sparrer(200, i, 6), out World w, Watch(x => least = x))) good++; left += least; secs += w.TimeMs / 1000.0;
                    if (Bout(who, r, r, Sparrer(330, i, 25), out _, Watch(x => least = x))) slow++; tired += least;
                    if (i == 0 && Bout(who, r, r, Idle, out _)) still++;
                }
            told.Add(r + ": tay khá " + good + "/" + n + " (" + (secs / n).ToString("0") + " s, còn " + (100 * left / n).ToString("0") + "% máu), tay chậm " + slow + "/" + n + " (còn " + (100 * tired / n).ToString("0") + "% máu)");
            Console.WriteLine("      (" + told.Last() + ")");
            Check(still == 0, "standing still wins");
            Check(good * 10 >= n * 6, "too hard at " + r + ": " + good + " of " + n); Check(tired / n < 0.75, "nothing to be afraid of at " + r + ": " + tired / n);
        }
    }

    static void AdeptSense()
    {
        GameFlow f = Started(); World w = f.World; string abbot = w.Paths.AbbotId, porter = w.Villagers.First(v => v.Def.Trade == "porter").Def.Id, rival = Rival(w, "swordsman");
        Equal(null, f.SenseLine(abbot), "before the foundation nobody sees it"); Grow(w, Realm.Foundation);
        Equal(null, f.SenseLine(porter), "an ordinary man"); Check(f.SenseLine(abbot).Contains(f.T("realm.foundation")), "an abbot"); Equal(f.T("ui.sense.veiled"), f.SenseLine(w.Paths.WandererId), "somebody who does not want it");
        Equal(f.T("ui.sense.veiled"), f.SenseLine(w.Dreams.Seller.Id), "the seller"); int then = w.StageOfPerson(rival); w.PassDays(200); Check(w.StageOfPerson(rival) > then + 100 && w.RealmOfPerson(rival) > Realm.Foundation, "others get on as well"); w.PassDays(2000); Check(w.StageOfPerson(rival) <= w.Wilds.Adepts.People["swordsman"].Top, "but not for ever");
        Grow(w, Realm.Qi); w.Realm = Realm.Foundation; string elder = w.WildFolk.Concat(w.Villagers).First(v => v.Def.Trade == "swordelder").Def.Id; Check(w.SenseOf(elder) != null, "an elder"); Whole(f.SenseLine(elder));
        string json = Data().Folk; void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => FolkCatalog.Parse(json.Replace(from, to), tuning, Words()), what); }
        Bad("\"id\": \"vinelash\", \"element\": \"Wood\"", "\"id\": \"vinelash\", \"element\": \"Fire\"", "nothing for wood"); Bad("\"shape\": \"nova\"", "\"shape\": \"smile\"", "no such shape"); Bad("\"breakMs\": 900", "\"breakMs\": 905", "half a tick"); Bad("\"who\": \"tinker\"", "\"who\": \"talismanist\"", "twice the same"); Bad("\"shield\": [0, 25, 45, 70, 90]", "\"shield\": [0, 25, 45, 70]", "a realm short");
        foreach (string who in w.Wilds.Adepts.People.Keys) Check(who.StartsWith("road.") ? w.Karma.Foe(who) != null : f.HasText("role." + who), "nobody is " + who);
    }

    static void AdeptAwe()
    {
        int Waits(Realm r) { World w = Meeting("boar", out _); w.Realm = r; int most = 0; Run(w, 14000, v => { v.PlayerHp = v.MaxHp; if (v.Shade == ShadePhase.Recover && !v.FoeHeld) most = Math.Max(most, (int)v.ShadeElapsedMs); return Idle(v); }); return most; }
        int low = Waits(Realm.Foundation), core = Waits(Realm.Core), soul = Waits(Realm.Soul); Check(low < core && core < soul, "beasts do not care: " + low + ", " + core + ", " + soul);
    }
}
