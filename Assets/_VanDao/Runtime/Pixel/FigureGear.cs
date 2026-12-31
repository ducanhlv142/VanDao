using System;
using VanDao.Core;

namespace VanDao
{
    // Real things on the body: weapons by item, what sits on the head, hangs from the sash and covers hands and feet.
    public sealed partial class FigurePainter
    {
        static readonly Ramp Wood = Ramp.Of(0x9A6A3E), Bamboo = Ramp.Of(0xC9A85C), IronWood = Ramp.Of(0x8A4E3A), Brass = Ramp.Of(0xE2B252), DarkIron = Ramp.Of(0x5E687E), Twine = Ramp.Of(0xD8C49A), Paper = Ramp.Of(0xF0E8D4), Leaf = Ramp.Of(0x6FA84A);

        // ---- weapons ----

        /// <summary>Any weapon, lying along x from the grip, tip to the right. Long ones also reach back behind the hand.</summary>
        public static void Blade(PixelCanvas c, string id)
        {
            switch (id)
            {
                case "sword": Sword(c); return;
                case "dao": case "weapon.keeper": Dao(c); return;
                case "weapon.oar":
                    c.Stroke(4, 4, -20, 0, 14, 0).Shade(IronWood, 0.6f);
                    c.Poly(10, -2, 20, -6.4f, 50, -7.4f, 60, -3, 60, 3, 50, 7.4f, 20, 6.4f, 10, 2).Shade(IronWood, 0.9f, false, 0.4f, 0.62f);
                    c.Stroke(1, 1, 14, 0, 57, 0).Fill(IronWood.Line);
                    c.Poly(24, -7, 50, -8, 60, -4, 60, -2, 50, -5.6f, 24, -4.6f).Fill(Steel.Lite);
                    c.Stroke(6, 6, -21, 0, -20, 0).Shade(IronWood, 0.6f);
                    return;
                case "weapon.tide": // bends back towards whoever holds it
                    c.Poly(4, -3, 22, -1, 40, -5, 52, -14, 56, -24, 60, -14, 55, -2, 42, 5.4f, 22, 6, 4, 3).Fill(0xFF6FC0C8);
                    c.Poly(4, 1, 22, 3.4f, 41, 2, 52, -5, 58, -16, 55, -2, 42, 5.4f, 22, 6, 4, 3).Fill(0xFFD8F6F2);
                    c.Stroke(1.4f, 1.2f, 6, -1.6f, 22, 0.6f, 40, -3.4f, 51, -12, 55, -20).Fill(0xFF2E6E88);
                    Hilt(c, Ramp.Of(0x2E5E78), Ramp.Of(0xB9CCDC));
                    return;
                case "weapon.leech":
                    c.Poly(4, -2.8f, 18, -4, 34, -2, 48, -3.4f, 58, 0, 48, 3, 34, 4, 18, 2.2f, 4, 2.8f).Fill(0xFF8A5A48);
                    c.Poly(4, 0.4f, 34, 1.4f, 54, 0.6f, 48, 3, 34, 4, 18, 2.2f, 4, 2.8f).Fill(0xFF5A3434);
                    c.Stroke(0.9f, 0.9f, 7, -0.6f, 34, 0.4f, 50, -0.6f).Fill(0xFFD8484A);
                    Hilt(c, Ramp.Of(0x3E2A30), Ramp.Of(0x9A4A3E));
                    return;
                case "weapon.willow":
                    c.Poly(4, -1.6f, 30, -3.4f, 60, -1, 30, 2, 4, 1.6f).Fill(0xFFCFEBC4);
                    c.Poly(4, 0.2f, 30, -0.4f, 58, -0.8f, 30, 2, 4, 1.6f).Fill(0xFF8FBE94);
                    Hilt(c, Ramp.Of(0x5F8A5A), Ramp.Of(0xE8F0D0));
                    return;
                case "weapon.ladle":
                    c.Stroke(3.6f, 4, -20, 0, 42, 0).Shade(DarkIron, 0.6f);
                    c.Oval(52, 1, 11, 9.4f).Shade(DarkIron, 0.9f);
                    c.Oval(52, -1.4f, 8.4f, 5).Fill(DarkIron.Line);
                    c.Stroke(1.2f, 1.2f, 43, -4, 52, -7.4f, 61, -4).Fill(DarkIron.Shine);
                    c.Stroke(5, 5, -8, 0, 3, 0).Shade(Ramp.Of(0x9A5A3E), 0.8f);
                    return;
                case "weapon.sickle":
                    c.Stroke(4.2f, 3.8f, -13, 0, 16, 0).Shade(Wood, 0.8f);
                    c.Poly(13, 3, 17, -10, 28, -19, 42, -18, 53, -8, 57, 4, 47, -6, 37, -11, 28, -10, 22, -4, 20, 3).Fill(Steel.Base);
                    c.Stroke(1.4f, 1, 20, 1, 23, -5, 29, -10.6f, 38, -10.6f, 48, -5, 55, 2).Fill(Steel.Shine);
                    c.Stroke(5, 5, 15, 0, 18, 0).Shade(Brass, 0.4f);
                    return;
                case "weapon.flail":
                    c.Stroke(4.4f, 4.4f, -24, 0, 27, 0).Shade(Bamboo, 0.7f);
                    c.Stroke(5.6f, 5.2f, 33, 3, 62, 11).Shade(Bamboo, 0.7f);
                    c.Stroke(2.4f, 2.4f, 26, 0, 30, -2, 34, 2.4f).Fill(0xFF6A3A2C);
                    foreach (float x in new[] { -12f, 8, 20 }) c.Stroke(1, 1, x, -1.8f, x, 1.8f).Fill(Bamboo.Dark);
                    c.Stroke(1, 1, 46, 4.4f, 45, 9).Fill(Bamboo.Dark);
                    return;
                case "weapon.spade":
                    Shaft(c, -30, 38, Wood);
                    c.Stroke(3, 3, -31, -5, -31, 5).Shade(Wood, 0.4f);
                    c.Poly(36, -4.6f, 62, -5.6f, 70, -2, 66, 4, 60, 5.4f, 36, 4.6f).Fill(Steel.Base);
                    c.Poly(36, 0.6f, 67, 0.6f, 66, 4, 60, 5.4f, 36, 4.6f).Fill(Steel.Dark);
                    c.Stroke(1.2f, 1.2f, 62, -5, 69, -2, 65, 4).Fill(Steel.Shine);
                    return;
                case "weapon.harpoon":
                    Shaft(c, -34, 58, Bamboo);
                    c.Poly(56, -2, 66, -2, 77, 0, 66, 2, 56, 2).Fill(Steel.Lite);
                    c.Poly(70, -1.6f, 60, -8, 63, -1.4f).Fill(Steel.Base); c.Poly(70, 1.6f, 60, 8, 63, 1.4f).Fill(Steel.Dark);
                    c.Stroke(2, 1.6f, -33, 0, -36, 6, -30, 11, -34, 17).Fill(Twine.Base);
                    c.Stroke(4.6f, 4.6f, 50, 0, 55, 0).Shade(Twine, 0.4f);
                    return;
                case "weapon.halberd":
                    Shaft(c, -34, 56, IronWood);
                    c.Poly(54, -2.4f, 66, -2.8f, 76, 0, 66, 2.8f, 54, 2.4f).Fill(Steel.Lite);
                    c.Poly(56, 2, 60, 11, 52, 16, 43, 13, 40, 7, 46, 9, 52, 9, 53, 2).Fill(Steel.Base); // the hook
                    c.Stroke(1, 1, 42, 9, 47, 11.4f, 53, 11.4f).Fill(Steel.Shine);
                    c.Poly(50, -2, 48, -8, 57, -6, 57, -2).Fill(Steel.Dark);
                    c.Poly(49, 2, 45, 2, 41, -7, 46, -5, 47, -9).Shade(Ramp.Of(0xB93A3E), 0.3f);
                    return;
                case "weapon.featheredge": // thin as a quill, and barbed like one
                    c.Poly(4, -1.8f, 22, -4.4f, 46, -4, 62, 0.6f, 44, 2, 4, 1.8f).Fill(0xFFE4EEF8);
                    c.Poly(4, 0, 58, 0.4f, 44, 2, 4, 1.8f).Fill(0xFFA4B8D4);
                    for (int i = 0; i < 5; i++) c.Stroke(1, 1, 14 + i * 9, 0, 18 + i * 9, -4).Fill(0xFF7E93AE);
                    Hilt(c, Ramp.Of(0x4E7296), Ramp.Of(0xF0E4C8));
                    return;
                case "weapon.oathblade": // short, wide and square at the end, with three red cuts that were counted
                    c.Poly(4, -4.4f, 36, -4, 44, 0.5f, 36, 4.2f, 4, 4.4f).Fill(Steel.Base);
                    c.Poly(4, 0.6f, 43, 0.6f, 36, 4.2f, 4, 4.4f).Fill(Steel.Lite);
                    for (int i = 0; i < 3; i++) c.Stroke(1.2f, 1.2f, 10 + i * 6, -3.4f, 12 + i * 6, -0.6f).Fill(0xFFC04A5A);
                    Hilt(c, Ramp.Of(0xB89A7A), Ramp.Of(0x5E6488));
                    return;
                case "weapon.soulneedle": // no guard at all, an eye at the near end, and a thread that never runs out
                    c.Poly(-10, -1.6f, 40, -1.6f, 68, 0, 40, 1.6f, -10, 1.6f).Fill(0xFFEAF2FA);
                    c.Poly(-10, 0.3f, 66, 0.3f, 40, 1.6f, -10, 1.6f).Fill(0xFF98A8C8);
                    c.Oval(-15, 0, 6.4f, 3.6f).Fill(0xFFDCE6F2); c.Oval(-15, 0, 3.4f, 1.3f).Fill(0xFF2A2440);
                    c.Stroke(1.6f, 1.6f, -15, 0, -12, 8, -3, 6, 4, 11, 12, 7).Fill(0xFFD8484A);
                    return;
                case "weapon.anchorhook":
                    Shaft(c, -28, 40, Wood);
                    c.Stroke(5.6f, 5, 36, 0, 52, 0).Shade(DarkIron, 0.6f);
                    c.Stroke(5, 2, 50, 0, 58, 6, 54, 16, 42, 17).Shade(DarkIron, 0.5f);
                    c.Poly(45, 12, 36, 17, 45, 21).Fill(DarkIron.Lite);
                    c.Poly(50, -2, 57, -3, 55, -8, 49, -6).Fill(DarkIron.Dark);
                    c.Stroke(4.6f, 4.6f, 32, 0, 37, 0).Shade(Twine, 0.4f);
                    return;
                case "weapon.saltknife":
                    c.Poly(3, -3, 24, -3.6f, 36, -1, 30, 2.4f, 12, 1.6f, 3, 3).Fill(0xFFE6EEF0);
                    c.Poly(3, 0.4f, 28, 0, 30, 2.4f, 12, 1.6f, 3, 3).Fill(0xFF9AA8B0);
                    foreach (float x in new[] { 10f, 17, 23 }) c.Dot(x, -2, 0xFFFFFFFF);
                    c.Stroke(4.6f, 4, -11, 0, 2, 0).Shade(Bamboo, 0.8f);
                    return;
                case "weapon.paperknife":
                    c.Poly(3, -1.8f, 32, -2.2f, 41, 0.8f, 32, 1.6f, 3, 1.6f).Fill(0xFFF6EFD8);
                    c.Poly(3, 0.4f, 38, 0.8f, 32, 1.6f, 3, 1.6f).Fill(0xFFC0AC88);
                    c.Stroke(3.6f, 3.4f, -11, 0, 2, 0).Shade(Ramp.Of(0x34304A), 0.8f);
                    c.Stroke(1.6f, 1.2f, -11, 0, -15, 5, -13, 11).Fill(0xFFB93A3E);
                    return;
                case "weapon.trainingsword": // one piece of wood, notched along the back
                    c.Poly(-12, -2.6f, 46, -3, 55, 0, 46, 3, -12, 2.6f).Fill(0xFFD8AE70);
                    c.Poly(-12, 0.4f, 52, 0.4f, 46, 3, -12, 2.6f).Fill(0xFFA87648);
                    for (int i = 0; i < 8; i++) c.Stroke(1, 1, 10 + i * 4.4f, -3, 10 + i * 4.4f, -0.8f).Fill(0xFF6E4830);
                    c.Stroke(5.4f, 5.4f, -11, 0, 1, 0).Shade(Ramp.Of(0x8E5A48), 0.6f);
                    return;
                case "weapon.carrypole": // it still has both its hooks
                    c.Stroke(4.6f, 4.6f, -38, 2, -10, -0.6f, 30, -0.6f, 62, 2).Shade(DarkIron, 0.7f);
                    foreach (float x in new[] { -37f, 61 }) { c.Stroke(2, 1.8f, x, 2, x, 7, x + 4, 11, x + 7, 7).Fill(Steel.Lite); c.Stroke(5.6f, 5.6f, x - 2, 1.8f, x + 2, 1.8f).Shade(Twine, 0.4f); }
                    c.Stroke(5.6f, 5.6f, -6, -0.6f, 6, -0.6f).Shade(Ramp.Of(0xB8503E), 0.6f);
                    return;
                case "weapon.halfoar": // broken off above the grip, the blade still whole
                    c.Stroke(4.8f, 4.8f, -13, 0, 24, 0).Shade(Ramp.Of(0x8A6A54), 0.6f);
                    c.Poly(-13, -2.4f, -18, -1, -14.6f, 0, -19, 1.4f, -13, 2.4f).Fill(0xFFD8B890);
                    c.Poly(22, -3, 30, -7, 60, -6.6f, 65, 0, 60, 6.6f, 30, 7, 22, 3).Shade(Ramp.Of(0xA8443E), 0.6f);
                    c.Stroke(1.4f, 1.4f, 26, 0, 62, 0).Fill(0xFF6E2A30);
                    for (int i = 0; i < 4; i++) c.Stroke(1.6f, 1.6f, -3 + i * 3, -2.4f, -2 + i * 3, 2.4f).Fill(Twine.Base);
                    return;
                case "weapon.pillowneedle": // bent once and never straightened, with a tuft of down still on the thread
                    c.Stroke(3.6f, 1.6f, -14, 1, 14, -1.4f, 38, -1.8f, 62, 2).Fill(0xFFE6DCC8);
                    c.Stroke(1.2f, 1, -12, 2, 14, 0, 38, -0.4f, 58, 2).Fill(0xFFA48E78);
                    c.Oval(-17, 1.4f, 5.4f, 4).Fill(0xFFD8C8AC); c.Oval(-17, 1.4f, 2.8f, 1.6f).Fill(0xFF2A2440);
                    c.Stroke(1.6f, 1.6f, -17, 1.4f, -20, 9, -10, 13, -13, 19).Fill(0xFF7EA8E0);
                    c.Oval(-13, 21, 4.4f, 3.6f).Fill(0xFFF8F6F0); c.Dot(-11, 19.4f, 0xFFC8CCE0);
                    return;
                case "weapon.scalebeam": // the arm of a steelyard, beaten flat to an edge, with its marks and its little weight
                    c.Stroke(4.2f, 4.2f, -18, 0, 6, 0).Shade(Ramp.Of(0x6A3E30), 0.6f);
                    c.Poly(4, -3, 58, -4.4f, 64, 1, 58, 5.4f, 4, 3).Shade(Ramp.Of(0xC8A050), 0.6f);
                    c.Stroke(1.4f, 1.2f, 8, 3.4f, 58, 5).Fill(0xFFFFF0C0);
                    for (int i = 0; i < 9; i++) c.Stroke(1.1f, 1.1f, 11 + i * 5.4f, -3, 11 + i * 5.4f, i % 3 == 0 ? 1 : -1).Fill(0xFF6E4A20);
                    c.Stroke(1.2f, 1.2f, 26, 3, 27, 11).Fill(0xFF4A3030); c.Poly(23.4f, 11, 30.4f, 11, 32, 18, 22, 18).Shade(Ramp.Of(0x7E8AA0), 0.5f);
                    return;
                case "weapon.pestle": // a shaft and a foot, for making earth lie still
                    Shaft(c, -30, 36, Wood);
                    c.Poly(34, -7, 62, -8.4f, 66, -4, 66, 5, 62, 9, 34, 7).Shade(Ramp.Of(0x8E8A94), 0.6f);
                    c.Stroke(1.4f, 1.4f, 62, -7, 64.6f, 0, 62, 7.6f).Fill(0xFFD8D4DA);
                    foreach (float x in new[] { 38f, 44 }) c.Stroke(2, 2, x, -7, x, 7).Fill(Twine.Base);
                    return;
                default: throw new ArgumentException("no picture of the weapon " + id);
            }
        }

        /// <summary>The same weapon in the air, thrown or ridden, with a rim of qi. The origin is where the picture turns.</summary>
        public static PixelCanvas Flying(string id)
        {
            var c = new PixelCanvas(68, 34, 0.5f, 34, 17);
            c.Set(-20, 0);
            Blade(c, id);
            c.Outline(0xFF9CF0E0, 0);
            return c;
        }

        static void Hilt(PixelCanvas c, in Ramp grip, in Ramp guard)
        {
            c.Stroke(4, 3.6f, -11, 0, 2, 0).Shade(grip, 0.8f);
            c.Stroke(3, 3, 3.4f, -5.5f, 3.4f, 5.5f).Shade(guard, 0.3f);
            c.Oval(-12, 0, 2.4f, 2.4f).Shade(guard, 0.8f);
        }

        static void Shaft(PixelCanvas c, float from, float to, in Ramp r)
        {
            c.Stroke(3.6f, 3.6f, from, 0, to, 0).Shade(r, 0.7f);
            c.Stroke(4.4f, 4.4f, -5, 0, 4, 0).Shade(Ramp.Of(0x5A3A34), 0.8f);
        }

        // ---- hands and feet ----

        bool Gloved(bool left, out Ramp r)
        {
            HandWear w = g.Gloves;
            r = w == null ? default : w.Color;
            return w != null && (left ? w.Left : w.Right);
        }

        void Bracer(Slot s, bool far)
        {
            if (!Gloved(s == Slot.ArmL, out Ramp r) || !g.Gloves.Arm || g.Sleeve == Sleeve.Wide) return;
            if (far) r = r.Darker(0.25f);
            Tube(s, 24, 39, 4.9f, 4.1f, r);
            if (look.Hands == "hands.net") for (float y = 25; y < 38; y += 4) { Line(s, r.Line, 0.8f, -4, y, 4, y + 3); if (close) Line(s, r.Line, 0.8f, 4, y, -4, y + 3); }
            else if (look.Hands == "hands.wrap") for (float y = 26; y < 39; y += 4) Line(s, r.Dark, 0.8f, -4.4f, y + 1.6f, 4.4f, y - 1);
            else if (look.Hands == "hands.tiger") for (float y = 25; y < 39; y += 4) Line(s, 0xFF3A2A3E, 1.4f, -4, y + 1, 2, y - 1);
            else if (look.Hands == "hands.linecut") { for (float y = 26; y < 38; y += 3.4f) Line(s, r.Dark, 0.8f, -4.2f, y, 4.2f, y + 1.8f); Line(s, 0xFF7E9AA8, 2.6f, -1, 32, 2, 33); }
            else if (look.Hands == "hands.inked") { Line(s, 0xFF2C2C54, 1.6f, -1, 27, 2, 31, -2, 34); }
            else Line(s, r.Lite, 1.2f, -4.4f, 25.4f, 4.4f, 25.4f);
        }

        void HandDress(bool left)
        {
            string id = look.Hands;
            if (Gloved(left, out Ramp r))
            {
                if (id == "hands.linecut") { Line(0xFF6A5038, 1, -3.2f, 1, 3.2f, 2.4f); Line(0xFF6A5038, 1, -3.2f, 4, 3.2f, 3); }
                else if (id == "hands.thimble") { if (close) Canvas.Stroke(2.6f, 2.6f, -0.6f, 4, 0.8f, 4).Shade(r, 0.2f); else Canvas.Dot(0, 4, r.Lite); }
                else if (id == "hands.rower") { Line(0xFF5A6A80, 1.2f, -3.2f, 1.4f, 3.2f, 1.4f); Line(0xFFC8463E, 1.2f, -3.2f, 3.4f, 3.2f, 3.4f); }
                else if (id == "hands.dreamstrap") { Line(0xFFE0A868, 1.6f, -3.4f, 0.4f, 3.4f, 3.8f); Line(0xFFE0A868, 1.6f, 3.4f, 0.4f, -3.4f, 3.8f); }
                else if (id == "hands.bellrope") Line(0xFFE8B878, 1.8f, -3.4f, 3.4f, 3.4f, 0.4f);
                else if (id == "hands.wrap") Line(r.Base, 1.6f, -3.4f, 0.2f, 3.4f, 1.2f);
                else if (id == "hands.tiger" && close) for (int i = -1; i <= 1; i++) Line(0xFFF4EEDC, 1.1f, i * 2, 4, i * 2.4f, 7.4f);
                else if (id == "hands.diver" && close) for (int i = -1; i <= 1; i++) Canvas.Dot(i * 1.7f, 3.6f, 0xFFE9DFC8);
                else if (id == "hands.right" && close) { uint[] thread = { 0xFFD8484A, 0xFFE8C25A, 0xFF6FC0C8, 0xFFE9DFC8 }; for (int i = 0; i < 4; i++) Canvas.Dot(-2.4f + i * 0.4f, i * 1.1f, thread[i]); }
            }
            if (left && look.Ring != null)
            {
                uint c = Gear.Rings[look.Ring];
                if (close) { Line(c, 1.2f, -2.8f, 3, 2.8f, 3); Canvas.Dot(0.6f, 2.4f, 0xFFFFFFFF); } else Canvas.Dot(1, 3, c);
            }
        }

        void Shoe(bool far)
        {
            FootWear w = g.Shoes;
            Ramp shoe = w.Bare ? far ? skin.Darker(0.2f) : skin : far ? w.Shoe.Darker(0.25f) : w.Shoe, sole = far ? w.Sole.Darker(0.25f) : w.Sole;
            // Thick soles go under the foot, so nobody grows: only the drawing reaches a little lower.
            if (side) Canvas.Poly(-6, 3.4f, 11.6f, 3.4f, 11, 4 + w.Thick, -5.4f, 4 + w.Thick).Shade(sole, 0.3f, close);
            else Canvas.Poly(-6.4f, 3.4f, 6.4f, 3.4f, 6, 4.6f + w.Thick, -6, 4.6f + w.Thick).Shade(sole, 0.3f, close);
            if (look.Feet == "feet.stilts" && !side) Canvas.Box(-2.2f, 7.4f, 4.4f, 7).Erase();
            if (look.Feet == "feet.stilts" && side) Canvas.Box(-0.6f, 7.4f, 6, 7).Erase();
            if (side) Canvas.Blob(-4.6f, -8, 4.6f, -8, 4.6f, -2, 10.6f, 0, 10.6f, 4, -5, 4).Shade(shoe, 0.4f, close);
            else Canvas.Blob(-4.8f, -8, 4.8f, -8, 5.6f, 4.2f, -5.6f, 4.2f).Shade(shoe, 0.5f, close);
            if (w.Bare) Line(sole.Line, 1.4f, side ? 1 : -4, side ? -3 : 1.4f, side ? 7 : 0, side ? 1.4f : -1.6f, side ? 7.4f : 4, side ? 3 : 1.4f);
            if (look.Feet == "feet.goat" && !side) Line(sole.Line, 1, 0, 0, 0, 5);
            if (look.Feet == "feet.mud") { Canvas.Oval(side ? 6 : -3, 1, 2.2f, 1.6f).Within().Fill(shoe.Dark); Canvas.Oval(side ? -1 : 3, -3, 1.8f, 1.4f).Within().Fill(shoe.Lite); }
        }

        // ---- on the robe ----

        static readonly Ramp[] Rags = { Ramp.Of(0x5E8AA0), Ramp.Of(0xE0B868), Ramp.Of(0x7A9A62), Ramp.Of(0xC8606A), Ramp.Of(0xE6DCC4), Ramp.Of(0x7E6A9A) };

        static readonly Ramp[] House = { Ramp.Of(0xB8803E), Ramp.Of(0x6E7EB0), Ramp.Of(0xA84E44), Ramp.Of(0xE8E0CC), Ramp.Of(0x5E8E6A) };

        void RobeSkirt(float w, float open, float len)
        {
            const Slot S = Slot.Skirt;
            float At(float x, float y) => x * (w + (open - w) * Math.Max(0, y) / len); // x from -1 to 1 across the cloth at that height
            switch (look.Robe)
            {
                case "robe.quilt":
                    int cols = side ? 3 : 5;
                    for (int row = 0; row < 4; row++)
                        for (int i = 0; i < cols; i++)
                        {
                            float y = 1 + row * 8.6f, x0 = -1 + 2f * i / cols, x1 = x0 + 2f / cols;
                            Bent(S, At(x0, y), y, At(x1, y), y, At(x1, y + 8.6f), y + 8.6f, At(x0, y + 8.6f), y + 8.6f).Within().Fill(i == cols - 1 ? Rags[(i * 2 + row * 3) % 6].Dark : Rags[(i * 2 + row * 3) % 6].Base);
                        }
                    break;
                case "robe.bark":
                    for (int i = -2; i <= 2; i++) { float x = i * 0.36f; Line(S, i % 2 == 0 ? g.Coat.Line : g.Trim.Base, 1, At(x, 4), 4, At(x + 0.08f, 14), 14, At(x - 0.04f, 24), 24, At(x + 0.06f, 34), 34); }
                    break;
                case "robe.eel":
                    Line(S, 0xFFA8C4BE, 1.4f, At(-0.55f, 6), 6, At(-0.62f, len - 9), len - 9);
                    for (int i = 0; i < 4; i++) for (int m = -1; m <= 1; m++) Line(S, g.Coat.Dark, 1, At(m * 0.5f - 0.12f, 8 + i * 6), 8 + i * 6, At(m * 0.5f, 10 + i * 6), 10 + i * 6, At(m * 0.5f + 0.12f, 8 + i * 6), 8 + i * 6);
                    break;
                case "robe.raincoat": // the second layer lies over the edge of the first
                    for (int row = 1; row >= 0; row--)
                    {
                        float y0 = row * 13, y1 = y0 + 19;
                        shape.Clear();
                        shape.Add(puppet.Bend(S, At(-1.04f, y0), y0)); shape.Add(puppet.Bend(S, At(1.04f, y0), y0));
                        for (int i = 0; i <= 11; i++) shape.Add(puppet.Bend(S, At(1.12f - 2.24f * i / 11, y1), y1 - (i % 2 == 0 ? 0 : 3.4f)));
                        Canvas.Poly(shape).Shade(row == 1 ? g.Over.Darker(0.25f) : g.Over, 0.2f);
                        for (int i = -3; i <= 3; i++) Line(S, g.Over.Dark, 0.8f, At(i * 0.27f, y0 + 3), y0 + 3, At(i * 0.3f, y1 - 5), y1 - 5);
                    }
                    break;
                case "robe.moss":
                    for (int i = 0; i < 6; i++) { float y = 6 + i * 5.4f, x = (i * 5 % 7 - 3) * 0.27f; Vec2 q = puppet.Bend(S, At(x, y), y); Canvas.Oval(q.X, q.Y, 2.8f, 2).Within().Fill(i % 2 == 0 ? g.Over.Base : g.Over.Lite); }
                    break;
                case "robe.sonmon": // five panels, five cloths
                    for (int i = 0; i < 5; i++) { float x0 = -1 + i * 0.4f, x1 = x0 + 0.4f; Bent(S, At(x0, 10), 10, At(x1, 10), 10, At(x1, len - 5), len - 5, At(x0, len - 5), len - 5).Within().Fill(i == 4 ? House[i].Dark : House[i].Base); Line(S, g.Coat.Line, 0.9f, At(x1, 4), 4, At(x1, len - 2), len - 2); }
                    break;
                case "robe.namecloth": // names written small, row by row, none of them twice
                    for (int i = 0; i < 26; i++) { float y = 5 + i * 11 % 38, x = (i * 7 % 13 - 6) * 0.15f; Bent(S, At(x, y), y, At(x + 0.07f, y), y, At(x + 0.07f, y + 2 + i % 3), y + 2 + i % 3, At(x, y + 2 + i % 3), y + 2 + i % 3).Within().Fill(i % 6 == 0 ? 0xFFF0D088 : 0xFFD8D4EC); }
                    break;
                case "robe.lanternskin": // the ribs of a lantern, and what burns inside
                    for (int i = -3; i <= 3; i++) Line(S, g.Coat.Line, 1, At(i * 0.24f, 2), 2, At(i * 0.36f, len * 0.5f), len * 0.5f, At(i * 0.26f, len - 3), len - 3);
                    for (int i = -2; i <= 2; i++) { float y = len * 0.45f - Math.Abs(i) * 3, x = i * 0.36f; Bent(S, At(x - 0.1f, y - 5), y - 5, At(x + 0.1f, y - 5), y - 5, At(x + 0.1f, y + 7), y + 7, At(x - 0.1f, y + 7), y + 7).Within().Fill(i == 0 ? 0xFFFFE8A0 : 0xFFF8A850); }
                    break;
                case "robe.sevenowners": // seven patches down one side, each of another cloth
                    for (int i = 0; i < 7; i++) { float y = 3 + i * (len - 9) / 6, x = 0.42f - i % 2 * 0.2f; Bent(S, At(x - 0.13f, y), y, At(x + 0.14f, y + 0.6f), y + 0.6f, At(x + 0.13f, y + 5), y + 5, At(x - 0.14f, y + 4.6f), y + 4.6f).Within().Fill(new[] { 0xFFB8504A, 0xFFE0B050, 0xFF4A6E9A, 0xFFE8DCC4, 0xFF7E5A8E, 0xFF6E9A5A, 0xFFD88A9A }[i]); }
                    break;
                case "robe.hundredpatch":
                    for (int i = 0; i < 14; i++) { float y = 3 + i * 7 % 30, x = (i * 5 % 9 - 4) * 0.22f; Bent(S, At(x - 0.16f, y), y, At(x + 0.15f, y - 1), y - 1, At(x + 0.17f, y + 5), y + 5, At(x - 0.13f, y + 6), y + 6).Within().Fill(i % 4 == 3 ? Rags[i % 6].Dark : Rags[i % 6].Lite); }
                    break;
                case "robe.sail": // a patch in the shape of a wing
                    if (back) break;
                    Bent(S, At(0.2f, 12), 12, At(0.9f, 9), 9, At(0.72f, 17), 17, At(0.8f, 22), 22, At(0.5f, 21), 21, At(0.4f, 27), 27).Within().Fill(g.Under.Base);
                    break;
            }
        }

        void RobeChest(float b)
        {
            PixelCanvas c = Canvas;
            float s = (side ? 7 : 11) * b;
            if (look.Robe == "robe.quilt")
                for (int row = 0; row < 3; row++)
                    foreach (int i in side ? new[] { -1 } : back ? new[] { -2, -1, 0, 1 } : new[] { -2, 1 })
                        c.Box(i * s / 2, -36 + row * 9, s / 2, 9).Within().Fill(i > 0 ? Rags[(i + 7 + row * 2) % 6].Dark : Rags[(i + 7 + row * 2) % 6].Base);
            else if (look.Robe == "robe.bark") foreach (float x in new[] { -0.62f, 0.6f }) Line(g.Coat.Line, 1, x * s, -24, x * s * 0.9f, -18, x * s, -11);
            else if (look.Robe == "robe.eel") Line(0xFFA8C4BE, 1.4f, -s * 0.66f, -24, -s * 0.55f, -12);
        }

        // ---- on the sash ----

        /// <summary>What hangs below the sash. Drawn on the skirt, so it swings with it.</summary>
        void SashHangings(float w)
        {
            const Slot S = Slot.Skirt;
            float m = side ? dir : back ? -1 : 1; // the scabbard's side is +m
            void Drop(float x, float len, Action draw) { Line(S, g.Cord.Dark, 1, x, 0, x, len); At(S, x, len); draw(); Canvas.Reset(); }
            float outer = side ? -m * 3 : m * w * 0.62f;
            switch (look.Belt)
            {
                case "belt.rope":
                    foreach (float x in new[] { 0f, 3 }) { Line(S, g.Sash.Base, 2.4f, outer * 0.5f + x, 0, outer * 0.5f + x * 1.4f, 13 + x * 2); Line(S, g.Sash.Lite, 2.8f, outer * 0.5f + x * 1.4f, 12 + x * 2, outer * 0.5f + x * 1.6f, 16 + x * 2); }
                    break;
                case "belt.keys":
                    Drop(outer, 5, () =>
                    {
                        Canvas.Oval(0, 0, 3.4f, 3.4f).Fill(Brass.Base); if (close) Canvas.Oval(0, 0, 2, 2).Fill(Brass.Line);
                        for (int i = -1; i <= 1; i++) { Canvas.Stroke(1.8f, 1.8f, i * 2, 2, i * 4.6f, 12 - Math.Abs(i) * 2).Fill(i == 0 ? Brass.Lite : i < 0 ? Brass.Base : Brass.Dark); Canvas.Stroke(1.6f, 1.6f, i * 4.6f, 12 - Math.Abs(i) * 2, i * 4.6f + 2.4f, 11.4f - Math.Abs(i) * 2).Fill(Brass.Dark); }
                    });
                    break;
                case "belt.hammer":
                    Drop(outer, 2, () => { Canvas.Stroke(2.6f, 2.6f, 0, 0, 0, 16).Shade(Wood, 0); Canvas.Box(-5, -2, 10, 5.4f).Shade(DarkIron, 0.3f, close); });
                    break;
                case "belt.vine":
                    foreach (int i in new[] { -1, 1 })
                    {
                        float x = outer * (i < 0 ? 0.9f : -0.5f), l = i < 0 ? 22 : 14;
                        Line(S, g.Sash.Dark, 1.2f, x, 0, x + 1.4f, l * 0.5f, x, l);
                        for (float y = 4; y <= l; y += 5) { Bent(S, x, y, x + 4, y - 2.4f, x + 3, y + 1.6f).Fill(g.Cord.Base); Bent(S, x, y + 2.4f, x - 4, y, x - 3, y + 4).Fill(Leaf.Base); }
                    }
                    break;
                case "belt.fortyknots":
                    for (int i = 0; i < 7; i++) { Vec2 q = puppet.Bend(S, (i / 3f - 1) * w * 0.86f, 2.6f); Canvas.Oval(q.X, q.Y, 1.7f, 1.9f).Shade(g.Cord, 0.5f, close); }
                    break;
                case "belt.ownname":
                    for (int i = 0; i < 4; i++) { float t = i / 1.5f - 1; Vec2 q = puppet.Bend(S, t * w * 0.8f, 3.4f); Canvas.Stroke(1.2f, 1.2f, q.X - 1.8f, q.Y - 1.6f, q.X + 1.8f, q.Y - 1.8f).Fill(g.Cord.Base); Canvas.Stroke(1.2f, 1.2f, q.X, q.Y - 2.6f, q.X - i % 2, q.Y + 2.2f).Fill(g.Cord.Base); }
                    break;
                case "belt.emptybook":
                    Drop(outer, 2, () => { Canvas.Box(-5, 0, 10, 12).Shade(Ramp.Of(0x4E6E7A), 0.3f, close); Canvas.Box(-3.6f, 1.2f, 8.4f, 9.8f).Shade(g.Cord, 0.1f, close); Canvas.Stroke(1.2f, 1.2f, 0, 9, 1, 16).Fill(0xFFC8743C); });
                    break;
                case "belt.chain":
                    for (int row = 0; row < 2; row++) for (int i = 0; i <= 8; i++) { float t = i / 4f - 1, y = 3 + row * 5 + (1 - t * t) * 4; Vec2 q = puppet.Bend(S, t * w, y); Canvas.Oval(q.X, q.Y, 1.9f, i % 2 == 0 ? 1.5f : 1.1f).Fill(i % 2 == 0 ? g.Cord.Lite : g.Cord.Dark); }
                    break;
                case "belt.floats":
                    for (int i = 0; i < 7; i++) { float t = i / 3f - 1; Vec2 q = puppet.Bend(S, t * w * 1.02f, 3 + (1 - t * t) * 2); Canvas.Oval(q.X, q.Y, 2.6f, 2.9f).Shade(i % 2 == 0 ? g.Cord : Ramp.Of(0xE6DCC4), 0.7f, close); }
                    break;
                case "belt.serpent":
                    for (int i = 0; i < 9; i++) { float t = i / 4f - 1; Vec2 q = puppet.Bend(S, t * w, 1 + (1 - t * t) * 2); Canvas.Poly(q.X - 2.2f, q.Y - 1.6f, q.X + 2.2f, q.Y - 1.6f, q.X, q.Y + 3.4f).Shade(Ramp.Of(i % 2 == 0 ? 0x58A89E : 0x3E8A84), 0.5f, close); }
                    break;
                case "belt.strap":
                    Vec2 low = puppet.Bend(S, -w * 0.8f, 3), high = puppet.Bend(S, w * 0.7f, -24);
                    Canvas.Stroke(3.6f, 3.6f, low.X, low.Y, high.X, high.Y).Shade(Ramp.Of(0x9A6236), 0.4f, close);
                    Canvas.Stroke(1, 1, low.X, low.Y - 1, high.X, high.Y - 1).Fill(0xFFE0B070);
                    break;
                case "belt.medicine":
                    for (int i = 0; i < 5; i++) { float t = i / 2f - 1; Vec2 q = puppet.Bend(S, t * w * 0.94f, 5 + (1 - t * t) * 2); Canvas.Blob(q.X - 2.6f, q.Y - 3, q.X + 2.6f, q.Y - 3, q.X + 3, q.Y + 3.4f, q.X - 3, q.Y + 3.4f).Shade(Ramp.Of(new[] { 0x6E9A62, 0xC8963C, 0xA85A48, 0x5A8A9A, 0xE8D8B4 }[i]), 0.4f, close); }
                    break;
                case "belt.actor":
                    for (int i = -2; i <= 2; i++) { float x = i * w * 0.42f; Line(S, i % 2 == 0 ? g.Sash.Lite : g.Sash.Base, 2, x, 0, x * 1.3f, 17 - Math.Abs(i) * 2); Line(S, g.Cord.Base, 2.4f, x * 1.3f, 16 - Math.Abs(i) * 2, x * 1.36f, 21 - Math.Abs(i) * 2); }
                    break;
                case "belt.kitecord":
                    foreach (int i in new[] { 0, 1, 2 }) { float x = outer * (0.9f - i * 0.5f); Line(S, new[] { 0xFFD8604Au, 0xFFE8B848u, 0xFF5A8CC0u }[i], 1.8f, x, 0, x + 1.6f, 9 + i * 3, x - 0.6f, 17 + i * 3); }
                    Drop(outer, 15, () => Canvas.Poly(0, 0, 4.4f, 4.6f, 0, 11, -4.4f, 4.6f).Shade(Ramp.Of(0xE8B848), 0.2f, close));
                    break;
                case "belt.anchor":
                    Drop(outer, 3, () => { Canvas.Oval(0, 0, 2.2f, 2.2f).Fill(DarkIron.Lite); Canvas.Stroke(2.6f, 2.6f, 0, 1, 0, 14).Fill(DarkIron.Base); Canvas.Stroke(2, 2, -3.6f, 4.4f, 3.6f, 4.4f).Fill(DarkIron.Lite); Canvas.Stroke(2.4f, 1.8f, -6, 8.6f, -4, 13, 0, 15, 4, 13, 6, 8.6f).Shade(DarkIron, 0.5f, close); });
                    break;
                case "belt.ricebag":
                    for (int i = 0; i < 3; i++) { float t = -0.9f + i * 0.8f; Vec2 q = puppet.Bend(S, t * w, 5 + i % 2 * 2); Canvas.Blob(q.X - 1.6f, q.Y - 4, q.X + 1.6f, q.Y - 4, q.X + 4.4f, q.Y + 3, q.X, q.Y + 6, q.X - 4.4f, q.Y + 3).Shade(Ramp.Of(0xE6DCC4), 0.5f, close); Canvas.Stroke(1.4f, 1.4f, q.X - 2, q.Y - 2.6f, q.X + 2, q.Y - 2.6f).Fill(0xFFB8503E); }
                    break;
                case "belt.champion": // two broad tails with gold hems, and a round clasp in the middle
                    foreach (int i in new[] { 0, 1 }) { float x = outer * (0.35f - i * 0.5f), l = 24 - i * 5; Line(S, g.Sash.Base, 4.4f, x, 0, x, l); Line(S, g.Cord.Base, 1.4f, x - 2, l, x + 2, l); }
                    if (!back) { Vec2 q = puppet.Bend(S, 0, 1); Canvas.Oval(q.X, q.Y, 3.4f, 3.4f).Shade(Brass, 0.7f, close); }
                    break;
                case "belt.linen": // one end torn, and wound about the hand of whoever needs it
                    foreach (int i in new[] { 0, 1 }) { float x = outer * (0.6f - i * 0.5f), l = 30 - i * 11; Line(S, g.Sash.Base, 5, x, 0, x, l); Line(S, g.Sash.Lite, 1.4f, x - 1.6f, 1, x - 1.6f, l - 1); Line(S, g.Sash.Dark, 1, x - 2, l - 4, x + 2, l - 3); }
                    break;
                case "belt.fiveknots": // five small hands tied one each
                    for (int i = 0; i < 5; i++) { float t = -0.9f + i * 0.45f, l = 12 + i % 2 * 5; Line(S, g.Cord.Base, 1.4f, t * w, 1, t * w, l); Vec2 q = puppet.Bend(S, t * w, l); Canvas.Oval(q.X, q.Y, 2.6f, 2.4f).Shade(Ramp.Of(new[] { 0x7E8E5A, 0x9A5A7E, 0xD8C8A8, 0xD8A84A, 0x6A9AB0 }[i]), 0.5f, close); }
                    break;
                case "belt.endlessnet": // net wound round and round, and one bright thing in it that moves
                    for (int i = -3; i <= 3; i++) { float x = i * w * 0.3f; Line(S, g.Cord.Dark, 1.1f, x, 1, x + 3.4f, 9, x, 18); Line(S, g.Cord.Base, 1.1f, x + 3.4f, 1, x, 9, x + 3.4f, 18); }
                    { Vec2 q = puppet.Bend(S, outer * 0.4f + sway * 0.3f, 12); Canvas.Blob(q.X - 3.4f, q.Y, q.X, q.Y - 1.8f, q.X + 2.6f, q.Y, q.X, q.Y + 1.8f).Fill(0xFFF0F8FF); }
                    break;
                case "belt.oldmaster": // two ends, tied so often that they no longer bend
                    foreach (int i in new[] { 0, 1 }) { float x = outer * (0.8f - i * 0.7f), l = 24 - i * 5; Line(S, g.Cord.Base, 2, x, 0, x, l); for (float y = 3; y <= l; y += 3.6f) { Vec2 q = puppet.Bend(S, x, y); Canvas.Oval(q.X, q.Y, 2, 1.5f).Fill(g.Cord.Lite); } }
                    break;
                case "belt.clapper":
                    Drop(outer, 4, () => { foreach (int i in new[] { -1, 1 }) Canvas.Poly(i * 0.6f, 0, i * 4.4f, 0, i * 5.4f, 14, i * 1.4f, 14).Shade(i < 0 ? Wood : Wood.Darker(0.25f), 0.1f, close); });
                    break;
            }
            if (look.Charm != null) { float x = side ? m * 3 : -m * w * 0.66f; Drop(x, 9, () => { Canvas.Oval(0, -0.6f, 1.2f, 1.2f).Fill(0xB93A3E); Charm(look.Charm); }); }
        }

        /// <summary>The next shapes stand upright at a point of something that bends.</summary>
        void At(Slot s, float x, float y) { Vec2 q = puppet.Bend(s, x, y); Canvas.Set(q.X, q.Y); }

        void SashFront(float q)
        {
            if (back) return;
            if (look.Belt == "belt.drum") // sticks through two loops
            {
                float x = side ? 1 : -4;
                foreach (int i in new[] { 0, 1 }) { Canvas.Stroke(2.2f, 2.2f, x + i * 4, -15, x + 5 + i * 4, 6).Shade(Ramp.Of(0xD8A868), 0); Canvas.Oval(x + i * 4, -15.6f, 2.2f, 2.2f).Shade(Ramp.Of(0xC23A3E), 0.6f); }
                Line(g.Cord.Base, 2, -q + 0.4f, -4, q - 0.4f, -4);
            }
            else if (look.Belt == "belt.rope") for (float x = -q + 1; x < q - 1; x += 3.4f) Line(g.Cord.Base, 1, x, -1, x + 2, -7);
            else if (look.Belt == "belt.hammer" || look.Belt == "belt.actor") Canvas.Box(side ? 2 : -2.6f, -7, 5.2f, 6).Shade(Brass, 0.3f, close);
        }

        void Charm(string id)
        {
            PixelCanvas c = Canvas;
            void Round(int rgb, float r = 3.6f) => c.Oval(0, 3.4f, r, r).Shade(Ramp.Of(rgb), 0.8f, close);
            switch (id)
            {
                case "charm.drumstick": c.Stroke(2, 1.6f, 0, 2, 0.8f, 15).Fill(0xFFB08458); c.Oval(0, 2, 3, 3).Shade(Ramp.Of(0xC2443C), 0.7f, close); break;
                case "charm.goosefloat": c.Blob(0, -1, 2.6f, 4, 1.4f, 11, -1.4f, 11, -2.6f, 4).Shade(Ramp.Of(0xF0E8CC), 0.4f, close); c.Oval(0, 11.6f, 2.4f, 2.4f).Shade(Ramp.Of(0xC8383A), 0.6f, close); c.Stroke(1, 1, 0, 14, 0, 17).Fill(0xFF6A4A34); break;
                case "charm.lastroll": c.Oval(0, 6, 4.4f, 5).Shade(Ramp.Of(0xF2ECDC), 0.5f, close); c.Oval(0, 6, 1.6f, 2).Fill(0xFFB8AC94); c.Poly(2.6f, 8, 5, 8, 5.6f, 15, 3.4f, 15).Shade(Ramp.Of(0xF2ECDC), 0.2f); break;
                case "charm.blanksheet": c.Poly(-3.4f, 1, 3.6f, 0.4f, 3, 13, -3, 12.4f).Shade(Ramp.Of(0xF0E8D4), 0.2f, close); c.Stroke(1, 1, -3, 5, 3.2f, 4.6f).Within().Fill(0xFFC8B890); break;
                case "charm.straighthook": c.Oval(0, 1, 2, 2).Fill(0xFF8C94A4); c.Dot(0, 1, 0xFF3A3A48); c.Stroke(1.6f, 1, 0, 3, 0.6f, 17).Fill(0xFFC8D0DC); c.Stroke(1, 1, 0.6f, 15, 2.6f, 12).Fill(0xFFE8EEF4); break;
                case "charm.windkey": c.Stroke(1.6f, 1.6f, 0, 4, 0, 12).Shade(Ramp.Of(0xD9A648), 0.4f, close); foreach (int m in new[] { -1, 1 }) c.Oval(m * 2.2f, 3, 2.2f, 2).Shade(Ramp.Of(0xD9A648), 0.5f, close); c.Stroke(1.2f, 1.2f, 0, 11, 2.4f, 11).Fill(0xFFB07A30); break;
                case "charm.bamboowhistle": c.Stroke(4, 4, -1.4f, 1, 1.4f, 11).Shade(Ramp.Of(0xB8BC68), 0.4f, close); c.Dot(-0.4f, 4, 0xFF3E3A22); c.Stroke(1, 1, 1.4f, 11, 3, 14).Fill(0xFFC8503C); break;
                case "charm.burnt": c.Poly(-2.4f, 0, 2.6f, 1, 1.8f, 10, -2, 9).Shade(Ramp.Of(0x3A3038), 0.2f, close); c.Stroke(1, 1, 0.6f, 2, -0.6f, 5, 0.8f, 8).Fill(0xFFA8D8FF); break;
                case "charm.scale": c.Blob(-3.6f, 0, 3.6f, 0, 4, 5, 0, 9, -4, 5).Shade(Ramp.Of(0x5FC0B4), 0.6f, close); c.Dot(-1, 3, 0xFFE8C8FF); break;
                case "charm.coin": Round(0xD8A24A, 4); c.Box(-1.2f, 2.2f, 2.4f, 2.4f).Fill(0xFF4A3420); break;
                case "charm.cup": c.Poly(-4.4f, 0, 2, 0, 2.6f, 2, 4.4f, 0.6f, 3, 6.6f, -3, 6.6f).Shade(Ramp.Of(0xD8E6E4), 0.3f, close); c.Stroke(1, 1, -3, 3.6f, 3, 3.6f).Fill(0xFF4E7FB0); break;
                case "charm.vein": Round(0x74E0B4, 3.8f); c.Dot(-1, 2, 0xFFFFFFFF); break;
                case "charm.bell": c.Poly(-1.6f, 0, 1.6f, 0, 3.2f, 5, 4.4f, 8, -4.4f, 8, -3.2f, 5).Shade(Brass, 0.3f, close); break;
                case "charm.rift": c.Poly(-3.4f, 2, 1, -1, 4, 4, 1.4f, 10, -2, 7).Shade(Ramp.Of(0x4A3E9A), 0.4f, close); c.Dot(0, 3, 0xFFFFFFFF); c.Dot(1, 6.4f, 0xFFF0E08A); break;
                case "charm.heron": c.Poly(0, -1, 2.6f, 5, 1.6f, 13, -0.4f, 16, -2, 9, -1.8f, 3).Shade(Ramp.Of(0xF2F2EE), 0.1f, close); break;
                case "charm.toad": c.Blob(-4.6f, 1, 4.6f, 1, 5, 8, -5, 8).Shade(Ramp.Of(0xB8744A), 0.6f, close); c.Dot(-2, 1.4f, 0xFF2A1E28); c.Dot(2, 1.4f, 0xFF2A1E28); break;
                case "charm.sluice": c.Oval(0, 2, 3, 3).Fill(DarkIron.Base); c.Dot(0, 2, DarkIron.Line); c.Stroke(2, 2, 0, 4, 0, 14).Fill(DarkIron.Base); c.Stroke(2, 2, 0, 13, 3.4f, 13).Fill(DarkIron.Lite); break;
                case "charm.kite": c.Poly(0, -1, 5, 4, 0, 11, -5, 4).Shade(Ramp.Of(0xE87A4A), 0.2f, close); c.Stroke(1, 1, 0, 11, -2, 15, 1, 18).Fill(0xFFF0E8D4); break;
                case "charm.saltbag": c.Blob(-2, 0, 2, 0, 5, 7, 0, 10.6f, -5, 7).Shade(Paper, 0.5f, close); c.Stroke(1.4f, 1.4f, -2, 1.6f, 2, 1.6f).Fill(0xFF3A3244); break;
                case "charm.conch": c.Blob(-4, 1, 3, -1, 5, 4, 0, 11, -3, 7).Shade(Ramp.Of(0xF0C8A8), 0.5f, close); c.Stroke(1, 1, 1, 2, 2.4f, 5).Fill(0xFFC8605A); break;
                case "charm.compass": Round(0xC09048, 4.2f); c.Oval(0, 3.4f, 2.6f, 2.6f).Fill(0xFFF0E8D4); c.Stroke(1, 1, 0, 3, 0, 5.4f).Fill(0xFFC8302E); break;
                case "charm.sealamp": c.Poly(-3, 0, 3, 0, 4, 8, -4, 8).Shade(Ramp.Of(0x3E8AA8), 0.2f, close); c.Oval(0, 4.4f, 1.8f, 2.4f).Fill(0xFF9CF0E0); break;
                case "charm.dice": c.Box(-3.6f, 0, 7.2f, 7.2f).Shade(Paper, 0.3f, close); c.Oval(0, 3.6f, 1.2f, 1.2f).Fill(0xFFC8302E); break;
                case "charm.redlamp": c.Blob(-4.4f, 0.6f, 4.4f, 0.6f, 5, 8.6f, -5, 8.6f).Shade(Ramp.Of(0xD8383A), 0.6f, close); c.Oval(0, 4.6f, 1.8f, 2.2f).Fill(0xFFFFC870); c.Stroke(1, 1, 0, 9, 0, 12.6f).Fill(0xFFE2B252); break;
                case "charm.nightpass": c.Box(-3, 0, 6, 12).Shade(Paper, 0, close); c.Stroke(1, 1, -0.6f, 2, -0.6f, 7).Fill(0xFF3A3244); c.Box(-0.4f, 8, 2.4f, 2.4f).Fill(0xFFC8302E); break;
                case "charm.chalk": c.Stroke(1.2f, 1.2f, 0, 0, 0, 4).Fill(0xFFB0906A); c.Box(-2, 4, 4, 7.5f).Shade(Ramp.Of(0xF2EEE4), 0.4f, close); c.Box(-2, 4, 4, 1.8f).Fill(0xFFB05A48); break;
                case "charm.cauldron": c.Stroke(1.6f, 1.6f, -2.4f, 6, -3, 10.4f).Fill(0xFF8A4C40); c.Stroke(1.6f, 1.6f, 2.4f, 6, 3, 9.4f).Fill(0xFF8A4C40); c.Blob(-4.6f, 3.4f, -3.4f, 0, 3.4f, 0, 4.6f, 3.4f, 2.6f, 7.4f, -2.6f, 7.4f).Shade(Ramp.Of(0xB8694A), 0.6f, close); c.Oval(0, 3.8f, 1.6f, 1.4f).Fill(0xFFFFC85A); break;
                case "charm.foxfire": c.Blob(-2, 0, 2, 0, 3.4f, 5, 1.6f, 9, -1.8f, 9, -3.4f, 5).Shade(Ramp.Of(0xF0DCC4), 0.6f, close); c.Blob(-2.6f, 6.4f, 0, 5, 2.6f, 6.4f, 1.4f, 11, 0, 13, -1.6f, 10.4f).Fill(0xFFF08A34); c.Oval(0, 8.6f, 1, 1.8f).Fill(0xFFFFF0B4); break;
                case "charm.puppet": c.Oval(0, 1.4f, 2.4f, 2.4f).Shade(Ramp.Of(0xF0C8A0), 0.6f, close); c.Poly(-2.6f, 4, 2.6f, 4, 3.4f, 9, -3.4f, 9).Shade(Ramp.Of(0x4E7FB0), 0.2f, close); c.Stroke(1.2f, 1.2f, -1.6f, 9, -3, 13).Fill(0xFF9A6A3E); c.Stroke(1.2f, 1.2f, 1.6f, 9, 2.2f, 13).Fill(0xFF9A6A3E); break;
                case "charm.raindrop": c.Blob(0, -1, 2.4f, 4, 3.8f, 7.4f, 0, 11, -3.8f, 7.4f, -2.4f, 4).Shade(Ramp.Of(0x7CC4E8), 0.8f, close); c.Dot(-1, 6, 0xFFFFFFFF); break;
                case "charm.vane": c.Stroke(1.2f, 1.2f, 0, 3, 1, 13).Fill(0xFFA8B45E); foreach (int i in new[] { 0, 1, 2, 3 }) { double a = i * 1.5708 + 0.4 + sway * 0.08f; float x = (float)Math.Cos(a), y = (float)Math.Sin(a); c.Poly(0, 3.4f, x * 5.4f, 3.4f + y * 5.4f, x * 3.4f - y * 3, 3.4f + y * 3.4f + x * 3).Fill(i % 2 == 0 ? 0xFFD8604A : 0xFFF0E0B8); } c.Dot(0, 3.4f, 0xFFE2B252); break;
                case "charm.letterash": c.Blob(-2, 0, 2, 0, 4.8f, 6.6f, 0, 10.4f, -4.8f, 6.6f).Shade(Ramp.Of(0xC86A70), 0.5f, close); c.Stroke(1.4f, 1.4f, -2, 1.6f, 2, 1.6f).Fill(0xFFE2B252); c.Oval(0, 6, 1.4f, 1.4f).Fill(0xFFFFC86A); break;
                case "charm.dogbowl": c.Blob(-4.8f, 1, -3.8f, 5, 0, 6, 3.8f, 5, 4.8f, 1).Fill(0xFFB87A5A); c.Stroke(1, 1, -4.4f, 1.2f, 4.4f, 1.2f).Fill(0xFF6A4038); c.Stroke(1, 1, -2, 3.6f, 0, 4.2f, 2, 3.6f).Fill(0xFF5A3230); break;
                case "charm.teacup": c.Blob(-4.4f, 0, -3.6f, 4.4f, 0, 6, 3.6f, 4.4f, 4.4f, 0).Fill(0xFFDCE8E4); c.Stroke(1, 1, -4, 0.4f, 4, 0.4f).Fill(0xFFB08848); c.Stroke(1, 1, -2.6f, 3, 2.6f, 3).Fill(0xFF5A8CA0); break;
                case "charm.doublethread": Round(0xE8D8BC, 4); foreach (float d in new[] { 0f, 2 }) c.Stroke(1, 1, -3.4f, 2 + d, 0, 3.4f + d, 3.4f, 1.6f + d).Fill(0xFFD8484A); c.Stroke(1, 1, -1, 7, -2, 13).Fill(0xFFD8484A); c.Stroke(1, 1, 1, 7, 2.4f, 12).Fill(0xFFD8484A); break;
                case "charm.fiveflag": c.Stroke(1.2f, 1.2f, -3.6f, 1, -3.6f, 12).Fill(0xFFC9A85C); { uint[] five = { 0xFF58B062, 0xFFE8583C, 0xFFDCA444, 0xFFE4E8F4, 0xFF4A86D8 }; for (int i = 0; i < 5; i++) c.Box(-3, 1.4f + i * 1.7f, 7, 1.7f).Fill(five[i]); } break;
                case "charm.lastpage": c.Poly(-3.4f, 0, 3.4f, 0.4f, 3, 11, -3, 10.4f).Shade(Paper, 0.2f, close); c.Stroke(1, 1, 0, 2, 0, 7).Fill(0xFF3A3452); c.Stroke(1, 1, -1.6f, 3.4f, 1.6f, 3.4f).Fill(0xFF3A3452); c.Dot(1.6f, 9, 0xFFC8302E); break;
                case "charm.papercoin": c.Oval(0, 4, 4.4f, 4.4f).Shade(Ramp.Of(0xF0E4C0), 0.2f, close); c.Box(-1.2f, 2.8f, 2.4f, 2.4f).Fill(0xFF6A5A4A); c.Dot(3, 1.4f, 0xFFB84A3A); c.Dot(-2.6f, 6.6f, 0xFFB84A3A); break;
                case "charm.handlamp": c.Stroke(1.2f, 1.2f, 0, 0, 0, 3).Fill(0xFF6A4A3A); c.Poly(-3.4f, 3, 3.4f, 3, 4.4f, 11, -4.4f, 11).Shade(Ramp.Of(0xF0B860), 0.3f, close); c.Oval(0, 7.4f, 1.8f, 2.6f).Fill(0xFFFFF4C8); c.Stroke(1.4f, 1.4f, -4.4f, 11, 4.4f, 11).Fill(0xFF6A4A3A); break;
                case "charm.bronzemaw": c.Blob(-4.6f, 1, 4.6f, 1, 5, 7, 2.4f, 10.4f, -2.4f, 10.4f, -5, 7).Shade(Ramp.Of(0x5E9A80), 0.5f, close); c.Dot(-2, 4, 0xFFFFD070); c.Dot(2, 4, 0xFFFFD070); c.Stroke(1.4f, 1.4f, -3, 7.6f, 3, 7.6f).Fill(0xFF1E2A34); foreach (int i in new[] { -2, 0, 2 }) c.Dot(i, 7.2f, 0xFFF4EEDC); break;
                case "charm.lernapearl": c.Oval(0, 5, 3.6f, 3.6f).Shade(Ramp.Of(0x9CCC64), 0.9f, close); c.Dot(-1, 3.8f, 0xFFFFFFFF); c.Stroke(1.4f, 1, 4, 9.6f, 0, 10.4f, -4.4f, 8, -4.8f, 3, -2.4f, 0.4f).Fill(0xFF2E6A48); c.Dot(-1.6f, 0, 0xFFE8483C); break;
                case "charm.tyrhand": c.Poly(-3, 5, 3, 5, 2.6f, 0, -2.6f, 0).Shade(Ramp.Of(0x8A94A8), 0.3f, close); c.Blob(-3.4f, 5, 3.4f, 5, 3.6f, 9, -3.2f, 9).Shade(Ramp.Of(0xB4BCCC), 0.4f, close); foreach (int i in new[] { -1, 0, 1 }) c.Stroke(1.4f, 1, i * 2, 9, i * 2.2f, 12.4f).Fill(0xFFD4DCE8); c.Stroke(1, 1, -3, 3, 3, 3).Fill(0xFFE2B252); break;
                case "charm.stonelyre": c.Stroke(1.8f, 1.8f, -2, 10, -4.4f, 6, -3.4f, 0).Fill(0xFFA8A4B4); c.Stroke(1.8f, 1.8f, 2, 10, 4.4f, 6, 3.4f, 0).Fill(0xFF8A869A); c.Stroke(1.6f, 1.6f, -3.6f, 2, 3.6f, 2).Fill(0xFFC8C4D0); foreach (int i in new[] { -1, 0, 1 }) c.Stroke(0.8f, 0.8f, i * 1.6f, 2, i * 1.1f, 9.6f).Fill(0xFFFFDC8A); c.Oval(0, 10, 2.8f, 1.6f).Fill(0xFFB8B4C4); break;
                case "charm.inkstone": c.Poly(-4.4f, 0, 3, 0, 4.6f, 2, 4.4f, 10, -4.4f, 10).Shade(Ramp.Of(0x4A4660), 0.4f, close); c.Oval(-0.4f, 5.4f, 2.6f, 2.8f).Fill(0xFF1E1C30); c.Dot(2.6f, 1.4f, 0xFFA8A4C0); break;
                case "charm.darkhour": c.Oval(0, 5, 4.8f, 4.8f).Fill(0xFF14102A); c.Stroke(1, 1, -4, 3.4f, -1.6f, 0.8f, 1.6f, 0.8f).Fill(0xFF7E78B8); c.Dot(1.4f, 6, 0xFFB8B0F0); break;
                case "charm.threeknocks": c.Poly(-3.6f, 0, 3.4f, 0.6f, 4, 11, 1, 10, -1, 12, -4, 10.4f).Shade(Ramp.Of(0x9A6A48), 0.3f, close); foreach (int i in new[] { 0, 1, 2 }) c.Dot(-1.6f + i * 1.6f, 3 + i * 2.2f, 0xFFF8E8C0); c.Stroke(1, 1, -3.4f, 8, 3.6f, 7).Fill(0xFF5A3630); break;
                case "charm.pebble": c.Blob(-4.4f, 4, 4.4f, 4, 5, 10.6f, 0, 12, -5, 10.6f).Shade(Ramp.Of(0xC8503C), 0.4f, close); c.Oval(0, 3.2f, 3, 2.6f).Fill(0xFFF4F0E8); c.Dot(-1, 2.4f, 0xFFFFFFFF); c.Stroke(1, 1, -4, 9.6f, 4, 9.6f).Fill(0xFFF0C050); break;
                case "charm.incense": c.Stroke(1.6f, 1.6f, -1.4f, 0, 1.4f, 13).Fill(0xFF8A3E34); c.Stroke(1.2f, 1.2f, -2.4f, 5.4f, 2.4f, 6.4f).Fill(0xFFF4E8C8); c.Stroke(1.2f, 1.2f, -2.2f, 7.6f, 2.6f, 8.6f).Fill(0xFFF4E8C8); c.Dot(1.6f, 13.4f, 0xFFFFB060); break;
                case "charm.umbrella": c.Stroke(1.4f, 1.4f, 0, 0, 0, 16).Fill(0xFF8A6A48); c.Poly(-1.4f, 1, 1.4f, 1, 3.4f, 12, -3.4f, 12).Shade(Ramp.Of(0x8C7EC4), 0.5f, close); c.Stroke(1, 1, -2.6f, 7, 2.6f, 7).Fill(0xFFF0E0B8); break;
                case "charm.candleend": c.Box(-2.6f, 6, 5.2f, 7).Shade(Ramp.Of(0xE8483C), 0.4f, close); c.Oval(0, 13, 4.6f, 1.8f).Shade(Ramp.Of(0xE8483C), 0.3f, close); c.Stroke(1.2f, 1.2f, 0, 0, 0, 6).Fill(0xFF3A2A30); c.Oval(0, 3, 1.5f, 2.4f).Fill(0xFFFFD060); break;
                case "charm.wholetally": c.Poly(-3.4f, 1, 3.4f, 1, 3, 15, -3, 15).Shade(Ramp.Of(0xC8B068), 0.4f, close); c.Stroke(1, 1, 0, 1, 0.8f, 5, -0.8f, 10, 0, 15).Fill(0xFF6E5430); c.Stroke(1.6f, 1.6f, -3.4f, 8, 3.4f, 8).Fill(0xFFC8383A); break;
                case "charm.leftchisel": c.Box(-1.8f, 0, 3.6f, 7).Shade(Ramp.Of(0xD8CCB0), 0.3f, close); c.Stroke(1, 1, -1.8f, 2.6f, 1.8f, 3.4f).Fill(0xFF8A7A5C); c.Poly(-1.5f, 7, 1.5f, 7, 2.6f, 15, -2.6f, 15).Shade(Ramp.Of(0x8C94A4), 0.5f, close); break;
                case "charm.blankstone": c.Poly(-4, 1, 3, 0, 4.6f, 8, 1.6f, 13.6f, -4.4f, 11).Shade(Ramp.Of(0xB8B4BC), 0.5f, close); c.Stroke(1, 1, -1.6f, 4.4f, 1.6f, 4).Fill(0xFFD8D4DC); c.Stroke(1, 1, -1.8f, 7.4f, 1.4f, 7.2f).Fill(0xFFD8D4DC); break;
                case "charm.redseal": c.Box(-3.6f, 4, 7.2f, 8.4f).Shade(Ramp.Of(0xC83A3E), 0.4f, close); c.Stroke(1, 1, -1.8f, 6, 1.8f, 6, 1.8f, 10.4f, -1.8f, 10.4f, -1.8f, 6).Fill(0xFFF8E0C8); c.Stroke(1.2f, 1.2f, 0, 0, 0, 4).Fill(0xFF4A4E5E); break;
                case "charm.ownmask": c.Blob(-5, 2, 0, 0, 5, 2, 4.6f, 9, 0, 14, -4.6f, 9).Shade(Ramp.Of(0xE8DCC0), 0.4f, close); c.Stroke(1.3f, 1.3f, -3, 5, -1.6f, 4.4f).Fill(0xFF3A2A38); c.Stroke(1.3f, 1.3f, 1.6f, 4.4f, 3, 5).Fill(0xFF3A2A38); c.Stroke(1.3f, 1.3f, -2.4f, 9, 0, 10.6f, 2.4f, 9).Fill(0xFFC8443A); break;
                case "charm.secondbowl": c.Poly(-5, 7, 5, 7, 3, 12.4f, -3, 12.4f).Shade(Ramp.Of(0xE8ECF0), 0.4f, close); c.Poly(-4.4f, 1.4f, 4.4f, 1.4f, 2.6f, 6.6f, -2.6f, 6.6f).Shade(Ramp.Of(0xB8C8D8), 0.4f, close); c.Stroke(1, 1, -3.8f, 9, 3.8f, 9).Fill(0xFF3E6AA8); break;
                case "charm.ledger": c.Poly(-3.8f, 0, 4, 0.6f, 3.6f, 12, -4.2f, 11.4f).Shade(Ramp.Of(0xEADCB8), 0.2f, close); { uint[] ink = { 0xFF3A3452, 0xFFA83A40, 0xFF3E6E5A, 0xFF6A4A7A }; for (int i = 0; i < 4; i++) c.Stroke(1, 1, -2.4f, 2.6f + i * 2.2f, 1.2f + i % 2, 2.8f + i * 2.2f).Fill(ink[i]); } break;
                default: throw new ArgumentException("no picture of the charm " + id);
            }
        }

        // ---- over the face ----

        /// <summary>A paper mask, a little wider than the face it hides. In the space of the head, over the fringe.</summary>
        void PaperMask()
        {
            if (look.Mask == null) return;
            PixelCanvas c = Canvas;
            Ramp cord = Ramp.Of(0x9A3A34);
            if (back) { c.Stroke(1.8f, 1.8f, -12, -4, 0, -1, 12, -4).Fill(cord.Base); c.Stroke(1.6f, 1.2f, 0, -1, -4, 7).Fill(cord.Base); c.Stroke(1.6f, 1.2f, 0, -1, 4, 9).Fill(cord.Dark); return; }
            float x = side ? 5.6f : 0, w = side ? 6.4f : 11.4f; // the middle and half the width of what is seen of it
            if (side) c.Stroke(1.8f, 1.8f, x - w, -3, -13, -4).Fill(cord.Base);
            void Face(int rgb, float top = -9, float low = 12.4f) => c.Blob(x - w, top + 3, x - w * 0.6f, top, x + w * 0.6f, top, x + w, top + 3, x + w * 0.9f, low - 6, x + w * 0.3f, low, x - w * 0.3f, low, x - w * 0.9f, low - 6).Shade(Ramp.Of(rgb), 0.35f, close, 0.04f, 0.95f);
            void Ears(int rgb, float high, float wide) { foreach (int m in new[] { -1, 1 }) { if (side && m < 0) continue; float e = side ? -1 : m * 8; c.Poly(e - wide, -7, e + (side ? 1 : m * 2.4f), -7 - high, e + wide, -7).Shade(Ramp.Of(rgb), 0.3f, close); } }
            void Eyes(float y, uint ink, float open = 1.5f) { if (side) c.Oval(x + 2.4f, y, 1.8f, open).Fill(ink); else foreach (int m in new[] { -1, 1 }) c.Oval(m * 4.8f, y, 2.3f, open).Fill(ink); }
            void Line(uint ink, params float[] xy) { for (int i = 0; i < xy.Length; i += 2) xy[i] = x + xy[i] * (side ? 0.6f : 1); c.Stroke(1.5f, 1.5f, xy).Fill(ink); }
            const uint Black = 0xFF241C2C, Red = 0xFFC8382E;
            switch (look.Mask)
            {
                case "fox": Ears(0xF4EEE4, 11, 4.4f); Face(0xF8F2E8); Eyes(-0.6f, Black, 1); Line(Red, -8, -5, -4, -3); Line(Red, 8, -5, 4, -3); Line(Red, 0, 5, 0, 8); Line(Red, -9, 4, -5, 5); Line(Red, 9, 4, 5, 5); c.Oval(x + (side ? 4.6f : 0), 4.4f, 1.6f, 1.3f).Fill(Black); break;
                case "ogre": foreach (int m in new[] { -1, 1 }) if (!side || m > 0) c.Poly(x + m * 4 - 2.6f, -8, x + m * 6.6f, -19, x + m * 4 + 3, -8).Shade(Ramp.Of(0xF0DCA0), 0.4f, close); Face(0xC83C34, -9, 13); Eyes(-0.4f, 0xFFF8E070, 2); Line(Black, -9, -5, -3, -2.6f); Line(Black, 9, -5, 3, -2.6f); Line(0xFFF8F0E0, -5, 7, 5, 7); Line(0xFFF8F0E0, -5, 7, -5.4f, 3.6f); Line(0xFFF8F0E0, 5, 7, 5.4f, 3.6f); break;
                case "blank": Face(0xF4F0E8); Eyes(-0.4f, Black, 1.2f); break;
                case "plain": Face(0xE8DCC0); Eyes(-0.4f, Black, 1.4f); Line(0xFFB8A880, -10, -7, 0, -8.4f, 10, -7); break;
                case "buffalo": foreach (int m in new[] { -1, 1 }) if (!side || m > 0) c.Stroke(4.4f, 1.6f, x + m * (side ? 0 : 7), -8, x + m * (side ? 6 : 14.4f), -11, x + m * (side ? 9 : 17), -19).Shade(Ramp.Of(0xE8DCC0), 0.4f, close); Face(0x6E6470, -9, 14); c.Oval(x + (side ? 2 : 0), 8.4f, side ? 4 : 7, 4).Shade(Ramp.Of(0xB49A98), 0.3f, close); Eyes(-1, 0xFFF4E8C8, 1.7f); foreach (int m in new[] { -1, 1 }) c.Dot(x + m * 2.6f, 8.4f, Black); break;
                case "owl": Ears(0x8A6A48, 6, 3.6f); Face(0xA88458); if (side) c.Oval(x + 1.6f, -1, 4.6f, 4.6f).Fill(0xFFF4E2B8); else foreach (int m in new[] { -1, 1 }) c.Oval(m * 5, -1, 5, 5).Fill(0xFFF4E2B8); Eyes(-1, Black, 2.3f); c.Poly(x - 1.8f, 2, x + 1.8f, 2, x, 7).Fill(0xFFE8A83C); break;
                case "carp": Face(0xF0843C, -10, 12); Eyes(-1.6f, Black, 1.9f); Line(0xFFFFF0D8, -8, 3, -4, 5, 0, 3, 4, 5, 8, 3); Line(0xFFFFF0D8, -5, 7, -2, 9, 2, 9, 5, 7); c.Oval(x + (side ? 4 : 0), -6.4f, 3, 2).Fill(0xFFFFF0D8); foreach (int m in new[] { -1, 1 }) if (!side || m > 0) c.Stroke(1.3f, 1, x + m * w * 0.7f, 7, x + m * (w + 3), 12).Fill(0xFFFFE0A8); break;
                case "monkey": foreach (int m in new[] { -1, 1 }) if (!side || m < 0) c.Oval(x + m * (w + 1), 0, 3.6f, 4).Shade(Ramp.Of(0xE8A890), 0.3f, close); Face(0x9A5E38); c.Blob(x - w * 0.7f, -4, x, -6, x + w * 0.7f, -4, x + w * 0.6f, 8, x, 10, x - w * 0.6f, 8).Shade(Ramp.Of(0xF0B898), 0.3f, close); Eyes(-1.4f, Black, 1.8f); Line(Red, -4, 6, 0, 8, 4, 6); break;
                case "tiger": Ears(0xE8A040, 5, 4); Face(0xF0AC48, -9, 13); Eyes(-0.6f, Black, 1.4f); Line(Black, 0, -8, 0, -4); Line(Black, -3.4f, -8, -2.6f, -5); Line(Black, 3.4f, -8, 2.6f, -5); Line(Black, -10.4f, 2, -6, 3); Line(Black, 10.4f, 2, 6, 3); Line(Black, -9.6f, 6, -6, 6); Line(Black, 9.6f, 6, 6, 6); c.Oval(x + (side ? 4 : 0), 5, 2, 1.5f).Fill(0xFF8A3A34); Line(0xFFFFF8E8, -3, 9.4f, 3, 9.4f); break;
                case "moon": Face(0xD8E0F4, -11, 12); c.Blob(x + (side ? 1 : 3), -10, x + w, -6, x + w * 0.94f, 5, x + (side ? 2 : 3), 11, x + (side ? 4 : 7), 0).Within().Shade(Ramp.Of(0x7E8CC0), 0.2f, close); Line(Black, -7, -1, -4.6f, 0.4f, -2.4f, -1); Line(0xFFF4F0FF, 3, -1, 5, 0.4f, 7, -1); break;
                case "crow": Face(0x34304A, -10, 11); Eyes(-1.6f, 0xFFE8E0F0, 1.7f); if (side) c.Poly(x + 3, 1, x + 15, 7, x + 3, 7).Shade(Ramp.Of(0xC89A48), 0.4f, close); else c.Poly(-3.6f, 1.6f, 3.6f, 1.6f, 1.4f, 12, -0.8f, 14.6f).Shade(Ramp.Of(0xC89A48), 0.4f, close); break;
                default: throw new Core.DataException("Nobody has made a mask of " + look.Mask);
            }
        }

        // ---- on the head ----

        /// <summary>What lies over the hair and leaves the knot in sight. In the space of the head, like the hair.</summary>
        void HeadDress()
        {
            PixelCanvas c = Canvas;
            float s = sway * 0.5f * (side ? dir : 1);
            switch (look.Head)
            {
                case "head.mourning": // two long tails behind
                    if (front) { foreach (int m in new[] { -1, 1 }) c.Stroke(2.8f, 2.2f, m * 12, -6, m * 13.4f + s, 8, m * 12.6f + s * 1.4f, 24).Shade(h.Band, 0, close); }
                    else { float x = side ? -12 : 0; c.Stroke(3, 2.4f, x, -7, x - 3 + s, 10, x - 4 + s * 1.6f, 32).Shade(h.Band, 0, close); c.Stroke(3, 2.4f, x, -7, x + 3 + s, 9, x + 2 + s * 1.6f, 26).Shade(h.Band.Darker(0.12f), 0, close); }
                    break;
                case "head.gauze": // thin cloth across the brow and down behind, and a veil the wind keeps lifting
                {
                    Ramp r = Ramp.Of(0xC4D4E8);
                    if (back) c.Poly(-13.4f, -10, 0, -14, 13.4f, -10, 14 + s, 14, 6 + s, 22, -4 + s, 20, -14 + s, 13).Shade(r, 0.3f, close);
                    else if (side) { c.Poly(-6, -13, -13.6f, -9, -17 + s, 6, -18 + s * 1.4f, 20, -10 + s, 16, -9, -2).Shade(r, 0.3f, close); c.Stroke(3.6f, 3.6f, -13, -9, 0, -10.6f, 11, -8).Shade(r, 0.2f, close); }
                    else { foreach (int m in new[] { -1, 1 }) c.Poly(m * 11.4f, -10, m * 14.4f, -7, m * 15.6f + s, 8, m * 14 + s, 20, m * 10.4f + s, 16, m * 11.6f, 0).Shade(r, 0.3f, close); c.Stroke(3.6f, 3.6f, -12.4f, -8.6f, 0, -11, 12.4f, -8.6f).Shade(r, 0.2f, close); }
                    if (!back) c.Oval(side ? 8 : 0, -10.4f, 1.6f, 1.6f).Fill(0xFFE8B848);
                    break;
                }
                case "head.ninesouls": // a folded cloth over the crown, with nine threads that never hang still
                {
                    Ramp r = Ramp.Of(0xDCE4F4);
                    uint[] ink = { 0xFF7FC8E8, 0xFFF0C860, 0xFFE88A8A, 0xFF9AD890, 0xFFC8A0E8, 0xFFF0A868, 0xFF80E0D0, 0xFFF4F0E0, 0xFF90A8F0 };
                    if (back) c.Poly(-13.6f, -4, -12.6f, -13, 0, -18, 12.6f, -13, 13.6f, -4, 0, 1).Shade(r, 0.4f, close);
                    else if (side) c.Poly(11, -9, 7, -15.4f, -4, -18, -12.6f, -13, -14, -3, -5, -7).Shade(r, 0.4f, close);
                    else c.Poly(-13.6f, -6, -12, -13.6f, 0, -18, 12, -13.6f, 13.6f, -6, 6, -10, -6, -10).Shade(r, 0.4f, close);
                    for (int i = 0; i < 9; i++)
                    {
                        float t = i / 4f - 1, x = back ? t * 11 : side ? -13 + i * 0.9f : (t < 0 ? -13.4f - i * 0.5f : 11.4f + (i - 4) * 0.5f), y = back ? -2 : -5, l = 10 + i * 5 % 8;
                        c.Stroke(1.2f, 1.2f, x, y, x + s * 0.6f, y + l * 0.5f, x + s * 1.3f + (i % 2 == 0 ? 1.5f : -1.5f), y + l).Fill(ink[i]);
                    }
                    break;
                }
                case "head.untied": // a white band whose knot has come loose
                {
                    Ramp r = Ramp.Of(0xF0ECE4);
                    if (!back) c.Stroke(3.4f, 3.4f, side ? -13 : -12.6f, -8, 0, -10.8f, side ? 11 : 12.6f, -8).Shade(r, 0.2f, close);
                    float x = side ? -12 : back ? 0 : 12.4f; c.Stroke(3, 1.8f, x, -8, x + 5 + s, -1, x + 3 + s * 1.6f, 9, x + 7 + s * 2, 17).Shade(r, 0.1f, close); c.Stroke(3, 1.8f, x, -8, x - 2 + s, 3, x - 1 + s * 1.5f, 12).Shade(r.Darker(0.12f), 0.1f, close);
                    break;
                }
                case "head.papershawl": // torn deeds pasted into a kerchief, the writing still on them
                {
                    Ramp r = Ramp.Of(0xEADBB4);
                    if (back) c.Poly(-14, -6, -11, -15, 0, -18.4f, 11, -15, 14, -6, 13 + s, 12, 4 + s, 19, -8 + s, 15, -14 + s, 8).Shade(r, 0.35f, close);
                    else if (side) c.Poly(10, -10, 5, -16.4f, -5, -18, -13, -13, -15 + s, 4, -13 + s, 15, -8 + s, 6, -7, -7).Shade(r, 0.35f, close);
                    else { c.Poly(-14, -5, -12, -14, 0, -18.4f, 12, -14, 14, -5, 6, -11, -6, -11).Shade(r, 0.35f, close); foreach (int m in new[] { -1, 1 }) c.Poly(m * 14, -6, m * 15 + s, 8, m * 11 + s, 13, m * 11.6f, -4).Shade(r, 0.3f, close); }
                    foreach (float x in new[] { -7f, -2, 4 }) c.Stroke(1.1f, 1.1f, x, -15.4f, x + 2.4f, -13.4f).Fill(0xFF5E4A5A);
                    c.Box(side ? -2 : 6, -15.6f, 3, 3).Fill(0xFFC8443A);
                    break;
                }
                case "head.onetoomany": // a round hat over a round hat, a little askew, as if two people stood there
                {
                    Ramp r = Ramp.Of(0xCDB07A), under = Ramp.Of(0x8E7E9A);
                    c.Poly(-19, -7, -6, -17, 4, -18, 20, -8.4f, 0, -5).Shade(under, 0.4f, close);
                    c.Poly(-16.4f, -11, -3, -22.4f, 3, -22, 17, -12.4f, 0, -9).Shade(r, 0.5f, close);
                    foreach (float x in new[] { -9f, -3, 4, 10 }) Line(r.Dark, 1, x * 0.2f, -21, x, -11);
                    break;
                }
                case "head.chalkpin": // a stub of chalk where others wear jade
                    c.Stroke(2.6f, 2.6f, side ? -13 : -9, -15, side ? 2 : 11, -21).Shade(Ramp.Of(0xF8F6F0), 0.3f, close); c.Stroke(3, 3, side ? -13 : -9, -15, side ? -9 : -5, -16.6f).Fill(0xFFC8605A); c.Dot(side ? 3 : 12, -21.4f, 0xFFFFFFFF);
                    break;
                case "head.novicecap": // a small square cap that never sits straight
                {
                    Ramp r = Ramp.Of(0x7E8EA8);
                    if (side) c.Poly(9, -11, 7, -19, -9, -18.6f, -12.6f, -9, -4, -10).Shade(r, 0.4f, close);
                    else c.Poly(-12, -9.4f, -9.6f, -19, 9.4f, -20.4f, 12, -10.4f, 0, -11.6f).Shade(r, 0.4f, close);
                    c.Stroke(3, 3, side ? -12 : -12, -9.6f, 0, -11.8f, side ? 9 : 12, -10.6f).Shade(Ramp.Of(0xE8E0CC), 0.2f, close);
                    if (!back) c.Stroke(1.2f, 1.2f, side ? 3 : 1, -17, side ? 6 : 5, -14).Fill(0xFFC8302E);
                    break;
                }
                case "head.nightwatch": // black cloth over the crown, knotted behind, and one thread of bronze
                {
                    Ramp r = Ramp.Of(0x34384E);
                    if (back) { c.Poly(-13.4f, -5, -12, -14, 0, -18.4f, 12, -14, 13.4f, -5, 0, -2).Shade(r, 0.4f, close); foreach (int m in new[] { -1, 1 }) c.Poly(m * 1, -5, m * 6 + s, 6, m * 9 + s, 5, m * 4, -7).Shade(r, 0.2f, close); }
                    else if (side) { c.Poly(11, -8.6f, 8, -15.4f, -3, -18.4f, -12.4f, -13, -14, -5, -4, -7.4f).Shade(r, 0.4f, close); c.Poly(-12, -8, -19 + s, 1, -16 + s, 4, -11, -4).Shade(r, 0.2f, close); }
                    else c.Poly(-13.4f, -6.4f, -12, -14, 0, -18.4f, 12, -14, 13.4f, -6.4f, 6, -9.4f, -6, -9.4f).Shade(r, 0.4f, close);
                    if (!back) Line(0xFFC8924E, 1.4f, side ? -4 : -11, side ? -9.4f : -9.6f, side ? 3 : 0, -11.6f, side ? 10.4f : 11, side ? -10.4f : -9.6f);
                    break;
                }
                case "head.leaf":
                    for (int i = 0; i < 9; i++)
                    {
                        float t = i / 4f - 1, x = t * 12.6f, y = -8.6f - (1 - t * t) * 2.6f, up = i % 2 == 0 ? -5.4f : -3.4f;
                        c.Poly(x - 2.4f, y + 1.8f, x + t * 3 - 1, y + up, x + t * 2 + 1.6f, y + up + 1, x + 2.6f, y + 1.8f).Shade(i % 3 == 0 ? Ramp.Of(0xB89A48) : i % 3 == 1 ? Leaf : Leaf.Darker(0.25f), 0.3f, close);
                    }
                    if (!back) c.Oval(side ? 7 : 5, -9.6f, 1.6f, 1.6f).Fill(0xFFD8484A);
                    break;
                case "head.diver": case "head.scholar":
                {
                    bool sea = look.Head == "head.diver";
                    Ramp r = sea ? Ramp.Of(0x3E9AA0) : Ramp.Of(0x34304E);
                    float top = sea ? -22.4f : -17.4f; // the scholar's ring leaves the crown open
                    if (back) c.Poly(-13.6f, -3, -13, -12, -8, top, 8, top, 13, -12, 13.6f, -3, 0, -0.6f).Shade(r, 0.5f, close);
                    else if (side) c.Poly(10.6f, -8, 9, -14, 4, top, -7, top, -13.4f, -13, -14.2f, -4, -4, -5.4f).Shade(r, 0.5f, close);
                    else c.Poly(-13.6f, -5.4f, -13, -13, -8, top, 8, top, 13, -13, 13.6f, -5.4f, 7, -8.8f, 0, -10, -7, -8.8f).Shade(r, 0.5f, close);
                    foreach (float y in sea ? new[] { -10f, -14, -18 } : new[] { -9.4f, -13 }) Line(sea ? r.Dark : r.Lite, 1, -12.4f, y + 2.4f, -5, y - 0.6f, 5, y - 0.6f, 12.4f, y + 2.4f);
                    if (sea && !front) c.Stroke(4, 2.6f, side ? -12 : 4, -4, (side ? -16 : 6) + s, 3, (side ? -17 : 5) + s * 1.4f, 11).Shade(r, 0.2f, close);
                    break;
                }
            }
        }

        /// <summary>The peach-wood pin goes through whatever knot there is.</summary>
        void PinDress()
        {
            if (look.Head != "head.pin") return;
            Canvas.Stroke(2, 1.8f, -11, -3, 11.4f, -8).Fill(0xFFD08A6A);
            foreach (Vec2 q in Pairs(11.4f, -10.6f, 14, -8.6f, 13, -5.8f, 9.6f, -6.4f)) Canvas.Oval(q.X, q.Y, 1.6f, 1.6f).Fill(0xFFF4A8B4);
        }
    }
}
