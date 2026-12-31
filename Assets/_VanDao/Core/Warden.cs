using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    public enum WardenState { Standing, Kneeling, Dead, Freed, Sealed, Taken }
    public enum WardenMove { None, Sweep, Pull, Fist, Claim, Flood, Burn }

    /// <summary>One thing he does: how long it is announced, how far it goes, and how much pain in the meantime makes him let go (0: none does).</summary>
    public sealed class BlowDef { public int TelegraphMs, Damage, CooldownMs, Break; public float Range, Inner, Arc; }

    /// <summary>The old pier: three steps down to the water, a lamp, a stone, and the one who keeps them.</summary>
    public sealed class PierDef
    {
        public Vec2 LandingGate, Gate, Stand, Lamp, Stele;
        public readonly List<Column> Posts = new List<Column>();
        public readonly List<Vec2> Seals = new List<Vec2>();
        public readonly FoeDef Foe = new FoeDef { Id = "warden", Move = "warden" };
        /// <summary>By move. None is empty.</summary>
        public readonly BlowDef[] Blows = new BlowDef[Enum.GetValues(typeof(WardenMove)).Length];
        /// <summary>Whoever goes below this line is told to turn back only once.</summary>
        public float LineY, TalkReach, LampRadius, FloodHigh, FloodLow, FreeSpeed;
        public int FreeRecoverMs, ChainWraps, ChainBelow, LampHits, LampStaggerMs, ShoveAfter, SealMs, SealLastMs, SealQi, SealBelow, SealHoldMs, Fuel, BurnBelow, BurnOwn, BurnWeakMs, RingMs, AmbushMs, HoldMost, DownDays, OthersDays, SealCoins, SealMerit, BreathPercent;

        public static PierDef Parse(JsonObject o, CombatTuning tuning)
        {
            var d = new PierDef();
            int Ticks(JsonObject p, string key) { int ms = p.Int(key, 0, 600000); return ms % World.TickMs == 0 ? ms : throw new DataException(p.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }
            Vec2 Point(JsonObject p) { var v = new Vec2(p.Float("x", 0.3f, tuning.Width - 0.3f), p.Float("y", 0.3f, tuning.WaterEdgeY - 0.3f)); return v; }
            Vec2 Of(string key) { JsonObject p = o.Object(key); Vec2 v = Point(p); p.Done(); return v; }
            d.LandingGate = Of("landingGate"); d.Gate = Of("gate"); d.Stand = Of("stand"); d.Lamp = Of("lamp"); d.Stele = Of("stele");
            foreach (object raw in o.List("posts")) { var p = new JsonObject(raw, o.Where + ".posts[" + d.Posts.Count + "]"); d.Posts.Add(new Column { Position = Point(p), Radius = p.Float("radius", 0.1f, 2) }); p.Done(); }
            foreach (object raw in o.List("seals")) { var p = new JsonObject(raw, o.Where + ".seals[" + d.Seals.Count + "]"); d.Seals.Add(Point(p)); p.Done(); }
            if (d.Seals.Count != 3) throw new DataException(o.Where + ".seals: expected 3");
            JsonObject f = o.Object("foe");
            d.Foe.Hp = f.Int("hp", 1, 100000); d.Foe.Speed = f.Float("speed", 0.1f, 15); d.Foe.Sight = f.Float("sight", 0.5f, 20); d.Foe.RecoverMs = Ticks(f, "recoverMs");
            d.FreeSpeed = f.Float("freeSpeed", 0.1f, 15); d.FreeRecoverMs = Ticks(f, "freeRecoverMs");
            f.Done();
            JsonObject all = o.Object("blows");
            foreach (WardenMove m in Enum.GetValues(typeof(WardenMove)))
            {
                if (m == WardenMove.None) continue;
                JsonObject p = all.Object(m.ToString().ToLowerInvariant());
                float Length(string key, float max) => p.Has(key) ? p.Float(key, 0, max) : 0;
                d.Blows[(int)m] = new BlowDef { TelegraphMs = Ticks(p, "telegraphMs"), Damage = p.Int("damage", 0, 100000), CooldownMs = p.Has("cooldownMs") ? Ticks(p, "cooldownMs") : 0, Break = p.Has("break") ? p.Int("break", 1, 100000) : 0, Range = Length("range", 20), Inner = Length("inner", 20), Arc = Length("arcDegrees", 360) };
                p.Done();
            }
            all.Done();
            JsonObject n = o.Object("numbers");
            int N(string key, int min = 0) => n.Int(key, min, 100000);
            d.LineY = n.Float("lineY", 0.5f, tuning.WaterEdgeY); d.TalkReach = n.Float("talkReach", 0.5f, 10); d.LampRadius = n.Float("lampRadius", 0.05f, 2); d.FloodHigh = n.Float("floodHigh", 0.5f, tuning.WaterEdgeY); d.FloodLow = n.Float("floodLow", d.FloodHigh, tuning.WaterEdgeY);
            d.ChainWraps = N("chainWraps", 1); d.ChainBelow = N("chainBelow"); d.LampHits = N("lampHits", 1); d.LampStaggerMs = Ticks(n, "lampStaggerMs"); d.SealMs = Ticks(n, "sealMs"); d.SealLastMs = Ticks(n, "sealLastMs"); d.SealQi = N("sealQi"); d.SealBelow = N("sealBelow"); d.SealHoldMs = Ticks(n, "sealHoldMs");
            d.ShoveAfter = N("shoveAfter", 1); d.Fuel = N("fuel"); d.BurnBelow = N("burnBelow"); d.BurnOwn = N("burnOwn"); d.BurnWeakMs = Ticks(n, "burnWeakMs"); d.RingMs = Ticks(n, "ringMs"); d.AmbushMs = Ticks(n, "ambushMs"); d.HoldMost = Ticks(n, "holdMostMs"); d.DownDays = N("downDays"); d.OthersDays = N("othersDays", 1); d.SealCoins = N("sealCoins"); d.SealMerit = N("sealMerit"); d.BreathPercent = N("breathPercent", 100);
            n.Done();
            o.Done();
            return d;
        }

        public WildMap Map()
        {
            var m = new WildMap();
            m.Solid.AddRange(Posts);
            m.Gates[Place.Landing] = Gate;
            m.Points["stele"] = Stele;
            for (int i = 0; i < Seals.Count; i++) m.Points["seal_" + i] = Seals[i];
            return m;
        }
    }

    /// <summary>
    /// The keeper of the old pier. He stands in the shade's place, so whatever cuts a shade cuts him.
    /// He goes only by what he has seen: he learns from blows that missed, never from keys, and he looks for the player where he last saw them.
    /// </summary>
    public sealed partial class World
    {
        public const string BoatRing = "ring.brother", WardenChain = "belt.chain", LampBreath = "lamp_breath";

        /// <summary>Null in a bare fight.</summary>
        public PierDef Pier => Wilds?.Pier;
        public WardenState Warden { get; internal set; }
        /// <summary>The last day the player and he were in one place, or the day it ended. -1 before they have met.</summary>
        public int PierDay { get; internal set; } = -1;
        public bool GuideLampBroken { get; internal set; }
        public bool WardenHasRing { get; internal set; }

        public bool AtPier => Place == Place.Pier;
        public bool FightsWarden => beast != null && beast.Move == "warden";
        public WardenMove Move { get; private set; }
        public BlowDef Blow => Pier.Blows[(int)Move];
        /// <summary>From his arm going up to the blow, whoever it is.</summary>
        public int FoeTelegraphMs => FightsWarden && Move != WardenMove.None ? Blow.TelegraphMs : FightsGreat && GreatBlow != null ? GreatBlow.TelegraphMs : Foe.TelegraphMs;
        public bool ChainLost { get; private set; }
        public int ChainWraps { get; private set; }
        public int GuideLampHits { get; private set; }
        public int Fuel { get; private set; }
        /// <summary>Which half of the pier the water climbs higher on.</summary>
        public bool FloodLeft { get; private set; }
        /// <summary>What felled the player here last, for the words afterwards.</summary>
        public string LastBlow { get; private set; }
        public Vec2 WardenAt => ShadeHere || Warden == WardenState.Kneeling ? ShadePos : Pier.Stand;
        public bool WardenWarned { get; private set; }

        readonly long[] sealGoneMs = new long[3];
        public bool SealLit(int i) => TimeMs < sealGoneMs[i];
        public int TouchedSeal { get; private set; } = -1;

        int backedOff, hugged, threadsCut, hurtInMove, closePain;
        bool pullNext, lampThreatened;
        long claimReadyMs, floodReadyMs, burnReadyMs, weakUntilMs, lampHitMs, angleUntilMs;
        Vec2 lastSeen;
        Vec2? betterAngle;

        bool WearsRing => Goods != null && Worn(GearSlot.Ring)?.Def.Id == BoatRing;
        public bool KnowsBoatman => Heard.Contains("pier_name");
        public bool KnowsTheGirl => Heard.Contains("pier_girl") || Heard.Contains("shard_writer") || Heard.Contains("told_child") || Heard.Contains("rift_saw.2");
        /// <summary>The board opens on the very blow that put him down, so an arm still swinging is no reason to be refused.</summary>
        bool AtHisSide => AtPier && PlayerAlive && !InTrial;
        public bool CanSpeakName => AtHisSide && KnowsBoatman && !GuideLampBroken && (Warden == WardenState.Standing || Warden == WardenState.Kneeling || Warden == WardenState.Sealed);

        /// <summary>Everything at or beyond this line is under water when the river comes up.</summary>
        public float FloodEdge(float x) { float k = Math.Max(0, Math.Min(1, x / Tuning.Width)); return Pier.FloodHigh + (Pier.FloodLow - Pier.FloodHigh) * (FloodLeft ? k : 1 - k); }

        void MeetWarden()
        {
            if (Pier == null || Way == null) return;
            if (Warden == WardenState.Kneeling && Day > PierDay) Warden = WardenState.Standing;
            if (Warden == WardenState.Standing || Warden == WardenState.Kneeling) PierDay = Day;
            Heard.Add("pier_seen");
            ShadePos = Pier.Stand;
            ShadeFacing = new Vec2(0, 1);
            ChainLost = WardenWarned = pullNext = lampThreatened = false;
            ChainWraps = GuideLampHits = backedOff = hugged = threadsCut = closePain = 0;
            Fuel = Pier.Fuel;
            Move = WardenMove.None;
            betterAngle = null;
            lastSeen = PlayerPos;
            weakUntilMs = lampHitMs = 0;
            TouchedSeal = -1;
            Array.Clear(sealGoneMs, 0, 3);
            if (Warden != WardenState.Standing) return;
            beast = Pier.Foe;
            ShadeHp = beast.Hp;
            SetShade(ShadePhase.Idle);
        }

        void WardenWakes()
        {
            LastBlow = null;
            lastSeen = PlayerPos;
            claimReadyMs = TimeMs + 3000;
            floodReadyMs = TimeMs + 7000;
            burnReadyMs = TimeMs;
        }

        void DaysOfPier()
        {
            if (Pier == null || PierDay < 0 || AtPier || Warden != WardenState.Standing && Warden != WardenState.Kneeling || Day - PierDay < Pier.OthersDays) return;
            Warden = WardenState.Taken;
            PierDay = Day;
            if (Heard.Contains("shard_writer")) Heard.Add("pier_by_wanderer");
        }

        // ---- the fight ----

        internal void StartMove(WardenMove m)
        {
            Move = m;
            hurtInMove = 0;
            if (m == WardenMove.Fist) closePain = 0;
            betterAngle = null;
            ShadeFacing = (PlayerPos - ShadePos).NormalizedOr(ShadeFacing);
            ShadeAim = PlayerPos;
            if (m == WardenMove.Flood) FloodLeft = PlayerPos.X < Tuning.Width / 2;
            SetShade(ShadePhase.Telegraph);
            Emit(EventKind.ShadeRaised, ShadePos, Blow.TelegraphMs, m.ToString().ToLowerInvariant());
        }

        /// <summary>Lets go of whatever he was doing and stands open for a while.</summary>
        void Stagger(int ms) { SetShade(ShadePhase.Recover); foeHeldUntilMs = TimeMs + ms; Emit(EventKind.FoeHeld, ShadePos, ms); }

        void TickWarden()
        {
            Vec2 to = PlayerPos - ShadePos;
            float gap = to.Length;
            bool clear = LineClear(ShadePos, PlayerPos), sees = clear || gap < 2.5f;
            if (sees) lastSeen = PlayerPos;
            switch (Shade)
            {
                case ShadePhase.Idle:
                    if (sees && gap <= Pier.Foe.Sight && ShadeElapsedMs >= 2500)
                    {
                        ShadeFacing = to.NormalizedOr(ShadeFacing);
                        if (!WardenWarned) { WardenWarned = true; Emit(EventKind.WardenSpoke, ShadePos, 0, "warn"); }
                    }
                    if (PlayerPos.Y >= Pier.LineY || gap <= 1.5f) WakeBeast();
                    break;
                case ShadePhase.Chase:
                    if (ShadeElapsedMs < 200 || !Chooses(gap, clear, sees)) Approach(gap);
                    break;
                case ShadePhase.Telegraph:
                    if (Move == WardenMove.Claim)
                    {
                        ShadeFacing = to.NormalizedOr(ShadeFacing);
                        if (!clear) { threadsCut++; CutThread("blocked"); break; }
                        if (gap > Blow.Range + 0.8f) { CutThread("far"); break; }
                    }
                    if (ShadeElapsedMs >= Blow.TelegraphMs) BlowLands(gap, clear);
                    break;
                case ShadePhase.Recover:
                    if (pullNext && ShadeElapsedMs >= 250 && !FoeHeld) { pullNext = false; StartMove(WardenMove.Pull); break; }
                    int rest = ChainLost ? Pier.FreeRecoverMs : Pier.Foe.RecoverMs;
                    if (ShadeElapsedMs >= rest && !FoeHeld && TimeMs >= weakUntilMs) SetShade(ShadePhase.Chase);
                    break;
            }
        }

        bool Ready(WardenMove m, long at) => TimeMs >= at && (m != WardenMove.Flood || !GuideLampBroken);

        /// <summary>One look, one decision. False when there is nothing to do but walk.</summary>
        bool Chooses(float gap, bool clear, bool sees)
        {
            if (!PlayerAlive || !sees) return false;
            BlowDef claim = Pier.Blows[(int)WardenMove.Claim], sweep = Pier.Blows[(int)WardenMove.Sweep], fist = Pier.Blows[(int)WardenMove.Fist];
            if (Fuel > 0 && ShadeHp * 100 <= Pier.BurnBelow * Pier.Foe.Hp && Ready(WardenMove.Burn, burnReadyMs)) { StartMove(WardenMove.Burn); return true; }
            bool wantsRing = WearsRing && !WardenHasRing;
            bool inReach = gap >= (wantsRing ? 0 : 2.2f) && gap <= claim.Range;
            if (Ready(WardenMove.Flood, floodReadyMs) && !wantsRing && PlayerPos.Y >= FloodEdge(PlayerPos.X)) { StartMove(WardenMove.Flood); return true; }
            if (inReach && Ready(WardenMove.Claim, claimReadyMs))
            {
                // Posts have cut his thread before: this time he looks for a side without one, for a while.
                if (threadsCut >= 2 && betterAngle == null) { betterAngle = OpenSide(claim.Range); angleUntilMs = TimeMs + 2500; }
                bool there = betterAngle == null || Vec2.Distance(ShadePos, betterAngle.Value) < 0.3f || TimeMs >= angleUntilMs;
                if (there && clear) { StartMove(WardenMove.Claim); return true; }
                if (betterAngle != null && !there) return false;
            }
            if (gap <= fist.Range * 0.8f && (ChainLost || hugged >= 2)) { StartMove(WardenMove.Fist); return true; }
            if (!ChainLost && gap <= sweep.Range * 0.85f) { StartMove(WardenMove.Sweep); return true; }
            return false;
        }

        void Approach(float gap)
        {
            Vec2 goal = betterAngle ?? lastSeen;
            // Once somebody has gone for the lamp he keeps himself between them and it.
            if (lampThreatened && !GuideLampBroken && betterAngle == null && Vec2.Distance(PlayerPos, Pier.Lamp) < Vec2.Distance(ShadePos, Pier.Lamp) + 0.5f)
                goal = Pier.Lamp + (lastSeen - Pier.Lamp).NormalizedOr(new Vec2(0, -1)) * 0.9f;
            if (betterAngle == null && gap < 0.9f || Vec2.Distance(goal, ShadePos) < 0.1f) { ShadeFacing = (lastSeen - ShadePos).NormalizedOr(ShadeFacing); return; }
            Vec2 facing = ShadeFacing;
            ShadePos = FoeStep(ShadePos, goal, (ChainLost ? Pier.FreeSpeed : Pier.Foe.Speed) * FoeLimp * Dt, Tuning.DuelistRadius, ref facing);
            ShadeFacing = facing;
        }

        /// <summary>A place around where he last saw the player with the most room between the thread and every post.</summary>
        Vec2? OpenSide(float range)
        {
            Vec2? best = null;
            float score = float.MinValue;
            for (int i = 0; i < 16; i++)
            {
                double a = Math.PI * i / 8;
                Vec2 at = lastSeen + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * Math.Min(4, range - 1);
                if (at.X < 0.6f || at.X > Tuning.Width - 0.6f || at.Y < 0.6f || at.Y > Tuning.WaterEdgeY - 0.6f || Vec2.Distance(at, Resolve(at, Tuning.DuelistRadius)) > 0.01f) continue;
                float room = 2;
                foreach (Column c in Columns) room = Math.Min(room, Geometry.DistancePointSegment(c.Position, at, lastSeen) - c.Radius);
                float s = room - 0.15f * Vec2.Distance(at, ShadePos);
                if (s > score) { score = s; best = at; }
            }
            return best;
        }

        void CutThread(string how)
        {
            claimReadyMs = TimeMs + Pier.Blows[(int)WardenMove.Claim].CooldownMs;
            Emit(EventKind.ThreadCut, ShadePos, 0, how);
            SetShade(ShadePhase.Recover);
        }

        /// <summary>False when it was dodged. The player may be somewhere else afterwards.</summary>
        bool WardenHits(string name)
        {
            if (PlayerInvulnerable) { Evaded(); return false; }
            LastBlow = name;
            DamagePlayer(Blow.Damage, "warden." + name);
            return AtPier && Hunted;
        }

        void BlowLands(float gap, bool clear)
        {
            BlowDef b = Blow;
            WardenMove move = Move;
            string name = move.ToString().ToLowerInvariant();
            Emit(EventKind.ShadeStruck, ShadePos, 0, name);
            SetShade(ShadePhase.Recover);
            bool inFan = b.Arc > 0 && clear && Geometry.InArc(ShadePos, ShadeFacing, b.Range, b.Arc, PlayerPos);
            switch (move)
            {
                case WardenMove.Sweep:
                    if (inFan && gap > b.Inner) { backedOff = 0; if (!WardenHits(name)) { if (!Hunted) return; } }
                    else if (gap <= b.Inner) { hugged++; backedOff = 0; }
                    else if (gap > b.Range) { backedOff++; hugged = 0; }
                    CutIce(ShadePos, ShadeFacing, b.Range, b.Arc, false);
                    if (!Hunted) return;
                    if (Pier.Posts.Exists(c => Vec2.Distance(c.Position, ShadePos) > b.Inner && Geometry.InArc(ShadePos, ShadeFacing, b.Range, 50, c.Position))) { Wrap(); return; }
                    if (backedOff >= 2) { backedOff = 0; pullNext = true; }
                    break;
                case WardenMove.Pull:
                    Vec2 end = ShadePos + ShadeFacing * b.Range;
                    if (clear && Geometry.DistancePointSegment(PlayerPos, ShadePos, end) <= b.Inner + Tuning.PlayerRadius && WardenHits(name)) PlayerPos = Resolve(ShadePos + ShadeFacing * 1.3f, Tuning.PlayerRadius);
                    break;
                case WardenMove.Fist:
                    hugged = 0;
                    if (inFan && WardenHits(name)) PlayerPos = Resolve(PlayerPos + ShadeFacing * 1.1f, Tuning.PlayerRadius);
                    if (Hunted) CutIce(ShadePos, ShadeFacing, b.Range, b.Arc, false);
                    break;
                case WardenMove.Claim:
                    claimReadyMs = TimeMs + b.CooldownMs;
                    threadsCut = 0;
                    if (WearsRing && !WardenHasRing) { TakeRing(); return; }
                    WardenHits(name);
                    break;
                case WardenMove.Flood:
                    floodReadyMs = TimeMs + b.CooldownMs;
                    if (Arts != null) foeWetUntilMs = TimeMs + 4000; // he stands in it too
                    if (PlayerPos.Y >= FloodEdge(PlayerPos.X) && !BehindIce) WardenHits(name);
                    break;
                case WardenMove.Burn:
                    Fuel--;
                    ShadeHp = Math.Max(1, ShadeHp - Pier.BurnOwn);
                    burnReadyMs = TimeMs + b.CooldownMs;
                    weakUntilMs = TimeMs + Pier.BurnWeakMs;
                    if (clear && gap <= b.Range) WardenHits(name);
                    break;
            }
        }

        /// <summary>The river comes from the far side, so only a wall on that side helps.</summary>
        bool BehindIce => Ice != null && Ice.Blocks.Exists(c => c.Position.Y > PlayerPos.Y && Math.Abs(c.Position.X - PlayerPos.X) <= c.Radius + 0.35f);

        void Wrap()
        {
            ChainWraps++;
            Emit(EventKind.ChainWrapped, ShadePos, ChainWraps);
            if (ChainWraps >= Pier.ChainWraps) LoseChain(); else Stagger(Pier.HoldMost);
        }

        void LoseChain()
        {
            if (ChainLost) return;
            ChainLost = true;
            pullNext = false;
            Emit(EventKind.ChainBroke, ShadePos);
            Stagger(Pier.HoldMost * 2);
        }

        void TakeRing()
        {
            if (!(Worn(GearSlot.Ring) is Item ring)) return;
            Lose(ring);
            WardenHasRing = true;
            Emit(EventKind.WardenSpoke, ShadePos, 0, "ring");
            Stagger(Pier.RingMs);
        }

        int WardenFeels(int amount)
        {
            if (Shade == ShadePhase.Idle) return WardenWarned ? amount : amount * 2;
            return Shade == ShadePhase.Telegraph && Move == WardenMove.Burn ? amount * 3 / 2 : amount;
        }

        void WardenHurt(int amount, bool ambush)
        {
            if (ambush) { Stagger(Pier.AmbushMs); return; }
            if (!ChainLost && ShadeHp * 100 <= Pier.ChainBelow * Pier.Foe.Hp) { LoseChain(); return; }
            // Cut again and again at arm's length he does not finish his breath, he shoves. A post or a stone that holds him still leaves him open.
            if (Shade != ShadePhase.Telegraph && !FoeHeld && TimeMs >= weakUntilMs && Vec2.Distance(PlayerPos, ShadePos) <= Pier.Blows[(int)WardenMove.Fist].Range && (closePain += amount) >= Pier.ShoveAfter) { StartMove(WardenMove.Fist); return; }
            if (Shade != ShadePhase.Telegraph || Blow.Break == 0) return;
            hurtInMove += amount;
            if (hurtInMove < Blow.Break) return;
            if (Move == WardenMove.Claim) CutThread("hurt");
            else { Fuel--; burnReadyMs = TimeMs + Blow.CooldownMs; Emit(EventKind.ThreadCut, ShadePos, 0, "breath"); }
            Stagger(Pier.HoldMost * 2);
        }

        void WardenKneels()
        {
            Vec2 at = ShadePos;
            EndTrial();
            ShadePos = at;
            Warden = WardenState.Kneeling;
            PierDay = Day;
            Emit(EventKind.TrialEnded, at, 0, "warden_down");
        }

        /// <summary>He only wants people off the pier. It costs a night, and he forgets what he learned.</summary>
        void PierDown()
        {
            EndTrial();
            PassDays(Pier.DownDays);
            ComeTo(Place.Landing);
            PlayerHp = Math.Max(1, MaxHp / 2);
            Emit(EventKind.TrialEnded, PlayerPos, 0, "wild_pier");
        }

        // ---- the lamp and the stones ----

        bool GuideLampStands => AtPier && Pier != null && Warden == WardenState.Standing && !GuideLampBroken;

        void CutGuideLamp(float range, float arc) { if (GuideLampStands && Geometry.InArc(PlayerPos, PlayerFacing, range, arc, Pier.Lamp) && LineClear(PlayerPos, Pier.Lamp)) HitGuideLamp(); }
        void TouchGuideLamp(Vec2 at, float radius) { if (GuideLampStands && Vec2.Distance(at, Pier.Lamp) <= radius + Pier.LampRadius) HitGuideLamp(); }

        void HitGuideLamp()
        {
            if (lampHitMs > 0 && TimeMs - lampHitMs < 300) return; // one blade is one blow
            lampHitMs = TimeMs;
            GuideLampHits++;
            lampThreatened = true;
            if (Shade == ShadePhase.Idle) WakeBeast();
            Emit(EventKind.GuideLampHit, Pier.Lamp, GuideLampHits);
            if (Shade == ShadePhase.Telegraph && Move == WardenMove.Flood) { floodReadyMs = TimeMs + Blow.CooldownMs; Emit(EventKind.ThreadCut, ShadePos, 0, "flood"); Stagger(Pier.LampStaggerMs); }
            if (GuideLampHits < Pier.LampHits) return;
            GuideLampBroken = true;
            Emit(EventKind.LampOut, Pier.Lamp, 0, "guide");
        }

        bool TryTouchSeal()
        {
            if (!AtPier || !Hunted) return false;
            int i = Pier.Seals.FindIndex(s => Vec2.Distance(s, PlayerPos) <= WildReach);
            if (i < 0 || SealLit(i)) return true;
            if (QiMilli < Pier.SealQi * 1000) { Refuse("no_qi"); return true; }
            TouchedSeal = i;
            PlayerFacing = (Pier.Seals[i] - PlayerPos).NormalizedOr(PlayerFacing);
            Begin(PlayerAction.TendLamp);
            return true;
        }

        void FinishSeal()
        {
            if (TouchedSeal < 0 || !Hunted || QiMilli < Pier.SealQi * 1000) return;
            QiMilli -= Pier.SealQi * 1000;
            sealGoneMs[TouchedSeal] = TimeMs + Pier.SealLastMs;
            Emit(EventKind.SealLit, Pier.Seals[TouchedSeal], TouchedSeal);
            if (!SealLit(0) || !SealLit(1) || !SealLit(2)) return;
            Array.Clear(sealGoneMs, 0, 3);
            if (ShadeHp * 100 > Pier.SealBelow * Pier.Foe.Hp) { Emit(EventKind.WardenSpoke, ShadePos, 0, "seal_early"); Stagger(Pier.SealHoldMs); return; }
            EndTrial();
            EndWarden(WardenState.Sealed);
            Emit(EventKind.TrialEnded, PlayerPos, 0, "warden_sealed");
        }

        // ---- how it ends ----

        void EndWarden(WardenState how)
        {
            Warden = how;
            PierDay = Day;
            beast = null;
            SetShade(ShadePhase.None);
            Hunted = false;
            ShadePos = Pier.Stand;
            if (WardenHasRing) { WardenHasRing = false; Gain(BoatRing, "found", null); }
        }

        public void DrawOnWarden() { if (AtPier && Shade == ShadePhase.Idle) WakeBeast(); }

        public void EndHim()
        {
            if (!AtHisSide || Warden != WardenState.Kneeling) return;
            EndWarden(WardenState.Dead);
            if (Goods != null) Gain(WardenChain, "body", null);
        }

        /// <summary>The name alone only opens the wound. It takes the rest of that night as well.</summary>
        public bool SpeakName()
        {
            if (!CanSpeakName) return false;
            if (!KnowsTheGirl) { if (Shade == ShadePhase.Idle) WakeBeast(); return false; }
            EndWarden(WardenState.Freed);
            Heard.Add(LampBreath);
            return true;
        }

        public bool FerrymanTrusts => !Remembers(FerrymanMemories, "saw_struck_unready") && !Remembers(FerrymanMemories, "saw_kill");
        /// <summary>With nobody on the pier the river is not what it was, and a boat goes the long way round.</summary>
        public int DetourDays => Warden == WardenState.Dead ? 1 : 0;
        public bool CanReportSeal => Free && Warden == WardenState.Sealed && !Heard.Contains("pier_paid");
        public void ReportSeal() { if (CanReportSeal && Heard.Add("pier_paid")) { if (Disciple) Merit += Pier.SealMerit; else Coins += Pier.SealCoins; } }

        /// <summary>For the tests and the automatic run.</summary>
        public void RehearseWarden(int hp) => ShadeHp = hp;
        public void RehearseMove(WardenMove m) { if (FightsWarden) StartMove(m); }
    }

    /// <summary>What is read, asked and said about the old pier.</summary>
    public sealed partial class GameFlow
    {
        string PierPrompt(string thing) => T("ui.prompt.wild." + (thing == "warden" ? "warden_" + World.Warden.ToString().ToLowerInvariant() : thing == "stele" ? "stele" : World.Hunted ? "seal_now" : "seal"));

        void TouchPier(string thing)
        {
            World w = World;
            var list = new List<TalkOption>();
            void Do(string key, Action act) => list.Add(new TalkOption { Text = T(key), Pick = () => { Open(GameScreen.Play); act(); } });
            if (thing == "stele") { w.Hear("pier_ledger"); Board("ui.stele", T("ui.stele.text"), list); return; }
            if (thing.StartsWith("seal", StringComparison.Ordinal))
            {
                if (w.Hunted) press = Command.Tend; else Board("ui.seal", Fill(T("ui.seal.text"), w.Pier.SealQi), list);
                return;
            }
            string state = w.Warden.ToString().ToLowerInvariant(), text = T("ui.warden." + state);
            if (w.Warden == WardenState.Taken) text = T(w.Heard.Contains("pier_by_wanderer") ? "ui.warden.taken_wanderer" : "ui.warden.taken_abbot");
            if (w.CanSpeakName) Do("ui.warden.do_name", SayTheName);
            else if (w.KnowsBoatman && w.GuideLampBroken && w.Warden < WardenState.Dead) text += "\n\n" + T("ui.warden.no_lamp");
            if (w.Warden == WardenState.Standing) Do("ui.warden.do_draw", w.DrawOnWarden);
            if (w.Warden == WardenState.Kneeling) Do("ui.warden.do_end", () => { w.EndHim(); Narrate("ui.foe.warden", "ui.warden.ended"); });
            if (list.Count > 0) Do("ui.warden.do_leave", () => { });
            Board("ui.foe.warden", text, list);
        }

        void SayTheName()
        {
            bool stood = World.Warden == WardenState.Standing;
            if (!World.SpeakName()) { Narrate("ui.foe.warden", stood ? "ui.warden.name_half" : "ui.warden.name_half_down"); return; }
            Narrate("ui.foe.warden", World.Heard.Contains("ferry_comes") ? "ui.warden.name_boat" : "ui.warden.name_whole");
        }

        void SayFromPier(GameEvent e)
        {
            switch (e.Kind)
            {
                case EventKind.WardenSpoke: Say("ui.warden.say." + e.Tag, 4); break;
                case EventKind.ThreadCut: Say("ui.warden.cut." + e.Tag, 2.5f); break;
                case EventKind.ChainWrapped: Say("ui.warden.wrapped", 2.5f); break;
                case EventKind.ChainBroke: Say("ui.warden.chain", 4); break;
                case EventKind.GuideLampHit: Say("ui.warden.lamp", 2.5f); break;
                case EventKind.LampOut when e.Tag == "guide": Say("ui.warden.lamp_broken", 5); break;
                case EventKind.SealLit: Say("ui.warden.seal", 2.5f); break;
            }
        }

        /// <summary>One line for the fight: what is coming and what to do about it.</summary>
        string WardenHint
        {
            get
            {
                World w = World;
                if (w.Shade == ShadePhase.Telegraph) return T("ui.warden.hint." + w.Move.ToString().ToLowerInvariant());
                return T(w.ChainLost ? "ui.warden.hint.free" : "ui.warden.hint.none");
            }
        }

        void PierOptions(string id, List<TalkOption> list)
        {
            World w = World;
            if (w.Pier == null || w.OnRiver || w.IsHeir(id) || !w.Heard.Contains("pier_seen")) return;
            bool abbot = id == w.Paths?.AbbotId;
            if (topic != (abbot ? "talk" : null)) return;
            void Do(string key, Func<string> act) { if (list.Count < MaxOptions) list.Add(new TalkOption { Text = T(key), Pick = () => SetLine(T(act())) }); }
            void Once(bool when, string flag, string key, string reply) { if (when && !w.Heard.Contains(flag)) Do(key, () => { w.Hear(flag); return reply; }); }
            bool over = w.Warden >= WardenState.Dead;
            string end = w.Warden == WardenState.Taken && w.Heard.Contains("pier_by_wanderer") ? "taken_wanderer" : w.Warden.ToString().ToLowerInvariant();
            if (id == VanDao.Core.World.FerrymanId)
            {
                if (!w.AtLanding) return;
                if (over) { Once(true, "pier_told", "talk.ask.pier_done", "talk.luc_nghi.pier_" + end); return; }
                if (!w.FerrymanTrusts) { Once(true, "pier_refused", "talk.ask.pier", "talk.luc_nghi.pier_no"); return; }
                if (!w.Heard.Contains("pier_asked")) Do("talk.ask.pier", () => { w.Hear("pier_asked"); w.Hear("pier_name"); return "talk.luc_nghi.pier"; });
                Once(w.KnowsBoatman && w.KnowsTheGirl && !w.GuideLampBroken, "ferry_comes", "talk.ask.pier_come", "talk.luc_nghi.pier_come");
                return;
            }
            if (id == Him || id == Her) return;
            string trade = w.PersonOf(id).Def.Trade;
            if (trade == "fisher")
            {
                if (over) { Once(true, "pier_fisher_told", "talk.ask.pier_done", "talk.fisher.pier_" + (w.Warden == WardenState.Dead ? "dead" : "quiet")); return; }
                if (!w.Heard.Contains("pier_fisher")) Do("talk.ask.pier", () => { w.Hear("pier_fisher"); w.Hear("pier_name"); return "talk.fisher.pier"; });
                Once(w.Heard.Contains("pier_ledger") && w.Heard.Contains("pier_fisher"), "pier_girl", "talk.ask.pier_girl", "talk.fisher.pier_girl");
            }
            if (id == w.Paths.WandererId) Once(w.Heard.Contains("shard_writer") && w.KnowsBoatman, "pier_wanderer", "talk.ask.pier_wanderer", "talk.wanderer.pier");
            if (!abbot) return;
            if (w.CanReportSeal) Do("talk.ask.pier_sealed", () => { w.ReportSeal(); return w.Disciple ? "talk.abbot.pier_merit" : "talk.abbot.pier_coins"; });
            Once(w.KnowsBoatman, "pier_abbot", "talk.ask.pier_abbot", "talk.abbot.pier");
        }
    }
}
