using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>Something said out loud when the player walks past, once.</summary>
    public sealed class MurmurDef { public string Key, Who; public Vec2 At; public float Reach; }

    /// <summary>The landing a new life walks out onto: longer than the yard a bare fight needs, with a line across it and a man behind the line.</summary>
    public sealed class DockDef
    {
        /// <summary>How far the ground goes, and where he has scratched his line.</summary>
        public float Width, LineX;
        /// <summary>From how far he calls, and from how far he can be answered.</summary>
        public float CallAt, TalkAcross;
        public float LungeFrom, LungeRange, LungeSpeed;
        public int LungeMs, LungeDamage, LungeEveryMs, StunMs, FollowMs, FollowAfterMs, GutterMs, GraceMs, FirstTendMs;
        /// <summary>The columns of the yard first, then what stands on the longer part.</summary>
        public readonly List<Column> Solid = new List<Column>();
        public readonly List<MurmurDef> Murmurs = new List<MurmurDef>();
        /// <summary>Who still keeps the landing's old book, and the small mound behind the store.</summary>
        public string BookId;
        public Vec2 Grave;
        float high;

        /// <summary>A place on the longer ground where somebody can stand.</summary>
        internal Vec2 Point(JsonObject from, string key)
        {
            JsonObject p = from.Object(key);
            var v = new Vec2(p.Float("x", 0.3f, Width - 0.3f), p.Float("y", 0.3f, high - 0.3f));
            p.Done();
            foreach (Column c in Solid) if (Vec2.Distance(c.Position, v) < c.Radius + 0.3f) throw new DataException(from.Where + "." + key + ": inside something solid");
            return v;
        }

        internal static DockDef Parse(JsonObject o, CombatTuning tuning, Func<object, string, Column> solid, Predicate<string> livesHere)
        {
            var d = new DockDef { high = tuning.WaterEdgeY, Width = o.Float("width", tuning.Width, 60) };
            d.LineX = o.Float("lineX", tuning.DuelistSpawn.X + 1, d.Width - 3);
            d.CallAt = o.Float("callAt", 1, 20); d.TalkAcross = o.Float("talkAcross", 1, 10);
            d.LungeFrom = o.Float("lungeFrom", 1, 10); d.LungeRange = o.Float("lungeRange", d.LungeFrom, 12); d.LungeSpeed = o.Float("lungeSpeed", 3, 20);
            int Ticks(string key) { int ms = o.Int(key, World.TickMs, 600000); return ms % World.TickMs == 0 ? ms : throw new DataException(o.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms"); }
            d.LungeMs = Ticks("lungeMs"); d.LungeEveryMs = Ticks("lungeEveryMs"); d.StunMs = Ticks("stunMs"); d.FollowMs = Ticks("followMs"); d.FollowAfterMs = Ticks("followAfterMs"); d.GutterMs = Ticks("gutterMs"); d.GraceMs = Ticks("graceMs"); d.FirstTendMs = Ticks("firstTendMs");
            if (d.FollowMs <= tuning.LockMs || d.LungeMs <= tuning.LockMs) throw new DataException(o.Where + ": a blow that is locked before it is raised");
            d.LungeDamage = o.Int("lungeDamage", 0, 100000);
            d.Solid.AddRange(tuning.Columns);
            foreach (object raw in o.List("solid")) d.Solid.Add(solid(raw, o.Where + ".solid[" + (d.Solid.Count - tuning.Columns.Count) + "]"));
            d.Grave = d.Point(o, "grave");
            d.BookId = o.String("bookId");
            if (!livesHere(d.BookId)) throw new DataException(o.Where + ".bookId: nobody at the landing is " + d.BookId);
            foreach (object raw in o.List("murmurs"))
            {
                var p = new JsonObject(raw, o.Where + ".murmurs[" + d.Murmurs.Count + "]");
                var m = new MurmurDef { Key = p.String("key"), Who = p.StringOrNull("who"), Reach = p.Float("reach", 0.5f, 20) };
                if (m.Who == null) m.At = new Vec2(p.Float("x", -4, d.Width + 4), p.Float("y", -2, tuning.Height + 2));
                else if (!livesHere(m.Who)) throw new DataException(p.Where + ".who: nobody at the landing is " + m.Who);
                p.Done();
                d.Murmurs.Add(m);
            }
            o.Done();
            return d;
        }
    }

    public enum DuelistMove { Cut, Lunge }

    /// <summary>
    /// The man who holds the dock, as somebody with a past meets him. He warns before he fights, he can be spoken to over his line,
    /// and he has more than one blow. In a bare fight none of this happens.
    /// </summary>
    public sealed partial class World
    {
        /// <summary>The player came here from somewhere and for a reason.</summary>
        public bool Storied => Opening != null && Origin != null;
        /// <summary>Somebody has crossed him. From then on he strikes whom he sees.</summary>
        public bool HasFought { get; private set; }
        public bool HoldsDock => AtLanding && Storied && Duelist == DuelistState.Idle && !HasFought && !dared && PlayerPos.X > Opening.Dock.LineX;
        public bool HasCalled { get; private set; }
        /// <summary>1: he was told the truth about the boat. -1: he was told a lie about her. 0: nothing was said.</summary>
        public int HoldTemper { get; private set; }
        bool dared;

        bool AcrossTheLine => HoldsDock && HasCalled && Vec2.Distance(PlayerPos, DuelistPos) <= Opening.Dock.TalkAcross && LineClear(PlayerPos, DuelistPos);

        /// <summary>What was answered over the line. A lie, or being told to get out of the way, ends the talking.</summary>
        internal void AnswerHim(int temper, bool fight)
        {
            if (!HoldsDock) return;
            if (temper != 0) HoldTemper = temper;
            if (fight) dared = true;
        }

        /// <summary>He keeps between the player and the lamp, on his side of the line, and does not strike first.</summary>
        void HoldTheLine(bool sees)
        {
            if (!HasCalled)
            {
                if (!sees || Vec2.Distance(PlayerPos, DuelistPos) > Opening.Dock.CallAt) return;
                HasCalled = true;
                Emit(EventKind.DuelistCalled, DuelistPos, 0, "call");
            }
            WalkTo(new Vec2(Tuning.DuelistSpawn.X, Math.Max(1.2f, Math.Min(Floor.Y - 1.4f, PlayerPos.Y))));
            DuelistFacing = (PlayerPos - DuelistPos).NormalizedOr(DuelistFacing);
        }

        readonly HashSet<string> murmured = new HashSet<string>();

        void TickDock()
        {
            if (!Storied) return;
            if (gustAtMs >= 0 && TimeMs >= gustAtMs)
            {
                gustAtMs = -1;
                if (LampLit && DuelistAlive && Duelist != DuelistState.Peace) { LampBlownOut = true; PutLampOut("gust"); }
            }
            if (HasFought || Duelist != DuelistState.Idle) return;
            foreach (MurmurDef m in Opening.Dock.Murmurs)
            {
                Vec2 at = m.Who == null ? m.At : PersonOf(m.Who).Position;
                if (Vec2.Distance(at, PlayerPos) <= m.Reach && murmured.Add(m.Key)) { Emit(EventKind.Murmured, at, 0, m.Key); return; }
            }
        }

        // ---- the small mound behind the store ----

        public bool AtGrave => AtLanding && Storied && PlayerAlive && IsSafePoint && Vec2.Distance(PlayerPos, Opening.Dock.Grave) <= Opening.Reach;
        /// <summary>The player has read the marker and nobody has said yet whose it is.</summary>
        public bool CanAskOfGrave => Storied && Heard.Contains("saw_grave") && !Heard.Contains("grave_told") && !IsHeir(Opening.Dock.BookId);
        public bool GraveWaits => Storied && Heard.Contains("grave_told") && !Heard.Contains("grave_took") && !Heard.Contains("grave_left");
        internal void SettleGrave(bool takes) { if (GraveWaits && AtGrave) Heard.Add(takes ? "grave_took" : "grave_left"); }

        // ---- how he fights ----

        public DuelistMove HisMove { get; private set; }
        bool following, lungeLanded;
        long lungeReadyMs;
        float lunged;

        public int DuelistTelegraphMs => HisMove == DuelistMove.Lunge ? Opening.Dock.LungeMs : following ? Opening.Dock.FollowMs : Tuning.TelegraphMs;
        bool Pressed => DuelistHp <= Tuning.DuelistMaxHp / 2 || HoldTemper < 0;

        void Raise(DuelistMove move)
        {
            HisMove = move;
            following = false;
            SetDuelist(DuelistState.Telegraph);
            Emit(EventKind.TelegraphStarted, DuelistPos, 0, move == DuelistMove.Lunge ? "lunge" : "");
        }

        /// <summary>Somebody he has no quarrel with only gets the sabre, not the whole man behind it.</summary>
        bool CanLunge(float gap) => Storied && !DuelistBetrayed && (HoldTemper <= 0 || Pressed) && TimeMs >= lungeReadyMs && gap >= Opening.Dock.LungeFrom && gap <= Opening.Dock.LungeRange * 0.85f;

        void StartLunge()
        {
            lunged = 0;
            lungeLanded = false;
            lungeReadyMs = TimeMs + Opening.Dock.LungeEveryMs;
            SetDuelist(DuelistState.Lunge);
            Emit(EventKind.DuelistLunged, DuelistPos);
        }

        void TickLunge()
        {
            float step = Opening.Dock.LungeSpeed * Dt;
            Vec2 meant = DuelistPos + DuelistFacing * step, next = Resolve(meant, Tuning.DuelistRadius);
            bool crashed = Vec2.Distance(next, meant) > step * 0.35f; // a shoulder is enough
            DuelistPos = next;
            lunged += step;
            if (!lungeLanded && PlayerAlive && Vec2.Distance(DuelistPos, PlayerPos) <= RushReach)
            {
                lungeLanded = true;
                if (PlayerInvulnerable) Evaded(); else DamagePlayer(Opening.Dock.LungeDamage, "duelist.lunge");
            }
            if (crashed)
            {
                SetDuelist(DuelistState.Recover);
                foeHeldUntilMs = TimeMs + Opening.Dock.StunMs;
                Emit(EventKind.FoeHeld, DuelistPos, Opening.Dock.StunMs, "crash");
            }
            else if (lunged >= Opening.Dock.LungeRange) SetDuelist(DuelistState.Recover);
        }

        /// <summary>Once it gets serious one cut is followed by another, and by no more than that.</summary>
        bool FollowsUp(bool sees)
        {
            if (!Storied || !Pressed || HisMove != DuelistMove.Cut || following || FoeHeld || !sees || DuelistElapsedMs != Opening.Dock.FollowAfterMs || Vec2.Distance(PlayerPos, DuelistPos) > Tuning.DuelistRange + 0.6f) return false;
            DuelistFacing = (PlayerPos - DuelistPos).NormalizedOr(DuelistFacing);
            following = true;
            SetDuelist(DuelistState.Telegraph);
            Emit(EventKind.TelegraphStarted, DuelistPos, 0, "follow");
            return true;
        }

        // ---- the wind ----

        /// <summary>The wind put it out, not the player. He drops everything for it, wherever he stands.</summary>
        public bool LampBlownOut { get; private set; }
        long gustAtMs = -1;
        bool gusted;

        /// <summary>Halfway through, the river wind takes the lamp, once, so everybody gets to see what he does then.</summary>
        void CallTheWind()
        {
            if (!Storied || gusted || !LampLit || DuelistBetrayed || DuelistHp > Tuning.DuelistMaxHp / 2) return;
            gusted = true;
            gustAtMs = TimeMs + Opening.Dock.GutterMs;
            Emit(EventKind.LampGutters, Tuning.Lamp);
        }

        /// <summary>A blow already on its way when he turned is not a stab in the back.</summary>
        bool JustTurned => LampBlownOut && Duelist == DuelistState.ToLamp && DuelistElapsedMs < Opening.Dock.GraceMs;
        bool KeepsStanding => Storied && (JustTurned || gustAtMs >= 0 || LampBlownOut && !DuelistBetrayed && Duelist != DuelistState.ToLamp && Duelist != DuelistState.TendLamp || !gusted && LampLit && !DuelistBetrayed && DuelistHp > Tuning.DuelistMaxHp / 2);
        /// <summary>His hands shake the first time.</summary>
        public int DuelistTendMs => LampBlownOut ? Opening.Dock.FirstTendMs : Tuning.DuelistTendMs;
    }

    /// <summary>What is said over the line, and what the player is told to do on the dock.</summary>
    public sealed partial class GameFlow
    {
        bool InHold => TalkingTo == VanDao.Core.World.DuelistId && World.Duelist == DuelistState.Idle;
        string HoldLine => World.HoldTemper > 0 ? "talk.duelist.hold.again" : "talk.duelist.hold";

        void HoldOptions(Action<string, Func<string>, string> say)
        {
            World w = World;
            if (!w.HoldsDock) return;
            string Told(int temper, bool fight, string key) { w.AnswerHim(temper, fight); return T(key); }
            if (topic == "hold")
            {
                say("talk.ask.hold_nobody", () => Told(1, false, "talk.duelist.hold.nobody"), null);
                if (w.Heard.Contains("saw_mark") || w.Heard.Contains("river_saved")) say("talk.ask.hold_someone", () => Told(1, false, "talk.duelist.hold.someone"), null);
                say("talk.ask.hold_lie", () => Told(-1, true, "talk.duelist.hold.lie"), null);
                return;
            }
            if (w.HoldTemper == 0) say("talk.ask.hold_why", () => T("talk.duelist.hold.why"), "hold");
            say("talk.ask.hold_move", () => Told(0, true, w.HoldTemper > 0 ? "talk.duelist.hold.sorry" : "talk.duelist.hold.move"), null);
        }

        /// <summary>Until he has put his sabre down or lies on the ground, the dock comes first.</summary>
        string DockLine
        {
            get
            {
                World w = World;
                if (!w.Storied || !w.AtLanding || !w.DuelistAlive || w.Duelist == DuelistState.Peace) return null;
                if (!w.LampLit) return T("ui.dock.dark");
                if (w.HoldsDock) return T(w.HasCalled ? "ui.dock.line" : "ui.dock.walk");
                return T(w.Duelist == DuelistState.Idle ? "ui.dock.walk" : w.HoldTemper > 0 ? "ui.dock.fight_calm" : "ui.dock.fight");
            }
        }

        void TouchGrave()
        {
            World w = World;
            if (!w.GraveWaits)
            {
                w.Hear("saw_grave");
                Narrate("ui.grave", w.Heard.Contains("grave_took") ? "ui.grave.took.after" : w.Heard.Contains("grave_left") ? "ui.grave.left.after" : "ui.grave.text." + w.Origin.Id);
                return;
            }
            TalkOption Do(bool takes) => new TalkOption { Text = T(takes ? "ui.grave.do_take" : "ui.grave.do_leave"), Pick = () => { w.SettleGrave(takes); Narrate("ui.grave", takes ? "ui.grave.took" : "ui.grave.left"); } };
            Board("ui.grave", T("ui.grave.choose"), new List<TalkOption> { Do(true), Do(false) });
        }

        /// <summary>What the player has not asked yet about the night they were brought here the first time, or null.</summary>
        string GraveLine
        {
            get
            {
                World w = World;
                if (!w.Storied || w.IsHeir(w.Opening.Dock.BookId)) return null;
                return !w.Heard.Contains("saw_grave") ? T("ui.story.grave") : w.CanAskOfGrave ? T("ui.story.grave_ask") : w.GraveWaits ? T("ui.story.grave_back") : null;
            }
        }

        /// <summary>The page of keys. A new life is told the four it needs; the rest are named when they matter.</summary>
        public string HelpText => T(storyMode && World.OnRiver && World.Origin == null ? "ui.help.first" : "ui.help");
    }
}
