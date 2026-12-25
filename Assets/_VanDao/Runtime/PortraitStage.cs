using System.Collections.Generic;
using UnityEngine;
using VanDao.Core;

namespace VanDao
{
    /// <summary>
    /// Close-ups for the wardrobe and for talking. Uses the same rig and recipe as the fight, on a spot the main camera never sees,
    /// so a portrait can never show somebody else.
    /// </summary>
    public sealed class PortraitStage : MonoBehaviour
    {
        public SpriteBank bank;
        public Camera view;
        readonly FigureRig[] rigs = new FigureRig[4];
        readonly Dictionary<string, FigureRig> talkers = new Dictionary<string, FigureRig>();
        RenderTexture picture;
        public Texture Picture => picture;

        static readonly Facing[] Order = { Facing.Front, Facing.Back, Facing.Left, Facing.Right };

        public void Begin()
        {
            for (int i = 0; i < 4; i++) rigs[i] = FigureRig.Create(bank, "Fitting " + Order[i], transform);
            Hide();
        }

        void Frame(int width, int height, float halfHeight, Vector2 centre)
        {
            if (picture == null || picture.width != width || picture.height != height)
            {
                if (picture != null) { view.targetTexture = null; picture.Release(); Destroy(picture); }
                picture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { name = "portrait", antiAliasing = 4 };
                view.targetTexture = picture;
            }
            view.orthographicSize = halfHeight;
            view.transform.localPosition = new Vector3(centre.x, centre.y, -10);
            view.enabled = true;
        }

        public void ShowWardrobe(GameFlow flow, float time)
        {
            Frame(1680, 720, 0.92f, new Vector2(0, 0.79f));
            Look look = Wardrobe.Player(flow.Catalog, flow.Session.Appearance);
            for (int i = 0; i < 4; i++)
            {
                rigs[i].gameObject.SetActive(true);
                rigs[i].Dress(look);
                rigs[i].Show(new Vector2(-1.5f + i, 0), 10 + i, new Pose { Facing = Order[i], Time = time, HasBlade = true, BladeAngle = FigureRig.RestAngle(Order[i]) });
            }
            foreach (FigureRig r in talkers.Values) r.gameObject.SetActive(false);
        }

        /// <summary>Somebody being made: from the front, turning away, from behind. Sharp enough to cut the face out of the same picture.</summary>
        public void ShowMaker(GameFlow flow, float time)
        {
            Frame(MakerWide, MakerTall, MakerHalf, new Vector2(0, 0.8f));
            Look look = Wardrobe.Player(flow.Catalog, flow.Draft);
            foreach (FigureRig r in talkers.Values) r.gameObject.SetActive(false);
            for (int i = 0; i < 4; i++)
            {
                rigs[i].gameObject.SetActive(i < 3);
                if (i == 3) break;
                Facing f = i == 0 ? Facing.Front : i == 1 ? Facing.Right : Facing.Back;
                rigs[i].Dress(look);
                rigs[i].Show(new Vector2(MakerX(i), 0), 10 + i, new Pose { Facing = f, Time = time });
            }
            headY = 1.24f + (look.Tall - 1) * 1.06f;
        }

        const int MakerWide = 1800, MakerTall = 1200;
        const float MakerHalf = 0.94f;
        float headY;
        static float MakerX(int i) => -0.88f + 0.88f * i;
        /// <summary>Where the face is on the picture ShowMaker draws, as a square share of it.</summary>
        public Rect MakerFace
        {
            get
            {
                const float Half = 0.26f, Wide = MakerHalf * MakerWide / MakerTall;
                return new Rect((MakerX(0) - Half + Wide) / (2 * Wide), (headY - Half - 0.8f + MakerHalf) / (2 * MakerHalf), Half / Wide, Half / MakerHalf);
            }
        }

        /// <summary>The person being spoken to, in the clothes they wear on the landing.</summary>
        public void ShowTalker(World world, string id, float time)
        {
            Frame(640, 640, Wardrobe.FromPaintings ? 0.36f : 0.4f, new Vector2(0.02f, (Wardrobe.FromPaintings ? 1.17f : 1.24f) + (Wardrobe.Person(world, id).Tall - 1) * 1.06f));
            foreach (FigureRig r in rigs) r.gameObject.SetActive(false);
            if (!talkers.TryGetValue(id, out FigureRig who))
            {
                talkers[id] = who = FigureRig.Create(bank, "Portrait " + id, transform);
                who.Dress(Wardrobe.Person(world, id));
            }
            foreach (FigureRig r in talkers.Values) r.gameObject.SetActive(r == who);
            who.Show(Vector2.zero, 10, new Pose { Facing = Facing.Front, Time = time });
        }

        public void Hide()
        {
            view.enabled = false;
            foreach (FigureRig r in rigs) r.gameObject.SetActive(false);
            foreach (FigureRig r in talkers.Values) r.gameObject.SetActive(false);
        }

        void OnDestroy() { if (picture != null) picture.Release(); }
    }
}
