using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using VanDao;

/// <summary>
/// Paints every sprite of the game in whole pixels, 42 to a unit. People are not here: the game paints them itself from Runtime/Pixel.
/// Same input, same pixels. Uses nothing but the base library, so it runs on any machine.
/// </summary>
static partial class ArtGen
{
    public const int Ppu = 42;
    static string root;
    static readonly SortedDictionary<string, string> manifest = new SortedDictionary<string, string>(StringComparer.Ordinal);

    static int Main(string[] args)
    {
        if (args.Length > 1 && args[0] == "sheet") { SheetOf(args[1]); return 0; }
        if (args.Length > 1 && args[0] == "self") { SelfSheet(args[1]); return 0; }
        if (args.Length > 1 && args[0] == "moves") { MoveSheet(args[1]); return 0; }
        if (args.Length > 2 && args[0] == "gear") { GearSheet(args[1], args[2]); return 0; }
        if (args.Length > 2 && args[0] == "scene") { SceneSheet(args[1], args[2]); return 0; }
        if (args.Length > 3 && args[0] == "plain") { PlainScene(args[1], args[2], args[3]); return 0; } // a seed, then the name of a landmark or "all"
        if (args.Length > 4 && args[0] == "coast") { CoastScene(args[1], args[2], args[3], args[4]); return 0; } // the same, then low, half, high or spring
        if (args.Length > 4 && args[0] == "town") { TownScene(args[1], args[2], args[3], args[4]); return 0; } // the same, then day, dusk or night
        if (args.Length > 2 && args[0] == "map") { MapSheet(args[1], args[2], args.Length > 3 ? args[3] : null); return 0; }
        if (args.Length > 1 && args[0] == "items") { ItemSheet(args[1]); return 0; } // what lies in the wide lands
        if (args.Length > 1 && args[0] == "veins") { VeinSheet(args[1]); return 0; }
        if (args.Length > 1 && args[0] == "alchemy") { AlchemySheet(args[1]); return 0; }
        if (args.Length > 3 && args[0] == "cart") { CartScene(args[1], float.Parse(args[2], System.Globalization.CultureInfo.InvariantCulture), args[3], args.Length > 4 ? args[4] : ""); return 0; } // a seed, how far along the road, a file, and "raid" or "camp"
        if (args.Length > 1 && args[0] == "adepts") { AdeptSheet(args[1]); return 0; }
        if (args.Length > 1 && args[0] == "fellows") { FellowSheet(args[1]); return 0; }
        if (args.Length > 1 && args[0] == "graves") { GraveSheet(args[1]); return 0; }
        if (args.Length > 1 && args[0] == "haul") { HaulSheet(args[1]); return 0; }
        if (args.Length > 1 && args[0] == "greats") { GreatSheet(args[1]); return 0; }
        if (args.Length > 4 && args[0] == "mount") { MountScene(args[1], args[2], args[3] == "night", args[4]); return 0; } // a seed, a landmark, "night" or "all", day or night, a file
        if (args.Length > 3 && args[0] == "nether") { NetherScene(args[1], args[2], args[3]); return 0; } // a seed, a landmark, "crowd", "kids", "ford" or "all", a file
        if (args.Length > 2 && args[0] == "dream") { DreamScene(args[1], args[2]); return 0; } // waves, lamp, doors, giant, crowd, threads, things or people, a file
        if (args.Length > 2 && args[0] == "karma") { KarmaScene(args[1], args[2]); return 0; } // people, things or road, a file
        if (args.Length > 2 && args[0] == "terrain") { TerrainScene(args[1], args[2]); return 0; } // things, steps or fight, a file
        if (args.Length > 2 && args[0] == "stele") { SteleScene(args[1], args[2]); return 0; } // things, field or night, a file
        if (args.Length > 2 && args[0] == "arena") { ArenaScene(args[1], args[2]); return 0; } // people, things, ring or plain, a file
        if (args.Length > 2 && args[0] == "home") { HomeScene(args[1], args[2]); return 0; } // things, keeper or room, a file
        if (args.Length > 2 && args[0] == "angling") { AnglingScene(args[1], args[2]); return 0; } // things or pool, a file
        if (args.Length > 2 && args[0] == "fame") { FameScene(args[1], args[2]); return 0; } // things or road, a file
        if (args.Length > 2 && args[0] == "hurts") { HurtScene(args[1], args[2]); return 0; } // things or road, a file
        if (args.Length > 2 && args[0] == "market") { MarketScene(args[1], args[2]); return 0; } // people, gear, things, quiet or sale, a file
        if (args.Length > 3 && args[0] == "sky") { SkyScene(args[1], args[2], args[3]); return 0; } // a seed, a landmark, "entry", "lair0" or "all", a file
        if (args.Length > 1 && args[0] == "flags") { FeudSheet(args[1]); return 0; }
        if (args.Length > 3 && args[0] == "feud") { FeudScene(args[1], args[2], args[3]); return 0; } // a seed, then fight, blade, cup or maker, a file
        if (args.Length > 2 && args[0] == "soul") { SoulScene(args[1], args[2]); return 0; } // a seed, a file
        if (args.Length > 2 && args[0] == "fight") { SpellScene(args[1], args[2]); return 0; } // a seed, a file
        if (args.Length > 1 && args[0] == "spells") { SpellSheet(args[1], args.Length > 2); return 0; }
        if (args.Length > 1 && args[0] == "kin") { KinSheet(args[1]); return 0; }
        if (args.Length > 1 && args[0] == "beasts") { BeastSheet(args[1], args.Length > 2); return 0; }
        if (args.Length > 0 && args[0] == "time") { TimeThem(); return 0; }
        if (args.Length > 1 && args[0] == "apart") { ApartSheet(args[1]); return 0; }
        if (args.Length > 3 && args[0] == "seats") { SeatSheet(args[3], int.Parse(args[1]), args[2]); return 0; }
        if (args.Length > 1 && args[0] == "fortune") { FortuneSheet(args[1]); return 0; }
        if (args.Length > 2 && args[0] == "forms") { FormSheet(args[1], args[2].Split(',')); return 0; }
        if (args.Length > 1 && args[0] == "little") { LittleSheet(args[1]); return 0; }
        if (args.Length > 2 && args[0] == "legend") { LegendSheet(args[2], args[1]); return 0; }
        if (args.Length > 2 && args[0] == "ride") { BeastScene(args[1], args[2], true); return 0; } // a seed, a file
        if (args.Length > 2 && args[0] == "walk") { BeastScene(args[1], args[2]); return 0; } // a seed, a file
        if (args.Length > 1 && args[0] == "souls") { SoulSheet(args[1]); return 0; }
        if (args.Length > 1 && args[0] == "title") { TitleSheet(args[1], args.Length > 2 ? int.Parse(args[2]) : 800, 1.3f); return 0; } // a file, then how many dots wide
        if (args.Length > 1 && args[0] == "islands") { SkySheet(args[1]); return 0; }
        root = args[0];
        Directory.CreateDirectory(root);
        Everything();
        File.WriteAllText(Path.Combine(root, "sprites.json"), "{\n  \"sprites\": [\n" + string.Join(",\n", manifest.Values) + "\n  ]\n}\n", new UTF8Encoding(false));
        return 0;
    }

    static readonly Dictionary<string, Art> made = new Dictionary<string, Art>();
    sealed class Art { public PixelCanvas C; public float X, Y; public string Kind; }

    /// <summary>x and y are the joint in pixels from the upper left corner.</summary>
    static void Save(string name, PixelCanvas c, float x, float y, string kind = "lit", float ppu = Ppu)
    {
        made[name] = new Art { C = c, X = x, Y = y, Kind = kind };
        if (root == null) return;
        Png(Path.Combine(root, name + ".png"), c.Px, c.W, c.H);
        manifest[name] = string.Format(CultureInfo.InvariantCulture, "    {{\"name\": \"{0}\", \"pivotX\": {1:0.#####}, \"pivotY\": {2:0.#####}, \"ppu\": {3}, \"kind\": \"{4}\"}}", name, x / c.W, 1 - y / c.H, ppu, kind);
    }

    // ---- a small PNG writer ----

    static uint[] crcs;
    static uint Crc(byte[] d, int n)
    {
        if (crcs == null)
        {
            crcs = new uint[256];
            for (uint i = 0; i < 256; i++) { uint c = i; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ c >> 1 : c >> 1; crcs[i] = c; }
        }
        uint r = 0xFFFFFFFF;
        for (int i = 0; i < n; i++) r = crcs[(r ^ d[i]) & 255] ^ r >> 8;
        return r ^ 0xFFFFFFFF;
    }

    public static void Png(string file, uint[] px, int w, int h, int zoom = 1)
    {
        int W = w * zoom, H = h * zoom;
        var raw = new byte[(W * 4 + 1) * H];
        for (int y = 0, n = 0; y < H; y++)
        {
            n++; // no filter
            for (int x = 0; x < W; x++)
            {
                uint c = px[y / zoom * w + x / zoom];
                raw[n++] = (byte)(c >> 16); raw[n++] = (byte)(c >> 8); raw[n++] = (byte)c; raw[n++] = (byte)(c >> 24);
            }
        }
        var packed = new MemoryStream();
        packed.WriteByte(0x78); packed.WriteByte(0x9C);
        using (var z = new DeflateStream(packed, CompressionLevel.Optimal, true)) z.Write(raw, 0, raw.Length);
        uint a = 1, b = 0;
        foreach (byte v in raw) { a = (a + v) % 65521; b = (b + a) % 65521; }
        foreach (uint v in new[] { b >> 8, b, a >> 8, a }) packed.WriteByte((byte)v);
        using (var f = File.Create(file))
        {
            f.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, 0, 8);
            void Chunk(string type, byte[] data)
            {
                void Four(uint v) => f.Write(new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v }, 0, 4);
                var body = new byte[data.Length + 4];
                Encoding.ASCII.GetBytes(type).CopyTo(body, 0);
                data.CopyTo(body, 4);
                Four((uint)data.Length); f.Write(body, 0, body.Length); Four(Crc(body, body.Length));
            }
            byte[] B(int v) => new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v };
            var head = new MemoryStream();
            head.Write(B(W), 0, 4); head.Write(B(H), 0, 4); head.Write(new byte[] { 8, 6, 0, 0, 0 }, 0, 5);
            Chunk("IHDR", head.ToArray()); Chunk("IDAT", packed.ToArray()); Chunk("IEND", new byte[0]);
        }
    }

    /// <summary>Lays one picture on another, half clear pixels mixed.</summary>
    static void Lay(PixelCanvas to, PixelCanvas from, int x0, int y0, bool flip = false)
    {
        for (int y = 0; y < from.H; y++)
            for (int x = 0; x < from.W; x++)
            {
                uint c = from.At(flip ? from.W - 1 - x : x, y), a = c >> 24;
                if (a == 0) continue;
                uint old = to.At(x0 + x, y0 + y);
                to.Put(x0 + x, y0 + y, a == 255 || old >> 24 == 0 ? c : Ink.Mix(old, c | 0xFF000000u, a / 255f));
            }
    }
}
