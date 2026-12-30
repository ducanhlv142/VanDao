using System;
using VanDao;

static partial class ArtGen
{
    /// <summary>The title as a window of that shape shows it, layers in place. wide is in dots: 800 for 16 by 9, 600 for 4 by 3.</summary>
    static void TitleSheet(string file, int wide, float time)
    {
        var scene = new TitleArt.Scene();
        scene.Paint(Wardrobe.Self("sex.male", "face.calm", "skin_tone.ivory", "hair.half_up", "build.even", "outer.wide_sleeve"), time, 0);
        var s = new uint[wide * TitleArt.H];
        for (int y = 0; y < TitleArt.H; y++) Array.Copy(scene.Px, y * TitleArt.W + (TitleArt.W - wide) / 2, s, y * wide, wide);
        if (Environment.GetEnvironmentVariable("TITLE_TIME") != null) { var clock = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 100; i++) scene.Paint(Wardrobe.Self(true, true), i / 12f, i / 50f - 1); Console.WriteLine(clock.ElapsedMilliseconds / 100.0 + " ms"); }
        Png(file, s, wide, TitleArt.H, 2);
    }
}
