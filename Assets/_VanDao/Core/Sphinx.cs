using System;
using System.Collections.Generic;
using System.Globalization;

namespace VanDao.Core
{
    /// <summary>Something on an island in the clouds that asks instead of biting. What came of it is kept among the things the player has heard.</summary>
    public sealed partial class World
    {
        public const string SphinxMet = "sphinx.met";
        const string SphinxSolved = "sphinx.solved.", SphinxShut = "sphinx.shut.", SphinxTold = "sphinx.told.";
        int riddleDay = -1, riddleStep;
        (PlainMap map, Vec2 at) sphinxSpot;

        public bool SphinxHere => Beasts != null && AtSky;
        /// <summary>How many it has had right answers to in this sitting.</summary>
        public int RiddleStep => riddleDay == Day ? riddleStep : 0;
        /// <summary>Three were right and nothing has been asked for yet.</summary>
        public bool SphinxOwes => RiddleStep >= Fauna.RiddlesAsked;
        public bool SphinxSleeps => Heard.Contains(SphinxShut + Day);
        /// <summary>Days until it has thought of new ones. 0 when it has some now.</summary>
        public int SphinxRests { get { int round = Day / Fauna.SphinxDays; return Heard.Contains(SphinxSolved + round) ? (round + 1) * Fauna.SphinxDays - Day : 0; } }

        /// <summary>On an island of its own choosing, where nothing sleeps and nothing stands.</summary>
        public Vec2 SphinxAt
        {
            get
            {
                PlainMap m = MapOf(StateOf(Place.Sky));
                if (ReferenceEquals(sphinxSpot.map, m)) return sphinxSpot.at;
                WildMap g = m.Ground;
                LandDef def = StateOf(Place.Sky).Def;
                var r = new StableRandom(Seed, "sphinx", def.Key);
                for (int i = 0; ; i++)
                {
                    float slack = (float)Math.Pow(0.99, Math.Max(0, i - 200));
                    Isle isle = m.Sky.Isles[1 + r.Next(m.Sky.Isles.Count - 1)];
                    Vec2 at = isle.At + new Vec2(r.Cm(2 * isle.Radius) - isle.Radius, r.Cm(2 * isle.Radius) - isle.Radius);
                    bool free = m.Sky.Edge(at) < -0.9f && !m.Lairs.Exists(l => Vec2.Distance(l.at, at) < 6 * slack) && !g.Solid.Exists(c => Vec2.Distance(c.Position, at) < c.Radius + 0.3f + 0.9f * slack);
                    foreach (Vec2 p in g.Nooks) free &= Vec2.Distance(p, at) >= 1.3f * slack;
                    foreach (Vec2 p in g.Points.Values) free &= Vec2.Distance(p, at) >= 2.6f * slack;
                    foreach (Vec2 p in g.Gates.Values) free &= Vec2.Distance(p, at) >= 5 * slack;
                    if (!free) continue;
                    sphinxSpot = (m, at);
                    return at;
                }
            }
        }

        void TickSphinx()
        {
            if (!SphinxHere || Vec2.Distance(PlayerPos, SphinxAt) > 7 || !Heard.Add(SphinxMet)) return;
            Emit(EventKind.SphinxWakes, SphinxAt);
        }

        void ReachForSphinx(Action<string, Vec2> reach) { if (SphinxHere && !Riding) reach("sphinx", SphinxAt + new Vec2(0, -0.3f)); }

        /// <summary>Which of them it asks now. Never the same one twice in a sitting.</summary>
        public int RiddleNow
        {
            get
            {
                var left = new List<int>();
                for (int i = 0; i < Fauna.Riddles; i++) left.Add(i);
                var r = new StableRandom(Seed, "riddle", Day.ToString(CultureInfo.InvariantCulture));
                for (int i = 0; ; i++) { int at = r.Next(left.Count); if (i == RiddleStep) return left[at]; left.RemoveAt(at); }
            }
        }
        /// <summary>Where among the four answers the right one stands.</summary>
        public int RiddleSeat => Fate("riddleseat." + Day + "." + RiddleStep, 4);

        /// <summary>False: come back tomorrow.</summary>
        public bool AnswerSphinx(int seat)
        {
            if (!Reaches("sphinx") || SphinxSleeps || SphinxRests > 0 || SphinxOwes) return false;
            if (seat != RiddleSeat) { riddleStep = 0; Heard.RemoveWhere(h => h.StartsWith(SphinxShut, StringComparison.Ordinal)); Heard.Add(SphinxShut + Day); Emit(EventKind.SphinxShuts, SphinxAt); return false; }
            riddleStep = RiddleStep + 1;
            riddleDay = Day;
            Emit(EventKind.SphinxNods, SphinxAt, riddleStep);
            return true;
        }

        /// <summary>One thing: "qi", "coins" or "where". Returns how many coins came of it.</summary>
        public int TakeFromSphinx(string what)
        {
            if (!Reaches("sphinx") || !SphinxOwes) return 0;
            riddleStep = 0;
            Heard.RemoveWhere(h => h.StartsWith(SphinxSolved, StringComparison.Ordinal));
            Heard.Add(SphinxSolved + Day / Fauna.SphinxDays);
            Emit(EventKind.SphinxGives, SphinxAt, 0, what);
            if (what == "qi")
            {
                if (CanGrow && Progress < FullProgress) Practise(Fauna.KeeperDensity, Fauna.KeeperDensityDays, 100, "insight");
                QiMilli = MaxQi * 1000;
                PlayerHp = MaxHp;
                return 0;
            }
            if (what == "where" && Foresee()) return 0;
            Coins += Fauna.SphinxCoins;
            return Fauna.SphinxCoins;
        }

        // ---- what has not happened yet ----

        /// <summary>The last thing it said would come, as long as it still can.</summary>
        public (Place land, int day, string id)? Foretold
        {
            get
            {
                foreach (string h in Heard)
                {
                    if (!h.StartsWith(SphinxTold, StringComparison.Ordinal)) continue;
                    string[] p = h.Split('.');
                    if (p.Length != 5 || !int.TryParse(p[2], NumberStyles.None, CultureInfo.InvariantCulture, out int day) || !Enum.TryParse(p[3], out Place land) || Beasts.Of(p[4])?.Rare != true || Beasts.Of(p[4]).Land != land) return null;
                    return day < Day || CompanionOf(p[4]) != null ? ((Place, int, string)?)null : (land, day, p[4]);
                }
                return null;
            }
        }
        CompanionDef ToldOf(Place land, int day) => Foretold is (Place l, int d, string id) && l == land && d == day ? Beasts.Of(id) : null;

        bool Foresee()
        {
            for (int day = Day + 1; day < Day + 200; day++)
                for (Place land = Place.Plain; land <= Place.Mount; land++)
                {
                    if (!(RareOn(land, day, out bool big) is CompanionDef who) || big) continue;
                    Heard.RemoveWhere(h => h.StartsWith(SphinxTold, StringComparison.Ordinal));
                    Heard.Add(SphinxTold + day.ToString(CultureInfo.InvariantCulture) + "." + land + "." + who.Id);
                    return true;
                }
            return false;
        }

        /// <summary>For tests, previews and the automatic run.</summary>
        public void RehearseSphinx() { Heard.RemoveWhere(h => h.StartsWith(SphinxShut, StringComparison.Ordinal) || h.StartsWith(SphinxSolved, StringComparison.Ordinal)); riddleStep = 0; PlayerPos = SphinxAt + new Vec2(0, -0.7f); }
    }

    /// <summary>Questions, and what it says in between.</summary>
    public sealed partial class GameFlow
    {
        string WhenOf(int day) => day <= World.Day ? T("ui.sphinx.today") : day == World.Day + 1 ? T("ui.sphinx.tomorrow") : Fill(T("ui.sphinx.in_days"), day - World.Day);

        string FillForetold(string key)
        {
            var (land, day, id) = World.Foretold.Value;
            return Fill(T(key), WhenOf(day), T("ui.map.land." + land.ToString().ToLowerInvariant()), T("ui.beast.kind." + id));
        }

        void AskSphinx()
        {
            World w = World;
            var list = new List<TalkOption>();
            if (w.SphinxOwes) { OfferOfSphinx(); return; }
            if (w.SphinxRests > 0) { Board("ui.sphinx.title", Fill(T("ui.sphinx.done"), w.SphinxRests), list); return; }
            if (w.SphinxSleeps) { Board("ui.sphinx.title", T("ui.sphinx.shut"), list); return; }
            if (w.RiddleStep > 0) { Riddle(T("ui.sphinx.next_" + w.RiddleStep)); return; }
            list.Add(new TalkOption { Text = T("ui.sphinx.start"), Pick = () => Riddle(null) });
            list.Add(new TalkOption { Text = T("ui.sphinx.leave"), Pick = () => Open(GameScreen.Play) });
            Board("ui.sphinx.title", T("ui.sphinx.hello"), list);
        }

        void Riddle(string before)
        {
            World w = World;
            string[] p = T("ui.riddle." + w.RiddleNow).Split('|');
            var said = new List<string> { p[2], p[3], p[4] };
            said.Insert(w.RiddleSeat, p[1]);
            var list = new List<TalkOption>();
            for (int i = 0; i < said.Count; i++)
            {
                int seat = i;
                list.Add(new TalkOption
                {
                    Text = said[i],
                    Pick = () =>
                    {
                        if (!w.AnswerSphinx(seat)) Board("ui.sphinx.title", T("ui.sphinx.wrong"), new List<TalkOption>());
                        else if (w.SphinxOwes) OfferOfSphinx();
                        else Riddle(T("ui.sphinx.next_" + w.RiddleStep));
                    }
                });
            }
            Board("ui.sphinx.title", (before == null ? "" : before + "\n\n") + p[0], list);
        }

        void OfferOfSphinx()
        {
            World w = World;
            var list = new List<TalkOption>();
            foreach (string what in new[] { "where", "qi", "coins" })
            {
                string it = what;
                list.Add(new TalkOption
                {
                    Text = T("ui.sphinx.want_" + it),
                    Pick = () =>
                    {
                        int coins = w.TakeFromSphinx(it);
                        string text = it == "where" && coins == 0 && w.Foretold.HasValue ? FillForetold("ui.sphinx.got_where") : Fill(T(it == "where" ? "ui.sphinx.got_none" : "ui.sphinx.got_" + it), coins);
                        Board("ui.sphinx.title", text, new List<TalkOption>());
                    }
                });
            }
            Board("ui.sphinx.title", T("ui.sphinx.won"), list);
        }
    }
}
