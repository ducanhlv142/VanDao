using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using VanDao.Core;

namespace VanDao.Playtest
{
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            string dir = AppDomain.CurrentDomain.BaseDirectory, data = Path.Combine(dir, "Data");
            Application.EnableVisualStyles();
            try
            {
                if (args.Length == 2 && args[0] == "--check") return Checks.Run(data, args[1]);
                var game = new Game(data, Path.Combine(dir, "Saves", "slot1.json"));
                using (var window = new Window(game)) Application.Run(window);
                return 0;
            }
            catch (Exception e) when (e is DataException || e is IOException)
            {
                MessageBox.Show(e.Message, "Vạn Đạo – Nợ Trần", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
        }
    }

    sealed class Window : Form
    {
        [StructLayout(LayoutKind.Sequential)] struct Msg { public IntPtr Hwnd; public uint Message; public IntPtr W, L; public uint Time; public Point P; }
        [DllImport("user32.dll")] static extern bool PeekMessage(out Msg m, IntPtr h, uint min, uint max, uint remove);
        [DllImport("dwmapi.dll")] static extern int DwmFlush();

        readonly Game game;
        readonly Stopwatch clock = Stopwatch.StartNew();
        Graphics target; // the buffer draws through this, so it must live as long as the buffer
        BufferedGraphics buffer;
        double last;

        public Window(Game game)
        {
            this.game = game;
            Text = "Vạn Đạo – Nợ Trần · bản thử P0 (hình tạm)";
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1600, 900);
            MinimumSize = new Size(960, 580);
            BackColor = Color.Black;
            KeyPreview = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.Opaque, true);
            Application.Idle += OnIdle;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { Application.Idle -= OnIdle; DropBuffer(); }
            base.Dispose(disposing);
        }

        void OnIdle(object sender, EventArgs e)
        {
            while (!IsDisposed && !PeekMessage(out _, IntPtr.Zero, 0, 0, 0)) Frame();
        }

        void Frame()
        {
            if (WindowState == FormWindowState.Minimized || ClientSize.Width < 1 || ClientSize.Height < 1) { System.Threading.Thread.Sleep(30); last = clock.Elapsed.TotalSeconds; return; }
            if (buffer == null) { target = CreateGraphics(); buffer = BufferedGraphicsManager.Current.Allocate(target, ClientRectangle); }
            double now = clock.Elapsed.TotalSeconds, dt = now - last;
            last = now;
            game.Update(dt);
            game.Render(buffer.Graphics, ClientSize);
            buffer.Render();
            double work = clock.Elapsed.TotalSeconds - now;
            if (DwmFlush() != 0) System.Threading.Thread.Sleep(8);
            game.Stats.Add(dt * 1000, work * 1000);
            if (game.QuitRequested) Close();
        }

        protected override void OnPaint(PaintEventArgs e) { }
        protected override void OnResize(EventArgs e) { base.OnResize(e); DropBuffer(); }
        void DropBuffer() { buffer?.Dispose(); target?.Dispose(); buffer = null; target = null; }
        protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); game.FocusLost(); }
        protected override void OnMouseMove(MouseEventArgs e) => game.MouseMoved(e.Location);
        protected override void OnMouseDown(MouseEventArgs e) { game.MouseMoved(e.Location); game.MouseDown(e.Button); }
        protected override void OnKeyUp(KeyEventArgs e) => game.KeyUp(e.KeyCode);
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            Keys k = keyData & Keys.KeyCode;
            if (k == Keys.F4 && (keyData & Keys.Alt) != 0) return base.ProcessCmdKey(ref msg, keyData);
            game.KeyDown(k); // here rather than OnKeyDown, so Tab, Space and Esc arrive too
            return true;
        }
    }

    /// <summary>A repeatable fight for screenshots: depends only on the world clock.</summary>
    static class Script
    {
        public static PlayerInput Fight(World w)
        {
            long t = w.TimeMs;
            float gap = Vec2.Distance(w.PlayerPos, w.DuelistPos);
            Command c = t % 2800 == 300 ? Command.Skill : t % 1700 == 900 ? Command.Dash : t % 1400 == 700 && gap < 1.6f ? Command.Slash : Command.None;
            Vec2 to = (w.DuelistPos - w.PlayerPos).NormalizedOr(Vec2.Zero);
            return new PlayerInput { AimPoint = w.DuelistPos, Press = c, Move = gap > 2.4f ? to : new Vec2(-to.Y, to.X) * 0.8f };
        }
    }

    /// <summary>Drives the real game class through its key handlers without a window and writes screenshots.</summary>
    static class Checks
    {
        static readonly Size View = new Size(1600, 900);

        public static int Run(string data, string outDir)
        {
            Directory.CreateDirectory(outDir);
            var report = new StringBuilder();
            int failed = 0;
            void Check(bool ok, string what) { report.AppendLine((ok ? "PASS  " : "FAIL  ") + what); if (!ok) failed++; }
            string save = Path.Combine(outDir, "check-save", "slot1.json");
            if (Directory.Exists(Path.GetDirectoryName(save))) Directory.Delete(Path.GetDirectoryName(save), true);

            using (var bmp = new Bitmap(View.Width, View.Height, PixelFormat.Format32bppPArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                Game game = null;
                void Frames(int n) { for (int i = 0; i < n; i++) { game.Update(1 / 60.0); game.Render(g, View); } }
                void Shot(string name) { game.Render(g, View); bmp.Save(Path.Combine(outDir, name + ".png"), ImageFormat.Png); }
                void Tap(Keys k) { game.KeyDown(k); game.KeyUp(k); }
                void Until(Func<World, bool> stop, int frames = 3600) { for (int i = 0; i < frames && !stop(game.World); i++) Frames(1); }

                game = new Game(data, save);
                Frames(2);
                Shot("01-huong-dan");
                Tap(Keys.Enter);
                Check(game.Screen == Screen.Play, "Rời màn hướng dẫn");
                Tap(Keys.I);
                game.MouseDown(MouseButtons.Left);
                Tap(Keys.D1); Tap(Keys.D2); Tap(Keys.D3);
                Frames(2);
                Shot("03-tu-do");
                Check(game.Session.Appearance.OuterId == "outer.wide_sleeve" && game.Session.Appearance.HairId == "hair.topknot", "Tủ đồ đổi áo và tóc");
                Tap(Keys.I);
                Frames(3);
                Check(game.Screen == Screen.Play && game.World.Action == PlayerAction.None, "Bấm chuột trong tủ đồ không gây chém");
                game.ReleaseAll();
                Vec2 from = game.World.PlayerPos;
                game.KeyDown(Keys.D);
                Frames(30);
                Check(Math.Abs(game.World.PlayerPos.X - from.X - 2) < 0.1f, "Giữ D nửa giây đi 2 đơn vị");
                Tap(Keys.Escape);
                Vec2 paused = game.World.PlayerPos;
                Frames(30);
                Check(game.World.PlayerPos.Equals(paused), "Tạm dừng khóa di chuyển");
                Shot("02-tam-dung");
                Tap(Keys.Escape);
                game.KeyUp(Keys.D);

                foreach (bool heavy in new[] { false, true })
                {
                    game.Restart();
                    game.Scene.Heavy = heavy;
                    game.Autopilot = Script.Fight;
                    Until(w => w.Duelist == DuelistState.Telegraph && w.DuelistElapsedMs >= 300);
                    Shot(heavy ? "05-bao-don-nhieu-hieu-ung" : "04-bao-don-canh-sach");
                }
                Until(w => w.DuelistLocked);
                Shot("06-khoa-huong");
                foreach (string skin in new[] { "skin.returning_wind.ink_tide", "skin.returning_wind.snow_crane" })
                {
                    game.Restart();
                    game.Session.Appearance.ReturningWindSkinId = skin;
                    Until(w => w.Sword == SwordLeg.Back);
                    Frames(8);
                    Shot(skin.EndsWith("ink_tide") ? "07-skin-mac-trieu" : "08-skin-hac-tuyet");
                }

                // Lose, retry three times: the same fight must give the same events every time.
                string firstLog = null;
                bool same = true;
                for (int round = 0; round < 3; round++)
                {
                    game.Autopilot = w => new PlayerInput { AimPoint = w.DuelistPos, Move = w.Duelist == DuelistState.Idle ? new Vec2(1, 0) : Vec2.Zero };
                    game.Restart();
                    var log = new StringBuilder();
                    for (int i = 0; i < 3600 && game.World.PlayerAlive; i++) { Frames(1); foreach (GameEvent e in game.World.Events) log.AppendLine(e.ToString()); }
                    Check(!game.World.PlayerAlive && game.World.Wounds.Count == 4, "Lần " + (round + 1) + ": đứng yên thua sau bốn lần trúng");
                    firstLog = firstLog ?? log.ToString();
                    same &= firstLog == log.ToString();
                }
                Check(same, "Ba lần chơi lại cho cùng nhật ký, không nhân đôi địch hay sự kiện");
                Frames(90);
                Shot("09-thua");
                Tap(Keys.R);
                Check(game.World.PlayerAlive && game.World.TimeMs == 0 && game.World.DuelistHp == 80, "R sau khi thua mở trận mới");

                // Win in front of Luc Nghi after one wound, walk over, talk, save, load in a fresh game.
                game.Autopilot = w =>
                {
                    float gap = Vec2.Distance(w.PlayerPos, w.DuelistPos);
                    if (w.Duelist == DuelistState.Idle) return new PlayerInput { AimPoint = w.DuelistPos, Move = new Vec2(1, 0) };
                    if (w.PlayerPos.X > 4.5f && w.Wounds.Count == 0) return new PlayerInput { AimPoint = w.DuelistPos, Move = new Vec2(-1, 0.45f) };
                    return new PlayerInput { AimPoint = w.DuelistPos, Move = gap > 1.3f && w.Wounds.Count > 0 ? (w.DuelistPos - w.PlayerPos).NormalizedOr(Vec2.Zero) : Vec2.Zero, Press = w.Wounds.Count > 0 && gap < 1.5f && w.Action == PlayerAction.None ? Command.Slash : Command.None };
                };
                Until(w => w.Duelist != DuelistState.Idle);
                Tap(Keys.F5);
                Frames(1);
                Check(!File.Exists(save), "F5 giữa trận chờ điểm an toàn");
                Until(w => !w.DuelistAlive);
                Until(w => w.IsSafePoint);
                Frames(2);
                Check(File.Exists(save), "Tự lưu khi trận kết thúc");
                Shot("10-thang");
                game.Autopilot = w => new PlayerInput { AimPoint = new Vec2(2.4f, 7.9f), Move = Vec2.Distance(w.PlayerPos, new Vec2(3.2f, 7.4f)) > 0.1f ? (new Vec2(3.2f, 7.4f) - w.PlayerPos).NormalizedOr(Vec2.Zero) : Vec2.Zero };
                Until(w => w.CanTalkToFerryman && Vec2.Distance(w.PlayerPos, new Vec2(3.2f, 7.4f)) < 0.15f, 900);
                Tap(Keys.E);
                Check(game.Screen == Screen.Talk && FerrymanTalk.LineKey(game.World.FerrymanMemories) == "talk.luc_nghi.saw_kill", "Lục Nghi nói theo điều đã thấy");
                Shot("11-luc-nghi");
                Tap(Keys.E);
                Tap(Keys.F5);
                string before = SaveCodec.Write(game.Session);
                game = new Game(data, save);
                Tap(Keys.F9);
                Check(SaveCodec.Write(game.Session) == before && !game.World.DuelistAlive && game.World.Wounds.Count == 1, "Mở lại game và nạp đúng trạng thái");
                game.ShowStats = true;
                Frames(70);
                Shot("12-sau-khi-nap");

                // The lamp: put it out with the flying sword, then light it again before he does.
                game.Restart();
                var spot = new Vec2(8.6f, 7.4f);
                game.Autopilot = w => new PlayerInput
                {
                    AimPoint = new Vec2(9.4f, 8.1f), Press = w.LampLit && w.Duelist != DuelistState.Peace && Vec2.Distance(w.PlayerPos, new Vec2(9.4f, 8.1f)) < 5.5f ? Command.Skill : w.CanTendLamp ? Command.Tend : Command.None,
                    Move = Vec2.Distance(w.PlayerPos, spot) > 0.15f ? (spot - w.PlayerPos).NormalizedOr(Vec2.Zero) : Vec2.Zero
                };
                Until(w => w.Action == PlayerAction.TendLamp && w.ActionElapsedMs > 500, 1200);
                Shot("14-thap-lai-den");
                Until(w => w.Duelist == DuelistState.Peace, 1200);
                Frames(20);
                Shot("15-ha-dao");
                Check(game.World.Duelist == DuelistState.Peace && game.World.TimeMs < 60000, "Thắp lại đèn làm kẻ chặn bến thôi đánh, thử được dưới một phút (" + game.World.TimeMs / 1000.0 + " giây)");

                // Four facings, two outfits, two hair styles while running, slashing, dashing, dead.
                using (var sheet = new Bitmap(1600, 1240, PixelFormat.Format32bppPArgb))
                using (Graphics s = Graphics.FromImage(sheet))
                {
                    s.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    s.Clear(Color.FromArgb(58, 64, 82));
                    CosmeticCatalog cat = CosmeticCatalog.Parse(File.ReadAllText(Path.Combine(data, "cosmetics.p0.json")), AbilityDef.ParseAll(File.ReadAllText(Path.Combine(data, "abilities.p0.json"))));
                    for (int row = 0; row < 8; row++)
                        for (int col = 0; col < 12; col++)
                        {
                            var look = new AppearanceRecipe { OuterId = row < 4 ? "outer.ferry_short" : "outer.wide_sleeve", HairId = row % 4 < 2 == row < 4 ? "hair.loose_long" : "hair.topknot" };
                            int f = row % 4, pose = col / 2;
                            float aim = f == 0 ? 1.57f : f == 1 ? -1.57f : f == 2 ? 3.14f : 0;
                            var p = new Pose { Facing = (Facing)f, HasBlade = pose != 4, Stride = col * 1.57f, Moving = pose == 1 || pose == 2, Fallen = pose == 5 ? 0.5f + 0.5f * (col % 2) : 0, Reaching = pose == 3, Wounds = pose == 5 ? 2 : 0 };
                            p.BladeAngle = pose == 3 ? aim - 1 + col % 2 * 2 : f == 2 ? 2.45f : f == 0 ? 2.1f : f == 1 ? 0.9f : 0.7f;
                            Figure.Draw(s, 70 + col * 130, 142 + row * 152, 1, Scene.PlayerLook(cat, look), p);
                        }
                    sheet.Save(Path.Combine(outDir, "13-phuc-trang-bon-huong.png"), ImageFormat.Png);
                }
            }
            report.AppendLine(failed == 0 ? "\nTất cả đạt" : "\nKhông đạt: " + failed);
            File.WriteAllText(Path.Combine(outDir, "check.txt"), report.ToString(), new UTF8Encoding(false));
            return failed == 0 ? 0 : 1;
        }
    }
}
