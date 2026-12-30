using System.Collections.Generic;
using UnityEngine;
using VanDao.Core;

namespace VanDao
{
    /// <summary>
    /// Close-ups for the bag and for talking. Uses the same rig and recipe as the fight, on a spot the main camera never sees,
    /// so a portrait can never show somebody else.
    /// </summary>
    public sealed class PortraitStage : MonoBehaviour
    {
        public SpriteBank bank;
        public Camera view;
        readonly FigureRig[] rigs = new FigureRig[3];
        readonly Dictionary<string, FigureRig> talkers = new Dictionary<string, FigureRig>();
        RenderTexture picture;
        public Texture Picture => picture;

        static readonly Facing[] Order = { Facing.Front, Facing.Back, Facing.Left, Facing.Right };

        public void Begin()
        {
            for (int i = 0; i < rigs.Length; i++) rigs[i] = FigureRig.Create(bank, "Fitting " + Order[i], transform, FigurePainter.CloseScale);
            Hide();
        }

        void Frame(int width, int height, float halfHeight, Vector2 centre, bool clear = false)
        {
            Color ground = view.backgroundColor;
            ground.a = clear ? 0 : 1; // a figure without a box behind it
            view.backgroundColor = ground;
            if (picture == null || picture.width != width || picture.height != height)
            {
                if (picture != null) { view.targetTexture = null; picture.Release(); Destroy(picture); }
                picture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { name = "portrait", antiAliasing = 1, useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear };
                view.targetTexture = picture;
            }
            view.orthographicSize = halfHeight;
            view.transform.localPosition = new Vector3(centre.x, centre.y, -10);
            view.enabled = true;
        }

        /// <summary>The player alone. On the page of clothes the figure turns round to show the back too.</summary>
        public void ShowSelf(GameFlow flow, float time, bool turning)
        {
            Frame(720, 720, 0.92f, new Vector2(0, 0.79f));
            foreach (FigureRig r in talkers.Values) r.gameObject.SetActive(false);
            for (int i = 0; i < rigs.Length; i++) rigs[i].gameObject.SetActive(i == 0);
            Facing f = turning ? Round[(int)(time / 1.6f) % 4] : Facing.Front;
            rigs[0].Dress(Wardrobe.Player(flow.Catalog, flow.Session.Appearance, flow.World));
            rigs[0].Show(Vector2.zero, 10, new Pose { Facing = f, Time = time, HasBlade = true, BladeAngle = FigureRig.RestAngle(f) });
        }
        /// <summary>Somebody from a save: the look alone, without what they carry.</summary>
        public void ShowLook(Look look, float time)
        {
            Frame(720, 720, 0.92f, new Vector2(0, 0.79f), true);
            foreach (FigureRig r in talkers.Values) r.gameObject.SetActive(false);
            for (int i = 0; i < rigs.Length; i++) rigs[i].gameObject.SetActive(i == 0);
            rigs[0].Dress(look);
            rigs[0].Show(Vector2.zero, 10, new Pose { Facing = Facing.Front, Time = time });
        }
        static readonly Facing[] Round = { Facing.Front, Facing.Right, Facing.Back, Facing.Left };

        /// <summary>Somebody being made: from the front, turning away, from behind. Sharp enough to cut the face out of the same picture.</summary>
        public void ShowMaker(GameFlow flow, float time)
        {
            Frame(MakerWide, MakerTall, MakerHalf, new Vector2(0, 0.8f));
            Look look = Wardrobe.Player(flow.Catalog, flow.Draft);
            foreach (FigureRig r in talkers.Values) r.gameObject.SetActive(false);
            for (int i = 0; i < rigs.Length; i++)
            {
                rigs[i].gameObject.SetActive(true);
                Facing f = i == 0 ? Facing.Front : i == 1 ? Facing.Right : Facing.Back;
                rigs[i].Dress(look);
                rigs[i].Show(new Vector2(MakerX(i), 0), 10 + i, new Pose { Facing = f, Time = time });
            }
            headY = 1.2f + (look.Tall - 1) * 1.06f;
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
            Frame(640, 640, 0.4f, new Vector2(0.02f, 1.22f + (Wardrobe.Person(world, id).Tall - 1) * 1.06f), true);
            foreach (FigureRig r in rigs) r.gameObject.SetActive(false);
            if (!talkers.TryGetValue(id, out FigureRig who))
            {
                talkers[id] = who = FigureRig.Create(bank, "Portrait " + id, transform, FigurePainter.CloseScale);
            }
            who.Dress(Wardrobe.Person(world, id)); // somebody else may hold the trade by now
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
