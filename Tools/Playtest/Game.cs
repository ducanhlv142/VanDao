using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Text;
using System.Windows.Forms;
using VanDao.Core;

namespace VanDao.Playtest
{
    enum Screen { Help, Play, Pause, Wardrobe, Talk }

    /// <summary>Input, screens and HUD around one session. The window only forwards keys, mouse and time to it.</summary>
    sealed class Game
    {
        readonly CombatTuning tuning;
        readonly AbilityDef skill;
        readonly CosmeticCatalog catalog;
        readonly Dictionary<string, string> text = new Dictionary<string, string>();
        readonly SaveStore store;
        readonly HashSet<Keys> held = new HashSet<Keys>();
        readonly Font title = new Font("Palatino Linotype", 44, FontStyle.Bold, GraphicsUnit.Pixel);
        readonly Font head = new Font("Segoe UI Semibold", 24, GraphicsUnit.Pixel);
        readonly Font body = new Font("Segoe UI", 19, GraphicsUnit.Pixel);
        readonly Font small = new Font("Segoe UI", 15, GraphicsUnit.Pixel);

        public GameSession Session { get; private set; }
        public Scene Scene { get; }
        public FrameStats Stats { get; } = new FrameStats();
        public Screen Screen = Screen.Help;
        public bool ShowStats, QuitRequested;
        /// <summary>Replaces the player's hands in benchmarks.</summary>
        public Func<World, PlayerInput> Autopilot;

        Command press;
        PointF mouse;
        double carry;
        bool saveWaiting;
        string message = "";
        float messageLeft, endDelay;
        float alpha = 1, frameDt;

        public Game(string dataDir, string savePath)
        {
            string Read(string f) => File.ReadAllText(Path.Combine(dataDir, f), Encoding.UTF8);
            tuning = CombatTuning.Parse(Read("combat.p0.json"));
            Dictionary<string, AbilityDef> abilities = AbilityDef.ParseAll(Read("abilities.p0.json"));
            skill = abilities["sword.returning_wind"];
            catalog = CosmeticCatalog.Parse(Read("cosmetics.p0.json"), abilities);
            foreach (var kv in (Dictionary<string, object>)Json.Parse(Read("text.vi.json"))) text[kv.Key] = (string)kv.Value;
            store = new SaveStore(savePath, tuning, skill);
            Scene = new Scene(tuning, catalog);
            Session = new GameSession { World = new World(tuning, skill) };
            Scene.Reset(World);
        }

        public World World => Session.World;
        string T(string key) => text.TryGetValue(key, out string v) ? v : "[" + key + "]";
        void Say(string m, float seconds = 3) { message = m; messageLeft = seconds; }

        /// <summary>A retry is a new world with the same clothes. Nothing from the old fight is carried over.</summary>
        public void Restart()
        {
            Session = new GameSession { World = new World(tuning, skill), Appearance = Session.Appearance };
            Begin();
        }

        void Begin()
        {
            press = Command.None;
            carry = 0;
            saveWaiting = false;
            endDelay = 0;
            Scene.Reset(World);
            Screen = Screen.Play;
        }

        void RequestSave()
        {
            if (!World.PlayerAlive) { Say("Không thể lưu khi đã gục."); return; }
            if (!World.IsSafePoint) { saveWaiting = true; Say("Đang đợi điểm an toàn để lưu...", 60); return; }
            saveWaiting = false;
            try { store.Save(Session); Say("Đã lưu."); }
            catch (NewerSaveException) { Say("Không ghi đè: tệp lưu thuộc phiên bản mới hơn.", 6); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Say("Lưu thất bại, bản cũ vẫn còn: " + e.Message, 8); }
        }

        void Load()
        {
            try
            {
                LoadResult r = store.Load();
                if (r == null) { Say("Chưa có bản lưu."); return; }
                Session = r.Session;
                Begin();
                Say(r.FromBackup ? "Tệp lưu chính bị hỏng, đã nạp bản dự phòng." : "Đã nạp bản lưu.", r.FromBackup ? 8 : 3);
            }
            catch (NewerSaveException) { Say("Tệp lưu thuộc phiên bản mới hơn, chưa đọc được.", 6); }
            catch (Exception e) when (e is DataException || e is IOException || e is UnauthorizedAccessException) { Say("Không đọc được bản lưu: " + e.Message, 8); }
        }

        // ---- input ----

        public void ReleaseAll() { held.Clear(); press = Command.None; }
        public void FocusLost() { ReleaseAll(); if (Screen == Screen.Play && Autopilot == null) Screen = Screen.Pause; }
        public void MouseMoved(Point p) => mouse = p;
        public void KeyUp(Keys k) => held.Remove(k);

        public void MouseDown(MouseButtons b)
        {
            if (Screen == Screen.Help) { Screen = Screen.Play; return; }
            if (Screen != Screen.Play) return;
            if (b == MouseButtons.Left) press = Command.Slash;
            if (b == MouseButtons.Right) press = Command.Skill;
        }

        void Open(Screen s) { Screen = s; press = Command.None; }

        public void KeyDown(Keys k)
        {
            if (!held.Add(k)) return; // Windows repeats held keys
            if (k == Keys.F3) { ShowStats = !ShowStats; return; }
            if (k == Keys.F4) { Scene.Heavy = !Scene.Heavy; Stats.Reset(); Say(Scene.Heavy ? "Cảnh nhiều hiệu ứng" : "Cảnh sạch"); return; }
            if (k == Keys.F2) { Scene.ShowShapes = !Scene.ShowShapes; return; }
            if (k == Keys.F5) { RequestSave(); return; }
            if (k == Keys.F9) { Load(); return; }
            AppearanceRecipe a = Session.Appearance;
            switch (Screen)
            {
                case Screen.Help:
                    Open(Screen.Play);
                    break;
                case Screen.Play:
                    if (k == Keys.Escape) Open(Screen.Pause);
                    else if (k == Keys.F1) Open(Screen.Help);
                    else if (k == Keys.R && (!World.PlayerAlive || !World.DuelistAlive || World.Duelist == DuelistState.Peace)) Restart();
                    else if (k == Keys.Tab) { a.OuterId = catalog.NextPart("outer", a.OuterId); a.HairId = catalog.NextPart("hair", a.HairId); }
                    else if (k == Keys.I && World.PlayerAlive) { if (World.IsSafePoint) Open(Screen.Wardrobe); else Say("Đang giao tranh. Dùng Tab để đổi đồ thử."); }
                    else if (k == Keys.E && World.CanTendLamp) press = Command.Tend;
                    else if (k == Keys.E && World.CanTalkToFerryman) Open(Screen.Talk);
                    else if (k == Keys.Space) press = Command.Dash;
                    break;
                case Screen.Pause:
                    if (k == Keys.Escape) Open(Screen.Play);
                    else if (k == Keys.R) Restart();
                    else if (k == Keys.Q) QuitRequested = true;
                    break;
                case Screen.Wardrobe:
                    if (k == Keys.D1) a.OuterId = catalog.NextPart("outer", a.OuterId);
                    else if (k == Keys.D2) a.HairId = catalog.NextPart("hair", a.HairId);
                    else if (k == Keys.D3) a.ReturningWindSkinId = catalog.NextSkin(a.ReturningWindSkinId);
                    else if (k == Keys.I || k == Keys.Escape) Open(Screen.Play);
                    break;
                case Screen.Talk:
                    if (k == Keys.E || k == Keys.Escape) Open(Screen.Play);
                    break;
            }
        }

        PlayerInput ReadInput()
        {
            if (Autopilot != null) return Autopilot(World);
            float Axis(Keys plus, Keys minus) => (held.Contains(plus) ? 1 : 0) - (held.Contains(minus) ? 1 : 0);
            var i = new PlayerInput { Move = new Vec2(Axis(Keys.D, Keys.A), Axis(Keys.W, Keys.S)), AimPoint = Scene.ToWorld(mouse), Press = press };
            press = Command.None;
            return i;
        }

        // ---- time ----

        public void Update(double dt)
        {
            dt = Math.Min(dt, 0.1); // after a long stall the fight continues instead of jumping ahead
            frameDt = (float)dt;
            messageLeft -= frameDt;
            if (Screen != Screen.Play) return;
            carry += dt * 1000;
            while (carry >= World.TickMs)
            {
                carry -= World.TickMs;
                Scene.BeforeTick(World);
                World.Tick(ReadInput());
                Scene.AfterTick(World, Session.Appearance);
                foreach (GameEvent e in World.Events)
                {
                    string bark = e.Kind == EventKind.DuelistLeftForLamp ? "lamp_out" : e.Kind == EventKind.DuelistBetrayed ? "betrayed" : e.Kind == EventKind.DuelistMadePeace ? "peace"
                        : e.Kind == EventKind.LampLit && e.Tag == World.DuelistId ? "lamp_relit" : null;
                    if (bark != null) Scene.Speak(T("bark.duelist." + bark), bark == "peace" ? 6 : 2.5f);
                    if (e.Kind == EventKind.CommandRefused) Say(e.Tag == "sword_away" ? "Kiếm chưa về tay." : e.Tag == "no_qi" ? "Không đủ linh lực." : "Chiêu đang hồi.", 1.2f);
                }
            }
            alpha = (float)(carry / World.TickMs);
            if (!World.PlayerAlive || !World.DuelistAlive) endDelay += frameDt;
            if (saveWaiting && !World.PlayerAlive) { saveWaiting = false; Say("Đã hủy lệnh lưu."); }
            if (saveWaiting && World.IsSafePoint) RequestSave();
        }

        // ---- drawing ----

        public void Render(Graphics g, Size size)
        {
            float dt = Screen == Screen.Play ? frameDt : 0;
            Scene.Advance(World, Session.Appearance, dt);
            Scene.Draw(g, size, World, Session.Appearance, alpha, dt);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            GraphicsState saved = g.Save();
            float k = size.Height / 900f, w = size.Width / k;
            g.ScaleTransform(k, k);
            DrawHud(g, w);
            switch (Screen)
            {
                case Screen.Help: DrawHelp(g, w); break;
                case Screen.Pause: Panel(g, w, "Tạm dừng", "Esc   Chơi tiếp\nR   Chơi lại từ đầu\nF5   Lưu        F9   Nạp\nF1   Hướng dẫn (khi đang chơi)\nQ   Thoát"); break;
                case Screen.Wardrobe: DrawWardrobe(g, w); break;
                case Screen.Talk: DrawTalk(g, w); break;
            }
            if (ShowStats) Box(g, new RectangleF(w - 500, 16, 484, 132), Stats.Text() + $"\nCảnh {(Scene.Heavy ? "nhiều hiệu ứng" : "sạch")}   {size.Width}×{size.Height}   hạt {Scene.ParticleCount}   vệt máu {Scene.StainCount}", small);
            g.Restore(saved);
        }

        static readonly StringFormat center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

        void Text(Graphics g, string s, Font f, Color c, float x, float y)
        {
            using (var shade = new SolidBrush(Color.FromArgb(190, 6, 8, 14))) g.DrawString(s, f, shade, x + 1.5f, y + 1.5f);
            using (var b = new SolidBrush(c)) g.DrawString(s, f, b, x, y);
        }

        void Box(Graphics g, RectangleF r, string s, Font f)
        {
            using (var back = new SolidBrush(Color.FromArgb(205, 14, 18, 28))) g.FillRectangle(back, r);
            using (var b = new SolidBrush(Color.FromArgb(230, 226, 212))) g.DrawString(s, f, b, new RectangleF(r.X + 14, r.Y + 10, r.Width - 28, r.Height - 16));
        }

        static void Bar(Graphics g, float x, float y, float w, float h, float value, Color c)
        {
            using (var back = new SolidBrush(Color.FromArgb(205, 12, 14, 22))) g.FillRectangle(back, x - 3, y - 3, w + 6, h + 6);
            using (var fill = new SolidBrush(c)) g.FillRectangle(fill, x, y, w * Math.Max(0, Math.Min(1, value)), h);
        }

        static readonly Color Paper = Color.FromArgb(238, 232, 214);

        void DrawHud(Graphics g, float w)
        {
            Bar(g, 28, 812, 320, 20, World.PlayerHp / (float)tuning.PlayerMaxHp, Color.FromArgb(182, 44, 44));
            Text(g, $"Máu {World.PlayerHp}/{tuning.PlayerMaxHp}", small, Paper, 34, 811);
            Bar(g, 28, 846, 260, 14, World.QiMilli / (tuning.MaxQi * 1000f), Color.FromArgb(70, 168, 170));
            Text(g, $"Linh lực {World.QiMilli / 1000}/{tuning.MaxQi}", small, Paper, 34, 842);
            if (World.Wounds.Count > 0) Text(g, $"Vết chém: {World.Wounds.Count}", small, Color.FromArgb(236, 132, 120), 360, 811);

            Slot(g, w / 2 - 190, "Trái", "Chém", 0, World.Sword == SwordLeg.None);
            Slot(g, w / 2 - 60, "Phải", T(skill.NameKey), (World.SkillReadyMs - World.TimeMs) / (float)skill.CooldownMs, World.QiMilli >= skill.QiCost * 1000);
            Slot(g, w / 2 + 70, "Space", "Lướt", (World.DashReadyMs - World.TimeMs) / (float)tuning.DashCooldownMs, true);

            if (World.DuelistAlive && World.Duelist != DuelistState.Idle && World.Duelist != DuelistState.Peace)
            {
                Text(g, "Kẻ chặn bến", small, Paper, w / 2 - 200, 22);
                Bar(g, w / 2 - 200, 46, 400, 14, World.DuelistHp / (float)tuning.DuelistMaxHp, Color.FromArgb(206, 122, 58));
            }
            if (messageLeft > 0) Banner(g, w, 700, message, body);
            else if (Screen == Screen.Play && World.CanTendLamp && World.Action == PlayerAction.None) Banner(g, w, 700, "E   Thắp lại đèn", body);
            else if (Screen == Screen.Play && World.CanTalkToFerryman) Banner(g, w, 700, "E   Nói chuyện với " + T("npc.luc_nghi"), body);
            if (endDelay > 0.8f && Screen == Screen.Play)
            {
                if (!World.PlayerAlive) Banner(g, w, 330, "Ngươi gục ở Bến Tro.   R để chơi lại", head);
                else if (endDelay < 7) Banner(g, w, 120, "Kẻ chặn bến đã ngã.   Đến gặp Lục Nghi ở mép nước, hoặc R để đấu lại", body);
            }
        }

        void Slot(Graphics g, float x, string key, string name, float cooling, bool ready)
        {
            using (var back = new SolidBrush(Color.FromArgb(200, 16, 20, 32))) g.FillRectangle(back, x, 812, 120, 56);
            if (cooling > 0) using (var c = new SolidBrush(Color.FromArgb(150, 82, 92, 112))) g.FillRectangle(c, x, 812, 120 * Math.Min(1, cooling), 56);
            Text(g, key, small, Color.FromArgb(186, 164, 116), x + 8, 814);
            Text(g, name, small, ready && cooling <= 0 ? Paper : Color.FromArgb(134, 138, 148), x + 8, 838);
        }

        void Banner(Graphics g, float w, float y, string s, Font f)
        {
            SizeF m = g.MeasureString(s, f, (int)w - 100);
            var r = new RectangleF(w / 2 - m.Width / 2 - 22, y, m.Width + 44, m.Height + 18);
            using (var back = new SolidBrush(Color.FromArgb(205, 14, 18, 28))) g.FillRectangle(back, r);
            using (var b = new SolidBrush(Paper)) g.DrawString(s, f, b, r, center);
        }

        void Panel(Graphics g, float w, string heading, string content)
        {
            using (var dim = new SolidBrush(Color.FromArgb(130, 6, 8, 14))) g.FillRectangle(dim, 0, 0, w, 900);
            Text(g, heading, title, Paper, w / 2 - 260, 250);
            Box(g, new RectangleF(w / 2 - 260, 320, 520, 190), content, body);
        }

        void DrawHelp(Graphics g, float w)
        {
            using (var dim = new SolidBrush(Color.FromArgb(150, 6, 8, 14))) g.FillRectangle(dim, 0, 0, w, 900);
            Text(g, "Vạn Đạo – Nợ Trần", title, Paper, w / 2 - 330, 130);
            Text(g, "Bản thử P0 với hình tạm, chưa phải cảnh Unity", body, Color.FromArgb(206, 170, 108), w / 2 - 326, 190);
            Box(g, new RectangleF(w / 2 - 330, 236, 660, 440),
                "WASD   Di chuyển\nChuột   Ngắm\nTrái   Chém\nPhải   Kiếm Hồi Phong. Đổi chỗ để đường về cắt qua địch\nSpace   Lướt. Né ngay trước khi đòn rơi xuống\nE   Nói chuyện, tương tác        I   Tủ đồ        Tab   Đổi bộ đồ thử\nF5   Lưu        F9   Nạp        Esc   Tạm dừng\nF2   Hiện vùng chạm   F3   Số đo   F4   Cảnh sạch hoặc nhiều hiệu ứng\n\nHình quạt cam là đòn sắp tới. Viền chuyển trắng nghĩa là hướng đòn đã khóa.\nCột chặn được đòn đánh và tầm nhìn.", body);
            Text(g, "Bấm phím bất kỳ để vào bến", head, Paper, w / 2 - 160, 700);
        }

        void DrawWardrobe(Graphics g, float w)
        {
            using (var dim = new SolidBrush(Color.FromArgb(165, 6, 8, 14))) g.FillRectangle(dim, 0, 0, w, 900);
            AppearanceRecipe a = Session.Appearance;
            Text(g, "Tủ đồ thử", title, Paper, 120, 110);
            Look look = Scene.PlayerLook(catalog, a);
            string[] names = { "Trước", "Sau", "Trái", "Phải" };
            for (int i = 0; i < 4; i++)
            {
                var p = new Pose { Facing = (Facing)i, HasBlade = true, BladeAngle = i == 2 ? 2.45f : i == 0 ? 2.1f : i == 1 ? 0.9f : 0.7f };
                Figure.Shadow(g, 230 + i * 210, 520, 2);
                Figure.Draw(g, 230 + i * 210, 520, 2, look, p);
                Text(g, names[i], small, Paper, 210 + i * 210, 546);
            }
            string Name(string id) => T("part." + id);
            Box(g, new RectangleF(120, 600, 860, 170),
                $"1   Áo ngoài: {Name(catalog.ResolvePart("outer", a.OuterId))}\n2   Tóc: {Name(catalog.ResolvePart("hair", a.HairId))}\n3   Diện mạo Kiếm Hồi Phong: {T(a.ReturningWindSkinId)}\n\nNgoại hình không đổi sát thương, tầm đánh hay thời gian.   I để đóng", body);
        }

        void DrawTalk(Graphics g, float w)
        {
            using (var dim = new SolidBrush(Color.FromArgb(110, 6, 8, 14))) g.FillRectangle(dim, 0, 0, w, 900);
            var frame = new RectangleF(150, 470, 300, 300);
            using (var back = new SolidBrush(Color.FromArgb(235, 24, 32, 44))) g.FillRectangle(back, frame);
            Region clip = g.Clip;
            g.SetClip(frame, CombineMode.Intersect);
            // Close-up of the same figure, so the portrait can never show a different person.
            Figure.Draw(g, 300, 1040, 4.4f, Scene.FerrymanLook, new Pose { Facing = Facing.Down });
            g.Clip = clip;
            using (var edge = new Pen(Color.FromArgb(176, 140, 84), 3)) g.DrawRectangle(edge, frame.X, frame.Y, frame.Width, frame.Height);
            Text(g, T("npc.luc_nghi"), head, Color.FromArgb(222, 188, 124), 480, 560);
            Box(g, new RectangleF(474, 602, w - 474 - 150, 168), T(FerrymanTalk.LineKey(World.FerrymanMemories)) + "\n\nE   Kết thúc", body);
        }
    }
}
