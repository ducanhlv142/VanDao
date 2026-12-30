using System;
using System.Collections.Generic;
using System.Globalization;

namespace VanDao.Core
{
    /// <summary>What an eye of the vein is doing. Only an open one gives anything to somebody who sits there.</summary>
    public enum EyeState { Open, Resting, Nailed, Drunk, Sunk, Asleep, Held }

    /// <summary>Somebody who cultivates out here, and how they fight when asked politely.</summary>
    public sealed class RivalDef
    {
        public VillagerDef Person;
        public Place Land;
        public FoeDef Foe;
        public string PrizeId;
    }

    /// <summary>The qi that runs under the three wide lands.</summary>
    public sealed class VeinsDef
    {
        public int Eyes, GazeQi, RideQi, RideLeast, TravelQi, Density, SitDays, RestDays, MoveDays, SharePercent, FreePercent, KeptPercent, SeatPercent, RealmHpPercent;
        public float Clear, Apart, FindAt, Glow, RideSpeed, WetFrom, WetTo;
        public readonly List<RivalDef> Rivals = new List<RivalDef>();
        public RivalDef Rival(string id) => Rivals.Find(r => r.Person.Id == id);
        public string Who(string trade) => Rivals.Find(r => r.Person.Trade == trade).Person.Id;

        public static VeinsDef Parse(JsonObject o, Func<JsonObject, VillagerDef> person, Func<JsonObject, FoeDef> foe)
        {
            var d = new VeinsDef();
            JsonObject n = o.Object("eyes");
            d.Eyes = n.Int("count", 2, 6); d.Clear = n.Float("clear", 1.5f, 5); d.Apart = n.Float("apart", 4, 60); d.FindAt = n.Float("findAt", 1, 20); d.WetFrom = n.Float("wetFrom", 0, 1); d.WetTo = n.Float("wetTo", 0, 1);
            if (d.WetTo <= d.WetFrom) throw new DataException(n.Where + ".wetTo: leaves no room");
            n.Done();
            n = o.Object("numbers");
            int N(string key, int min = 0) => n.Int(key, min, 100000);
            d.GazeQi = N("gazeQi"); d.Glow = n.Float("glow", 1, 30); d.RideQi = N("rideQi", 1); d.RideLeast = N("rideLeast", 1); d.RideSpeed = n.Float("rideSpeed", 1, 4); d.TravelQi = N("travelQi");
            d.Density = N("density", 1); d.SitDays = N("sitDays", 1); d.RestDays = N("restDays", 1); d.MoveDays = N("moveDays", 1); d.SharePercent = N("sharePercent", 1); d.FreePercent = N("freePercent", 1); d.KeptPercent = N("keptPercent", 1); d.SeatPercent = N("seatPercent", 1); d.RealmHpPercent = N("realmHpPercent");
            n.Done();
            foreach (object raw in o.List("people"))
            {
                var p = new JsonObject(raw, o.Where + ".people[" + d.Rivals.Count + "]");
                string land = p.String("land");
                var r = new RivalDef { Land = Enum.TryParse(land, out Place at) && at >= Place.Plain && at < Place.Sky && at.ToString() == land ? at : throw new DataException(p.Where + ".land: not a wide land: " + land), Person = person(p.Object("person")), Foe = foe(p.Object("foe")), PrizeId = p.String("prizeId") };
                if (r.Foe.Id != "rival." + r.Person.Trade) throw new DataException(p.Where + ".foe.id: must be rival." + r.Person.Trade);
                if (d.Rivals.Exists(x => x.Land == r.Land)) throw new DataException(p.Where + ".land: somebody is there already");
                p.Done();
                d.Rivals.Add(r);
            }
            foreach (string trade in new[] { "swordsman", "talismanist", "tinker" }) if (!d.Rivals.Exists(r => r.Person.Trade == trade)) throw new DataException(o.Where + ".people: nobody is the " + trade);
            o.Done();
            return d;
        }
    }

    /// <summary>Where the vein runs under one land of one world. Drawn after everything else, so that nothing in an older world moves.</summary>
    public sealed class VeinMap
    {
        /// <summary>The first one is where all the threads meet, and it is the one with the nail in it.</summary>
        public readonly List<Vec2> Eyes = new List<Vec2>();
        /// <summary>From the first eye to every other, and from every gate to the eye next to it.</summary>
        public readonly List<(Vec2[] way, bool past)> Threads = new List<(Vec2[], bool)>();

        public static VeinMap Draw(string seed, PlainMap land, LandDef def, VeinsDef v, CombatTuning tuning)
        {
            var m = new VeinMap();
            var floor = new Vec2(def.Width, def.Height);
            WildMap g = land.Ground;
            var r = new StableRandom(seed, def.Key, "veins");
            for (int i = 0; m.Eyes.Count < v.Eyes; i++)
            {
                float slack = (float)Math.Pow(0.995, Math.Max(0, i - 200)); // whatever is asked for, it ends
                // The first lies towards the middle, for everything runs through it.
                float edge = m.Eyes.Count == 0 ? (float)(0.28f * slack) : 0.08f, inside = (float)(1 - (float)(2 * edge)); // the casts keep the draw the same on every runtime, as in Cm
                var at = new Vec2((float)(floor.X * edge) + r.Cm((float)(floor.X * inside)), (float)(floor.Y * edge) + r.Cm((float)(floor.Y * inside)));
                if (land.Tide != null) { float h = land.Tide.HeightAt(at), room = (1 - slack) * 0.1f; if (h < v.WetFrom - room * 0.3f || h > v.WetTo + room) continue; }
                if (m.Eyes.Exists(e => Vec2.Distance(e, at) < v.Apart * slack)) continue;
                bool free = true;
                foreach (LandmarkDef l in def.Landmarks) free &= Vec2.Distance(g.Points[l.Id], at) >= l.Clear * slack + 1.2f;
                foreach (Vec2 p in g.Gates.Values) free &= Vec2.Distance(p, at) >= 3.5f;
                if (!free || g.Nooks.Exists(p => Vec2.Distance(p, at) < 2.4f) || land.Lairs.Exists(l => Vec2.Distance(l.at, at) < 4 * slack) || g.Solid.Exists(c => Vec2.Distance(c.Position, at) < c.Radius + Math.Max(1.35f, v.Clear * slack))) continue;
                if (!g.AllReached(new List<Vec2> { at }, floor, tuning.PlayerRadius)) continue;
                m.Eyes.Add(at);
            }
            for (int i = 1; i < m.Eyes.Count; i++) m.Thread(r, m.Eyes[0], m.Eyes[i], true);
            foreach (Vec2 gate in g.Gates.Values)
            {
                int near = 0;
                for (int i = 1; i < m.Eyes.Count; i++) if (Vec2.Distance(m.Eyes[i], gate) < Vec2.Distance(m.Eyes[near], gate)) near = i;
                m.Thread(r, m.Eyes[near], gate, near == 0);
            }
            return m;
        }

        /// <summary>Water finds its way round things. So does this.</summary>
        void Thread(StableRandom r, Vec2 from, Vec2 to, bool past)
        {
            Vec2 along = to - from, side = along.NormalizedOr(new Vec2(1, 0));
            side = new Vec2(-side.Y, side.X);
            float wide = Math.Min(3.4f, along.Length * 0.12f), turn = r.Next(628) / 100f, bends = 1 + r.Next(3);
            var way = new Vec2[Math.Max(12, (int)(along.Length / 0.45f))];
            for (int i = 0; i < way.Length; i++)
            {
                float k = i / (way.Length - 1f), off = (float)(Math.Sin(k * Math.PI) * Math.Sin(turn + k * bends * Math.PI * 2)) * wide;
                way[i] = from + along * k + side * off;
            }
            Threads.Add((way, past));
        }
    }

    /// <summary>Seeing qi, sitting where it comes up, going along it, riding above it, and three nails somebody drove into it.</summary>
    public sealed partial class World
    {
        public const string NailRing = "ring.nail", HammerBelt = "belt.hammer", VeinSeed = "charm.vein";
        public VeinsDef Veins => Wilds?.Veins;

        readonly Dictionary<Place, (PlainMap land, VeinMap map)> veinMaps = new Dictionary<Place, (PlainMap, VeinMap)>();
        public VeinMap VeinOf(Place land)
        {
            PlainMap ground = MapOf(StateOf(land));
            if (veinMaps.TryGetValue(land, out var known) && ReferenceEquals(known.land, ground)) return known.map;
            VeinMap m = VeinMap.Draw(Seed, ground, StateOf(land).Def, Veins, Tuning);
            veinMaps[land] = (ground, m);
            return m;
        }

        /// <summary>The day each eye was last emptied, by EyeId.</summary>
        internal readonly SortedDictionary<string, int> EyeDays = new SortedDictionary<string, int>(StringComparer.Ordinal);
        public static string EyeId(Place land, int i) => land.ToString().ToLowerInvariant() + "." + i.ToString(CultureInfo.InvariantCulture);
        public bool HasFound(Place land, int i) => Heard.Contains("eye." + EyeId(land, i));
        /// <summary>Somebody who has once sat at an eye can come up there again.</summary>
        public bool HasOpened(Place land, int i) => Heard.Contains("open." + EyeId(land, i));

        // ---- how the vein is ----

        public bool VeinPulled => Heard.Contains("vein_end.pulled");
        public bool VeinKept => Heard.Contains("vein_end.kept");
        public bool VeinSeated => Heard.Contains("vein_end.seated");
        public bool VeinSettled => VeinPulled || VeinKept || VeinSeated;
        public int NailsSeen { get { int n = 0; foreach (RivalDef r in Veins.Rivals) if (Heard.Contains("nail." + r.Land.ToString().ToLowerInvariant())) n++; return n; } }
        public bool AllNailsSeen => NailsSeen == Veins.Rivals.Count;
        int VeinPercent => VeinPulled ? Veins.FreePercent : VeinKept ? Veins.KeptPercent : VeinSeated ? Veins.SeatPercent : 100;
        /// <summary>A full vein feeds whatever drinks from it.</summary>
        int LairRest => (FeudEnd == "blade" && AtPlain ? 2 : 1) * Math.Max(1, (VeinPulled ? Land.Def.LairDays / 2 : VeinKept ? Land.Def.LairDays * 2 : Land.Def.LairDays) / (IsSlainIn(Land.Def.Place) ? 2 : 1)); // where the big one is gone, the small ones come back sooner
        int EyeRest => VeinPulled ? Math.Max(1, Veins.RestDays / 2) : Veins.RestDays;

        /// <summary>In the fields the beast next to it drinks it, on the flats the sea lies on it, in the town so many feet by day keep it down.</summary>
        public EyeState StateOfEye(Place land, int i)
        {
            if (i == 0 && !VeinPulled && !VeinSeated) return EyeState.Nailed;
            if (EyeDays.TryGetValue(EyeId(land, i), out int day) && Day - day < EyeRestAt(land, i)) return EyeState.Resting;
            if (i > 0 && Feud != null && !IsEyeSunk(land, i) && ShutAt(land, i)) return EyeState.Held;
            if (land == Place.Plain) return Place == Place.Plain && !IsLairEmpty(DrinkerOf(i)) ? EyeState.Drunk : EyeState.Open;
            if (land == Place.Coast) return IsEyeSunk(land, i) ? EyeState.Sunk : EyeState.Open;
            return Hour == TownHour.Day ? EyeState.Asleep : EyeState.Open;
        }
        /// <summary>Which lair of the fields lies next to the eye.</summary>
        public int DrinkerOf(int i)
        {
            Vec2 eye = VeinOf(Place.Plain).Eyes[i];
            List<(Vec2 at, string foe)> lairs = PlainLand.Lairs;
            int near = 0;
            for (int k = 1; k < lairs.Count; k++) if (Vec2.Distance(lairs[k].at, eye) < Vec2.Distance(lairs[near].at, eye)) near = k;
            return near;
        }
        public bool IsEyeSunk(Place land, int i) => land == Place.Coast && WaterLevel - MapOf(StateOf(land)).Tide.HeightAt(VeinOf(land).Eyes[i]) > Coast.Deep;

        /// <summary>The eye in reach that the player has seen, or -1.</summary>
        public int EyeHere => WildThing is string t && t.StartsWith("eye.", StringComparison.Ordinal) ? t[4] - '0' : -1;
        /// <summary>The same one, whoever sits at it.</summary>
        int EyeBeside
        {
            get
            {
                if (!OverVein || Veins == null || !Free) return -1;
                List<Vec2> eyes = VeinOf(Place).Eyes;
                for (int i = 0; i < eyes.Count; i++) if (Vec2.Distance(eyes[i], PlayerPos) <= Tuning.TalkRange + 1.3f && !IsEyeSunk(Place, i)) return i;
                return -1;
            }
        }

        // ---- looking at qi ----

        public bool Gazing { get; private set; }
        /// <summary>Returns why not, or null.</summary>
        public string ToggleGaze()
        {
            if (Gazing) { Gazing = false; return null; }
            if (AtSky) return "gaze_sky";
            if (AtMount) return "gaze_mount";
            if (AtNether) return "gaze_nether";
            if (!InLand || !PlayerAlive) return "gaze_here";
            if (QiMilli < Veins.GazeQi * 1000 && !GazesFreely) return "no_qi";
            Gazing = true;
            return null;
        }

        void TickVeins()
        {
            if (Veins == null) return;
            if (Gazing && (!InLand || !PlayerAlive)) Gazing = false;
            if (Riding && (!InLand || !PlayerAlive)) Riding = false;
            if (!InLand) return;
            if (OverVein && Heard.Add("vein_felt")) Emit(EventKind.VeinFelt, PlayerPos);
            if (Gazing)
            {
                if (!GazesFreely) { QiMilli -= Veins.GazeQi * TickMs; QiRegenFromMs = Math.Max(QiRegenFromMs, TimeMs + 500); }
                if (QiMilli <= 0 && !GazesFreely) { QiMilli = 0; Gazing = false; Emit(EventKind.GazeEnded, PlayerPos); }
                List<Vec2> eyes = VeinOf(Place).Eyes;
                for (int i = 0; i < eyes.Count; i++)
                    if (Vec2.Distance(eyes[i], PlayerPos) <= Veins.FindAt && Heard.Add("eye." + EyeId(Place, i))) Emit(EventKind.EyeFound, eyes[i], i, i == 0 && !VeinSettled ? "nailed" : Place.ToString().ToLowerInvariant());
            }
            if (!Riding) return;
            QiMilli -= RideCost * TickMs;
            QiRegenFromMs = Math.Max(QiRegenFromMs, TimeMs + 500);
            if (QiMilli > 0) return;
            QiMilli = 0;
            if (OverVoid) { FallFromSky("empty"); return; }
            Alight();
            Emit(EventKind.RideEnded, PlayerPos, 0, "empty");
        }

        // ---- on the sword, over open land ----

        bool riding;
        public bool Riding
        {
            get => riding;
            private set
            {
                riding = value;
                if (value || Astride == null || !Astride.Def.Steed.Flies) return;
                // Whatever takes the sky away takes the fish away from under them as well.
                Astride = null;
                burstUntilMs = 0;
                Emit(EventKind.SteedLeft, PlayerPos, 0, "landed");
            }
        }
        /// <summary>Returns why not, or null. The town has a law about it.</summary>
        public string ToggleRide()
        {
            if (Astride != null) return ToggleSteed();
            if (Riding) { if (OverVoid) return "ride_void"; Alight(); return null; }
            if (!HasCircuit) return "ride_realm";
            if (InTown) return "ride_town";
            if (AtMount && !GateRaised) return "ride_mount";
            if (AtNether) return "ride_nether";
            if (CratesHeld > 0) return "ride_laden";
            if (!InLand) return "ride_here";
            // On an island there is no other way to run.
            bool flees = AtSky && Hunted && RivalId == null && PlayerAlive && Action == PlayerAction.None && Sword == SwordLeg.None;
            if ((InTrial || !IsSafePoint) && !flees) return "ride_fight";
            if (QiMilli < Veins.RideLeast * 1000) return "no_qi";
            Riding = true;
            Emit(EventKind.RideBegan, PlayerPos);
            return null;
        }

        /// <summary>Down to the nearest ground where a person fits.</summary>
        void Alight()
        {
            if (!Riding) return;
            Riding = false;
            PlayerPos = NearestFit(PlayerPos);
        }
        Vec2 NearestFit(Vec2 at)
        {
            bool Fits(Vec2 p) => (!AtSky || LandMap.Sky.Edge(p) <= -Tuning.PlayerRadius) && p.X >= Tuning.PlayerRadius && p.Y >= Tuning.PlayerRadius && p.X <= Floor.X - Tuning.PlayerRadius && p.Y <= Floor.Y - Tuning.PlayerRadius && !Columns.Exists(c => Vec2.Distance(c.Position, p) < c.Radius + Tuning.PlayerRadius);
            for (int ring = 0; ring < 60; ring++)
                for (int k = 0; k < (ring == 0 ? 1 : 16); k++)
                {
                    var p = at + new Vec2((float)Math.Cos(k * Math.PI / 8), (float)Math.Sin(k * Math.PI / 8)) * (ring * 0.15f);
                    if (Fits(p)) return p;
                }
            return at;
        }

        Vec2 Above(Vec2 p) => new Vec2(Math.Max(Tuning.PlayerRadius, Math.Min(Floor.X - Tuning.PlayerRadius, p.X)), Math.Max(Tuning.PlayerRadius, Math.Min(Floor.Y - Tuning.PlayerRadius, p.Y)));

        // ---- sitting, and going along it ----

        /// <summary>Whoever cultivates here and sits at this eye today, or null.</summary>
        public string SitterAt(Place land, int i)
        {
            RivalDef r = Veins.Rivals.Find(x => x.Land == land);
            return !HasGone(r.Person.Id) && SeatOf(r) == i && !IsEyeSunk(land, i) ? r.Person.Id : null;
        }
        /// <summary>They move from eye to eye. Whoever has taken the place of a nail stays there.</summary>
        int SeatOf(RivalDef r) => VeinSeated ? 0 : 1 + Fate("vein." + r.Person.Trade + "." + Day / Veins.MoveDays, Veins.Eyes - 1);
        static readonly Vec2 BesideEye = new Vec2(1.0f, 0.45f);

        public int EyeSitDays => Veins.SitDays;
        public bool CanSitAtEye(int i, bool shared) => Free && i >= 0 && i < Veins.Eyes && EyeBeside == i && HasFound(Place, i) && StateOfEye(Place, i) == EyeState.Open && (SitterAt(Place, i) != null) == shared;
        /// <summary>Returns how much closer it brought the next realm, in thousandths. The body heals either way.</summary>
        public int SitAtEye(int i, bool shared)
        {
            if (!CanSitAtEye(i, shared)) return 0;
            // Whoever has been beaten fairly moves over.
            bool half = shared && !HasWon(SitterAt(Place, i));
            int more = CanPractise ? Practise(Veins.Density, Veins.SitDays, (VeinPercent + FeudPercent(Place, i)) * (half ? Veins.SharePercent : 100) / 100) : 0;
            EyeDays[EyeId(Place, i)] = Day;
            Heard.Add("open." + EyeId(Place, i));
            PassDays(Veins.SitDays);
            EyeDays[EyeId(Place, i)] = Day;
            PlayerHp = MaxHp;
            return more;
        }

        /// <summary>Whoever sits at an eye and talks about it has as good as pointed at it.</summary>
        public void SeeSeat(string id) { RivalDef r = Veins.Rival(id); if (r != null && r.Land == Place) Heard.Add("eye." + EyeId(Place, SeatOf(r))); }

        /// <summary>Where one can come up from here.</summary>
        public List<(Place land, int eye)> WaysAlong()
        {
            var all = new List<(Place, int)>();
            if (Veins == null || !Free || EyeBeside < 0 || !HasOpened(Place, EyeBeside)) return all;
            foreach (RivalDef r in Veins.Rivals)
                for (int i = 0; i < Veins.Eyes; i++)
                    if ((r.Land != Place || i != EyeBeside) && HasOpened(r.Land, i) && StateOfEye(r.Land, i) != EyeState.Nailed && !IsEyeSunk(r.Land, i)) all.Add((r.Land, i));
            return all;
        }
        public bool CanGoAlong => CratesHeld == 0 && QiMilli >= Veins.TravelQi * 1000 && WaysAlong().Count > 0;
        public void GoAlong(Place land, int eye)
        {
            if (!CanGoAlong || !WaysAlong().Contains((land, eye))) return;
            if (land != Place) ComeTo(land); else LeaveLair();
            Gazing = false;
            QiMilli -= Veins.TravelQi * 1000;
            QiRegenFromMs = TimeMs + Tuning.QiRegenDelayMs;
            PlayerPos = Resolve(VeinOf(land).Eyes[eye], Tuning.PlayerRadius);
            TickWildFolk();
            VeinArrivals++;
        }
        /// <summary>Goes up by one each time, so that whoever draws the picture knows nobody walked that way.</summary>
        public int VeinArrivals { get; private set; }

        // ---- asking somebody for a bout ----

        FoeDef rivalFoe;
        /// <summary>Who the player is trying their hand against, or null.</summary>
        public string RivalId { get; private set; }
        public bool HasWon(string id) => id != null && Heard.Contains("bout." + PersonOf(id).Def.Trade);
        public bool CanChallenge(string id) => Free && InLand && !CurfewOn && Veins.Rival(id) != null && IsHere(PersonOf(id)) && !IsHeir(id);
        /// <summary>To the first knockdown. Nobody is hurt afterwards and nothing is lost.</summary>
        public void Challenge(string id)
        {
            if (!CanChallenge(id)) return;
            FoeDef f = Veins.Rival(id).Foe;
            BeginBout(id, f);
            FightAs(PersonOf(id).Def.Trade, 0); // they hold back for whoever has just begun
            CallBout(id);
        }
        void BeginBout(string id, FoeDef f)
        {
            LeaveLair();
            StartTrial();
            hpBefore = PlayerHp;
            qiBefore = QiMilli;
            PlayerHp = MaxHp;
            rivalFoe = GrownFoe(f);
            boutFrom = PersonOf(id).Position;
            RivalId = id;
            Sparring = true;
        }
        Vec2 boutFrom;
        void CallBout(string id)
        {
            CallShade();
            ShadePos = Resolve(boutFrom, Tuning.DuelistRadius);
        }

        FoeDef GrownFoe(FoeDef f) => new FoeDef { Id = f.Id, Move = f.Move, Hp = f.Hp * (100 + Veins.RealmHpPercent * (int)Realm) / 100, Damage = f.Damage, TelegraphMs = f.TelegraphMs, RecoverMs = f.RecoverMs, Speed = f.Speed, Range = f.Range, Arc = f.Arc, Sight = f.Sight, Rush = f.Rush };

        /// <summary>The first time, whoever lost gives something away, because that is how it is done.</summary>
        void BoutWon(string id)
        {
            RivalDef r = Veins.Rival(id);
            if (!Heard.Add("bout." + PersonOf(id).Def.Trade) || Goods == null) return;
            if (r == null) { FellowOf(id).Trust++; return; }
            Gain(r.PrizeId, "given", id);
        }

        // ---- the nails ----

        public bool AtNail => EyeHere == 0 && !VeinSettled;
        public void LookAtNail() { if (AtNail) Heard.Add("nail." + Place.ToString().ToLowerInvariant()); }
        public bool NailerOwned => Heard.Contains("nailer_owned");
        /// <summary>All three have said they would sit where the iron is.</summary>
        public bool CanSeat => NailerOwned && Veins.Rivals.TrueForAll(r => Heard.Contains("seat." + r.Person.Trade) && !IsHeir(r.Person.Id));
        public bool CanSettleVein(string how) => Free && AtNail && AllNailsSeen && (how != "seated" || CanSeat);
        /// <summary>pulled: all three come out. kept: all three go in to the head. seated: three people take turns where the iron was.</summary>
        public void SettleVein(string how)
        {
            if (!CanSettleVein(how)) return;
            Heard.Add("vein_end." + how);
            foreach (RivalDef r in Veins.Rivals) EyeDays.Remove(EyeId(r.Land, 0));
            if (Goods != null) Gain(how == "pulled" ? NailRing : how == "kept" ? HammerBelt : VeinSeed, "found", null);
            TickWildFolk();
        }
    }

    /// <summary>The vein in words.</summary>
    public sealed partial class GameFlow
    {
        void PressGaze() { if (World.AtNether) World.CoverLamp(); else if (World.ToggleGaze() is string why) Say("ui.refused." + why, 2.5f); }
        void PressRide() { if (World.ToggleRide() is string why) Say("ui.refused." + why, 3); }

        void SayFromVeins(GameEvent e)
        {
            if (e.Kind == EventKind.VeinFelt) Say("ui.eye.felt", 9);
            else if (e.Kind == EventKind.GazeEnded) Say("ui.eye.dim", 3);
            else if (e.Kind == EventKind.RideEnded) Say("ui.ride." + e.Tag, 3);
            else if (e.Kind == EventKind.EyeFound) Say(e.Tag == "nailed" ? "ui.eye.found_nailed" : "ui.eye.found", 7);
        }

        static string EyeKey(Place land, int i) => "ui.eye." + VanDao.Core.World.EyeId(land, i);

        void TouchEye(int i)
        {
            World w = World;
            VeinsDef d = w.Veins;
            string title = EyeKey(w.Place, i);
            var list = new List<TalkOption>();
            void Do(string text, Action act) => list.Add(new TalkOption { Text = text, Pick = () => { Open(GameScreen.Play); act(); } });
            void Leave() => Do(T("ui.wild.leave"), () => { });
            if (w.AtNail)
            {
                w.LookAtNail();
                string text = T("ui.nail." + w.Place.ToString().ToLowerInvariant()) + "\n\n" + (w.AllNailsSeen ? T("ui.nail.all") : Fill(T("ui.nail.some"), w.NailsSeen, d.Rivals.Count));
                foreach (string how in new[] { "pulled", "kept", "seated" })
                    if (w.CanSettleVein(how)) Do(T("ui.nail.do_" + how), () => { w.SettleVein(how); Narrate(title, "ui.nail.end_" + how); });
                if (w.CanKnock) Do(T("ui.past.do_knock"), KnockAtNail);
                Leave();
                Board(title, text, list);
                return;
            }
            EyeState state = w.StateOfEye(w.Place, i);
            string body = T(title + ".text") + "\n\n" + T("ui.eye.state." + state.ToString().ToLowerInvariant()) + EyeFlagsText(i);
            if (w.CanSitAtEye(i, false)) Do(Fill(T("ui.eye.sit"), d.SitDays), () => SatAtEye(i, false));
            if (w.CanKnock) Do(T("ui.past.do_knock"), KnockAtNail);
            EyeFlagOptions(i, title, list);
            if (list.Count < MaxOptions - 1) GoAlongOption(list);
            Leave();
            Board(title, body, list);
        }

        void SatAtEye(int i, bool shared)
        {
            bool first = !World.HasOpened(World.Place, i);
            int more = World.SitAtEye(i, shared);
            Say(more > 0 ? "ui.eye.sat" : "ui.eye.sat_full", 8, (more > 0 ? " " + Fill(T("ui.path.progress"), World.Progress / 1000) : "") + (first ? " " + T("ui.eye.opened") : ""));
        }

        void GoAlongOption(List<TalkOption> list)
        {
            if (list.Count >= MaxOptions || World.WaysAlong().Count == 0) return;
            list.Add(new TalkOption { Text = Fill(T("ui.eye.go"), World.Veins.TravelQi), Pick = OpenWays });
        }

        /// <summary>First which land, then which eye: there are more eyes than answers.</summary>
        void OpenWays()
        {
            var list = new List<TalkOption>();
            if (!World.CanGoAlong) { list.Add(new TalkOption { Text = T("ui.wild.leave"), Pick = () => Open(GameScreen.Play) }); Board("ui.eye.ways", T("ui.eye.ways.weak"), list); return; }
            List<(Place land, int eye)> all = World.WaysAlong();
            foreach (RivalDef r in World.Veins.Rivals)
            {
                Place land = r.Land;
                int n = all.FindAll(x => x.land == land).Count;
                if (n > 0) list.Add(new TalkOption { Text = Fill(T("ui.eye.ways." + land.ToString().ToLowerInvariant()), n), Pick = () => OpenWaysIn(land) });
            }
            list.Add(new TalkOption { Text = T("ui.wild.leave"), Pick = () => Open(GameScreen.Play) });
            Board("ui.eye.ways", T("ui.eye.ways.text"), list);
        }

        void OpenWaysIn(Place land)
        {
            var list = new List<TalkOption>();
            foreach (var way in World.WaysAlong())
            {
                if (way.land != land) continue;
                int eye = way.eye;
                list.Add(new TalkOption { Text = T(EyeKey(land, eye)), Pick = () => { Open(GameScreen.Play); World.GoAlong(land, eye); Say("ui.eye.came_up", 4); } });
            }
            list.Add(new TalkOption { Text = T("ui.wild.leave"), Pick = () => Open(GameScreen.Play) });
            Board("ui.eye.ways", T("ui.eye.ways.text"), list);
        }

        string VeinTodo
        {
            get
            {
                World w = World;
                if (w.Veins == null || w.VeinSettled || w.NailsSeen == 0) return null;
                if (!w.AllNailsSeen) return Fill(T("ui.nail.todo_find"), w.NailsSeen, w.Veins.Rivals.Count);
                return T(w.CanSeat ? "ui.nail.todo_seat" : w.NailerOwned ? "ui.nail.todo_ask" : "ui.nail.todo_choose");
            }
        }

        string RivalLine(string id)
        {
            World w = World;
            if (w.Veins?.Rival(id) == null) return null;
            w.SeeSeat(id);
            string key = "talk." + w.PersonOf(id).Def.Trade + ".";
            return T(key + (w.VeinPulled ? "pulled" : w.VeinKept ? "kept" : w.VeinSeated ? "seated" : w.HasWon(id) ? "beaten" : "waiting"));
        }

        void VeinOptions(string id, List<TalkOption> list)
        {
            World w = World;
            if (w.Veins == null || w.OnRiver || topic != null) return;
            void Do(string text, Func<string> act) { if (list.Count < MaxOptions) list.Add(new TalkOption { Text = text, Pick = () => SetLine(act()) }); }
            void Once(bool when, string flag, string key, string reply) { if (when && !w.Heard.Contains(flag)) Do(T(key), () => { w.Hear(flag); return T(reply); }); }
            string end = w.VeinPulled ? "pulled" : w.VeinKept ? "kept" : w.VeinSeated ? "seated" : null;
            if (id == w.Paths?.AbbotId) { if (!w.IsHeir(id)) Once(end != null, "vein_told_abbot", "talk.ask.vein_end", "talk.abbot.vein_" + end); return; }
            if (id == w.Coast.Who("diver")) { if (!w.IsHeir(id)) Once(end != null, "vein_told_diver", "talk.ask.vein_end", "talk.diver.vein_" + end); return; }
            if (w.Veins.Rival(id) == null) return;
            string trade = w.PersonOf(id).Def.Trade;
            for (int i = 0; i < w.Veins.Eyes; i++)
                if (w.CanSitAtEye(i, true)) { int eye = i; if (list.Count < MaxOptions) list.Add(new TalkOption { Text = Fill(T(w.HasWon(id) ? "talk.ask.sit_full" : "talk.ask.sit_share"), w.Veins.SitDays), Pick = () => { Open(GameScreen.Play); SatAtEye(eye, true); } }); }
            if (w.CanChallenge(id)) list.Add(new TalkOption { Text = T("talk.ask.bout"), Pick = () => { Open(GameScreen.Play); w.Challenge(id); } });
            if (!w.IsHeir(id) && !w.VeinSettled)
            {
                if (trade == "tinker") Once(w.AllNailsSeen, "nailer_owned", "talk.ask.left_hand", "talk.tinker.owned");
                if (w.NailerOwned && !w.Heard.Contains("seat." + trade)) Do(T("talk.ask.seat"), () => { if (!w.HasWon(id)) return T("talk." + trade + ".seat_no"); w.Hear("seat." + trade); return T("talk." + trade + ".seat_yes"); });
                Once(w.NailsSeen > 0, "nail_told." + trade, "talk.ask.nail", "talk." + trade + ".nail");
            }
            if (!w.IsHeir(id)) Once(true, "vein_told." + trade, "talk.ask.vein", "talk." + trade + ".vein");
            GoAlongOption(list);
        }

        /// <summary>For the map: every eye the player has seen. Name, place, and whether one can come up there.</summary>
        public IEnumerable<(string name, Vec2 at, bool open, bool nailed)> EyeMarks()
        {
            World w = World;
            if (w.Veins == null || !w.KnowsLand || w.Land.Def.Place >= Place.Sky) yield break;
            Place land = w.Land.Def.Place;
            for (int i = 0; i < w.Veins.Eyes; i++)
                if (w.HasFound(land, i)) yield return (T(EyeKey(land, i)), w.VeinOf(land).Eyes[i], w.HasOpened(land, i), i == 0 && !w.VeinPulled && !w.VeinSeated);
        }
    }
}
