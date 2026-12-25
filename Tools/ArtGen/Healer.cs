using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

/// <summary>Diep Tao, cut from her own three-view painting. Only what her near arm hides in profile is repainted.</summary>
static partial class ArtGen
{
    static void Healer(string folder)
    {
        const string n = "healer";
        using (var raw = new Bitmap(System.IO.Path.Combine(folder, "diep-tao.png")))
        using (Bitmap b = Crisp(raw))
        {
            Canvas2 Area(int x0, int y0, int x1, int y1, string outline) => new Canvas2(b, x0, y0, x1, y1).Keep(outline).Whole();
            const float head = 0.15f, wide = 0.15f, trunk = 0.17f, fall = 0.125f;

            // ---- front ----
            Area(190, 145, 320, 316, "M 192 146 L 316 146 L 316 262 L 305 300 L 288 298 L 284 268 L 281 281 L 259 313 L 234 281 L 232 268 L 226 298 L 212 300 L 192 262 Z").Cut(n + "_head_front", 258, 179, head, head);
            Area(176, 274, 360, 548, "M 233 277 L 259 312 L 282 277 L 302 300 L 341 318 L 336 350 L 320 385 L 318 405 L 309 440 L 313 456 L 338 436 L 348 462 L 336 478 L 350 508 L 350 545 L 308 546 L 296 487 L 203 487 L 206 455 L 210 440 L 199 405 L 196 385 L 184 350 L 180 318 L 214 302 Z").Cut(n + "_torso_front", 259, 480, wide, trunk);
            Area(126, 470, 392, 730, "M 205 474 L 312 474 L 352 545 L 372 610 L 385 676 L 373 684 L 365 677 L 351 677 L 335 684 L 298 693 L 294 707 L 268 728 L 265 696 L 240 693 L 200 685 L 163 675 L 150 675 L 141 685 L 128 673 L 146 600 L 165 545 Z").Cut(n + "_skirt_front", 259, 480, wide, fall);
            Limb2(b, n + "_arm_front", "M 178 316 L 196 326 L 199 384 L 197 405 L 192 444 L 181 494 L 158 510 L 137 564 L 110 560 L 118 480 L 114 472 L 132 430 L 146 392 L 155 350 L 165 328 Z", 184, 332, 124, 558, 39, 0.15f);
            Leg(b, n + "_leg_front", 138, 252, 694, 958, 190, 480);
            new Canvas2(b, 150, 956, 222, 1018).Whole().Cut(n + "_boot_front", 189, 968, 0.13f, 0.125f);

            // ---- back ----
            Area(1222, 146, 1350, 300, "M 1224 146 L 1348 146 L 1348 262 L 1325 298 L 1312 292 L 1308 279 L 1259 279 L 1254 292 L 1238 298 L 1224 262 Z").Cut("hair_healer_cap", 1283, 179, head, head);
            Area(1176, 268, 1372, 550, "M 1258 268 L 1308 268 L 1326 301 L 1366 318 L 1361 350 L 1346 385 L 1343 405 L 1334 440 L 1342 487 L 1248 487 L 1214 548 L 1178 545 L 1180 503 L 1199 496 L 1204 478 L 1202 446 L 1216 436 L 1230 446 L 1222 405 L 1219 385 L 1206 350 L 1199 318 L 1240 301 Z").Cut(n + "_torso_back", 1283, 480, wide, trunk);
            Area(1150, 470, 1412, 696, "M 1226 474 L 1342 474 L 1377 545 L 1396 610 L 1409 672 L 1398 685 L 1380 677 L 1340 682 L 1290 692 L 1240 688 L 1186 679 L 1166 686 L 1152 673 L 1170 600 L 1190 545 Z").Cut(n + "_skirt_back", 1283, 480, wide, fall);
            new Canvas2(b, 1174, 956, 1250, 1018).Whole().Cut(n + "_boot_back", 1217, 968, 0.13f, 0.125f);

            // ---- side ----
            Area(676, 146, 836, 304, "M 678 146 L 834 146 L 834 274 L 796 277 L 788 302 L 781 300 L 776 288 L 744 276 L 736 284 L 690 284 L 676 236 Z").Cut(n + "_head_side", 772, 179, head, head);
            var body = new Canvas2(b, 712, 268, 868, 550).Cover("M 758 314 L 776 320 L 790 345 L 791 440 L 797 482 L 797 552 L 732 552 L 722 440 L 728 350 L 740 322 Z");
            body.Keep("M 740 270 L 762 276 L 790 298 L 812 330 L 836 354 L 843 378 L 836 408 L 826 436 L 829 487 L 735 487 L 737 455 L 733 420 L 722 385 L 716 350 L 722 316 L 734 292 Z").Whole().Cut(n + "_torso_side", 778, 480, wide, trunk);
            var coat = new Canvas2(b, 664, 440, 872, 742).Cover("M 728 468 L 797 468 L 798 545 L 813 598 L 811 640 L 798 660 L 780 656 L 766 612 L 762 556 L 748 520 Z");
            coat.Keep("M 736 474 L 832 474 L 834 442 L 864 442 L 862 520 L 861 550 L 870 670 L 866 738 L 838 722 L 842 704 L 812 692 L 757 684 L 719 684 L 694 676 L 666 656 L 680 600 L 684 560 L 704 516 Z").Whole().Cut(n + "_skirt_side", 778, 480, wide, fall);
            Limb2(b, n + "_arm", "M 757 316 L 776 322 L 788 345 L 791 400 L 790 440 L 796 478 L 790 484 L 794 552 L 766 554 L 752 510 L 743 486 L 732 488 L 734 440 L 730 400 L 728 350 L 738 324 Z", 760, 334, 780, 552, 39, 0.15f);
            Leg(b, n + "_leg", 684, 838, 706, 962, 762, 480);
            new Canvas2(b, 702, 962, 838, 1018).Whole().Cut(n + "_boot_side", 742, 970, 0.115f, 0.115f);
        }

        var face = new FaceLook { Skin = C(222, 178, 146) };
        pieces[n + "_hand"] = Each(Roomy(pieces["p_hand"], 1, 1, 1), (x, y, c) => Tan(c, face.Skin));
        pieces[n + "_head_front_shut"] = Lids(pieces[n + "_head_front"], new[] { -2.75f, 2.6f }, 6.45f, 1.75f);
        pieces[n + "_head_side_shut"] = Lids(pieces[n + "_head_side"], new[] { 5.2f }, 6.4f, 1.1f);
        pieces["hair_healer_side"] = new Piece { Picture = new Bitmap(4, 4, PixelFormat.Format32bppArgb), PivotX = 2, PivotY = 2, Ppu = 672 }; // painted on the head
    }

    /// <summary>The painting without the faint brown haze around it.</summary>
    static Bitmap Crisp(Bitmap raw)
    {
        var b = new Bitmap(raw.Width, raw.Height, PixelFormat.Format32bppArgb);
        for (int y = 0; y < b.Height; y++)
            for (int x = 0; x < b.Width; x++) { Color c = raw.GetPixel(x, y); b.SetPixel(x, y, Color.FromArgb((int)(255 * Ease(0.35f, 0.85f, c.A / 255f)), c)); }
        return b;
    }

    /// <summary>A slanted arm, turned to hang straight down and scaled to the length the body expects.</summary>
    static void Limb2(Bitmap b, string name, string outline, float x0, float y0, float x1, float y1, float length, float wide)
    {
        float dx = x1 - x0, dy = y1 - y0, far = (float)Math.Sqrt(dx * dx + dy * dy);
        var cut = new Canvas2(b, 0, 0, b.Width, b.Height).Keep(outline);
        using (var whole = new Bitmap(b.Width, b.Height, PixelFormat.Format32bppArgb))
        using (var straight = new Bitmap(200, 320, PixelFormat.Format32bppArgb))
        {
            for (int y = 300; y < 570; y++) for (int x = 0; x < b.Width; x++) whole.SetPixel(x, y, cut[x, y]);
            using (Graphics g = Graphics.FromImage(straight))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.TranslateTransform(100, 30);
                g.RotateTransform((float)(Math.Atan2(dx, dy) * 180 / Math.PI));
                g.TranslateTransform(-x0, -y0);
                g.DrawImage(whole, new Rectangle(0, 0, b.Width, b.Height), new Rectangle(0, 0, b.Width, b.Height), GraphicsUnit.Pixel);
            }
            new Canvas2(straight, 0, 0, 200, 320).Whole().Cut(name, 100, 30, wide, length / far);
        }
    }

    /// <summary>A trouser leg. The part under the coat is the visible cloth reflected upwards.</summary>
    static void Leg(Bitmap b, string name, int x0, int x1, int seen, int bottom, float hipX, int hipY)
    {
        using (var all = new Bitmap(x1 - x0, bottom - hipY + 20, PixelFormat.Format32bppArgb))
        {
            for (int y = 0; y < all.Height; y++)
                for (int x = 0; x < all.Width; x++)
                {
                    int at = y + hipY - 20, away = seen - at;
                    if (away > 0) { int z = away % 120; at = seen + (z < 60 ? z : 120 - z); }
                    all.SetPixel(x, y, b.GetPixel(x0 + x, Math.Min(at, b.Height - 1)));
                }
            new Canvas2(all, 0, 0, all.Width, all.Height).Whole().Cut(name, hipX - x0, 20, 0.14f, 52f / (966 - hipY));
        }
    }

    static Piece Lids(Piece open, float[] eyes, float y, float w)
    {
        Piece p = Roomy(open, 0, 0, 0);
        float s = p.Ppu / FigurePpu;
        using (Graphics g = Graphics.FromImage(p.Picture))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(p.PivotX, p.PivotY);
            g.ScaleTransform(s, s);
            foreach (float x in eyes)
            {
                Oval(g, C(196, 148, 116), x, y, w, 0.8f);
                Stroke(g, C(52, 34, 32), 0.32f, P(x - w, y + 0.1f), P(x, y + 0.65f), P(x + w, y + 0.1f));
            }
        }
        return p;
    }
}
