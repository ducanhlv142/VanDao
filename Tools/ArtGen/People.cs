using System;
using System.Drawing;
using System.Drawing.Drawing2D;

/// <summary>People in the inked style. Same part names, joints and sizes as the first placeholders, so the rig does not change.</summary>
static partial class ArtGen
{
    sealed class FaceLook
    {
        public FaceLook Copy() => (FaceLook)MemberwiseClone();
        public string Name;
        public Color Skin = C(240, 208, 184), Iris = C(74, 92, 118), Brow = C(40, 34, 46);
        public float Open = 1, Tilt = 0.5f, BrowW = 1.1f, BrowIn = 0, Smile = 0.4f, Jaw = 0; // Tilt lifts the outer corner, BrowIn lowers the inner end
        public bool Woman, Beard, Tired, Stubble, Scar, Freckles, Lashes;
        public bool Bare; // drawn in the palest skin and tinted in the game, with the eyes as a layer of their own
        public float Lip = 1;
        public Color Lips = C(132, 70, 68);
    }

    static void Neck(Graphics g, Color skin, float x, bool behind = false)
    {
        if (behind) { Cel(g, F("M {0} 4 L {1} 4 L {2} 12.4 C {3} 13.6 {4} 13.6 {5} 12.4 Z", x - 3.1f, x + 3.1f, x + 3.6f, x + 2, x - 2, x - 3.6f), Shadow(skin)); return; }
        Cel(g, F("M {0} 4 L {1} 4 C {1} 11 {2} 12.6 {3} 14 L {4} 20.6 L {5} 14 C {6} 12.6 {0} 11 {0} 4 Z", x - 3.1f, x + 3.1f, x + 3.4f, x + 5, x + 0.4f, x - 5, x - 3.4f), skin,
            F("M {0} 4 L {1} 4 L {1} 11.5 C {2} 14.5 {3} 14 {0} 11 Z", x - 4, x + 4, x + 1.5f, x - 1.5f));
        Stroke(g, Shadow(Shadow(skin)), 0.45f, P(x - 3.6f, 14.6f), P(x - 1.4f, 15.6f), P(x - 0.4f, 16.6f));
        Stroke(g, Shadow(Shadow(skin)), 0.45f, P(x + 3.8f, 14.6f), P(x + 1.8f, 15.6f), P(x + 1, 16.6f));
    }

    static string F(string s, params object[] a) => string.Format(System.Globalization.CultureInfo.InvariantCulture, s, a);

    static void Head(FaceLook f)
    {
        faces[f.Name] = f.Copy();
        const float hi = FacePpu;
        Color skin = f.Skin, line = Mix(Ink, skin, 0.12f), blush = Mix(skin, C(214, 104, 92), 0.34f);
        float j = f.Jaw;
        foreach (string shut in new[] { "", "_shut" })
        {
        bool closed = shut != "";
        Part(f.Name + "_head_front" + shut, -13, -15, 13, 21, g =>
        {
            Neck(g, skin, 0);
            foreach (bool m in new[] { false, true })
            {
                Cel(g, "M 7.9 -0.8 C 9.8 -2 10.8 -0.4 10.3 1.6 C 10 3.4 9 4.8 7.6 4 Z", skin, "M 8.4 0 C 9.8 0.4 9.4 2.4 8.6 3 L 7.4 3 Z", null, 0.7f, m);
            }
            string face = F("M 0 -13 C 5.2 -13 8.5 -9.6 8.6 -3.6 C 8.7 -0.6 8.5 1.8 7.7 3.7 C {0} {1} {2} 8.8 1.5 9.6 C 0.7 9.9 -0.7 9.9 -1.5 9.6 C {3} 8.8 {4} {1} -7.7 3.7 C -8.5 1.8 -8.7 -0.6 -8.6 -3.6 C -8.5 -9.6 -5.2 -13 0 -13 Z", 6.5f + j, 6.3f + j * 0.6f, 3.5f + j, -3.5f - j, -6.5f - j);
            Cel(g, face, skin, "M -12 -14 L 12 -14 L 12 -3 C 9.4 -4.6 8 -6.2 5.4 -5.6 C 2.6 -7 -1 -4.6 -4 -6 C -6.4 -5.2 -8 -3.6 -8 1 L -12 4 Z M 9.6 -2 C 8 2 7.4 5 4 7.6 L 2.4 12 L 12 10 Z");
            foreach (int s in new[] { -1, 1 })
            {
                Oval(g, Color.FromArgb(64, blush), s * 5, 4.9f, 1.5f, 0.7f);
                if (closed) Lid(g, f, line, P(s * 1.6f, 2.3f), P(s * 3.6f, 3.1f), P(s * 5.2f, 2.9f), P(s * 6.8f, 1.9f)); else EyeFront(g, f, s, line);
                float inner = -1.9f + f.BrowIn;
                Stroke(g, f.Brow, f.BrowW * 1.25f, P(s * 1.5f, inner), P(s * 3.9f, -2.9f - f.Tilt * 0.4f + f.BrowIn * 0.3f), P(s * 6.9f, -2.1f - f.Tilt * 0.7f));
            }
            Stroke(g, Shadow(Shadow(skin)), 0.45f, P(0.5f, 3.2f), P(0.9f, 4.4f), P(-0.1f, 4.9f));
            Stroke(g, f.Lips, 0.6f * f.Lip, P(-1.6f, 6.8f - f.Smile * 0.4f), P(0, 7 + f.Smile * 0.2f), P(1.7f, 6.7f - f.Smile * 0.5f));
            Stroke(g, Shadow(skin), 0.5f, P(-0.8f, 8.1f), P(0, 8.3f), P(0.8f, 8.1f));
            if (f.Tired) foreach (int s in new[] { -1, 1 }) { Stroke(g, Shadow(skin), 0.5f, P(s * 2.6f, 4), P(s * 4.4f, 4.5f), P(s * 6, 4)); Stroke(g, Shadow(skin), 0.5f, P(s * 2.2f, 5.2f), P(s * 3.1f, 6.4f), P(s * 3.2f, 7.4f)); }
            if (f.Scar) { Stroke(g, C(164, 92, 84), 0.9f, P(5.2f, -4.4f), P(5.9f, -1), P(5.4f, 4.8f)); }
            if (f.Freckles) for (int i = 0; i < 8; i++) Oval(g, Color.FromArgb(150, 178, 112, 84), (i % 2 == 0 ? -1 : 1) * (2.4f + i * 0.5f), 4.2f + i * 7 % 3 * 0.55f, 0.28f, 0.28f);
            if (f.Stubble) for (int i = 0; i < 26; i++) { float a = (i / 25f - 0.5f) * 2.5f; Line(g, Color.FromArgb(120, 60, 48, 52), 0.35f, P((float)Math.Sin(a) * (6.2f + i % 3 * 0.5f), 3 + (float)Math.Cos(a) * (4.4f + i % 3 * 0.7f)), P((float)Math.Sin(a) * (6.4f + i % 3 * 0.5f), 3.8f + (float)Math.Cos(a) * (4.4f + i % 3 * 0.7f))); }
        }, Edge, hi, 0.3f);

        Part(f.Name + "_head_side" + shut, -13, -15, 13, 21, g =>
        {
            Neck(g, skin, -1.6f);
            Cel(g, "M 0 -13 C 5.2 -13 8.2 -9.8 8.4 -5.2 C 8.5 -3.4 7.9 -2.2 8.3 -1 C 8.8 0.6 10.3 2.4 10.5 3.3 C 10.5 4 9.4 4.1 9 4.3 C 9.4 5 9.5 5.6 9 6 C 9.3 6.6 8.8 7 8.6 7.3 C 8.8 8.6 7.6 9.8 5.8 9.6 C 2.6 9.2 -0.8 7.6 -2.6 5 C -6.4 5 -9.2 1.6 -9.3 -3.2 C -9.2 -9.4 -5.2 -13 0 -13 Z", skin,
                "M -12 -14 L 12 -14 L 9 -4 C 6 -6 3 -5 1 -3 C 0 1 -1 3 1.6 5.6 C 4 8 5.6 8 6.6 11 L -12 12 Z");
            Oval(g, Color.FromArgb(64, blush), 5.4f, 4.6f, 1.8f, 0.9f);
            if (closed) Lid(g, f, line, P(3.4f, 1.9f), P(5, 2.8f), P(6.6f, 2.7f), P(7.9f, 2)); else EyeSide(g, f, line);
            Stroke(g, f.Brow, f.BrowW * 1.25f, P(3, -2.4f - f.Tilt * 0.5f), P(5.4f, -3.2f), P(8.3f, -2 + f.BrowIn * 0.7f));
            Stroke(g, f.Lips, 0.65f * f.Lip, P(6.6f, 6.4f - f.Smile * 0.3f), P(8, 6.4f), P(9, 6.1f));
            if (f.Stubble) for (int i = 0; i < 14; i++) Line(g, Color.FromArgb(120, 60, 48, 52), 0.35f, P(-0.6f + i * 0.62f, 5.4f + i * 0.2f + i % 3 * 0.7f), P(-0.4f + i * 0.62f, 6.2f + i * 0.2f + i % 3 * 0.7f));
            Cel(g, "M -2.4 -0.6 C -0.4 -2 0.8 0 0.2 2 C -0.2 3.8 -1.4 5 -2.4 4 C -3 2.6 -3.2 0.6 -2.4 -0.6 Z", skin, "M -1.6 0.2 C -0.4 0 -0.4 2 -1.4 3 Z", null, 0.7f);
        }, Edge, hi, 0.3f);

        }

        if (f.Bare)
        {
            Part(f.Name + "_eyes_front", -9, -4, 9, 6, g => { foreach (int s in new[] { -1, 1 }) EyeFront(g, f, s, line, true); }, 0, hi, 0);
            Part(f.Name + "_eyes_side", 1, -4, 10, 6, g => EyeSide(g, f, line), 0, hi, 0);
        }

        Part(f.Name + "_head_back", -13, -15, 13, 21, g =>
        {
            Neck(g, skin, 0, true);
            foreach (bool m in new[] { false, true }) Cel(g, "M 7.9 -0.8 C 9.8 -2 10.8 -0.4 10.3 1.6 C 10 3.4 9 4.8 7.6 4 Z", skin, null, null, 0.7f, m);
            Cel(g, "M 0 -13 C 5.4 -13 9 -9.6 9.1 -3.6 C 9.2 2 7 8 0 8.6 C -7 8 -9.2 2 -9.1 -3.6 C -9 -9.6 -5.4 -13 0 -13 Z", Shadow(skin));
        }, Edge, hi, 0.3f);
    }

    static void EyeSide(Graphics g, FaceLook f, Color line)
    {
        float h = 1.75f * f.Open;
        Cel(g, F("M 4 1.7 C 4.6 {0} 6.6 {0} 7.7 1.2 C 7.6 2.8 6.6 3.4 5.2 3.2 C 4.6 3 4.2 2.4 4 1.7 Z", 1.5f - h), C(250, 248, 246), null, null, 0);
        Oval(g, f.Iris, 6.6f, 1.7f, 0.95f, 1.3f * f.Open);
        Oval(g, C(22, 18, 28), 6.75f, 1.7f, 0.5f, 0.8f * f.Open);
        Oval(g, Color.White, 6.9f, 1.05f, 0.34f, 0.36f);
        Stroke(g, line, 1.15f, P(3.1f, 1.7f - f.Tilt), P(4.6f, 0.9f - h * 0.4f), P(6.4f, 0.55f - h * 0.35f), P(8, 1.3f));
        if (f.Lashes) Stroke(g, line, 0.6f, P(6.8f, 0.5f - h * 0.35f), P(8.1f, -0.4f - h * 0.35f), P(8.9f, -0.7f - h * 0.35f));
    }

    static void Lid(Graphics g, FaceLook f, Color line, params PointF[] pts)
    {
        Stroke(g, line, 1.05f, pts);
        Stroke(g, Shadow(f.Skin), 0.4f, Array.ConvertAll(pts, p => P(p.X, p.Y - 1.9f)));
    }

    static void EyeFront(Graphics g, FaceLook f, int s, Color line, bool alone = false)
    {
        float h = 1.3f * f.Open, x = 4.2f, up = f.Tilt * 0.8f;
        GraphicsState whole = g.Save();
        g.TranslateTransform(-s * 0.4f, 0.2f);
        bool m = s < 0;
        string eye = F("M 1.9 2.2 C 2.6 {0} 5 {1} 6.7 {2} C 6.4 3 5.4 3.7 4.2 3.6 C 3.2 3.5 2.4 3 1.9 2.2 Z", 1.7f - h, 1.2f - h - up * 0.3f, 1.7f - up);
        Cel(g, eye, C(250, 248, 246), F("M 0 {0} L 9 {0} L 9 {1} L 0 {1} Z", -3, 0.9f - h * 0.25f), null, 0, m);
        using (var p = Shape(eye, m))
        {
            var st = g.Save();
            g.SetClip(p, CombineMode.Intersect);
            Oval(g, Dark(f.Iris, 0.45f), s * x, 1.9f, 1.5f, 1.85f);
            Oval(g, f.Iris, s * x, 2.4f, 1.15f, 1.3f);
            Oval(g, C(20, 16, 26), s * x, 1.8f, 0.7f, 0.95f);
            g.Restore(st);
        }
        Oval(g, Color.White, s * x - 0.5f, 1.05f, 0.42f, 0.44f);
        Stroke(g, line, 0.95f, P(s * 1.7f, 2.2f), P(s * 2.9f, 1.75f - h * 0.72f), P(s * 4.9f, 1.4f - h * 0.8f - up * 0.2f), P(s * 6.7f, 1.6f - up), P(s * 7.2f, 1.5f - up * 1.2f));
        if (f.Lashes) Stroke(g, line, 0.6f, P(s * 6.2f, 1.2f - up), P(s * 7.4f, 0.2f - up), P(s * 7.9f, -0.6f - up));
        if (alone) { g.Restore(whole); return; } // what is skin stays on the head
        Stroke(g, Mix(line, f.Skin, 0.6f), 0.35f, P(s * 3.6f, 3.6f), P(s * 4.8f, 3.6f), P(s * 6, 2.9f));
        Stroke(g, Shadow(f.Skin), 0.35f, P(s * 3, -0.1f - h * 0.5f), P(s * 4.6f, -0.7f - h * 0.5f), P(s * 6.2f, -0.2f - up));
        g.Restore(whole);
    }

    const float FacePpu = 716; // faces are seen close up in portraits; the odd number makes a head one sixth of the height
    const float Edge = 0.42f; // shapes already carry their own line; this only closes gaps between them
    static readonly Color HairDeep = C(46, 44, 62);

    /// <summary>Long hair, partly tied up behind. Fringe parted to one side, two strands in front of the ears.</summary>
    static void LooseHair(string n, Color c, Color tie, bool mirror = false, bool cropped = false)
    {
        const float hi = FacePpu;
        const string crown = "M 0.6 -17.4 C 8 -17.8 12.4 -12 12 -4.6 C 11.9 -1.6 11.4 1 10.4 3.4 C 10 0 9.4 -3 8 -6 C 5 -13 -5 -13 -8 -6 C -9.4 -3 -10 0 -10.4 3.4 C -11.4 1 -11.9 -1.6 -12 -4.6 C -12.2 -12 -7.4 -17.2 0.6 -17.4 Z";
        Part("hair_" + n + "_front", -17, -21, 17, 22, g =>
        {
            if (mirror) g.ScaleTransform(-1, 1);
            if (cropped) foreach (int e in new[] { -1, 1 }) { Lock(g, c, 3.4f, P(e * 9.2f, -7), P(e * 11, -1), P(e * 10.4f, 3), P(e * 12, 7.4f)); Lock(g, c, 2.6f, P(e * 9.6f, -8), P(e * 12, -4), P(e * 13, 0), P(e * 15, 3)); }
            else { Lock(g, c, 3.4f, P(-9.2f, -7), P(-11.6f, 2), P(-10.2f, 10), P(-12.6f, 19)); Lock(g, c, 3, P(9.2f, -7), P(11.6f, 1), P(10.4f, 8), P(12, 15)); }
            Cel(g, crown, c, "M 13 -14 C 10 -10 11 -4 9 -3 L 13 6 Z M -13 -6 C -10 -8 -9 -4 -8 -5 L -11 6 Z");
            Lock(g, c, 2.6f, P(2.2f, -16.8f), P(2.2f, -12.6f), P(0.2f, -8.8f), P(1.2f, -4.8f));
            Lock(g, c, 5, P(2, -16.8f), P(-0.6f, -13.4f), P(-3.6f, -9), P(-3.2f, -3.4f));
            Lock(g, c, 5.4f, P(2.4f, -16.8f), P(5, -13.4f), P(7, -8.8f), P(6.6f, -3));
            Lock(g, c, 6.4f, P(1.8f, -16.8f), P(-3.6f, -14), P(-7.2f, -8.8f), P(-7, -0.6f));
            Lock(g, c, 6.6f, P(2.4f, -16.6f), P(7.4f, -13.6f), P(10, -7.4f), P(9.2f, 2.4f));
            Lock(g, c, 7, P(1.4f, -16.8f), P(-5.6f, -14.6f), P(-10, -8), P(-9.6f, 3.4f));
            foreach (var s in new[] { new[] { P(-2, -16.2f), P(-6, -13.4f), P(-8.6f, -9.4f) }, new[] { P(4.4f, -15.8f), P(8, -12.4f), P(9.8f, -8.4f) } }) Stroke(g, Mix(c, C(168, 178, 214), 0.5f), 0.9f, s);
            Lock(g, c, 1.2f, P(1.4f, -16.6f), P(-0.6f, -18.6f), P(-3.4f, -19)); // the hair that never lies flat
            Lock(g, c, 1.6f, P(-10.6f, -8), P(-12.6f, -2), P(-14.6f, 2));
            Lock(g, c, 1.6f, P(10.6f, -7), P(12.6f, -1), P(14.4f, 1.6f));
        }, Edge, hi, 0.35f);
        Part("hair_" + n + "_side", -18, -21, 16, 22, g =>
        {
            Cel(g, "M 1 -17.4 C 7 -17.4 10 -12.6 9.6 -7 C 6 -9 3 -7 2 -3.4 C 1.4 -1 0.8 1 -0.4 -1.4 C -2.6 -2.6 -3.4 1.4 -2.6 5 C -4 9 -8 10.6 -10.6 6 C -13 1 -13.4 -6 -11 -11 C -8.6 -15.4 -4 -17.6 1 -17.4 Z", c, "M -14 -4 C -10 -2 -8 3 -3 1 L -2 12 L -14 12 Z");
            Lock(g, c, 3.2f, P(1.4f, -9), P(2.8f, -2), P(1, cropped ? 2 : 6), P(2.6f, cropped ? 6 : 16));
            Lock(g, c, 4, P(0, -16.6f), P(6, -14), P(9.4f, -9.6f), P(9.2f, -4.4f));
            Lock(g, c, 3.6f, P(0, -16.8f), P(4, -13), P(5.4f, -8.4f), P(4.2f, -3.4f));
            Lock(g, c, 4.4f, P(-1, -16.8f), P(-6, -12), P(-8.4f, -5), P(-7, 3));
            Lock(g, c, 3.8f, P(-3, -15.6f), P(-9, -10), P(-11.4f, -3), P(-10, 6));
            Stroke(g, Mix(c, C(168, 178, 214), 0.5f), 0.9f, P(-1, -15.6f), P(-6, -12.8f), P(-9, -8));
            Lock(g, c, 1.3f, P(2, -17), P(0, -19.4f), P(-3, -19.8f));
        }, Edge, hi, 0.35f);
        Part("hair_" + n + "_cap", -17, -21, 17, 16, g =>
        {
            Cel(g, "M 0 -17.4 C 8 -17.6 12.4 -12 12.2 -4 C 12 3 10 9 6 12 C 2 13.6 -2 13.6 -6 12 C -10 9 -12 3 -12.2 -4 C -12.4 -12 -8 -17.6 0 -17.4 Z", c, "M 13 -14 C 9 -8 11 2 4 13 L 14 14 Z");
            Lock(g, c, 5, P(-1, -16.6f), P(-8, -11), P(-9.8f, -3), P(-7.4f, 9));
            Lock(g, c, 5, P(1, -16.6f), P(8, -11), P(9.8f, -3), P(7.4f, 9));
            Lock(g, c, 5, P(-0.4f, -16.6f), P(-4, -10), P(-4.4f, -4), P(-1, 2.6f));
            Lock(g, c, 5, P(0.4f, -16.6f), P(4, -10), P(4.4f, -4), P(1, 2.6f));
            if (cropped) { foreach (float x in new[] { -6f, -2, 2, 6 }) Lock(g, c, 3, P(x, 6), P(x * 1.1f, 10), P(x * 1.3f, 14)); return; }
            // the tie: a cord with two short ends
            Cel(g, "M -3.4 1 C -1 0 1 0 3.4 1 L 3 4 C 1 5 -1 5 -3 4 Z", tie, "M 0 0 L 4 0 L 4 5 L 1 5 Z");
            Stroke(g, tie, 1.5f, P(1, 3.6f), P(4, 7), P(3.6f, 12));
            Stroke(g, tie, 1.5f, P(-1, 3.6f), P(-3, 8), P(-5, 11));
        }, Edge, hi, 0.35f);
        if (cropped) return;
        Part("hair_" + n + "_long", -22, -8, 22, 62, g =>
        {
            g.ScaleTransform(0.9f, 1.04f);
            Lock(g, Dark(c, 0.2f), 9, P(-6, -4), P(-11, 14), P(-10, 32), P(-15, 49));
            Lock(g, Dark(c, 0.2f), 9, P(6, -4), P(12, 14), P(11, 30), P(18, 45));
            Lock(g, c, 9, P(-5, -5), P(-9, 14), P(-7, 34), P(-10, 56));
            Lock(g, c, 9, P(5, -5), P(9.6f, 14), P(8, 32), P(12, 54));
            Lock(g, c, 9, P(1, -5), P(4, 14), P(2, 34), P(5, 57));
            Lock(g, c, 9, P(-1, -5), P(-4, 14), P(-3, 34), P(-3, 58));
            Lock(g, c, 3, P(-7, 6), P(-13, 20), P(-14, 30), P(-20, 38));
            Lock(g, c, 3, P(7, 6), P(14, 18), P(15, 28), P(21, 34));
        }, Edge, 504, 0.35f);
    }

    /// <summary>What someone wears. The cut is shared; colours, length and the extra layers make the person.</summary>
    sealed class Garb
    {
        public Garb Copy() => (Garb)MemberwiseClone();
        public bool TrunkOnly; // another cut of the same clothes: arms and legs are shared
        public string Name;
        public Color Skin = C(240, 208, 184), Coat, Hem, Under, Shirt, Trim, Cord, Sash, Leather, Trousers;
        public float Length = 1, Broad = 1;
        public float Bust = 1, Waist = 1, Hip = 1; // widths next to the shoulders, 1 for a plain build. From the side they push the outline forward and back.
        public bool Wide, Rolled, Bare, Token, Tassel, Waves; // Rolled: sleeves to the elbow. Bare: no sleeves.
        public Action<Graphics> Chest, Back, Flank, Front, Behind, Shoulder; // drawn last on the torso (three views), on the skirt (front, back) and on the upper arm
    }

    static void Dress(Garb d)
    {
        garbs[d.Name] = d;
        string n = d.Name;
        Color coat = d.Coat, hem = d.Hem, under = d.Under, shirt = d.Shirt, trim = d.Trim, cord = d.Cord, sash = d.Sash, leather = d.Leather, brass = C(204, 160, 88), trousers = d.Trousers, skin = d.Skin;
        float broad = d.Broad, tail = 1.1f * d.Length;
        // Heights on the torso: shoulders -37, bust -27, waist -12, hips 2 and below. The skirt starts at the hips and carries the same width on.
        float Along(float y, float bust, float waist, float hip)
        {
            float S(float a, float b) { float t = Math.Max(0, Math.Min(1, (y - a) / (b - a))); return t * t * (3 - 2 * t); }
            float v = 1 + (bust - 1) * S(-37, -27);
            v += (waist - v) * S(-26, -12);
            return v + (hip - v) * S(-11, 3);
        }
        Func<float, float, float> girth = (x, y) => Along(y, d.Bust, d.Waist, d.Hip);
        Func<float, float, float> depth = (x, y) => x > 0 ? Along(y, 1 + (d.Bust - 1) * 1.9f, d.Waist, 1 + (d.Hip - 1) * 0.3f) : Along(y, 1, d.Waist, 1 + (d.Hip - 1) * 1.5f);
        const string body = "M -4.6 -40 C -8 -38.4 -12.4 -37.6 -14.2 -33.6 C -15 -31 -14.4 -27 -13 -23 C -11 -16 -10 -9 -9.8 3 L 9.8 3 C 10 -9 11 -16 13 -23 C 14.4 -27 15 -31 14.2 -33.6 C 12.4 -37.6 8 -38.4 4.6 -40 Z";
        Part(n + "_torso_front", -13.9f * broad, -45.1f, 13.9f * broad, 8.4f, g =>
        {
            g.ScaleTransform(0.82f * broad, 1.05f);
            Cel(g, body, coat, "M 16 -36 C 10 -30 9 -20 6 -8 L 6 6 L 16 6 Z M -9 -30 C -11 -24 -9 -14 -8 -6 L -14 -4 L -16 -24 Z", "M -13 -34 C -10 -37 -7 -38 -4 -39 C -7 -35 -10 -33 -12 -29 Z");
            Cel(g, "M -4.8 -40.4 L 4.8 -40.4 L 5.4 -36 L 0.4 -20 L -6 -34 Z", shirt, "M -5 -41 L 6 -41 L 4 -34 C 1 -33 -2 -34 -5 -37 Z", null, 0.6f);
            // under-robe, then the coat's own collar, each lying left over right
            Cel(g, "M -4.9 -40.6 L -2.6 -40.6 C -2 -35 -0.4 -30 1.8 -26.4 L 0 -21.6 C -3 -26 -5.6 -32 -6.2 -38 Z", under, null, null, 0.6f);
            Cel(g, "M 4.9 -40.6 L 2.8 -40.6 C 2 -34 -1.6 -26 -6 -19 L -4.6 -15.6 C 0 -21 4.6 -29 6.6 -37.6 Z", under, null, null, 0.6f);
            Cel(g, "M -5.6 -40 L -8 -38.6 C -7.6 -32 -4 -24 -0.4 -18.6 L 1.4 -22 C -2.4 -27 -5 -33 -5.6 -40 Z", trim, "M -4 -30 L 2 -20 L -1 -17 L -6 -28 Z", null, 0.6f);
            Cel(g, "M 5.6 -40 L 8.2 -38.6 C 7.6 -29 2 -17 -7.4 -4.4 L -9.6 -8.6 C -2.4 -17 4.4 -29 5.6 -40 Z", trim, "M 9 -36 C 6 -26 1 -15 -7 -4 L -7.6 -6 C 0 -15 5 -26 6.6 -36 Z", null, 0.6f);
            Stroke(g, Shadow(Shadow(coat)), 0.7f, P(9.4f, -27), P(8, -18), P(4.6f, -9));
            Stroke(g, Shadow(Shadow(coat)), 0.6f, P(11.6f, -26), P(9.4f, -20), P(8.6f, -15));
            Stroke(g, Shadow(Shadow(coat)), 0.6f, P(-11, -27), P(-9.6f, -21), P(-9, -14));
            // sash, cord and the ferry token
            Cel(g, "M -10.2 -7.6 C -4 -5.6 4 -5.6 10.2 -7.6 L 10.6 2.6 C 4 4.6 -4 4.6 -10.6 2.6 Z", sash, "M -11 -0.4 C -4 1.6 4 1.6 11 -0.4 L 11 6 L -11 6 Z", null, 0.7f);
            Stroke(g, Light(sash, 0.24f), 0.6f, P(-9.6f, -5.4f), P(0, -3.6f), P(9.6f, -5.4f));
            Stroke(g, cord, 1.9f, P(-11, -2.6f), P(-4, -0.8f), P(4, -0.8f), P(11, -2.6f));
            for (float x = -9; x < 10; x += 2.4f) Stroke(g, Dark(cord, 0.45f), 0.55f, P(x, -2.8f + 0.9f * (1 - Math.Abs(x) / 10)), P(x + 1.3f, -0.4f + 0.9f * (1 - Math.Abs(x) / 10)));
            if (d.Token)
            {
                Oval(g, Ink, 5.6f, -0.9f, 2.5f, 2.5f);
                Oval(g, brass, 5.6f, -0.9f, 1.9f, 1.9f);
                Oval(g, sash, 5.6f, -0.9f, 0.7f, 0.7f);
            }
            d.Chest?.Invoke(g);
        }, Edge, 504, 0.35f, warp: girth);

        Part(n + "_torso_back", -13.9f * broad, -45.1f, 13.9f * broad, 8.4f, g =>
        {
            g.ScaleTransform(0.82f * broad, 1.05f);
            Cel(g, body, coat, "M 16 -36 C 9 -30 9 -16 5 -4 L 5 6 L 16 6 Z M -2 -30 C 0 -22 0 -14 -1 -8 L 1.4 -8 C 2 -16 2 -24 1 -30 Z", "M -13 -34 C -10 -37 -7 -38 -4 -39 C -7 -35 -10 -33 -12 -29 Z");
            Cel(g, "M -6 -40.4 C -2 -38 2 -38 6 -40.4 L 7.6 -38 C 3 -35 -3 -35 -7.6 -38 Z", trim, null, null, 0.6f);
            Stroke(g, Shadow(Shadow(coat)), 0.7f, P(0, -34), P(0.6f, -20), P(0, -8));
            Stroke(g, Shadow(Shadow(coat)), 0.6f, P(-9.6f, -28), P(-7, -18), P(-6, -10));
            Stroke(g, Shadow(Shadow(coat)), 0.6f, P(9.6f, -28), P(7, -18), P(6, -10));
            Cel(g, "M -10.2 -7.6 C -4 -5.6 4 -5.6 10.2 -7.6 L 10.6 2.6 C 4 4.6 -4 4.6 -10.6 2.6 Z", sash, "M -11 -0.4 C -4 1.6 4 1.6 11 -0.4 L 11 6 L -11 6 Z", null, 0.7f);
            Stroke(g, cord, 1.9f, P(-11, -2.6f), P(-4, -0.8f), P(4, -0.8f), P(11, -2.6f));
            d.Back?.Invoke(g);
        }, Edge, 504, 0.35f, warp: girth);

        Part(n + "_torso_side", -11.8f * broad, -45.1f, 11.8f * broad, 8.4f, g =>
        {
            g.ScaleTransform(0.84f * broad, 1.05f);
            Cel(g, "M -3.4 -40 C -7 -38 -8.8 -34 -8.8 -28 C -8.6 -18 -7.6 -8 -7.8 3 L 7.8 3 C 7.8 -8 9 -18 8.8 -27 C 8.6 -33 7 -38 3.6 -40 Z", coat, "M -10 -36 C -4 -30 -4 -14 -3 5 L -11 5 Z", "M 4 -38 C 7 -35 8 -30 8 -24 C 6 -28 5 -33 4 -38 Z");
            Cel(g, "M -1 -40.8 L 4 -40.8 C 6 -37 6.6 -34 6 -30 L 4 -36 Z", shirt, null, null, 0.6f);
            Cel(g, "M 3.4 -40.4 C 6.6 -34 7.4 -22 5.4 -6 L 8 -6 C 10 -20 9.4 -32 6 -39.4 Z", trim, "M 7 -30 C 8.6 -20 8 -12 7 -5 L 10 -5 L 10 -30 Z", null, 0.6f);
            Stroke(g, Shadow(Shadow(coat)), 0.7f, P(-3, -28), P(-1.6f, -18), P(-3, -9));
            Cel(g, "M -8.4 -7 C -3 -5.6 3 -5.6 8.4 -7 L 8.6 2.6 C 3 4 -3 4 -8.6 2.6 Z", sash, "M -9 -0.4 C -3 1.2 3 1.2 9 -0.4 L 9 6 L -9 6 Z", null, 0.7f);
            Stroke(g, cord, 1.9f, P(-9, -2.4f), P(0, -0.8f), P(9, -2.4f));
            d.Flank?.Invoke(g);
        }, Edge, 504, 0.35f, warp: depth);

        // Coat tails: a darker lining behind, two front panels that part over the legs.
        Part(n + "_skirt_front", -17.6f * broad, -4.4f, 17.6f * broad, 41.8f * d.Length, g =>
        {
            g.ScaleTransform(0.84f * broad, tail);
            Cel(g, "M -9.4 -1 L 9.4 -1 C 12 10 14 20 15 27 L 8 25 L 2 28 L -4 25 L -14 28 C -13 18 -12 8 -9.4 -1 Z", under, "M -8 10 L 8 10 L 6 30 L -6 30 Z");
            Cel(g, "M -10 -1 C -12.6 9 -15.4 19 -18 31 C -14.6 33 -10.6 33.4 -7 32.4 C -5.4 22 -3 12 -0.6 -1 Z", coat, "M -4 0 C -7 10 -9 22 -11 35 L -5 35 L 1 0 Z", "M -9 2 C -12 12 -14 20 -16 30 L -14.4 30.6 C -12.6 20 -10 10 -7.6 2 Z", 0.75f, false, hem);
            Cel(g, "M -18 31 C -14.6 33 -10.6 33.4 -7 32.4 L -7.4 29.8 C -10.6 30.6 -14 30.4 -17.4 28.6 Z", trim, null, null, 0.5f);
            Cel(g, "M 10 -1 C 12.6 9 15.4 19 18 30 C 13 33 7 33.6 1.6 32 C 0.6 22 -2 12 -5 -1 Z", coat, "M 11 -1 C 12 10 14 20 15 34 L 20 34 L 14 -1 Z M 0 6 C 3 14 4 24 4 34 L 6.4 34 C 6.4 24 5 14 2 6 Z", null, 0.75f, false, hem);
            Cel(g, "M 18 30 C 13 33 7 33.6 1.6 32 L 1.2 29.4 C 7 31 12.4 30.4 17.4 27.6 Z", trim, "M 12 28 L 20 25 L 20 34 L 12 34 Z", null, 0.5f);
            Stroke(g, Shadow(Shadow(coat)), 0.7f, P(6, 2), P(8.4f, 14), P(9.6f, 26));
            Stroke(g, Shadow(Shadow(coat)), 0.6f, P(-9, 6), P(-11.4f, 16), P(-13, 26));
            if (d.Waves) Waves(g, trim, -15.4f, 27.4f, -8, 28.6f, 3);
            if (d.Waves) Waves(g, trim, 3.4f, 28, 14.6f, 26.4f, 4);
            // the cord's two ends and a tassel
            Stroke(g, Ink, 2.4f, P(5.4f, 0), P(7, 8), P(6.2f, 16));
            Stroke(g, cord, 1.5f, P(5.4f, 0), P(7, 8), P(6.2f, 16));
            Stroke(g, Ink, 2.4f, P(5, 0), P(3.4f, 7), P(4, 12));
            Stroke(g, cord, 1.5f, P(5, 0), P(3.4f, 7), P(4, 12));
            if (d.Tassel) Cel(g, "M 4.8 15.6 L 7.6 15.6 L 8.4 23 C 7 24 5.4 24 4.2 23 Z", cord, "M 6.4 15 L 9 15 L 9 25 L 6.6 25 Z", null, 0.6f);
            d.Front?.Invoke(g);
        }, Edge, 504, 0.35f, warp: girth);
        Part(n + "_skirt_back", -17.6f * broad, -4.4f, 17.6f * broad, 46.2f * d.Length, g =>
        {
            g.ScaleTransform(0.84f * broad, tail);
            Cel(g, "M -9.4 -1 L 9.4 -1 C 12 10 14 20 15 29 L -15 29 C -13 18 -12 8 -9.4 -1 Z", under);
            Cel(g, "M -10 -1 C -13 9 -16 20 -18.4 33 C -13 36 -6 36.6 -1 35 C 0 22 1 10 1.4 -1 Z", coat, "M -2 0 C -4 12 -5 24 -6 38 L 1 38 L 2 0 Z", "M -9 2 C -12 12 -14 22 -16.4 32 L -14.6 32.8 C -12.6 22 -10 11 -7.6 2 Z", 0.75f, false, hem);
            Cel(g, "M 10 -1 C 13 9 16 20 18.4 33 C 13 36 7 36.6 2 35 C 1.4 22 0.4 10 -0.4 -1 Z", coat, "M 9 -1 C 12 12 13 24 14 38 L 22 38 L 14 -1 Z", null, 0.75f, false, hem);
            Cel(g, "M -18.4 33 C -13 36 -6 36.6 -1 35 L -0.8 32.4 C -6 34 -13 33 -17.8 30.4 Z", trim, null, null, 0.5f);
            Cel(g, "M 18.4 33 C 13 36 7 36.6 2 35 L 1.8 32.4 C 7 34 13 33 17.8 30.4 Z", trim, null, null, 0.5f);
            Stroke(g, Shadow(Shadow(coat)), 0.7f, P(5, 3), P(7.4f, 16), P(8.6f, 29));
            Stroke(g, Shadow(Shadow(coat)), 0.7f, P(-5, 3), P(-8, 16), P(-9.6f, 29));
            d.Behind?.Invoke(g);
        }, Edge, 504, 0.35f, warp: girth);
        Part(n + "_skirt_side", -17.2f * broad, -4.4f, 15.6f * broad, 46.2f * d.Length, g =>
        {
            g.ScaleTransform(0.82f * broad, tail);
            Cel(g, "M -7.6 -1 L 7.6 -1 C 9 10 10 18 10.6 27 L -9 28 Z", under);
            Cel(g, "M -7.8 -1 C -10 9 -14 20 -18 32 C -13 35.6 -7 36.4 -2 35 C -0.6 22 1.4 10 3 -1 Z", coat, "M 0 0 C -2 12 -4 24 -6 38 L 1 38 L 5 0 Z M -9 4 C -12 14 -16 24 -19 33 L -15 34 C -12 24 -9 14 -7 4 Z", null, 0.75f, false, hem);
            Cel(g, "M 7.8 -1 C 9.6 9 11.6 18 13.4 29 C 10 31.4 6 32 2.6 31 C 2.6 20 1.6 10 -0.6 -1 Z", coat, "M 0 0 C 3 10 4 20 4 34 L 6 34 C 6 20 5 10 3 0 Z", "M 6 2 C 8 12 10 20 11.4 29 L 12.6 28.4 C 11 19 9 10 7.4 2 Z", 0.75f, false, hem);
            Cel(g, "M -18 32 C -13 35.6 -7 36.4 -2 35 L -1.8 32.4 C -7 33.8 -12.6 32.8 -17.2 29.6 Z", trim, null, null, 0.5f);
            Cel(g, "M 13.4 29 C 10 31.4 6 32 2.6 31 L 2.6 28.6 C 6 29.6 9.8 28.8 13 26.6 Z", trim, null, null, 0.5f);
        }, Edge, 504, 0.35f, warp: depth);

        if (d.TrunkOnly) return;
        // One picture from shoulder to wrist, drawn hanging straight: elbow at 19, wrist at 39. The rig bends it, so there is nothing to join.
        Part(n + "_arm", -8 * broad, -7, 8 * broad, 43, g =>
        {
            g.ScaleTransform(0.86f * broad, 1);
            bool bareFore = d.Bare || d.Rolled;
            const string limb = "M -3.2 -3.4 C -1.6 -5 1.6 -5 3.2 -3.4 C 4.8 0 4.9 6 4.4 11 C 4.1 15 3.7 17 3.7 19.4 C 4.3 23 4.1 27 3.5 31 C 3.1 34 2.7 37 2.6 40.4 C 1.4 41.4 -1.4 41.4 -2.6 40.4 C -2.7 36 -3.3 32 -3.7 28 C -4.1 24 -4 21.6 -3.6 19 C -4 15 -4.6 11 -4.8 6 C -4.8 2 -4.2 -1.4 -3.2 -3.4 Z";
            if (bareFore)
            {
                Cel(g, limb, skin, "M 1.8 -5 C 2.6 4 1.6 12 1.2 19 C 2.2 26 1.4 34 0.8 43 L 8 43 L 8 -5 Z", "M -4 2 C -4.4 6 -4 10 -3.6 14 L -2.6 14 C -2.8 9 -2.8 5 -2.6 1 Z");
                Stroke(g, Shadow(Shadow(skin)), 0.45f, P(-2.8f, 19), P(-1, 20), P(0.8f, 19.4f));
                foreach (float y in new[] { 32.4f, 34.6f, 36.8f }) Stroke(g, shirt, 1.9f, P(-3.4f, y), P(0, y + 1), P(3.4f, y));
                if (d.Rolled)
                {
                    Cel(g, "M -3.6 -4 C -1.8 -5.8 1.8 -5.8 3.6 -4 C 5.4 0 5.8 6 5.6 12.6 C 2 14.4 -2 14.4 -5.6 12.6 C -5.8 6 -5.4 0 -3.6 -4 Z", coat, "M 2 -6 C 3.4 2 2.4 8 2.6 15 L 8 15 L 8 -6 Z", null, 0.7f);
                    Cel(g, "M -5.8 11 C -2 13 2 13 5.8 11 L 5.4 15 C 2 16.8 -2 16.8 -5.4 15 Z", trim, "M 1.6 10 L 7 10 L 7 18 L 1.6 18 Z", null, 0.6f);
                    Stroke(g, Shadow(Shadow(coat)), 0.55f, P(-3.6f, 5), P(-1, 7), P(1.4f, 10));
                }
            }
            else if (d.Wide)
            {
                Cel(g, "M -3.6 -4 C -1.8 -5.8 1.8 -5.8 3.6 -4 C 5.4 1 5.6 9 5.8 17 C 6.2 25 7 32 7.6 38 C 3 40.6 -3 40.6 -7.6 38 C -7 31 -6 24 -5.6 17 C -5.6 9 -5.4 1 -3.6 -4 Z", coat, "M 2 -6 C 3.2 6 1.6 14 2 21 C 2.4 28 3 34 2.6 42 L 10 42 L 10 -6 Z", "M -4.4 1 C -5 6 -5 11 -4.8 15 L -3.4 15 C -3.4 10 -3.2 5 -2.6 0 Z", 0.75f, false, hem);
                Cel(g, "M -7.6 38 C -3 40.6 3 40.6 7.6 38 L 7.3 35.6 C 3 38 -3 38 -7.3 35.6 Z", trim, null, null, 0.5f);
                Folds(g, Shadow(Shadow(coat)));
            }
            else
            {
                // a narrow bracer comes out of a sleeve that covers the elbow
                Cel(g, limb, leather, "M 0.8 20 L 8 20 L 8 43 L 0.8 43 Z");
                foreach (float y in new[] { 29.6f, 32.6f, 35.6f }) Stroke(g, Light(leather, 0.36f), 0.8f, P(-3.6f, y), P(0, y + 1), P(3.4f, y));
                Stroke(g, cord, 1.4f, P(-3, 38.6f), P(0, 39.4f), P(3, 38.6f));
                Cel(g, "M -3.6 -4 C -1.8 -5.8 1.8 -5.8 3.6 -4 C 5.4 0 5.5 7 5 13 C 4.6 17 5.2 21 5.6 25.4 C 2 27.6 -2 27.6 -5.6 25.4 C -5 21 -4.6 17 -5 13 C -5.5 7 -5.4 0 -3.6 -4 Z", coat, "M 2 -6 C 3.4 3 1.8 10 1.6 17 C 2 21 2.4 24 2 29 L 8 29 L 8 -6 Z", "M -4.4 1 C -5 5 -4.8 9 -4.4 12 L -3.2 12 C -3.4 8 -3.2 4 -2.6 0 Z");
                Cel(g, "M -5.7 25.6 C -2 27.8 2 27.8 5.7 25.6 L 5.3 23 C 2 25 -2 25 -5.3 23 Z", trim, "M 1.8 22 L 7 22 L 7 29 L 1.8 29 Z", null, 0.5f);
                Folds(g, Shadow(Shadow(coat)));
            }
            g.ScaleTransform(0.88f, 1);
            d.Shoulder?.Invoke(g);
        }, Edge, 504, 0.35f);
        if (d.Wide)
            // The open cuff always falls with gravity, whatever the arm does.
            Part(n + "_drape", -13, -7, 13, 27, g =>
            {
                g.ScaleTransform(0.8f, 1);
                Cel(g, "M -6 -4 C -2 -5.4 2 -5.4 6 -4 C 8.6 5 10.4 14 11 23 C 6 25.6 -3 26 -10.4 22.6 C -10 13 -8.6 4 -6 -4 Z", coat, "M 2 -6 C 3 6 1 16 2 28 L 13 28 L 13 -6 Z M -5 2 C -6 10 -6.6 16 -6 26 L -4 26 C -4.4 16 -4 10 -3.4 2 Z", null, 0.75f, false, hem);
                Cel(g, "M 11 23 C 6 25.6 -3 26 -10.4 22.6 L -10.3 20 C -3 23.2 6 22.8 10.8 20.4 Z", trim, null, null, 0.5f);
            }, Edge, 504, 0.35f);
        Part(n + "_hand", -5, -5, 6, 7, g => { g.ScaleTransform(0.82f, 0.86f); Fist(g, skin); }, Edge, 504, 0.3f);
        // Hip to ankle in one picture: knee at 26, ankle at 52. Trousers are tucked into the boots below the knee.
        Part(n + "_leg", -7, -6, 7, 56, g =>
        {
            g.ScaleTransform(0.92f * (0.5f + 0.5f * broad), 1);
            Cel(g, "M -4 30 L 4 30 C 4.4 36 4 41 3 47 L 2.9 53.6 C 1 54.6 -1 54.6 -2.9 53.6 L -3 47 C -4.2 41 -4.6 36 -4 30 Z", leather, "M 0.8 28 L 7 28 L 7 56 L 0.8 56 Z", null, 0.7f);
            foreach (float y in new[] { 40f, 44.4f, 48.6f }) Stroke(g, Dark(leather, 0.42f), 0.7f, P(-3.8f, y + 0.6f), P(0, y + 1.6f), P(3.6f, y - 0.6f));
            Cel(g, "M -4.4 -4 C -2 -5.4 2 -5.4 4.4 -4 C 5.8 4 5.4 13 4.7 21 C 4.3 26 5 30 5.1 34 C 3 36.4 -3 36.4 -5.1 34 C -5 30 -4.4 26 -4.8 21 C -5.4 13 -5.8 4 -4.4 -4 Z", trousers, "M 1.4 -6 C 2.4 8 1 16 1 24 C 1.6 30 1.6 33 1 38 L 8 38 L 8 -6 Z");
            Cel(g, "M -4.6 34 C -2 36 2 36 4.6 34 L 4.3 37.4 C 2 39 -2 39 -4.3 37.4 Z", Light(leather, 0.22f), "M 1 33 L 7 33 L 7 40 L 1 40 Z", null, 0.6f);
            Stroke(g, Shadow(Shadow(trousers)), 0.55f, P(-3.4f, 23), P(-0.8f, 25), P(1.6f, 24.4f));
            Stroke(g, Shadow(Shadow(trousers)), 0.5f, P(3.6f, 27), P(1.4f, 29), P(-0.6f, 32.6f));
            Stroke(g, Shadow(Shadow(trousers)), 0.5f, P(-3.8f, 30), P(-2, 32), P(-1.2f, 34));
        }, Edge, 504, 0.35f);
        Part(n + "_boot_front", -7, -5, 7, 7, g => Cel(g, "M -3 -4 L 3 -4 C 3.2 -1 4.2 1.6 4.2 3.2 C 3.4 5 -3.4 5 -4.2 3.2 C -4.2 1.6 -3.2 -1 -3 -4 Z", Dark(leather, 0.12f), "M 1 -5 L 7 -5 L 7 7 L 1 7 Z M -6 3 L 6 3 L 6 7 L -6 7 Z"), Edge, 504, 0.35f);
        Part(n + "_boot_side", -7, -5, 13, 7, g => Cel(g, "M -3.1 -4 L 3 -4 C 3.2 -1.6 5 0 7.6 1.4 C 9.6 2.4 9.8 3.8 8.8 4.6 L -3.4 4.6 C -4 2 -3.4 -1 -3.1 -4 Z", Dark(leather, 0.12f), "M -6 2.6 L 13 3 L 13 7 L -6 7 Z"), Edge, 504, 0.35f);
    }

    /// <summary>Hair swept up from the forehead. The knot sprite sits on top; the tail, if any, streams to one side.</summary>
    static void TiedHair(string n, Color c, int strands, Color? band = null, Action<Graphics> aside = null)
    {
        const float hi = FacePpu;
        Color shine = Mix(c, C(168, 178, 214), 0.5f), deep = Shadow(Shadow(c));
        Part("hair_" + n + "_front", -17, -21, 17, 22, g =>
        {
            if (strands > 0) { Lock(g, c, 2.8f, P(-8.8f, -7), P(-10.8f, 0), P(-9.6f, 8), P(-11, 14)); Lock(g, c, 2.6f, P(8.8f, -7), P(10.6f, 0), P(9.6f, 6), P(11, 11)); }
            Cel(g, "M 0 -16.6 C 7.6 -16.8 11.2 -11.6 10.8 -4.4 C 10.6 -2 10 0 9.2 1.6 C 9 -2 8.6 -5 7.2 -7 C 4.6 -10 1.6 -10.6 0 -9.4 C -1.6 -10.6 -4.6 -10 -7.2 -7 C -8.6 -5 -9 -2 -9.2 1.6 C -10 0 -10.6 -2 -10.8 -4.4 C -11.2 -11.6 -7.6 -16.8 0 -16.6 Z", c, "M 12 -14 C 8 -10 8 -6 7 -4 L 12 4 Z");
            foreach (float x in new[] { -8.4f, -5.4f, -2.4f, 2.4f, 5.4f, 8.4f }) Stroke(g, deep, 0.55f, P(x, -8.6f + Math.Abs(x) * 0.22f), P(x * 0.8f, -12.6f), P(x * 0.24f, -16.4f));
            foreach (float x in new[] { -6.8f, -3.8f, 4 }) Stroke(g, shine, 0.8f, P(x, -10), P(x * 0.8f, -13), P(x * 0.45f, -15.4f));
            if (band is Color b) Cel(g, "M -10.6 -7.4 C -5 -10.6 5 -10.6 10.6 -7.4 L 10.8 -4.6 C 5 -7.6 -5 -7.6 -10.8 -4.6 Z", b, "M 3 -11 L 12 -9 L 12 -3 L 4 -5 Z", null, 0.6f);
            if (strands > 1)
            {
                Lock(g, c, 3.4f, P(1.4f, -14.6f), P(-3, -13), P(-6, -8.6f), P(-5.8f, -2.4f));
                Lock(g, c, 2.8f, P(1.4f, -14.6f), P(0, -12), P(-2.6f, -8.4f), P(-1.6f, -4));
                Lock(g, c, 3.2f, P(1.4f, -14.6f), P(5, -12.4f), P(7.2f, -8), P(6.6f, -2.6f));
            }
        }, Edge, hi, 0.35f);
        Part("hair_" + n + "_side", -18, -21, 16, aside == null ? 22 : 50, g =>
        {
            Cel(g, "M 1 -16.6 C 6.4 -16.6 9 -12.4 8.6 -7.6 C 6 -9 4 -7.6 3 -5 C 2 -3 1.4 -1 0 -1.6 C -2 -2.4 -3.4 1 -2.8 4.4 C -5 7.6 -8.4 7 -10 3 C -12 -1 -12.4 -6 -10.4 -10.6 C -8 -15 -4 -16.8 1 -16.6 Z", c, "M -14 -4 C -10 -2 -8 3 -3 1 L -2 12 L -14 12 Z");
            Stroke(g, deep, 0.55f, P(6.6f, -8.4f), P(3, -13), P(-2, -16.2f));
            Stroke(g, deep, 0.55f, P(1.4f, -3), P(-1.4f, -10), P(-3, -16));
            Stroke(g, deep, 0.55f, P(-3.4f, 3), P(-7, -5), P(-5, -14.6f));
            Stroke(g, shine, 0.9f, P(-7.6f, -4), P(-7.6f, -9), P(-5, -13.6f));
            if (strands > 0) Lock(g, c, 2.8f, P(1.8f, -7), P(2.6f, 0), P(1, 7), P(2.2f, 13));
            if (band is Color b) Cel(g, "M 9 -7.6 C 4 -9.4 -5 -8.6 -11.4 -5 L -11.6 -2 C -5 -5.6 4 -6.4 8.8 -5 Z", b, "M -12 -4 C -8 -6 -4 -7 0 -7.4 L 0 -4 L -12 0 Z", null, 0.6f);
            aside?.Invoke(g);
            if (strands > 1) { Lock(g, c, 3, P(1, -14.6f), P(6, -13), P(8.8f, -9), P(8.6f, -3.6f)); Lock(g, c, 2.6f, P(1, -14.6f), P(4, -12), P(5.4f, -8), P(4.4f, -3)); }
        }, Edge, hi, 0.35f);
        Part("hair_" + n + "_cap", -17, -21, 17, 16, g =>
        {
            Cel(g, "M 0 -16.6 C 7.6 -16.8 11.2 -11.6 11 -4 C 10.8 3 8 8.4 4 9.6 C 1.6 10.4 -1.6 10.4 -4 9.6 C -8 8.4 -10.8 3 -11 -4 C -11.2 -11.6 -7.6 -16.8 0 -16.6 Z", c, "M 12 -14 C 8 -8 10 2 3 11 L 13 12 Z");
            foreach (float x in new[] { -8, -4.6f, -1.4f, 1.8f, 5, 8.4f }) Stroke(g, deep, 0.55f, P(x * 0.6f, 9), P(x, -2), P(x * 0.8f, -10), P(x * 0.2f, -16));
            Stroke(g, shine, 0.9f, P(-6.4f, -3), P(-5.6f, -9), P(-3, -13.6f));
            if (band is Color b) Cel(g, "M -11 -5 C -5 -2.4 5 -2.4 11 -5 L 11 -2 C 5 0.6 -5 0.6 -11 -2 Z", b, null, null, 0.6f);
        }, Edge, hi, 0.35f);
    }

    /// <summary>A long tail of hair from the crown, drawn streaming to the left.</summary>
    static void HighTail(string n, Color c, float reach)
    {
        Part("hair_" + n + "_tail", -26 * reach - 3, -14, 8, 50 * reach + 4, g =>
        {
            g.ScaleTransform(reach, reach);
            Lock(g, Dark(c, 0.18f), 7, P(1, 0), P(-9, -7), P(-15, 6), P(-13, 24), P(-20, 40));
            Lock(g, c, 7, P(1, -1), P(-7, -8), P(-12, 5), P(-9, 26), P(-13, 48));
            Lock(g, c, 6, P(1, -1), P(-10, -9), P(-18, 4), P(-17, 20), P(-25, 32));
            Lock(g, c, 5, P(1, 0), P(-6, -5), P(-8, 6), P(-6, 22), P(-9, 38));
        }, Edge, 504, 0.35f);
    }

    static void Knot(string n, Action<Graphics> draw) => Part("hair_" + n + "_knot", -16, -14, 16, 12, draw, Edge, FacePpu, 0.35f);

    static void Bun(Graphics g, Color c, float w, float h)
    {
        Cel(g, F("M {0} 3 C {1} -1 {2} {3} 0 {3} C {4} {3} {5} -1 {6} 3 C {4} 5 {2} 5 {0} 3 Z", -w * 0.8f, -w * 1.2f, -w * 0.8f, -h, w * 0.8f, w * 1.2f, w * 0.8f), c, F("M {0} {1} L {2} {1} L {2} 6 L {3} 6 Z", w * 0.3f, -h - 1, w * 2, -w * 0.2f));
        Stroke(g, Mix(c, C(168, 178, 214), 0.5f), 0.8f, P(-w * 0.55f, 0), P(-w * 0.35f, -h * 0.6f), P(w * 0.1f, -h * 0.75f));
        Stroke(g, Shadow(Shadow(c)), 0.55f, P(-w * 0.5f, 3), P(0, -h * 0.3f), P(w * 0.6f, 1.6f));
    }

    /// <summary>Straw or fringe: many short strokes hanging from one curve.</summary>
    static void Straw(Graphics g, Color c, float x0, float x1, float y, float length, float spread, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float t = i / (count - 1f), k = 2 * t - 1, x = x0 + (x1 - x0) * t, top = y + 3 * k * k, len = length * (0.86f + 0.28f * Noise(i, count, 7));
            Color tone = i % 3 == 0 ? Dark(c, 0.24f) : i % 3 == 1 ? c : Light(c, 0.16f);
            Stroke(g, Ink, 2.3f, P(x, top), P(x + k * spread * 0.5f, top + len * 0.5f), P(x + k * spread, top + len + 0.6f));
            Stroke(g, tone, 1.6f, P(x, top), P(x + k * spread * 0.5f, top + len * 0.5f), P(x + k * spread, top + len));
        }
    }

    static void Mesh(Graphics g, Color c, string area, float step)
    {
        GraphicsState st = g.Save();
        using (GraphicsPath p = Shape(area)) g.SetClip(p, CombineMode.Intersect);
        for (float k = -90; k < 90; k += step) { Line(g, c, 0.45f, P(k, -50), P(k + 100, 50)); Line(g, c, 0.45f, P(k, 50), P(k + 100, -50)); }
        g.Restore(st);
    }

    /// <summary>Tears a notch out of what has been painted so far.</summary>
    static void Tear(Graphics g, params PointF[] pts)
    {
        if (Fine) return; // the painted hem is torn already
        CompositingMode was = g.CompositingMode;
        g.CompositingMode = CompositingMode.SourceCopy;
        using (var b = new SolidBrush(Color.Transparent)) g.FillPolygon(b, pts);
        g.CompositingMode = was;
        for (int i = 0; i + 1 < pts.Length; i++) Line(g, Ink, 0.7f, pts[i], pts[i + 1]);
    }

    static readonly Color RedCord = C(172, 54, 50);

    static void People()
    {
        // The player: two coats and two ways to wear the hair, mixed freely in the wardrobe.
        foreach (string body in new[] { "player_short", "player_wide" }) faces[body] = new FaceLook { Name = body }; // for the paintings
        Color bare = C(250, 224, 206), rouge = C(178, 78, 80);
        void Self(string name, float open, float tilt, float brow, float browIn, float smile, float jaw, Color iris, bool stubble = false)
        {
            bool woman = name.StartsWith("f_");
            Head(new FaceLook { Name = "face_" + name, Bare = true, Skin = bare, Woman = woman, Lashes = woman, Lips = woman ? rouge : C(142, 78, 74), Lip = woman ? 1.6f : 1, Open = open, Tilt = tilt, BrowW = brow, BrowIn = browIn, Smile = smile, Jaw = jaw, Iris = iris, Stubble = stubble });
        }
        Self("m_calm", 1, 0.5f, 1.1f, 0, 0.4f, 0, C(74, 92, 118));
        Self("m_sharp", 0.8f, 1.05f, 1.35f, 0.8f, 0, 0.1f, C(104, 72, 46));
        Self("m_gentle", 1.15f, 0, 1, -0.5f, 1.1f, 0.35f, C(92, 74, 56));
        Self("m_bold", 0.95f, 0.4f, 1.9f, 0.3f, 1.7f, 1, C(70, 98, 82), true);
        Self("f_calm", 1.08f, 0.45f, 0.8f, 0, 0.4f, -0.5f, C(80, 96, 122));
        Self("f_sharp", 0.86f, 1.1f, 0.95f, 0.6f, 0.1f, -0.7f, C(112, 74, 48));
        Self("f_gentle", 1.24f, 0.05f, 0.75f, -0.6f, 1.2f, -0.2f, C(96, 76, 58));
        Self("f_bold", 1, 0.7f, 1.25f, 0.1f, 1.9f, -0.1f, C(72, 104, 84));
        void Wear(Garb d)
        {
            d.Skin = bare;
            Dress(d);
            Garb her = d.Copy();
            her.Name += "_f"; her.TrunkOnly = true; her.Broad *= 0.9f; her.Bust *= 1.06f; her.Waist *= 0.88f; her.Hip *= 1.14f;
            Dress(her);
        }
        Wear(new Garb
        {
            Name = "player_short", Waist = 0.96f, Hip = 0.98f, Leather = C(72, 68, 72), Trousers = C(84, 80, 86), Coat = C(84, 98, 136), Hem = C(66, 74, 100), Under = C(52, 56, 80), Shirt = C(236, 232, 222), Trim = C(222, 202, 156), Cord = RedCord, Sash = C(58, 48, 62),
            Token = true, Tassel = true, Waves = true
        });
        Wear(new Garb
        {
            Name = "player_wide", Waist = 0.92f, Hip = 0.96f, Coat = C(222, 228, 228), Hem = C(104, 150, 158), Under = C(66, 106, 116), Shirt = C(244, 242, 236), Trim = C(58, 96, 106), Cord = RedCord, Sash = C(52, 78, 92), Leather = C(84, 78, 84), Trousers = C(112, 124, 138),
            Length = 1.24f, Wide = true, Token = true, Tassel = true, Waves = true
        });
        Wear(new Garb
        {
            Name = "player_hemp", Waist = 0.98f, Hip = 1, Coat = C(156, 134, 102), Hem = C(116, 96, 74), Under = C(98, 86, 74), Shirt = C(234, 226, 206), Trim = C(104, 84, 66), Cord = C(150, 160, 116), Sash = C(84, 98, 84), Leather = C(98, 78, 62), Trousers = C(106, 100, 92),
            Length = 1.06f, Front = g =>
            {
                Cel(g, "M 5 13 L 11.6 12 L 12.4 20 L 5.6 21 Z", C(122, 130, 104), "M 9 11 L 14 11 L 14 22 L 10 22 Z", null, 0.6f);
                foreach (float y in new[] { 14.4f, 17f, 19.6f }) Stroke(g, C(234, 226, 206), 0.6f, P(4.2f, y), P(6.2f, y - 0.4f));
            }
        });
        Wear(new Garb
        {
            Name = "player_night", Waist = 0.94f, Hip = 0.97f, Coat = C(52, 60, 94), Hem = C(36, 38, 64), Under = C(98, 40, 46), Shirt = C(230, 226, 218), Trim = C(170, 54, 50), Cord = C(208, 164, 92), Sash = C(98, 38, 44), Leather = C(58, 48, 56), Trousers = C(60, 60, 78),
            Length = 1.16f, Tassel = true, Waves = true
        });
        LooseHair("loose", HairDeep, RedCord);
        Color jade = C(126, 188, 166);
        LooseHair("half_up", HairDeep, RedCord, true);
        Knot("half_up", g => { Bun(g, HairDeep, 4.2f, 5); Line(g, Ink, 2, P(-9, 1), P(9, -2.4f)); Line(g, jade, 1.2f, P(-8.6f, 0.9f), P(8.6f, -2.3f)); });
        LooseHair("short", HairDeep, RedCord, false, true);
        TiedHair("bun", HairDeep, 0);
        Knot("bun", g => { Bun(g, HairDeep, 5.4f, 6.4f); Cel(g, "M -4.6 2 C -1.6 3.2 1.6 3.2 4.6 2 L 4.4 5 C 1.6 6.2 -1.6 6.2 -4.4 5 Z", C(84, 98, 128), "M 1 1 L 6 1 L 6 7 L 1 7 Z", null, 0.6f); });
        TiedHair("twin_buns", HairDeep, 2);
        Knot("twin_buns", g => { foreach (int e in new[] { -1, 1 }) { GraphicsState st = g.Save(); g.TranslateTransform(e * 7.6f, 4); g.RotateTransform(e * 24); Bun(g, HairDeep, 4.4f, 6); Stroke(g, RedCord, 1.5f, P(-3.6f, 3), P(0, 4), P(3.6f, 3)); g.Restore(st); } });
        void Plait(Graphics g, float x0, float y0, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float y = y0 + i * 3.5f, x = x0 - (float)Math.Sin(i * 0.36f) * 1.8f, w = 2.5f - i * 0.1f;
                foreach (int e in new[] { -1, 1 }) Lock(g, HairDeep, w * 1.5f, P(x + e * w * 0.9f, y - 2.4f), P(x + e * w, y + 1), P(x - e * w * 0.3f, y + 4.6f));
            }
            float end = y0 + count * 3.5f, at = x0 - (float)Math.Sin(count * 0.36f) * 1.8f;
            Lock(g, HairDeep, 2.6f, P(at, end + 1), P(at + 0.4f, end + 4), P(at - 0.6f, end + 8));
            Cel(g, F("M {0} {1} L {2} {1} L {2} {3} L {0} {3} Z", at - 1.6f, end - 0.4f, at + 1.6f, end + 2), RedCord, null, null, 0.6f);
        }
        TiedHair("braid", HairDeep, 1, null, g => Plait(g, 0.6f, 6, 10));
        Part("hair_braid_front", -17, -21, 17, 50, g =>
        {
            Plait(g, 9.4f, 4.4f, 10);
            foreach (int e in new[] { -1, 1 }) { Lock(g, HairDeep, 6, P(0, -16), P(e * 6, -13), P(e * 9.6f, -6), P(e * 9.2f, 2)); Lock(g, HairDeep, 4.8f, P(0, -16), P(e * 4, -13), P(e * 7, -8.6f), P(e * 7.6f, -3)); }
            Lock(g, HairDeep, 2.4f, P(-9, -5), P(-10.4f, 1), P(-9.4f, 7), P(-10.6f, 12));
        }, Edge, FacePpu, 0.35f);
        TiedHair("topknot", HairDeep, 2);
        HighTail("topknot", HairDeep, 1);
        Knot("topknot", g =>
        {
            Bun(g, HairDeep, 4.6f, 6);
            Cel(g, "M -4 2 C -1.4 3 1.4 3 4 2 L 4 5 C 1.4 6 -1.4 6 -4 5 Z", RedCord, "M 1 1 L 5 1 L 5 7 L 1 7 Z", null, 0.6f);
            Stroke(g, Ink, 2, P(-10.4f, 1.6f), P(0, -0.4f), P(10.4f, -3));
            Stroke(g, C(204, 160, 88), 1.2f, P(-10, 1.5f), P(0, -0.4f), P(10, -2.9f));
            Oval(g, Ink, 11, -3.2f, 2.1f, 2.1f);
            Oval(g, C(126, 188, 166), 11, -3.2f, 1.5f, 1.5f);
        });

        // The man on the landing: torn coat, a pelt on the shoulders, and the same white strip he hung on the lamp.
        Color white = C(236, 234, 226), pelt = C(74, 66, 72), hisHair = C(50, 40, 44);
        Head(new FaceLook { Name = "duelist", Skin = C(218, 174, 142), Iris = C(116, 72, 48), Brow = hisHair, Open = 0.74f, Tilt = 0.7f, BrowW = 1.7f, BrowIn = 1.1f, Smile = -0.6f, Jaw = 0.9f, Stubble = true, Scar = true });
        void Pelt(Graphics g, float[] xs) { foreach (float x in xs) Lock(g, pelt, 4.4f, P(x * 0.45f, -40), P(x * 0.85f, -38.4f), P(x * 1.12f, -34 + Math.Abs(x) * 0.14f), P(x * 1.2f, -29.6f + Math.Abs(x) * 0.1f)); }
        Dress(new Garb
        {
            Name = "duelist", Skin = C(218, 174, 142), Bust = 1.03f, Waist = 1.08f, Hip = 1, Coat = C(128, 50, 46), Hem = C(50, 26, 40), Under = C(44, 38, 50), Shirt = C(86, 72, 72), Trim = C(66, 54, 60), Cord = white, Sash = C(48, 40, 46), Leather = C(74, 54, 48), Trousers = C(58, 50, 62),
            Length = 1.06f, Broad = 1.14f,
            Chest = g =>
            {
                Cel(g, "M -12.6 -33 L -9.4 -36 C -4 -26 4 -16 10.4 -9.6 L 9.6 -5.6 C 1 -13 -8 -23 -12.6 -33 Z", C(84, 60, 48), "M -11 -31 C -6 -22 2 -13 10 -6.6 L 9 -4 L -13 -30 Z", null, 0.7f);
                Cel(g, "M -2.6 -22.8 L 1.4 -26 L 4.8 -21.6 L 0.8 -18.4 Z", C(150, 150, 158), "M 1 -22 L 5 -22 L 1 -17 Z", null, 0.7f);
                Pelt(g, new[] { -13.4f, 13.4f, -10.6f, 10.6f, -7.6f, 7.6f });
            },
            Back = g => { Cel(g, "M 12.6 -33 L 9.4 -36 C 4 -26 -4 -16 -10.4 -9.6 L -9.6 -5.6 C -1 -13 8 -23 12.6 -33 Z", C(84, 60, 48), null, null, 0.7f); Pelt(g, new[] { -13.4f, 13.4f, -10, 10, -6.4f, 6.4f, -2.4f, 2.4f }); },
            Flank = g => Pelt(g, new[] { -9.6f, -6, 6.4f, -2.4f, 3 }),
            Front = g => { Tear(g, P(-14.6f, 34), P(-13.6f, 25), P(-11.8f, 34)); Tear(g, P(5, 35), P(6.6f, 27), P(8.4f, 35)); Tear(g, P(11.4f, 34), P(13.4f, 22), P(14.8f, 34)); Lock(g, white, 3, P(-6, 0), P(-7.4f, 9), P(-5.4f, 18), P(-7.4f, 27)); },
            Shoulder = g => { foreach (float x in new[] { -5.4f, 5.4f, -3, 3, 0 }) Lock(g, pelt, 4, P(x * 0.5f, -5), P(x * 0.9f, -1.6f), P(x * 1.15f, 2.4f), P(x * 1.1f, 6.6f - Math.Abs(x) * 0.2f)); },
            Behind = g => { Tear(g, P(-12, 38), P(-9.6f, 27), P(-8, 38)); Tear(g, P(4, 38), P(5.6f, 30), P(8, 38)); Tear(g, P(11, 38), P(13.6f, 24), P(15, 38)); }
        });
        TiedHair("duelist", hisHair, 2);
        HighTail("duelist", hisHair, 0.84f);
        Knot("duelist", g =>
        {
            Lock(g, hisHair, 4, P(0, 3), P(3, -4), P(8, -8), P(12, -7));
            Lock(g, hisHair, 4, P(0, 3), P(-2, -5), P(-7, -10), P(-11, -9));
            Lock(g, hisHair, 4.4f, P(0, 3), P(1, -5), P(-1, -11), P(2, -13));
            Cel(g, "M -4.4 0.6 C -1.4 2 1.4 2 4.4 0.6 L 4.2 4.4 C 1.4 5.6 -1.4 5.6 -4.2 4.4 Z", white, "M 1 0 L 5 0 L 5 6 L 1 6 Z", null, 0.6f);
            Lock(g, white, 2.4f, P(3, 3), P(8, 3), P(11, 7), P(14, 8));
        });

        // Luc Nghi: straw raincoat, coins on a string, a braid going grey, eyes that have counted worse than you.
        Color straw = C(190, 160, 106), herHair = C(84, 82, 92);
        Head(new FaceLook { Name = "ferryman", Woman = true, Skin = C(226, 186, 154), Iris = C(86, 112, 84), Brow = C(70, 64, 72), Open = 0.72f, Tilt = 0.3f, BrowW = 0.95f, Smile = 1.1f, Jaw = -0.2f, Tired = true });
        Dress(new Garb
        {
            Name = "ferryman", Skin = C(226, 186, 154), Bust = 1.03f, Waist = 0.9f, Hip = 1.06f, Coat = C(116, 134, 108), Hem = C(62, 82, 80), Under = C(88, 78, 70), Shirt = C(228, 218, 194), Trim = C(198, 176, 124), Cord = C(150, 108, 62), Sash = C(94, 78, 60), Leather = C(112, 86, 62), Trousers = C(92, 84, 78),
            Length = 1.16f, Broad = 0.9f,
            Chest = g => { Straw(g, straw, -13, 13, -33, 15, 4, 25); Straw(g, straw, -9, 9, -38.6f, 12, 6, 19); Stroke(g, C(120, 84, 52), 1.6f, P(-6.6f, -38), P(0, -34.6f), P(6.6f, -38)); },
            Back = g => { Straw(g, straw, -13, 13, -28, 24, 4, 27); Straw(g, straw, -13, 13, -35, 20, 4, 25); Straw(g, straw, -9, 9, -40, 16, 6, 19); },
            Flank = g => { Straw(g, straw, -9, 8, -31, 20, 3, 17); Straw(g, straw, -7, 6.6f, -38.6f, 16, 4, 15); },
            Shoulder = g => { Straw(g, straw, -4.6f, 4.6f, -5.6f, 15, 2.6f, 10); },
            Front = g => { for (int i = 0; i < 5; i++) { float y = 14 + i * 2.7f; Oval(g, Ink, -5.4f - i * 0.3f, y, 1.9f, 1.7f); Oval(g, C(196, 150, 84), -5.4f - i * 0.3f, y, 1.4f, 1.2f); Oval(g, Ink, -5.4f - i * 0.3f, y, 0.4f, 0.4f); } }
        });
        TiedHair("ferryman", herHair, 1);
        Part("hair_ferryman_front", -17, -21, 17, 48, g =>
        {
            // parted in the middle, one thick braid brought forward over the shoulder
            foreach (int e in new[] { -1, 1 }) { Lock(g, herHair, 6, P(0, -16), P(e * 6, -13), P(e * 9.6f, -6), P(e * 9.2f, 2)); Lock(g, herHair, 4.4f, P(0, -16), P(e * 4, -13), P(e * 7, -8.6f), P(e * 7.6f, -3)); }
            Lock(g, C(196, 196, 204), 1.6f, P(0.4f, -15.6f), P(4.6f, -12.6f), P(7.6f, -7.6f), P(8, -2));
            for (int i = 0; i < 9; i++)
            {
                float y = 8 + i * 3.5f, x = 11.4f - (float)Math.Sin(i * 0.36f) * 1.8f, w = 2.3f - i * 0.1f;
                foreach (int e in new[] { -1, 1 }) Lock(g, i % 3 == 1 && e > 0 ? C(188, 188, 198) : herHair, w * 1.5f, P(x + e * w * 0.9f, y - 2.4f), P(x + e * w, y + 1), P(x - e * w * 0.3f, y + 4.6f));
            }
            Cel(g, "M 9.4 38.8 L 12.2 38.8 L 12 41 L 9.6 41 Z", C(150, 108, 62), null, null, 0.6f);
            Lock(g, herHair, 2.6f, P(10.8f, 40.6f), P(11, 43.6f), P(10.2f, 47));
        }, Edge, FacePpu, 0.35f);

        // The net mender: scarf, rolled sleeves, a net over one shoulder and an apron that has seen fish.
        Color scarf = C(178, 98, 72), dark = C(56, 46, 50), net = C(226, 214, 180);
        Head(new FaceLook { Name = "fisher", Woman = true, Skin = C(226, 182, 148), Iris = C(92, 74, 56), Brow = dark, Open = 1, Tilt = 0.2f, BrowW = 0.9f, BrowIn = 0.3f, Smile = 0.1f, Freckles = true });
        Dress(new Garb
        {
            Name = "fisher", Skin = C(226, 182, 148), Bust = 1.06f, Waist = 0.84f, Hip = 1.2f, Coat = C(88, 124, 126), Hem = C(54, 80, 96), Under = C(140, 86, 70), Shirt = C(230, 220, 202), Trim = C(212, 164, 122), Cord = C(202, 168, 110), Sash = C(118, 82, 66), Leather = C(120, 96, 74), Trousers = C(98, 90, 92),
            Length = 0.94f, Broad = 0.88f, Rolled = true,
            Chest = g => { const string over = "M 14 -35 C 10 -39 7 -39.6 5 -39 C 2 -28 -4 -16 -10 -8 L -9.6 -1 C -2 -8 9 -22 14 -35 Z"; Cel(g, over, C(128, 122, 104), "M 14 -34 C 8 -20 0 -8 -10 0 L -10 -3 C 0 -12 8 -24 12 -36 Z", null, 0.8f); Mesh(g, net, over, 3.4f); },
            Back = g => { const string over = "M -14 -35 C -10 -39 -7 -39.6 -5 -39 C -2 -28 4 -16 10 -8 L 9.6 -1 C 2 -8 -9 -22 -14 -35 Z"; Cel(g, over, C(128, 122, 104), null, null, 0.8f); Mesh(g, net, over, 3.4f); },
            Front = g =>
            {
                Cel(g, "M -7.6 -1 L 7.6 -1 C 9 8 9.6 16 9.8 25 C 4 27 -4 27 -9.8 25 C -9.6 16 -9 8 -7.6 -1 Z", C(222, 208, 178), "M 3 -2 C 4 8 4 18 3 28 L 11 28 L 9 -2 Z", null, 0.75f);
                Cel(g, "M -5 8 L 4 8 L 4 15.6 C 1 17 -2 17 -5 15.6 Z", C(206, 190, 156), "M 1 8 L 5 8 L 5 17 L 1 17 Z", null, 0.6f);
                Line(g, Ink, 1.5f, P(-1, 5), P(0.6f, 12)); Line(g, C(214, 190, 140), 0.9f, P(-1, 5), P(0.6f, 12));
                Stroke(g, C(178, 98, 72), 0.8f, P(-9.4f, 22), P(0, 24), P(9.4f, 22));
            }
        });
        TiedHair("fisher", dark, 1);
        Part("hair_fisher_front", -17, -21, 17, 22, g =>
        {
            Lock(g, dark, 3, P(-8.6f, -6), P(-10.4f, 1), P(-9, 8), P(-10.4f, 13));
            Lock(g, dark, 2.8f, P(8.6f, -6), P(10.2f, 1), P(9, 7), P(10, 11));
            Lock(g, dark, 5, P(1, -12), P(-4, -11), P(-7.4f, -7.4f), P(-7.8f, -1.6f));
            Lock(g, dark, 5, P(-1, -12), P(4.6f, -11), P(7.6f, -7), P(7.6f, -2.4f));
            Cel(g, "M 0 -17.6 C 8 -17.6 12 -12.4 11.4 -5.4 C 7 -9.6 3 -11 0 -11 C -3 -11 -7 -9.6 -11.4 -5.4 C -12 -12.4 -8 -17.6 0 -17.6 Z", scarf, "M 13 -14 C 8 -13 6 -11 5 -9 L 13 -3 Z", "M -8 -13 C -6 -15.4 -3 -16.4 0 -16.6 L 0 -15.6 C -3 -15.2 -5.4 -14 -7.4 -11.8 Z");
            foreach (var q in new[] { P(-6, -11.4f), P(-1.6f, -13.4f), P(3.4f, -13), P(7.6f, -10) }) Oval(g, C(240, 222, 190), q.X, q.Y, 0.75f, 0.75f);
        }, Edge, FacePpu, 0.35f);
        Part("hair_fisher_side", -18, -21, 16, 22, g =>
        {
            Bunch(g, dark, -11, 3, 4.6f);
            Lock(g, dark, 3, P(2, -7), P(2.8f, 0), P(1.2f, 7), P(2.2f, 12));
            Lock(g, dark, 4.4f, P(0, -11), P(5, -10.4f), P(8.4f, -7.4f), P(8, -3));
            Cel(g, "M 1 -17.4 C 7 -17.4 10 -13 9.4 -7.4 C 5 -10 0 -8 -4 -1 C -6 3 -9 5.6 -11 4 C -13 0 -13 -6 -10.6 -11.4 C -8 -15.8 -4 -17.6 1 -17.4 Z", scarf, "M -14 -6 C -8 -4 -4 -6 0 -10 L -4 0 L -10 8 L -14 6 Z", null);
        }, Edge, FacePpu, 0.35f);
        Part("hair_fisher_cap", -17, -21, 17, 16, g =>
        {
            Bunch(g, dark, 0, 7.6f, 5.4f);
            Cel(g, "M 0 -17.6 C 8 -17.8 12 -12 11.6 -4 C 10 2 5 5 0 5.6 C -5 5 -10 2 -11.6 -4 C -12 -12 -8 -17.8 0 -17.6 Z", scarf, "M 13 -14 C 9 -8 9 0 2 6 L 13 6 Z");
            Cel(g, "M -3 3 C -1 2 1 2 3 3 L 5 9 L 1 6.4 L -4 10 Z", scarf, null, null, 0.7f);
            foreach (var q in new[] { P(-6, -9), P(-1.6f, -12.4f), P(3.4f, -8), P(-3, -4), P(6.6f, -3.4f) }) Oval(g, C(240, 222, 190), q.X, q.Y, 0.75f, 0.75f);
        }, Edge, FacePpu, 0.35f);

        // The herbalist from the hills: long coat, a pack basket taller than his shoulders, a sprig behind the ear.
        Color brown = C(98, 72, 58), leaf = C(122, 164, 96), wicker = C(170, 130, 84);
        Head(new FaceLook { Name = "herbalist", Skin = C(238, 204, 178), Iris = C(82, 118, 92), Brow = C(76, 54, 46), Open = 0.95f, Tilt = 0.15f, BrowW = 1, BrowIn = -0.3f, Smile = 0.7f });
        Dress(new Garb
        {
            Name = "herbalist", Skin = C(238, 204, 178), Bust = 0.96f, Waist = 0.86f, Hip = 0.92f, Coat = C(78, 108, 84), Hem = C(36, 56, 62), Under = C(204, 192, 154), Shirt = C(240, 236, 222), Trim = C(180, 152, 92), Cord = C(128, 90, 58), Sash = C(70, 60, 50), Leather = C(98, 78, 58), Trousers = C(84, 88, 78),
            Length = 1.2f, Broad = 0.92f,
            Chest = g => { foreach (bool m in new[] { false, true }) Cel(g, "M 7.4 -38 L 10.6 -36.6 C 10 -26 9.6 -16 9.4 -7 L 6.6 -7 C 6.8 -18 7.4 -28 7.4 -38 Z", C(122, 86, 56), "M 9 -38 L 12 -38 L 12 -6 L 8.6 -6 Z", null, 0.7f, m); },
            Front = g =>
            {
                Cel(g, "M -11 1.6 C -9 0.6 -6.6 0.6 -4.8 1.6 C -4 5 -4.2 8 -5 10 C -7 11 -9.4 11 -11.2 10 C -12 7 -11.8 4 -11 1.6 Z", C(150, 112, 72), "M -7 0 L -3 0 L -3 12 L -7 12 Z", null, 0.7f);
                Stroke(g, leaf, 1.6f, P(-8.6f, 2), P(-10, -2), P(-9, -5));
                Stroke(g, leaf, 1.6f, P(-7.4f, 2), P(-6.4f, -1.6f), P(-7.2f, -4.6f));
                Cel(g, "M 8 1.6 C 9.6 0.8 11.4 0.8 12.8 1.8 C 13.8 4.4 14 7 13.6 9 C 12 10 10 10 8.6 9 Z", C(132, 96, 66), "M 11 0 L 15 0 L 15 11 L 11 11 Z", null, 0.7f);
            }
        });
        LooseHair("herbalist", brown, leaf, true);
        Pack("pack_basket", wicker, leaf);

        // The porter: bare arms, a towel round the neck, rope for a belt, a grin that arrives before he does.
        Color tan = C(212, 160, 122), towel = C(232, 226, 208), black = C(44, 38, 44);
        Head(new FaceLook { Name = "porter", Beard = true, Skin = tan, Iris = C(84, 56, 44), Brow = black, Open = 1.12f, Tilt = 0.1f, BrowW = 1.8f, BrowIn = -0.4f, Smile = 1.8f, Jaw = 1.1f });
        Dress(new Garb
        {
            Name = "porter", Skin = tan, Bust = 1.05f, Waist = 1.18f, Hip = 1.08f, Coat = C(180, 118, 66), Hem = C(110, 62, 54), Under = C(98, 70, 60), Shirt = towel, Trim = C(96, 66, 54), Cord = C(218, 198, 150), Sash = C(88, 62, 54), Leather = C(110, 88, 72), Trousers = C(104, 98, 96),
            Length = 0.62f, Broad = 1.2f, Bare = true,
            Chest = g =>
            {
                if (!Fine) Cel(g, "M -4.8 -40.6 L 4.8 -40.6 L 5 -36 L 0.6 -16 L -5.6 -33 Z", tan, "M -5 -41 L 6 -41 L 4 -35 C 1 -34 -2 -35 -5 -37 Z M 1.4 -30 L 6 -36 L 2 -14 Z", null, 0.6f);
                foreach (bool m in new[] { false, true }) Cel(g, "M 3.6 -41 C 7 -40.6 9.4 -39 10.4 -36.4 C 9.6 -30 8.6 -25 8.4 -19 L 3.4 -19.6 C 3.8 -26 4.4 -31 3 -36 Z", towel, "M 6.4 -40 C 7 -32 6 -26 6 -18 L 11 -18 L 12 -38 Z", null, 0.7f, m);
                foreach (int e in new[] { -1, 1 }) Stroke(g, C(178, 74, 58), 0.8f, P(e * 3.7f, -22.4f), P(e * 6, -21.8f), P(e * 8.4f, -21.8f));
            },
            Back = g => Cel(g, "M -10.4 -36.4 C -8 -40.6 -4 -41.6 0 -41 C 4 -41.6 8 -40.6 10.4 -36.4 C 6 -33.6 -6 -33.6 -10.4 -36.4 Z", towel, "M 1 -42 C 4 -38 6 -36 11 -36 L 11 -32 L 0 -33 Z", null, 0.7f),
            Flank = g => Cel(g, "M -5.4 -39 C -2 -41.6 4 -41.6 6.4 -39 C 8 -33 8 -26 7.4 -20 L 3.6 -20 C 4 -27 3 -33 1 -36 C -1.6 -35.4 -4 -36 -5.4 -39 Z", towel, "M 4 -36 L 9 -36 L 9 -18 L 5.4 -18 Z", null, 0.7f)
        });
        TiedHair("porter", black, 2, C(178, 74, 58));
        Knot("porter", g => { Lock(g, black, 3.4f, P(0, 3), P(3, -2), P(6, -4), P(9, -3)); Lock(g, black, 3.4f, P(0, 3), P(-2, -3), P(-5, -6), P(-8, -5)); Lock(g, black, 3.6f, P(0, 3), P(0.4f, -3), P(-1, -7), P(1, -9)); });

        // Diep Tao: a white streak, a braided bun held by a ginkgo pin, fern on a green coat, a rust sash and two vials within reach.
        Color night = C(66, 54, 56), rust = C(150, 66, 50), gold = C(206, 160, 82), healerSkin = C(230, 188, 156);
        Head(new FaceLook { Name = "healer", Woman = true, Skin = healerSkin, Iris = C(98, 66, 46), Brow = night, Open = 0.88f, Tilt = 0.45f, BrowW = 0.95f, BrowIn = -0.2f, Smile = 1.4f, Jaw = -0.2f, Lashes = true });
        Dress(new Garb
        {
            Name = "healer", Skin = healerSkin, Bust = 1.08f, Waist = 0.84f, Hip = 1.18f, Coat = C(70, 88, 74), Hem = C(48, 62, 54), Under = C(74, 58, 56), Shirt = C(236, 226, 204), Trim = C(166, 134, 82), Cord = gold, Sash = rust, Leather = rust, Trousers = C(82, 66, 64),
            Length = 1.08f, Broad = 0.92f,
            Front = g =>
            {
                Stroke(g, gold, 0.8f, P(-9.6f, 27), P(-8.6f, 19), P(-5, 9));
                for (int i = 0; i < 6; i++) { float t = i / 5f, x = -9.4f + 4 * t, y = 24.6f - 14 * t, r = 3.4f - 1.8f * t; Stroke(g, gold, 1, P(x, y), P(x - r * 0.7f, y - r * 0.9f)); Stroke(g, gold, 1, P(x, y), P(x + r, y - r * 0.6f)); }
                Cel(g, "M 0 0 L 3 0 C 3.6 9 4.4 17 5.4 25 L 1.6 23.6 C 1 15 0.4 8 0 0 Z", rust, "M 2 0 L 4 0 L 7 26 L 3.6 26 Z", null, 0.7f);
                Vials(g);
            },
            Behind = g => { g.ScaleTransform(-1, 1); Vials(g); }
        });
        TiedHair("healer", night, 1);
        Part("hair_healer_front", -17, -21, 17, 22, g =>
        {
            Lock(g, night, 2.4f, P(-8.8f, -6), P(-10.6f, 1), P(-9.4f, 8), P(-10.6f, 13));
            Lock(g, night, 2.4f, P(8.8f, -6), P(10.4f, 1), P(9.4f, 7), P(10.6f, 12));
            Cel(g, "M 0 -17 C 8 -17 11.6 -11.8 11 -4.4 C 10.8 -1.6 10 0.6 9.2 2 C 9.2 -3 7 -8.4 -1.4 -12.4 C -5 -9.4 -8.6 -4.6 -9.2 2 C -10 0.6 -10.8 -1.6 -11 -4.4 C -11.6 -11.8 -8 -17 0 -17 Z", night, "M 12 -14 C 9 -10 9 -4 9 2 L 13 3 Z");
            foreach (float x in new[] { 2.4f, 5.2f, 7.8f }) Stroke(g, Shadow(Shadow(night)), 0.55f, P(x + 1.6f, -5.6f), P(x, -11), P(-1, -15.6f));
            Lock(g, C(208, 204, 204), 2.6f, P(-1.4f, -14.6f), P(-5, -11.6f), P(-8, -6.4f), P(-9, 0));
        }, Edge, FacePpu, 0.35f);
        Part("hair_healer_side", -23, -21, 16, 22, g =>
        {
            Braid(g, night, -11.4f, 3.4f);
            Ginkgo(g, gold, -12, -3.4f, -1);
            Cel(g, "M 1 -17 C 6.6 -17 9.4 -12.8 9 -7.6 C 6 -10 3.6 -8.6 2.4 -5 C 1.4 -2.6 1 -1 0 -1.6 C -2 -2.4 -3.4 1 -2.8 3.6 C -5.4 5 -8.4 4.4 -10 1.6 C -12 -2 -12.4 -6.6 -10.4 -11 C -8 -15.4 -4 -17.2 1 -17 Z", night, "M -14 -4 C -10 -2 -8 2 -3 0 L -2 8 L -14 8 Z");
            foreach (float y in new[] { -13f, -9.6f, -6 }) Stroke(g, Shadow(Shadow(night)), 0.55f, P(3, y - 1), P(-3, y + 0.6f), P(-9, y + 4));
            Lock(g, C(208, 204, 204), 2.4f, P(5.6f, -14), P(3, -9.6f), P(-2, -6.4f), P(-7, -5));
            Lock(g, night, 2.2f, P(1.8f, -6), P(2.8f, 1), P(1.4f, 7), P(2.4f, 12));
        }, Edge, FacePpu, 0.35f);
        Part("hair_healer_cap", -17, -21, 21, 18, g =>
        {
            Cel(g, "M 0 -17 C 8 -17.2 11.6 -11.8 11.2 -4 C 10.8 3 8 7 4 8 L -4 8 C -8 7 -10.8 3 -11.2 -4 C -11.6 -11.8 -8 -17.2 0 -17 Z", night, "M 12 -14 C 8 -8 10 2 3 10 L 13 10 Z");
            foreach (float x in new[] { -8, -4.6f, -1.4f, 1.8f, 5, 8.4f }) Stroke(g, Shadow(Shadow(night)), 0.55f, P(x * 0.5f, 0), P(x, -7), P(x * 0.6f, -15.6f));
            Braid(g, night, 0, 5);
            Ginkgo(g, gold, 4, 0.4f, 1);
        }, Edge, FacePpu, 0.35f);

        // The sister: a girl's face under an old woman's hair, dark brows that kept their years, a mended coat and the family's white strip.
        Color ash = C(206, 208, 216), pale = C(236, 208, 192), dusk = C(104, 116, 142);
        Head(new FaceLook { Name = "sister", Woman = true, Skin = pale, Iris = C(72, 84, 110), Brow = C(52, 46, 56), Open = 1.1f, Tilt = 0.1f, BrowW = 0.9f, BrowIn = -0.5f, Smile = -0.1f, Jaw = -0.3f });
        Dress(new Garb
        {
            Name = "sister", Skin = pale, Bust = 1, Waist = 0.82f, Hip = 1.04f, Coat = dusk, Hem = C(70, 80, 106), Under = C(120, 108, 112), Shirt = C(232, 226, 214), Trim = C(150, 158, 178), Cord = C(172, 54, 50), Sash = C(240, 240, 234), Leather = C(100, 82, 72), Trousers = C(88, 86, 98),
            Length = 1.02f, Broad = 0.86f,
            Front = g =>
            {
                Cel(g, "M 4 12 L 11 11 L 11.6 19 L 4.6 20 Z", C(134, 128, 128), "M 8 10 L 13 10 L 13 21 L 9 21 Z", null, 0.6f);
                foreach (float y in new[] { 13f, 15.6f, 18.2f }) Stroke(g, C(232, 226, 214), 0.6f, P(3.2f, y), P(5.2f, y - 0.4f));
                Tear(g, P(-12, 34), P(-10.4f, 26), P(-8.6f, 34));
            }
        });
        LooseHair("sister", ash, C(250, 250, 244));

        // The abbot: a clean dark robe, a red cord, a grey topknot, and a smile that has been paid for.
        Color iron = C(150, 150, 158), wine = C(112, 52, 56), oldSkin = C(230, 198, 172);
        Head(new FaceLook { Name = "abbot", Beard = true, Skin = oldSkin, Iris = C(96, 82, 60), Brow = C(132, 130, 138), Open = 0.7f, Tilt = 0.2f, BrowW = 1.3f, BrowIn = -0.6f, Smile = 1.5f, Jaw = 0.3f });
        Dress(new Garb
        {
            Name = "abbot", Skin = oldSkin, Bust = 1, Waist = 1, Hip = 1.02f, Coat = C(66, 58, 72), Hem = wine, Under = C(150, 128, 104), Shirt = C(238, 230, 212), Trim = C(190, 146, 80), Cord = C(176, 58, 48), Sash = wine, Leather = C(74, 54, 52), Trousers = C(70, 64, 74),
            Length = 1.22f, Broad = 1, Wide = true, Tassel = true,
            Front = g => { for (int i = 0; i < 7; i++) { float y = 10 + i * 2.5f; Oval(g, Ink, 7.6f + i * 0.2f, y, 1.6f, 1.6f); Oval(g, C(150, 96, 62), 7.6f + i * 0.2f, y, 1.1f, 1.1f); } }
        });
        TiedHair("abbot", iron, 1, wine);
        Knot("abbot", g => { Bun(g, iron, 5, 5.4f); Line(g, Ink, 2.2f, P(-10, -3), P(10, -5)); Line(g, C(206, 160, 82), 1.3f, P(-10, -3), P(10, -5)); });

        // The wick keeper: a face of twenty, a grey work apron spotted with oil, hair tied up so it will not catch.
        Color coal = C(48, 42, 52), oil = C(150, 122, 78);
        Head(new FaceLook { Name = "novice", Woman = true, Skin = C(244, 214, 192), Iris = C(110, 88, 62), Brow = coal, Open = 1.05f, Tilt = 0.35f, BrowW = 0.85f, Smile = 0.3f, Jaw = -0.3f, Lashes = true });
        Dress(new Garb
        {
            Name = "novice", Skin = C(244, 214, 192), Bust = 1, Waist = 0.86f, Hip = 1.04f, Coat = C(128, 118, 112), Hem = C(84, 74, 78), Under = C(112, 92, 82), Shirt = C(232, 224, 208), Trim = C(112, 52, 56), Cord = C(176, 58, 48), Sash = C(84, 62, 60), Leather = C(96, 76, 64), Trousers = C(90, 82, 84),
            Length = 0.9f, Broad = 0.86f, Rolled = true,
            Front = g =>
            {
                Cel(g, "M -7 -1 L 7 -1 C 8.4 7 8.8 14 9 21 C 4 23 -4 23 -9 21 C -8.8 14 -8.4 7 -7 -1 Z", C(188, 176, 156), "M 3 -2 C 4 7 4 16 3 24 L 10 24 L 8 -2 Z", null, 0.7f);
                foreach (var q in new[] { P(-4, 6), P(2, 11), P(-1.6f, 16), P(5, 17) }) Oval(g, oil, q.X, q.Y, 1.5f, 1.1f);
            }
        });
        TiedHair("novice", coal, 2, C(176, 58, 48));
        Knot("novice", g => Bun(g, coal, 5.6f, 5.4f));

        // The wanderer at the gate: a robe that used to be the temple's, patched with everything else since.
        Color rust2 = C(126, 74, 58), moss = C(104, 112, 86);
        Head(new FaceLook { Name = "wanderer", Stubble = true, Scar = true, Skin = C(218, 178, 146), Iris = C(70, 96, 104), Brow = C(70, 58, 56), Open = 0.82f, Tilt = 0.1f, BrowW = 1.4f, BrowIn = 0.2f, Smile = 0.8f, Jaw = 0.5f });
        Dress(new Garb
        {
            Name = "wanderer", Skin = C(218, 178, 146), Bust = 1.02f, Waist = 0.96f, Hip = 1, Coat = moss, Hem = C(66, 58, 72), Under = C(120, 104, 88), Shirt = C(214, 204, 182), Trim = C(112, 52, 56), Cord = C(170, 140, 96), Sash = rust2, Leather = C(94, 72, 58), Trousers = C(84, 80, 80),
            Length = 1.04f, Broad = 1.02f,
            Front = g =>
            {
                Cel(g, "M -10 9 L -3 8 L -2.4 16 L -9.4 17 Z", rust2, "M -6 7 L -1 7 L -1 18 L -5 18 Z", null, 0.6f);
                Cel(g, "M 4 15 L 10.6 14 L 11.4 21 L 4.8 22 Z", C(132, 126, 138), null, null, 0.6f);
                foreach (float x in new[] { -9f, -6.4f, -3.8f }) Stroke(g, C(214, 204, 182), 0.6f, P(x, 7.4f), P(x + 0.6f, 9.6f));
                Tear(g, P(8, 34), P(9.4f, 27), P(11.4f, 34));
            }
        });
        LooseHair("wanderer", C(84, 68, 62), rust2, true);

        Part("hat", -26, -26, 26, 7, g =>
        {
            Cel(g, "M 0 -23 C 5 -17 15 -7 23.4 -0.6 C 16 4.6 6 5.4 0 5.4 C -6 5.4 -16 4.6 -23.4 -0.6 C -15 -7 -5 -17 0 -23 Z", C(204, 174, 118), "M 1 -24 C 4 -14 8 -6 9 7 L 26 7 L 26 -2 Z M -26 1 C -12 5.4 12 5.4 26 1 L 26 8 L -26 8 Z", "M -2.4 -19 C -8 -13 -13 -7.4 -18.4 -2.4 L -15.4 -1.4 C -11 -7 -6 -13 -1.6 -18.6 Z");
            for (int i = -4; i <= 4; i++) Stroke(g, C(140, 110, 68), 0.5f, P(i * 0.35f, -20), P(i * 2.6f, -9), P(i * 5, 3 - Math.Abs(i) * 0.6f));
            foreach (float t in new[] { 0.34f, 0.6f, 0.84f }) Stroke(g, C(150, 118, 74), 0.5f, P(-23 * t, -23 + 22 * t), P(0, -22 + 25.6f * t), P(23 * t, -23 + 22 * t));
        }, Edge, 504, 0.35f);
    }

    static void Vials(Graphics g)
    {
        foreach (float x in new[] { 8.2f, 11.2f }) { Cel(g, F("M {0} 1 L {1} 1 L {1} 8 L {0} 8 Z", x - 1.2f, x + 1.2f), C(196, 104, 38), null, null, 0.6f); Oval(g, C(226, 206, 170), x, 0.6f, 1.2f, 0.9f); }
        Cel(g, "M 6 5.4 L 13.4 5.4 C 14 8.6 14 11 13.4 13.6 C 11 14.6 8.4 14.6 6.4 13.6 C 5.8 11 5.8 8 6 5.4 Z", C(110, 78, 56), "M 10.6 5 L 15 5 L 15 15 L 11 15 Z", null, 0.7f);
        Oval(g, C(206, 160, 82), 9.8f, 9.6f, 0.8f, 0.8f);
    }

    /// <summary>A braid wound into a low bun.</summary>
    static void Braid(Graphics g, Color c, float x, float y)
    {
        for (int ring = 0; ring < 2; ring++)
            for (int i = 0; i < 8 - 3 * ring; i++)
            {
                double a = i * 2 * Math.PI / (8 - 3 * ring) + ring;
                float r = 4.2f - 2.4f * ring, px = x + r * (float)Math.Cos(a), py = y + r * (float)Math.Sin(a);
                Oval(g, Shadow(Shadow(c)), px, py, 2.4f, 2);
                Oval(g, i % 2 == 0 ? c : Mix(c, C(168, 178, 214), 0.16f), px - 0.25f, py - 0.3f, 1.9f, 1.5f);
            }
        Oval(g, c, x, y, 1.4f, 1.2f);
    }

    /// <summary>A hairpin ending in two ginkgo leaves; way is the side they stick out on.</summary>
    static void Ginkgo(Graphics g, Color c, float x, float y, int way)
    {
        Line(g, Ink, 1.5f, P(x - way * 5, y), P(x + way * 7, y)); Line(g, c, 0.9f, P(x - way * 5, y), P(x + way * 7, y));
        foreach (float up in new[] { -3.4f, 1.6f })
        {
            PointF[] fan = { P(x + way * 5, y), P(x + way * 5.6f, y + up - 2.4f), P(x + way * 8, y + up - 1.6f), P(x + way * 9.4f, y + up + 1) };
            Poly(g, c, fan); Line(g, Ink, 0.5f, fan[0], fan[1], fan[2], fan[3], fan[0]);
        }
    }

    static void Bunch(Graphics g, Color c, float x, float y, float size)
    {
        GraphicsState st = g.Save();
        g.TranslateTransform(x, y);
        Bun(g, c, size * 0.8f, size);
        g.Restore(st);
    }

    /// <summary>A pack basket seen from behind or from the front, joint between the shoulders.</summary>
    static void Pack(string name, Color wicker, Color leaf)
    {
        Part(name, -20, -34, 20, 34, g =>
        {
            foreach (var q in new[] { P(-11, -24), P(-6, -29), P(-1, -26), P(5, -31), P(10, -25), P(13, -19) })
            {
                Stroke(g, Ink, 2.2f, P(q.X * 0.7f, -6), P(q.X * 0.9f, q.Y * 0.6f), q);
                Stroke(g, Dark(leaf, 0.25f), 1.4f, P(q.X * 0.7f, -6), P(q.X * 0.9f, q.Y * 0.6f), q);
                foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 3; i++) Lock(g, (i + (int)q.X) % 2 == 0 ? leaf : Dark(leaf, 0.2f), 2.8f, P(q.X * (0.96f - i * 0.05f), q.Y + i * 4.4f + 1), P(q.X + e * 2.6f, q.Y + i * 4.4f - 1.4f), P(q.X + e * 5, q.Y + i * 4.4f - 0.6f));
            }
            Oval(g, C(196, 84, 70), -3.4f, -17, 1.5f, 1.5f);
            Oval(g, C(196, 84, 70), 7.4f, -19, 1.5f, 1.5f);
            Cel(g, "M -14.6 -9 C -5 -5.4 5 -5.4 14.6 -9 C 14.4 6 12.6 20 10.4 30 C 4 32.4 -4 32.4 -10.4 30 C -12.6 20 -14.4 6 -14.6 -9 Z", wicker, "M 5 -10 C 7 6 6 20 3 34 L 16 34 L 16 -10 Z");
            Mesh(g, Dark(wicker, 0.36f), "M -14 -6 C -5 -2 5 -2 14 -6 C 13.8 7 12 20 10 29.4 C 4 31.6 -4 31.6 -10 29.4 C -12 20 -13.8 7 -14 -6 Z", 4.4f);
            Cel(g, "M -15.4 -11 C -5 -7 5 -7 15.4 -11 L 15 -6.6 C 5 -2.8 -5 -2.8 -15 -6.6 Z", Light(wicker, 0.14f), "M 5 -10 L 17 -13 L 17 -4 L 4 -3 Z", null, 0.7f);
        }, Edge, 504, 0.35f);
    }

    /// <summary>A row of small stitched waves between two points.</summary>
    static void Waves(Graphics g, Color c, float x0, float y0, float x1, float y1, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float t = (i + 0.5f) / count, x = x0 + (x1 - x0) * t, y = y0 + (y1 - y0) * t, w = Math.Abs(x1 - x0) / count / 2;
            Stroke(g, c, 0.6f, P(x - w, y), P(x - w * 0.2f, y - w * 1.3f), P(x + w * 0.7f, y - w * 0.9f), P(x + w * 0.3f, y - w * 0.2f));
            Stroke(g, c, 0.45f, P(x - w * 0.5f, y), P(x, y - w * 0.6f), P(x + w * 0.4f, y - w * 0.5f));
        }
    }

    /// <summary>Creases where a sleeve bends.</summary>
    static void Folds(Graphics g, Color c)
    {
        Stroke(g, c, 0.55f, P(-4, 16.6f), P(-1.4f, 18.2f), P(1, 17.6f));
        Stroke(g, c, 0.55f, P(3.8f, 18.6f), P(1.6f, 20.4f), P(-1, 20.6f));
        Stroke(g, c, 0.5f, P(-3.6f, 7), P(-1.6f, 10), P(0.6f, 11.4f));
    }

    static void Fist(Graphics g, Color skin)
    {
        Cel(g, "M -3 -3.6 C -1 -4.4 1.6 -4.4 3 -3.4 C 4 -1.6 3.8 1.6 3 3.6 C 1.6 5 -1.2 5 -2.4 4 C -3.8 1.6 -4 -1.6 -3 -3.6 Z", skin, "M 1.6 -5 C 2.4 -1 1.6 2 0.6 6 L 6 6 L 6 -5 Z", null, 0.7f);
        foreach (float y in new[] { 0.6f, 2.2f }) Stroke(g, Shadow(Shadow(skin)), 0.45f, P(-0.4f, y), P(1.4f, y + 0.4f), P(3, y));
        Cel(g, "M -3 -2.6 C -4.4 -1 -4 1.4 -2.4 2.4 C -1.4 1.8 -1.4 0 -1.8 -1.8 Z", skin, null, null, 0.6f);
    }
}
