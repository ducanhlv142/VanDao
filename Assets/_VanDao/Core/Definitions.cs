using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    public sealed class Column
    {
        public Vec2 Position;
        public float Radius;
    }

    /// <summary>All P0 numbers. Durations are multiples of World.TickMs so no timing gets rounded.</summary>
    public sealed class CombatTuning
    {
        public float Width, Height, WaterEdgeY;
        public readonly List<Column> Columns = new List<Column>();
        public Vec2 PlayerSpawn, DuelistSpawn, FerrymanSpot;

        public int PlayerMaxHp, InputBufferMs, HurtMs, MaxQi, QiPerSecond, QiRegenDelayMs;
        public float PlayerSpeed, PlayerRadius, HurtMoveFactor;
        public int SlashWindupMs, SlashRecoveryMs, SlashDamage;
        public float SlashArc, SlashRange, SlashMoveFactor;
        public float DashDistance;
        public int DashMs, DashSafeFromMs, DashSafeUntilMs, DashCooldownMs;

        public int DuelistMaxHp, TelegraphMs, LockMs, DuelistRecoveryMs, DuelistDamage;
        public float DuelistSpeed, DuelistRadius, DuelistSight, DuelistStartRange, DuelistArc, DuelistRange;

        public Vec2 Lamp;
        public float LampHitRadius, LampReach;
        public int PlayerTendMs, DuelistTendMs;

        public float FerrymanSight, FerrymanHearing, TalkRange;

        static int Ms(JsonObject o, string key, int min, int max)
        {
            int v = o.Int(key, min, max);
            if (v % World.TickMs != 0) throw new DataException(o.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms");
            return v;
        }

        Vec2 Spot(JsonObject arena, string key)
        {
            JsonObject o = arena.Object(key);
            var v = new Vec2(o.Float("x", 0, Width), o.Float("y", 0, WaterEdgeY));
            o.Done();
            foreach (Column c in Columns)
                if (Vec2.Distance(v, c.Position) < c.Radius + 0.5f) throw new DataException(o.Where + ": overlaps a column");
            return v;
        }

        public static CombatTuning Parse(string json)
        {
            var t = new CombatTuning();
            var root = new JsonObject(Json.Parse(json), "combat");
            root.Int("version", 1, 1);

            JsonObject a = root.Object("arena");
            t.Width = a.Float("width", 4, 200);
            t.Height = a.Float("height", 4, 200);
            t.WaterEdgeY = a.Float("waterEdgeY", 2, t.Height);
            int n = 0;
            foreach (object raw in a.List("columns"))
            {
                var c = new JsonObject(raw, "combat.arena.columns[" + n++ + "]");
                t.Columns.Add(new Column { Position = new Vec2(c.Float("x", 0, t.Width), c.Float("y", 0, t.Height)), Radius = c.Float("radius", 0.2f, 5) });
                c.Done();
            }
            t.PlayerSpawn = t.Spot(a, "playerSpawn");
            t.DuelistSpawn = t.Spot(a, "duelistSpawn");
            t.FerrymanSpot = t.Spot(a, "ferrymanSpot");
            a.Done();

            JsonObject p = root.Object("player");
            t.PlayerMaxHp = p.Int("maxHp", 1, 1000000);
            t.PlayerSpeed = p.Float("speed", 0.1f, 15);
            t.PlayerRadius = p.Float("radius", 0.1f, 2);
            t.InputBufferMs = Ms(p, "inputBufferMs", 0, 1000);
            t.HurtMs = Ms(p, "hurtMs", 0, 2000);
            t.HurtMoveFactor = p.Float("hurtMoveFactor", 0, 1);
            t.MaxQi = p.Int("maxQi", 0, 1000000);
            t.QiPerSecond = p.Int("qiPerSecond", 0, 10000);
            t.QiRegenDelayMs = Ms(p, "qiRegenDelayMs", 0, 60000);
            JsonObject s = p.Object("slash");
            t.SlashWindupMs = Ms(s, "windupMs", 0, 5000);
            t.SlashRecoveryMs = Ms(s, "recoveryMs", 0, 5000);
            t.SlashArc = s.Float("arcDegrees", 1, 360);
            t.SlashRange = s.Float("range", 0.1f, 20);
            t.SlashDamage = s.Int("damage", 0, 1000000);
            t.SlashMoveFactor = s.Float("moveFactor", 0, 1);
            s.Done();
            JsonObject d = p.Object("dash");
            t.DashDistance = d.Float("distance", 0, 20);
            t.DashMs = Ms(d, "durationMs", 10, 5000);
            t.DashSafeFromMs = Ms(d, "safeFromMs", 0, t.DashMs);
            t.DashSafeUntilMs = Ms(d, "safeUntilMs", t.DashSafeFromMs, t.DashMs);
            t.DashCooldownMs = Ms(d, "cooldownMs", 0, 60000);
            d.Done();
            p.Done();

            JsonObject e = root.Object("duelist");
            t.DuelistMaxHp = e.Int("maxHp", 1, 1000000);
            t.DuelistSpeed = e.Float("speed", 0, 15);
            t.DuelistRadius = e.Float("radius", 0.1f, 2);
            t.DuelistSight = e.Float("sightRange", 0, 100);
            t.DuelistStartRange = e.Float("startAttackRange", 0.1f, 20);
            t.TelegraphMs = Ms(e, "telegraphMs", 100, 10000);
            t.LockMs = Ms(e, "lockMs", 0, t.TelegraphMs);
            t.DuelistRecoveryMs = Ms(e, "recoveryMs", 0, 10000);
            t.DuelistArc = e.Float("arcDegrees", 1, 360);
            t.DuelistRange = e.Float("range", 0.1f, 20);
            t.DuelistDamage = e.Int("damage", 0, 1000000);
            e.Done();

            JsonObject l = root.Object("lamp");
            t.Lamp = new Vec2(l.Float("x", 0, t.Width), l.Float("y", 0, t.WaterEdgeY));
            t.LampHitRadius = l.Float("hitRadius", 0.05f, 2);
            t.LampReach = l.Float("reach", 0.8f, 5);
            t.PlayerTendMs = Ms(l, "playerTendMs", 10, 60000);
            t.DuelistTendMs = Ms(l, "duelistTendMs", 10, 60000);
            l.Done();

            JsonObject f = root.Object("ferryman");
            t.FerrymanSight = f.Float("sightRange", 0, 100);
            t.FerrymanHearing = f.Float("hearingRange", 0, 100);
            t.TalkRange = f.Float("talkRange", 0.1f, 10);
            f.Done();
            root.Done();
            return t;
        }
    }

    public sealed class AbilityDef
    {
        public string Id, NameKey, PresentationId;
        public int QiCost, WindupMs, RecoveryMs, CooldownMs, DamagePerLeg;
        public float Range, Speed, Radius;

        public static Dictionary<string, AbilityDef> ParseAll(string json)
        {
            var result = new Dictionary<string, AbilityDef>();
            var root = new JsonObject(Json.Parse(json), "abilities");
            int n = 0;
            foreach (object raw in root.List("abilities"))
            {
                var o = new JsonObject(raw, "abilities[" + n++ + "]");
                var a = new AbilityDef { Id = o.String("id"), NameKey = o.String("nameKey"), PresentationId = o.String("presentationId") };
                o.Int("version", 1, 1);
                JsonObject cost = o.Object("cost");
                if (cost.String("resource") != "qi") throw new DataException(cost.Where + ".resource: only 'qi' exists");
                a.QiCost = cost.Int("amount", 0, 1000000);
                cost.Done();
                JsonObject time = o.Object("timingMs");
                a.WindupMs = Tick(time, "windup");
                a.RecoveryMs = Tick(time, "recovery");
                a.CooldownMs = Tick(time, "cooldown");
                time.Done();
                JsonObject del = o.Object("delivery");
                if (del.String("type") != "out_and_back") throw new DataException(del.Where + ".type: only 'out_and_back' exists");
                a.Range = del.Float("rangeUnits", 0.1f, 50);
                a.Speed = del.Float("speedUnitsPerSec", 1, 25);
                a.Radius = del.Float("radiusUnits", 0.05f, 5);
                del.Done();
                JsonObject hit = o.Object("hitRule");
                hit.Int("maxPerTargetPerLeg", 1, 1);
                hit.Int("maxLegs", 2, 2);
                a.DamagePerLeg = hit.Int("damagePerLeg", 0, 1000000);
                hit.Done();
                o.List("counterplay");
                o.Done();
                if (result.ContainsKey(a.Id)) throw new DataException(o.Where + ".id: duplicate " + a.Id);
                result[a.Id] = a;
            }
            foreach (string key in new[] { "arts", "lessons", "elements" }) if (root.Has(key)) root.Ignore(key); // see ArtCatalog
            root.Done();
            return result;
        }

        static int Tick(JsonObject o, string key)
        {
            int v = o.Int(key, 0, 600000);
            if (v % World.TickMs != 0) throw new DataException(o.Where + "." + key + ": must be a multiple of " + World.TickMs + " ms");
            return v;
        }
    }

    public sealed class SkillSkin
    {
        public string Id, AbilityId, TrailId, ImpactId, AccentAudioId, UnlockId;
    }

    public sealed class AppearancePart
    {
        public string Id, Slot, RigId, NameKey, Status;
    }

    /// <summary>What the character looks like. Nothing in World can see this type.</summary>
    public sealed class AppearanceRecipe
    {
        public string SexId = "sex.male", FaceId = "face.calm", SkinId = "skin_tone.ivory", BuildId = "build.even";
        public string OuterId = "outer.ferry_short";
        public string HairId = "hair.loose_long";
        public string ReturningWindSkinId = "skin.returning_wind.ink_tide";
        /// <summary>The chosen coat covers the robe that is worn; what is on the head stays out of sight. Neither changes what the gear does or who knows it.</summary>
        public bool CoversRobe, HidesHead;
        public string this[string slot]
        {
            get => slot == "sex" ? SexId : slot == "face" ? FaceId : slot == "skin" ? SkinId : slot == "build" ? BuildId : slot == "outer" ? OuterId : slot == "hair" ? HairId : throw new ArgumentException("no such slot: " + slot);
            set
            {
                switch (slot)
                {
                    case "sex": SexId = value; break;
                    case "face": FaceId = value; break;
                    case "skin": SkinId = value; break;
                    case "build": BuildId = value; break;
                    case "outer": OuterId = value; break;
                    case "hair": HairId = value; break;
                    default: throw new ArgumentException("no such slot: " + slot);
                }
            }
        }
        public AppearanceRecipe Clone() => (AppearanceRecipe)MemberwiseClone();
    }

    /// <summary>Appearance data only. The reader has no gameplay fields, and any extra field is an error.</summary>
    public sealed class CosmeticCatalog
    {
        public readonly List<SkillSkin> Skins = new List<SkillSkin>();
        public readonly List<AppearancePart> Parts = new List<AppearancePart>();
        /// <summary>Everything a person can choose about a body, in the order it is asked.</summary>
        public static readonly string[] Slots = { "sex", "face", "skin", "hair", "build", "outer" };

        public static CosmeticCatalog Parse(string json, IDictionary<string, AbilityDef> abilities)
        {
            var cat = new CosmeticCatalog();
            var ids = new HashSet<string>();
            var root = new JsonObject(Json.Parse(json), "cosmetics");
            int n = 0;
            foreach (object raw in root.List("skillSkins"))
            {
                var o = new JsonObject(raw, "cosmetics.skillSkins[" + n++ + "]");
                var s = new SkillSkin
                {
                    Id = o.String("id"), AbilityId = o.String("abilityId"), TrailId = o.String("trailId"),
                    ImpactId = o.String("impactId"), AccentAudioId = o.String("accentAudioId"), UnlockId = o.String("unlockId")
                };
                o.Done();
                if (!ids.Add(s.Id)) throw new DataException(o.Where + ".id: duplicate " + s.Id);
                if (!abilities.ContainsKey(s.AbilityId)) throw new DataException(o.Where + ".abilityId: unknown ability " + s.AbilityId);
                cat.Skins.Add(s);
            }
            n = 0;
            foreach (object raw in root.List("parts"))
            {
                var o = new JsonObject(raw, "cosmetics.parts[" + n++ + "]");
                var p = new AppearancePart { Id = o.String("id"), Slot = o.String("slot"), RigId = o.String("rigId"), NameKey = o.String("nameKey"), Status = o.String("status") };
                o.Done();
                if (!ids.Add(p.Id)) throw new DataException(o.Where + ".id: duplicate " + p.Id);
                if (Array.IndexOf(Slots, p.Slot) < 0) throw new DataException(o.Where + ".slot: unknown slot " + p.Slot);
                if (p.RigId != "rig.human.base") throw new DataException(o.Where + ".rigId: unknown rig " + p.RigId);
                cat.Parts.Add(p);
            }
            root.Done();
            foreach (string slot in Slots)
                if (!cat.Parts.Exists(p => p.Slot == slot)) throw new DataException("cosmetics.parts: slot " + slot + " is empty");
            return cat;
        }

        /// <summary>Unknown ids keep their value in the save and only draw as the first part of the slot.</summary>
        public string ResolvePart(string slot, string id) => (Parts.Find(p => p.Slot == slot && p.Id == id) ?? Parts.Find(p => p.Slot == slot)).Id;

        public string NextPart(string slot, string id, int step = 1)
        {
            List<AppearancePart> all = Parts.FindAll(p => p.Slot == slot);
            return all[(all.FindIndex(p => p.Id == ResolvePart(slot, id)) + step + all.Count) % all.Count].Id;
        }

        public string NextSkin(string id) => Skins[(Skins.FindIndex(s => s.Id == id) + 1) % Skins.Count].Id;
    }
}
