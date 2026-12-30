using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    public enum TidePhase { Low, Rising, High, Falling }

    /// <summary>The flats at the mouth of the river. Twice as wide at low water as at high, and the way out is not always the way back.</summary>
    public sealed class CoastDef : LandDef
    {
        public const string Saltworks = "saltworks", Steps = "steps", Stakes = "stakes";
        public override Place Place => Place.Coast;
        public override string Hub => Saltworks;
        public override Place EntryFrom => Place.Plain;
        /// <summary>Heights the water stands at. The ground of the flats lies between 0.3 and 0.9, land from 1 up.</summary>
        public float LowWater, SpringLow, HighWater, LooseHigh, Deep, WadeFactor, LairTop;
        public int SweptMs, FloatMs, StandQi, SpringPeriod, SpringDays, BedCoins, RakeCoins, LooseRakeCoins, OilCoins, CalfCoins, CalfDays, CalfHp, NetCoins, StockDays;
        /// <summary>How long each part of one tide takes, in the order of TidePhase.</summary>
        public readonly int[] PhaseMs = new int[4];
        public int CycleMs => PhaseMs[0] + PhaseMs[1] + PhaseMs[2] + PhaseMs[3];
        /// <summary>Beasts that are only there under water. All others are only there when it is gone.</summary>
        public readonly List<string> Wet = new List<string>();

        public static CoastDef Parse(JsonObject o, CombatTuning tuning, Func<JsonObject, VillagerDef> person)
        {
            var d = new CoastDef();
            d.ReadLand(o, tuning, person, new[] { Saltworks, Steps, Stakes, "beacon", "shrine", "wreck", "mangrove" }, new[] { "saltmaker", "lampman", "diver", "shrinekeeper" });
            foreach (object raw in o.List("wet")) d.Wet.Add(raw is string s && d.Lairs.Contains(s) ? s : throw new DataException(o.Where + ".wet: " + raw + " has no lair here"));
            JsonObject t = o.Object("tide");
            d.LowWater = t.Float("low", -1, 2); d.SpringLow = t.Float("springLow", -1, 2); d.HighWater = t.Float("high", -1, 2); d.LooseHigh = t.Float("looseHigh", -1, 2); d.Deep = t.Float("deep", 0.05f, 1); d.WadeFactor = t.Float("wadeFactor", 0.1f, 1);
            if (!(d.SpringLow < d.LowWater && d.LowWater < d.HighWater && d.HighWater < 1 && d.LooseHigh > d.HighWater)) throw new DataException(t.Where + ": the water does not rise from low to high");
            string[] keys = { "lowMs", "risingMs", "highMs", "fallingMs" };
            for (int i = 0; i < 4; i++) { d.PhaseMs[i] = t.Int(keys[i], World.TickMs, 600000); if (d.PhaseMs[i] % World.TickMs != 0) throw new DataException(t.Where + "." + keys[i] + ": must be a multiple of " + World.TickMs + " ms"); }
            d.SweptMs = t.Int("sweptMs", 0, 60000); d.FloatMs = t.Int("floatMs", 0, 60000); d.StandQi = t.Int("standQi", 0, 1000); d.SpringPeriod = t.Int("springPeriod", 1, 100); d.SpringDays = t.Int("springDays", 1, d.SpringPeriod);
            t.Done();
            JsonObject n = o.Object("numbers");
            d.ReadPace(n);
            d.LairTop = n.Float("lairTop", 0.1f, 1);
            d.BedCoins = N(n, "bedCoins"); d.RakeCoins = N(n, "rakeCoins"); d.LooseRakeCoins = N(n, "looseRakeCoins"); d.OilCoins = N(n, "oilCoins"); d.CalfCoins = N(n, "calfCoins"); d.CalfDays = N(n, "calfDays", 1); d.CalfHp = N(n, "calfHp"); d.NetCoins = N(n, "netCoins"); d.StockDays = N(n, "stockDays", 1);
            n.Done();
            o.Done();
            return d;
        }
    }

    /// <summary>How high the ground lies, everywhere on the flats. The same for the rules, the picture and the map.</summary>
    public sealed class TideGround
    {
        const float Cell = 0.5f;
        readonly int columns, rows;
        readonly float[] height;
        /// <summary>Hummocks that stay dry at an ordinary high tide.</summary>
        public readonly List<Vec2> Hummocks = new List<Vec2>();
        public readonly List<Vec2[]> Creeks = new List<Vec2[]>();

        internal TideGround(StableRandom r, CoastDef def, PlainMap m)
        {
            WildMap g = m.Ground;
            float U(float lo, float hi) => lo + (hi - lo) * r.Next(1001) / 1000f;
            float a = U(0, 6.28f), b = U(0, 6.28f);
            float Shore(float x) => def.Height * 0.7f + 2 * (float)Math.Sin(x * 0.13f + a) + 1.1f * (float)Math.Sin(x * 0.31f + b);
            for (int i = 0; i < 3; i++)
            {
                var creek = new Vec2[7];
                float x = def.Width * (0.2f + 0.3f * i) + U(-5, 5), top = Shore(x) - 1.5f;
                for (int k = 0; k < creek.Length; k++) { creek[k] = new Vec2(x, top * (1 - k / (creek.Length - 1f))); x += U(-4, 4); }
                Creeks.Add(creek);
            }
            for (int i = 0; i < 400 && Hummocks.Count < 6; i++)
            {
                var at = new Vec2(U(5, def.Width - 5), U(4, def.Height * 0.62f));
                bool ok = !Hummocks.Exists(h => Vec2.Distance(h, at) < 9);
                foreach (LandmarkDef l in def.Landmarks) ok &= Vec2.Distance(g.Points[l.Id], at) > l.Clear + (l.Rise < def.LowWater ? 8 : 4.5f);
                foreach (var l in m.Lairs) ok &= Vec2.Distance(l.at, at) > 5;
                if (ok) Hummocks.Add(at);
            }
            int salt = r.Next(100000);
            float Rough(int x, int y) { uint h = (uint)(x * 374761393 + y * 668265263 + salt * 1274126177); h = (h ^ h >> 13) * 1274126177; return ((h ^ h >> 16) & 1023) / 1023f; }
            float Noise(float x, float y) { int i = (int)Math.Floor(x), k = (int)Math.Floor(y); float u = x - i, v = y - k; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); return (Rough(i, k) * (1 - u) + Rough(i + 1, k) * u) * (1 - v) + (Rough(i, k + 1) * (1 - u) + Rough(i + 1, k + 1) * u) * v; }

            columns = (int)Math.Ceiling(def.Width / Cell) + 1;
            rows = (int)Math.Ceiling(def.Height / Cell) + 1;
            height = new float[columns * rows];
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < columns; x++)
                {
                    var p = new Vec2(x * Cell, y * Cell);
                    float line = Shore(p.X), d = p.Y - line, rough = Noise(p.X / 2.6f, p.Y / 2.2f), bend = Noise(p.X / 3.7f + 50, p.Y / 3.7f) * 2.4f - 1.2f;
                    float h = d >= 0 ? 1.01f + Math.Min(0.36f, d * 0.12f) : 0.88f - 0.48f * (-d / line) - 0.07f * rough;
                    if (d < -0.8f)
                        foreach (Vec2[] creek in Creeks)
                            for (int k = 1; k < creek.Length; k++) h = Math.Min(h, 0.2f + 0.22f * Math.Max(0, Geometry.DistancePointSegment(p, creek[k - 1], creek[k]) - 0.7f + bend));
                    foreach (var l in m.Lairs) if (def.Wet.Contains(l.foe)) h = Math.Min(h, 0.2f + 0.2f * Math.Max(0, Vec2.Distance(p, l.at) - 2.2f + 0.6f * bend));
                    foreach (Vec2 k in Hummocks) h = Raise(h, 1.08f, Vec2.Distance(p, k) - 1.5f + 0.8f * rough);
                    foreach (LandmarkDef l in def.Landmarks)
                        if (l.Rise is float rise)
                        {
                            float off = Vec2.Distance(p, g.Points[l.Id]) - l.Clear * 0.72f + 0.8f * rough;
                            // What the tide covers lies exactly as deep as it says; what stays dry is only ever raised.
                            h = rise < 1 ? Math.Max(rise < def.LowWater ? 0 : rise - 0.3f * Math.Max(0, off), Math.Min(h, rise + 0.14f * Math.Max(0, off + (off > 0.6f ? 0.5f * bend * Math.Min(1, off - 0.6f) : 0)))) : Raise(h, rise, off);
                        }
                    height[y * columns + x] = h;
                }
        }

        /// <summary>Flat on top, then down to whatever lies around it.</summary>
        static float Raise(float ground, float top, float off) => off <= 0 ? Math.Max(ground, top) : Math.Max(ground, top - off * 0.3f);

        public float HeightAt(Vec2 p)
        {
            float x = Math.Max(0, Math.Min(columns - 1.001f, p.X / Cell)), y = Math.Max(0, Math.Min(rows - 1.001f, p.Y / Cell));
            int i = (int)x, k = (int)y;
            float u = x - i, v = y - k;
            return (height[k * columns + i] * (1 - u) + height[k * columns + i + 1] * u) * (1 - v) + (height[(k + 1) * columns + i] * (1 - u) + height[(k + 1) * columns + i + 1] * u) * v;
        }
    }

    /// <summary>The tide, who and what goes by it, and somebody who has been waiting longer than anybody up there knows.</summary>
    public sealed partial class World
    {
        public const string Compass = "charm.compass", SedgeShoes = "feet.sedge", SeaLamp = "charm.sealamp";

        public CoastDef Coast => Wilds?.Coast;
        public bool AtCoast => Place == Place.Coast;
        /// <summary>Where the tide is in its round. It only runs while the player is there to see it.</summary>
        public int TideMs { get; internal set; }
        public int CalfDay { get; internal set; } = -1;
        public int NetDay { get; internal set; } = -1;
        int underMs;

        public TidePhase Tide { get { int left = TideMs; for (int i = 0; i < 3; i++) { if (left < Coast.PhaseMs[i]) return (TidePhase)i; left -= Coast.PhaseMs[i]; } return TidePhase.Falling; } }
        public int TideLeftMs { get { int left = TideMs; foreach (int ms in Coast.PhaseMs) { if (left < ms) return ms - left; left -= ms; } return 0; } }
        /// <summary>Days until the water goes out farther than it usually does. 0: today.</summary>
        public int SpringIn { get { int day = (Day + SpringOffset) % Coast.SpringPeriod; return day < Coast.SpringDays ? 0 : Coast.SpringPeriod - day; } }
        (string seed, int days) spring;
        int SpringOffset { get { if (spring.seed != Seed) spring = (Seed, Fate("spring", Coast.SpringPeriod)); return spring.days; } }
        /// <summary>Whether nothing holds the sea back any more.</summary>
        public bool TideLoose => Heard.Contains("sea_end.home") || Heard.Contains("sea_end.dark");
        public float HighWater => TideLoose ? Coast.LooseHigh : Coast.HighWater;

        /// <summary>How high the water stands now.</summary>
        public float WaterLevel
        {
            get
            {
                float low = SpringIn == 0 ? Coast.SpringLow : Coast.LowWater, high = HighWater, gone = 1 - TideLeftMs / (float)Coast.PhaseMs[(int)Tide];
                gone = gone * gone * (3 - 2 * gone);
                switch (Tide)
                {
                    case TidePhase.Low: return low;
                    case TidePhase.Rising: return low + (high - low) * gone;
                    case TidePhase.High: return high;
                    default: return high + (low - high) * gone;
                }
            }
        }

        public float DepthAt(Vec2 at) => AtCoast ? WaterLevel - LandMap.Tide.HeightAt(at) : -1;
        /// <summary>How far the water comes up where the player stands. Below 0 on dry ground.</summary>
        public float Depth => DepthAt(PlayerPos);
        /// <summary>Too deep to reach anything on the ground.</summary>
        public bool IsSunk(Vec2 at) => AtCoast && DepthAt(at) > Coast.Deep;
        /// <summary>Somebody with a foundation stands on water as long as the qi lasts.</summary>
        public bool StandsOnWater => AtCoast && Realm >= Realm.Foundation && QiMilli >= Coast.StandQi * TickMs && Depth > Coast.Deep;
        /// <summary>0 to 1: how close the water is to taking the player.</summary>
        public float Going => !AtCoast ? 0 : Math.Min(1, underMs / (float)Breath);
        int Breath => Coast.SweptMs + Coast.FloatMs * (Math.Max(0, Fx(Effect.Afloat)) + (IsFriendOf(Place.Coast) ? 1 : 0));
        float Wading => !AtCoast || Riding || SteedSwims || Depth <= 0.03f || StandsOnWater || Beside(CompanionsDef.Otter) && Depth <= Coast.Deep || (Fx(Effect.Afloat) > 0 || IsFriendOf(Place.Coast)) && Depth <= Coast.Deep ? 1 : Coast.WadeFactor;

        void TickTide()
        {
            if (!AtCoast) return;
            TidePhase before = Tide;
            TideMs = (TideMs + TickMs) % Coast.CycleMs;
            if (Tide != before) Emit(EventKind.TideTurned, PlayerPos, 0, Tide.ToString().ToLowerInvariant());
            if (!PlayerAlive) return;
            if (Riding || SteedSwims || Depth <= Coast.Deep) { underMs = Math.Max(0, underMs - 2 * TickMs); return; }
            if (StandsOnWater) { QiMilli -= Coast.StandQi * TickMs; QiRegenFromMs = Math.Max(QiRegenFromMs, TimeMs + 1000); return; }
            if (underMs == 0) Emit(EventKind.WaterDeep, PlayerPos);
            underMs += TickMs;
            if (underMs >= Breath) SweepAway();
        }

        /// <summary>The sea puts people back. It does not say where, and it keeps something for the trouble.</summary>
        void SweepAway()
        {
            if (InTrial) EndTrial();
            LeaveLair();
            underMs = 0;
            Dictionary<string, Vec2> points = LandMap.Ground.Points;
            string to = CoastDef.Saltworks;
            bool carried = Heard.Contains("calf_saved") || SeaKnowsMe;
            if (carried) { foreach (string p in new[] { "beacon", "shrine" }) if (Vec2.Distance(points[p], PlayerPos) < Vec2.Distance(points[to], PlayerPos)) to = p; }
            else
            {
                PassDays(1);
                Coins -= Math.Min(Coins, Coast.DownCoins);
                PlayerHp = Math.Max(1, PlayerHp / 2);
            }
            PlayerPos = Resolve(points[to], Tuning.PlayerRadius);
            Emit(EventKind.SweptAway, PlayerPos, 0, SeaKnowsMe ? "known" : carried ? "carried" : "washed");
        }

        /// <summary>Sits until the water stands as asked. Costs no day.</summary>
        public void WaitTide(TidePhase until)
        {
            if (!Free || !AtCoast) return;
            TideMs = 0;
            for (int i = 0; i < (int)until; i++) TideMs += Coast.PhaseMs[i];
            underMs = 0;
            TickWildFolk();
        }

        /// <summary>Whether the tide keeps the beast of a lair out of sight.</summary>
        public bool IsLairAsleep(int i)
        {
            if (!AtCoast) return false;
            var l = LandMap.Lairs[i];
            if (SeaKnowsMe && Coast.Wet.Contains(l.foe)) return true;
            return Coast.Wet.Contains(l.foe) ? DepthAt(l.at) <= 0 : IsSunk(l.at);
        }

        /// <summary>She works out at the stakes while they are dry, and comes in with the water.</summary>
        string CoastHomeOf(VillagerDef v) => Coast.Homes.TryGetValue(v.Id, out string home) ? home : IsSunk(LandMap.Ground.Points[CoastDef.Stakes]) ? CoastDef.Saltworks : CoastDef.Stakes;

        void DaysOfCoast(int from, int to)
        {
            if (Coast == null) return;
            if (AtCoast) TideMs = 0; // whoever slept there goes out at low water
            if (Goods == null) return;
            SpotState shed = SpotOf(Coast.Who("saltmaker"));
            if (shed == null || to / Coast.StockDays == from / Coast.StockDays) return;
            foreach (string food in new[] { "heal.rice", "heal.meat" }) if (!shed.Items.Contains(food)) shed.Items.Add(food);
        }

        // ---- what can be done out there ----

        public bool BeaconLit => Heard.Contains("beacon_lit");
        public bool HasOil => Heard.Contains("has_oil") && !BeaconLit;
        /// <summary>The fields drown when nothing holds the sea and nothing warns of it.</summary>
        public int RakePay => TideLoose && !BeaconLit ? Coast.LooseRakeCoins : Coast.RakeCoins;
        public void RakeSalt() { if (Free && Reaches(CoastDef.Saltworks)) { Coins += RakePay; PassDays(1); } }
        public bool CanSleepBySalt => Free && Reaches(CoastDef.Saltworks) && Coins >= Coast.BedCoins;
        public void SleepBySalt() { if (CanSleepBySalt) { Coins -= Coast.BedCoins; PassDays(1); PlayerHp = MaxHp; } }

        public bool CanEmptyNet => Free && Reaches(CoastDef.Stakes) && NetDay != Day;
        /// <summary>What hangs in the net today: 0 fish, 1 a purse, 2 herbs somebody lost, 3 nothing but a small shoe.</summary>
        public int EmptyNet()
        {
            if (!CanEmptyNet) return -1;
            NetDay = Day;
            int what = Fate("net." + Day, 4);
            if (what == 1) Coins += Coast.NetCoins;
            else if (what == 3) Heard.Add("shoe_in_net");
            else if (Goods != null) Gain(what == 0 ? "heal.meat" : "heal.powder", "found", null);
            return what;
        }

        public bool HoldSearched => Heard.Contains("hold_open");
        /// <summary>Sand lies on the hatch until the water lifts it. Whoever wants to look in waits on the deck for one whole tide.</summary>
        public void SearchHold()
        {
            if (!Free || !Reaches("wreck") || HoldSearched) return;
            Heard.Add("hold_open");
            Heard.Add("told." + CoastDef.Steps);
            if (Goods != null) Gain(Compass, "found", null);
            WaitTide(TidePhase.Low);
        }

        /// <summary>stranded, saved, sold, or dead: the calf in the creek by the mangroves.</summary>
        public string CalfState => Heard.Contains("calf_saved") ? "saved" : Heard.Contains("calf_sold") ? "sold" : CalfDay >= 0 && Day >= CalfDay + Coast.CalfDays ? "dead" : "stranded";
        public void MeetCalf() { if (Reaches("mangrove") && CalfDay < 0) CalfDay = Day; }
        public void AnswerCalf(bool kept)
        {
            if (!Free || !Reaches("mangrove") || CalfState != "stranded") return;
            Heard.Add(kept ? "calf_saved" : "calf_sold");
            if (kept) { PlayerHp = Math.Max(1, PlayerHp - Coast.CalfHp); WaitTide(TidePhase.Low); return; }
            Coins += Coast.CalfCoins;
            Heard.Add("has_oil");
        }

        public void ClimbBeacon()
        {
            if (!Reaches("beacon")) return;
            Land.Explore(PlayerPos, Coast.Sight * 2.2f);
            foreach (var p in LandMap.Ground.Points) if (!HasSeen(p.Key) && Explored(p.Value)) Heard.Add("told." + p.Key);
        }

        public bool CanBuyOil => Free && !HasOil && !BeaconLit && Coins >= Coast.OilCoins;
        public void BuyOil() { if (CanBuyOil) { Coins -= Coast.OilCoins; Heard.Add("has_oil"); } }
        public void LightBeacon() { if (Free && HasOil) Heard.Add("beacon_lit"); }

        // ---- the one on the steps ----

        /// <summary>Something only she could have said. He has heard everything else down there.</summary>
        public bool CarriesHerWord => Heard.Contains("her_word");
        public bool SeaSettled => TideLoose;
        /// <summary>home: told, by her own word. dark: his lamp blown out without a word.</summary>
        public void SettleSea(bool home)
        {
            if (!Free || !Reaches(CoastDef.Steps) || SeaSettled || home && !CarriesHerWord) return;
            Heard.Add(home ? "sea_end.home" : "sea_end.dark");
            if (Goods != null) Gain(home ? SedgeShoes : SeaLamp, "found", null);
        }
    }

    /// <summary>The flats in words.</summary>
    public sealed partial class GameFlow
    {
        /// <summary>What the water is doing and for how long, or null away from the sea.</summary>
        public string TideLine
        {
            get
            {
                World w = World;
                if (!w.AtCoast || w.Coast == null) return null;
                string line = Fill(T("ui.tide." + w.Tide.ToString().ToLowerInvariant()), (w.TideLeftMs + 999) / 1000);
                if (w.SpringIn == 0 && w.Tide == TidePhase.Low) line = T("ui.tide.spring") + " " + line;
                return w.Depth > w.Coast.Deep ? line + "\n" + T(w.StandsOnWater ? "ui.tide.stand" : "ui.tide.deep") : line;
            }
        }

        void SayFromCoast(GameEvent e)
        {
            if (e.Kind == EventKind.TideTurned && (e.Tag == "rising" || e.Tag == "low")) Say("ui.coast.turned." + e.Tag, 4);
            else if (e.Kind == EventKind.WaterDeep) Say("ui.coast.deep", 3);
            else if (e.Kind == EventKind.SweptAway) Say("ui.coast.swept." + e.Tag, 8);
        }

        void TouchCoast(string thing)
        {
            World w = World;
            CoastDef d = w.Coast;
            var list = new List<TalkOption>();
            void Do(string text, Action act) => list.Add(new TalkOption { Text = text, Pick = () => { Open(GameScreen.Play); act(); } });
            string title = "ui.mark." + thing, body = "ui.coast." + thing;
            void Leave() => Do(T("ui.wild.leave"), () => { });
            void Wait() => Do(T("ui.coast.wait"), () => { w.WaitTide(TidePhase.Low); Say("ui.coast.waited", 4); });
            string text = T(body + ".text");
            switch (thing)
            {
                case CoastDef.Saltworks:
                    text = T(body + (!w.TideLoose ? ".text" : w.BeaconLit ? ".bank" : ".loose")) + "\n\n" + (w.SpringIn == 0 ? T("ui.coast.spring_now") : Fill(T("ui.coast.spring_in"), w.SpringIn));
                    Do(Fill(T("ui.coast.saltworks.rake"), w.RakePay), () => { w.RakeSalt(); Say("ui.coast.saltworks.raked", 4); });
                    if (w.CanSleepBySalt) Do(Fill(T("ui.coast.saltworks.sleep"), d.BedCoins), () => { w.SleepBySalt(); Say("ui.coast.saltworks.slept", 4); });
                    if (w.Tide != TidePhase.Low) Wait();
                    break;
                case CoastDef.Stakes:
                    if (w.CanEmptyNet) Do(T("ui.coast.stakes.net"), () => { int what = w.EmptyNet(); Narrate(title, "ui.coast.stakes.net_" + what); });
                    break;
                case "wreck":
                    if (w.HoldSearched) text = T(body + ".after");
                    else Do(T("ui.coast.wreck.climb"), () => { w.SearchHold(); Narrate(title, "ui.coast.wreck.hold"); });
                    break;
                case "shrine":
                    w.Hear("clue.shoes");
                    if (w.TideLoose) text = T(body + ".after");
                    // Whoever cut up the calf is not given anything there. The shelf has no lock.
                    else if (w.CalfState == "sold" && !w.Heard.Contains("has_shoe")) Do(T("ui.coast.shrine.take"), () => { w.Hear("has_shoe"); Narrate(title, "ui.coast.shrine.taken"); });
                    if (w.Tide != TidePhase.Low) Wait();
                    break;
                case "beacon":
                    if (w.BeaconLit) text = T(body + ".lit");
                    else Do(T("ui.coast.beacon.book"), () => { w.Hear("clue.book"); Narrate(title, "ui.coast.beacon.page"); });
                    Do(T("ui.coast.beacon.climb"), () => { w.ClimbBeacon(); Narrate(title, "ui.coast.beacon.top"); });
                    if (w.Tide != TidePhase.Low) Wait();
                    break;
                case "mangrove":
                    w.MeetCalf();
                    string calf = w.CalfState;
                    text = T(body + "." + calf);
                    if (calf == "stranded")
                    {
                        Do(T("ui.coast.mangrove.do_keep"), () => { w.AnswerCalf(true); Narrate(title, "ui.coast.mangrove.kept"); });
                        Do(Fill(T("ui.coast.mangrove.do_cut"), d.CalfCoins), () => { w.AnswerCalf(false); Narrate(title, "ui.coast.mangrove.cut"); });
                    }
                    break;
                case CoastDef.Steps:
                    if (w.CanHearSea) Do(T("ui.past.do_sea"), () => { w.LearnPast("past.sea"); Narrate(title, w.SeaSettled ? "ui.past.sea_after" : "ui.past.sea"); });
                    if (w.SeaSettled) { text = T(body + ".after"); break; }
                    w.Hear("met_below");
                    if (w.Heard.Contains("told_wait")) text = T(body + ".again");
                    if (w.CarriesHerWord) Do(T("ui.coast.steps.do_word"), () => { w.SettleSea(true); Narrate(title, w.Heard.Contains("told_wait") ? "ui.coast.steps.home_late" : "ui.coast.steps.home"); });
                    else if (w.KnowsTheGirl && !w.Heard.Contains("told_plainly")) Do(T("ui.coast.steps.do_say"), () => { w.Hear("told_plainly"); Narrate(title, "ui.coast.steps.unbelieved"); });
                    if (!w.Heard.Contains("told_wait")) Do(T("ui.coast.steps.do_wait"), () => { w.Hear("told_wait"); Narrate(title, "ui.coast.steps.waits"); });
                    Do(T("ui.coast.steps.do_blow"), () => { w.SettleSea(false); Narrate(title, "ui.coast.steps.dark"); });
                    break;
            }
            Leave();
            Board(title, text, list);
        }

        string CoastTodo
        {
            get
            {
                World w = World;
                if (w.Coast == null || w.SeaSettled) return null;
                if (w.CarriesHerWord) return w.SpringIn == 0 ? T("ui.coast.todo_now") : Fill(T("ui.coast.todo_word"), w.SpringIn);
                return w.Heard.Contains("has_shoe") && !w.IsHeir(VanDao.Core.World.FerrymanId) ? T("ui.coast.todo_shoe") : null;
            }
        }

        string CoastLine(string id)
        {
            World w = World;
            if (w.Coast == null || !w.Coast.People.Exists(v => v.Id == id)) return null;
            string trade = w.PersonOf(id).Def.Trade, key = "talk." + trade + ".";
            if (trade == "shrinekeeper" && w.CalfState == "sold") return T(key + "cold");
            if (w.TideLoose) return T(key + (w.BeaconLit ? "bank" : "loose"));
            if (trade == "lampman" && w.BeaconLit) return T(key + "lit");
            return T(key + "waiting");
        }

        void CoastOptions(string id, List<TalkOption> list)
        {
            World w = World;
            CoastDef d = w.Coast;
            if (d == null || w.OnRiver || topic != null) return;
            void Do(string text, Func<string> act) { if (list.Count < MaxOptions) list.Add(new TalkOption { Text = text, Pick = () => SetLine(act()) }); }
            void Once(bool when, string flag, string key, string reply) { if (when && !w.Heard.Contains(flag)) Do(T(key), () => { w.Hear(flag); return T(reply); }); }

            if (id == VanDao.Core.World.FerrymanId)
            {
                if (!w.AtLanding || w.IsHeir(id)) return;
                Once(w.Heard.Contains("has_shoe") && !w.TideLoose, "her_word", "talk.ask.shoe", "talk.luc_nghi.shoe");
                Once(w.Heard.Contains("sea_end.home"), "father_told", "talk.ask.father_home", "talk.luc_nghi.father_home");
                Once(w.Heard.Contains("sea_end.dark"), "father_told", "talk.ask.father_dark", w.CarriesHerWord ? "talk.luc_nghi.father_dark_word" : "talk.luc_nghi.father_dark");
                return;
            }
            if (!d.People.Exists(v => v.Id == id)) return;
            string trade = w.PersonOf(id).Def.Trade;
            bool heir = w.IsHeir(id);
            if (trade == "saltmaker" && !w.HasOil && !w.BeaconLit && (heir || w.Heard.Contains("lamp_told"))) Do(Fill(T("talk.ask.oil"), d.OilCoins), () => { bool can = w.CanBuyOil; w.BuyOil(); return T(can ? "talk.saltmaker.oil" : "talk.poor"); });
            // Whoever took the tower over has nothing to hide, only an empty lamp.
            if (trade == "lampman" && w.HasOil && (heir || w.Heard.Contains("lamp_owned"))) Do(T("talk.ask.light"), () => { w.LightBeacon(); return T(heir ? "talk.heir.light" : "talk.lampman.light"); });
            if (heir) return;
            if (trade == "saltmaker")
            {
                Once(true, "coast_told", "talk.ask.tide", "talk.saltmaker.tide");
                Once(!w.TideLoose, "salt_told", "talk.ask.salt_luck", "talk.saltmaker.luck");
            }
            if (trade == "lampman")
            {
                Once(!w.BeaconLit, "lamp_told", "talk.ask.dark_lamp", "talk.lampman.dark");
                Once(!w.BeaconLit && w.Heard.Contains("clue.book") && w.Heard.Contains("lamp_told"), "lamp_owned", "talk.ask.torn_page", "talk.lampman.owned");
            }
            if (trade == "diver")
            {
                Once(!w.TideLoose, "told." + CoastDef.Steps, "talk.ask.under_light", "talk.diver.light");
                Once(true, "lairs_told.coast", "talk.ask.coast_lairs", "talk.diver.lairs");
                Once(w.Heard.Contains("met_below"), "diver_knows", "talk.ask.met_below", w.TideLoose ? "talk.diver.after" : "talk.diver.met");
            }
            if (trade == "shrinekeeper" && w.CalfState != "sold")
            {
                Once(true, "whale_told", "talk.ask.whale", "talk.shrinekeeper.whale");
                Once(w.Heard.Contains("clue.shoes") && !w.TideLoose, "shoes_told", "talk.ask.shoes", "talk.shrinekeeper.shoes");
                Once(w.Heard.Contains("shoes_told") && !w.TideLoose, "has_shoe", "talk.ask.one_shoe", "talk.shrinekeeper.one_shoe");
            }
        }
    }
}
