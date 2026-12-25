using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao.Core;

static partial class CoreTests
{
    const string Fisher = "npc.ben_tro.fisher", Herbalist = "npc.ben_tro.herbalist", Porter = "npc.ben_tro.porter", Healer = "npc.ben_tro.diep_tao", Sibling = World.DuelistId + ".sibling";

    static FolkCatalog Folk() => FolkCatalog.Parse(Data().Folk, tuning, Words());
    static World Peopled(World w) { w.Settle(Folk().Villagers); return w; }
    static Villager Who(World w, string id) => w.Villagers.Find(v => v.Def.Id == id);

    static void FolkDoNotTouchTheFight()
    {
        World bare = Placed(new Vec2(4.6f, 7), new Vec2(9, 6.5f)), full = Peopled(Placed(new Vec2(4.6f, 7), new Vec2(9, 6.5f)));
        Equal(Log(Run(bare, 15000, Scripted)), Log(Run(full, 15000, Scripted)), "hit log");
        Check(bare.PlayerPos.Equals(full.PlayerPos) && bare.DuelistPos.Equals(full.DuelistPos), "somebody was pushed");
    }

    static void FolkStepAside()
    {
        World w = Peopled(New());
        Run(w, 2000, x => new PlayerInput { AimPoint = tuning.Lamp });
        Check(w.Villagers.Count == 4 && w.Villagers.All(v => v.AtWork), "left work for no reason");
        RunUntil(w, x => x.Duelist != DuelistState.Idle, x => Aim(x, Command.None, new Vec2(1, 0)));
        Run(w, 3000, x => Aim(x));
        Check(w.Villagers.All(v => Vec2.Distance(v.Position, v.Def.Shelter) < 0.05f), "still in the way");
        RunUntil(w, x => !x.DuelistAlive, Hunt);
        Run(w, 4000, Idle);
        Check(w.Villagers.All(v => v.AtWork), "never went back");
    }

    static void FolkWitness()
    {
        // The same killing in three places. Who can tell what depends on where they stood.
        string Told(Vec2 player, Vec2 duelist)
        {
            World w = Peopled(Placed(player, duelist, t => t.DuelistSpeed = 0));
            RunUntil(w, x => !x.DuelistAlive, Slasher);
            foreach (NpcMemory m in w.Villagers.SelectMany(v => v.Memories))
                Check(m.Source == "saw" ? m.SubjectId == World.PlayerId : m.SubjectId == null, "named someone nobody saw");
            return string.Join(" ", w.Villagers.Select(v => TalkLines.Key(v.Def.Trade, v.Memories)));
        }
        string west = Told(new Vec2(3, 5), new Vec2(4.3f, 5)), east = Told(new Vec2(14, 6.5f), new Vec2(15.3f, 6.5f)), south = Told(new Vec2(16, 0.5f), new Vec2(17.3f, 0.5f));
        Equal("talk.fisher.saw_kill talk.herbalist.heard_fight talk.porter.saw_kill talk.healer.heard_fight", west, "by the west wall");
        Equal("talk.fisher.heard_fight talk.herbalist.saw_kill talk.porter.waiting talk.healer.saw_kill", east, "by the east lantern");
        Equal("talk.fisher.waiting talk.herbalist.saw_kill talk.porter.waiting talk.healer.saw_kill", south, "in the far corner");
    }

    /// <summary>Walks somewhere through the real flow, or fails.</summary>
    static void Walk(GameFlow f, Vec2 to)
    {
        f.Autopilot = w => new PlayerInput { AimPoint = to, Move = Vec2.Distance(w.PlayerPos, to) < 0.1f ? Vec2.Zero : (to - w.PlayerPos) * 4 };
        for (int i = 0; i < 3600; i++) { Frames(f, 1); if (Vec2.Distance(f.World.PlayerPos, to) < 0.15f) return; }
        throw new CheckFailed("could not walk to " + to + ", stuck at " + f.World.PlayerPos);
    }

    static string Ask(GameFlow f, string who)
    {
        Vec2 at = who == World.FerrymanId ? tuning.FerrymanSpot : who == World.DuelistId ? f.World.DuelistPos : f.World.PersonOf(who).Position;
        Walk(f, at + new Vec2(-0.3f, -0.9f));
        Equal(who, f.World.TalkPartner, "who would answer");
        f.Press(GameAction.Interact);
        Equal(GameScreen.Talk, f.Screen, "talk with " + who);
        string line = f.TalkLine;
        Check(!line.Contains("{") && !line.Contains("["), "unfinished line: " + line);
        f.Press(GameAction.Interact);
        return line;
    }

    static void MakePeace(GameFlow f)
    {
        f.Autopilot = w => new PlayerInput
        {
            AimPoint = tuning.Lamp,
            Move = w.Action == PlayerAction.TendLamp || Vec2.Distance(w.PlayerPos, tuning.Lamp) < 1.2f ? Vec2.Zero : tuning.Lamp - w.PlayerPos,
            Press = w.Duelist == DuelistState.Peace ? Command.None : w.CanTendLamp ? Command.Tend : w.LampLit ? Command.Skill : Command.None
        };
        for (int i = 0; i < 3600 && f.World.Duelist != DuelistState.Peace; i++) Frames(f, 1);
        Equal(DuelistState.Peace, f.World.Duelist, "peace");
        f.Autopilot = Idle;
        Frames(f, 240);
    }

    static void FolkNames()
    {
        var f = new GameFlow(Data(), "no-such-folder/slot.json", "w1");
        f.Press(GameAction.Back);
        NameBook b = f.Session.Names;
        Equal("Lục Nghi", f.LabelOf(World.FerrymanId), "the one the player came for");
        Equal("phu khuân vác", f.LabelOf(Porter), "a stranger");
        Equal("Kẻ chặn bến", f.TitleOf(World.DuelistId), "the man in the way");
        string porter = b.Of(Porter).BirthName;
        Check(Ask(f, Porter).Contains(porter) && f.LabelOf(Porter) == porter, "asked, but still a stranger");
        Equal(f.T("talk.porter.waiting"), Ask(f, Porter), "introduces himself every time");
        Equal("người vá lưới", f.LabelOf(Fisher), "learned a name nobody said");

        MakePeace(f);
        string words = Ask(f, World.DuelistId), him = b.Of(World.DuelistId).BirthName, kin = b.Of(Sibling).BirthName;
        Check(words.Contains(him) && words.Contains(kin), words);
        Check(him != kin && him.Split(' ')[0] == kin.Split(' ')[0] && him.Split(' ')[1] == kin.Split(' ')[1], him + " and " + kin + " do not sound like one family");
        Equal(him + ", kẻ chặn bến", f.TitleOf(World.DuelistId), "title after talking");
        Check(Ask(f, Herbalist).Contains(b.Of(Herbalist).BirthName), "the herbalist would not say");

        // A blow from behind in plain sight: the same people keep their names to themselves.
        f.Restart();
        Equal(porter, f.Session.Names.Of(Porter).BirthName, "a retry moved other people in");
        Equal("phu khuân vác", f.LabelOf(Porter), "a retry remembers what was never said");
        MakePeace(f);
        Check(f.World.Villagers.All(v => v.Memories.Single().Kind == "saw_peace"), "somebody missed two men standing at a lamp");
        f.Autopilot = Hunt;
        for (int i = 0; i < 3600 && f.World.DuelistAlive; i++) Frames(f, 1);
        Check(f.World.Villagers.All(v => TalkLines.Key("x", v.Memories) == "talk.x.saw_struck_unready"), "somebody missed a blow from behind in plain sight");
        Frames(f, 240);
        string secret = f.Session.Names.Of(Herbalist).BirthName;
        Check(!Ask(f, Herbalist).Contains(secret) && f.LabelOf(Herbalist) == "người hái thuốc", "gave a name to someone who stabs backs");
        Check(Ask(f, World.FerrymanId).Contains(him), "Luc Nghi does not name the dead");

        var other = new GameFlow(Data(), "no-such-folder/slot.json", "w2");
        Check(new[] { Fisher, Herbalist, Porter, World.DuelistId }.Count(id => other.Session.Names.Of(id).BirthName == b.Of(id).BirthName) <= 1, "another world has the same people");
        Equal("Lục Nghi", other.LabelOf(World.FerrymanId), "the author's name in another world");
    }

    static void FolkSaved() => WithStore(store =>
    {
        var f = new GameFlow(Data(), store.MainPath, "w1");
        f.Press(GameAction.Back);
        Ask(f, Porter);
        MakePeace(f);
        Ask(f, World.DuelistId);
        f.Press(GameAction.Save);
        var g = new GameFlow(Data(), store.MainPath, "w2");
        g.Press(GameAction.Load);
        Equal(GameScreen.Play, g.Screen, "loaded");
        foreach (string id in new[] { Porter, Fisher, World.DuelistId, Sibling }) Equal(f.Session.Names.Of(id).BirthName, g.Session.Names.Of(id).BirthName, id);
        Equal(f.LabelOf(Porter), g.LabelOf(Porter), "a name the player had learned");
        Equal("người vá lưới", g.LabelOf(Fisher), "a name the player had not learned");
        foreach (Villager v in f.World.Villagers)
            Equal(string.Join(",", v.Memories.Select(m => m.Id + m.Kind)), string.Join(",", Who(g.World, v.Def.Id).Memories.Select(m => m.Id + m.Kind)), "memories of " + v.Def.Id);
        Check(g.World.Villagers.Sum(v => v.Memories.Count) > 0, "nobody saw the peace");

        // A save from before Diep Tao arrived: she is there under her own name, and nobody else is renamed.
        var before = (Dictionary<string, object>)Json.Parse(File.ReadAllText(store.MainPath));
        ((List<object>)before["villagers"]).RemoveAll(o => (string)((Dictionary<string, object>)o)["id"] == Healer);
        ((List<object>)((Dictionary<string, object>)before["names"])["people"]).RemoveAll(o => (string)((Dictionary<string, object>)o)["id"] == Healer);
        File.WriteAllText(store.MainPath, Json.Write(before));
        g = new GameFlow(Data(), store.MainPath, "w4");
        g.Press(GameAction.Load);
        Equal("Diệp Tảo", g.Session.Names.Of(Healer).BirthName, "a newcomer in an old save");
        Equal("dược sư", g.LabelOf(Healer), "a newcomer nobody has met");
        Equal(f.Session.Names.Of(Porter).BirthName, g.Session.Names.Of(Porter).BirthName, "an old hand after a newcomer");

        // A save from before the landing had people opens, and the people are there.
        var map = (Dictionary<string, object>)Json.Parse(File.ReadAllText(store.MainPath));
        map["schema"] = 2.0; Bodiless(map);
        map.Remove("villagers");
        map.Remove("names");
        map.Remove("search");
        map.Remove("paths");
        map.Remove("origin");
        map.Remove("cultivation");
        map.Remove("bar"); map.Remove("wilds"); map.Remove("seclusion");
        File.WriteAllText(store.MainPath, Json.Write(map));
        g = new GameFlow(Data(), store.MainPath, "w3");
        g.Press(GameAction.Load);
        Check(g.World.Villagers.Count == 4 && g.World.Duelist == DuelistState.Peace && g.LabelOf(World.FerrymanId) == "Lục Nghi", "old save");
        Check(Ask(g, Porter).Length > 0, "old save, first talk");
    });
}
