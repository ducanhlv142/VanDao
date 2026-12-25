using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using VanDao;

/// <summary>Cuts a painted sheet of loose parts into pieces for the puppet. Sizes are figure pixels per picture pixel, joints are picture pixels.</summary>
static partial class ArtGen
{
    static void Cut(Bitmap sheet, string name, int x0, int y0, int x1, int y1, float jointX, float jointY, float sx, float sy, bool lay = false)
    {
        const float dense = 12; // picture pixels per figure pixel, close to what the painting holds
        x0 -= 3; y0 -= 3; x1 += 4; y1 += 4;
        int w = (int)Math.Ceiling((x1 - x0) * sx * dense), h = (int)Math.Ceiling((y1 - y0) * sy * dense);
        var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(sheet, new Rectangle(0, 0, w, h), new Rectangle(x0, y0, x1 - x0, y1 - y0), GraphicsUnit.Pixel);
        }
        float px = (jointX - x0) * sx * dense, py = (jointY - y0) * sy * dense;
        if (lay) { bmp.RotateFlip(RotateFlipType.Rotate270FlipNone); float t = px; px = py; py = w - t; } // hanging down becomes pointing right
        pieces[name] = new Piece { Picture = bmp, PivotX = px, PivotY = py, Ppu = FigurePpu * dense };
    }

    static void Fit(string folder, string part, string name, int x0, int y0, int x1, int y1, float jointX, float jointY, float sx, float sy, bool lay = false)
    {
        using (var b = new Bitmap(System.IO.Path.Combine(folder, part + ".png")))
        {
            int l = b.Width, t = b.Height, r = 0, d = 0;
            for (int y = 0; y < b.Height; y++)
                for (int x = 0; x < b.Width; x++)
                    if (b.GetPixel(x, y).A > 40) { l = Math.Min(l, x); r = Math.Max(r, x); t = Math.Min(t, y); d = Math.Max(d, y); }
            float kx = (r - l) / (float)(x1 - x0), ky = (d - t) / (float)(y1 - y0);
            Console.WriteLine(part + " " + b.Width + "x" + b.Height + " corner alpha " + b.GetPixel(0, 0).A + ", wider " + kx.ToString("0.00") + ", taller " + ky.ToString("0.00"));
            if (part == "01-Head") // the neck is painted long so it can go under the collar; the head is layered above the collar, so cut it there
                for (int y = t; y <= d; y++)
                    for (int x = l; x <= r; x++)
                    {
                        float over = (y - t) / ky + y0 - (272 + ((x - l) / kx + x0 - 95) * 0.42f);
                        if (over <= 0) continue;
                        Color c = b.GetPixel(x, y);
                        b.SetPixel(x, y, Color.FromArgb((int)(c.A * Math.Max(0, 1 - over)), c));
                    }
            Cut(b, name, l, t, r, d, l + (jointX - x0) * kx, t + (jointY - y0) * ky, sx / kx, sy / ky, lay);
        }
    }

    static void PaintedSheet(string source, string file)
    {
        // Boxes and joints were measured on the one-sheet version; each separate file is fitted to the same box.
        {
            Fit(source, "01-Head", "p_head_side", 73, 126, 219, 323, 142, 160, 0.137f, 0.137f);
            Fit(source, "02-Hair-Front", "hair_p_side", 314, 122, 470, 303, 397, 166, 0.147f, 0.147f);
            Fit(source, "03-Hair-Back", "hair_p_long", 547, 14, 685, 486, 622, 86, 0.125f / 0.6f, 0.125f);
            Fit(source, "04-Torso", "p_torso_side", 845, 81, 991, 473, 916, 345, 0.145f, 0.158f);
            Fit(source, "07-Arm", "p_arm", 1113, 60, 1228, 449, 1172, 90, 0.111f, 0.111f);
            Fit(source, "08-Hand", "p_hand", 1369, 206, 1435, 303, 1402, 240, 0.1f, 0.1f);
            Fit(source, "05-Robe-Front", "p_skirt_side", 37, 524, 226, 986, 160, 535, 0.15f, 0.105f);
            Fit(source, "06-Robe-Back", "p_skirt_far", 295, 521, 515, 982, 419, 535, 0.15f, 0.105f);
            Fit(source, "09-Leg", "p_leg", 598, 505, 735, 992, 664, 540, 0.112f, 0.118f);
            Fit(source, "10-Shoe", "p_boot_side", 836, 743, 1010, 824, 876, 778, 0.1f, 0.1f);
            Fit(source, "11-Sword", "p_sword", 1148, 513, 1201, 990, 1175, 578, 0.138f, 0.138f, true);
            Fit(source, "12-Scabbard", "scabbard", 1373, 560, 1409, 970, 1391, 590, 0.12f, 0.12f);
        }
        var look = new Look { Body = "p", Hair = "p", Scabbard = true, Weapon = "p_sword", Stance = 8, Broad = 1, Tall = 1.06f, Habit = Habit.Scabbard };
        Canvas(file, 2160, 1400, g =>
        {
            void MirrorLong() { Piece h = pieces["hair_p_long"]; h.Picture.RotateFlip(RotateFlipType.RotateNoneFlipX); h.PivotX = h.Picture.Width - h.PivotX; h.Raw = null; }
            void Draw(float x, float y, float scale, Puppet puppet, Pose p)
            {
                Stand(g, x, y, scale);
                Bent(g, pieces["p_skirt_far"], puppet, Slot.Skirt, p.Facing == Facing.Left);
                if (p.Facing == Facing.Left) MirrorLong();
                Person(g, puppet, look, p);
                if (p.Facing == Facing.Left) MirrorLong();
            }
            var still = new Pose { Facing = Facing.Right, Time = 1, HasBlade = true, BladeAngle = Puppet.RestAngle(Facing.Right) };
            var one = new Puppet();
            one.Solve(still, look, 0);
            Draw(330, 800, 5.2f, one, still);
            for (int r = 0; r < 3; r++)
            {
                bool slash = r == 2;
                Facing f = r == 1 ? Facing.Left : Facing.Right;
                var puppet = new Puppet();
                int shown = 0, wanted = slash ? 7 : 4;
                for (int tick = 0; tick < 400 && shown < wanted; tick++)
                {
                    float t = tick / 120f;
                    var p = new Pose { Facing = f, Time = t, HasBlade = true, BladeAngle = Puppet.RestAngle(f), Moving = !slash, Stride = t * 16.8f };
                    if (slash) { float s = t - 0.5f; if (s >= 0 && s < 0.6f) Swing.Pose(ref p, 0, s < 0.12f ? s / 0.12f : -1, s >= 0.12f ? (s - 0.12f) / 0.12f : -1); }
                    puppet.Solve(p, look, slash ? 0 : (f == Facing.Left ? -4 : 4) * t);
                    if (!(slash ? tick == 62 || tick == 70 || tick == 74 || tick == 78 || tick == 82 || tick == 90 || tick == 140 : tick >= 120 && tick % 11 == 0)) continue;
                    if (slash) Draw(190 + 300 * shown++, 1350, 2.9f, puppet, p); else Draw(840 + 360 * shown++, 400 + 420 * r, 2.7f, puppet, p);
                }
            }
        });
    }
}
