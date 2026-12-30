using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>One thing that can sit in a slot of the bar.</summary>
    public sealed class BarSkill
    {
        public string Id, NameKey, Icon;
        public Command Command;
        /// <summary>Works for as long as the key is down, instead of once per press.</summary>
        public bool Held;
        /// <summary>The slot it takes when first learned, if that one is empty. -1 means the first empty number.</summary>
        public int Home = -1;
        /// <summary>A letter that always works, wherever the skill sits. Null for most.</summary>
        public string Letter;
        public Func<World, bool> Known = w => true;
    }

    /// <summary>Every skill the player can put on the bar. A new one only has to be added here, with its icon and words.</summary>
    public static class SkillBook
    {
        public const string Slash = "sword.slash", ReturningWind = "sword.returning_wind", Dash = "body.dash", Draw = "qi.draw", Circuit = "qi.circuit", Core = "qi.core", Beast = "beast.order";

        public static readonly BarSkill[] All = Everything();

        static BarSkill[] Everything()
        {
            var all = new List<BarSkill>
            {
                new BarSkill { Id = Slash, NameKey = "ui.slash", Icon = "icon_slash", Command = Command.Slash, Home = SkillBar.Left },
                new BarSkill { Id = ReturningWind, NameKey = "ability.sword.returning_wind", Icon = "icon_returning_wind", Command = Command.Skill, Home = SkillBar.Right },
                new BarSkill { Id = Dash, NameKey = "ui.dash", Icon = "icon_dash", Command = Command.Dash, Home = SkillBar.Swift },
                new BarSkill { Id = Draw, NameKey = "ui.draw", Icon = "icon_draw", Held = true, Letter = "F" },
                new BarSkill { Id = Circuit, NameKey = "ui.circuit.name", Icon = "icon_circuit", Command = Command.Circuit, Letter = "X", Known = w => w.HasCircuit },
                new BarSkill { Id = Core, NameKey = "ui.core", Icon = "icon_core", Command = Command.Core, Letter = "C", Known = w => w.HasCore },
                new BarSkill { Id = Beast, NameKey = "ui.beast.order", Icon = "icon_beast", Command = Command.Beast, Known = w => w.Companions.Count > 0 }
            };
            for (int i = 0; i < ArtCatalog.Ids.Length; i++)
            {
                string id = ArtCatalog.Ids[i];
                Command c = ArtCatalog.First + i;
                all.Add(new BarSkill { Id = id, NameKey = "ability." + id, Icon = "icon_" + id.Substring(id.IndexOf('.') + 1), Command = c, Known = w => w.KnowsArt(c) });
            }
            return all.ToArray();
        }

        public static BarSkill Find(string id) => id == null ? null : Array.Find(All, s => s.Id == id);
    }

    /// <summary>Which skill sits under which key: ten numbers, two mouse buttons and the dash key. No skill sits in two places.</summary>
    public sealed class SkillBar
    {
        public const int Numbers = 10, Left = 10, Right = 11, Swift = 12, Count = 13;

        readonly string[] slots = new string[Count];
        /// <summary>Skills that were given a slot once. A skill the player took off stays off.</summary>
        readonly List<string> met = new List<string>();

        public string this[int slot] => slots[slot];
        public IReadOnlyList<string> Met => met;
        public int SlotOf(string id) => Array.IndexOf(slots, id);

        /// <summary>Puts a skill in a slot. If it sat elsewhere, the two slots trade places.</summary>
        public void Put(string id, int slot)
        {
            int from = SlotOf(id);
            if (from >= 0) slots[from] = slots[slot];
            slots[slot] = id;
        }

        public void Clear(int slot) => slots[slot] = null;

        /// <summary>Gives every newly learned skill a slot, once.</summary>
        public void Meet(World w)
        {
            foreach (BarSkill s in SkillBook.All)
            {
                if (met.Contains(s.Id) || !s.Known(w)) continue;
                met.Add(s.Id);
                if (SlotOf(s.Id) >= 0) continue;
                int at = s.Home >= 0 && slots[s.Home] == null ? s.Home : Array.FindIndex(slots, 0, Numbers, x => x == null);
                if (at >= 0) slots[at] = s.Id;
            }
        }

        internal Dictionary<string, object> Write() => new Dictionary<string, object> { ["slots"] = new List<object>(slots), ["met"] = new List<object>(met) };

        internal static SkillBar Read(JsonObject o)
        {
            var bar = new SkillBar();
            List<object> list = o.List("slots");
            if (list.Count != Count) throw new DataException(o.Where + ".slots: expected " + Count);
            for (int i = 0; i < Count; i++)
            {
                if (list[i] == null) continue;
                string id = Known(list[i], o.Where + ".slots");
                if (bar.SlotOf(id) >= 0) throw new DataException(o.Where + ".slots: " + id + " sits in two slots");
                bar.slots[i] = id;
            }
            foreach (object item in o.List("met"))
            {
                string id = Known(item, o.Where + ".met");
                if (bar.met.Contains(id)) throw new DataException(o.Where + ".met: duplicate " + id);
                bar.met.Add(id);
            }
            o.Done();
            return bar;
        }

        static string Known(object item, string where) => item is string id && SkillBook.Find(id) != null ? id : throw new DataException(where + ": unknown value " + item);
    }

    /// <summary>How a skill looks on the bar at this moment.</summary>
    public struct SkillFace
    {
        /// <summary>1 right after use, 0 when it is ready.</summary>
        public float Cooling;
        public long LeftMs;
        /// <summary>It would work if pressed now.</summary>
        public bool Ready;
        public bool NoQi;
        /// <summary>Running right now.</summary>
        public bool Active;
        /// <summary>Charges held, or -1 for a skill without any.</summary>
        public int Charges;
        /// <summary>How many it can hold.</summary>
        public int MaxCharges;
    }

    // The bar, the board where it is arranged, and the one display setting.
    public sealed partial class GameFlow
    {
        public SkillBar Bar => Session.Bar;
        /// <summary>Which slots have their key down right now, one bit each. Set by the host every frame.</summary>
        public int HeldSlots;
        int drawSlot = -1; // the slot whose press started drawing qi; a key still down from a menu does not count

        /// <summary>The skill in a slot, or null while it is empty or not learned yet.</summary>
        public BarSkill SkillAt(int slot)
        {
            BarSkill s = SkillBook.Find(Bar[slot]);
            return s != null && s.Known(World) ? s : null;
        }

        public string IconOf(BarSkill s) => s.Id == SkillBook.Circuit ? World.Circuit == Circuit.Edge ? "icon_circuit_edge" : "icon_circuit_shell" : s.Icon;
        public string NameOf(BarSkill s) => s.Id == SkillBook.Circuit ? T(World.Circuit == Circuit.Edge ? "ui.circuit.name.edge" : "ui.circuit.name.shell") : T(s.NameKey);

        /// <summary>What it does, with the numbers the fight really uses.</summary>
        public string NoteOf(BarSkill s)
        {
            string note = T("ui.skill." + s.Id);
            CultivationDef way = World.Way;
            switch (s.Id)
            {
                case SkillBook.Slash: return Fill(note, World.SlashDamage);
                case SkillBook.ReturningWind: return Fill(note, World.SkillBackDamage == Skill.DamagePerLeg ? Skill.DamagePerLeg.ToString() : Skill.DamagePerLeg + "/" + World.SkillBackDamage, World.SkillQi, Seconds(Skill.CooldownMs));
                case SkillBook.Dash: return Fill(note, Seconds(World.DashCooldownMs));
                case SkillBook.Draw: return way == null ? note : Fill(note, way.DrawPerSecond + World.Fx(Effect.DrawQi), way.DrawInCurrent + World.Fx(Effect.DrawQi));
                case SkillBook.Circuit: return Fill(note, way.WaveQi);
                case SkillBook.Core: return Fill(note, way.MaxCharge);
                case SkillBook.Beast: return BeastNote(note);
                default: return World.Arts?.Find(s.Id) is ArtDef a ? Fill(note, a.Damage, a.Command == Command.HiddenEdge ? a.Damage + a.Gain : a.Gain, a.Qi, Seconds(a.CooldownMs), Seconds(a.LastMs)) : note;
            }
        }

        static string Seconds(long ms) => (ms / 1000.0).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');

        public SkillFace FaceOf(BarSkill s)
        {
            World w = World;
            var f = new SkillFace { Ready = true, Charges = -1 };
            void Cool(long readyMs, long wholeMs)
            {
                f.LeftMs = Math.Max(0, readyMs - w.TimeMs);
                f.Cooling = wholeMs > 0 ? Math.Min(1, f.LeftMs / (float)wholeMs) : 0;
            }
            switch (s.Id)
            {
                case SkillBook.Slash: f.Ready = w.Sword == SwordLeg.None; break;
                case SkillBook.ReturningWind:
                    Cool(w.SkillReadyMs, Skill.CooldownMs);
                    f.NoQi = !w.CanPaySkill;
                    f.Ready = f.LeftMs == 0 && !f.NoQi && w.Sword == SwordLeg.None;
                    f.Active = w.Sword != SwordLeg.None;
                    break;
                case SkillBook.Dash: Cool(w.DashReadyMs, w.Astride != null ? w.Astride.Def.Steed.RestMs : w.DashCooldownMs); f.Ready = f.LeftMs == 0; break;
                case SkillBook.Draw: f.Active = w.Drawing; break;
                case SkillBook.Core: f.Charges = w.Charge; f.MaxCharges = w.Way.MaxCharge; f.Ready = w.Charge > 0; break;
                case SkillBook.Beast: if (w.Walking == null) { f.Ready = false; break; } Cool(w.AllyReadyMs, w.Walking.Def.CooldownMs); f.Ready = f.LeftMs == 0 && w.AllyHere; f.Active = w.AllyHere && w.Ally > AllyAct.Follow; break;
                default: if (w.Arts?.Find(s.Id) is ArtDef a) FaceOfArt(a, ref f); break;
            }
            return f;
        }

        void UseSlot(int slot)
        {
            BarSkill s = SkillAt(slot);
            if (s == null) Say("ui.slot.empty", 1.6f);
            else if (s.Held) drawSlot = slot;
            else press = s.Command;
        }

        bool DrawingFromSlot
        {
            get
            {
                if (drawSlot >= 0 && ((HeldSlots >> drawSlot & 1) == 0 || SkillAt(drawSlot)?.Id != SkillBook.Draw)) drawSlot = -1;
                return drawSlot >= 0;
            }
        }

        // ---- arranging the bar ----

        /// <summary>The skill chosen on the board. The next slot that is pressed or clicked gets it.</summary>
        public BarSkill Picked { get; private set; }
        /// <summary>The skill following the mouse, or null.</summary>
        public BarSkill Dragged { get; private set; }
        int draggedFrom = -1;

        void OpenSkills()
        {
            Open(GameScreen.Skills);
            if (Picked == null || !Picked.Known(World)) Picked = SkillBook.All[0];
        }

        void PutPicked(int slot) => Bar.Put(Picked.Id, slot);

        void PressSkills(GameAction a)
        {
            if (a == GameAction.Skills || a == GameAction.Back || a == GameAction.Interact) Open(GameScreen.Play);
            else if (a >= GameAction.Choice1 && a <= GameAction.Choice10) PutPicked(a - GameAction.Choice1);
            else if (a == GameAction.SlotSwift) PutPicked(SkillBar.Swift);
            else if (a == GameAction.SwapOutfit)
            {
                int i = Array.IndexOf(SkillBook.All, Picked);
                do i = (i + 1) % SkillBook.All.Length; while (!SkillBook.All[i].Known(World));
                Picked = SkillBook.All[i];
            }
            else if ((a == GameAction.Prev || a == GameAction.Next) && HasPages) Picked = Array.Find(SkillBook.All, s => s.Known(World) && VanDao.Core.World.IsSpell(s.Command) != SpellPage);
        }

        /// <summary>The spells have a page of their own: whichever skill is chosen says which page is open.</summary>
        public bool SpellPage => Picked != null && VanDao.Core.World.IsSpell(Picked.Command);
        public bool HasPages => Array.Exists(SkillBook.All, s => VanDao.Core.World.IsSpell(s.Command) && s.Known(World));
        public bool OnPage(BarSkill s) => VanDao.Core.World.IsSpell(s.Command) == SpellPage;

        /// <summary>Mouse down on the board: on a skill in the list, on a slot (-1 for none), or on neither.</summary>
        public void Grab(BarSkill listed, int slot)
        {
            if (Screen != GameScreen.Skills) return;
            Dragged = listed ?? (slot >= 0 ? SkillAt(slot) : null);
            draggedFrom = listed == null ? slot : -1;
            if (listed != null) Picked = listed;
        }

        /// <summary>Mouse up. A drag moves what was dragged; a plain click on a slot puts the chosen skill there.</summary>
        public void Drop(int slot)
        {
            if (Screen == GameScreen.Skills && slot >= 0)
            {
                if (slot == draggedFrom) PutPicked(slot);
                else if (Dragged != null) Bar.Put(Dragged.Id, slot);
            }
            Dragged = null;
            draggedFrom = -1;
        }

        public void Empty(int slot) { if (Screen == GameScreen.Skills && slot >= 0) Bar.Clear(slot); }

        // ---- the setting: names of the keys on the bar ----

        /// <summary>Belongs to the player at this machine, not to a character, so it sits beside the save and not inside it.</summary>
        public bool ShowKeys { get; private set; } = true;
        public string PauseKeys => Fill(T("ui.pause.keys"), T(ShowKeys ? "ui.on" : "ui.off"));
        string settingsPath;

        void ReadSettings(string savePath)
        {
            settingsPath = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(savePath)), "settings.json");
            try
            {
                if (System.IO.File.Exists(settingsPath)) ShowKeys = new JsonObject(Json.Parse(System.IO.File.ReadAllText(settingsPath)), "settings").Bool("showKeys");
            }
            catch (Exception e) when (e is DataException || e is System.IO.IOException || e is UnauthorizedAccessException) { } // a broken settings file is not worth stopping for
        }

        void ToggleKeys()
        {
            ShowKeys = !ShowKeys;
            try
            {
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(settingsPath));
                System.IO.File.WriteAllText(settingsPath, Json.Write(new Dictionary<string, object> { ["showKeys"] = ShowKeys }));
            }
            catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException) { Say("ui.settings.failed", 5, " " + e.Message); }
        }
    }
}
