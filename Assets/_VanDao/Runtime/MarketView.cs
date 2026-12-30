using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using VanDao.Core;

namespace VanDao
{
    /// <summary>The market under the cellar: the stalls, whoever sits there behind a mask, and what can be read off them while a lot is called. Reads the night and changes nothing in it.</summary>
    public sealed partial class StageView
    {
        static readonly Color DenSky = new Color(0.74f, 0.68f, 0.84f), DenLamp = new Color(1, 0.72f, 0.46f), DenViolet = new Color(0.80f, 0.60f, 1);
        /// <summary>What stands down there and never moves.</summary>
        static readonly (string Picture, float X, float Y)[] DenProps =
        {
            ("den_counter", World.GoodsAt.X, World.GoodsAt.Y), ("den_bench", World.CutterAt.X, World.CutterAt.Y), ("den_table", World.LotAt.X, World.LotAt.Y), ("den_bell", World.BellAt.X, 7.75f), ("den_box", World.BoxAt.X, World.BoxAt.Y),
            ("den_ladder", World.MarketDoor.X - 0.9f, World.MarketDoor.Y + 0.2f), ("den_rack", 0.3f, 3.1f), ("den_lantern_red", 6.2f, 6.9f), ("den_lantern_red", 13.4f, 7.3f), ("den_lantern_violet", 0.6f, 7.2f), ("den_lantern_violet", 17.5f, 7.1f), ("den_lantern_red", 17.3f, 1.8f)
        };

        Transform marketRoot;
        FigureRig[] guests;
        FigureRig bellKeeper, stoneCutter;
        SpriteRenderer lotShown, ownSign;
        SpriteRenderer[] guestSigns;
        readonly List<(Light2D Light, float Strength)> denLights = new List<(Light2D, float)>();

        void MakeMarket(Transform people)
        {
            wildGround[Place.Market] = bank.Make("ground_market", wilds, GroundOrder);
            marketRoot = new GameObject("Market").transform;
            marketRoot.SetParent(wilds, false);
            foreach (var (picture, x, y) in DenProps)
            {
                Put(bank.Make(picture, marketRoot, 0), picture, new Vector2(x, y), OrderAt(y));
                if (picture.StartsWith("den_lantern")) DenLight(new Vector2(x + 0.1f, y + 1.7f), 3.4f, picture == "den_lantern_red" ? DenLamp : DenViolet, 0.9f);
            }
            DenLight(new Vector2(World.LotAt.X, World.LotAt.Y + 0.7f), 2.6f, DenLamp, 1);
            guests = new FigureRig[World.MarketSeats.Length];
            guestSigns = new SpriteRenderer[guests.Length];
            for (int i = 0; i < guests.Length; i++)
            {
                Vector2 at = World.MarketSeats[i].ToUnity();
                Put(bank.Make("den_seat", marketRoot, 0), "den_seat", at, OrderAt(at.y) - 1);
                Vector2 beside = at + new Vector2(i < 2 ? -0.75f : 0.75f, -0.1f);
                Put(bank.Make("den_candle", marketRoot, 0), "den_candle", beside, OrderAt(beside.y));
                DenLight(beside + new Vector2(0, 0.4f), 1.6f, DenLamp, 0.7f);
                guests[i] = FigureRig.Create(bank, "Guest " + i, people);
                guestSigns[i] = bank.Make("den_sign_out", marketRoot, 0);
                guestSigns[i].sharedMaterial = bank.unlit;
            }
            bellKeeper = FigureRig.Create(bank, "Bell", people);
            stoneCutter = FigureRig.Create(bank, "Cutter", people);
            lotShown = bank.Make("den_lot", marketRoot, 0);
            ownSign = bank.Make("den_sign_bid", marketRoot, 0);
            ownSign.sharedMaterial = lotShown.sharedMaterial = bank.unlit;
            marketRoot.gameObject.SetActive(false);
            foreach (FigureRig r in MarketRigs()) r.gameObject.SetActive(false);
        }

        IEnumerable<FigureRig> MarketRigs() { foreach (FigureRig r in guests) yield return r; yield return bellKeeper; yield return stoneCutter; }

        void DenLight(Vector2 at, float radius, Color c, float strength)
        {
            Light2D l = LightAt(marketRoot, c);
            l.transform.localPosition = at;
            l.pointLightOuterRadius = radius;
            l.enabled = true;
            denLights.Add((l, strength));
        }

        void ShowMarket(World w)
        {
            bool here = w.AtMarket && w.Night != null;
            if (marketRoot.gameObject.activeSelf != here) { marketRoot.gameObject.SetActive(here); foreach (FigureRig r in MarketRigs()) r.gameObject.SetActive(here); }
            if (!here) return;
            MarketNight n = w.Night;
            bool calling = n.Phase == SalePhase.Show || n.Phase == SalePhase.Open;
            for (int i = 0; i < denLights.Count; i++) denLights[i].Light.intensity = denLights[i].Strength * (1 + 0.06f * Mathf.Sin(time * 5.7f + i * 2.3f));

            for (int i = 0; i < guests.Length; i++)
            {
                bool sits = i < n.Guests.Count;
                if (guests[i].gameObject.activeSelf != sits) guests[i].gameObject.SetActive(sits);
                guestSigns[i].enabled = sits && calling;
                if (!sits) continue;
                MarketGuest g = n.Guests[i];
                Vector2 at = g.Seat.ToUnity();
                bool leads = n.Leader == g.Def.Id, spoke = w.TimeMs - g.BidMs < 1100;
                int sign = calling ? w.SignOf(g) : 0;
                // On both sides they look at the table. The one in the middle turns round when they have something to say.
                Facing facing = !w.SaleOn || spoke ? Facing.Front : i < 2 ? Facing.Right : i > 2 ? Facing.Left : Facing.Back;
                guests[i].Dress(Wardrobe.Wayfarer("road.g_" + g.Def.Id));
                guests[i].Show(at + new Vector2(sign == 2 ? 0.02f * Mathf.Sin(time * 9 + i) : 0, 0), OrderAt(at.y), new Pose { Facing = facing, Time = time + i * 1.7f, Seated = true, Tending = spoke });
                if (!calling) continue;
                Put(guestSigns[i], leads ? "den_sign_bid" : sign == 2 ? "den_sign_purse" : sign == 1 ? "den_sign_lean" : "den_sign_out", at + new Vector2(0, 1.75f + (leads || sign == 2 ? 0.05f * Mathf.Abs(Mathf.Sin(time * 4 + i)) : 0)), WeatherOrder + 1);
            }

            bool ringing = n.Phase == SalePhase.Open && n.Calls > 0;
            bellKeeper.Dress(Wardrobe.Wayfarer("road.g_bell"));
            bellKeeper.Show(World.BellAt.ToUnity(), OrderAt(World.BellAt.Y), new Pose { Facing = Facing.Front, Time = time, Tending = ringing });
            stoneCutter.Dress(Wardrobe.Wayfarer("road.g_cutter"));
            Vector2 behind = World.CutterAt.ToUnity() + new Vector2(0, 0.35f);
            stoneCutter.Show(behind, OrderAt(behind.y), new Pose { Facing = Facing.Front, Time = time + 3, Tending = true });
            lotShown.enabled = n.Phase != SalePhase.Over && n.Phase != SalePhase.Sold;
            if (lotShown.enabled) Put(lotShown, "den_lot", World.LotAt.ToUnity() + new Vector2(0, 0.5f), OrderAt(World.LotAt.Y) + 1);
            ownSign.enabled = calling && n.Leader == World.PlayerId;
            if (ownSign.enabled) Put(ownSign, "den_sign_bid", playerAt + new Vector2(0, 2.0f), WeatherOrder + 1);
        }
    }
}
