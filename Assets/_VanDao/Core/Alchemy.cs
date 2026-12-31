using System;
using System.Collections.Generic;
using System.Globalization;

namespace VanDao.Core
{
    /// <summary>What a herb waits for before it can be picked.</summary>
    public enum HerbNeed { Nothing, Lair, Tide, Night, Gaze }

    /// <summary>Why a bed gives nothing just now.</summary>
    public enum BedState { Open, Picked, Guarded, Dry, Closed, Unseen }

    public sealed class HerbDef
    {
        public string Id;
        public HerbNeed Need;
        public int Days;
        /// <summary>How many beds of it each land has.</summary>
        public readonly Dictionary<Place, int> Grows = new Dictionary<Place, int>();
    }

    /// <summary>The temper of one old furnace. Percent of what is usual.</summary>
    public sealed class FireDef { public int RisePercent, FallPercent, Gust, GustEveryMs; }

    public sealed class PillDef
    {
        public string Id, First, Second;
        /// <summary>0: it does its work at once.</summary>
        public int LastMs;
        /// <summary>How far the wanted heat wanders to either side, and how long it takes to come back.</summary>
        public int Swing, PeriodMs;
        /// <summary>Hundredths of the way to the next realm, for a pill of one turn.</summary>
        public int Practice;
        /// <summary>It stands between the body and one storm.</summary>
        public bool Ward;
        public bool Of(string a, string b) => First == a && Second == b || First == b && Second == a;
    }

    /// <summary>Somebody who pays for one kind of pill.</summary>
    public sealed class BuyerDef { public string Trade, PillId; public int Coins; }

    /// <summary>Herbs, three furnaces, and what comes out of them.</summary>
    public sealed class AlchemyDef
    {
        public const string FormPill = "pill.form";
        public float Apart, Clear, FindAt;
        public int Middle, RisePerSecond, FallPerSecond, Pull, QiPerSecond, TurnMs, GraceMs, FoulMs, WarnMs, BurstHp, Days, ToxinLimit, ToxinDays, OrderDays, TastedPercent;
        public readonly int[] Half = new int[3], Quicken = new int[3], Potency = new int[3], Toxin = new int[3];
        public readonly List<HerbDef> Herbs = new List<HerbDef>();
        public readonly List<PillDef> Pills = new List<PillDef>();
        public readonly List<BuyerDef> Buyers = new List<BuyerDef>();
        public readonly Dictionary<Place, FireDef> Fires = new Dictionary<Place, FireDef>();
        public HerbDef Herb(string id) => Herbs.Find(h => h.Id == id);
        public PillDef Pill(string id) => Pills.Find(p => p.Id == id);

        public static AlchemyDef Parse(JsonObject o, List<VillagerDef> wild, Func<string, bool> livesElsewhere)
        {
            var d = new AlchemyDef();
            Place Land(string s, string where) => Enum.TryParse(s, out Place p) && p.ToString() == s && p >= Place.Plain ? p : throw new DataException(where + ": not a wide land: " + s);
            int Ticks(JsonObject p, string key, int min) { int ms = p.Int(key, min, 3600000); return ms % World.TickMs == 0 ? ms : throw new DataException(p.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }
            JsonObject n = o.Object("beds");
            d.Apart = n.Float("apart", 1, 20); d.Clear = n.Float("clear", 0.3f, 4); d.FindAt = n.Float("findAt", 1, 20);
            n.Done();
            foreach (object raw in o.List("herbs"))
            {
                var p = new JsonObject(raw, o.Where + ".herbs[" + d.Herbs.Count + "]");
                string need = p.String("need");
                var h = new HerbDef { Id = p.String("id"), Days = p.Int("days", 1, 1000), Need = Enum.TryParse(need, out HerbNeed k) && k.ToString() == need ? k : throw new DataException(p.Where + ".need: no need " + need) };
                if (d.Herb(h.Id) != null) throw new DataException(p.Where + ".id: duplicate " + h.Id);
                JsonObject g = p.Object("grows");
                foreach (string key in g.Keys)
                {
                    Place land = Land(key, g.Where);
                    if (h.Need == HerbNeed.Lair && land != Place.Plain || h.Need == HerbNeed.Tide && land != Place.Coast || h.Need == HerbNeed.Night && land != Place.Town) throw new DataException(g.Where + ": what " + h.Id + " waits for never comes in " + key);
                    h.Grows[land] = g.Int(key, 1, 6);
                }
                if (h.Grows.Count == 0) throw new DataException(g.Where + ": grows nowhere");
                g.Done();
                p.Done();
                d.Herbs.Add(h);
            }
            JsonObject fires = o.Object("fires");
            foreach (string key in fires.Keys)
            {
                JsonObject p = fires.Object(key);
                d.Fires[Land(key, fires.Where)] = new FireDef { RisePercent = p.Int("risePercent", 50, 300), FallPercent = p.Int("fallPercent", 50, 300), Gust = p.Int("gust", 0, 2000), GustEveryMs = Ticks(p, "gustEveryMs", 2000) };
                p.Done();
            }
            fires.Done();
            for (Place p = Place.Plain; p <= Place.Town; p++) if (!d.Fires.ContainsKey(p)) throw new DataException(fires.Where + "." + p + ": missing");
            foreach (object raw in o.List("pills"))
            {
                var p = new JsonObject(raw, o.Where + ".pills[" + d.Pills.Count + "]");
                string Of(string key) { string id = p.String(key); return d.Herb(id) != null ? id : throw new DataException(p.Where + "." + key + ": no such herb " + id); }
                var x = new PillDef { Id = p.String("id"), First = Of("first"), Second = Of("second"), LastMs = Ticks(p, "lastMs", 0), Swing = p.Int("swing", 0, 350), PeriodMs = Ticks(p, "periodMs", 1000), Practice = p.Int("practice", 0, 100), Ward = p.Bool("ward") };
                if (x.First == x.Second) throw new DataException(p.Where + ".second: the same herb twice");
                if (d.Pill(x.Id) != null || d.Pills.Exists(q => q.Of(x.First, x.Second))) throw new DataException(p.Where + ": somebody makes this already");
                p.Done();
                d.Pills.Add(x);
            }
            if (d.Pill(FormPill) == null) throw new DataException(o.Where + ".pills: " + FormPill + " is missing");
            foreach (object raw in o.List("buyers"))
            {
                var p = new JsonObject(raw, o.Where + ".buyers[" + d.Buyers.Count + "]");
                var b = new BuyerDef { Trade = p.String("trade"), PillId = p.String("pillId"), Coins = p.Int("coins", 1, 1000) };
                if (d.Pill(b.PillId) == null) throw new DataException(p.Where + ".pillId: no such pill " + b.PillId);
                if (!wild.Exists(v => v.Trade == b.Trade) && !livesElsewhere(b.Trade)) throw new DataException(p.Where + ".trade: nobody is the " + b.Trade);
                if (d.Buyers.Exists(q => q.Trade == b.Trade)) throw new DataException(p.Where + ".trade: buys something already");
                p.Done();
                d.Buyers.Add(b);
            }
            n = o.Object("numbers");
            int N(string key, int min = 1) => n.Int(key, min, 100000);
            void Three(string key, int[] to)
            {
                List<object> all = n.List(key);
                if (all.Count != 3) throw new DataException(n.Where + "." + key + ": one for each turn");
                for (int i = 0; i < 3; i++) to[i] = all[i] is long v && v > 0 && v <= 1000 ? (int)v : all[i] is double f && f > 0 && f <= 1000 && f == Math.Floor(f) ? (int)f : throw new DataException(n.Where + "." + key + ": must hold whole numbers");
            }
            d.Middle = N("middle"); d.RisePerSecond = N("risePerSecond"); d.FallPerSecond = N("fallPerSecond"); d.Pull = N("pull"); d.QiPerSecond = N("qiPerSecond");
            d.TurnMs = Ticks(n, "turnMs", 100); d.GraceMs = Ticks(n, "graceMs", 0); d.FoulMs = Ticks(n, "foulMs", 100); d.WarnMs = Ticks(n, "warnMs", 100);
            d.BurstHp = N("burstHp", 0); d.Days = N("days"); d.ToxinLimit = N("toxinLimit"); d.ToxinDays = N("toxinDays"); d.OrderDays = N("orderDays"); d.TastedPercent = N("tastedPercent");
            Three("half", d.Half); Three("quicken", d.Quicken); Three("potency", d.Potency); Three("toxin", d.Toxin);
            foreach (PillDef p in d.Pills) if (d.Middle + p.Swing + d.Half[0] >= Brewing.Burst || d.Middle - p.Swing - d.Half[0] <= 0) throw new DataException(o.Where + ".pills: the wanted heat of " + p.Id + " leaves the furnace");
            n.Done();
            o.Done();
            return d;
        }
    }

    /// <summary>Where herbs grow and where the furnace stands in one land of one world. Drawn last, so that nothing in an older world moves.</summary>
    public sealed class HerbMap
    {
        public readonly List<(HerbDef herb, Vec2 at)> Beds = new List<(HerbDef, Vec2)>();
        public Vec2 Furnace;

        public static HerbMap Draw(string seed, PlainMap land, LandDef def, AlchemyDef a, VeinMap veins, CoastDef coast, CombatTuning tuning)
        {
            var m = new HerbMap();
            var floor = new Vec2(def.Width, def.Height);
            WildMap g = land.Ground;
            var r = new StableRandom(seed, def.Key, "herbs");
            Vec2 Put(HerbNeed need, bool furnace)
            {
                for (int i = 0; ; i++)
                {
                    float slack = (float)Math.Pow(0.995, Math.Max(0, i - 300)); // whatever is asked for, it ends
                    Vec2 at;
                    if (need == HerbNeed.Lair)
                    {
                        Vec2 lair = land.Lairs[(m.Beds.Count + i / 40) % land.Lairs.Count].at;
                        at = new Vec2((float)(lair.X - 5) + r.Cm(10), (float)(lair.Y - 5) + r.Cm(10));
                        if (at.X < 1.5f || at.Y < 1.5f || at.X > floor.X - 1.5f || at.Y > floor.Y - 1.5f) continue;
                    }
                    else at = new Vec2(2 + r.Cm(floor.X - 4), 2 + r.Cm(floor.Y - 4));
                    if (land.Tide != null)
                    {
                        float h = land.Tide.HeightAt(at), room = (float)((1 - slack) * 0.15f);
                        if (furnace ? h < 1 : need == HerbNeed.Tide ? h < coast.LowWater + 0.06f - room || h > coast.HighWater - 0.12f + room : h < 0.4f - room) continue;
                    }
                    if (m.Beds.Exists(b => Vec2.Distance(b.at, at) < a.Apart * slack) || !furnace && Vec2.Distance(m.Furnace, at) < a.Apart * slack) continue;
                    bool free = true;
                    foreach (LandmarkDef l in def.Landmarks) free &= Vec2.Distance(g.Points[l.Id], at) >= l.Clear * slack + (furnace ? 2.4f : 1.4f);
                    foreach (Vec2 p in g.Gates.Values) free &= Vec2.Distance(p, at) >= (furnace ? 5 : 3);
                    if (!free || veins.Eyes.Exists(e => Vec2.Distance(e, at) < 3) || g.Nooks.Exists(p => Vec2.Distance(p, at) < 2.4f)) continue;
                    if (land.Lairs.Exists(l => Vec2.Distance(l.at, at) < (furnace ? 8 * slack : 2.2f))) continue;
                    if (g.Solid.Exists(c => Vec2.Distance(c.Position, at) < c.Radius + Math.Max(0.6f, (furnace ? 1.3f : a.Clear) * slack))) continue;
                    if (g.AllReached(new List<Vec2> { at }, floor, tuning.PlayerRadius)) return at;
                }
            }
            m.Furnace = Put(HerbNeed.Nothing, true);
            foreach (HerbDef h in a.Herbs)
                for (int i = 0, n = h.Grows.TryGetValue(def.Place, out int many) ? many : 0; i < n; i++) m.Beds.Add((h, Put(h.Need, false)));
            return m;
        }
    }

    /// <summary>One batch over the fire. Heat goes from 0 to Burst; the pill wants it inside a band that moves.</summary>
    public sealed class Brewing
    {
        public const int Burst = 1000;
        public PillDef Pill;
        public float Heat, Speed, Center, Half;
        /// <summary>Turns that are done, 0 to 3, and how far along the next one is.</summary>
        public int Turns, InBandMs, FoulMs, FoulLimit, AgeMs;
        public bool Feeding, Caught;
        /// <summary>-1 or 1 while the wind is about to push the fire down or up, else 0.</summary>
        public int Gust;
        internal int Phase, GustAtMs, GustNo;
        internal bool LidWanted;
        public bool InBand => Math.Abs(Heat - Center) <= Half;
    }

    /// <summary>Gathering, tending a fire with one's own qi, swallowing the result, and three furnaces that are still warm.</summary>
    public sealed partial class World
    {
        public const string MedicineBelt = "belt.medicine", CauldronCharm = "charm.cauldron", SpoonRing = "ring.spoon";
        public AlchemyDef Alchemy => Goods == null ? null : Wilds?.Alchemy;

        readonly Dictionary<Place, (PlainMap land, HerbMap map)> herbMaps = new Dictionary<Place, (PlainMap, HerbMap)>();
        public HerbMap HerbsOf(Place land)
        {
            PlainMap ground = MapOf(StateOf(land));
            if (herbMaps.TryGetValue(land, out var known) && ReferenceEquals(known.land, ground)) return known.map;
            HerbMap m = HerbMap.Draw(Seed, ground, StateOf(land).Def, Wilds.Alchemy, VeinOf(land), Coast, Tuning);
            herbMaps[land] = (ground, m);
            return m;
        }

        // ---- herbs ----

        /// <summary>The day each bed was last picked, by EyeId.</summary>
        internal readonly SortedDictionary<string, int> BedDays = new SortedDictionary<string, int>(StringComparer.Ordinal);
        public bool KnowsBed(Place land, int i) => BedDays.ContainsKey(EyeId(land, i));

        /// <summary>How a bed of the land the player is in stands right now.</summary>
        public BedState StateOfBed(int i)
        {
            (HerbDef herb, Vec2 at) = HerbsOf(Place).Beds[i];
            if (BedDays.TryGetValue(EyeId(Place, i), out int day) && Day - day < herb.Days) return BedState.Picked;
            switch (herb.Need)
            {
                case HerbNeed.Lair:
                    int near = 0;
                    List<(Vec2 at, string foe)> lairs = LandMap.Lairs;
                    for (int k = 1; k < lairs.Count; k++) if (Vec2.Distance(lairs[k].at, at) < Vec2.Distance(lairs[near].at, at)) near = k;
                    return IsLairEmpty(near) ? BedState.Open : BedState.Guarded;
                case HerbNeed.Tide: return DepthAt(at) > 0 ? BedState.Open : BedState.Dry; // too deep, and no hand reaches it at all
                case HerbNeed.Night: return Hour == TownHour.Night ? BedState.Open : BedState.Closed;
                case HerbNeed.Gaze: return Gazing ? BedState.Open : BedState.Unseen;
                default: return BedState.Open;
            }
        }

        /// <summary>The bed in reach, or -1.</summary>
        public int BedHere => WildThing is string t && t.StartsWith("herb.", StringComparison.Ordinal) ? int.Parse(t.Substring(5), CultureInfo.InvariantCulture) : -1;
        /// <summary>Returns the herb, or null when it could not be picked.</summary>
        public string PickHerb(int i)
        {
            if (i < 0 || BedHere != i || !Free || StateOfBed(i) != BedState.Open) return null;
            string id = HerbsOf(Place).Beds[i].herb.Id;
            BedDays[EyeId(Place, i)] = Day;
            Gain(id, "found", null);
            return id;
        }
        public int CountHerb(string id) => Bag.FindAll(i => i.Def.Id == id).Count;

        void ReachForHerbs(Action<string, Vec2> tryThing)
        {
            HerbMap m = HerbsOf(Place);
            tryThing("furnace", m.Furnace);
            for (int i = 0; i < m.Beds.Count; i++) { BedState s = StateOfBed(i); if (s != BedState.Picked && s != BedState.Unseen) tryThing("herb." + i.ToString(CultureInfo.InvariantCulture), m.Beds[i].at); }
        }

        // ---- the fire ----

        /// <summary>The batch over the fire, or null.</summary>
        public Brewing Batch { get; private set; }
        public bool AtFurnace => WildThing == "furnace";
        public bool KnowsRecipe(string pill) => Heard.Contains("recipe." + pill);
        public static string PairId(string a, string b) => string.CompareOrdinal(a, b) < 0 ? a + "+" + b : b + "+" + a;
        /// <summary>What two herbs would make here. The last one only answers to somebody who has read all three furnaces.</summary>
        public PillDef PillOf(string a, string b) => Alchemy.Pills.Find(p => p.Of(a, b) && (p.Id != AlchemyDef.FormPill || AllMarksRead));
        public bool CanLight(string a, string b) => Free && AtFurnace && a != b && CountHerb(a) > 0 && CountHerb(b) > 0;

        /// <summary>Puts two herbs in. False when they have nothing to say to each other, and then they are lost.</summary>
        public bool BeginBrew(string a, string b)
        {
            if (!CanLight(a, b)) return false;
            Lose(Bag.Find(i => i.Def.Id == a));
            Lose(Bag.Find(i => i.Def.Id == b));
            PillDef pill = PillOf(a, b);
            if (pill == null) { if (!Alchemy.Pills.Exists(p => p.Of(a, b))) Heard.Add("slag." + PairId(a, b)); return false; }
            Gazing = false;
            buffered = Command.None;
            Batch = new Brewing { Pill = pill, FoulLimit = Alchemy.FoulMs * (100 + (KilnAsleep ? 40 : 0) + Fx(Effect.BrewCalm)) / 100 / TickMs * TickMs, GustAtMs = FireHere.GustEveryMs };
            Batch.Phase = Fate("brew." + Place + "." + Day + "." + pill.Id, 1000);
            Shape(Batch);
            return true;
        }
        public void LiftLid() { if (Batch != null && Batch.Turns > 0) Batch.LidWanted = true; }

        /// <summary>A fire with somebody back in it has no temper left.</summary>
        static readonly FireDef EvenFire = new FireDef { RisePercent = 100, FallPercent = 100, Gust = 0, GustEveryMs = 60000 };
        public FireDef FireHere => KilnWoken ? EvenFire : Wilds.Alchemy.Fires[Place];

        void Shape(Brewing b)
        {
            int turn = Math.Min(2, b.Turns), period = b.Pill.PeriodMs * Alchemy.Quicken[turn] / 100;
            // Kept as a running phase, so that a quicker turn does not make the band jump.
            b.Phase = b.AgeMs == 0 ? b.Phase * 1000 : (b.Phase + (int)(1000000L * TickMs / period)) % 1000000;
            b.Center = Alchemy.Middle + b.Pill.Swing * (float)Math.Sin(b.Phase / 1000000.0 * Math.PI * 2);
            b.Half = Alchemy.Half[turn];
        }

        void TickBrew(PlayerInput input)
        {
            Brewing b = Batch;
            AlchemyDef a = Alchemy;
            FireDef fire = FireHere;
            if (!PlayerAlive || !InLand || Hunted || Chased) { EndBrew("chased"); return; }
            if (input.Press == Command.Dash) { EndBrew("left"); return; }
            if (b.LidWanted) { EndBrew("done"); return; }
            if (b.AgeMs == 0) Emit(EventKind.BrewBegan, HerbsOf(Place).Furnace, 0, b.Pill.Id);
            b.AgeMs += TickMs;
            Shape(b);
            b.Feeding = input.Draw && QiMilli >= a.QiPerSecond * TickMs;
            if (b.Feeding) { QiMilli -= a.QiPerSecond * TickMs; QiRegenFromMs = Math.Max(QiRegenFromMs, TimeMs + 200); }
            float wanted = b.Feeding ? a.RisePerSecond * fire.RisePercent / 100f : -a.FallPerSecond * fire.FallPercent / 100f, step = a.Pull * Dt;
            b.Speed += Math.Max(-step, Math.Min(step, wanted - b.Speed));
            if (fire.Gust > 0)
            {
                if (b.Gust == 0 && b.AgeMs >= b.GustAtMs - a.WarnMs) { b.Gust = Fate("gust." + Day + "." + b.Pill.Id + "." + b.GustNo, 2) * 2 - 1; Emit(EventKind.GustRose, HerbsOf(Place).Furnace, b.Gust); }
                if (b.AgeMs >= b.GustAtMs)
                {
                    b.Speed += b.Gust * fire.Gust;
                    b.Gust = 0;
                    b.GustNo++;
                    b.GustAtMs += fire.GustEveryMs + Fate("lull." + Day + "." + b.GustNo, 5) * 200;
                }
            }
            b.Heat = Math.Max(0, b.Heat + b.Speed * Dt);
            if (b.Heat <= 0) b.Speed = Math.Max(0, b.Speed);
            if (b.Heat >= Brewing.Burst) { PlayerHp = Math.Max(1, PlayerHp - a.BurstHp); HurtUntilMs = TimeMs + Tuning.HurtMs; EndBrew("burst"); return; }
            if (b.InBand) { b.Caught = true; b.InBandMs += TickMs; }
            else if (b.Caught || b.AgeMs > a.GraceMs) b.FoulMs += TickMs;
            if (b.FoulMs >= b.FoulLimit) { EndBrew("foul"); return; }
            if (b.InBandMs < a.TurnMs) return;
            b.Turns++;
            b.InBandMs = 0;
            b.FoulMs /= 2;
            if (b.Turns == 3) EndBrew("done"); else Emit(EventKind.PillTurned, HerbsOf(Place).Furnace, b.Turns);
        }

        /// <summary>done: the lid comes off in time. Whoever is driven away or steps back keeps what was finished. The rest is smoke.</summary>
        void EndBrew(string how)
        {
            Brewing b = Batch;
            Batch = null;
            bool kept = b.Turns > 0 && how != "burst" && how != "foul";
            bool first = kept && Heard.Add("recipe." + b.Pill.Id);
            if (kept) { Gain(b.Pill.Id, "brewed", null).Turns = b.Turns; Brewed = Bag[Bag.Count - 1]; }
            if (how != "chased" && Paths != null) PassDays(Alchemy.Days);
            if (kept)
            {
                if (b.Turns == 3) Heard.Add("three_turns");
                if (Gates != null && Heard.Add("craft." + (int)Realm + "." + b.Pill.Id + "." + b.Turns)) Learn("craft", Gates.CraftGain + Gates.CraftTurnGain * b.Turns);
            }
            Emit(EventKind.BrewEnded, PlayerPos, kept ? b.Turns : 0, kept ? first ? "first" : "done" : how);
        }
        /// <summary>The latest thing that came out of a furnace.</summary>
        public Item Brewed { get; private set; }
        Item swallowed;

        // ---- swallowing ----

        /// <summary>What earlier pills left behind. Too much of it, and the body takes no more.</summary>
        public int Toxin { get; internal set; }
        public int ToxinLimit => Alchemy.ToxinLimit + Fx(Effect.ToxinRoom);
        public PillDef ActivePill { get; internal set; }
        public int ActiveTurns { get; internal set; }
        public long PillUntilMs { get; internal set; }
        public int PillToxin(Item i) => Alchemy.Toxin[i.Turns - 1];

        /// <summary>One effect of a pill of so many turns. More turns: more of the good, less of the bad.</summary>
        public int PillEffect(ItemDef d, int turns, Effect e) { int v = d.Effects[(int)e]; return v < 0 ? v / turns : v * Alchemy.Potency[turns - 1] / 100; }
        public int PillHeal(ItemDef d, int turns) => d.Heal * Alchemy.Potency[turns - 1] / 100;
        public int PillPractice(PillDef p, int turns) => p.Practice * Alchemy.Potency[turns - 1] / 100;
        public int PillLast(PillDef p) => (int)((long)p.LastMs * (100 + Fx(Effect.PillTime)) / 100 / TickMs * TickMs);

        /// <summary>Why not, as the end of a text key, or null.</summary>
        public string WhyNotSwallow(Item i)
        {
            if (!CanChangeGear || !Bag.Contains(i) || i.Turns == 0) return "busy";
            PillDef p = Alchemy.Pill(i.Def.Id);
            if (p.Ward && (HasPill || Way == null || !CanGrow)) return HasPill ? "ward" : "ward_late";
            if (Array.IndexOf(SeedPills, p.Id) >= 0) return "seed";
            if (p.Practice > 0 && !CanPractise) return "full";
            return Toxin + PillToxin(i) > ToxinLimit ? "toxin" : null;
        }
        public void Swallow(Item i)
        {
            if (WhyNotSwallow(i) != null) return;
            PillDef p = Alchemy.Pill(i.Def.Id);
            Toxin += PillToxin(i);
            if (p.Ward) HasPill = true;
            if (p.Practice > 0) Take("pill", PillPractice(p, i.Turns));
            if (Scarred && i.Def.Id == "pill.mend") ScarUntil = Math.Max(Day, ScarUntil - 10 * i.Turns);
            if (i.Def.Id == "pill.mend") MendChannel(6 * i.Turns);
            Lose(i);
            if (p.LastMs > 0)
            {
                PillUntilMs = TimeMs + PillLast(p);
                ActivePill = p;
                ActiveTurns = i.Turns;
                Refresh();
            }
            PlayerHp = Math.Min(MaxHp, PlayerHp + PillHeal(i.Def, i.Turns));
            swallowed = i; // told on the next tick, for the bag is open now
        }

        internal void RestorePill(PillDef p, int turns, long untilMs) { ActivePill = p; ActiveTurns = turns; PillUntilMs = untilMs; Refresh(); }

        void AddPill()
        {
            if (ActivePill == null) return;
            ItemDef d = Goods.Find(ActivePill.Id);
            for (int e = 0; e < effects.Length; e++) effects[e] += PillEffect(d, ActiveTurns, (Effect)e);
        }

        void PillWearsOff()
        {
            if (ActivePill == null) return;
            string id = ActivePill.Id;
            ActivePill = null;
            ActiveTurns = 0;
            Refresh();
            Emit(EventKind.PillFaded, PlayerPos, 0, id);
        }

        void DaysOfAlchemy(int from, int to)
        {
            if (Alchemy == null) return;
            PillWearsOff();
            Toxin = Math.Max(0, Toxin - (to / Alchemy.ToxinDays - from / Alchemy.ToxinDays));
        }

        void TickAlchemy()
        {
            if (Alchemy == null) return;
            if (swallowed != null) { Emit(EventKind.PillTaken, PlayerPos, swallowed.Turns, swallowed.Def.Id); swallowed = null; }
            if (ActivePill != null && TimeMs >= PillUntilMs) PillWearsOff();
            if (!OverVein || Heard.Contains(FurnaceKey(Place)) || Vec2.Distance(HerbsOf(Place).Furnace, PlayerPos) > Alchemy.FindAt) return;
            Heard.Add(FurnaceKey(Place));
            Emit(EventKind.FurnaceFound, HerbsOf(Place).Furnace, FurnacesFound);
        }
        static string FurnaceKey(Place land) => "furnace." + land.ToString().ToLowerInvariant();
        public bool HasFoundFurnace(Place land) => Heard.Contains(FurnaceKey(land));
        public int FurnacesFound { get { int n = 0; for (Place p = Place.Plain; p <= Place.Town; p++) if (HasFoundFurnace(p)) n++; return n; } }

        // ---- who pays ----

        internal readonly SortedDictionary<string, int> OrderDays = new SortedDictionary<string, int>(StringComparer.Ordinal);
        /// <summary>What this person would buy today out of the bag, the best one first, or null.</summary>
        public Item WouldBuy(string id, out int coins)
        {
            coins = 0;
            if (Alchemy == null || !Free) return null;
            string trade = PersonOf(id)?.Def.Trade;
            BuyerDef b = Alchemy.Buyers.Find(x => x.Trade == trade);
            if (b == null || OrderDays.TryGetValue(trade, out int day) && Day - day < Alchemy.OrderDays) return null;
            Item best = null;
            foreach (Item i in Bag) if (i.Def.Id == b.PillId && (best == null || i.Turns > best.Turns)) best = i;
            if (best != null) coins = b.Coins * best.Turns * (KilnTasted && trade == "healer" ? Alchemy.TastedPercent : 100) / 100;
            return best;
        }
        public bool SellPill(string id)
        {
            Item i = WouldBuy(id, out int coins);
            if (i == null) return false;
            OrderDays[PersonOf(id).Def.Trade] = Day;
            Lose(i);
            Coins += coins;
            return true;
        }

        // ---- whose furnaces they are ----

        public bool KilnWoken => Heard.Contains("kiln_end.woken");
        public bool KilnAsleep => Heard.Contains("kiln_end.asleep");
        public bool KilnTasted => Heard.Contains("kiln_end.tasted");
        public bool KilnSettled => KilnWoken || KilnAsleep || KilnTasted;
        public int MarksRead { get { int n = 0; for (Place p = Place.Plain; p <= Place.Town; p++) if (Heard.Contains("marks." + p.ToString().ToLowerInvariant())) n++; return n; } }
        public bool AllMarksRead => MarksRead == 3;
        public void ReadMarks() { if (AtFurnace) { Heard.Add("marks." + Place.ToString().ToLowerInvariant()); if (AllMarksRead) Heard.Add("recipe." + AlchemyDef.FormPill); } }
        public bool KnowsWhoseFurnace => Heard.Contains("kiln_owned");
        Item FormPillHeld => Bag.Find(i => i.Def.Id == AlchemyDef.FormPill);
        bool CanSettleKiln => Free && Alchemy != null && !KilnSettled && KnowsWhoseFurnace && FormPillHeld != null;
        public bool CanWakeKiln => CanSettleKiln && AtFurnace;
        public bool CanLetKilnSleep => Free && Alchemy != null && !KilnSettled && KnowsWhoseFurnace && AtFurnace;
        public bool CanGiveTaste(string id) => CanSettleKiln && PersonOf(id)?.Def.Trade == "healer" && !IsHeir(id);
        /// <summary>woken: the pill goes into the fire. asleep: the lid is closed and nothing goes in. tasted: the pill goes to somebody else.</summary>
        public void SettleKiln(string how, string id = null)
        {
            if (how == "woken" ? !CanWakeKiln : how == "asleep" ? !CanLetKilnSleep : !CanGiveTaste(id)) return;
            if (how != "asleep") Lose(FormPillHeld);
            Heard.Add("kiln_end." + how);
            if (how == "tasted") Gain(SpoonRing, "given", id); else Gain(how == "woken" ? MedicineBelt : CauldronCharm, "found", null);
        }

#if VANDAO_DEV
        (Realm realm, int progress, bool ward) stood;
        /// <summary>For the start-up check only: a body that still has a storm before it, then the one it was. By the time it comes to the furnaces it has been through them all.</summary>
        public void RehearseYounger(bool younger)
        {
            if (younger) { stood = (Realm, Progress, HasPill); Realm = Realm.Foundation; Progress = 0; HasPill = false; }
            else (Realm, Progress, HasPill) = stood;
            Refresh();
        }
        /// <summary>For the start-up check only.</summary>
        public void RehearseFurnace()
        {
            foreach (HerbDef h in Alchemy.Herbs) for (int i = 0; i < 2; i++) Gain(h.Id, "found", null);
            if (InTown && Hour == TownHour.Night) PassDays(1);
            if (InTown) WaitHour(TownHour.Dusk); // nobody comes to ask
            Toxin = 0; // or a few pills in a row would have to wait for weeks
            RehearseQi();
            RehearseStand(HerbsOf(Place).Furnace + new Vec2(0, -0.4f));
        }
#endif
    }

    /// <summary>The herbs, the fire and the pills in words.</summary>
    public sealed partial class GameFlow
    {
        void SayFromAlchemy(GameEvent e)
        {
            switch (e.Kind)
            {
                case EventKind.FurnaceFound: Say(e.Amount == 1 ? "ui.furnace.found_first" : "ui.furnace.found", 8); break;
                case EventKind.PillTurned: Say("ui.brew.turned_" + e.Amount, 3); break;
                case EventKind.PillFaded: Say("ui.pill.faded", 3, NameOf(World.Goods.Find(e.Tag)) + "."); break;
                case EventKind.BrewEnded:
                    if (e.Amount == 0) Say("ui.brew.end_" + e.Tag, 6);
                    else Say("ui.brew.got", 7, PillName(World.Brewed) + "." + (e.Tag == "first" ? " " + T("ui.brew.learned") : ""));
                    break;
            }
        }

        string TurnsWord(int turns) => T("ui.pill.turns_" + turns);
        /// <summary>The name of a thing, and for a pill how many turns it went through.</summary>
        public string PillName(Item i) => NameOf(i.Def) + (i.Turns > 0 ? ", " + TurnsWord(i.Turns) : "");

        string AlchemyPrompt(string thing) => thing == "furnace" ? T("ui.prompt.furnace") : T(World.StateOfBed(World.BedHere) == BedState.Open ? "ui.prompt.herb" : "ui.prompt.herb_shut") + T("item." + World.HerbsOf(World.Place).Beds[World.BedHere].herb.Id);

        void TouchAlchemy(string thing)
        {
            if (thing == "furnace") { OpenFurnace(); return; }
            int bed = World.BedHere;
            BedState state = World.StateOfBed(bed);
            if (state != BedState.Open) { Say("ui.herb." + state.ToString().ToLowerInvariant(), 5); return; }
            string id = World.PickHerb(bed);
            if (id == null) return;
            bool first = World.Heard.Add("picked." + id);
            Say("ui.herb.got", first ? 8 : 3, NameOf(World.Goods.Find(id)) + "." + (first ? " " + T("ui.herb.first") : ""));
        }

        // ---- the board of the furnace ----

        void OpenFurnace()
        {
            World w = World;
            string land = PlaceKey(w.Place), title = "ui.furnace." + land;
            var list = new List<TalkOption>();
            void Go(string key, Action act) => list.Add(new TalkOption { Text = T(key), Pick = act });
            void Leave() => Go("ui.wild.leave", () => Open(GameScreen.Play));
            var held = w.Alchemy.Herbs.FindAll(h => w.CountHerb(h.Id) > 0);
            string text = T(title + ".text") + "\n\n" + T(w.KilnWoken ? "ui.furnace.fire_even" : w.KilnAsleep ? "ui.furnace.fire_kept" : title + ".fire");
            if (held.Count < 2) text += "\n\n" + T("ui.furnace.no_herbs");
            else Go("ui.furnace.brew", () => ChooseHerb(null));
            Go("ui.furnace.marks", () => { w.ReadMarks(); Narrate(title, title + (w.Place == Place.Town && w.Origin?.Id == "river_blood" ? ".marks_mine" : ".marks")); if (w.AllMarksRead && !w.KnowsWhoseFurnace) TalkLine += "\n\n" + T("ui.furnace.marks_all"); });
            if (w.Heard.Contains("brewed_once") || w.Alchemy.Pills.Exists(p => w.KnowsRecipe(p.Id))) Go("ui.furnace.book", () => { Board("ui.furnace.book", BrewBook, new List<TalkOption>()); });
            if (w.CanWakeKiln) Go("ui.furnace.wake", () => { w.SettleKiln("woken"); Narrate(title, "ui.furnace.end_woken"); });
            if (w.CanLetKilnSleep) Go("ui.furnace.sleep", () => { w.SettleKiln("asleep"); Narrate(title, "ui.furnace.end_asleep"); });
            Leave();
            Board(title, text, list);
        }

        /// <summary>First one herb, then the other. A pair that has been tried says what it makes.</summary>
        void ChooseHerb(string first)
        {
            World w = World;
            var list = new List<TalkOption>();
            foreach (HerbDef h in w.Alchemy.Herbs)
            {
                if (h.Id == first || w.CountHerb(h.Id) == 0 || list.Count == MaxOptions - 1) continue;
                string id = h.Id, line = NameOf(w.Goods.Find(id)) + " ×" + w.CountHerb(id);
                if (first != null) line += "   (" + PairLine(first, id) + ")";
                list.Add(new TalkOption { Text = line, Pick = () => { if (first == null) ChooseHerb(id); else StartBrew(first, id); } });
            }
            list.Add(new TalkOption { Text = T("ui.wild.leave"), Pick = () => Open(GameScreen.Play) });
            Board("ui.furnace.brew", first == null ? T("ui.furnace.choose") : Fill(T("ui.furnace.choose_two"), NameOf(w.Goods.Find(first))), list);
        }

        string PairLine(string a, string b)
        {
            PillDef p = World.Alchemy.Pills.Find(x => x.Of(a, b));
            if (p != null && World.KnowsRecipe(p.Id)) return NameOf(World.Goods.Find(p.Id));
            return T(World.Heard.Contains("slag." + VanDao.Core.World.PairId(a, b)) ? "ui.brew.pair_slag" : "ui.brew.pair_new");
        }

        void StartBrew(string a, string b)
        {
            World w = World;
            Open(GameScreen.Play);
            bool waits = w.PillOf(a, b) == null && w.Alchemy.Pills.Exists(p => p.Of(a, b));
            w.Heard.Add("brewed_once");
            if (!w.BeginBrew(a, b)) Say(waits ? "ui.brew.waits" : "ui.brew.slag", 6);
        }

        /// <summary>Every pair that has been tried or heard of.</summary>
        string BrewBook
        {
            get
            {
                World w = World;
                var lines = new List<string>();
                foreach (PillDef p in w.Alchemy.Pills)
                    if (w.KnowsRecipe(p.Id)) { ItemDef d = w.Goods.Find(p.Id); lines.Add(NameOf(d) + ": " + NameOf(w.Goods.Find(p.First)) + " + " + NameOf(w.Goods.Find(p.Second)) + ". " + string.Join(", ", PillLines(d, 1)) + "."); }
                int slag = 0;
                foreach (string s in w.Heard) if (s.StartsWith("slag.", StringComparison.Ordinal)) slag++;
                if (slag > 0) lines.Add(Fill(T("ui.furnace.book_slag"), slag));
                lines.Add(T("ui.furnace.book_rule"));
                return string.Join("\n", lines);
            }
        }

        // ---- in the bag ----

        /// <summary>What a pill of so many turns does, line by line.</summary>
        List<string> PillLines(ItemDef d, int turns)
        {
            World w = World;
            PillDef p = w.Alchemy.Pill(d.Id);
            var scaled = new ItemDef { Id = d.Id, Heal = w.PillHeal(d, turns) };
            for (int e = 0; e < scaled.Effects.Length; e++) scaled.Effects[e] = w.PillEffect(d, turns, (Effect)e);
            var list = new List<string>();
            if (p.Practice > 0) list.Add(Fill(T("fx.practice"), Hundredths(w.CanGrow ? w.GiftOf(w.PillPractice(p, turns)) : 0)));
            if (p.Ward) list.Add(T("fx.ward"));
            if (d.Id == VanDao.Core.World.SeedPill(Realm.Foundation)) list.Add(T("fx.seed.1"));
            if (d.Id == VanDao.Core.World.SeedPill(Realm.Core)) list.Add(T("fx.seed.2"));
            bool plain = scaled.Heal == 0 && Array.TrueForAll(scaled.Effects, v => v == 0);
            if (!plain) list.AddRange(StatsOf(scaled));
            if (p.LastMs > 0) list.Add(Fill(T("fx.lasts"), w.PillLast(p) / 1000));
            return list;
        }

        /// <summary>For the bag: what is known about a pill or a herb in the hand.</summary>
        public List<string> EffectsOf(Item i)
        {
            if (i.Turns == 0) return EffectsOf(i.Def);
            List<string> list = PillLines(i.Def, i.Turns);
            list.Add(Fill(T("fx.toxin"), World.PillToxin(i)));
            return list;
        }

        /// <summary>For the bag board: how much the body still takes. Null while there is nothing to say.</summary>
        public string ToxinLine => World.Alchemy == null || World.Toxin == 0 && !World.Bag.Exists(i => i.Turns > 0) ? null : Fill(T("ui.pill.toxin"), World.Toxin, World.ToxinLimit);
        /// <summary>For the fight screen: the pill at work and how long it still lasts, or null.</summary>
        public string PillLine => World.ActivePill == null ? null : NameOf(World.Goods.Find(World.ActivePill.Id)) + "  " + Math.Max(0, (World.PillUntilMs - World.TimeMs + 999) / 1000) + "s";

        void SwallowPicked(Item i)
        {
            string why = World.WhyNotSwallow(i);
            if (why != null) { Say("ui.pill.no_" + why, 5); return; }
            string name = PillName(i);
            World.Swallow(i);
            Say("ui.pill.taken", 4, name + ".");
        }

        // ---- the fire, for the view ----

        /// <summary>What the gauge says under the heat, or null.</summary>
        public string BrewLine
        {
            get
            {
                Brewing b = World.Batch;
                if (b == null) return null;
                if (b.Gust != 0) return T(b.Gust > 0 ? "ui.brew.gust_up" : "ui.brew.gust_down");
                if (!b.Caught) return T("ui.brew.start");
                return T(b.Turns > 0 ? "ui.brew.lid" : b.InBand ? "ui.brew.steady" : b.Heat > b.Center ? "ui.brew.hot" : "ui.brew.cold");
            }
        }

        /// <summary>For the map: the furnaces that were found and the beds that were picked before.</summary>
        public IEnumerable<(string name, Vec2 at, bool furnace)> HerbMarks()
        {
            World w = World;
            if (w.Alchemy == null || !w.KnowsLand || w.Land.Def.Place >= Place.Sky) yield break;
            Place land = w.Land.Def.Place;
            HerbMap m = w.HerbsOf(land);
            if (w.HasFoundFurnace(land)) yield return (T("ui.furnace." + PlaceKey(land)), m.Furnace, true);
            for (int i = 0; i < m.Beds.Count; i++) if (w.KnowsBed(land, i)) yield return (NameOf(w.Goods.Find(m.Beds[i].herb.Id)), m.Beds[i].at, false);
        }

        string AlchemyTodo
        {
            get
            {
                World w = World;
                if (w.Alchemy == null || w.KilnSettled || w.MarksRead == 0) return null;
                if (!w.AllMarksRead) return Fill(T("ui.furnace.todo_find"), w.MarksRead, 3);
                if (!w.KnowsWhoseFurnace) return T("ui.furnace.todo_ask");
                return T(w.Bag.Exists(i => i.Def.Id == AlchemyDef.FormPill) ? "ui.furnace.todo_choose" : "ui.furnace.todo_brew");
            }
        }

        // ---- talk ----

        bool InBrewTopic => topic == "brew";

        void AlchemyOptions(string id, List<TalkOption> list)
        {
            World w = World;
            if (w.Alchemy == null || w.OnRiver || id == VanDao.Core.World.FerrymanId || id == Him || id == Her) return;
            string trade = w.PersonOf(id).Def.Trade;
            bool heir = w.IsHeir(id), healer = trade == "healer";
            if (topic != null && !(healer && InBrewTopic)) return;
            void Do(string text, Func<string> act, string next = null) { if (list.Count < MaxOptions) list.Add(new TalkOption { Text = text, Pick = () => SetLine(act(), next) }); }
            void Once(bool when, string flag, string key, Func<string> reply, string next = null) { if (when && !w.Heard.Contains(flag)) Do(T(key), () => { w.Hear(flag); return reply(); }, next); }
            void Sale(string next)
            {
                if (!(w.WouldBuy(id, out int coins) is Item i)) return;
                Do(Fill(T("talk.ask.sell_pill"), PillName(i), coins), () => { w.SellPill(id); return T(heir ? "talk.heir.pill_bought" : "talk." + trade + ".pill_bought"); }, next);
            }
            if (healer)
            {
                if (!InBrewTopic)
                {
                    if (w.FurnacesFound > 0 || w.Alchemy.Herbs.Exists(h => w.CountHerb(h.Id) > 0)) Do(T("talk.ask.brew"), () => T(heir ? "talk.heir.brew" : w.KilnTasted ? "talk.healer.brew_tasted" : "talk.healer.brew"), "brew");
                    return;
                }
                const string Here = "brew";
                Sale(Here);
                Once(true, "brew_tend", "talk.ask.brew_tend", () => { w.Hear("recipe.pill.mend"); return T("talk.healer.brew_tend"); }, Here);
                Once(w.Heard.Contains("brew_tend"), "brew_barrier", "talk.ask.brew_barrier", () => { w.Hear("recipe.pill.barrier"); return T("talk.healer.brew_barrier"); }, Here);
                Once(w.MarksRead > 0 && !w.AllMarksRead && !w.KilnSettled, "brew_marks", "talk.ask.brew_marks", () => T(heir ? "talk.heir.brew_marks" : "talk.healer.brew_marks"), Here);
                Once(w.AllMarksRead && !w.KilnSettled, "kiln_owned", "talk.ask.brew_whose", () => T(heir ? "talk.heir.brew_whose" : "talk.healer.brew_whose"), Here);
                if (w.CanGiveTaste(id)) Do(T("talk.ask.brew_taste"), () => { w.SettleKiln("tasted", id); return T("talk.healer.brew_taste"); }, Here);
                if (!heir) Once(w.KilnWoken || w.KilnAsleep, "kiln_told", "talk.ask.brew_end", () => T(w.KilnWoken ? "talk.healer.brew_woken" : "talk.healer.brew_asleep"), Here);
                Do(T("talk.ask.brew_back"), () => T(heir ? "talk.heir.brew_back" : "talk.healer.brew_back"));
                return;
            }
            Sale(null);
            if (!heir && trade == "talismanist") Once(w.FurnacesFound > 0, "brew_origin", "talk.ask.brew_origin", () => { w.Hear("recipe.pill.origin"); return T("talk.talismanist.brew_origin"); });
        }
    }
}
