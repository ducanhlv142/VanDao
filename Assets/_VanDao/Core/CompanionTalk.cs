using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    /// <summary>The young beasts in words: meeting them, naming them, feeding them, and the yard where they once lived.</summary>
    public sealed partial class GameFlow
    {
        Companion namingBeast;

        static bool IsOldThing(string thing) => thing.StartsWith("oldthing.", StringComparison.Ordinal);
        string KindName(Companion c) => T("ui.beast.kind." + c.Def.Id);
        /// <summary>What the player calls it.</summary>
        public string CallOf(Companion c) => c.Name ?? KindName(c);
        static string Capital(string s) => char.ToUpper(s[0]) + s.Substring(1);
        string KeeperName => Session.Names.Of(World.Beasts.Keeper.Id).BirthName;

        void TouchOldThing(string clue)
        {
            World.DigUp(clue);
            Board("ui.beast.old." + clue, Speak(Fill(T("ui.beast.old." + clue + ".text"), Capital(CallOf(World.Walking))), null), new List<TalkOption>());
        }

        // ---- the board of companions ----

        void PressBeast()
        {
            World w = World;
            if (w.Beasts == null || w.OnRiver) return;
            if (w.Companions.Count == 0) { if (w.Beasts.Kinds.Exists(k => w.HasMet(k.Id))) OpenBeastBook(); else Say("ui.beast.none", 5); return; }
            if (w.Riding || !w.CanTendBeasts) { Say("ui.beast.not_now", 3); return; }
            if (w.Walking != null || w.Companions.Count == 1) OpenBeast(w.Walking ?? w.Companions[0]); else OpenBeasts();
        }

        const int PetsOnPage = 3;
        void OpenBeasts() => OpenBeasts(0);
        void OpenBeasts(int page)
        {
            World w = World;
            var list = new List<TalkOption>();
            foreach (Companion c in w.Companions.GetRange(page * PetsOnPage, Math.Min(PetsOnPage, w.Companions.Count - page * PetsOnPage))) list.Add(new TalkOption { Text = Capital(CallOf(c)) + (c.Name == null ? "" : ", " + KindName(c)) + (c == w.Walking ? " " + T("ui.beast.beside") : ""), Pick = () => OpenBeast(c) });
            if (w.Companions.Count > PetsOnPage) list.Add(new TalkOption { Text = T("ui.beast.more"), Pick = () => OpenBeasts((page + 1) * PetsOnPage < w.Companions.Count ? page + 1 : 0) });
            list.Add(new TalkOption { Text = T("ui.beast.book"), Pick = OpenBeastBook });
            list.Add(new TalkOption { Text = T("ui.wild.leave"), Pick = () => Open(GameScreen.Play) });
            Board("ui.beast.title", T("ui.beast.all"), list);
        }

        void OpenBeast(Companion c, string first = null)
        {
            World w = World;
            CompanionsDef d = w.Beasts;
            var list = new List<TalkOption>();
            void Do(string text, Action act) => list.Add(new TalkOption { Text = text, Pick = act });
            if (w.Walking != c) Do(T("ui.beast.call"), () => { w.CallAlong(c); Open(GameScreen.Play); Bar.Meet(w); Say("ui.beast.comes", 3, Capital(CallOf(c)) + "."); });
            if (w.CanFeed(c))
            {
                Item meal = w.MealFor(c);
                bool best = meal.Def.Id == c.Def.Food;
                Do(Fill(T("ui.beast.feed"), NameOf(meal.Def)), () => OpenBeast(c, w.Feed(c) ? Fill(T("ui.beast.grew_" + w.StageOf(c)), Capital(CallOf(c))) + "\n\n" + T("ui.beast.grew." + c.Def.Id + "_" + w.StageOf(c)) + (w.StageOf(c) == 1 && c.Def.Steed != null ? "\n\n" + T("ui.steed.big_enough") : "") : T(best ? "ui.beast.ate_best" : "ui.beast.ate")));
            }
            if (w.WhyNotCross(c) == null) Do(T("ui.kin.cross"), () => OpenCrossing(c));
            if (w.WhyNotCarry(c) == null) Do(T("ui.steed.mount"), () => { Open(GameScreen.Play); MountUp(c); });
            Do(T("ui.beast.stroke"), () => { w.Stroke(c); int s = Math.Min(2, w.StageOf(c)); OpenBeast(c, T("ui.beast.stroke." + c.Def.Id + "_" + s + (s == 2 && !c.Def.Roams ? "_" + w.Day % 3 : ""))); });
            if (w.Walking == c) Do(T("ui.beast.home"), () => { w.CallAlong(null); Open(GameScreen.Play); Say("ui.beast.goes", 3, Capital(CallOf(c)) + "."); });
            Do(T(w.Companions.Count > 1 ? "ui.beast.others" : "ui.beast.book"), w.Companions.Count > 1 ? (Action)OpenBeasts : OpenBeastBook);
            if (list.Count < MaxOptions) Do(T(c.Name == null ? "ui.beast.name" : "ui.beast.rename"), () => BeginBeastNaming(c)); // the only one of them that can wait
            string text = first ?? T("ui.beast.look." + c.Def.Id + "_" + Math.Min(2, w.StageOf(c))) + (c.Formed ? " " + T("ui.kin.look." + c.Def.Id) : "");
            int stage = w.StageOf(c), asked = Math.Min(2, stage);
            text += "\n\n" + T("ui.beast.does." + c.Def.Id) + "\n" + (asked == 2 ? T("ui.beast.full." + c.Def.Id) : Fill(T("ui.beast.growth"), c.Growth, d.Need(c.Def, stage), FoodName(c))) + (c.FedDay == w.Day && stage < 2 ? " " + T("ui.beast.fed") : "") + "\n" + KinLines(c);
            Board("ui.beast.title", text, list);
            narration = Capital(CallOf(c));
        }

        string FoodName(Companion c) => World.Goods == null ? "" : NameOf(World.Goods.Find(c.Def.Food));

        // ---- a name ----

        void BeginBeastNaming(Companion c)
        {
            namingBeast = c;
            namingSelf = false;
            round = 0;
            TypedName = "";
            NamingProblem = null;
            Suggest();
            Open(GameScreen.Naming);
        }

        List<FactionName> BeastNames()
        {
            string[] all = T("ui.beast.names." + namingBeast.Def.Id).Split('|');
            var list = new List<FactionName>();
            for (int i = 0; i < 3; i++) list.Add(new FactionName { Name = all[(round * 3 + i) % all.Length], Reason = T("ui.beast.name_reason") });
            return list;
        }

        void TakeBeastName()
        {
            Companion c = namingBeast;
            namingBeast = null;
            c.Name = NameText.Clean(TypedName);
            OpenBeast(c, Fill(T("ui.beast.named"), c.Name));
        }

        // ---- said while it happens ----

        void WelcomeBeast(string id)
        {
            Companion joined = World.CompanionOf(id);
            Bar.Meet(World);
            Board("ui.beast.title", T("ui.beast.joined." + id) + "\n\n" + T("ui.beast.does." + id) + (World.Companions.Count == 1 ? "\n\n" + T("ui.beast.how") : ""), new List<TalkOption>
            {
                new TalkOption { Text = T("ui.beast.name"), Pick = () => BeginBeastNaming(joined) },
                new TalkOption { Text = T("ui.beast.name_later"), Pick = () => Open(GameScreen.Play) }
            });
            narration = Capital(KindName(joined));
        }

        void SayFromBeasts(GameEvent e)
        {
            World w = World;
            Companion c = w.Walking;
            switch (e.Kind)
            {
                case EventKind.BeastFound: Say("ui.beast.found." + e.Tag, 9, w.Beasts.Of(e.Tag).Rare ? " " + T(e.Amount == 1 ? "ui.rare.grown" : "ui.rare.cub") : w.WildAge == 0 ? "" : " " + T("ui.beast.found_age_" + w.WildAge)); break;
                case EventKind.BeastStartled: Say("ui.beast.startled", 3, " " + Fill(T("ui.beast.scares_left"), e.Amount)); break;
                case EventKind.BeastPlays: Say("ui.beast.plays." + (w.Beasts.Of(e.Tag).Rare ? "rare_" + w.Beasts.Of(e.Tag).Bond.ToString().ToLowerInvariant() : e.Tag), 5); break;
                case EventKind.BeastFled: Say(w.LastFledRare ? "ui.rare.fled" : "ui.beast.fled_" + e.Tag, 6); break;
                case EventKind.BeastJoined: WelcomeBeast(e.Tag); break;
                case EventKind.BeastSmells: if (c != null) { Message = Fill(T(e.Amount > 0 ? "ui.beast.smells_old" : "ui.beast.smells"), Capital(CallOf(c)), T("ui.dir." + w.DirectionTo(e.Position))); MessageLeft = 5; } break;
                case EventKind.BeastPoints: if (c != null) { Message = Fill(T("ui.beast.points_" + e.Amount), Capital(CallOf(c)), T("ui.dir." + w.DirectionTo(e.Position))); MessageLeft = 4; } break;
                default: SayFromKin(e); break;
                case EventKind.BeastShadow: Board("ui.beast.old.shadow", Fill(T("ui.beast.old.shadow.text"), Capital(CallOf(c))), new List<TalkOption>()); break;
            }
        }

        /// <summary>One line on top while a young one is making up its mind.</summary>
        string BeastHint
        {
            get
            {
                Wildling b = World.Wild;
                if (b == null || !b.Engaged) return null;
                CompanionsDef d = World.Beasts;
                switch (b.Def.Bond)
                {
                    case BondKind.Creep: return T(b.Mood == WildMood.Calm ? "ui.beast.hint.dig" : b.Mood == WildMood.Hop ? "ui.beast.hint.hop" : "ui.beast.hint.still");
                    case BondKind.Catch: return Fill(T("ui.beast.hint.catch"), b.Score, d.CatchesNeeded, d.MissesMost - b.Slips);
                    case BondKind.Buck: case BondKind.Breathe: case BondKind.Push: case BondKind.Chase: case BondKind.Echo: case BondKind.Dodge: case BondKind.Swim: return KinHint(b);
                    default:
                        float far = Vec2.Distance(b.Position, World.PlayerPos);
                        return T(far < d.TrailNear ? "ui.beast.hint.near" : far > d.TrailFar ? "ui.beast.hint.far" : "ui.beast.hint.trail") + " " + Fill(T("ui.beast.hint.way"), 100 * b.Score / d.TrailMs);
                }
            }
        }

        string BeastNote(string note) => World.Walking is Companion c ? Fill(T("ui.beast.note." + c.Def.Id), c.Def.Qi, Seconds(c.Def.CooldownMs), c.Def.Damage * World.Beasts.StagePercent[World.StageOf(c)] / 100) : note;

        internal string BeastTodoLine => BeastTodo ?? "";
        string BeastTodo
        {
            get
            {
                World w = World;
                if (w.Beasts == null || !w.InLand) return null;
                bool there = !w.IsHeir(w.Beasts.Keeper.Id);
                if (there && w.KeeperEnd == null && w.Heard.Contains("keeper_owned")) return T("ui.beast.todo_end");
                if (there && w.KeeperEnd == null && w.BeastCluesFound == 3) return T("ui.beast.todo_keeper");
                // Only where it lives: with ten kinds about, a hint that follows the player everywhere would hide every other one.
                bool Here(CompanionDef k) => k.Bond != BondKind.Story && !k.Roams && k.Land == w.Place && w.CompanionOf(k.Id) == null && w.HasMet(k.Id) && Vec2.Distance(w.BeastSpot(w.Place, k.Id), w.PlayerPos) <= w.Beasts.FindAt + 2;
                CompanionDef d = w.Beasts.Kinds.Find(k => Here(k) && !w.IsShy(k.Id)) ?? w.Beasts.Kinds.Find(Here);
                return d == null ? null : T(w.IsShy(d.Id) ? "ui.beast.todo_shy" : "ui.beast.todo." + d.Id);
            }
        }

        // ---- the keeper ----

        string KeeperLine(string id)
        {
            World w = World;
            if (!w.IsKeeper(id)) return null;
            if (w.KeeperEnd != null) return T("talk.beastkeeper.after_stay");
            if (w.Heard.Contains("keeper_owned")) return T("talk.beastkeeper.owned");
            int n = 0;
            foreach (Companion c in w.Companions) if (c.Def.Bond < BondKind.Story) n++;
            if (n == 0 && w.Companions.Count > 0) n = 1;
            return T("talk.beastkeeper.waiting" + (n == 0 ? "" : "_" + Math.Min(3, n)));
        }

        void BeastOptions(string id, List<TalkOption> list)
        {
            World w = World;
            if (w.Beasts == null || topic != null || w.OnRiver || w.IsHeir(id)) return;
            void Do(string text, Func<string> act) { if (list.Count < MaxOptions) list.Add(new TalkOption { Text = text, Pick = () => SetLine(act()) }); }
            void Once(bool when, string flag, string key, string reply) { if (when && !w.Heard.Contains(flag)) Do(T(key), () => { w.Hear(flag); return T(reply); }); }
            if (!w.IsKeeper(id))
            {
                string trade = w.PersonOf(id)?.Def.Trade;
                if (trade == "healer") Once(w.Heard.Contains("keeper_dog"), "keeper_healer", "talk.ask.keeper_healer", "talk.healer.keeper");
                if (trade == "peddler") Once(w.Heard.Contains("keeper_dog"), "keeper_peddler", "talk.ask.keeper_peddler", "talk.peddler.keeper");
                return;
            }
            if (w.CanEndKeeper)
                foreach (string how in new[] { "stay", "rest", "come" })
                    list.Add(new TalkOption { Text = T("talk.ask.keeper_" + how), Pick = () =>
                    {
                        string gift = NameOf(w.Goods.Find(VanDao.Core.World.PrizeOfKeeper(how)));
                        w.EndKeeper(how, KeeperName);
                        Bar.Meet(w);
                        TalkLine = Speak(T("talk.beastkeeper.end_" + how) + "\n\n" + Fill(T("ui.beast.gift"), gift), id);
                        TalkOptions = new List<TalkOption>();
                    } });
            if (w.CanTakeFeed) Do(T("talk.ask.keeper_feed"), () => { w.TakeFeed(); return T("talk.beastkeeper.feed"); });
            Once(w.KeeperEnd == null && w.BeastCluesFound == 3, "keeper_owned", "talk.ask.keeper_owned", "talk.beastkeeper.owns");
            if (w.KeeperEnd == null || w.KeeperEnd == "stay")
                if (w.Beasts.Kinds.Exists(k => k.Bond != BondKind.Story && !k.Roams && w.CompanionOf(k.Id) == null)) Do(T("talk.ask.beast_where"), () =>
                {
                    CompanionDef d = w.TellOfBeast();
                    return T("talk.beastkeeper.where_" + d.Id) + (d.Land == w.Place ? " " + Fill(T("ui.insight.that_way"), T("ui.dir." + w.DirectionTo(w.BeastSpot(d.Land, d.Id)))) : "");
                });
            Once(w.Heard.Contains("beast.clue.bowl") && w.KeeperEnd == null, "keeper_bowl", "talk.ask.keeper_bowl", "talk.beastkeeper.bowl");
            Once(w.Heard.Contains("beast.clue.leash") && w.KeeperEnd == null, "keeper_leash", "talk.ask.keeper_leash", "talk.beastkeeper.leash");
            Once(w.KeeperEnd == null, "keeper_master", "talk.ask.keeper_master", "talk.beastkeeper.master");
            Once(w.KeeperEnd == null, "keeper_dog", "talk.ask.keeper_dog", "talk.beastkeeper.dog");
        }

        /// <summary>For the map: where a young one lives, once it has been seen or somebody has told of it.</summary>
        public IEnumerable<(string name, Vec2 at, bool found)> BeastMarks()
        {
            World w = World;
            if (w.Beasts == null || !w.KnowsLand) yield break;
            Place land = w.Land.Def.Place;
            foreach (CompanionDef k in w.Beasts.Kinds)
                if (k.Bond != BondKind.Story && !k.Roams && k.Land == land && w.CompanionOf(k.Id) == null && (w.HasMet(k.Id) || w.HasHeardOfBeast(k.Id))) yield return (Capital(T("ui.beast.kind." + k.Id)), w.BeastSpot(land, k.Id), w.HasMet(k.Id));
        }
    }
}
