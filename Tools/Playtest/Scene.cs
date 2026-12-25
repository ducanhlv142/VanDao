using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using VanDao.Core;

namespace VanDao.Playtest
{
    struct Particle
    {
        public float X, Y, Vx, Vy, Age, Life, Size;
        public int Kind; // 0 blood, 1 ink fish, 2 feather, 3 ring, 4 dash mist
    }

    struct Stain { public float X, Y, Age, Size; public int Seed; }

    /// <summary>
    /// Draws a session. Reads World, never changes it. Uses its own random numbers.
    /// Everything here is placeholder art to be replaced by the Unity 2D scene.
    /// </summary>
    sealed class Scene
    {
        public const float Ppu = 84;          // pixels per world unit at 1600x900
        const float MarginX = 6, MarginY = 4; // world units painted outside the yard
        const int MaxParticles = 500, MaxStains = 32;
        const float StainLife = 25;

        public bool Heavy = true;
        public bool ShowShapes;
        public string Bark { get; private set; } = "";
        public void Speak(string line, float seconds) { Bark = line; barkLeft = seconds; }

        readonly CombatTuning t;
        readonly CosmeticCatalog catalog;
        readonly Bitmap ground, glow, mist;
        readonly List<Particle> particles = new List<Particle>();
        readonly List<Stain> stains = new List<Stain>();
        readonly Random rng = new Random(7);
        readonly PointF[] rain = new PointF[420];
        float time, stridePlayer, strideDuelist, hurtFlash, duelistFlash, slashAge = 9, strikeAge = 9, fallenPlayer, fallenDuelist, trailTimer, barkLeft;
        float slashAngle, strikeAngle;
        Vec2 camera, prevPlayer, prevDuelist, prevSword, lastPlayer, lastDuelist;
        bool first = true;

        public Scene(CombatTuning tuning, CosmeticCatalog cat)
        {
            t = tuning;
            catalog = cat;
            ground = PaintGround();
            glow = PaintGlow();
            mist = PaintMist();
            for (int i = 0; i < rain.Length; i++) rain[i] = new PointF((float)rng.NextDouble(), (float)rng.NextDouble());
        }

        public int ParticleCount => particles.Count;
        public int StainCount => stains.Count;

        /// <summary>Call after a restart or a load. Bodies already on the ground stay down without replaying the fall.</summary>
        public void Reset(World w)
        {
            particles.Clear();
            stains.Clear();
            first = true;
            barkLeft = 0;
            hurtFlash = duelistFlash = 0;
            slashAge = strikeAge = 9;
            fallenPlayer = w.PlayerAlive ? 0 : 1;
            fallenDuelist = w.DuelistAlive ? 0 : 1;
            if (!w.DuelistAlive) stains.Add(new Stain { X = w.DuelistPos.X, Y = w.DuelistPos.Y, Size = 0.75f, Seed = 3 });
        }

        // ---- per tick and per frame updates ----

        public void BeforeTick(World w) { prevPlayer = w.PlayerPos; prevDuelist = w.DuelistPos; prevSword = w.SwordPos; }

        public void AfterTick(World w, AppearanceRecipe look)
        {
            foreach (GameEvent e in w.Events)
            {
                switch (e.Kind)
                {
                    case EventKind.PlayerHit: hurtFlash = 1; Bleed(e.Position, 16); break;
                    case EventKind.DuelistHit: duelistFlash = 1; Bleed(e.Position, 14); if (e.Tag != "slash") Impact(e.Position, look); break;
                    case EventKind.DuelistDied: case EventKind.PlayerDied: AddStain(e.Position, 0.75f); break;
                    case EventKind.SlashReleased: slashAge = 0; slashAngle = (float)Math.Atan2(-w.PlayerFacing.Y, w.PlayerFacing.X); break;
                    case EventKind.DuelistStruck: strikeAge = 0; strikeAngle = (float)Math.Atan2(-w.DuelistFacing.Y, w.DuelistFacing.X); break;
                    case EventKind.DashStarted:
                        for (int i = 0; i < 10; i++) Spawn(4, e.Position, 0.6f, 0.45f, 0.16f);
                        break;
                }
            }
        }

        void Spawn(int kind, Vec2 p, float speed, float life, float size)
        {
            if (particles.Count >= MaxParticles) particles.RemoveAt(0);
            double a = rng.NextDouble() * Math.PI * 2;
            float v = speed * (0.3f + (float)rng.NextDouble());
            particles.Add(new Particle { Kind = kind, X = p.X, Y = p.Y + (kind == 0 ? 0.5f : 0), Vx = (float)Math.Cos(a) * v, Vy = (float)Math.Sin(a) * v, Life = life * (0.7f + 0.6f * (float)rng.NextDouble()), Size = size });
        }

        void Bleed(Vec2 p, int n)
        {
            for (int i = 0; i < (Heavy ? n * 3 : n); i++) Spawn(0, p, 2.6f, 0.4f, 0.05f);
            AddStain(p + new Vec2((float)rng.NextDouble() * 0.5f - 0.25f, (float)rng.NextDouble() * 0.4f - 0.2f), 0.3f);
        }

        void AddStain(Vec2 p, float size)
        {
            if (stains.Count >= MaxStains) stains.RemoveAt(0);
            stains.Add(new Stain { X = p.X, Y = p.Y, Size = size, Seed = rng.Next(1000) });
        }

        SkillSkin SkinOf(AppearanceRecipe look) => catalog.Skins.Find(s => s.Id == look.ReturningWindSkinId) ?? catalog.Skins[0];

        void Impact(Vec2 p, AppearanceRecipe look)
        {
            if (SkinOf(look).ImpactId == "impact.ink_ring") Spawn(3, p, 0, 0.45f, 0.9f);
            else for (int i = 0; i < 9; i++) Spawn(2, p, 1.8f, 0.7f, 0.17f);
        }

        public void Advance(World w, AppearanceRecipe look, float dt)
        {
            time += dt;
            hurtFlash = Math.Max(0, hurtFlash - dt * 6);
            duelistFlash = Math.Max(0, duelistFlash - dt * 6);
            slashAge += dt;
            strikeAge += dt;
            barkLeft -= dt;
            if (!w.PlayerAlive) fallenPlayer = Math.Min(1, fallenPlayer + dt * 3);
            if (!w.DuelistAlive) fallenDuelist = Math.Min(1, fallenDuelist + dt * 3);
            if (w.Sword != SwordLeg.None)
            {
                trailTimer += dt;
                while (trailTimer > 0.018f)
                {
                    trailTimer -= 0.018f;
                    bool ink = SkinOf(look).TrailId == "trail.ink_fish";
                    Spawn(ink ? 1 : 2, w.SwordPos, ink ? 0.25f : 0.5f, 0.55f, ink ? 0.2f : 0.16f);
                }
            }
            for (int i = particles.Count - 1; i >= 0; i--)
            {
                Particle p = particles[i];
                p.Age += dt;
                if (p.Age >= p.Life) { particles.RemoveAt(i); continue; }
                p.X += p.Vx * dt;
                p.Y += p.Vy * dt;
                if (p.Kind == 0) p.Vy -= 6 * dt;
                particles[i] = p;
            }
            for (int i = stains.Count - 1; i >= 0; i--)
            {
                Stain s = stains[i];
                s.Age += dt;
                if (s.Age >= StainLife) stains.RemoveAt(i); else stains[i] = s;
            }
        }

        // ---- drawing ----

        Size view;
        float scale;

        PointF ToScreen(Vec2 p) => new PointF(view.Width / 2f + (p.X - camera.X) * scale, view.Height / 2f - (p.Y - camera.Y) * scale);
        public Vec2 ToWorld(PointF s) => scale <= 0 ? Vec2.Zero : new Vec2(camera.X + (s.X - view.Width / 2f) / scale, camera.Y - (s.Y - view.Height / 2f) / scale);

        static Vec2 Lerp(Vec2 a, Vec2 b, float k) => a + (b - a) * k;

        public static Look PlayerLook(CosmeticCatalog cat, AppearanceRecipe a)
        {
            string outer = cat.ResolvePart("outer", a.OuterId);
            bool wide = outer == "outer.wide_sleeve";
            return new Look
            {
                Outer = outer, Hair = cat.ResolvePart("hair", a.HairId),
                Cloth = wide ? Color.FromArgb(196, 204, 206) : Color.FromArgb(70, 98, 128), Trim = wide ? Color.FromArgb(74, 124, 122) : Color.FromArgb(206, 188, 150),
                Trousers = Color.FromArgb(62, 64, 82)
            };
        }

        static readonly Look DuelistLook = new Look
        {
            Outer = "outer.ferry_short", Hair = "hair.topknot", Cloth = Color.FromArgb(112, 58, 48), Trim = Color.FromArgb(40, 34, 36), Trousers = Color.FromArgb(50, 44, 48),
            Skin = Color.FromArgb(188, 146, 116), BladeWidth = 6.5f, BladeLength = 52, Stance = 11
        };

        public static readonly Look FerrymanLook = new Look
        {
            Outer = "outer.ferry_short", Hair = "hair.loose_long", Hat = true, Pole = true, Cloth = Color.FromArgb(98, 112, 92), Trim = Color.FromArgb(188, 160, 104),
            Trousers = Color.FromArgb(74, 66, 60), Skin = Color.FromArgb(198, 156, 124), Stance = 11
        };

        static Facing FacingOf(Vec2 v) => Math.Abs(v.X) > Math.Abs(v.Y) ? (v.X > 0 ? Facing.Right : Facing.Left) : v.Y > 0 ? Facing.Up : Facing.Down;

        public void Draw(Graphics g, Size size, World w, AppearanceRecipe look, float alpha, float dt)
        {
            view = size;
            scale = Ppu * size.Height / 900f;
            Vec2 player = Lerp(prevPlayer, w.PlayerPos, alpha), duelist = Lerp(prevDuelist, w.DuelistPos, alpha);
            if (first) { player = w.PlayerPos; duelist = w.DuelistPos; lastPlayer = player; lastDuelist = duelist; }

            // The camera follows with a short delay and stays over the painted area.
            float halfW = size.Width / 2f / scale, halfH = size.Height / 2f / scale;
            Vec2 want = player + w.PlayerFacing * 0.6f + new Vec2(0, 0.6f);
            want = new Vec2(Clamp(want.X, halfW - MarginX, t.Width + MarginX - halfW), Clamp(want.Y, halfH - 1, t.Height + 1.8f - halfH));
            camera = first ? want : Lerp(camera, want, 1 - (float)Math.Exp(-6 * dt));
            stridePlayer += Vec2.Distance(player, lastPlayer) * 4.2f;
            strideDuelist += Vec2.Distance(duelist, lastDuelist) * 4.2f;
            lastPlayer = player;
            lastDuelist = duelist;
            first = false;

            PointF o = ToScreen(new Vec2(-MarginX, t.Height + MarginY));
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.CompositingMode = CompositingMode.SourceCopy;
            g.Clear(Color.FromArgb(12, 16, 26));
            float k = scale / Ppu;
            if (Math.Abs(k - 1) < 0.001f) Blit(g, ground, (int)Math.Round(o.X), (int)Math.Round(o.Y));
            else g.DrawImage(ground, o.X, o.Y, ground.Width * k, ground.Height * k);
            g.CompositingMode = CompositingMode.SourceOver;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            DrawWater(g);
            foreach (Stain s in stains) DrawStain(g, s);
            if (Heavy) DrawLights(g, w.LampLit);
            DrawTelegraphFill(g, w, duelist);

            // Things that stand up are drawn from far to near by their ground position.
            var order = new List<(float, Action)>
            {
                (t.FerrymanSpot.Y, () => DrawFerryman(g)),
                (t.Lamp.Y, () => DrawLamp(g, w)),
                (w.DuelistAlive ? duelist.Y : duelist.Y + 0.6f, () => DrawDuelist(g, w, duelist)),
                (w.PlayerAlive ? player.Y : player.Y + 0.6f, () => DrawPlayer(g, w, look, player))
            };
            foreach (Column c in t.Columns) order.Add((c.Position.Y, () => DrawColumn(g, c, player, duelist)));
            order.Sort((a, b) => b.Item1.CompareTo(a.Item1));
            foreach (var item in order) item.Item2();

            DrawArc(g, slashAge, 0.16f, player, slashAngle, t.SlashRange, t.SlashArc, Color.FromArgb(214, 236, 240));
            DrawArc(g, strikeAge, 0.18f, duelist, strikeAngle, t.DuelistRange, t.DuelistArc, Color.FromArgb(255, 150, 90));
            DrawParticles(g);
            if (w.Sword != SwordLeg.None)
            {
                Vec2 sp = Lerp(prevSword, w.SwordPos, alpha);
                if (Vec2.Distance(prevSword, w.SwordPos) > 1) sp = w.SwordPos;
                PointF s = ToScreen(sp);
                Figure.FlyingSword(g, s.X, s.Y - 0.55f * scale, (float)Math.Atan2(-w.SwordDir.Y, w.SwordDir.X));
            }
            if (Heavy) DrawWeather(g);
            // Drawn last so rain, blood and mist can never hide it.
            DrawTelegraphEdge(g, w, duelist);
            if (w.DuelistAlive) DrawBark(g, duelist);
            if (ShowShapes) DrawShapes(g, w);
        }

        static float Clamp(float v, float lo, float hi) => lo > hi ? (lo + hi) / 2 : Math.Max(lo, Math.Min(hi, v));

        void DrawPlayer(Graphics g, World w, AppearanceRecipe look, Vec2 at)
        {
            PointF s = ToScreen(at);
            float k = scale / Ppu, aim = (float)Math.Atan2(-w.PlayerFacing.Y, w.PlayerFacing.X);
            var p = new Pose
            {
                Facing = FacingOf(w.PlayerFacing), Stride = stridePlayer, Moving = w.PlayerMoving && w.PlayerAlive, Time = time, Flash = hurtFlash, Wounds = w.Wounds.Count,
                Fallen = fallenPlayer, HasBlade = w.Sword == SwordLeg.None && w.PlayerAlive
            };
            BladePose(p, aim, w.Action == PlayerAction.SlashWindup ? w.ActionElapsedMs / (float)t.SlashWindupMs : -1, w.Action == PlayerAction.SlashRecovery ? slashAge / 0.16f : -1);
            if (w.Action == PlayerAction.CastWindup) { p.Reaching = true; p.BladeAngle = aim; }
            if (w.Action == PlayerAction.CastRecovery) { p.Reaching = true; p.BladeAngle = aim; }
            if (w.Action == PlayerAction.TendLamp) p.HasBlade = false;
            if (w.Action == PlayerAction.Dash) p.Lean = Math.Sign(at.X - prevPlayer.X) * 10;
            Figure.Shadow(g, s.X, s.Y, k);
            if (w.Action == PlayerAction.CastWindup)
                using (var pen = new Pen(Color.FromArgb(200, 150, 226, 214), 2.5f)) { float r = 34 * k * (1.4f - 0.6f * w.ActionElapsedMs / w.Skill.WindupMs); g.DrawEllipse(pen, s.X - r, s.Y - r * 0.4f, 2 * r, 0.8f * r); }
            Figure.Draw(g, s.X, s.Y, k, PlayerLook(catalog, look), p);
        }

        void DrawDuelist(Graphics g, World w, Vec2 at)
        {
            PointF s = ToScreen(at);
            float k = scale / Ppu, aim = (float)Math.Atan2(-w.DuelistFacing.Y, w.DuelistFacing.X);
            var p = new Pose
            {
                Facing = FacingOf(w.DuelistFacing), Stride = strideDuelist, Moving = Vec2.Distance(prevDuelist, w.DuelistPos) > 1e-4f, Time = time + 1.3f, Flash = duelistFlash,
                Wounds = (t.DuelistMaxHp - w.DuelistHp) / 20, Fallen = fallenDuelist, HasBlade = w.DuelistAlive
            };
            BladePose(p, aim, w.Duelist == DuelistState.Telegraph ? Math.Min(1, w.DuelistElapsedMs / 300f) : -1, w.Duelist == DuelistState.Recover && strikeAge < 0.5f ? strikeAge / 0.18f : -1);
            if (w.Duelist == DuelistState.Idle && time % 5 > 3.4f) p.Facing = FacingOf(t.Lamp - at); // the habit Luc Nghi talks about
            if (w.Duelist == DuelistState.TendLamp || w.Duelist == DuelistState.Peace) p.HasBlade = false;
            Figure.Shadow(g, s.X, s.Y, k);
            Figure.Draw(g, s.X, s.Y, k, DuelistLook, p);
        }

        /// <summary>Blade raised to one side during the windup, swept across the arc after release, low at rest.</summary>
        static void BladePose(Pose p, float aim, float windup, float sweep)
        {
            if (windup >= 0) { p.Reaching = true; p.BladeAngle = aim - 1.9f * windup; }
            else if (sweep >= 0) { p.Reaching = true; p.BladeAngle = aim - 1.0f + 2.0f * Math.Min(1, sweep); }
            else p.BladeAngle = p.Facing == Facing.Left ? 2.45f : p.Facing == Facing.Down ? 2.1f : p.Facing == Facing.Up ? 0.9f : 0.7f;
        }

        void DrawFerryman(Graphics g)
        {
            PointF s = ToScreen(t.FerrymanSpot);
            float k = scale / Ppu;
            Figure.Shadow(g, s.X, s.Y, k);
            Figure.Draw(g, s.X, s.Y, k, FerrymanLook, new Pose { Facing = Facing.Down, Time = time + 0.6f });
        }

        /// <summary>The lamp with a white strip. It flares while someone is lighting it.</summary>
        void DrawLamp(Graphics g, World w)
        {
            PointF s = ToScreen(t.Lamp);
            float k = scale / Ppu, sway = (float)Math.Sin(time * 1.6f) * 3 * k;
            bool player = w.Action == PlayerAction.TendLamp, duelist = w.Duelist == DuelistState.TendLamp;
            float done = player ? w.ActionElapsedMs / (float)t.PlayerTendMs : duelist ? w.DuelistElapsedMs / (float)t.DuelistTendMs : 0;
            Color paper = w.LampLit ? Color.FromArgb(255, 226, 150) : Figure.Mix(Color.FromArgb(78, 74, 84), Color.FromArgb(236, 160, 90), done * (0.6f + 0.3f * (float)Math.Sin(time * 30)));
            using (var post = new Pen(Color.FromArgb(62, 48, 46), 8 * k))
            using (var body = new SolidBrush(paper))
            using (var rim = new Pen(Color.FromArgb(62, 48, 46), 4 * k))
            using (var strip = new Pen(Color.FromArgb(240, 240, 236), 5 * k) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                g.DrawLine(post, s.X, s.Y, s.X, s.Y - 104 * k);
                g.DrawLine(rim, s.X, s.Y - 102 * k, s.X + 24 * k, s.Y - 102 * k);
                g.FillEllipse(body, s.X + 8 * k, s.Y - 98 * k, 32 * k, 42 * k);
                g.DrawLine(rim, s.X + 12 * k, s.Y - 97 * k, s.X + 36 * k, s.Y - 97 * k);
                g.DrawLine(rim, s.X + 14 * k, s.Y - 57 * k, s.X + 34 * k, s.Y - 57 * k);
                g.DrawBezier(strip, s.X, s.Y - 84 * k, s.X - 8 * k + sway, s.Y - 74 * k, s.X - 4 * k - sway, s.Y - 58 * k, s.X - 12 * k + sway, s.Y - 44 * k);
            }
            if (done > 0)
                using (var ring = new Pen(Color.FromArgb(230, 255, 214, 140), 5 * k)) g.DrawArc(ring, s.X + 24 * k - 32 * k, s.Y - 77 * k - 32 * k, 64 * k, 64 * k, -90, 360 * Math.Min(1, done));
        }

        /// <summary>A short line above the duelist's head.</summary>
        void DrawBark(Graphics g, Vec2 at)
        {
            if (barkLeft <= 0) return;
            PointF s = ToScreen(at);
            using (var f = new Font("Segoe UI Semibold", 20 * scale / Ppu, GraphicsUnit.Pixel))
            using (var back = new SolidBrush(Color.FromArgb(215, 20, 18, 26)))
            using (var ink = new SolidBrush(Color.FromArgb(250, 232, 200)))
            {
                SizeF m = g.MeasureString(Bark, f);
                float x = Clamp(s.X - m.Width / 2, 8, view.Width - m.Width - 8), y = Math.Max(76, s.Y - 160 * scale / Ppu);
                g.FillRectangle(back, x - 8, y - 4, m.Width + 16, m.Height + 8);
                g.DrawString(Bark, f, ink, x, y);
            }
        }

        void DrawColumn(Graphics g, Column c, Vec2 player, Vec2 duelist)
        {
            PointF s = ToScreen(c.Position);
            float r = c.Radius * scale, h = 2.3f * scale;
            bool Hides(Vec2 p) => p.Y > c.Position.Y && p.Y < c.Position.Y + 2.4f && Math.Abs(p.X - c.Position.X) < c.Radius + 0.35f;
            int a = Hides(player) || Hides(duelist) ? 105 : 255;
            using (var baseBrush = new SolidBrush(Color.FromArgb(34, 36, 50)))
            using (var side = new LinearGradientBrush(new RectangleF(s.X - r - 1, s.Y - h, 2 * r + 2, h), Color.FromArgb(a, 96, 74, 66), Color.FromArgb(a, 42, 34, 40), 0f))
            using (var top = new SolidBrush(Color.FromArgb(a, 120, 96, 82)))
            using (var rope = new Pen(Color.FromArgb(a, 186, 160, 112), 5 * scale / Ppu))
            {
                g.FillEllipse(baseBrush, s.X - r * 1.1f, s.Y - r * 0.55f, 2.2f * r, 1.1f * r);
                g.FillRectangle(side, s.X - r * 0.86f, s.Y - h, r * 1.72f, h);
                g.FillEllipse(top, s.X - r * 0.86f, s.Y - h - r * 0.4f, r * 1.72f, r * 0.8f);
                g.DrawLine(rope, s.X - r * 0.86f, s.Y - h * 0.62f, s.X + r * 0.86f, s.Y - h * 0.58f);
                g.DrawLine(rope, s.X - r * 0.86f, s.Y - h * 0.56f, s.X + r * 0.86f, s.Y - h * 0.52f);
            }
        }

        void DrawStain(Graphics g, Stain s)
        {
            PointF p = ToScreen(new Vec2(s.X, s.Y));
            float fresh = Math.Max(0, 1 - s.Age / 4), fade = Math.Min(1, (StainLife - s.Age) / 8), r = s.Size * scale * Math.Min(1, 0.4f + s.Age * 2);
            using (var b = new SolidBrush(Color.FromArgb((int)(190 * fade), (int)(92 + 84 * fresh), 14, 20)))
            {
                g.FillEllipse(b, p.X - r, p.Y - r * 0.5f, r * 2, r);
                for (int i = 0; i < 5; i++)
                {
                    float a = s.Seed + i * 1.9f, q = r * (0.18f + 0.07f * (i % 3));
                    g.FillEllipse(b, p.X + (float)Math.Cos(a) * r * 1.15f - q, p.Y + (float)Math.Sin(a) * r * 0.6f - q * 0.5f, q * 2, q);
                }
            }
        }

        void DrawParticles(Graphics g)
        {
            foreach (Particle p in particles)
            {
                PointF s = ToScreen(new Vec2(p.X, p.Y));
                float k = 1 - p.Age / p.Life, r = p.Size * scale;
                switch (p.Kind)
                {
                    case 0:
                        using (var b = new SolidBrush(Color.FromArgb((int)(230 * k), 196, 26, 30))) g.FillEllipse(b, s.X - r, s.Y - r, 2 * r, 2 * r);
                        break;
                    case 1: // ink fish: a drop with a tail
                        using (var b = new SolidBrush(Color.FromArgb((int)(210 * k), 20, 34, 58)))
                        {
                            float a = (float)Math.Atan2(-p.Vy, p.Vx), c = (float)Math.Cos(a), n = (float)Math.Sin(a);
                            float y = s.Y - 0.55f * scale;
                            g.FillPolygon(b, new[] { new PointF(s.X + c * r, y + n * r), new PointF(s.X - n * r * 0.45f, y + c * r * 0.45f), new PointF(s.X - c * r * 1.3f - n * r * 0.4f, y - n * r * 1.3f + c * r * 0.4f), new PointF(s.X - c * r * 0.8f, y - n * r * 0.8f), new PointF(s.X - c * r * 1.3f + n * r * 0.4f, y - n * r * 1.3f - c * r * 0.4f), new PointF(s.X + n * r * 0.45f, y - c * r * 0.45f) });
                        }
                        break;
                    case 2: // feather
                        using (var pen = new Pen(Color.FromArgb((int)(235 * k), 240, 246, 250), 4.5f) { StartCap = LineCap.Round, EndCap = LineCap.Triangle })
                        {
                            float a = p.Vx * 3 + p.Age * 3, y = s.Y - 0.55f * scale;
                            g.DrawLine(pen, s.X, y, s.X + (float)Math.Cos(a) * r, y + (float)Math.Sin(a) * r);
                        }
                        break;
                    case 3:
                        using (var pen = new Pen(Color.FromArgb((int)(220 * k), 24, 44, 74), 7 * k + 1)) { float q = r * (1 - k * 0.8f); g.DrawEllipse(pen, s.X - q, s.Y - 0.55f * scale - q * 0.6f, 2 * q, 1.2f * q); }
                        break;
                    default:
                        using (var b = new SolidBrush(Color.FromArgb((int)(80 * k), 190, 210, 214))) g.FillEllipse(b, s.X - r, s.Y - r * 0.6f, 2 * r, 1.2f * r);
                        break;
                }
            }
        }

        GraphicsPath Sector(Vec2 at, float angle, float radius, float arc)
        {
            PointF c = ToScreen(at);
            float r = radius * scale;
            var path = new GraphicsPath();
            path.AddPie(c.X - r, c.Y - r, 2 * r, 2 * r, angle * 180 / (float)Math.PI - arc / 2, arc);
            return path;
        }

        void DrawTelegraphFill(Graphics g, World w, Vec2 at)
        {
            if (w.Duelist != DuelistState.Telegraph) return;
            float a = (float)Math.Atan2(-w.DuelistFacing.Y, w.DuelistFacing.X), done = w.DuelistElapsedMs / (float)t.TelegraphMs;
            using (GraphicsPath area = Sector(at, a, t.DuelistRange, t.DuelistArc))
            using (GraphicsPath fill = Sector(at, a, Math.Max(0.05f, t.DuelistRange * done), t.DuelistArc))
            using (var soft = new SolidBrush(Color.FromArgb(46, 255, 176, 84)))
            using (var strong = new SolidBrush(Color.FromArgb(88, 255, 138, 66)))
            { g.FillPath(soft, area); g.FillPath(strong, fill); }
        }

        void DrawTelegraphEdge(Graphics g, World w, Vec2 at)
        {
            if (w.Duelist != DuelistState.Telegraph) return;
            float a = (float)Math.Atan2(-w.DuelistFacing.Y, w.DuelistFacing.X);
            using (GraphicsPath area = Sector(at, a, t.DuelistRange, t.DuelistArc))
            using (var shade = new Pen(Color.FromArgb(150, 20, 12, 10), w.DuelistLocked ? 9 : 6))
            using (var edge = new Pen(w.DuelistLocked ? Color.FromArgb(255, 255, 246, 220) : Color.FromArgb(255, 255, 178, 74), w.DuelistLocked ? 5 : 3))
            { g.DrawPath(shade, area); g.DrawPath(edge, area); }
        }

        void DrawArc(Graphics g, float age, float life, Vec2 at, float angle, float range, float arc, Color c)
        {
            if (age >= life) return;
            float k = age / life, r = range * scale, start = angle * 180 / (float)Math.PI - arc / 2;
            PointF s = ToScreen(at);
            for (int i = 0; i < 3; i++)
                using (var pen = new Pen(Color.FromArgb((int)((1 - k) * (230 - i * 65)), c), 9 - i * 2))
                    g.DrawArc(pen, s.X - r + i * 9, s.Y - r + i * 9, 2 * r - i * 18, 2 * r - i * 18, start, Math.Max(4, arc * Math.Min(1, k * 2.2f)));
        }

        void DrawShapes(Graphics g, World w)
        {
            using (var pen = new Pen(Color.Lime, 1.5f))
            using (var pen2 = new Pen(Color.Cyan, 1.5f))
            {
                void Circle(Pen p, Vec2 at, float radius) { PointF s = ToScreen(at); float r = radius * scale; g.DrawEllipse(p, s.X - r, s.Y - r, 2 * r, 2 * r); }
                Circle(w.PlayerInvulnerable ? pen2 : pen, w.PlayerPos, t.PlayerRadius);
                Circle(pen, w.DuelistPos, t.DuelistRadius);
                Circle(pen, t.Lamp, t.LampHitRadius);
                foreach (Column c in t.Columns) Circle(pen, c.Position, c.Radius);
                if (w.Sword != SwordLeg.None) Circle(pen2, w.SwordPos, w.Skill.Radius);
                using (GraphicsPath reach = Sector(w.PlayerPos, (float)Math.Atan2(-w.PlayerFacing.Y, w.PlayerFacing.X), t.SlashRange, t.SlashArc)) g.DrawPath(pen, reach);
                PointF a = ToScreen(new Vec2(0, 0)), b = ToScreen(new Vec2(t.Width, t.WaterEdgeY));
                g.DrawRectangle(pen, a.X, b.Y, b.X - a.X, a.Y - b.Y);
            }
        }

        // ---- environment ----

        void DrawWater(Graphics g)
        {
            int n = Heavy ? 46 : 16;
            using (var pen = new Pen(Color.FromArgb(60, 150, 196, 206), 2))
                for (int i = 0; i < n; i++)
                {
                    float x = -MarginX + (i * 7.31f + time * (0.12f + i % 3 * 0.05f)) % (t.Width + 2 * MarginX), y = t.WaterEdgeY + 0.35f + (i * 2.17f) % (t.Height + MarginY - t.WaterEdgeY - 0.5f);
                    float len = (0.35f + 0.25f * (float)Math.Sin(time * 1.4f + i)) * scale;
                    PointF s = ToScreen(new Vec2(x, y));
                    if (s.X > -90 && s.X < view.Width + 90) g.DrawLine(pen, s.X - len, s.Y, s.X + len, s.Y);
                }
        }

        static readonly Vec2[] Lanterns = { new Vec2(0.9f, 8.3f), new Vec2(16.8f, 8.2f) };

        void DrawLights(Graphics g, bool lampLit)
        {
            for (int i = 0; i <= Lanterns.Length; i++)
            {
                if (i == Lanterns.Length && !lampLit) break;
                PointF s = ToScreen(i == Lanterns.Length ? t.Lamp : Lanterns[i]);
                int x = (int)s.X - glow.Width / 2, y = (int)(s.Y - 0.6f * scale) - glow.Height / 2;
                Blit(g, glow, x, y);
            }
        }

        void DrawWeather(Graphics g)
        {
            float drift = time * 14 % mist.Width;
            for (int band = 0; band < 2; band++)
                for (float x = -drift * (1 + band); x < view.Width; x += mist.Width) if (x > -mist.Width) Blit(g, mist, (int)x, band == 0 ? -40 : view.Height - 170);
            g.SmoothingMode = SmoothingMode.HighSpeed;
            using (var pen = new Pen(Color.FromArgb(78, 176, 200, 216), 1.4f))
                for (int i = 0; i < rain.Length; i++)
                {
                    float speed = 900 + i % 5 * 130, y = (rain[i].Y * view.Height + time * speed) % (view.Height + 60) - 40, x = (rain[i].X * (view.Width + 200) - y * 0.12f + view.Width) % view.Width;
                    g.DrawLine(pen, x, y, x - 4, y + 26);
                }
            g.SmoothingMode = SmoothingMode.AntiAlias;
        }

        /// <summary>Pixel for pixel. DrawImageUnscaled would resize by monitor DPI.</summary>
        static void Blit(Graphics g, Bitmap b, int x, int y) => g.DrawImage(b, new Rectangle(x, y, b.Width, b.Height), 0, 0, b.Width, b.Height, GraphicsUnit.Pixel);

        static Bitmap NewBitmap(int w, int h) => new Bitmap(w, h, PixelFormat.Format32bppPArgb);

        static Bitmap PaintGlow()
        {
            Bitmap b = NewBitmap(420, 420);
            using (Graphics g = Graphics.FromImage(b))
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(0, 0, 420, 420);
                using (var brush = new PathGradientBrush(path) { CenterColor = Color.FromArgb(105, 255, 182, 92), SurroundColors = new[] { Color.FromArgb(0, 255, 150, 60) } }) g.FillPath(brush, path);
            }
            return b;
        }

        static Bitmap PaintMist()
        {
            Bitmap b = NewBitmap(1700, 210);
            var r = new Random(5);
            using (Graphics g = Graphics.FromImage(b))
                for (int i = 0; i < 26; i++)
                {
                    float w = 260 + r.Next(260), h = 60 + r.Next(70), x = r.Next(1700 - (int)w), y = r.Next(210 - (int)h);
                    using (var path = new GraphicsPath())
                    {
                        path.AddEllipse(x, y, w, h);
                        using (var brush = new PathGradientBrush(path) { CenterColor = Color.FromArgb(24, 176, 194, 208), SurroundColors = new[] { Color.FromArgb(0, 176, 194, 208) } }) g.FillPath(brush, path);
                    }
                }
            return b;
        }

        Bitmap PaintGround()
        {
            int w = (int)((t.Width + 2 * MarginX) * Ppu), h = (int)((t.Height + 2 * MarginY) * Ppu);
            Bitmap b = NewBitmap(w, h);
            var r = new Random(11);
            float X(float x) => (x + MarginX) * Ppu;
            float Y(float y) => (t.Height + MarginY - y) * Ppu;
            using (Graphics g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.FromArgb(30, 34, 48));
                // Wet stone slabs, kept low in contrast so figures stay readable.
                for (float y = -MarginY; y < t.WaterEdgeY; y += 0.8f)
                {
                    int row = (int)Math.Round((y + MarginY) / 0.8f);
                    for (float x = -MarginX - (row % 2) * 0.7f; x < t.Width + MarginX; x += 1.4f)
                    {
                        bool inside = x > -0.8f && x < t.Width && y > -0.5f;
                        int v = r.Next(9), light = inside ? 14 : 0;
                        float jx = r.Next(5), jy = r.Next(5);
                        using (var slab = new SolidBrush(Color.FromArgb(38 + v + light, 45 + v + light, 63 + v + light)))
                            g.FillRectangle(slab, X(x) + jx, Y(y + 0.8f) + jy, 1.4f * Ppu - 5, 0.8f * Ppu - 5);
                        if (inside && r.Next(6) == 0)
                            using (var wet = new SolidBrush(Color.FromArgb(20, 150, 196, 204))) g.FillEllipse(wet, X(x) + r.Next(50), Y(y + 0.7f), 70 + r.Next(60), 16 + r.Next(14));
                    }
                }
                // Yard border: low kerb so the walkable edge is visible.
                using (var kerb = new Pen(Color.FromArgb(94, 100, 116), 9)) g.DrawLines(kerb, new[] { new PointF(X(0) - 4, Y(t.WaterEdgeY)), new PointF(X(0) - 4, Y(0) + 4), new PointF(X(t.Width) + 4, Y(0) + 4), new PointF(X(t.Width) + 4, Y(t.WaterEdgeY)) });
                // River.
                var river = new RectangleF(0, 0, w, Y(t.WaterEdgeY));
                using (var water = new LinearGradientBrush(river, Color.FromArgb(20, 34, 50), Color.FromArgb(28, 62, 76), 90f)) g.FillRectangle(water, river);
                // Quay edge.
                using (var plank = new SolidBrush(Color.FromArgb(88, 72, 62)))
                using (var gap = new Pen(Color.FromArgb(48, 38, 38), 2))
                {
                    g.FillRectangle(plank, X(-MarginX), Y(t.WaterEdgeY) - 8, w, 26);
                    for (float x = 0; x < w; x += 62) g.DrawLine(gap, x, Y(t.WaterEdgeY) - 8, x, Y(t.WaterEdgeY) + 18);
                }
                // Reeds on the far side.
                for (int i = 0; i < 420; i++)
                {
                    float x = r.Next(w), y = Y(t.Height + MarginY - 0.9f) + r.Next(34), tall = 34 + r.Next(50);
                    using (var reed = new Pen(Color.FromArgb(110, 140 + r.Next(40), 156 + r.Next(30), 158), 2)) g.DrawBezier(reed, x, y, x + 2, y - tall * 0.5f, x + 8, y - tall * 0.8f, x + 14, y - tall);
                }
                // Ferry boat.
                float bx = X(2.6f), by = Y(9.5f);
                using (var hull = new SolidBrush(Color.FromArgb(66, 50, 46)))
                using (var inside = new SolidBrush(Color.FromArgb(104, 82, 66)))
                using (var seat = new Pen(Color.FromArgb(66, 50, 46), 8))
                {
                    g.FillClosedCurve(hull, new[] { new PointF(bx - 210, by - 12), new PointF(bx - 120, by + 36), new PointF(bx + 120, by + 36), new PointF(bx + 215, by - 14), new PointF(bx + 110, by - 32), new PointF(bx - 110, by - 32) });
                    g.FillClosedCurve(inside, new[] { new PointF(bx - 168, by - 10), new PointF(bx - 100, by + 20), new PointF(bx + 100, by + 20), new PointF(bx + 170, by - 11), new PointF(bx + 95, by - 23), new PointF(bx - 95, by - 23) });
                    for (int i = -1; i <= 1; i++) g.DrawLine(seat, bx + i * 80, by - 22, bx + i * 80, by + 18);
                }
                foreach (Vec2 l in Lanterns)
                {
                    using (var post = new Pen(Color.FromArgb(52, 42, 44), 7)) g.DrawLine(post, X(l.X), Y(l.Y), X(l.X), Y(l.Y) - 78);
                    using (var paper = new SolidBrush(Color.FromArgb(246, 184, 98))) g.FillEllipse(paper, X(l.X) - 13, Y(l.Y) - 74, 26, 34);
                    using (var cap = new Pen(Color.FromArgb(52, 42, 44), 4)) { g.DrawLine(cap, X(l.X) - 11, Y(l.Y) - 74, X(l.X) + 11, Y(l.Y) - 74); g.DrawLine(cap, X(l.X) - 8, Y(l.Y) - 40, X(l.X) + 8, Y(l.Y) - 40); }
                }
            }
            return b;
        }
    }
}
