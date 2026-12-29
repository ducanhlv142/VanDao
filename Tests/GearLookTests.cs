using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using VanDao;
using VanDao.Core;

static partial class CoreTests
{
    static Look LookOf(GameFlow f) => Wardrobe.Player(f.Catalog, f.Session.Appearance, f.World);

    static string Painted(Look k, float scale)
    {
        var painter = new FigurePainter(scale);
        var puppet = new Puppet();
        string all = "";
        foreach (Facing facing in Enum.GetValues(typeof(Facing)))
            for (int turn = 0; turn < 8; turn++)
            {
                var p = new Pose { Facing = facing, Time = 1, HasBlade = true, BladeAngle = turn == 0 ? Puppet.RestAngle(facing) : turn * (float)Math.PI / 4, Reaching = turn > 0 };
                puppet.Snap();
                puppet.Solve(p, k, 0);
                painter.Paint(puppet, k, p, false);
                all += Ink(painter.Canvas); // fails when something is cut off
            }
        return all;
    }

    /// <summary>Everything that can be worn is seen on the body, on both sizes, and no two things look the same.</summary>
    static void GearIsSeen()
    {
        GameFlow f = Quiet();
        World w = f.World;
        Check(LookOf(f).Equals(Wardrobe.Player(f.Catalog, f.Session.Appearance)), "what everybody starts with hides the chosen clothes");
        var looks = new List<(string Id, Look Look)> { ("nothing", LookOf(f)) };
        foreach (ItemDef d in w.Goods.Items.Where(i => i.Slot != null && !w.Goods.Start.Contains(i.Id)))
        {
            Check(Gear.Shows(d.Id), "no picture on the body for " + d.Id);
            Item before = w.Worn(d.Slot.Value);
            Give(f, d.Id);
            Look k = LookOf(f);
            Check(Cast.Knows(k), "nobody can paint " + d.Id);
            looks.Add((d.Id, k));
            if (before != null) w.PutOn(before); else w.TakeOff(d.Slot.Value);
        }
        foreach (float scale in new[] { FigurePainter.PlayScale, FigurePainter.CloseScale })
        {
            var pictures = new string[looks.Count];
            System.Threading.Tasks.Parallel.For(0, looks.Count, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, i => pictures[i] = Painted(looks[i].Look, scale));
            var seen = new Dictionary<string, string>();
            for (int i = 0; i < looks.Count; i++)
            {
                Check(!seen.TryGetValue(pictures[i], out string twin), looks[i].Id + " looks like " + twin + " at " + scale);
                seen[pictures[i]] = looks[i].Id;
            }
        }
        foreach (string id in Gear.Weapons.Keys) // the longest arms with the longest things in them
        {
            Look tall = Wardrobe.Self("sex.male", "face.calm", "skin_tone.ivory", "hair.topknot", "build.tall", "outer.night");
            tall.Weapon = id;
            Painted(tall, FigurePainter.PlayScale);
        }
        foreach (string id in Gear.Weapons.Keys) Ink(FigurePainter.Flying(id));
        var all = new HashSet<string>(w.Goods.Items.Select(i => i.Id));
        foreach (string id in Gear.Robes.Keys.Concat(Gear.Heads).Concat(Gear.Hands.Keys).Concat(Gear.Belts.Keys).Concat(Gear.Feet.Keys).Concat(Gear.Rings.Keys).Concat(Gear.Charms).Concat(Gear.Weapons.Keys.Where(x => x.Contains('.')))) Check(all.Contains(id), "a picture of nothing: " + id);

        // One painter dresses and undresses the same person without anything staying behind.
        var one = new FigurePainter(FigurePainter.PlayScale);
        var body = new Puppet();
        string Now(Look k) { var p = new Pose { Facing = Facing.Front, Time = 1, HasBlade = true, BladeAngle = Puppet.RestAngle(Facing.Front) }; body.Snap(); body.Solve(p, k, 0); one.Paint(body, k, p, false); return Ink(one.Canvas); }
        string bare = Now(looks[0].Look);
        foreach (var (id, look) in looks) { Now(look); Equal(bare, Now(looks[0].Look), "left behind by " + id); }
    }

    static void GearCovered()
    {
        GameFlow f = Quiet();
        World w = f.World;
        AppearanceRecipe a = f.Session.Appearance;
        f.Press(GameAction.Inventory); f.Press(GameAction.SwapOutfit);
        Equal(GameScreen.Wardrobe, f.Screen, "the page of clothes");
        f.Press(GameAction.Choice4); f.Press(GameAction.Choice5);
        Check(!a.CoversRobe && !a.HidesHead, "nothing to hide yet");
        Whole(f.ShownLine(GearSlot.Robe));
        Give(f, "robe.eel"); Give(f, "head.diver");
        string body = f.BodyLine;
        Check(LookOf(f).Robe == "robe.eel" && LookOf(f).Head == "head.diver", "worn and not seen");
        string shown = f.ShownLine(GearSlot.Robe);
        Whole(shown);
        f.Press(GameAction.Choice4); f.Press(GameAction.Choice5);
        Check(LookOf(f).Robe == null && LookOf(f).Head == null && f.ShownLine(GearSlot.Robe) != shown, "still seen");
        Whole(f.ShownLine(GearSlot.Robe)); Whole(f.ShownLine(GearSlot.Head));
        Check(w.Worn(GearSlot.Robe).Def.Id == "robe.eel" && f.BodyLine == body, "hiding changed the body");
        f.Press(GameAction.Choice4);
        string coat = a.OuterId;
        f.Press(GameAction.Choice1);
        Check(a.OuterId != coat && LookOf(f).Robe == null, "a new coat nobody sees");
        w.TakeOff(GearSlot.Head);
        Equal(null, LookOf(f).Head, "taken off");
    }

    static void GearSaved() => WithStore(store =>
    {
        // Written by the version before gear was seen, not made up here.
        Directory.CreateDirectory(Path.GetDirectoryName(store.MainPath));
        File.Copy(Path.Combine(dataDir, "..", "..", "..", "Tests", "Fixtures", "save-v18.json"), store.MainPath, true);
        GameFlow f = Started(store.MainPath, "another");
        f.Press(GameAction.Load);
        Equal(f.T("ui.load.done"), f.Message, "the old save");
        Look k = LookOf(f);
        Check(k.Weapon == "weapon.harpoon" && !k.Scabbard && k.Robe == "robe.eel" && k.Head == "head.diver" && k.Feet == "feet.mud" && f.Session.Appearance.OuterId == "outer.night", "what the old save wears");
        f.Session.Appearance.CoversRobe = true;
        f.Press(GameAction.Save);
        Equal(f.T("ui.save.done"), f.Message, "saving");
        f = Started(store.MainPath, "another");
        f.Press(GameAction.Load);
        Check(f.Session.Appearance.CoversRobe && !f.Session.Appearance.HidesHead && LookOf(f).Robe == null && LookOf(f).Head == "head.diver", "what is hidden after loading");
    });
}
