using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao.Core;

static partial class CoreTests
{
    static GameFlow Started(string save = "no-such-folder/slot.json", string seed = "w1") { var f = new GameFlow(Data(), save, seed); f.Press(GameAction.Back); return f; }
    static bool Has(List<NpcMemory> all, string kind) => World.Remembers(all, kind);

    /// <summary>Opens a talk and picks an answer by its text, the way a player reads it.</summary>
    static string Pick(GameFlow f, string who, string option)
    {
        Vec2 at = who == World.FerrymanId ? tuning.FerrymanSpot : who == World.DuelistId ? f.World.DuelistPos : f.World.PersonOf(who).Position;
        Walk(f, at + new Vec2(at.X < 1 ? 0.6f : -0.3f, at.Y > 1.2f ? -0.9f : 0.7f));
        f.Autopilot = Idle;
        Equal(who, f.World.TalkPartner, "who would answer");
        f.Press(GameAction.Interact);
        int n = f.TalkOptions.ToList().FindIndex(o => o.Text == f.T(option));
        Check(n >= 0 && n < 6, option + " was not offered, only: " + string.Join(" / ", f.TalkOptions.Select(o => o.Text)));
        f.Press(GameAction.Choice1 + n);
        Check(!f.TalkLine.Contains("{") && !f.TalkLine.Contains("["), "unfinished line: " + f.TalkLine);
        string line = f.TalkLine;
        if (f.Screen == GameScreen.Talk) f.Press(GameAction.Interact);
        Equal(GameScreen.Play, f.Screen, "after the talk");
        return line;
    }

    static void KillHim(GameFlow f)
    {
        f.Autopilot = Hunt;
        for (int i = 0; i < 6000 && f.World.DuelistAlive; i++) { Check(f.World.PlayerAlive, "the test lost its fight"); Frames(f, 1); }
        Check(!f.World.DuelistAlive, "he is still standing");
        f.Autopilot = Idle;
        Frames(f, 300);
    }

    static void ToReeds(GameFlow f, string clue = Fisher)
    {
        Pick(f, clue, "talk.ask.night");
        Pick(f, World.FerrymanId, "talk.ask.reeds");
        Equal(Place.Reeds, f.World.Place, "place");
    }

    static void CallHer(GameFlow f)
    {
        for (int tries = 0; tries < 12 && f.World.Sister != SisterState.Met; tries++)
        {
            Vec2 she = f.World.SisterBody.Position, me = f.World.PlayerPos;
            if (Vec2.Distance(she, me) > 6) Walk(f, she + (me - she).NormalizedOr(new Vec2(1, 0)) * 5);
            f.Autopilot = null;
            f.Press(GameAction.Interact);
            Frames(f, 300);
        }
        Equal(SisterState.Met, f.World.Sister, "she never came");
    }

    static void ReedsSearch()
    {
        World Reeds(Vec2 at)
        {
            World w = New();
            w.Settle(Folk());
            w.Duelist = DuelistState.Peace;
            w.AcceptSearch();
            w.HearClue("fisher");
            w.Travel();
            w.PlayerPos = at;
            return w;
        }
        PlayerInput Raise(World w) => new PlayerInput { AimPoint = w.PlayerPos + new Vec2(1, 0), Press = w.Action == PlayerAction.None ? Command.Tend : Command.None };

        World far = Reeds(new Vec2(3, 2));
        var log = RunUntil(far, w => w.Events.Any(e => e.Kind == EventKind.LampRaised), Raise);
        Equal("east", log.Single(e => e.Kind == EventKind.ReedsStirred).Tag, "where the reeds moved");
        Equal(SisterState.Hiding, far.Sister, "came from the other end of the flat");

        World near = Reeds(new Vec2(10.5f, 2));
        RunUntil(near, w => w.Sister == SisterState.Met, Raise);
        Check(Has(near.SisterBody.Memories, "came_to_lamp") && near.SisterFlights == 0, "called, not chased");
        Run(near, 2000, Idle);
        Equal(World.SisterId, near.TalkPartner, "who would answer");

        World chase = Reeds(new Vec2(10.5f, 2));
        PlayerInput After(World w) => new PlayerInput { AimPoint = w.SisterBody.Position, Move = (w.SisterBody.Position - w.PlayerPos).NormalizedOr(Vec2.Zero) };
        log = RunUntil(chase, w => w.Sister == SisterState.Met, After, 60000);
        Equal(3, Count(log, EventKind.SisterFled), "flights");
        Check(Has(chase.SisterBody.Memories, "was_chased"), "forgot being chased");

        World sword = Reeds(new Vec2(10.5f, 2));
        Run(sword, 100, w => Aim(w));
        Equal(SisterState.Hiding, sword.Sister, "ran from someone standing five steps away");
        Run(sword, 200, w => new PlayerInput { AimPoint = new Vec2(0, 0), Press = Command.Slash });
        Equal(1, sword.SisterFlights, "did not mind a drawn sword");

        // The lamp, the duelist and his body are at the landing, whatever stands at the same spot here.
        World empty = Reeds(new Vec2(tuning.Lamp.X - 0.8f, tuning.Lamp.Y));
        empty.DuelistPos = tuning.Lamp;
        log = Run(empty, 3000, w => new PlayerInput { AimPoint = tuning.Lamp, Press = w.TimeMs % 1000 < 500 ? Command.Slash : Command.Skill });
        Check(empty.LampLit && empty.DuelistHp == tuning.DuelistMaxHp && Count(log, EventKind.DuelistCaughtBlow) == 0, "hit something on the other side of the river");
    }

    static void SearchBringsHerHome()
    {
        GameFlow f = Started();
        Equal(null, f.ErrandLine, "an errand nobody asked for");
        MakePeace(f);
        Walk(f, new Vec2(3, 6));
        Check(!f.World.CanTravel, "rowed out for no reason");
        string given = Pick(f, World.DuelistId, "talk.ask.accept");
        Check(f.World.HasStrip && given.Contains(f.Session.Names.Of(World.SisterId).BirthName), given);
        Equal(f.T("ui.errand.ask"), f.ErrandLine, "errand");
        Pick(f, World.FerrymanId, "talk.ask.night");
        Check(!f.World.CanTravel, "Luc Nghi knew the place after all");
        f.Press(GameAction.Retry);
        Check(f.World.HasStrip, "one key threw the errand away");
        ToReeds(f, Healer);
        CallHer(f);
        Pick(f, World.SisterId, "talk.ask.asked_home");
        Equal(SisterState.Following, f.World.Sister, "she stayed");
        Pick(f, World.FerrymanId, "talk.ask.landing");
        Check(f.World.AtLanding && f.World.Sister == SisterState.Home && f.ErrandLine == null, "not home");
        Equal(f.T("talk.duelist.home"), Ask(f, World.DuelistId), "his words");
        Equal(f.T("talk.sister.home"), Ask(f, World.SisterId), "her words");
        Equal(f.T("talk.luc_nghi.saw_return"), Ask(f, World.FerrymanId), "the ferryman's words");

        // She is there to see what happens next.
        KillHim(f);
        Equal(f.T("talk.sister.saw_kill"), Ask(f, World.SisterId), "she looked away");
    }

    static void SearchChased()
    {
        GameFlow f = Started();
        MakePeace(f);
        Pick(f, World.DuelistId, "talk.ask.accept");
        ToReeds(f);
        f.Autopilot = w => new PlayerInput { AimPoint = w.SisterBody.Position, Move = w.Sister == SisterState.Met ? Vec2.Zero : (w.SisterBody.Position - w.PlayerPos).NormalizedOr(Vec2.Zero) };
        for (int i = 0; i < 3600 && f.World.Sister != SisterState.Met; i++) Frames(f, 1);
        Equal(f.T("talk.sister.refused"), Pick(f, World.SisterId, "talk.ask.asked_home"), "she trusted someone who ran her down");
        Equal(SisterState.Met, f.World.Sister, "state");
        Pick(f, World.SisterId, "talk.ask.promised_silence");
        Pick(f, World.FerrymanId, "talk.ask.landing");
        Check(f.World.Sister == SisterState.Met && f.ErrandLine.StartsWith(f.T("ui.errand.report")), "errand: " + f.ErrandLine);
        Equal(f.T("talk.duelist.not_found"), Pick(f, World.DuelistId, "talk.ask.not_found"), "the lie");
        Equal(null, f.ErrandLine, "errand after the answer");
        Equal(f.T("talk.duelist.truth"), Pick(f, World.DuelistId, "talk.ask.truth"), "second thoughts");
        Equal(f.T("talk.ask.lessons"), string.Join(" ", f.TalkOptions.Select(o => o.Text)), "still something to answer");
    }

    static void SearchLieFound()
    {
        GameFlow f = Started();
        KillHim(f);
        Check(!f.World.HasStrip, "had the strip already");
        Walk(f, f.World.DuelistPos + new Vec2(-0.8f, 0));
        f.Press(GameAction.Interact);
        if (f.Screen == GameScreen.Talk) throw new CheckFailed("somebody stood on the body");
        Check(f.World.HasStrip && f.Message.Contains(f.Session.Names.Of(World.SisterId).BirthName) && !f.Message.Contains("{"), f.Message);
        ToReeds(f);
        CallHer(f);
        World w = f.World;
        w.TellSister("lied_death");
        Equal(SisterState.Following, w.Sister, "she did not come");
        bool seen = w.FerrymanMemories.Concat(w.Villagers.SelectMany(v => v.Memories)).Any(m => m.Kind == "saw_kill");
        Pick(f, World.FerrymanId, "talk.ask.landing");
        Check(seen, "nobody saw a killing in the middle of the landing");
        Equal(f.T("talk.sister.found_out"), Ask(f, World.SisterId), "the lie held");
        Check(w.SisterBody.Memories.Single(m => m.Kind == "found_out").Source.StartsWith("told.npc."), "she knows without having been told");

        // The same lie when people only heard something.
        World quiet = New();
        quiet.Settle(Folk());
        quiet.DuelistHp = 0;
        quiet.Duelist = DuelistState.Dead;
        quiet.PlayerPos = quiet.DuelistPos;
        foreach (Villager v in quiet.Villagers) v.Memories.Add(new NpcMemory { Id = "m." + v.Def.Id, Kind = "heard_fight", Source = "heard" });
        quiet.TakeStrip();
        quiet.HearClue("healer");
        quiet.Travel();
        quiet.Sister = SisterState.Met;
        quiet.TellSister("lied_death");
        quiet.Travel();
        Check(quiet.Sister == SisterState.Home && !Has(quiet.SisterBody.Memories, "found_out"), "a sound gave the player away");

        World honest = New();
        honest.Settle(Folk());
        honest.Duelist = DuelistState.Dead;
        honest.HasStrip = true;
        honest.HearClue("fisher");
        honest.Travel();
        honest.Sister = SisterState.Met;
        honest.TellSister("confessed");
        honest.TellSister("lied_death");
        Equal(SisterState.Leaving, honest.Sister, "a confession taken back");
        honest.Travel();
        Check(honest.Sister == SisterState.Gone && !honest.SisterInSight, "she is still around");
    }

    static void SearchNeverStuck()
    {
        GameFlow f = Started();
        MakePeace(f);
        Pick(f, World.DuelistId, "talk.ask.accept");
        KillHim(f);
        Check(f.World.Villagers.All(v => Has(v.Memories, "saw_struck_unready")), "this was meant to be seen");
        foreach (string who in new[] { Fisher, Herbalist, Porter, Healer })
            Check(Pick(f, who, "talk.ask.night").StartsWith(f.T("talk.night.cold")), who + " is friendly");
        ToReeds(f, Healer);
        CallHer(f);
        Pick(f, World.SisterId, "talk.ask.confessed");
        Pick(f, World.FerrymanId, "talk.ask.landing");
        Equal(SisterState.Gone, f.World.Sister, "she came along");
        Equal(null, f.ErrandLine, "errand");
    }

    static void SearchSaved() => WithStore(store =>
    {
        GameFlow f = Started(store.MainPath);
        void Again(string when)
        {
            f.Autopilot = Idle;
            f.Press(GameAction.Save);
            Equal(f.T("ui.save.done"), f.Message, when);
            var g = new GameFlow(Data(), store.MainPath, "w2");
            g.Press(GameAction.Load);
            Equal(SaveCodec.Write(f.Session), SaveCodec.Write(g.Session), when);
            Equal(f.ErrandLine, g.ErrandLine, when + ", errand");
            f = g;
        }
        MakePeace(f);
        Pick(f, World.DuelistId, "talk.ask.accept");
        Again("with the strip");
        ToReeds(f);
        Again("in the reeds");
        CallHer(f);
        Again("face to face");
        Pick(f, World.SisterId, "talk.ask.asked_home");
        Again("ready to go");
        Pick(f, World.FerrymanId, "talk.ask.landing");
        Again("home");
        Equal(f.T("talk.duelist.home"), Ask(f, World.DuelistId), "his words after a load");

        f.Press(GameAction.Save);
        var map = (Dictionary<string, object>)Json.Parse(File.ReadAllText(store.MainPath));
        map["schema"] = 3.0; Bodiless(map);
        map.Remove("search");
        map.Remove("paths");
        map.Remove("origin");
        map.Remove("cultivation");
        map.Remove("bar"); map.Remove("wilds"); map.Remove("seclusion");
        File.WriteAllText(store.MainPath, Json.Write(map));
        var old = new GameFlow(Data(), store.MainPath, "w3");
        old.Press(GameAction.Load);
        Check(old.World.Duelist == DuelistState.Peace && !old.World.HasStrip && old.World.SisterBody != null, "a save from before the search");
        Pick(old, World.DuelistId, "talk.ask.accept");

        var broken = (Dictionary<string, object>)Json.Parse(SaveCodec.Write(f.Session));
        ((Dictionary<string, object>)((Dictionary<string, object>)broken["search"])["sister"])["state"] = "Flying";
        Throws<DataException>(() => SaveCodec.Read(Json.Write(broken), tuning, wind, Folk(), Words()), "an unknown state");
    });
}
