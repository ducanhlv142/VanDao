using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>One thing a cultivator can do in a fight. The shape says where it lands, the numbers how fast and how wide.</summary>
    public sealed class AdeptMove
    {
        /// <summary>cut, charge, burst and slam are the shapes beasts have too. nova goes off round the one who does it, wave and fan fly, and rain, row and ring come down out of the ground or the sky.</summary>
        public static readonly string[] Shapes = { "cut", "charge", "burst", "slam", "nova", "wave", "fan", "rain", "row", "ring" };
        public string Id, Shape;
        public Element Element;
        /// <summary>The realm somebody has to have reached.</summary>
        public Realm From;
        public int Percent, TelegraphMs, RecoverMs, Count, GapMs;
        public float Range, Arc, Rush, Speed, Radius;
        public bool Flies => Shape == "wave" || Shape == "fan";
        public bool Falls => Shape == "rain" || Shape == "row" || Shape == "ring";
    }

    /// <summary>How far somebody has come by themselves. Whoever is not listed is an ordinary person.</summary>
    public sealed class AdeptDef
    {
        /// <summary>A trade, or the id of a fighter met on the road.</summary>
        public string Who;
        /// <summary>Hundredths, a hundred to a realm. Pace is how many a hundred days bring, and Top is where they stop.</summary>
        public int Stage, Pace, Top;
        public Element Element;
        /// <summary>Nobody can read them, or they do not want to be read.</summary>
        public bool Veiled;
    }

    public sealed class AdeptsDef
    {
        public readonly List<AdeptMove> Moves = new List<AdeptMove>();
        public readonly Dictionary<string, AdeptDef> People = new Dictionary<string, AdeptDef>();
        /// <summary>By realm: what the qi round a body takes before the body does, and how much longer an ordinary beast hesitates in front of the player.</summary>
        public readonly int[] Shield = new int[5], Awe = new int[5];
        public int BreakMs, DoubleMs, DamagePercent, TempoPercent, SlipEvery;

        public static AdeptsDef Parse(JsonObject o)
        {
            var d = new AdeptsDef();
            T Word<T>(JsonObject p, string key) where T : struct { string s = p.String(key); return Enum.TryParse(s, out T v) && v.ToString() == s ? v : throw new DataException(p.Where + "." + key + ": unknown value " + s); }
            int Ticks(JsonObject p, string key, int min) { int ms = p.Int(key, min, 60000); return ms % World.TickMs == 0 ? ms : throw new DataException(p.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }
            foreach (object raw in o.List("moves"))
            {
                var p = new JsonObject(raw, o.Where + ".moves[" + d.Moves.Count + "]");
                var m = new AdeptMove
                {
                    Id = p.String("id"), Shape = p.String("shape"), Element = Word<Element>(p, "element"), From = Word<Realm>(p, "from"), Percent = p.Int("percent", 1, 300), TelegraphMs = Ticks(p, "telegraphMs", 200), RecoverMs = Ticks(p, "recoverMs", 200),
                    Range = p.Float("range", 0.5f, 20)
                };
                if (Array.IndexOf(AdeptMove.Shapes, m.Shape) < 0) throw new DataException(p.Where + ".shape: unknown value " + m.Shape);
                if (d.Moves.Exists(x => x.Id == m.Id)) throw new DataException(p.Where + ".id: twice " + m.Id);
                m.Arc = m.Shape == "cut" || m.Shape == "fan" ? p.Float("arcDegrees", 5, 360) : 360;
                if (m.Shape == "charge") m.Rush = p.Float("rush", 1, 20);
                if (m.Flies) { m.Speed = p.Float("speed", 1, 20); m.Radius = p.Float("radius", 0.05f, 2); }
                if (m.Falls) { m.Radius = p.Float("radius", 0.2f, 5); m.GapMs = Ticks(p, "gapMs", 0); }
                m.Count = m.Shape == "fan" || m.Falls ? p.Int("count", 2, 24) : 1;
                p.Done();
                d.Moves.Add(m);
            }
            foreach (Element e in new[] { Element.Wood, Element.Fire, Element.Earth, Element.Metal, Element.Water })
                foreach (Realm r in new[] { Realm.Qi, Realm.Foundation, Realm.Core, Realm.Soul })
                    if (!d.Moves.Exists(m => m.Element == e && m.From == r)) throw new DataException(o.Where + ".moves: nothing new for " + e + " at " + r);
            foreach (object raw in o.List("people"))
            {
                var p = new JsonObject(raw, o.Where + ".people[" + d.People.Count + "]");
                var a = new AdeptDef { Who = p.String("who"), Stage = p.Int("stage", 0, 499), Pace = p.Int("pace", 0, 1000), Element = Word<Element>(p, "element") };
                a.Top = p.Int("top", a.Stage, 499);
                a.Veiled = p.Has("veiled") && p.Bool("veiled");
                if (d.People.ContainsKey(a.Who)) throw new DataException(p.Where + ".who: twice " + a.Who);
                p.Done();
                d.People[a.Who] = a;
            }
            void Row(string key, int[] into) { List<object> all = o.List(key); if (all.Count != into.Length) throw new DataException(o.Where + "." + key + ": one for each realm"); for (int i = 0; i < all.Count; i++) into[i] = all[i] is double v && v >= 0 && v <= 1000 && v == Math.Floor(v) ? (int)v : throw new DataException(o.Where + "." + key + ": must hold whole numbers"); }
            Row("shield", d.Shield);
            Row("awe", d.Awe);
            d.DamagePercent = o.Int("damagePercent", 0, 200); d.TempoPercent = o.Int("tempoPercent", 0, 20); d.SlipEvery = o.Int("slipEvery", 1, 100);
            d.BreakMs = Ticks(o, "breakMs", 0);
            d.DoubleMs = Ticks(o, "doubleMs", 0);
            o.Done();
            return d;
        }
    }

    /// <summary>Something a cultivator threw. Born later than now: it is still gathering where it stands.</summary>
    public sealed class FoeShot { public Vec2 Position, Direction; public float Speed, Radius, Left; public int Damage, Volley; public long BornMs; public Element Element; }
    /// <summary>Ground that something is about to come down on.</summary>
    public sealed class FoeMark { public Vec2 Position; public float Radius; public int Damage, WarnMs; public long StrikeMs; public Element Element; }

    /// <summary>
    /// People who cultivate, how far they have come, and what that looks like when they fight. Each realm adds something to what the one below could do: a longer reach, then things that fly and a body behind qi, then the ground itself, then a second one of them.
    /// </summary>
    public sealed partial class World
    {
        AdeptsDef Adepts => Wilds?.Adepts;

        // ---- how far somebody has come ----

        /// <summary>Hundredths, a hundred to a realm, or -1 for an ordinary person. Time brings them on as it does the player.</summary>
        public int StageOfPerson(string id)
        {
            AdeptDef a = AdeptOf(id);
            if (a == null) return -1;
            if (IsFellow(id)) return FellowOf(id) is Fellow f ? FellowStage(f, Day) : a.Stage;
            // Whoever sits there now has only begun.
            return IsHeir(id) ? Math.Min(a.Stage, 40) : Math.Min(a.Top, a.Stage + a.Pace * Day / 100);
        }
        AdeptDef AdeptOf(string id) => Adepts != null && id != null && PersonOf(id) is Villager v && Adepts.People.TryGetValue(v.Def.Trade, out AdeptDef a) ? a : null;
        public bool IsVeiled(string id) => AdeptOf(id)?.Veiled ?? false;
        public Element ElementOfPerson(string id) => AdeptOf(id)?.Element ?? Element.Water;
        public Realm RealmOfPerson(string id) => (Realm)Math.Max(0, StageOfPerson(id) / 100);

        /// <summary>What the player makes of somebody at a glance: null without the sense for it or for ordinary people, "veiled", "deep", or "read".</summary>
        public string SenseOf(string id)
        {
            if (!HasCircuit || StageOfPerson(id) < 0) return null;
            if (IsVeiled(id)) return "veiled";
            return RealmOfPerson(id) > Realm + (HasSoulArt ? 2 : 1) ? "deep" : "read";
        }

        /// <summary>How much longer an ordinary beast needs before it dares again.</summary>
        int AwePercent => Adepts == null || beast == null || adept != null || FightsWarden || FightsGreat || OnRiver ? 0 : Adepts.Awe[(int)Realm];

        // ---- a fight ----

        AdeptDef adept;
        /// <summary>The numbers the fighter came with. Their own old way of striking stays between the learned ones.</summary>
        FoeDef adeptOwn;
        Realm adeptRealm;
        int adeptBeat, adeptHits;
        bool adeptRaised;
        readonly List<AdeptMove> adeptKit = new List<AdeptMove>();
        /// <summary>What they are doing right now, or null while it is only their own hands.</summary>
        public AdeptMove FoeArt { get; private set; }
        /// <summary>The realm they fight at. They hold back for whoever stands lower.</summary>
        public Realm? FoeRealm => adept == null ? (Realm?)null : adeptRealm;
        public Element? FoeElement => adept?.Element;
        public int FoeShield { get; private set; }
        public int FoeShieldMost { get; private set; }
        /// <summary>Somebody whose soul can walk is in two places once it gets serious.</summary>
        public bool FoeDoubled { get; private set; }
        public Vec2 FoeDouble { get; private set; }
        public readonly List<FoeShot> FoeShots = new List<FoeShot>();
        public readonly List<FoeMark> FoeMarks = new List<FoeMark>();

        /// <summary>Somebody who has learned things takes the place of the plain fighter that has just been set up.</summary>
        void FightAs(string who, int above)
        {
            if (Adepts == null || !Adepts.People.TryGetValue(who, out AdeptDef a)) return;
            FightAs(a, (Realm)Math.Min(Math.Min(a.Top, a.Stage + a.Pace * Day / 100) / 100, (int)Realm + above));
        }
        void FightAs(AdeptDef a, Realm realm)
        {
            adept = a;
            adeptOwn = Foe;
            adeptRealm = realm > Realm.Soul ? Realm.Soul : realm;
            adeptBeat = adeptHits = 0;
            adeptKit.Clear();
            adeptKit.AddRange(KitOf(Adepts, a.Element, adeptRealm));
            FoeShield = FoeShieldMost = Adepts.Shield[(int)adeptRealm];
            FoeDoubled = false;
            FoeArt = null;
        }

        /// <summary>For tests and the start-up check: a bout with a kind of person, wherever the player stands.</summary>
        public void RehearseBoutEnd() { if (Sparring) EndSpar("won"); }
        public void RehearseBout(string who, Realm realm)
        {
            RivalDef r = Veins.Rivals.Find(x => x.Person.Trade == who) ?? Veins.Rivals[0];
            StartTrial();
            hpBefore = PlayerHp;
            qiBefore = QiMilli;
            rivalFoe = GrownFoe(r.Foe);
            Sparring = true;
            FightAs(Adepts.People[who], realm);
            CallShade();
        }

        void ForgetAdept()
        {
            adept = null;
            adeptOwn = null;
            FoeArt = null;
            FoeShield = FoeShieldMost = 0;
            FoeDoubled = false;
            FoeShots.Clear();
            FoeMarks.Clear();
        }

        /// <summary>What somebody of this kind has learned by then, the best first: nobody saves it for later.</summary>
        internal static List<AdeptMove> KitOf(AdeptsDef d, Element e, Realm realm) { List<AdeptMove> kit = d.Moves.FindAll(m => m.Element == e && m.From <= realm); kit.Reverse(); return kit; }
        /// <summary>Null when it is only their own hands.</summary>
        internal static AdeptMove NextOf(List<AdeptMove> kit, Realm realm, int beat)
        {
            bool hands = realm < Realm.Core ? beat % 2 == 0 : beat % 3 == 0;
            return hands || kit.Count == 0 ? null : kit[(realm < Realm.Core ? beat / 2 : beat - beat / 3 - 1) % kit.Count];
        }
        internal static FoeDef Learned(FoeDef o, AdeptMove m, Realm realm, AdeptsDef d)
        {
            int r = (int)realm, hurt = o.Damage * (100 + d.DamagePercent * r) / 100;
            int Sooner(int ms) => ms * (100 - d.TempoPercent * r) / 100 / TickMs * TickMs;
            return new FoeDef
            {
                Id = o.Id, Move = m == null ? o.Move : m.Shape, Hp = o.Hp, Damage = Math.Max(1, m == null ? hurt : hurt * m.Percent / 100), TelegraphMs = m == null ? o.TelegraphMs : m.TelegraphMs, RecoverMs = Sooner(m == null ? o.RecoverMs : m.RecoverMs),
                Speed = o.Speed * (100 + 5 * r) / 100, Range = m == null ? o.Range : m.Range, Arc = m == null ? o.Arc : m.Arc, Sight = o.Sight, Rush = m == null ? o.Rush : m.Rush
            };
        }

        /// <summary>Own hands, a learned thing, own hands, the next learned thing. The higher, the less often it is only hands.</summary>
        void NextFoeArt()
        {
            if (adeptBeat > 0 && !adeptRaised) return; // slipped away before it was done: it is still to come
            adeptRaised = false;
            FoeArt = NextOf(adeptKit, adeptRealm, adeptBeat++);
            // The higher somebody stands, the harder they hit and the sooner they are ready again.
            FoeDef next = Learned(adeptOwn, FoeArt, adeptRealm, Adepts);
            if (ArenaFoe != null && ArenaFoe.Read) next.TelegraphMs = next.TelegraphMs * (100 + Arena.ReadPercent) / 100 / TickMs * TickMs; // whoever was watched has no secrets
            if (beast != null) beast = next; else rivalFoe = next;
        }

        /// <summary>How close they want to be before they raise a hand.</summary>
        internal static bool IsFar(string move) => FarShape(move);
        static bool FarShape(string move) => move == "wave" || move == "fan" || move == "rain" || move == "row" || move == "ring";

        /// <summary>The arm comes down on something that flies or falls.</summary>
        void ReleaseFoeArt(FoeDef foe)
        {
            AdeptMove m = FoeArt;
            Emit(EventKind.ShadeStruck, ShadePos);
            Emit(EventKind.FoeArt, ShadePos, (int)m.Element, m.Id);
            foreach (FoeShot s in ShotsOf(m, foe.Damage, ShadePos, ShadeFacing, TimeMs, m.Flies ? ++foeVolley : 0)) FoeShots.Add(s);
            foreach (FoeMark k in MarksOf(m, foe.Damage, ShadePos, ShadeFacing, PlayerPos, TimeMs)) { k.Position = OnFloor(k.Position); FoeMarks.Add(k); }
        }

        /// <summary>What one release sends flying. Empty when it is something that falls.</summary>
        internal static List<FoeShot> ShotsOf(AdeptMove m, int damage, Vec2 from, Vec2 facing, long now, int volley)
        {
            var all = new List<FoeShot>();
            if (!m.Flies) return all;
            float aim = (float)Math.Atan2(facing.Y, facing.X), half = m.Shape == "fan" ? m.Arc * (float)Math.PI / 360 : 0;
            bool round = m.Arc >= 360;
            for (int i = 0; i < m.Count; i++)
            {
                float a = m.Count == 1 ? aim : aim - half + 2 * half * i / (round ? m.Count : m.Count - 1);
                var way = new Vec2((float)Math.Cos(a), (float)Math.Sin(a));
                all.Add(new FoeShot { Position = from + way * 0.5f, Direction = way, Speed = m.Speed, Radius = m.Radius, Left = m.Range, Damage = damage, Volley = volley, BornMs = now, Element = m.Element });
            }
            return all;
        }
        /// <summary>Where one release comes down. Empty when it is something that flies.</summary>
        internal static List<FoeMark> MarksOf(AdeptMove m, int damage, Vec2 from, Vec2 facing, Vec2 prey, long now)
        {
            var all = new List<FoeMark>();
            if (!m.Falls) return all;
            float aim = (float)Math.Atan2(facing.Y, facing.X);
            Vec2 Turned(float a) => new Vec2((float)Math.Cos(a), (float)Math.Sin(a));
            for (int i = 0; i < m.Count; i++)
            {
                Vec2 at;
                if (m.Shape == "row") at = from + facing * (m.Range * (i + 1) / m.Count);
                else if (m.Shape == "ring") at = i == m.Count - 1 ? prey : prey + Turned(aim + i * 2 * (float)Math.PI / (m.Count - 1)) * (m.Radius * 2.6f);
                else at = i == 0 ? prey : prey + Turned(aim + i * 2.4f) * (m.Radius * 1.1f * (float)Math.Sqrt(i) + 0.5f);
                int warn = 700 + m.GapMs * i;
                all.Add(new FoeMark { Position = at, Radius = m.Radius, Damage = damage, WarnMs = warn, StrikeMs = now + warn, Element = m.Element });
            }
            return all;
        }
        Vec2 OnFloor(Vec2 at) => new Vec2(Math.Max(0, Math.Min(Floor.X, at.X)), Math.Max(0, Math.Min(Floor.Y, at.Y)));

        /// <summary>Whatever one of the two does, the other has something to add.</summary>
        void DoubleStrikes(FoeDef foe)
        {
            if (FoeDoubled && ++foeVolley > 0) Throw(new AdeptMove { Element = adept.Element, Speed = 6.5f, Radius = 0.35f, Range = 9 }, Math.Max(1, foe.Damage * 2 / 3), FoeDouble, (PlayerPos - FoeDouble).NormalizedOr(ShadeFacing), Adepts.DoubleMs);
        }
        int foeVolley;
        void Throw(AdeptMove m, int damage, Vec2 from, Vec2 way, int later) => FoeShots.Add(new FoeShot { Position = from + way * 0.5f, Direction = way, Speed = m.Speed, Radius = m.Radius, Left = m.Range, Damage = damage, Volley = foeVolley, BornMs = TimeMs + later, Element = m.Element });

        /// <summary>What is on its way or about to come down. Pillars stop what flies, and stepping aside in the last moment counts as it always does.</summary>
        void TickFoeArts()
        {
            for (int i = FoeShots.Count - 1; i >= 0; i--)
            {
                FoeShot s = FoeShots[i];
                if (TimeMs < s.BornMs) continue;
                float step = s.Speed * Dt;
                s.Position += s.Direction * step;
                s.Left -= step;
                bool hits = Vec2.Distance(s.Position, PlayerPos) <= s.Radius + Tuning.PlayerRadius, gone = s.Left <= 0 || Columns.Exists(c => Vec2.Distance(c.Position, s.Position) < c.Radius);
                if (!hits && !gone) continue;
                FoeShots.RemoveAt(i);
                Emit(EventKind.FoeShotEnded, s.Position, (int)s.Element, hits ? "hit" : "gone");
                if (!hits) continue;
                if (PlayerInvulnerable) Evaded(); else { struckBy = s.Element; DamagePlayer(s.Damage, "shade"); struckBy = null; }
                if (!InTrial) return;
                FoeShots.RemoveAll(x => x.Volley == s.Volley); // one throw hurts once, however close one stood
                i = Math.Min(i, FoeShots.Count);
            }
            for (int i = 0; i < FoeMarks.Count; i++)
            {
                FoeMark m = FoeMarks[i];
                if (TimeMs < m.StrikeMs) continue;
                FoeMarks.RemoveAt(i--);
                Emit(EventKind.FoeMarkStruck, m.Position, (int)m.Element);
                if (Vec2.Distance(m.Position, PlayerPos) > m.Radius) continue;
                if (PlayerInvulnerable) Evaded(); else { struckBy = m.Element; DamagePlayer(m.Damage, "shade"); struckBy = null; }
                if (!InTrial) return;
            }
            if (FoeDoubled) FoeDouble = PlayerPos + (PlayerPos - ShadePos).NormalizedOr(new Vec2(1, 0)) * Math.Min(4, Math.Max(2.4f, Vec2.Distance(PlayerPos, ShadePos)));
        }

        /// <summary>What is left of a blow after the qi round the body has had its share.</summary>
        int PastShield(int amount)
        {
            if (FoeShield <= 0) return amount;
            int taken = Math.Min(FoeShield, amount);
            FoeShield -= taken;
            Emit(FoeShield > 0 ? EventKind.FoeShieldHit : EventKind.FoeShieldBroke, ShadePos, taken);
            if (FoeShield == 0)
            {
                SetShade(ShadePhase.Recover);
                foeHeldUntilMs = Math.Max(foeHeldUntilMs, TimeMs + Adepts.BreakMs);
            }
            return amount - taken;
        }

        void AdeptHurt()
        {
            if (adept == null) return;
            // From the core on nobody stands still to be cut to pieces.
            if (adeptRealm >= Realm.Core && ++adeptHits % Adepts.SlipEvery == 0 && Shade != ShadePhase.Telegraph) Blink();
            if (FoeDoubled || adeptRealm < Realm.Soul || ShadeHp * 2 > adeptOwn.Hp) return;
            FoeDoubled = true;
            FoeDouble = ShadePos;
            Emit(EventKind.FoeDoubled, ShadePos);
        }
    }

    public sealed partial class GameFlow
    {
        /// <summary>What thần thức makes of somebody, or null.</summary>
        public string SenseLine(string id)
        {
            switch (World.SenseOf(id))
            {
                case "veiled": return T("ui.sense.veiled");
                case "deep": return T("ui.sense.deep");
                case "read": int stage = World.StageOfPerson(id); return RealmName((Realm)(stage / 100)) + " " + StageName(stage % 100 * 1000);
                default: return null;
            }
        }

        /// <summary>The realm and what is being done, to stand behind a fighter's name.</summary>
        public string FoeArtLine => World.FoeRealm is Realm r ? " · " + RealmName(r) + (World.FoeArt is AdeptMove m && (World.Shade == ShadePhase.Telegraph || World.Shade == ShadePhase.Recover || World.Shade == ShadePhase.Rush) ? " · " + T("ui.adept." + m.Id) : "") : "";
    }
}
