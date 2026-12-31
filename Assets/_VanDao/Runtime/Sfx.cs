using System;
using System.Collections.Generic;
using UnityEngine;
using VanDao.Core;

namespace VanDao
{
    /// <summary>Placeholder sounds, synthesised at start so no recording has to be licensed. Follows world events, never drives them.</summary>
    public sealed class Sfx : MonoBehaviour
    {
        const int Rate = 32000;
        const float Tau = Mathf.PI * 2;

        sealed class Sound { public AudioClip Clip; public float Volume; }
        readonly Dictionary<string, Sound> sounds = new Dictionary<string, Sound>();
        readonly AudioSource[] voices = new AudioSource[12];
        AudioSource rain, river;
        System.Random noise = new System.Random(3);
        GameFlow flow;
        int next;

        float White() => (float)noise.NextDouble() * 2 - 1;

        /// <summary>State variable filter: band is the ringing middle, low is what lies under it.</summary>
        struct Filter
        {
            public float Low, Band;
            public void Run(float x, float hz, float damp)
            {
                float f = 2 * Mathf.Sin(Mathf.PI * Mathf.Min(hz, Rate / 6f) / Rate);
                Low += f * Band;
                Band += f * (x - Low - damp * Band);
            }
        }

        void Make(string id, float seconds, float volume, Func<float, float> wave)
        {
            var data = new float[(int)(seconds * Rate)];
            float peak = 1e-4f;
            for (int i = 0; i < data.Length; i++) { data[i] = wave(i / (float)Rate); peak = Mathf.Max(peak, Mathf.Abs(data[i])); }
            int fade = Rate / 200;
            for (int i = 0; i < data.Length; i++) data[i] *= 0.9f / peak * Mathf.Min(1, (data.Length - i) / (float)fade);
            AudioClip clip = AudioClip.Create(id, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            sounds[id] = new Sound { Clip = clip, Volume = volume };
        }

        static float Decay(float t, float seconds) => t < 0 ? 0 : Mathf.Exp(-t / seconds);
        static float Swell(float t, float length) => t < 0 || t > length ? 0 : Mathf.Sin(Mathf.PI * t / length);

        void Whoosh(string id, float length, float from, float to, float volume)
        {
            var f = new Filter();
            Make(id, length, volume, t => { f.Run(White(), Mathf.Lerp(from, to, t / length), 0.5f); return f.Band * Mathf.Pow(Swell(t, length), 1.5f); });
        }

        void Knock(string id, float hz, float body, float volume)
        {
            var f = new Filter();
            Make(id, 0.3f, volume, t => { f.Run(White(), hz * 6, 0.8f); return Mathf.Sin(Tau * hz * t) * Decay(t, body) + 0.6f * Mathf.Sin(Tau * hz * 1.62f * t) * Decay(t, body * 0.6f) + f.Band * Decay(t, 0.012f); });
        }

        void Ring(string id, float hz, float length, float volume)
        {
            Make(id, length, volume, t => Mathf.Sin(Tau * hz * t) * Decay(t, length * 0.3f) + 0.6f * Mathf.Sin(Tau * hz * 1.52f * t) * Decay(t, length * 0.22f) + 0.35f * Mathf.Sin(Tau * hz * 2.77f * t) * Decay(t, length * 0.12f));
        }

        /// <summary>Plucked strings, one after another.</summary>
        void Pluck(string id, float gap, float volume, params float[] notes)
        {
            var strings = new List<float[]>();
            foreach (float hz in notes) { var s = new float[(int)(Rate / hz)]; for (int i = 0; i < s.Length; i++) s[i] = White(); strings.Add(s); }
            Make(id, gap * notes.Length + 1.3f, volume, t =>
            {
                float sum = 0;
                for (int n = 0; n < notes.Length; n++)
                {
                    int i = (int)((t - n * gap) * Rate);
                    if (i < 0) continue;
                    float[] s = strings[n];
                    int a = i % s.Length, b = (i + 1) % s.Length;
                    sum += s[a];
                    s[a] = (s[a] + s[b]) * 0.4985f;
                }
                return sum;
            });
        }

        AudioSource Loop(string id, float seconds, float volume, Func<float> wave)
        {
            int n = (int)(seconds * Rate), blend = Rate / 2;
            var raw = new float[n + blend];
            for (int i = 0; i < raw.Length; i++) raw[i] = wave();
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = i < blend ? raw[i] * i / blend + raw[n + i] * (1 - i / (float)blend) : raw[i];
            AudioClip clip = AudioClip.Create(id, n, 1, Rate, false);
            clip.SetData(data, 0);
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.volume = volume;
            source.Play();
            return source;
        }

        public void Begin(GameFlow gameFlow, StageView stage)
        {
            flow = gameFlow;
            for (int i = 0; i < voices.Length; i++) voices[i] = gameObject.AddComponent<AudioSource>();

            Whoosh("slash", 0.17f, 900, 2600, 0.50f);
            Whoosh("strike", 0.26f, 300, 1100, 0.85f);
            Whoosh("dash", 0.20f, 1400, 500, 0.40f);
            Whoosh("evade", 0.36f, 2200, 4200, 0.45f);
            Whoosh("cast", 0.20f, 500, 2200, 0.35f);
            Knock("block", 190, 0.06f, 0.75f);
            Knock("refuse", 120, 0.03f, 0.35f);
            Knock("alert", 74, 0.12f, 0.80f);
            Ring("throw", 1180, 0.6f, 0.38f);
            Ring("turn", 1570, 0.5f, 0.28f);
            Ring("catch", 940, 0.32f, 0.40f);
            Ring("locked", 1960, 0.22f, 0.55f);
            Ring("lit", 740, 1.1f, 0.40f);
            Pluck("peace", 0.24f, 0.60f, 293.7f, 349.2f, 440, 587.3f);
            Pluck("won", 0.17f, 0.55f, 220, 293.7f, 440);
            Pluck("lost", 0.34f, 0.60f, 196, 174.6f, 130.8f);
            Pluck("ui", 0, 0.22f, 587.3f);
            var scrape = new Filter();
            Make("danger", 0.42f, 0.55f, t => { scrape.Run(White(), 500 + 3200 * t, 0.12f); return scrape.Band * (0.3f + t * 1.6f) * Mathf.Min(1, t * 30) + 0.25f * Mathf.Sin(Tau * (95 + 60 * t) * t); });
            foreach (bool deep in new[] { false, true })
            {
                var f = new Filter();
                float hz = deep ? 62 : 96;
                Make(deep ? "hurt" : "cut", deep ? 0.34f : 0.22f, deep ? 0.95f : 0.75f, t =>
                {
                    f.Run(White(), deep ? 700 : 1500, 0.9f);
                    return Mathf.Sin(Tau * hz * t * (1 + 0.5f * Decay(t, 0.03f))) * Decay(t, deep ? 0.10f : 0.06f) + 1.4f * f.Band * Decay(t, deep ? 0.04f : 0.03f);
                });
            }
            var puff = new Filter();
            Make("out", 0.5f, 0.55f, t => { puff.Run(White(), 1500 * Decay(t, 0.12f) + 120, 0.7f); return puff.Band * Mathf.Min(1, t * 60) * Decay(t, 0.12f); });
            Make("ink", 0.36f, 0.30f, t => { float q = t % 0.09f; return Mathf.Sin(Tau * (260 + 90 * Mathf.Floor(t / 0.09f)) * q * (1 + 5 * q)) * Swell(q, 0.09f) * Decay(t, 0.25f); });
            var wing = new Filter();
            Make("crane", 0.36f, 0.30f, t => { wing.Run(White(), 1100, 0.6f); return wing.Band * Mathf.Max(0, Mathf.Sin(Tau * 11 * t)) * Decay(t, 0.2f); });

            var clap = new Filter();
            var roll = new Filter();
            Make("thunder", 1.7f, 0.95f, t => { clap.Run(White(), 2600, 0.8f); roll.Run(White(), 90 + 60 * Decay(t, 0.3f), 0.5f); return clap.Band * Decay(t, 0.05f) + 3.2f * roll.Low * Decay(t, 0.5f) * (0.8f + 0.2f * Mathf.Sin(Tau * 7 * t)); });
            var throat = new Filter();
            Make("growl", 1.1f, 0.70f, t => { throat.Run(White(), 260, 0.4f); return (Mathf.Sin(Tau * 52 * t) + 0.6f * Mathf.Sin(Tau * 79 * t) + throat.Band) * (0.55f + 0.45f * Mathf.Sin(Tau * 23 * t)) * Swell(t, 1.1f); });
            var chest = new Filter();
            Make("roar", 1.4f, 0.95f, t => { chest.Run(White(), 900 - 480 * t, 0.35f); return (1.5f * chest.Band + 0.7f * Mathf.Sin(Tau * (118 - 40 * t) * t)) * (0.7f + 0.3f * Mathf.Sin(Tau * 31 * t)) * Mathf.Min(1, t * 9) * Decay(t, 0.6f); });
            var blades = new Filter();
            Make("rustle", 0.22f, 0.45f, t => { blades.Run(White(), 3400, 0.9f); return blades.Band * Swell(t, 0.22f) * (0.5f + 0.5f * Mathf.Sin(Tau * 34 * t)); });
            var spray = new Filter();
            Make("splash", 0.6f, 0.65f, t => { spray.Run(White(), 700 + 1500 * Decay(t, 0.1f), 0.8f); return spray.Band * Mathf.Min(1, t * 80) * Decay(t, 0.16f); });
            Whoosh("wave", 0.24f, 1600, 3600, 0.34f);
            Ring("spark", 880, 0.9f, 0.40f);
            Ring("guard", 440, 0.9f, 0.55f);
            Knock("burst", 58, 0.22f, 0.95f);
            Pluck("ascend", 0.20f, 0.65f, 220, 293.7f, 349.2f, 440, 587.3f, 880);

            var drops = new Filter();
            rain = Loop("rain", 5, 0.13f, () => { drops.Run(White(), 3800, 1.3f); return 0.5f * drops.Band + (noise.NextDouble() < 0.0016 ? 0.7f * White() : 0); });
            var flowing = new Filter();
            river = Loop("river", 6, 0.22f, () => { flowing.Run(White(), 210, 0.9f); return 0.8f * flowing.Low; });

            flow.AfterTick += Listen;
            this.stage = stage;
        }

        StageView stage;

        public void Play(string id)
        {
            if (!sounds.TryGetValue(id, out Sound s)) return;
            AudioSource v = voices[next];
            next = (next + 1) % voices.Length;
            v.pitch = id == "locked" || id == "danger" ? 1 : UnityEngine.Random.Range(0.95f, 1.05f); // danger signals always sound the same
            v.PlayOneShot(s.Clip, s.Volume * flow.Settings.Effects / Settings.Full);
        }

        void Update() { if (stage != null) { float k = flow.AtTitle ? 0.8f : 1; k *= flow.Settings.Ambient / (float)Settings.Full; rain.volume = stage.Heavy && !flow.World.Dreaming && !flow.World.AtMarket ? 0.13f * k : 0; river.volume = (flow.World.AtMarket ? 0.08f : 0.22f) * k; } }

        static string SoundOf(Command c)
        {
            switch (c)
            {
                case Command.HiddenEdge: return "slash";
                case Command.ShadowSwap: return "evade";
                case Command.ThreeStars: return "throw";
                case Command.IceMirror: return "spark";
                case Command.BreakGate: case Command.QuakeStep: return "burst";
                case Command.MendBlood: return "lit";
                case Command.Snare: case Command.Sapling: return "rustle";
                case Command.Lotus: case Command.Crows: return "out";
                case Command.Pillar: case Command.Weight: return "burst";
                case Command.Needles: return "throw";
                case Command.Bell: return "guard";
                case Command.Tide: case Command.Moon: return "splash";
                default: return "wave";
            }
        }

        void Listen()
        {
            foreach (GameEvent e in flow.World.Events)
                switch (e.Kind)
                {
                    case EventKind.SlashReleased: Play("slash"); break;
                    case EventKind.PlayerSlashBlocked: case EventKind.StrikeBlockedByColumn: case EventKind.DuelistCaughtBlow: Play("block"); break;
                    case EventKind.DuelistHit: Play("cut"); if (e.Tag != "slash" && !e.Tag.StartsWith("art.")) Play(Wardrobe.SkinOf(flow.Catalog, flow.Session.Appearance).AccentAudioId == "audio.ink_splash" ? "ink" : "crane"); break;
                    case EventKind.PlayerHit: Play("hurt"); break;
                    case EventKind.DashStarted: Play("dash"); break;
                    case EventKind.PlayerEvaded: Play("evade"); break;
                    case EventKind.DuelistAlerted: Play("alert"); break;
                    case EventKind.TelegraphStarted: Play("danger"); break;
                    case EventKind.TelegraphLocked: Play("locked"); break;
                    case EventKind.DuelistStruck: Play("strike"); break;
                    case EventKind.CastStarted: Play("cast"); break;
                    case EventKind.SwordThrown: Play("throw"); break;
                    case EventKind.SwordTurned: Play("turn"); break;
                    case EventKind.SwordCaught: Play("catch"); break;
                    case EventKind.CommandRefused: Play("refuse"); break;
                    case EventKind.LampOut: Play("out"); break;
                    case EventKind.LampLit: case EventKind.LampRaised: Play("lit"); break;
                    case EventKind.TempleLampGutters: Play("evade"); break;
                    case EventKind.TempleLampOut: Play("out"); break;
                    case EventKind.TempleLampLit: Play("lit"); break;
                    case EventKind.StormCame: case EventKind.BoltStruck: Play("thunder"); break;
                    case EventKind.BoltLocked: Play("locked"); break;
                    case EventKind.SparkTaken: Play("spark"); break;
                    case EventKind.WaveThrown: Play("wave"); break;
                    case EventKind.CircuitTurned: Play("turn"); break;
                    case EventKind.CoreGuarded: case EventKind.LenderShielded: case EventKind.GuardStepped: Play("guard"); break;
                    case EventKind.CoreReleased: Play("burst"); break;
                    case EventKind.ShadeCame: Play("alert"); break;
                    case EventKind.ShadeRaised: Play("danger"); break;
                    case EventKind.SoulLeft: Play("out"); break;
                    case EventKind.SoulCameHome: Play(e.Tag == "saved" ? "won" : "catch"); break;
                    case EventKind.SoulCast: Play("burst"); break;
                    case EventKind.SoulDashed: case EventKind.ChildFled: Play("rustle"); break;
                    case EventKind.SoulStruck: Play("strike"); break;
                    case EventKind.SoulHurt: case EventKind.LostPecked: Play("block"); break;
                    case EventKind.ShardTaken: case EventKind.EchoHeard: Play("catch"); break;
                    case EventKind.WraithCame: case EventKind.CrowAims: Play("locked"); break;
                    case EventKind.WraithEnters: case EventKind.BorrowerWinds: Play("danger"); break;
                    case EventKind.WraithCut: case EventKind.CrowCut: case EventKind.ThreadSevered: Play("cut"); break;
                    case EventKind.BodyTaken: case EventKind.LostFled: Play("lost"); break;
                    case EventKind.LostHome: case EventKind.BorrowerKneels: Play("won"); break;
                    case EventKind.LostMet: case EventKind.MindHeard: case EventKind.BorrowerStands: Play("alert"); break;
                    case EventKind.BorrowerStrikes: Play("strike"); break;
                    case EventKind.FeudBegan: Play("alert"); break;
                    case EventKind.ArrayWakes: Play(e.Tag == "warn" ? "danger" : "burst"); break;
                    case EventKind.ArrayEnded: Play(e.Tag == "broken" || e.Tag == "kept" ? "won" : e.Tag == "left" ? "out" : "lost"); break;
                    case EventKind.FlagLit: Play("locked"); break;
                    case EventKind.FlagStruck: Play(e.Amount == 1 ? "burst" : e.Amount == 4 ? "splash" : e.Amount == 0 ? "rustle" : "strike"); break;
                    case EventKind.FlagCut: Play("cut"); if (e.Tag != "torn") Play("block"); break;
                    case EventKind.FlagRaised: Play("catch"); break;
                    case EventKind.FlagRebound: Play("block"); break;
                    case EventKind.HandsCame: Play("alert"); break;
                    case EventKind.HandStruck: Play("cut"); break;
                    case EventKind.GreatNear: Play("out"); break;
                    case EventKind.GreatWarns: case EventKind.CritterHowls: case EventKind.SphinxShuts: case EventKind.KeeperPulls: Play("growl"); break;
                    case EventKind.CritterCrouches: case EventKind.RareProud: Play("alert"); break;
                    case EventKind.CritterHit: Play("cut"); break;
                    case EventKind.Rustle: Play(e.Tag == "water" ? "splash" : "rustle"); break;
                    case EventKind.GreatTricks: Play(e.Tag == "crash" ? "burst" : e.Tag == "dive" ? "splash" : e.Tag == "hide" ? "rustle" : e.Tag == "caught" || e.Tag == "found" || e.Tag == "broken" ? "block" : "evade"); break;
                    case EventKind.ShadeStruck: Play(flow.World.FightsGreat ? e.Tag == "roar" ? "roar" : e.Tag == "jet" || e.Tag == "rise" ? "splash" : e.Tag == "flame" ? "burst" : "strike" : e.Tag == "flood" || e.Tag == "burn" ? "burst" : "strike"); break;
                    case EventKind.ThreadCut: Play("spark"); break;
                    case EventKind.ChainWrapped: Play("block"); break;
                    case EventKind.ChainBroke: Play("block"); Play("burst"); break;
                    case EventKind.GuideLampHit: Play("block"); break;
                    case EventKind.SealLit: Play("catch"); break;
                    case EventKind.WardenSpoke: Play("alert"); break;
                    case EventKind.ShadeHit: Play("cut"); break;
                    case EventKind.ShadeGone: Play("out"); break;
                    case EventKind.TrialEnded: Play(e.Tag == "failed" || e.Tag.StartsWith("spar_") && e.Tag.EndsWith("lost") || e.Tag.StartsWith("wild_") ? "lost" : e.Tag.StartsWith("spar_") ? "won" : "ascend"); break;
                    case EventKind.ArtStarted: Play(e.Tag == ArtCatalog.Ids[0] ? "catch" : e.Tag.StartsWith("body") ? "refuse" : "cast"); break;
                    case EventKind.ArtReleased: Play(SoundOf(flow.World.Arts.Find(e.Tag).Command)); break;
                    case EventKind.ArtLearned: Play("ascend"); break;
                    case EventKind.StarsClosed: Play("guard"); break;
                    case EventKind.SpellFed: Play("spark"); break;
                    case EventKind.FoeMarkStruck: Play(e.Amount == 1 ? "burst" : e.Amount == 4 ? "splash" : e.Amount == 0 ? "rustle" : "strike"); break;
                    case EventKind.FoeShieldHit: Play("block"); break;
                    case EventKind.FoeShieldBroke: Play("guard"); break;
                    case EventKind.FoeDoubled: Play("ascend"); break;
                    case EventKind.WheelTurned: Play("ascend"); break;
                    case EventKind.ElementMet: Play(e.Amount > 0 ? "block" : "refuse"); break;
                    case EventKind.SpellRipe: case EventKind.InsightFound: Play("lit"); break;
                    case EventKind.SnareSprung: Play("rustle"); break;
                    case EventKind.BeastFound: case EventKind.BeastJoined: case EventKind.RareOmen: case EventKind.SphinxWakes: case EventKind.SphinxNods: case EventKind.SphinxGives: Play("lit"); break;
                    case EventKind.BeastPerks: case EventKind.BeastStartled: case EventKind.BeastFled: Play("rustle"); break;
                    case EventKind.PebbleThrown: Play("throw"); break;
                    case EventKind.PebbleCaught: Play("catch"); break;
                    case EventKind.PebbleMissed: Play("refuse"); break;
                    case EventKind.BeastSmells: case EventKind.BeastPoints: Play("rustle"); break;
                    case EventKind.BeastOrdered: Play(e.Tag == CompanionsDef.Dog ? "growl" : e.Tag == CompanionsDef.Cat ? "crane" : "rustle"); break;
                    case EventKind.BeastStruck: Play(e.Tag == CompanionsDef.Otter ? "splash" : e.Tag == CompanionsDef.Weasel ? "burst" : "cut"); break;
                    case EventKind.TameStep: Play("catch"); break;
                    case EventKind.TameSlip: Play("refuse"); break;
                    case EventKind.TameCall: Play("rustle"); break;
                    case EventKind.TameAnswer: Play(e.Tag == "yes" ? "spark" : "refuse"); break;
                    case EventKind.BeastTrusts: Play("won"); break;
                    case EventKind.BeastShields: Play("block"); Play("guard"); break;
                    case EventKind.BeastMends: Play("lit"); break;
                    case EventKind.KinStormCame: Play("alert"); break;
                    case EventKind.KinBoltAimed: if (e.Tag == "player") Play("danger"); break;
                    case EventKind.KinBoltTaken: Play("block"); break;
                    case EventKind.KinBoltHurt: Play("cut"); break;
                    case EventKind.KinStormEnded: Play(e.Amount > 0 ? "ascend" : "lost"); break;
                    case EventKind.SteedMounted: Play("rustle"); break;
                    case EventKind.SteedLeft: Play(e.Tag == "hit" ? "block" : "rustle"); break;
                    case EventKind.SteedBurst: Play(e.Tag == CompanionsDef.Carp ? "crane" : e.Tag == CompanionsDef.Turtle ? "guard" : "evade"); break;
                    case EventKind.SnareBurned: Play("burst"); break;
                    case EventKind.LotusQuenched: Play("splash"); Play("burst"); break;
                    case EventKind.SaplingBreathed: if (e.Amount > 0) Play("catch"); break;
                    case EventKind.BirdFlew: Play("crane"); break;
                    case EventKind.LessonBegan: Play("guard"); break;
                    case EventKind.ThrustRaised: Play("rustle"); break;
                    case EventKind.ThrustLocked: Play("locked"); break;
                    case EventKind.ThrustLanded: Play(e.Tag == "hit" ? "block" : e.Tag == "far" ? "refuse" : "evade"); break;
                    case EventKind.LessonEnded: Play(e.Tag == "none" ? "lost" : e.Tag == "stage" ? "ascend" : "won"); break;
                    case EventKind.LampShaded: case EventKind.LampBared: Play("rustle"); break;
                    case EventKind.PostLit: Play("lit"); break;
                    case EventKind.ColdNear: Play("danger"); break;
                    case EventKind.NamelessNear: Play("alert"); break;
                    case EventKind.NamelessClings: case EventKind.KidHeld: Play("locked"); break;
                    case EventKind.NamelessShaken: case EventKind.KidFreed: Play("evade"); break;
                    case EventKind.NamelessCut: Play("cut"); break;
                    case EventKind.NameRemembered: Play("won"); break;
                    case EventKind.KidRan: case EventKind.NetherFaint: Play("lost"); break;
                    case EventKind.EscortEnded: Play("ascend"); break;
                    case EventKind.ArenaEntered: case EventKind.ArenaLeft: Play("out"); break;
                    case EventKind.ArenaDrum: Play("guard"); break;
                    case EventKind.ArenaBlow: Play("cut"); break;
                    case EventKind.ArenaHit: Play("block"); break;
                    case EventKind.ArenaOut: case EventKind.ArenaOpened: Play("refuse"); break;
                    case EventKind.ArenaTouch: Play("catch"); break;
                    case EventKind.ArenaGust: Play("wave"); break;
                    case EventKind.ArenaStands: Play("alert"); break;
                    case EventKind.ArenaDecided: Play(e.Tag == "lost" || e.Tag == "given" ? "lost" : "won"); break;
                    case EventKind.ArenaPaid: Play(e.Tag == "won" ? "catch" : "refuse"); break;
                    case EventKind.ArenaOver: Play("ascend"); break;
                    case EventKind.HomePlaced: Play("block"); break;
                    case EventKind.LineCast: Play("throw"); break;
                    case EventKind.LineSplashed: Play("splash"); break;
                    case EventKind.FishNibbled: Play("guard"); break;
                    case EventKind.FishBit: Play("alert"); break;
                    case EventKind.FishFled: Play("splash"); break;
                    case EventKind.FishHooked: Play("catch"); break;
                    case EventKind.FishTurned: Play("turn"); break; // the only warning there is where the water is black
                    case EventKind.FishRan: Play("rustle"); break;
                    case EventKind.RodLowered: if (e.Tag == "landed" || e.Tag == "old") Play("won"); else if (e.Tag == "snapped") Play("cut"); else if (e.Tag == "away" || e.Tag == "slipped") Play("lost"); break;
                    case EventKind.HomeCut: case EventKind.HomeWound: Play("catch"); break;
                    case EventKind.HomeStirred: case EventKind.HomeWatched: Play("guard"); break;
                    case EventKind.HomeKept: if (e.Tag == "hush") Play("alert"); else if (e.Tag == "work") Play("turn"); break;
                    case EventKind.HomeHeard: Play("refuse"); break;
                    case EventKind.SteleBegan: Play("alert"); break;
                    case EventKind.SteleChipped: Play("block"); break;
                    case EventKind.SteleCalled: Play("guard"); break; // whoever's it is: the ear must not know before the eye
                    case EventKind.SteleAnswered: Play("hurt"); break;
                    case EventKind.SteleFreed: Play("won"); break;
                    case EventKind.SteleLost: Play("lost"); break;
                    case EventKind.MarketEntered: case EventKind.MarketLeft: Play("out"); break;
                    case EventKind.MarketBegan: case EventKind.MarketEnded: Play("alert"); break;
                    case EventKind.MarketLot: Play("lit"); break;
                    case EventKind.MarketBid: Play(e.Tag == World.PlayerId ? "catch" : "turn"); break;
                    case EventKind.MarketCall: Play("guard"); break;
                    case EventKind.MarketSold: Play(e.Tag == World.PlayerId ? "won" : "locked"); break;
                    case EventKind.StoneChipped: Play(e.Amount > 0 ? "lost" : "block"); break;
                    case EventKind.StoneSawn: Play(e.Amount > 0 ? "won" : "refuse"); break;
                    case EventKind.DreamBegan: Play("peace"); break;
                    case EventKind.DreamRoomOpened: Play("wave"); break;
                    case EventKind.DreamRoomCleared: Play("won"); break;
                    case EventKind.DreamRoomLost: Play("lost"); break;
                    case EventKind.DreamGift: Play("catch"); break;
                    case EventKind.DreamWoke: Play(e.Tag == "whole" ? "ascend" : "out"); break;
                    case EventKind.ShapeWinds: if (e.Tag == "heavy" || e.Tag == "rusher" || e.Tag.StartsWith("giant.")) Play("danger"); break;
                    case EventKind.ShapeStrikes: Play(e.Tag == "heavy" || e.Tag == "giant" ? "burst" : e.Tag == "ring" ? "wave" : "strike"); break;
                    case EventKind.ShapeHit: if (e.Tag == "tied") Play("block"); else if (e.Tag != "burn") Play("cut"); break;
                    case EventKind.ShapeFell: Play(e.Tag == "false" ? "locked" : e.Tag == "giant" ? "ascend" : "out"); break;
                    case EventKind.OrbLoosed: Play("throw"); break;
                    case EventKind.OrbCut: Play("spark"); break;
                    case EventKind.StarFell: Play("spark"); break;
                    case EventKind.ShardCaught: Play("catch"); break;
                    case EventKind.ShardFaded: Play("out"); break;
                    case EventKind.LampHurt: Play("hurt"); break;
                    case EventKind.DoubleCut: case EventKind.CrescentCut: Play("slash"); break;
                    case EventKind.RingCut: Play("splash"); break;
                    case EventKind.EchoStruck: Play("slash"); break;
                    case EventKind.KnotTied: Play("locked"); break;
                    case EventKind.LieFound: case EventKind.GroundStirs: Play("peace"); break;
                    case EventKind.TreadBegan: Play("lit"); break;
                    case EventKind.TreadStep: Play("catch"); break;
                    case EventKind.TreadFault: Play("locked"); break;
                    case EventKind.TreadBroken: Play("lost"); break;
                    case EventKind.TreadBell: Play("spark"); break;
                    case EventKind.TreadRing: Play("rustle"); break;
                    case EventKind.TreadRockFell: Play("block"); break;
                    case EventKind.LandLent: case EventKind.LandRepaid: Play("won"); break;
                    case EventKind.LandLoosed: Play("wave"); break;
                    case EventKind.LandStruck: Play(e.Tag == "town" ? "spark" : "burst"); break;
                    case EventKind.LandsMixed: case EventKind.GroundBreathed: Play("ascend"); break;
                    case EventKind.LandCaught: Play("evade"); break;
                    case EventKind.CreditorSettled: Play(e.Tag == "taken" ? "lost" : "won"); break;
                    case EventKind.RoadNoticed: case EventKind.RoadCalled: Play("alert"); break;
                    case EventKind.RoadSettled: Play(e.Tag == "poor" ? "lost" : "won"); break;
                    case EventKind.MoteCut: case EventKind.BowlsSwapped: Play("catch"); break;
                    case EventKind.MoteStruck: Play("danger"); break;
                    case EventKind.BowlLifted: Play("spark"); break;
                    case EventKind.ThreadTied: case EventKind.ThreadLoosed: Play("peace"); break;
                    case EventKind.GraceShielded: Play("ascend"); break;
                    case EventKind.KnotLoosed: Play("lit"); break;
                    case EventKind.NightBegan: Play("danger"); break;
                    case EventKind.ClimberCame: if (e.Tag == "first") Play("alert"); break;
                    case EventKind.ClimberHit: Play("cut"); break;
                    case EventKind.ClimberSlams: Play(e.Amount == 0 ? "locked" : "strike"); break;
                    case EventKind.ClimberThrough: Play("lost"); break;
                    case EventKind.StoneWoke: Play(e.Tag == "thunder" ? "spark" : "block"); break;
                    case EventKind.PupilStruck: Play("evade"); break;
                    case EventKind.MountBell: Play("lit"); Play("ascend"); break;
                    case EventKind.NightEnded: Play(e.Tag == "lost" ? "lost" : "won"); break;
                    case EventKind.BirdStruck: Play("cut"); break;
                    case EventKind.PillarFell: Play("burst"); Play("block"); break;
                    case EventKind.BellRang: Play("lit"); Play("guard"); break;
                    case EventKind.MoonBroke: Play("splash"); break;
                    case EventKind.TranceBegan: Play("guard"); break;
                    case EventKind.TranceLost: Play("out"); break;
                    case EventKind.InsightWon: Play("ascend"); break;
                    case EventKind.StarBroken: Play("turn"); break;
                    case EventKind.LightningFell: Play("thunder"); break;
                    case EventKind.IceBroken: Play("block"); Play("spark"); break;
                    case EventKind.BraceHeld: Play("block"); break;
                    case EventKind.PlayerInjured: Play("cut"); Play("block"); break;
                    case EventKind.HurtOpened: Play("cut"); break;
                    case EventKind.HurtDressed: Play("catch"); break;
                    case EventKind.FoeMaimed: Play("burst"); break;
                    case EventKind.PlaceFound: case EventKind.FameHeard: Play("spark"); break;
                    case EventKind.VeinFelt: Play("catch"); break;
                    case EventKind.EyeFound: Play("spark"); break;
                    case EventKind.GazeEnded: Play("out"); break;
                    case EventKind.FurnaceFound: Play("catch"); break;
                    case EventKind.BrewBegan: Play("cast"); break;
                    case EventKind.GustRose: Play("evade"); break;
                    case EventKind.PillTurned: Play("spark"); break;
                    case EventKind.BrewEnded: Play(e.Amount > 0 ? "catch" : e.Tag == "burst" ? "burst" : "out"); break;
                    case EventKind.PillTaken: Play("spark"); break;
                    case EventKind.PillFaded: Play("out"); break;
                    case EventKind.BoatSeized: Play("burst"); Play("wave"); break;
                    case EventKind.RiverSaved: Play("wave"); Play("guard"); break;
                    case EventKind.DuelistCalled: Play("alert"); break;
                    case EventKind.LampGutters: Play("evade"); break;
                    case EventKind.DuelistLunged: Play("dash"); break;
                    case EventKind.CartMet: Play("block"); break;
                    case EventKind.CartLeft: Play("turn"); break;
                    case EventKind.CartArrived: if (e.Tag == "paid" || e.Tag == "seen") Play(e.Tag == "paid" ? "catch" : "block"); break;
                    case EventKind.CartRobbed: if (e.Tag == "quiet") Play("evade"); break;
                    case EventKind.RaidBegan: Play("danger"); break;
                    case EventKind.CrateTaken: Play("throw"); break;
                    case EventKind.CrateFell: Play("block"); break;
                    case EventKind.CrateLost: Play("out"); break;
                    case EventKind.RaidEnded: Play(e.Tag == "whole" ? "won" : "peace"); break;
                    case EventKind.CampFound: Play("spark"); break;
                    case EventKind.RideBegan: Play("throw"); break;
                    case EventKind.RideEnded: Play("catch"); break;
                    case EventKind.Surged: Play("dash"); break;
                    case EventKind.MoteTaken: Play("spark"); break;
                    case EventKind.SkyFell: Play("lost"); Play("wave"); break;
                    case EventKind.CloudWarns: Play("danger"); break;
                    case EventKind.CloudStruck: Play("thunder"); break;
                    case EventKind.KiteFled: Play("evade"); break;
                    case EventKind.KiteCaught: Play("catch"); break;
                    case EventKind.RaceBegan: Play("alert"); break;
                    case EventKind.RingPassed: Play("spark"); break;
                    case EventKind.RaceEnded: Play(e.Tag == "lost" ? "out" : "won"); break;
                    case EventKind.TideTurned: if (e.Tag == "rising") Play("wave"); break;
                    case EventKind.HourTurned: Play(e.Tag == "day" ? "peace" : e.Tag == "night" ? "burst" : "block"); break;
                    case EventKind.WatchHears: Play("locked"); break;
                    case EventKind.WatchSees: Play("danger"); break;
                    case EventKind.WatchLost: Play("evade"); break;
                    case EventKind.WatchGreets: Play("catch"); break;
                    case EventKind.WatchCaught: Play("lost"); break;
                    case EventKind.WaterDeep: Play("alert"); break;
                    case EventKind.SweptAway: Play("wave"); Play("hurt"); break;
                    case EventKind.ShadeLost: Play("evade"); break;
                    case EventKind.WatchEnded: Play("peace"); break;
                    case EventKind.SisterFled: Play("dash"); break;
                    case EventKind.SisterAnswered: Play("peace"); break;
                    case EventKind.DuelistMadePeace: Play("peace"); break;
                    case EventKind.DuelistDied: Play("won"); break;
                    case EventKind.PlayerDied: Play("lost"); break;
                }
        }
    }
}
