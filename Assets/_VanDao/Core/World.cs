using System;
using System.Collections.Generic;

namespace VanDao.Core
{
    public enum PlayerAction { None, SlashWindup, SlashRecovery, Dash, CastWindup, CastRecovery, TendLamp, Dead, RaiseLamp, ArtWindup, ArtRecovery, Sheathed, Braced }
    public enum DuelistState { Idle, Chase, Search, Telegraph, Recover, Lunge, ToLamp, TendLamp, Peace, Dead, /* of age, long after the peace */ Gone }
    public enum SwordLeg { None, Out, Back }
    public enum Command { None, Slash, Dash, Skill, Tend, Circuit, Core, /* sends whoever walks along */ Beast,
        // the arts, in the order of ArtCatalog.Ids
        HiddenEdge, ShadowSwap, ThreeStars, Water, Lightning, IceMirror, Reverse, SinkMountain, BreakGate, QuakeStep, MendBlood,
        // the spells, two for each element, see World.ElementOf
        Snare, Sapling, Lotus, Crows, Pillar, Weight, Needles, Bell, Tide, Moon
    }

    public enum EventKind
    {
        SlashStarted, SlashReleased, DuelistHit, DuelistDied, DashStarted, PlayerEvaded, PlayerHit, PlayerDied,
        DuelistAlerted, TelegraphStarted, TelegraphLocked, DuelistStruck, StrikeBlockedByColumn, PlayerSlashBlocked,
        CastStarted, CastInterrupted, SwordThrown, SwordTurned, SwordCaught, CommandRefused,
        LampOut, LampTendStarted, LampLit, DuelistLeftForLamp, DuelistBetrayed, DuelistMadePeace, DuelistCaughtBlow,
        LampRaised, ReedsStirred, SisterFled, SisterAnswered, SisterMet,
        WatchStarted, TempleLampGutters, TempleLampOut, TempleLampLit, WatchEnded,
        RedBoatCame, RedBoatGone,
        CircuitTurned, WaveThrown, CoreReleased, CoreGuarded, LenderShielded, GuardStepped,
        StormCame, BoltMarked, BoltLocked, BoltStruck, SparkTaken, TrialEnded,
        ShadeCame, ShadeRaised, ShadeStruck, ShadeHit, ShadeGone,
        LastStood, WardSpent,
        ArtStarted, ArtReleased, ArtLost, ArtLearned, FoeHeld, StarsClosed, StarBroken, LightningFell, IceBroken, BraceHeld,
        WardenSpoke, ThreadCut, ChainWrapped, ChainBroke, GuideLampHit, SealLit,
        PlaceFound, ShadeLost,
        TideTurned, WaterDeep, SweptAway,
        HourTurned, WatchHears, WatchSees, WatchLost, WatchGreets, WatchCaught,
        VeinFelt, EyeFound, GazeEnded, RideBegan, RideEnded,
        FurnaceFound, BrewBegan, GustRose, PillTurned, BrewEnded, PillTaken, PillFaded,
        FerrymanAsks, FerrymanSpoke, BoatSeized, RiverSaved, Murmured, DuelistCalled, LampGutters, DuelistLunged,
        CartMet, CartLeft, CartArrived, CartRobbed, RaidBegan, CrateTaken, CrateFell, CrateLost, RaidEnded, CampFound,
        GreatNear, GreatWarns, GreatTricks, Rustle,
        Surged, MoteTaken, SkyFell, CloudWarns, CloudStruck, KiteFled, KiteCaught, RaceBegan, RingPassed, RaceEnded,
        FeudBegan, ArrayWakes, ArrayEnded, FlagLit, FlagStruck, FlagCut, FlagRaised, FlagRebound, HandsCame, HandStruck,
        SoulLeft, SoulCameHome, SoulDashed, SoulStruck, SoulHurt, SoulCast, ShardTaken, WraithCame, WraithCut, WraithEnters, BodyTaken,
        LostMet, LostFollows, LostPecked, LostFled, LostHome, CrowCame, CrowAims, CrowDives, CrowCut, EchoHeard, EchoLost, ChildFled, MindHeard,
        BorrowerStands, BorrowerTurns, BorrowerWinds, BorrowerStrikes, SeamsOpen, ThreadSevered, ThreadHeld, BorrowerKneels,
        SpellFed, WheelTurned, ElementMet, SpellRipe, SnareSprung, SnareBurned, SaplingBreathed, LotusQuenched, BirdFlew, BirdStruck, PillarRose, PillarFell, BellRang, MoonBroke,
        InsightFound, TranceBegan, TranceLost, InsightWon,
        BeastFound, BeastPerks, BeastStartled, BeastPlays, PebbleThrown, PebbleCaught, PebbleMissed, BeastFled, BeastJoined, BeastSmells, BeastShadow, BeastOrdered, BeastStruck, BeastPoints,
        TameStep, TameSlip, TameCall, TameAnswer, BeastTrusts, BeastShields, BeastMends, KinStormCame, KinBoltAimed, KinBoltTaken, KinBoltHurt, KinStormEnded, SteedMounted, SteedLeft, SteedBurst,
        LessonBegan, LessonEnded, ThrustRaised, ThrustFeigned, ThrustLocked, ThrustLanded,
        NightBegan, NightEnded, ClimberCame, ClimberHit, ClimberSlams, ClimberThrough, StoneWoke, PupilStruck, MountBell,
        LampShaded, LampBared, PostLit, ColdNear, NetherFaint, NamelessNear, NamelessClings, NamelessShaken, NamelessCut, NameRemembered, EscortBegan, EscortEnded, KidHeld, KidFreed, KidRan, KidBack, KidsMissing,
        CritterCurious, CritterFled, CritterHowls, CritterCrouches, CritterHit, CritterDown, RareOmen, RareProud, KeeperPulls, KeeperGrows, SphinxWakes, SphinxNods, SphinxShuts, SphinxGives,
        DreamBegan, DreamRoomOpened, DreamRoomCleared, DreamRoomLost, DreamGift, DreamWoke, ShapeRose, ShapeWinds, ShapeStrikes, ShapeHit, ShapeFell, OrbLoosed, OrbCut, StarWarned, StarFell, ShardCaught, ShardFaded, LampHurt, DoubleCut, RingCut, CrescentCut, EchoStruck, KnotTied, KnotLoosed,
        RoadMet, RoadNoticed, RoadPassed, RoadPlayed, RoadSettled, RoadStumbled, RoadCut, RoadCalled, MoteCame, MoteCut, MoteStruck, BowlsSwapped, BowlLifted, ThreadTied, ThreadLoosed, GraceShielded,
        FoeArt, FoeShotEnded, FoeMarkStruck, FoeShieldHit, FoeShieldBroke, FoeDoubled, FellowNews,
        LieFound, TreadBegan, TreadStep, TreadFault, TreadBroken, TreadBell, TreadRing, TreadRockFell, LandLent, LandRepaid, LandLoosed, LandStruck, LandsMixed, LandCaught, GroundStirs, GroundBreathed, CreditorSettled,
        SteleBegan, SteleCalled, SteleChipped, SteleAnswered, SteleFreed, SteleLost, SteleLeft,
        MarketEntered, MarketLeft, MarketBegan, MarketLot, MarketBid, MarketCall, MarketSold, MarketEnded, StoneChipped, StoneSawn,
        ArenaEntered, ArenaLeft, ArenaDrum, ArenaBlow, ArenaHit, ArenaOut, ArenaTouch, ArenaGust, ArenaOpened, ArenaStands, ArenaDecided, ArenaPaid, ArenaOver,
        FameHeard, FameMurmured, NoticePosted,
        PlayerInjured, HurtOpened, HurtDressed, HurtHealed, BloodDripped, FoeMaimed,
        RodRaised, RodLowered, LineCast, LineDrawn, LineSplashed, FishNibbled, FishBit, FishFled, FishHooked, FishTurned, FishRan,
        HomePlaced, HomeCut, HomeStirred, HomeWatched, HomeKept, HomeHeard, HomeWound
    }

    public readonly struct GameEvent
    {
        public readonly long TimeMs;
        public readonly EventKind Kind;
        public readonly Vec2 Position;
        public readonly int Amount;
        public readonly string Tag;
        public GameEvent(long time, EventKind kind, Vec2 pos, int amount, string tag) { TimeMs = time; Kind = kind; Position = pos; Amount = amount; Tag = tag; }
        public override string ToString() => FormattableString.Invariant($"{TimeMs} {Kind} {Position} {Amount} {Tag}");
    }

    /// <summary>One tick of player intent. Press is an edge: send it once per key press.</summary>
    public struct PlayerInput
    {
        public Vec2 Move;
        public Vec2 AimPoint;
        public Command Press;
        /// <summary>Held down: standing still and drawing qi in.</summary>
        public bool Draw;
    }

    public sealed class Wound
    {
        public string Id, Cause;
        public long TimeMs;
        public int Damage;
    }

    /// <summary>What an NPC believes, with how they learned it. SubjectId is null when they do not know who did it.</summary>
    public sealed class NpcMemory
    {
        public string Id, Kind, SubjectId, ObjectId, Source;
        public long TimeMs;
        public Vec2 Position;
    }

    public sealed class FightResult
    {
        public string Outcome;
        public long TimeMs;
        public int HitsTaken;
    }

    /// <summary>
    /// P0 encounter rules at a fixed tick. The only place that changes health, qi, cooldowns or memories.
    /// Views read state and the event list; they never write back.
    /// </summary>
    public sealed partial class World
    {
        public const int TickMs = 10;
        public const string PlayerId = "char.player";
        public const string DuelistId = "npc.ben_tro.duelist";
        public const string FerrymanId = "npc.ben_tro.luc_nghi";
        const float Dt = TickMs / 1000f;
        const float CatchDistance = 0.35f;

        public readonly CombatTuning Tuning;
        public readonly AbilityDef Skill;

        public long TimeMs { get; internal set; }

        public Vec2 PlayerPos { get; internal set; }
        public Vec2 PlayerFacing { get; internal set; } = new Vec2(1, 0);
        public int PlayerHp { get; internal set; }
        public int QiMilli { get; internal set; }
        public PlayerAction Action { get; private set; }
        public long ActionStartMs { get; private set; }
        public bool PlayerMoving { get; private set; }
        public long HurtUntilMs { get; internal set; }
        public long DashReadyMs { get; internal set; }
        public long SkillReadyMs { get; internal set; }
        public long QiRegenFromMs { get; internal set; }
        public readonly List<Wound> Wounds = new List<Wound>();

        public Vec2 DuelistPos { get; internal set; }
        public Vec2 DuelistFacing { get; internal set; } = new Vec2(-1, 0);
        public int DuelistHp { get; internal set; }
        public DuelistState Duelist { get; internal set; }
        public long DuelistStateMs { get; private set; }
        public bool DuelistLocked { get; private set; }

        public SwordLeg Sword { get; private set; }
        public Vec2 SwordPos { get; private set; }
        public Vec2 SwordDir { get; private set; }

        /// <summary>The lamp the duelist keeps burning for someone who has not come home. See TickDuelist.</summary>
        public bool LampLit { get; internal set; } = true;
        /// <summary>He was cut while his back was turned for the lamp. He will not turn it again, and will not make peace.</summary>
        public bool DuelistBetrayed { get; internal set; }
        /// <summary>At peace he has already caught one blow meant for him or the lamp. The next one lands, and means it.</summary>
        public bool DuelistWarned { get; internal set; }

        public readonly List<NpcMemory> FerrymanMemories = new List<NpcMemory>();
        /// <summary>People of the landing. They watch and get out of the way; the fight runs the same without them.</summary>
        public readonly List<Villager> Villagers = new List<Villager>();
        public FightResult LastFight { get; internal set; }

        /// <summary>Events from the latest Tick only.</summary>
        public readonly List<GameEvent> Events = new List<GameEvent>();

        Vec2 actionDir;
        float swordTravelled;
        bool swordHitThisLeg, swordPutLampOut, swordCaughtByHim;
        Command buffered;
        long bufferedAtMs;
        Vec2 lastKnownPlayer;

        public World(CombatTuning tuning, AbilityDef skill)
        {
            Tuning = tuning;
            Skill = skill;
            PlayerPos = tuning.PlayerSpawn;
            PlayerHp = tuning.PlayerMaxHp;
            QiMilli = tuning.MaxQi * 1000;
            DuelistPos = tuning.DuelistSpawn;
            DuelistHp = tuning.DuelistMaxHp;
        }

        public void Settle(IEnumerable<VillagerDef> people) { foreach (VillagerDef d in people) Villagers.Add(new Villager(d)); }

        public bool PlayerAlive => Action != PlayerAction.Dead;
        public bool DuelistAlive => Duelist < DuelistState.Dead;
        public long ActionElapsedMs => TimeMs - ActionStartMs;
        public long DuelistElapsedMs => TimeMs - DuelistStateMs;
        public bool PlayerInvulnerable => Action == PlayerAction.Dash && ActionElapsedMs >= Tuning.DashSafeFromMs && ActionElapsedMs < Tuning.DashSafeUntilMs || Dreaming && DreamVeiled || Lifted;

        /// <summary>No fight and no unfinished action, so a save holds everything that matters.</summary>
        /// <summary>For automatic runs: what keeps the player from being free, in words of the code.</summary>
        public string RehearseWhyBusy()
        {
            var why = new List<string>();
            void Say(bool when, string what) { if (when) why.Add(what); }
            Say(Rod != null, "rod"); Say(Landed != null, "landed"); Say(HomeWatch != null, "home watch"); Say(Tread != null, "tread"); Say(Reading != null, "reading"); Say(RoadHolds, "road"); Say(SoulOut, "soul out"); Say(Dreaming, "dream"); Say(SetApart, "set apart");
            Say(Trance != null, "trance"); Say(Watching, "watching"); Say(Storming, "storm"); Say(Sparring, "sparring"); Say(Hunted, "hunted"); Say(ArrayOn, "array"); Say(Chased, "chased"); Say(Riding, "riding"); Say(Astride != null, "astride"); Say(OnWild, "on a wild one");
            Say(KinStorm != null, "storm of kin"); Say(RaidOn, "raid"); Say(Lesson != null, "lesson"); Say(NightOn, "night"); Say(Leading, "leading"); Say(Batch != null, "furnace"); Say(Action != PlayerAction.None, "action " + Action); Say(Sword != SwordLeg.None, "sword"); Say(!CanWalk, "cannot walk");
            return why.Count > 0 ? string.Join(", ", why) : IsSafePoint ? "free" : "something else";
        }

        public bool IsSafePoint => Rod == null && Landed == null && HomeWatch == null && Tread == null && Reading == null && !RoadHolds && !SoulOut && !Dreaming && !SetApart && Trance == null && !Watching && !InTrial && !Chased && !Riding && Astride == null && !OnWild && KinStorm == null && !RaidOn && Lesson == null && !NightOn && !Leading && Batch == null && Action == PlayerAction.None && Sword == SwordLeg.None && (!DuelistAlive || Duelist == DuelistState.Idle || Duelist == DuelistState.Peace);

        public bool CanTendLamp => AtLanding && PlayerAlive && !LampLit && Vec2.Distance(PlayerPos, Tuning.Lamp) <= Tuning.LampReach;

        public bool CanTalkToFerryman => TalkPartner == FerrymanId;

        /// <summary>The nearest person who would talk right now, or null. The duelist only does so at peace.</summary>
        public string TalkPartner
        {
            get
            {
                if (!PlayerAlive || !IsSafePoint) return null;
                string who = null;
                float best = Tuning.TalkRange;
                void Try(string id, Vec2 at) { float d = Vec2.Distance(PlayerPos, at); if (d <= best) { best = d; who = id; } }
                if (!InWilds) Try(FerrymanId, FerrymanAt);
                foreach (Villager v in WildFolk) if (IsHere(v)) Try(v.Def.Id, v.Position);
                if (SisterTalks) Try(SisterId, SisterBody.Position);
                foreach (Villager v in TempleFolk) if (IsHere(v)) Try(v.Def.Id, v.Position);
                if (!AtLanding) return who;
                foreach (Villager v in Villagers) Try(v.Def.Id, v.Position);
                if (Duelist == DuelistState.Peace) Try(DuelistId, DuelistPos);
                if (who == null && AcrossTheLine) who = DuelistId;
                return who;
            }
        }

        void Emit(EventKind kind, Vec2 pos, int amount = 0, string tag = "") => Events.Add(new GameEvent(TimeMs, kind, pos, amount, tag));

        public bool LineClear(Vec2 a, Vec2 b)
        {
            foreach (Column c in Columns)
                if (Geometry.DistancePointSegment(c.Position, a, b) < c.Radius) return false;
            return true;
        }

        bool Sees(Vec2 eye, float range, Vec2 target) => Vec2.Distance(eye, target) <= range && LineClear(eye, target);

        public void Tick(PlayerInput input)
        {
            Events.Clear();
            TimeMs += TickMs;
            if (!input.Move.IsFinite) input.Move = Vec2.Zero;
            if (!input.AimPoint.IsFinite) input.AimPoint = PlayerPos + PlayerFacing;

            TickSoul(ref input);
            TickTrance(ref input);
            HoldBack(ref input);
            TickReading(ref input);
            if (AtMarket) { if (input.Press != Command.Dash || SaleOn) input.Press = Command.None; input.Draw = false; } // no hand goes to a blade down there
            HoldBackArena(ref input);
            HoldBackHome(ref input);
            TickTaming(ref input);
            TickBreath(PlayerAlive && input.Draw);
            TickGear();
            if (Batch != null) { TickBrew(input); input = new PlayerInput { AimPoint = InLand ? HerbsOf(Place).Furnace : PlayerPos + PlayerFacing }; } // both hands are busy
            if (Rod != null) { TickAngling(input); input = new PlayerInput { AimPoint = Rod != null ? FloatAt : PlayerPos + PlayerFacing }; } // so are they here
            if (PlayerAlive) TickPlayer(input);
            KeepOutOfPool();
            TickSword();
            if (Way != null) { TickWaves(); TickCharge(); }
            TickArts();
            if (AtLanding)
            {
                TickDock();
                if (DuelistAlive) TickDuelist();
                foreach (Villager v in Villagers) TickVillager(v);
                if (Action != PlayerAction.Dash) Separate();
            }
            TickSister();
            TickTempleFolk();
            TickPupils();
            TickWildFolk();
            TickTide();
            TickTown();
            TickSky();
            TickLand();
            TickVeins();
            TickAlchemy();
            TickHaul();
            TickFeud();
            TickInsight();
            TickCompanions();
            TickMount();
            TickNether();
            TickDream();
            TickMarket();
            TickArena();
            TickHome();
            TickKarma();
            TickTerrain();
            SeeStonecutter();
            SeePool();
            TickFame();
            TickHurts();
            TickWatch();
            TickRiver();
            TickTrial();
        }

        // ---- player ----

        void TickPlayer(PlayerInput input)
        {
            if (input.Press != Command.None) { buffered = input.Press; bufferedAtMs = TimeMs; }
            else if (buffered != Command.None && TimeMs - bufferedAtMs > Tuning.InputBufferMs) buffered = Command.None;
            if (Astride != null && buffered == Command.Dash && !(Riding && AtSky)) SteedBurst(input.Move, (input.AimPoint - PlayerPos).NormalizedOr(PlayerFacing));
            else if (Saddled && buffered != Command.None && buffered != Command.Circuit) StepDown();
            if (Riding && AtSky && buffered == Command.Dash) Surge(input.Move, (input.AimPoint - PlayerPos).NormalizedOr(PlayerFacing));
            else if (Riding && buffered != Command.None && buffered != Command.Circuit && buffered != Command.Dash) { if (OverVoid) Refuse("ride_void"); else Alight(); } // whoever strikes, strikes from the ground

            // Finish the running action first so a buffered command can start on this same tick.
            switch (Action)
            {
                case PlayerAction.SlashWindup when ActionElapsedMs >= SlashWindupMs:
                    ReleaseSlash();
                    Begin(PlayerAction.SlashRecovery);
                    break;
                case PlayerAction.CastWindup when ActionElapsedMs >= Skill.WindupMs:
                    ReleaseSkill();
                    Begin(PlayerAction.CastRecovery);
                    break;
                case PlayerAction.TendLamp when Place == Place.Temple:
                    if (ActionElapsedMs < TendingLampMs) break;
                    Begin(PlayerAction.None);
                    FinishTempleLamp();
                    break;
                case PlayerAction.TendLamp when AtPier:
                    if (ActionElapsedMs < Pier.SealMs) break;
                    Begin(PlayerAction.None);
                    FinishSeal();
                    break;
                case PlayerAction.TendLamp when LampLit:
                    Begin(PlayerAction.None);
                    break;
                case PlayerAction.TendLamp when ActionElapsedMs >= PlayerTendMs:
                    Begin(PlayerAction.None);
                    LightLamp(PlayerId);
                    break;
                case PlayerAction.RaiseLamp when ActionElapsedMs >= Search.RaiseMs:
                    Begin(PlayerAction.None);
                    LampRaised();
                    break;
                case PlayerAction.SlashRecovery when ActionElapsedMs >= SlashRecoveryMs:
                case PlayerAction.CastRecovery when ActionElapsedMs >= Skill.RecoveryMs:
                case PlayerAction.Dash when ActionElapsedMs >= Tuning.DashMs:
                    if (Action == PlayerAction.Dash) dashEndedMs = TimeMs;
                    Begin(PlayerAction.None);
                    break;
            }

            Vec2 move = input.Move.LengthSq > 1f ? input.Move.NormalizedOr(Vec2.Zero) : input.Move;
            Vec2 toAim = input.AimPoint - PlayerPos;
            Vec2 aim = toAim.Length > 0.15f ? toAim.NormalizedOr(PlayerFacing) : PlayerFacing;

            if (Arts != null) RunArt(input, aim);
            bool free = Action == PlayerAction.None;
            bool recovering = Action == PlayerAction.SlashRecovery || Action == PlayerAction.CastRecovery || Action == PlayerAction.TendLamp || Action == PlayerAction.RaiseLamp
                || Action == PlayerAction.ArtRecovery || Action == PlayerAction.Sheathed || Action == PlayerAction.Braced;
            if (Astride != null && move.LengthSq > 0.01f) SteedFacing = move.NormalizedOr(SteedFacing);
            if (buffered == Command.Dash && Astride == null && (free || recovering)) TryDash(move, aim);
            else if (free && buffered == Command.Slash) TrySlash(aim);
            else if (free && buffered == Command.Skill) TrySkill(aim);
            else if (free && buffered == Command.Circuit) TurnCircuit();
            else if (free && buffered == Command.Core) ReleaseCore();
            else if (free && buffered == Command.Beast) OrderAlly();
            else if (free && buffered >= ArtCatalog.First) TryArt(aim);
            else if (free && buffered == Command.Tend)
            {
                buffered = Command.None;
                if (TryTouchSeal() || TryTendTempleLamp()) { }
                else if (CanRaiseLamp) Begin(PlayerAction.RaiseLamp);
                else if (CanTendLamp)
                {
                    PlayerFacing = (Tuning.Lamp - PlayerPos).NormalizedOr(PlayerFacing);
                    Begin(PlayerAction.TendLamp);
                    Emit(EventKind.LampTendStarted, Tuning.Lamp, 0, PlayerId);
                }
            }

            if (Action == PlayerAction.None) PlayerFacing = aim;

            if (Action == PlayerAction.Dash)
            {
                PlayerMoving = true;
                PlayerPos = Resolve(PlayerPos + actionDir * (DashDistance * TickMs / Tuning.DashMs), Tuning.PlayerRadius);
            }
            else if (!TickBurst())
            {
                float factor = Action == PlayerAction.None ? 1f : Action == PlayerAction.TendLamp || Action == PlayerAction.RaiseLamp || Action == PlayerAction.Sheathed || Action == PlayerAction.Braced ? 0f : Action == PlayerAction.ArtWindup ? Casting.MoveFactor : Tuning.SlashMoveFactor;
                if (TimeMs < HurtUntilMs) factor = Math.Min(factor, Tuning.HurtMoveFactor);
                if (Drawing && Action == PlayerAction.None) factor = 0;
                if (Shelled) factor *= Way.ShellSpeed;
                factor *= SpellStride * LandStride;
                PlayerMoving = move.LengthSq > 0.01f && factor > 0;
                Vec2 next = PlayerPos + move * (Tuning.PlayerSpeed * factor * Stride * Dt);
                PlayerPos = Riding ? Above(next) : Resolve(next, Tuning.PlayerRadius);
            }

            if (TimeMs >= QiRegenFromMs) QiMilli = Math.Min(MaxQi * 1000, QiMilli + LessQi(Tuning.QiPerSecond * TickMs));
        }

        void Begin(PlayerAction action) { Action = action; ActionStartMs = TimeMs; }

        void Refuse(string why) { Emit(EventKind.CommandRefused, PlayerPos, 0, why); buffered = Command.None; }

        void TryDash(Vec2 move, Vec2 aim)
        {
            if (TimeMs < DashReadyMs) return; // stays buffered: it may become ready inside the window
            buffered = Command.None;
            actionDir = move.NormalizedOr(aim);
            DashReadyMs = TimeMs + DashCooldownMs;
            Begin(PlayerAction.Dash);
            Emit(EventKind.DashStarted, PlayerPos);
            if (Dreaming) DreamDashed();
        }

        void TrySlash(Vec2 aim)
        {
            if (Sword != SwordLeg.None) { Refuse("sword_away"); return; }
            buffered = Command.None;
            PlayerFacing = aim;
            Begin(PlayerAction.SlashWindup);
            Emit(EventKind.SlashStarted, PlayerPos);
        }

        void TrySkill(Vec2 aim)
        {
            if (Sword != SwordLeg.None) { Refuse("sword_away"); return; }
            if (TimeMs < SkillReadyMs) { Refuse("cooldown"); return; }
            if (!CanPaySkill) { Refuse("no_qi"); return; }
            buffered = Command.None;
            PlayerFacing = aim;
            Begin(PlayerAction.CastWindup);
            Emit(EventKind.CastStarted, PlayerPos);
        }

        void ReleaseSlash()
        {
            Emit(EventKind.SlashReleased, PlayerPos);
            ThrowWave();
            Cut(SlashRange, SlashArc, 0, "slash");
            if (Works.Count > 0) LooseBirds();
        }

        /// <summary>One sweep of the blade, whatever it was drawn from. True when it reached somebody.</summary>
        bool Cut(float range, float arc, int more, string cause)
        {
            if (Dreaming) return CutInDream(range, arc, more);
            bool landed = SweepBlade(range, arc, more, cause);
            CutIce(PlayerPos, PlayerFacing, range, arc, true);
            return landed;
        }

        bool SweepBlade(float range, float arc, int more, string cause)
        {
            CutGuideLamp(range, arc);
            StrikeRunners(at => Geometry.InArc(PlayerPos, PlayerFacing, range, arc, at) && LineClear(PlayerPos, at));
            bool shade = ShadeHere && !GreatUnder && Geometry.InArc(PlayerPos, PlayerFacing, range + FoeGirth, arc, ShadePos) && LineClear(PlayerPos, ShadePos);
            if (shade) { int cut = CutPower() + more; CutLanded(); DamageShade(cut); StrikeSoft(); }
            StrikeImages(at => Geometry.InArc(PlayerPos, PlayerFacing, range + FoeGirth, arc, at) && LineClear(PlayerPos, at));
            bool lamp = AtLanding && LampLit && Geometry.InArc(PlayerPos, PlayerFacing, range, arc, Tuning.Lamp);
            bool him = AtLanding && DuelistAlive && Geometry.InArc(PlayerPos, PlayerFacing, range, arc, DuelistPos);
            if (CatchesBlow(lamp, him && LineClear(PlayerPos, DuelistPos))) return shade;
            if (lamp) PutLampOut("slash");
            if (!him) return shade;
            if (!LineClear(PlayerPos, DuelistPos)) { Emit(EventKind.PlayerSlashBlocked, PlayerPos); return shade; }
            DamageDuelist(CutPower() + more, cause);
            CutLanded();
            return true;
        }

        void ReleaseSkill()
        {
            // Cost and cooldown are paid on release, so an interrupted cast costs only time.
            if (PaysInBlood) PlayerHp -= Fx(Effect.SkillBlood); else QiMilli = Math.Max(0, QiMilli - SkillQi * 1000);
            QiRegenFromMs = TimeMs + Tuning.QiRegenDelayMs;
            SkillReadyMs = TimeMs + Skill.CooldownMs;
            Sword = SwordLeg.Out;
            SwordPos = PlayerPos;
            SwordDir = PlayerFacing;
            swordTravelled = 0;
            swordHitThisLeg = swordPutLampOut = swordCaughtByHim = false;
            Emit(EventKind.SwordThrown, PlayerPos);
        }

        internal void DamagePlayer(int amount, string cause)
        {
            if (Soul == SoulPhase.Cast || Borrower != BorrowerState.None) return; // nobody is in there to be hurt
            if (Astride != null && SteedTakes() || TurtleTakes(cause) || BellTakes(cause)) return;
            bool braced = BracedAgainst(cause);
            amount = braced ? Braced(amount) : Softened(amount);
            if (amount < 0) return;
            amount = Guarded(Toughened(amount, cause));
            PlayerHp = Math.Max(0, PlayerHp - amount);
            if (Dreaming) { } // nothing in there leaves a mark on the body
            else if (InTrial) TrialHits++; // a storm leaves no cuts to show
            else Wounds.Add(new Wound { Id = "wound." + (Wounds.Count + 1), Cause = cause, TimeMs = TimeMs, Damage = amount });
            HurtUntilMs = TimeMs + Tuning.HurtMs;
            if (Soul == SoulPhase.Out || Soul == SoulPhase.Homing) EnterBody("hurt");
            if (Riding && !OverVoid) { string from = Astride == null ? "hit" : "hit_carp"; Alight(); Emit(EventKind.RideEnded, PlayerPos, 0, from); }
            ThrownOff();
            Emit(EventKind.PlayerHit, PlayerPos, amount, cause);
            HurtBy(amount, cause);
            if (Batch != null) EndBrew("chased");
            if (Rod != null) EndAngling("chased");
            bool steady = (braced || Fx(Effect.Poise) > 0) && PlayerHp > 0;
            if (Action == PlayerAction.CastWindup && !steady) Emit(EventKind.CastInterrupted, PlayerPos);
            if ((Action == PlayerAction.ArtWindup || Action == PlayerAction.Sheathed) && !steady) LoseArt();
            if ((Action == PlayerAction.CastWindup || Action == PlayerAction.SlashWindup) && !steady || Action == PlayerAction.TendLamp) Begin(PlayerAction.None);
            if (PlayerHp > 0 || !Dreaming && BeastShields() || OwesAYear() || StandsAgain() || !Dreaming && CastsSoul()) return;
            FallDown();
        }

        void FallDown()
        {
            if (Dreaming) { DreamDown(); return; }
            DressAll();
            if (InTrial) { TrialDown(); return; }
            if (NightOn || mauled && InLand) { LandDown(); return; }
            Begin(PlayerAction.Dead);
            ClearArts();
            PlayerMoving = false;
            Sword = SwordLeg.None;
            LastFight = new FightResult { Outcome = "player_died", TimeMs = TimeMs, HitsTaken = Wounds.Count };
            Emit(EventKind.PlayerDied, PlayerPos);
        }

        // ---- flying sword ----

        void TickSword()
        {
            if (Sword == SwordLeg.None) return;
            float step = Skill.Speed * Dt;
            if (Sword == SwordLeg.Out)
            {
                SwordPos += SwordDir * step;
                swordTravelled += step;
                HitWithSword();
                if (Sword == SwordLeg.None) return; // the blow that ends a sparring calls it home
                if (swordTravelled >= SkillRange - 1e-3f || swordCaughtByHim || SwordBlocked())
                {
                    Sword = SwordLeg.Back;
                    swordHitThisLeg = false;
                    Emit(EventKind.SwordTurned, SwordPos);
                    TouchIce(SwordPos, Skill.Radius, true);
                }
                return;
            }
            // The way back homes on the player and ignores columns: where you stand decides what it cuts.
            Vec2 to = PlayerPos - SwordPos;
            SwordDir = to.NormalizedOr(SwordDir);
            SwordPos += SwordDir * Math.Min(step, to.Length);
            HitWithSword();
            if (Sword == SwordLeg.None) return; // the blow that ends a sparring calls it home
            if (Vec2.Distance(SwordPos, PlayerPos) <= CatchDistance)
            {
                Sword = SwordLeg.None;
                Emit(EventKind.SwordCaught, PlayerPos);
            }
        }

        bool SwordBlocked()
        {
            if (SwordPos.X < 0 || SwordPos.X > Floor.X || SwordPos.Y < 0 || SwordPos.Y > (InLand ? Floor.Y : Tuning.Height)) return true;
            foreach (Column c in Columns)
                if (Vec2.Distance(SwordPos, c.Position) < c.Radius + Skill.Radius) return true;
            return false;
        }

        void HitWithSword()
        {
            TouchGuideLamp(SwordPos, Skill.Radius);
            StrikeRunners(at => Vec2.Distance(SwordPos, at) <= Skill.Radius + Tuning.DuelistRadius);
            StrikeImages(at => Vec2.Distance(SwordPos, at) <= Skill.Radius + Tuning.DuelistRadius);
            if (ShadeHere && !GreatUnder && !swordHitThisLeg && Vec2.Distance(SwordPos, ShadePos) <= Skill.Radius + Tuning.DuelistRadius + FoeGirth) { swordHitThisLeg = true; DamageShade(Sword == SwordLeg.Out ? Skill.DamagePerLeg : SkillBackDamage); }
            if (swordCaughtByHim || !AtLanding) return;
            bool lamp = LampLit && Vec2.Distance(SwordPos, Tuning.Lamp) <= Skill.Radius + Tuning.LampHitRadius;
            bool him = DuelistAlive && Vec2.Distance(SwordPos, DuelistPos) <= Skill.Radius + Tuning.DuelistRadius;
            if (CatchesBlow(lamp, him)) { swordCaughtByHim = true; return; }
            if (lamp)
            {
                swordPutLampOut = true;
                PutLampOut("returning_wind");
            }
            if (swordHitThisLeg || !him) return;
            swordHitThisLeg = true;
            DamageDuelist(Sword == SwordLeg.Out ? Skill.DamagePerLeg : SkillBackDamage, Sword == SwordLeg.Out ? "returning_wind.out" : "returning_wind.back");
        }

        // ---- duelist ----

        void SetDuelist(DuelistState s)
        {
            if (Duelist == DuelistState.Peace) LastFight = null; // whatever comes next, the fight is not settled any more
            if (s == DuelistState.Chase && Storied && !HasFought && AtLanding)
            {
                HasFought = true;
                if (Duelist == DuelistState.Idle) Emit(EventKind.DuelistCalled, DuelistPos, 0, HoldTemper < 0 ? "lied" : DuelistHp < Tuning.DuelistMaxHp ? "struck" : HoldTemper > 0 ? "sorry" : "cross");
            }
            Duelist = s;
            DuelistStateMs = TimeMs;
            DuelistLocked = false;
        }

        /// <summary>A stray swing right after the truce should not restart the fight, so he turns the first one aside.</summary>
        bool CatchesBlow(bool atLamp, bool atHim)
        {
            if (Duelist != DuelistState.Peace || DuelistWarned) return false;
            if (!atHim && !(atLamp && Vec2.Distance(DuelistPos, Tuning.Lamp) <= Tuning.DuelistRange)) return false;
            DuelistWarned = true;
            Emit(EventKind.DuelistCaughtBlow, DuelistPos);
            return true;
        }

        void DamageDuelist(int amount, string cause)
        {
            amount = Burdened(amount, DuelistPos);
            DuelistHp = Math.Max(KeepsStanding ? 1 : 0, DuelistHp - amount);
            Emit(EventKind.DuelistHit, DuelistPos, amount, cause);
            if (cause != "core") GainCharge(1);
            // The throw that put the lamp out was already in the air when he turned, so it is not a stab in the back.
            bool unready = Duelist == DuelistState.ToLamp || Duelist == DuelistState.TendLamp || Duelist == DuelistState.Peace;
            if (unready && !JustTurned && !(swordPutLampOut && Sword != SwordLeg.None))
            {
                DuelistBetrayed = true;
                Emit(EventKind.DuelistBetrayed, DuelistPos);
                Witnessed("saw_struck_unready", DuelistPos);
                lastKnownPlayer = PlayerPos;
                SetDuelist(DuelistState.Chase);
            }
            if (DuelistHp == 0)
            {
                SetDuelist(DuelistState.Dead);
                LastFight = new FightResult { Outcome = "player_won", TimeMs = TimeMs, HitsTaken = Wounds.Count };
                Emit(EventKind.DuelistDied, DuelistPos);
                Witnessed("saw_kill", DuelistPos, true);
            }
            else if (Duelist == DuelistState.Idle || Duelist == DuelistState.Search)
            {
                // Being cut tells him where the blow came from, not where the player is hiding afterwards.
                lastKnownPlayer = PlayerPos;
                SetDuelist(DuelistState.Chase);
                Emit(EventKind.DuelistAlerted, DuelistPos, 0, "hurt");
            }
            CallTheWind();
        }

        void TickDuelist()
        {
            bool sees = PlayerAlive && Sees(DuelistPos, DuelistSight, PlayerPos);
            if (sees) lastKnownPlayer = PlayerPos;
            Vec2 toPlayer = lastKnownPlayer - DuelistPos;

            // What he protects is also his weakness: he drops the fight to save the light, once a blow in progress is over.
            bool canLeave = Duelist == DuelistState.Idle || Duelist == DuelistState.Search || Duelist == DuelistState.Chase || Duelist == DuelistState.Peace;
            if (canLeave && !LampLit && !DuelistBetrayed && (LampBlownOut || Sees(DuelistPos, Tuning.DuelistSight, Tuning.Lamp)))
            {
                SetDuelist(DuelistState.ToLamp);
                Emit(EventKind.DuelistLeftForLamp, DuelistPos);
            }

            switch (Duelist)
            {
                case DuelistState.ToLamp:
                    if (LampLit) SetDuelist(DuelistState.Chase);
                    else if (Vec2.Distance(DuelistPos, Tuning.Lamp) <= 0.8f)
                    {
                        // If the player is already lighting it he only watches; both hands on one lamp gains nothing.
                        DuelistFacing = (Tuning.Lamp - DuelistPos).NormalizedOr(DuelistFacing);
                        if (Action != PlayerAction.TendLamp) { SetDuelist(DuelistState.TendLamp); Emit(EventKind.LampTendStarted, Tuning.Lamp, 0, DuelistId); }
                    }
                    else WalkTo(Tuning.Lamp);
                    break;
                case DuelistState.TendLamp:
                    if (DuelistElapsedMs >= DuelistTendMs) LightLamp(DuelistId);
                    break;
                case DuelistState.Peace:
                    // Goes to stand by the light, but never shoves the player out of the way for it.
                    if (Vec2.Distance(DuelistPos, Tuning.Lamp) > 1.1f && Vec2.Distance(DuelistPos, PlayerPos) > Tuning.PlayerRadius + Tuning.DuelistRadius + 0.05f) WalkTo(Tuning.Lamp);
                    else DuelistFacing = (Tuning.Lamp - DuelistPos).NormalizedOr(DuelistFacing);
                    break;
                case DuelistState.Idle:
                case DuelistState.Search:
                    if (HoldsDock) { HoldTheLine(sees); break; }
                    if (sees) { SetDuelist(DuelistState.Chase); Emit(EventKind.DuelistAlerted, DuelistPos, 0, "saw"); }
                    else if (Duelist == DuelistState.Search && DuelistElapsedMs > 1500 && WalkTo(Tuning.DuelistSpawn)) SetDuelist(DuelistState.Idle);
                    break;
                case DuelistState.Chase:
                    if (sees && toPlayer.Length <= Tuning.DuelistStartRange)
                    {
                        DuelistFacing = toPlayer.NormalizedOr(DuelistFacing);
                        Raise(DuelistMove.Cut);
                    }
                    else if (sees && CanLunge(toPlayer.Length))
                    {
                        DuelistFacing = toPlayer.NormalizedOr(DuelistFacing);
                        Raise(DuelistMove.Lunge);
                    }
                    else if (WalkTo(lastKnownPlayer) && !sees) SetDuelist(DuelistState.Search);
                    break;
                case DuelistState.Telegraph:
                    if (!DuelistLocked && DuelistElapsedMs >= DuelistTelegraphMs - Tuning.LockMs)
                    {
                        DuelistLocked = true;
                        Emit(EventKind.TelegraphLocked, DuelistPos);
                    }
                    if (!DuelistLocked && sees) DuelistFacing = toPlayer.NormalizedOr(DuelistFacing);
                    else if (!DuelistLocked && HisMove == DuelistMove.Lunge) DuelistFacing = (PlayerPos - DuelistPos).NormalizedOr(DuelistFacing); // he does not see the post, he sees somebody hide
                    if (DuelistElapsedMs < DuelistTelegraphMs) break;
                    if (HisMove == DuelistMove.Lunge) { StartLunge(); break; }
                    { DuelistStrike(); CutIce(DuelistPos, DuelistFacing, Tuning.DuelistRange, Tuning.DuelistArc, false); SetDuelist(DuelistState.Recover); }
                    break;
                case DuelistState.Lunge:
                    TickLunge();
                    break;
                case DuelistState.Recover:
                    if (FollowsUp(sees)) break;
                    if (DuelistElapsedMs >= Tuning.DuelistRecoveryMs && !FoeHeld) SetDuelist(PlayerAlive ? DuelistState.Chase : DuelistState.Search);
                    break;
            }
        }

        void PutLampOut(string cause)
        {
            LampLit = false;
            Emit(EventKind.LampOut, Tuning.Lamp, 0, cause);
        }

        void LightLamp(string who)
        {
            LampLit = true;
            LampBlownOut = false;
            Emit(EventKind.LampLit, Tuning.Lamp, 0, who);
            if (!DuelistAlive) return;
            if (who == DuelistId) { lastKnownPlayer = PlayerPos; SetDuelist(DuelistState.Chase); return; }
            // He only gives up the fight for a kindness he saw, and never after being cut from behind.
            if (DuelistBetrayed || !Sees(DuelistPos, Tuning.DuelistSight, PlayerPos)) return;
            SetDuelist(DuelistState.Peace);
            LastFight = new FightResult { Outcome = "made_peace", TimeMs = TimeMs, HitsTaken = Wounds.Count };
            Emit(EventKind.DuelistMadePeace, DuelistPos);
            Witnessed("saw_peace", Tuning.Lamp);
        }

        bool WalkTo(Vec2 goal)
        {
            float step = Tuning.DuelistSpeed * Dt;
            if (Vec2.Distance(goal, DuelistPos) <= Math.Max(step, 0.1f)) return true;
            Vec2 facing = DuelistFacing;
            DuelistPos = FoeStep(DuelistPos, goal, step, Tuning.DuelistRadius, ref facing);
            DuelistFacing = facing;
            return false;
        }

        Vec2 StepTowards(Vec2 from, Vec2 goal, float step, float radius, ref Vec2 facing)
        {
            facing = (goal - from).NormalizedOr(facing);
            Vec2 next = Resolve(from + facing * step, radius);
            // Walking straight at a column: go around the side instead of pushing against it.
            return Vec2.Distance(from, next) < step * 0.3f ? Resolve(from + new Vec2(-facing.Y, facing.X) * step, radius) : next;
        }

        void DuelistStrike()
        {
            Emit(EventKind.DuelistStruck, DuelistPos);
            if (!PlayerAlive || !Geometry.InArc(DuelistPos, DuelistFacing, Tuning.DuelistRange, Tuning.DuelistArc, PlayerPos)) return;
            if (!LineClear(DuelistPos, PlayerPos)) { Emit(EventKind.StrikeBlockedByColumn, PlayerPos); return; }
            if (PlayerInvulnerable) { Evaded(); return; }
            DamagePlayer(Tuning.DuelistDamage, "duelist.slash");
        }

        // ---- the people around ----

        /// <summary>Steps aside when blades are out and goes back to work when they are down.</summary>
        void TickVillager(Villager v)
        {
            bool fighting = DuelistAlive && Duelist != DuelistState.Idle && Duelist != DuelistState.Peace;
            Vec2 to = (fighting ? v.Def.Shelter : v.Def.Work) - v.Position;
            float step = v.Def.Speed * Dt;
            v.Moving = to.Length > step;
            if (v.Moving)
            {
                v.Facing = to.NormalizedOr(v.Facing);
                v.Position += v.Facing * step;
                return;
            }
            v.Position += to;
            // Peace lasts, so whoever hid from the fight still finds the two of them at the lamp on coming back.
            if (Duelist == DuelistState.Peace) Notice("saw_peace", Tuning.Lamp, v.Position, v.Def.Sight, 0, v.Memories, "memory." + v.Def.Id + ".");
            Vec2 toPlayer = PlayerPos - v.Position;
            v.Facing = fighting ? (DuelistPos - v.Position).NormalizedOr(v.Facing) : toPlayer.Length <= Tuning.TalkRange ? toPlayer.NormalizedOr(v.Facing) : new Vec2(0, -1);
        }

        /// <summary>Everybody judges from where they stand. A loud thing can also be heard, and then nobody knows who did it.</summary>
        void Witnessed(string kind, Vec2 where, bool loud = false)
        {
            Notice(kind, where, Tuning.FerrymanSpot, Tuning.FerrymanSight, loud ? Tuning.FerrymanHearing : 0, FerrymanMemories, "memory.");
            foreach (Villager v in Villagers) Notice(kind, where, v.Position, v.Def.Sight, loud ? v.Def.Hearing : 0, v.Memories, "memory." + v.Def.Id + ".");
            if (Sister == SisterState.Home) Notice(kind, where, SisterBody.Position, SisterBody.Def.Sight, loud ? SisterBody.Def.Hearing : 0, SisterBody.Memories, "memory." + SisterId + ".");
        }

        /// <summary>Seeing takes a clear line to both men. The same thing twice is still one memory.</summary>
        void Notice(string kind, Vec2 where, Vec2 eye, float sight, float hearing, List<NpcMemory> memories, string idPrefix)
        {
            if (memories.Exists(m => m.Kind == kind)) return;
            bool saw = Sees(eye, sight, DuelistPos) && Sees(eye, sight, PlayerPos);
            if (!saw && Vec2.Distance(eye, DuelistPos) > hearing) return;
            memories.Add(new NpcMemory
            {
                Id = idPrefix + (memories.Count + 1), Kind = saw ? kind : "heard_fight", SubjectId = saw ? PlayerId : null, ObjectId = saw ? DuelistId : null,
                Source = saw ? "saw" : "heard", TimeMs = TimeMs, Position = where
            });
        }

        // ---- movement ----

        Vec2 Resolve(Vec2 p, float radius)
        {
            Vec2 floor = Floor;
            for (int pass = 0; pass < 3; pass++)
            {
                p = OnRiver ? new Vec2(Math.Max(Opening.DeckMin.X, Math.Min(Opening.DeckMax.X, p.X)), Math.Max(Opening.DeckMin.Y, Math.Min(Opening.DeckMax.Y, p.Y)))
                    : new Vec2(Math.Max(radius, Math.Min(floor.X - radius, p.X)), Math.Max(radius, Math.Min(floor.Y - radius, p.Y)));
                foreach (Column c in Columns)
                {
                    Vec2 d = p - c.Position;
                    float need = c.Radius + radius;
                    if (d.Length < need) p = c.Position + d.NormalizedOr(new Vec2(1, 0)) * need;
                }
                if (AtSky) p = LandMap.Sky.Keep(p, radius);
            }
            return p;
        }

        void Separate()
        {
            if (!PlayerAlive || !DuelistAlive) return;
            Vec2 d = PlayerPos - DuelistPos;
            float need = Tuning.PlayerRadius + Tuning.DuelistRadius;
            if (d.Length >= need) return;
            Vec2 dir = d.NormalizedOr(new Vec2(1, 0));
            PlayerPos = Resolve(DuelistPos + dir * need, Tuning.PlayerRadius);
        }
    }
}
