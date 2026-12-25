using System;
using VanDao;
using VanDao.Core;

/// <summary>The body that everybody is drawn with. A picture can still look wrong with these passing; a limb cannot come apart.</summary>
static partial class CoreTests
{
    static void LimbsStayWhole()
    {
        Look[] cast = { Wardrobe.Self(false, false), Wardrobe.Duelist, Wardrobe.Ferryman, Wardrobe.Of("fisher").Look, Wardrobe.Of("herbalist").Look, Wardrobe.Of("porter").Look, Wardrobe.Of("healer").Look, Wardrobe.Of("abbot").Look, Wardrobe.Of("novice").Look, Wardrobe.Of("wanderer").Look, Wardrobe.Of("collier").Look, Wardrobe.Of("seeker").Look };
        System.Threading.Tasks.Parallel.ForEach(cast, look =>
        {
            foreach (Facing f in new[] { Facing.Front, Facing.Back, Facing.Left, Facing.Right })
                for (int act = 0; act < 4; act++)
                {
                    var puppet = new Puppet();
                    for (int i = 0; i < 160; i++)
                    {
                        float t = i / 60f, aim = i * 0.13f;
                        var p = new Pose { Facing = f, Time = t, HasBlade = act != 3, Moving = act == 1, Stride = t * 17, Tending = act == 3 };
                        Swing.Pose(ref p, aim, act == 2 && i % 60 < 20 ? i % 60 / 20f : -1, act == 2 && i % 60 >= 20 ? (i % 60 - 20) / 9f : -1);
                        puppet.Solve(p, look, act == 1 ? t * 4 : 0);
                        foreach (Slot s in new[] { Slot.ArmL, Slot.ArmR, Slot.LegL, Slot.LegR, Slot.Skirt, Slot.HairLong, Slot.Tail })
                        {
                            Vec2 last = puppet.Bend(s, 0, -4);
                            for (int y = -3; y <= 39; y++)
                            {
                                Vec2 at = puppet.Bend(s, 0, y);
                                float gap = Vec2.Distance(at, last);
                                Check(at.IsFinite && gap < 1.6f, "torn " + s + " of " + look.Body + " facing " + f + ": " + gap);
                                last = at;
                            }
                        }
                        foreach ((Slot limb, Slot end, float length) in new[] { (Slot.ArmL, Slot.HandL, Puppet.Upper + Puppet.Fore), (Slot.ArmR, Slot.HandR, Puppet.Upper + Puppet.Fore), (Slot.LegL, Slot.BootL, Puppet.Thigh + Puppet.Shin), (Slot.LegR, Slot.BootR, Puppet.Thigh + Puppet.Shin) })
                            Check(Vec2.Distance(puppet.Bend(limb, 0, length), new Vec2(puppet.At[(int)end].X, puppet.At[(int)end].Y)) < 0.05f, end + " came off " + limb);
                    }
                }
        });
    }

    static void ClothFollowsTheRun()
    {
        float Tip(float speed, Facing f)
        {
            var puppet = new Puppet();
            for (int i = 0; i < 120; i++) puppet.Solve(new Pose { Facing = f, Time = i / 60f, Moving = speed != 0, Stride = i * 0.28f }, Wardrobe.Self(false, false), i / 60f * speed);
            return puppet.Bend(Slot.HairLong, 0, 55).X - puppet.Bend(Slot.HairLong, 0, 0).X;
        }
        Check(Tip(4, Facing.Right) < -12 && Tip(-4, Facing.Left) > 12, "hair does not stream behind");
        Check(Math.Abs(Tip(0, Facing.Front)) < 6, "hair blows with nobody moving");
    }

    static void SwingComesFromAbove()
    {
        foreach ((Facing f, float aim) in new[] { (Facing.Right, 0f), (Facing.Left, (float)Math.PI), (Facing.Left, -(float)Math.PI) })
        {
            var p = new Pose { Facing = f };
            Swing.Pose(ref p, aim, 1, -1);
            Check(Math.Sin(p.BladeAngle) > 0.8, "not raised facing " + f);
            var q = new Pose { Facing = f };
            Swing.Pose(ref q, aim, -1, 0);
            Check(Math.Cos(p.BladeAngle - q.BladeAngle) > 0.999, "blade jumps at release facing " + f);
        }
    }
}
