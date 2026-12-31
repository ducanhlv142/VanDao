using UnityEngine;
using VanDao.Core;

namespace VanDao
{
    /// <summary>Linen on whoever wears it, and the tent by the road with those who lie in it. Reads all of it and changes nothing.</summary>
    public sealed partial class StageView
    {
        FigureRig[] patients;

        static Bands BandFor(HurtKind k, int part)
        {
            switch (k)
            {
                case HurtKind.Cut: return part == 0 ? Bands.ArmL : part == 1 ? Bands.Waist : Bands.Leg;
                case HurtKind.Bone: return part == 2 ? Bands.Waist : Bands.Leg;
                case HurtKind.Channel: return part == 0 ? Bands.ArmR : Bands.Waist;
                default: return part == 2 ? Bands.Waist : Bands.ArmL;
            }
        }
        static Bands BandsOf(World w)
        {
            Bands b = Bands.None;
            for (int i = 0; i < w.Hurts.Count; i++) if (w.Hurts[i].Dressed) b |= BandFor(w.Hurts[i].Kind, w.Hurts[i].Part);
            return b;
        }

        void MakeTent(Transform people)
        {
            patients = new FigureRig[World.Mats];
            for (int i = 0; i < patients.Length; i++) { patients[i] = FigureRig.Create(bank, "Patient " + i, people); patients[i].gameObject.SetActive(false); }
        }

        void ShowTent(World w)
        {
            bool near = w.HasTent && !w.OnRiver && !w.Dreaming && Vector2.Distance(w.TentAt.ToUnity(), playerAt) < 20;
            for (int i = 0; i < patients.Length; i++) if (!near && patients[i].gameObject.activeSelf) patients[i].gameObject.SetActive(false);
            if (!near) return;
            Vector2 at = w.TentAt.ToUnity();
            LandThing("hurt_tent", at + new Vector2(0, 0.75f), OrderAt(at.y + 0.75f));
            Vector2 pole = at + World.PoleFromTent.ToUnity(), line = at + World.LineFromTent.ToUnity();
            LandThing("hurt_pole", pole, OrderAt(pole.y));
            LandThing("hurt_line", line, OrderAt(line.y));
            for (int i = 0; i < patients.Length; i++)
            {
                Vector2 mat = at + World.MatFromTent(i).ToUnity();
                LandThing("hurt_mat", mat, StainOrder + 1);
                PatientCase c = w.CaseOn(i);
                string look = c?.Look ?? w.Guest;
                bool here = look != null;
                if (patients[i].gameObject.activeSelf != here) patients[i].gameObject.SetActive(here);
                if (!here) continue;
                Look k = Wardrobe.Wayfarer(look);
                k.Weapon = null; k.Pole = k.Scabbard = k.Hat = false; k.Pack = null;
                bool seen = c == null || w.CaseResult(i) != null;
                if (seen) k.Bands = c == null ? Bands.Leg : c.Id == "tile" || c.Id == "breath" || c.Id == "load" ? Bands.ArmR : c.Id == "sickle" || c.Id == "letter" ? Bands.Leg : Bands.ArmL;
                patients[i].Dress(k);
                patients[i].Show(mat, OrderAt(mat.y), new Pose { Facing = Facing.Front, Seated = true, Time = time * 0.7f + i * 2.1f, Tending = !seen });
            }
            for (int i = 0; i < locals.Count; i++)
            {
                if (!w.IsDresser(PersonAt(w, i).Def.Id)) continue;
                Look k = locals[i].Work.Look;
                k.Bands = w.HeBears is HurtKind sore ? BandFor(sore, 0) : Bands.None;
                locals[i].Rig.Dress(k);
            }
        }
    }
}
