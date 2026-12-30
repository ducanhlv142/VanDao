using System;
using System.Collections.Generic;
using VanDao.Core;

namespace VanDao
{
    /// <summary>The map of a wide land as somebody would draw it on the way: only what has been walked through is there. No UnityEngine, so it can be looked at without the game.</summary>
    public static class PlainPaper
    {
        /// <summary>Pixels to a unit.</summary>
        public const int PerUnit = 3;

        static readonly uint[] Slopes = { 0xFF6E8E62, 0xFF9AA078, 0xFFA4A8B0 };
        static readonly uint[] Fields = { 0xFF7FAE9E, 0xFFBFA36C, 0xFF7E98A0, 0xFF93A968, 0xFF9A7F62, 0xFFA9B866, 0xFFD2B45E };
        static readonly uint[] Blocks = { 0xFF9A9AA2, 0xFFB09A7C, 0xFF8EA06C, 0xFFA98470 };
        const uint Blank = 0xFF3A3340, BlankLine = 0xFF443C49, Inked = 0xFF33262E, Road = 0xFFE7D7AA, Red = 0xFFC23A34;

        /// <summary>Changes whenever the map would look different.</summary>
        public static int Key(World w)
        {
            int k = w.ExploreCount * 2 + (w.KnowsLairs ? 1 : 0);
            for (int i = 0; i < w.LandMap.Lairs.Count; i++) k = k * 3 + (w.IsLairEmpty(i) ? 1 : 0);
            foreach (LandmarkDef l in w.Land.Def.Landmarks) k = k * 3 + (w.HasSeen(l.Id) ? 2 : w.HasHeardOf(l.Id) ? 1 : 0);
            Place at = w.Land.Def.Place;
            bool under = at != Place.Sky && at != Place.Mount && at != Place.Nether; // neither the vein nor what grows by it is up there
            for (int i = 0; under && w.Veins != null && i < w.Veins.Eyes; i++) k = k * 3 + (w.HasOpened(at, i) ? 2 : w.HasFound(at, i) ? 1 : 0);
            if (under && w.Alchemy != null) { k = k * 2 + (w.HasFoundFurnace(at) ? 1 : 0); for (int i = 0; i < w.HerbsOf(at).Beds.Count; i++) k = k * 2 + (w.KnowsBed(at, i) ? 1 : 0); }
            if (w.AtPlain && w.Carting != null) k = k * 4096 + (w.CartHere && w.Heard.Contains("haul_seen") ? 1 + (int)(w.CartAlong / 1.5f) * 4 : 0) + (w.CampFound ? 2 : w.Heard.Contains("camp_trail") ? 1 : 0) * 1024;
            if (at == Place.Plain) k = k * 8 + (w.Heard.Contains("seen.updraft") ? 1 : 0) + (w.Heard.Contains("seen.stair") ? 2 : 0) + (w.Heard.Contains("seen.ford") ? 4 : 0);
            if (at == Place.Nether) for (int i = 0; i < w.Nether.Posts; i++) k = k * 2 + (w.IsPostLit(i) ? 1 : 0);
            if (under && w.FeudBegun) { k = k * 3 + 1; for (int i = 1; i < w.Veins.Eyes; i++) k = k * 4 + (w.HasFound(at, i) ? (int)w.FlagsAt(at, i) : 0); }
            if (w.GreatIn(at) != null) k = k * 32 + (w.GreatIn(at).Phase == GreatPhase.Down ? 31 : w.TracesRead(at) + 1);
            if (w.Insight != null) foreach (InsightPlace p in w.Insight.Places) if (p.Land == at) k = k * 5 + (w.HasFound(p) ? !w.KnowsArt(p.Command) ? 2 : w.IsRipe(p.Command) && w.BranchOf(p.Command) == 0 ? 3 : 4 : w.HasHeardOf(p) ? 1 : 0);
            if (w.Beasts != null) foreach (CompanionDef b in w.Beasts.Kinds) if (b.Land == at) k = k * 4 + (w.CompanionOf(b.Id) != null ? 3 : w.HasMet(b.Id) ? 2 : w.HasHeardOfBeast(b.Id) ? 1 : 0);
            k = k * 2 + (w.VeinPulled || w.VeinSeated ? 1 : 0);
            return (k * 2 + (w.InTown && w.KnowsRounds ? 1 : 0)) * 16 + (int)w.Land.Def.Place % 16;
        }

        public static PixelCanvas Paint(World w, IEnumerable<(string id, string name, Vec2 at, bool seen)> marks)
        {
            PlainMap m = w.LandMap; LandDef land = w.Land.Def; bool coast = land.Place == Place.Coast, town = land.Place == Place.Town, sky = land.Place == Place.Sky, mount = land.Place == Place.Mount, nether = land.Place == Place.Nether, bare = sky || mount || nether;
            var c = new PixelCanvas((int)(land.Width * PerUnit), (int)(land.Height * PerUnit));
            int X(float x) => (int)(x * PerUnit); int Y(float y) => c.H - 1 - (int)(y * PerUnit);
            void Known(int x, int y, uint ink) { if (x >= 0 && y >= 0 && x < c.W && y < c.H && w.Explored(new Vec2((x + 0.5f) / PerUnit, (c.H - y - 0.5f) / PerUnit))) c.Put(x, y, ink); }
            // The flats are drawn as they lie at low water: what is dry then, and what never is.
            if (coast)
                for (int y = 0; y < c.H; y++)
                    for (int x = 0; x < c.W; x++)
                    {
                        float h = CoastGround.Shown(m, w.Coast, (x + 0.5f) / PerUnit, (c.H - y - 0.5f) / PerUnit), low = w.Coast.LowWater;
                        bool wave = y % 4 == 0 && (x + y * 3) % 9 < 5;
                        Known(x, y, h > CoastGround.SandFrom ? wave ? 0xFFD3BE88 : 0xFFDFCB98 : h > low ? h > w.Coast.HighWater ? 0xFFB7A78A : wave ? 0xFF857B78 : 0xFF958A84 : h > low - w.Coast.Deep ? 0xFF8FC0BE : wave ? 0xFF5B8CA8 : 0xFF4B7A98);
                    }
            // White where there is nothing, and the islands with a dark rim under their near side. The streams are dotted in.
            if (sky)
            {
                for (int y = 0; y < c.H; y++)
                    for (int x = 0; x < c.W; x++)
                    {
                        var p = new Vec2((x + 0.5f) / PerUnit, (c.H - y - 0.5f) / PerUnit); float e = m.Sky.Edge(p);
                        bool curl = (x + y / 5 * 7) % 17 < 6 && y % 5 == 0;
                        Known(x, y, e > 0 ? m.Sky.Edge(p + new Vec2(0, 0.9f)) < 0 ? 0xFF6C6A8A : curl ? 0xFFFFFFFF : 0xFFC6D6EA : e > -0.35f ? Inked : m.Sky.IsleAt(p)?.Landmark == SkyDef.Root ? 0xFF9296AC : (x + y * 3) % 7 == 0 ? 0xFF6C9A70 : 0xFF82B07E);
                    }
                foreach (Vec2[] road in m.Roads)
                    for (int k = 1; k < road.Length; k++)
                    {
                        int steps = (int)(Vec2.Distance(road[k - 1], road[k]) * PerUnit);
                        for (int n = 0; n < steps; n++) { Vec2 p = road[k - 1] + (road[k] - road[k - 1]) * (n / (float)steps); if (n % 6 < 3 && m.Sky.Edge(p) > 0.4f) Known(X(p.X), Y(p.Y), 0xFF7C9CCB); }
                    }
            }
            foreach (PlainTile t in sky ? new List<PlainTile>() : coast ? CoastGround.Of(m, w.Coast) : town ? TownGround.Of(m, w.Town) : mount ? MountGround.Of(m, w.Mount) : nether ? NetherGround.Of(m, w.Nether) : PlainGround.Of(m, w.Plain))
            {
                if (coast) { if (t.Layer == CoastGround.Path) Known(X(t.At.X), Y(t.At.Y), Road); }
                else if (mount)
                {
                    int x0 = X(t.At.X), y1 = Y(t.At.Y), wide = (int)(PlainGround.FieldWide * PerUnit), high = (int)(PlainGround.FieldHigh * PerUnit);
                    if (t.Layer < MountGround.Floors) { uint face = Slopes[t.Layer], tuft = Ink.Mix(face, Inked, 0.16f); for (int y = 0; y < high; y++) for (int x = 0; x < wide; x++) Known(x0 + x, y1 - y, (x + y * 5) % 11 == 0 || (x * 3 + y) % 17 == 0 ? tuft : face); }
                    else if (t.Layer == MountGround.Step) for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) if (x * y == 0) Known(x0 + x, y1 + y, y == 1 ? 0xFFB8A88C : Road);
                }
                else if (nether)
                {
                    int x0 = X(t.At.X), y1 = Y(t.At.Y), wide = (int)(PlainGround.FieldWide * PerUnit), high = (int)(PlainGround.FieldHigh * PerUnit);
                    if (t.Layer == NetherGround.Floor) { for (int y = 0; y < high; y++) for (int x = 0; x < wide; x++) Known(x0 + x, y1 - y, (x + y * 5) % 13 == 0 ? 0xFF6E6C86 : (x * 3 + y * 2) % 19 == 0 ? 0xFF8E8CA6 : 0xFF7C7A94); }
                    else if (t.Layer == NetherGround.Wet) { for (int a = -4; a <= 4; a++) for (int b = -2; b <= 2; b++) if (a * a + b * b * 4 < 17) Known(x0 + a, y1 + b, (a + b * 3) % 7 == 0 ? 0xFFB8D0E0 : 0xFF3A4E70); }
                    else if (t.Layer == NetherGround.Path) for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) if (x * y == 0) Known(x0 + x, y1 + y, 0xFFDCD6D4);
                }
                else if (t.Layer == 0)
                {
                    uint face = (town ? Blocks : Fields)[t.Picture[t.Picture.Length - 1] - '0'], bund = Ink.Mix(face, Inked, 0.35f), row = Ink.Mix(face, Inked, 0.1f);
                    int x0 = X(t.At.X), y1 = Y(t.At.Y), wide = (int)(PlainGround.FieldWide * PerUnit), high = (int)(PlainGround.FieldHigh * PerUnit);
                    for (int y = 0; y < high; y++) for (int x = 0; x < wide; x++) Known(x0 + x, y1 - y, x == 0 || y == 0 ? bund : y % 3 == 0 && (x + y) % 4 != 0 ? row : face);
                }
                else if (t.Layer == 4) for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) if (x * y == 0) Known(X(t.At.X) + x, Y(t.At.Y) + y, Road);
            }
            for (int i = 0; i < m.Props.Count; i++)
            {
                Vec2 p = m.Ground.Solid[i].Position; int x = X(p.X), y = Y(p.Y); string k = m.Props[i];
                if (k == "nether_house" || k == "nether_tower" || k == "nether_stall" || k == "nether_stall2" || k == "mount_hall" || k == "mount_dorm" || k == "mount_library" || k == "mount_kitchen" || k == "mount_belltower" || k == "mount_shrine" || k == "plain_house" || k == "plain_inn" || k == "coast_house" || k == "town_house" || k == "town_shop" || k == "town_inn" || k == "town_watch" || k == "town_archive" || k == "town_copyhouse" || k == "town_lampshop" || k == "town_stage" || k == "sky_house" || k == "sky_letterhouse") { for (int a = -3; a <= 3; a++) for (int b = 0; b < 5; b++) if (Math.Abs(a) <= b + 1) Known(x + a, y - 4 + b, b < 3 ? Inked : 0xFFE4D6B4); }
                else if (k == "nether_tree") { foreach (var (a, b) in new[] { (0, 0), (0, -1), (0, -2), (-1, -3), (1, -3), (-2, -4), (2, -4) }) Known(x + a, y + b, Inked); }
                else if (k == "nether_dike") { for (int a = -5; a <= 5; a++) { Known(x + a, y, Inked); Known(x + a, y - 1, 0xFFA88C74); if (a % 2 == 0) Known(x + a, y - 2, Inked); } }
                else if (k == "mount_cliff") { for (int b = -5; b <= 1; b++) for (int a = -4; a <= 4; a++) Known(x + a, y + b, b == 1 || (a + i) % 5 == 0 && b > -4 ? Inked : b < -3 ? 0xFFB4B2C0 : 0xFF7E7A8E); }
                else if (k == "plain_pond" || k == "mount_spring") { for (int a = -4; a <= 4; a++) for (int b = -3; b <= 3; b++) if (a * a + b * b * 2 < 17) Known(x + a, y + b, 0xFF4F8296); }
                else if (k == "plain_tree" || k == "plain_bamboo" || k == "plain_palm" || k == "plain_banyan" || k == "coast_pine" || k == "coast_mangrove" || k == "mount_pine" || k == "mount_bamboo" || k == "sky_pine" || k == "town_tree") { uint leaf = k == "plain_bamboo" ? 0xFF55793F : 0xFF3F6A48; Known(x, y - 2, leaf); Known(x - 1, y - 1, leaf); Known(x, y - 1, leaf); Known(x + 1, y - 1, leaf); Known(x, y, Inked); }
            }
            // Ragged where the ink stops, and faint squares over what nobody has walked yet.
            for (int y = 0; y < c.H; y++)
                for (int x = 0; x < c.W; x++)
                    if (c.At(x, y) == 0) c.Put(x, y, (x + y) % 6 == 0 && y % 2 == 0 ? BlankLine : Blank);
                    else if ((x + y & 1) == 0 && (Bare(x - 1, y) || Bare(x + 1, y) || Bare(x, y - 1) || Bare(x, y + 1))) c.Put(x, y, Blank);
            bool Bare(int x, int y) => x >= 0 && y >= 0 && x < c.W && y < c.H && !w.Explored(new Vec2((x + 0.5f) / PerUnit, (c.H - y - 0.5f) / PerUnit));

            // The next mark of the one that is being followed, as a paw in red ink.
            if (w.Greats != null && w.GreatNext(land.Place) is Vec2 next)
            {
                int x = X(next.X), y = Y(next.Y);
                foreach (var (a, b) in new[] { (0, 0), (1, 0), (0, 1), (1, 1), (-2, -1), (-1, -3), (2, -3), (3, -1) }) c.Put(x + a, y + b, Red);
                if (w.KnowsDen(land.Place)) for (int i = 0; i < 24; i++) c.Put(x + (int)Math.Round(Math.Cos(i * Math.PI / 12) * 7), y + (int)Math.Round(Math.Sin(i * Math.PI / 12) * 7), Red);
            }
            if (w.KnowsLairs)
                for (int i = 0; i < m.Lairs.Count; i++)
                {
                    int x = X(m.Lairs[i].at.X), y = Y(m.Lairs[i].at.Y);
                    uint ink = w.IsLairEmpty(i) ? 0xFF8A8088 : Red;
                    for (int k = -3; k <= 3; k++) foreach (int s in new[] { -1, 1 }) { c.Put(x + k, y + k * s + 1, Inked); c.Put(x + k + 1, y + k * s, Inked); }
                    for (int k = -3; k <= 3; k++) { c.Put(x + k, y + k, ink); c.Put(x + k, y - k, ink); }
                }
            // Dots from post to post, one shade for each man. They keep to the streets, so this only says who goes where.
            if (town && w.KnowsRounds)
            {
                List<List<string>> rounds = w.Rounds();
                for (int i = 0; i < rounds.Count; i++)
                    for (int k = 0; k < rounds[i].Count; k++)
                    {
                        Vec2 a = m.Ground.Points[rounds[i][k]], b = m.Ground.Points[rounds[i][(k + 1) % rounds[i].Count]]; int steps = (int)(Vec2.Distance(a, b) * PerUnit);
                        for (int n = 0; n < steps; n++) if (n % 5 < 3) { Vec2 p = a + (b - a) * (n / (float)steps); int x = X(p.X), y = Y(p.Y) + i * 2 - 2; c.Put(x, y + 1, Inked); c.Put(x, y, i == 0 ? 0xFFFFD84A : i == 1 ? 0xFFF2A83C : 0xFFFFF0A0); }
                    }
            }
            foreach (var g in m.Ground.Gates) { int x = X(g.Value.X), y = Y(g.Value.Y); x = Math.Max(4, Math.Min(c.W - 5, x)); for (int a = -4; a <= 4; a++) for (int b = -4; b <= 4; b++) if (Math.Abs(a) + Math.Abs(b) <= 4) c.Put(x + a, y + b, Math.Abs(a) + Math.Abs(b) == 4 ? Inked : 0xFF8FD0C4); }
            foreach (var k in marks)
            {
                int x = X(k.at.X), y = Y(k.at.Y);
                for (int a = -4; a <= 4; a++) for (int b = -4; b <= 4; b++) { int d = a * a + b * b; if (d <= 18 && (k.seen || d > 5)) c.Put(x + a, y + b, d > 12 || !k.seen && d < 7 ? Inked : 0xFFF2CF7A); }
            }
            // An eye of the vein is a drop of green, full once somebody can come up there.
            for (int i = 0; !bare && w.Veins != null && i < w.Veins.Eyes; i++)
            {
                if (!w.HasFound(land.Place, i)) continue;
                Vec2 e = w.VeinOf(land.Place).Eyes[i]; int x = X(e.X), y = Y(e.Y); bool open = w.HasOpened(land.Place, i), nailed = i == 0 && !w.VeinPulled && !w.VeinSeated;
                for (int a = -4; a <= 4; a++) for (int b = -4; b <= 4; b++) { int d = Math.Abs(a) + Math.Abs(b); if (d <= 4 && (open || d > 1)) c.Put(x + a, y + b, d == 4 ? Inked : nailed ? 0xFF9A8AA8 : 0xFF7FF0D0); }
            }
            // A small flag over an eye somebody holds, and where they camp.
            if (!bare && w.FeudBegun)
            {
                void Flag(Vec2 at, Side side) { int x = X(at.X), y = Y(at.Y); uint cloth = side == Side.Blade ? 0xFF8E9CE0 : side == Side.Cup ? 0xFFF0CE82 : 0xFFE8B0A0; for (int b = -14; b <= -3; b++) c.Put(x, y + b, Inked); for (int a = 1; a <= 7; a++) for (int b = -14; b <= -8; b++) c.Put(x + a, y + b, a == 7 || b == -14 || b == -8 ? Inked : cloth); }
                for (int i = 1; i < w.Veins.Eyes; i++) if (w.HasFound(land.Place, i) && w.FlagsAt(land.Place, i) != Side.None) Flag(w.VeinOf(land.Place).Eyes[i], w.FlagsAt(land.Place, i));
                if (land.Place == Place.Plain) for (int k = 0; k < 3; k++)
                {
                    Vec2 p = w.FeudCamp(FeudDef.Trades[k]); int x = X(p.X), y = Y(p.Y);
                    for (int b = -5; b <= 2; b++) for (int a = -(b + 6) / 2 - 1; a <= (b + 6) / 2 + 1; a++) c.Put(x + a, y + b, Math.Abs(a) > (b + 6) / 2 || b == 2 ? Inked : k == 0 ? 0xFF8E9CE0 : k == 1 ? 0xFFF0CE82 : 0xFFE8B0A0);
                }
            }
            // Two wheels under a box where the cart is now, a thread of smoke where somebody cooks.
            if (w.AtPlain && w.Carting != null)
            {
                if (w.CartHere && w.Heard.Contains("haul_seen"))
                {
                    int x = X(w.CartPos.X), y = Y(w.CartPos.Y);
                    for (int a = -5; a <= 5; a++) for (int b = -4; b <= 1; b++) c.Put(x + a, y + b, a == -5 || a == 5 || b == -4 || b == 1 ? Inked : 0xFFE0B070);
                    foreach (int wheel in new[] { -3, 3 }) for (int a = -1; a <= 1; a++) for (int b = 1; b <= 3; b++) c.Put(x + wheel + a, y + b, a == 0 && b == 2 ? 0xFFE0B070 : Inked);
                }
                if (w.CampFound || w.Heard.Contains("camp_trail"))
                {
                    int x = X(w.CampAt.X), y = Y(w.CampAt.Y);
                    if (w.CampFound) for (int b = -5; b <= 2; b++) for (int a = -(b + 6) / 2 - 1; a <= (b + 6) / 2 + 1; a++) c.Put(x + a, y + b, Math.Abs(a) > (b + 6) / 2 || b == 2 ? Inked : 0xFFD8C8A0);
                    else for (int b = -8; b <= 2; b++) { int sway = (b + 8) / 2 % 4 < 2 ? 0 : 1; c.Put(x + sway, y + b, 0xFFF4F0F4); c.Put(x + sway + 1, y + b, 0xFF8A8088); }
                }
            }
            if (nether) // the posts somebody has lit stay lit on paper too
                for (int i = 0; i < w.Nether.Posts; i++)
                {
                    int x = X(w.PostAt[i].X), y = Y(w.PostAt[i].Y); bool lit = w.IsPostLit(i);
                    if (!lit && !w.Explored(w.PostAt[i])) continue;
                    for (int b = -4; b <= 0; b++) c.Put(x, y + b, Inked);
                    for (int b = -7; b <= -4; b++) for (int a = -2; a <= 2; a++) c.Put(x + a, y + b, Math.Abs(a) == 2 || b == -7 || b == -4 ? Inked : lit ? 0xFFFFC85A : 0xFF9A98AE);
                }
            if (land.Place == Place.Plain && w.Nether != null && w.HasSeen("ford")) // a small red boat
            {
                int x = X(w.FordAt.X), y = Y(w.FordAt.Y);
                for (int a = -6; a <= 6; a++) { int rise = Math.Abs(a) > 4 ? 2 : Math.Abs(a) > 2 ? 1 : 0; c.Put(x + a, y - rise - 1, Inked); c.Put(x + a, y - rise, Red); if (rise < 2) c.Put(x + a, y - rise + 1, Inked); }
                c.Put(x + 5, y - 5, Red); c.Put(x + 5, y - 6, 0xFFFFC85A);
            }
            if (land.Place == Place.Plain && w.Mount != null && w.HasSeen("stair")) // three steps
            {
                int x = X(w.StairAt.X), y = Y(w.StairAt.Y);
                for (int b = 0; b < 3; b++) for (int a = -5 + b; a <= 5 - b; a++) { c.Put(x + a, y - b * 3 + 1, Inked); c.Put(x + a, y - b * 3, 0xFFF4F0E0); c.Put(x + a, y - b * 3 - 1, 0xFFB8B4C0); }
            }
            if (land.Place == Place.Plain && w.Sky != null && w.HasSeen("updraft")) // three strokes that go up
            {
                int x = X(w.UpdraftAt.X), y = Y(w.UpdraftAt.Y);
                foreach (int a in new[] { -3, 0, 3 }) for (int b = -7; b <= 1; b++) { int sway = (b + 8) / 3 % 2; c.Put(x + a + sway + 1, y + b, Inked); c.Put(x + a + sway, y + b, 0xFFF4FCFF); }
            }
            if (bare || w.Alchemy == null) return c;
            // A leaf where something was picked before, a little fire where the furnace stands.
            HerbMap herbs = w.HerbsOf(land.Place);
            for (int i = 0; i < herbs.Beds.Count; i++)
            {
                if (!w.KnowsBed(land.Place, i)) continue;
                int x = X(herbs.Beds[i].at.X), y = Y(herbs.Beds[i].at.Y); uint leaf = Leaves[(int)herbs.Beds[i].herb.Need];
                for (int a = -3; a <= 3; a++) for (int b = -3; b <= 3; b++) { int d = Math.Abs(a + b) + Math.Abs(a - b) * 2; if (d <= 6) c.Put(x + a, y + b, d > 4 || Math.Abs(a + b) == 6 ? Inked : leaf); }
            }
            if (w.HasFoundFurnace(land.Place))
            {
                int x = X(herbs.Furnace.X), y = Y(herbs.Furnace.Y);
                for (int b = -6; b <= 4; b++) { int half = b < -2 ? (b + 7) / 2 : b < 2 ? 4 : 5 - (b - 1); for (int a = -half; a <= half; a++) c.Put(x + a, y + b, Math.Abs(a) == half || b == 4 ? Inked : b > -1 && Math.Abs(a) < 2 ? 0xFFFFE08A : 0xFFE0703A); }
            }
            return c;
        }
        static readonly uint[] Leaves = { 0xFF5FA858, 0xFFD8603A, 0xFF4EB0A0, 0xFFF0B850, 0xFFA8F0E8 };
    }
}
