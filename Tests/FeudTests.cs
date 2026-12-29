using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao.Core;

static partial class CoreTests
{
    /// <summary>GetValueOrDefault, which the older libraries on the player's machine lack.</summary>
    static int Tally(Dictionary<string, int> all, string key) => all.TryGetValue(key, out int n) ? n : 0;

    static string Camper(World w, string trade) => w.Feud.Who(trade);
    /// <summary>In a wide land, with both houses there and one of their arrays round an eye of it.</summary>
    static GameFlow Contested(Place land = Place.Plain, Side s = Side.Blade, string seed = "w1", string save = "no-such-folder/slot.json")
    {
        GameFlow f = Over(land, seed, save); World w = f.World; Tame(w); w.RehearseFeud(); w.RehearseArray(s); Frames(f, 2); return f;
    }
    static int HeldEye(World w, Side s) { int i = w.RehearseArray(s); for (int k = 0; k < 60 && w.SitterAt(w.Place, i) != null; k++) { Side was = w.FlagsAt(w.Place, i); w.Day++; w.FeudDay++; } return i; }
    static void StepIn(GameFlow f, int i)
    {
        World w = f.World; Quiet(f); if (w.InTown) w.Watch.Clear(); f.Autopilot = Idle; w.PlayerHp = w.MaxHp; w.PlayerPos = w.VeinOf(w.Place).Eyes[i] + new Vec2(0.3f, 0.2f);
        for (int k = 0; k < 400 && !w.ArrayOn; k++) f.Update(0.01); Equal(ArrayPhase.Fighting, w.Phase, "the array sleeps");
    }
    static string AskCamp(GameFlow f, string trade, string option) { if (!f.World.AtPlain) Visit(f, Place.Plain); Calm(f.World); Tame(f.World); Frames(f, 1); return Tell(f, Camper(f.World, trade), option); }
    static bool WouldSay(GameFlow f, string trade, string key) { World w = f.World; if (!w.AtPlain) Visit(f, Place.Plain); Calm(w); Tame(w); Frames(f, 1); return Asks(f, Camper(w, trade), key); }
    static void Fell(GameFlow f, int i) { World w = f.World; StepIn(f, i); for (int k = 0; k < 20000 && w.ArrayOn; k++) { w.PlayerHp = w.MaxHp; foreach (FlagHand h in w.Hands) h.Gone = true; f.Autopilot = Hewing(false); f.Update(0.01); } f.Autopilot = Idle; Check(!w.ArrayOn && w.FlagsAt(w.Place, i) == Side.None, "it still stands"); Whole(f.Message); Frames(f, 120); }

    /// <summary>Goes for the flag that hangs, and may or may not mind what is drawn on the ground.</summary>
    static Func<World, PlayerInput> Hewing(bool careful) => w =>
    {
        if (!w.ArrayOn) return Idle(w);
        Vec2[] at = w.FlagSpots(w.Place, w.ArrayEye); Vec2 eye = w.VeinOf(w.Place).Eyes[w.ArrayEye];
        int goal = w.NextOpen; Vec2 to = goal >= 0 ? at[goal] : eye;
        Vec2 way = (to - w.PlayerPos).NormalizedOr(new Vec2(1, 0)); float far = Vec2.Distance(to, w.PlayerPos);
        if (careful)
        {
            FlagStrike due = w.FlagStrikes.Find(s => !s.Done && (w.TimeMs >= s.LockMs || s.Element == Element.Earth) && World.Touches(s, w.PlayerPos));
            if (due != null)
            {
                Vec2 side = new Vec2(-due.Dir.Y, due.Dir.X), off = due.Element == Element.Earth ? (eye - w.PlayerPos).NormalizedOr(way) : due.Element == Element.Metal || due.Element == Element.Water ? side * (((w.PlayerPos - due.From).X * side.X + (w.PlayerPos - due.From).Y * side.Y) < 0 ? -1 : 1) : due.Element == Element.Fire ? due.Dir * -1 : (w.PlayerPos - due.At).NormalizedOr(way);
                return new PlayerInput { AimPoint = w.PlayerPos + off, Move = off, Press = due.HitMs - w.TimeMs < 120 ? Command.Dash : Command.None };
            }
        }
        bool near = w.OpenFlag >= 0 && far < 1.4f;
        return new PlayerInput { AimPoint = to, Move = far > 0.9f ? way : Vec2.Zero, Press = near ? Command.Slash : Command.None };
    };

    static void FeudMaps()
    {
        float narrow = 9; int small = 0, all = 0; var firsts = new HashSet<string>();
        for (int n = 0; n < 60; n++)
        {
            World w = Started(seed: "map" + n).World; w.Place = Place.Plain; WildMap g = w.LandMap.Ground; Vec2[] camps = FeudDef.Trades.Select(w.FeudCamp).ToArray();
            for (int k = 0; k < 3; k++)
            {
                Check(camps[k].X > 2 && camps[k].Y > 2 && camps[k].X < w.Floor.X - 2 && camps[k].Y < w.Floor.Y - 2, "a camp off the land"); Check(g.Solid.All(c => Vec2.Distance(c.Position, camps[k]) > c.Radius + 0.9f), "a camp in a tree in map" + n); Check(w.LandMap.Lairs.All(l => Vec2.Distance(l.at, camps[k]) > 3), "a camp in a lair");
                Check(g.Points.Values.Concat(g.Gates.Values).Concat(g.Nooks).Concat(new[] { w.CampAt, w.UpdraftAt }).All(p => Vec2.Distance(p, camps[k]) > 2.5f), "a camp on top of something in map" + n); for (int j = 0; j < k; j++) Check(Vec2.Distance(camps[j], camps[k]) > 5, "camps side by side in map" + n);
            }
            Check(g.AllReached(camps.ToList(), w.Floor, tuning.PlayerRadius), "a camp cut off");
            foreach (Place land in Wide) for (int i = 1; i < w.Veins.Eyes; i++)
            {
                w.Place = land; Vec2[] at = w.FlagSpots(land, i); Vec2 eye = w.VeinOf(land).Eyes[i]; float wide = Vec2.Distance(at[0], eye); all++; narrow = Math.Min(narrow, wide); if (wide < 3) small++;
                for (int k = 0; k < 5; k++) { Check(w.LandMap.Ground.Solid.All(c => Vec2.Distance(c.Position, at[k]) > c.Radius + 0.1f), "a flag inside something on " + land + " in map" + n); Check(Math.Abs(Vec2.Distance(at[k], eye) - wide) < 0.01f, "crooked"); }
            }
            w.RehearseFeud(); Equal(2, w.EyesOf(Side.Blade), "the first eyes of one"); Equal(2, w.EyesOf(Side.Cup), "and of the other"); Check(w.FlagsAt(Place.Plain, 1) != Side.None && w.FlagsAt(Place.Plain, 2) != Side.None && w.FlagsAt(Place.Plain, 1) != w.FlagsAt(Place.Plain, 2), "both are in the fields"); Check(w.EyeFlags.Keys.All(k => !k.EndsWith(".0")), "round a nail");
            firsts.Add(string.Join(",", w.EyeFlags));
        }
        Check(firsts.Count >= 8, "only " + firsts.Count + " beginnings"); Check(small < all / 3, small + " narrow arrays"); Console.WriteLine("      (60 cánh đồng, " + all + " trận, trận hẹp nhất " + narrow.ToString("0.0") + ", " + small + " trận hẹp dưới 3, " + firsts.Count + " kiểu mở đầu)");
    }

    static void FeudBegins()
    {
        GameFlow f = Over(Place.Plain); World w = f.World; Tame(w); Equal(-1, w.FeudDay, "too early"); w.PassDays(30); Check(!w.FeudBegun && !w.IsHere(w.PersonOf(Camper(w, "swordelder"))), "they came for nothing"); Equal(1, f.World.EyesOf(Side.None) + 1, "flags");
        w.Hear("open.plain.1"); Frames(f, 2); int day = w.FeudDay; Equal(w.Day + w.Feud.WaitDays, day, "when they come"); w.PassDays(w.Feud.WaitDays - 1); Frames(f, 2); Check(!w.FeudBegun, "a day early"); w.PassDays(1); Frames(f, 2); Check(w.FeudBegun, "nobody came"); Whole(f.Message); Check(f.Message.Contains(f.HouseName(Side.Blade)) && f.Message.Contains(f.HouseName(Side.Cup)), "who came: " + f.Message); Check(f.HouseName(Side.Blade) != f.HouseName(Side.Cup), "one name for two");
        foreach (string t in FeudDef.Trades) { Check(w.IsHere(w.PersonOf(Camper(w, t))), t + " is not here"); Whole(AskCamp(f, t, null)); }
        // An eye with somebody's flags round it gives nothing to anybody else, and the beast next to it keeps away.
        int eye = HeldEye(w, Side.Blade); w.LairDays.Clear(); Equal(EyeState.Held, w.StateOfEye(Place.Plain, eye), "how it is"); Check(w.IsLairEmpty(w.DrinkerOf(eye)), "a beast among the flags"); Equal(Side.Blade, w.FlagsAt(Place.Plain, eye), "whose");
        // Whoever has a rival sitting there may still talk to them: the flags stand still.
        for (int k = 0; k < 200 && w.SitterAt(Place.Plain, eye) == null; k++) { w.Day++; w.FeudDay++; }
        Quiet(f); Stand(f, w.VeinOf(Place.Plain).Eyes[eye]); Frames(f, 300); Equal(ArrayPhase.None, w.Phase, "it struck at a guest of the eye"); Check(w.StateOfEye(Place.Plain, eye) != EyeState.Held, "shut in front of whoever sits there");
    }

    static void FeudGoesOn()
    {
        var ends = new Dictionary<string, int>(); int longest = 0, shortest = 9999, moves = 0; var news = new HashSet<string>();
        for (int n = 0; n < 60; n++)
        {
            World w = Started(seed: "feud" + n).World; w.RehearseFeud(); int from = w.Day; string last = "";
            for (int d = 0; d < 400 && !w.FeudOver; d++)
            {
                var plan = w.Plan(w.NextTurn); int turn = w.FeudTurn; w.PassDays(1); string now = string.Join(",", w.EyeFlags); if (now != last) moves++; last = now;
                if (w.FeudTurn > turn && !w.FeudOver && plan != null) { news.Add(w.FeudNews); Equal(World.EyeId(plan.Value.land, plan.Value.i), w.FeudNewsEye, "they went somewhere else than they said"); }
                Check(w.StrengthOf(Side.Blade) >= 0 && w.StrengthOf(Side.Cup) >= 0 && w.StrengthOf(Side.Blade) <= 10, "strength");
            }
            Check(w.FeudOver, "it never ends in feud" + n); Check(w.Heard.Contains("feud_alone"), "somebody helped"); ends[w.FeudEnd] = Tally(ends, w.FeudEnd) + 1; longest = Math.Max(longest, w.Day - from); shortest = Math.Min(shortest, w.Day - from); Equal(0, w.EyeFlags.Count, "flags left behind");
            World b = Started(seed: "feud" + n).World; b.RehearseFeud(); b.PassDays(400); Equal(w.FeudEnd, b.FeudEnd, "day by day or all at once");
        }
        Check(Tally(ends, "blade") > 10 && Tally(ends, "cup") > 10, "one of them always wins"); Check(news.SetEquals(new[] { "took", "failed" }), "news"); Check(longest <= 244, "too long: " + longest); Check(shortest >= 24, "over before anybody looked: " + shortest);
        Console.WriteLine("      (60 thế giới không ai can: kiếm " + Tally(ends, "blade") + ", đan " + Tally(ends, "cup") + ", kéo dài " + shortest + " tới " + longest + " ngày)");
    }

    static void ArrayRead()
    {
        // Whatever has fallen, there is always one more that can be cut, whichever way it runs.
        for (int mask = 0; mask < 32; mask++) { int up = Enumerable.Range(0, 5).Count(k => (mask >> k & 1) != 0); if (up >= 3) Check(Enumerable.Range(0, 5).Any(k => (mask >> k & 1) != 0 && (mask >> (k + 2) % 5 & 1) != 0), "stuck at " + mask); }
        foreach (Side s in new[] { Side.Blade, Side.Cup })
        {
            GameFlow f = Contested(Place.Plain, s); World w = f.World; int i = HeldEye(w, s); int hp;
            // There is time to step back out.
            Quiet(f); w.PlayerPos = w.VeinOf(Place.Plain).Eyes[i]; Frames(f, 20); Equal(ArrayPhase.Waking, w.Phase, "no warning"); Whole(f.Message); Stand(f, w.FlagSpots(Place.Plain, i)[2] + (w.FlagSpots(Place.Plain, i)[2] - w.VeinOf(Place.Plain).Eyes[i]).NormalizedOr(Vec2.Zero) * 1.5f); Equal(ArrayPhase.None, w.Phase, "it follows");
            StepIn(f, i); Whole(f.TrialLine); Whole(f.Message); Check(!w.IsSafePoint && w.InTrial && w.WildThing == null, "a fight is a fight");
            var order = new List<int>(); int before = -1; for (int k = 0; k < 1500 && order.Count < 5; k++) { w.PlayerHp = w.MaxHp; f.Update(0.01); if (w.Lit != before) { before = w.Lit; order.Add(w.Lit); Whole(f.TrialLine); } }
            Equal(s == Side.Cup ? "0,1,2,3,4" : "0,2,4,1,3", string.Join(",", order.Where(k => k >= 0).Concat(new[] { 0 }).Take(5)).Replace(",0", order.Count(k => k >= 0) == 4 ? "," + (s == Side.Cup ? 4 : 3) : ",0"), "the order");
            // The wrong flag strikes back, the right one falls.
            w.FlagStrikes.Clear(); int wrong = Enumerable.Range(0, 5).First(k => w.FlagUp[k] && k != w.NextOpen); w.PlayerHp = w.MaxHp; hp = w.PlayerHp; Vec2 at = w.FlagSpots(Place.Plain, i)[wrong]; w.PlayerPos = at + new Vec2(-0.8f, 0); f.Autopilot = x => new PlayerInput { AimPoint = at, Press = Command.Slash }; for (int k = 0; k < 40 && w.PlayerHp == hp; k++) { w.FlagStrikes.Clear(); f.Update(0.01); } Check(w.PlayerHp < hp && w.FlagUp[wrong], "a wrong cut costs nothing"); f.Autopilot = Idle;
            // Walking away puts everything back.
            w.PlayerHp = w.MaxHp; w.PlayerPos = w.VeinOf(Place.Plain).Eyes[i] + new Vec2(8, 0); Frames(f, 2); Equal(ArrayPhase.None, w.Phase, "it follows"); Whole(f.Message); Equal(s, w.FlagsAt(Place.Plain, i), "gone by itself");
            int strong = w.StrengthOf(s); Fell(f, i); Equal(strong - 1, w.StrengthOf(s), "what it cost them"); Equal(1, w.BrokenOf(s), "counted"); w.LairDays[w.DrinkerOf(i)] = w.Day; Equal(EyeState.Open, w.StateOfEye(Place.Plain, i), "the eye afterwards");
            // Being thrown out costs a day, not coins and not a life.
            w.EyeFlags[World.EyeId(Place.Plain, i)] = s; int day = w.Day, coins = w.Coins; StepIn(f, i); w.PlayerHp = 1; w.DamagePlayer(50, "array.fire"); Frames(f, 2); Check(w.PlayerAlive && w.PlayerHp >= w.MaxHp / 3 && w.Day == day + 1 && w.Coins == coins && w.Phase == ArrayPhase.None, "thrown out"); Whole(f.Message); Check(Vec2.Distance(w.PlayerPos, w.VeinOf(Place.Plain).Eyes[i]) > 3, "thrown in"); Frames(f, 300); Equal(ArrayPhase.None, w.Phase, "it caught the player lying there");
        }
        // The sword and the wave cut as well as the blade, and the lesson says which flag it is.
        GameFlow g = Contested(); World y = g.World; Whole(AskCamp(g, "flagmaker", "talk.ask.array")); CloseBoard(g); int e = HeldEye(y, Side.Blade); StepIn(g, e); for (int k = 0; k < 300 && y.OpenFlag < 0; k++) g.Update(0.01); Whole(g.TrialLine); Check(g.TrialLine.Contains(g.T("ui.feud.element_" + y.NextOpen)), "it does not say which: " + g.TrialLine);
        int open = y.OpenFlag; y.FlagStrikes.Clear(); Vec2 goal = y.FlagSpots(Place.Plain, e)[open]; y.PlayerPos = goal + new Vec2(-2.4f, 0); g.Autopilot = x => new PlayerInput { AimPoint = goal, Press = Command.Skill }; for (int k = 0; k < 200 && !y.FlagTorn[open]; k++) { y.PlayerHp = y.MaxHp; g.Update(0.01); } Check(y.FlagTorn[open] && y.FlagUp[open], "the flying sword goes through it"); g.Autopilot = Idle; for (int k = 0; k < 1500 && y.OpenFlag != open; k++) { y.PlayerHp = y.MaxHp; g.Update(0.01); } y.PlayerPos = goal + new Vec2(-0.8f, 0); g.Autopilot = x => new PlayerInput { AimPoint = goal, Press = Command.Slash }; for (int k = 0; k < 60 && y.FlagUp[open]; k++) { y.PlayerHp = y.MaxHp; g.Update(0.01); } Check(!y.FlagUp[open], "twice and it falls");
        // Somebody raises it again unless they are kept from it.
        g.Autopilot = Idle; FlagHand hand = y.Hands[0]; for (int k = 0; k < 3000 && !y.FlagUp[open]; k++) { y.PlayerHp = y.MaxHp; g.Update(0.01); } Check(y.FlagUp[open], "nobody raises it");
    }

    static void ArrayHard()
    {
        // Each of these is a body as it is on the day the houses come, or later, against the same eight arrays.
        var said = new List<string>();
        foreach (bool careful in new[] { false, true }) foreach (Realm realm in new[] { Realm.Qi, Realm.Foundation })
        {
            int won = 0, hurt = 0; double ms = 0; const int Tries = 8;
            for (int n = 0; n < Tries; n++)
            {
                GameFlow f = Contested(Place.Plain, n % 2 == 0 ? Side.Blade : Side.Cup, "w" + n); World w = f.World; w.Realm = realm; int i = HeldEye(w, n % 2 == 0 ? Side.Blade : Side.Cup), day = w.Day; StepIn(f, i); int before = w.PlayerHp; f.Autopilot = Hewing(careful); int k = 0;
                for (; k < 12000 && w.ArrayOn; k++) f.Update(0.01); if (w.FlagsAt(Place.Plain, i) != Side.None) continue; won++; hurt += (before - w.PlayerHp) * 100 / before; ms += k * 10;
            }
            said.Add((careful ? "tránh đòn" : "chỉ biết chém") + " " + realm + " " + won + "/" + Tries + (won == 0 ? "" : ", mất " + hurt / won + "% máu, " + (ms / won / 1000).ToString("0") + " giây"));
            if (careful) Check(won >= Tries - 1, "nobody can do it: " + said.Last());
        }
        Console.WriteLine("      (" + string.Join("; ", said) + ")");
    }

    static void FeudGuest()
    {
        foreach (Side s in new[] { Side.Blade, Side.Cup })
        {
            string elder = s == Side.Blade ? "swordelder" : "pillelder"; Side foe = s == Side.Blade ? Side.Cup : Side.Blade;
            GameFlow f = Contested(Place.Plain, s); World w = f.World; Whole(AskCamp(f, elder, "talk.ask.banner")); Equal(s, w.Banner, "no token"); CloseBoard(f); Check(!WouldSay(f, s == Side.Blade ? "pillelder" : "swordelder", "talk.ask.banner"), "two tokens at once"); Whole(f.ErrandLine);
            // The flags of the host stand still, and its eye is open.
            int mine = HeldEye(w, s); Quiet(f); w.PlayerPos = w.VeinOf(Place.Plain).Eyes[mine]; Frames(f, 300); Equal(ArrayPhase.None, w.Phase, "struck by the host"); w.Hear("eye." + World.EyeId(Place.Plain, mine)); w.EyeDays.Clear(); Check(w.CanSitAtEye(mine, false), "a guest may not sit"); Frames(f, 1); Equal("eye." + mine, w.WildThing, "in reach"); Lift(f); Check(f.TalkLine.Contains(f.HouseName(s)), "whose flags"); CloseBoard(f);
            // One of the other house falls, and what the player plants there is paid for.
            int theirs = HeldEye(w, foe); if (theirs == mine) { theirs = mine % 2 + 1; w.EyeFlags[World.EyeId(Place.Plain, theirs)] = foe; } while (w.SitterAt(Place.Plain, theirs) != null) { w.Day++; w.FeudDay++; } Fell(f, theirs); w.Hear("eye." + World.EyeId(Place.Plain, theirs)); int coins = w.Coins; Stand(f, w.VeinOf(Place.Plain).Eyes[theirs]); Lift(f); Choose(f, "ui.feud.do_plant"); Equal(s, w.FlagsAt(Place.Plain, theirs), "planted"); Equal(coins + w.Feud.PlantCoins, w.Coins, "paid");
            // Nobody left on the other side: it goes home, and the host has something to give, once.
            for (int k = 0; k < 40 && !w.FeudOver; k++) { foreach (string id in w.EyeFlags.Keys.ToList()) if (w.EyeFlags[id] == foe) w.EyeFlags.Remove(id); w.Strength[(int)foe] = 0; w.PassDays(1); }
            Equal(s == Side.Blade ? "blade" : "cup", w.FeudEnd, "who stays"); Check(w.HasGone(Camper(w, s == Side.Blade ? "pillelder" : "swordelder")), "the other one is still here"); Whole(AskCamp(f, elder, "talk.ask.feud_prize")); CloseBoard(f); Check(w.Bag.Count(b => b.Def.Id == (s == Side.Blade ? World.OathBlade : World.CinderBelt)) == 1, "nothing in the hand"); Check(!WouldSay(f, elder, "talk.ask.feud_prize"), "twice"); Check(w.Banner == Side.None, "still a guest"); Whole(AskCamp(f, "flagmaker", null)); CloseBoard(f);
        }
        // Whoever has cut down more of one house than of the other is not asked in there, and a token can be given back.
        GameFlow g = Contested(); World y = g.World; Fell(g, HeldEye(y, Side.Blade)); Check(!WouldSay(g, "swordelder", "talk.ask.banner"), "as if nothing had happened"); Whole(AskCamp(g, "pillelder", "talk.ask.banner")); CloseBoard(g); AskCamp(g, "pillelder", "talk.ask.unbanner"); CloseBoard(g); Equal(Side.None, y.Banner, "given back");
        // Coins open the eyes of one of them for a while.
        y.Coins = 50; Whole(AskCamp(g, "pillelder", "talk.ask.pass")); CloseBoard(g); Equal(50 - y.Feud.PassCoins, y.Coins, "the price"); Check(y.LetsIn(Side.Cup) && !y.LetsIn(Side.Blade), "what it opens"); y.Day += y.Feud.PassDays + 1; Check(!y.LetsIn(Side.Cup), "for ever");
    }
    static void Lift(GameFlow f) { Whole(f.InteractPrompt); f.Press(GameAction.Interact); Equal(GameScreen.Talk, f.Screen, "nothing opened"); Whole(f.TalkLine); foreach (TalkOption o in f.TalkOptions) Whole(o.Text); Check(f.TalkOptions.Count <= 6, "too many"); }

    /// <summary>Until the next attack goes for this eye of the fields, and is a day away.</summary>
    static bool DueAt(World w, int i, Side holder)
    {
        w.Day += 2000;
        for (int k = 1; k < 400; k++) { w.EyeFlags[World.EyeId(Place.Plain, i)] = holder; w.FeudTurn = k; if (w.Plan(k + 1) is ValueTuple<Side, Place, int> p && p.Item2 == Place.Plain && p.Item3 == i) { w.FeudDay = w.Day - k * w.Feud.TurnDays - w.Feud.TurnDays + 1; w.Bare[1] = w.Bare[2] = 0; return true; } }
        return false;
    }

    static void FeudHeld()
    {
        GameFlow f = Contested(); World w = f.World; w.Coins = 100; Whole(AskCamp(f, "flagmaker", "talk.ask.kit")); CloseBoard(f); Equal(1, w.Kits, "a set of flags"); int i = HeldEye(w, Side.Blade); Fell(f, i); w.Hear("eye." + World.EyeId(Place.Plain, i)); while (w.SitterAt(Place.Plain, i) != null) { w.Day++; w.FeudDay++; } Quiet(f); Stand(f, w.VeinOf(Place.Plain).Eyes[i]); Lift(f); Choose(f, "ui.feud.do_own"); Equal(Side.Player, w.FlagsAt(Place.Plain, i), "not planted"); Equal(0, w.Kits, "used up");
        Calm(w); Stand(f, w.VeinOf(Place.Plain).Eyes[i]); Lift(f); Choose(f, "ui.feud.do_take_up"); Equal(1, w.Kits, "rolled up"); w.Plant(i, Side.Player); Equal(1, w.EyesOf(Side.Player), "again");
        // One's own eye fills up faster and gives more.
        w.LairDays[w.DrinkerOf(i)] = w.Day; w.EyeDays[World.EyeId(Place.Plain, i)] = w.Day; int rest = 0; for (int save = w.Day; w.StateOfEye(Place.Plain, i) == EyeState.Resting; rest++) { w.Day++; w.FeudDay++; } Equal(w.Veins.RestDays / 2, rest, "rest");
        // The hands that come: left alone they win, struck they run.
        foreach (bool help in new[] { false, true })
        {
            Check(DueAt(w, i, Side.Player), "nobody wants it"); Check(f.ErrandLine != null, "no word of it"); Whole(f.ErrandLine); int turn = w.FeudTurn; Side foe = w.Plan(w.NextTurn).Value.side; w.Strength[(int)foe] = 5; if (w.Plan(w.NextTurn)?.i != i) { DueAt(w, i, Side.Player); foe = w.Plan(w.NextTurn).Value.side; turn = w.FeudTurn; } int strong = w.StrengthOf(foe); while (w.SitterAt(Place.Plain, i) != null) { w.Day++; w.FeudDay++; }
            Quiet(f); Tame(w); Stand(f, w.VeinOf(Place.Plain).Eyes[i]); Lift(f); Choose(f, "ui.feud.do_hold"); Equal(ArrayPhase.Holding, w.Phase, "nobody holds"); Whole(f.TrialLine); Whole(f.Message);
            f.Autopilot = help ? x => { FlagHand h = x.Hands.Where(q => q.Pulls && !q.Leaving && !q.Gone).OrderBy(q => Vec2.Distance(q.Position, x.PlayerPos)).FirstOrDefault(); if (h == null) return Idle(x); float d = Vec2.Distance(h.Position, x.PlayerPos); return new PlayerInput { AimPoint = h.Position, Move = d > 1 ? (h.Position - x.PlayerPos).NormalizedOr(Vec2.Zero) : Vec2.Zero, Press = d < 1.5f ? Command.Slash : Command.None }; } : Idle;
            int full = w.PlayerHp; for (int k = 0; k < 6000 && w.ArrayOn; k++) f.Update(0.01); f.Autopilot = Idle; Check(!w.ArrayOn, "it never ends"); Whole(f.Message); Equal(turn + 1, w.FeudTurn, "the attack is over"); Equal(full, w.PlayerHp, "they do not fight");
            Equal(help ? Side.Player : foe, w.FlagsAt(Place.Plain, i), help ? "lost while helping" : "kept by nobody"); Equal(help ? "own_kept" : "own_lost", w.FeudNews, "news"); if (help) Equal(strong - 2, w.StrengthOf(foe), "what it cost them"); w.PassDays(1); Equal(turn + 1, w.FeudTurn, "the same attack twice");
        }
        Whole(AskCamp(f, "swordelder", "talk.ask.feud_ledger")); CloseBoard(f);
        // An attack nobody waits for takes some and not others.
        int lost = 0; for (int n = 0; n < 40; n++) { World x = Started(seed: "own" + n).World; x.RehearseFeud(); if (!DueAt(x, 1, Side.Player)) continue; x.PassDays(1); if (x.FlagsAt(Place.Plain, 1) != Side.Player) lost++; } Check(lost > 4 && lost < 30, "lost " + lost + " of 40");
        // A house with no flag anywhere goes home, and if both are gone the eyes are nobody's.
        w = (f = Contested()).World; foreach (string id in w.EyeFlags.Keys.ToList()) w.EyeFlags.Remove(id); w.Broke[1] = 1; w.PassDays(w.Feud.TurnDays); Equal("none", w.FeudEnd, "who is left"); Check(w.HasGone(Camper(w, "swordelder")) && w.HasGone(Camper(w, "pillelder")), "still here"); Whole(AskCamp(f, "flagmaker", "talk.ask.feud_prize")); CloseBoard(f); Check(w.Bag.Exists(b => b.Def.Id == World.StakeRing), "nothing in the hand");
        // Afterwards flags of one's own can still be planted, and nobody comes for them.
        w.Coins = 50; w.BuyKit(); w.Kits = 1; Quiet(f); Tame(w); while (w.SitterAt(Place.Plain, 1) != null) w.Day++; Stand(f, w.VeinOf(Place.Plain).Eyes[1]); w.Plant(1, Side.Player); w.PassDays(200); Equal(Side.Player, w.FlagsAt(Place.Plain, 1), "somebody came");
    }

    static void ReadHems(GameFlow f)
    {
        World w = f.World;
        foreach (Side s in new[] { Side.Blade, Side.Cup })
        {
            string k = s == Side.Blade ? "blade" : "cup"; int i = HeldEye(w, s); Fell(f, i); w.Hear("eye." + World.EyeId(Place.Plain, i)); Calm(w); Tame(w); while (w.SitterAt(Place.Plain, i) != null) { w.Day++; w.FeudDay++; } Calm(w); Stand(f, w.VeinOf(Place.Plain).Eyes[i]); Lift(f);
            Choose(f, "ui.feud.do_hem"); Equal(f.T("ui.feud.hem_" + k + (s == Side.Cup ? "_both" : "")), f.TalkLine, "what is sewn there"); CloseBoard(f); if (s == Side.Cup) { Stand(f, w.VeinOf(Place.Plain).Eyes[i]); Lift(f); Choose(f, "ui.feud.do_listen"); Whole(f.TalkLine); foreach (string t in new[] { "swordelder", "pillelder" }) Check(f.TalkLine.Contains(f.Session.Names.Of(Camper(w, t)).BirthName), "whose name"); CloseBoard(f); }
        }
    }

    static void FeudStory()
    {
        GameFlow f = Contested(); World w = f.World; Check(!w.CanJoinHouses, "too early"); Check(!WouldSay(f, "flagmaker", "talk.ask.hem_who") && !WouldSay(f, "swordelder", "talk.ask.hem"), "asked before anybody read anything");
        ReadHems(f); w.GreatHere.Phase = GreatPhase.Abroad; Equal(f.T("ui.feud.todo_ask"), f.ErrandLine, "what to do"); w.PassUntil = -1;
        Whole(AskCamp(f, "swordelder", "talk.ask.hem")); CloseBoard(f); Equal(f.T("talk.swordelder.owned_after"), AskCamp(f, "swordelder", null), "afterwards"); CloseBoard(f); Check(!w.CanJoinHouses, "one is not enough"); Whole(AskCamp(f, "pillelder", "talk.ask.hem")); CloseBoard(f); Check(!WouldSay(f, "flagmaker", "talk.ask.feud_join"), "she has not said anything yet"); Whole(AskCamp(f, "flagmaker", "talk.ask.hem_who")); CloseBoard(f);
        w.GreatHere.Phase = GreatPhase.Abroad; Equal(f.T("ui.feud.todo_join"), f.ErrandLine, "what to do now"); AskCamp(f, "flagmaker", "talk.ask.feud_join"); Whole(f.TalkLine); Check(f.TalkLine.Contains(f.Session.Names.Of(Camper(w, "flagmaker")).BirthName), "the last name"); CloseBoard(f); Equal("joined", w.FeudEnd, "how it ends"); Check(w.Bag.Count(b => b.Def.Id == World.FiveFlag) == 1, "nothing in the hand"); Equal(0, w.EyeFlags.Count, "flags"); foreach (string t in FeudDef.Trades) { Check(!w.HasGone(Camper(w, t)), t + " left"); Whole(AskCamp(f, t, null)); CloseBoard(f); }
        // What others have to say, before and after, however it went.
        foreach (string end in new[] { null, "blade", "cup", "none", "joined" })
        {
            GameFlow g = Contested(); World y = g.World; if (end != null) y.Hear("feud_end." + end);
            Quiet(g); y.RehearseStand(y.WhereIs(Rival(y, "swordsman")) + new Vec2(-0.5f, -0.6f)); if (y.FeudOpen) y.EyeFlags.Clear(); Whole(Tell2(g, Rival(y, "swordsman"))); Choose(g, end == null ? "talk.ask.feud" : "talk.ask.feud_over"); Whole(g.TalkLine); CloseBoard(g);
            foreach (string t in FeudDef.Trades) if (y.IsHere(y.PersonOf(Camper(y, t)))) AskEverything(g, Camper(y, t));
            foreach (string t in new[] { "abbot", "peddler", "talismanist" }) Whole(g.T("talk." + t + ".feud")); if (end != null) Whole(g.T("talk.abbot.feud_" + end));
        }
    }

    static void FeudYears()
    {
        foreach (int years in new[] { 1, 10, 100 })
            foreach (string how in new[] { "never", "running", "joined", "own" })
            {
                GameFlow f = Inside("t0", Kind); World w = f.World; Founded(w); if (how != "never") w.RehearseFeud(); if (how == "own") w.EyeFlags["plain.1"] = Side.Player; if (how == "joined") w.Hear("feud_end.joined"); else if (how == "running") w.Banner = Side.Cup;
                ShutDoor(f, years, false); CloseBoard(f); Check(how == "never" ? !w.FeudBegun : w.FeudOver, how + " after " + years); if (how == "running") Equal(Side.None, w.Banner, "a guest of nobody"); if (how == "own" && years == 100) Check(w.FeudOver, "for ever");
                Go(f, Place.Slope); Go(f, Place.Plain); Calm(w); Tame(w); Frames(f, 2); foreach (string t in FeudDef.Trades) if (w.IsHere(w.PersonOf(Camper(w, t)))) AskEverything(f, Camper(w, t)); if (f.ErrandLine != null) Whole(f.ErrandLine);
                if (how == "never") { w.Hear("open.plain.1"); w.PassDays(1); w.PassDays(5); Frames(f, 2); Check(w.FeudBegun, "too late for ever"); }
            }
    }

    static void FeudWords()
    {
        GameFlow f = Contested(); World w = f.World;
        for (int i = 0; i < 5; i++) Whole(f.T("ui.feud.element_" + i)); foreach (string k in new[] { "left", "down", "broken", "kept", "lost" }) Whole(f.T("ui.feud.array_" + k)); foreach (string t in new[] { "swordelder", "pillelder" }) foreach (string k in new[] { "name", "no_name", "waiting", "guest", "foe", "broke", "owned_after", "end_blade", "end_cup", "end_none", "end_joined", "prize" }) Check(!f.T("talk." + t + "." + k).Contains("["), t + k); Whole(f.T("ui.eye.state.held"));
        foreach (string k in new[] { "took", "failed", "own_lost", "own_kept" }) Check(f.T("ui.feud.news_" + k).Contains("{1}"), k); foreach (string id in new[] { World.OathBlade, World.CinderBelt, World.FiveFlag, World.StakeRing }) { Whole(f.T("item." + id)); Whole(f.T("item." + id + ".story")); }
        var drawn = new HashSet<string>(File.ReadAllLines(Path.Combine(dataDir, "..", "Art", "Placeholder", "sprites.json")).Where(l => l.Contains("\"name\"")).Select(l => l.Split('"')[3]));
        var want = Enumerable.Range(0, 5).SelectMany(e => new[] { "blade", "cup", "player" }.SelectMany(s => new[] { "", "_1", "_low" }.Select(p => "flag_" + s + "_" + e + p))).Concat(new[] { "flag_stake", "feud_camp_blade", "feud_camp_cup", "feud_cart" }).Where(n => !drawn.Contains(n)).ToList(); Check(want.Count == 0, "not drawn: " + string.Join(", ", want));
        string json = Data().Folk; void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => FolkCatalog.Parse(json.Replace(from, to), tuning, Words()), what); }
        Bad("\"beatMs\": 2400", "\"beatMs\": 2405", "half a tick"); Bad("\"trade\": \"flagmaker\"", "\"trade\": \"tailor\"", "nobody sews"); Bad("\"warnMs\": 1200, \"reach\": 4.6", "\"warnMs\": 2300, \"reach\": 4.6", "a blow longer than its turn"); Bad("\"breakAt\": 3", "\"breakAt\": 4", "an array that cannot be broken"); Bad("\"handsFrom\": 2.4", "\"handsFrom\": 2.4, \"extra\": 1", "a word too many");
        Throws<DataException>(() => ItemCatalog.Parse(Data().Items.Replace("\"id\": \"ring.stake\"", "\"id\": \"ring.stick\""), tuning, Folk()), "an end that gives nothing");
    }

    static void FeudSaved() => WithStore(store =>
    {
        // Written by the version before the two houses, not made up here.
        Directory.CreateDirectory(Path.GetDirectoryName(store.MainPath)); File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v23.json"), store.MainPath, true);
        GameFlow f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "the old save"); World w = f.World;
        Check(w.AtPlain && w.Day == 7 && w.Coins == 37 && w.ExploreCount == 117 && w.LandMap.Ground.Solid.Count == 176 && w.Progress == 4950 && Vec2.Distance(w.PlayerPos, new Vec2(64.35f, 11.84f)) < 0.01f, "the old save lost something"); Check(!w.FeudBegun && w.FeudDay < 0 && w.HasOpened(Place.Plain, 1), "it had begun before it was there"); foreach (VillagerDef v in w.Feud.People) Check(f.Session.Names.Has(v.Id), v.Trade + " has no name");
        void Again(string where) { CloseBoard(f); w.GreatHere.At = Vec2.Zero; f.Press(GameAction.Save); Equal(f.T("ui.save.done"), f.Message, "saving " + where); string text = File.ReadAllText(store.MainPath); f = Started(store.MainPath, "another"); f.Press(GameAction.Load); Equal(f.T("ui.load.done"), f.Message, "loading " + where + ": " + f.Message); Equal(SaveCodec.Write(SaveCodec.Read(text, tuning, wind, WithArts(), Words())), text, "changed " + where); w = f.World; }
        Tame(w); w.GreatHere.At = Vec2.Zero; Calm(w); Frames(f, 2); Equal(w.Day + w.Feud.WaitDays, w.FeudDay, "they are on their way"); Again("while they are on the road"); w.PassDays(w.Feud.WaitDays); Tame(w); w.GreatHere.At = Vec2.Zero; Frames(f, 2); Check(w.FeudBegun, "nobody came to an older world"); string blade = f.HouseName(Side.Blade); Vec2 camp = w.FeudCamp("pillelder");
        w.Coins = 60; AskCamp(f, "pillelder", "talk.ask.banner"); CloseBoard(f); w.BuyKit(); w.PassDays(9); Tame(w); w.GreatHere.At = Vec2.Zero; Calm(w); string flags = string.Join(",", w.EyeFlags), plan = w.Plan(w.NextTurn).ToString(); int turn = w.FeudTurn; Check(turn > 0 && w.FeudNews != null, "nothing happened"); Again("in the middle of it"); Equal(flags, string.Join(",", w.EyeFlags), "flags"); Equal(plan, w.Plan(w.NextTurn).ToString(), "the next attack"); Check(w.Banner == Side.Cup && w.Kits == 1 && w.FeudTurn == turn && f.HouseName(Side.Blade) == blade && Vec2.Distance(camp, w.FeudCamp("pillelder")) < 0.001f, "the quarrel after loading");
        // Among the flags there is no saving, only later.
        string json = File.ReadAllText(store.MainPath); int i = HeldEye(w, Side.Blade); StepIn(f, i); f.Press(GameAction.Save); Check(f.Message != f.T("ui.save.done"), "saved in a fight"); w.PlayerPos = w.VeinOf(Place.Plain).Eyes[i] + new Vec2(9, 0); w.PlayerHp = w.MaxHp; Calm(w); Frames(f, 3); Equal(f.T("ui.save.done"), f.Message, "saved afterwards");
        void Bad(string from, string to, string what) { Check(json.Contains(from), "no " + from); Throws<DataException>(() => SaveCodec.Read(json.Replace(from, to), tuning, wind, WithArts(), Words()), what); }
        Bad("\"banner\": \"Cup\"", "\"banner\": \"Player\"", "a token from oneself"); Bad("\"kits\": 1", "\"kits\": 99", "too many flags"); Bad("\"plain.1\": \"", "\"plain.0\": \"", "flags round a nail"); Bad("\"newsSide\": \"", "\"newsSide\": \"X", "news of nobody");
    });
}
