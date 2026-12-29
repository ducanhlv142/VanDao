using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using VanDao.Core;
using Object = UnityEngine.Object;

namespace VanDao.EditorTools
{
    /// <summary>Makes project settings, sprite import, materials and the Ben Tro scene from code, so every one of them can be rebuilt.</summary>
    public static class ProjectSetup
    {
        const string Home = "Assets/_VanDao", Art = Home + "/Art/Placeholder", Settings = Home + "/Settings", ScenePath = Home + "/Scenes/BenTro.unity", BankPath = Settings + "/SpriteBank.asset";
        const string Repeating = "mist"; // tiled, so it cannot live in the atlas
        static readonly string[] Alone = { "ground", "ground_reeds", "ground_temple", "river_water", "river_far", "river_near", "ferry", "river_pier", "ground_forest", "ground_slope", "ground_cave", "ground_rift", "ground_pier", Repeating };

        [Serializable] class Sheet { public Entry[] sprites = null; }
        [Serializable] class Entry { public string name = null, kind = null; public float pivotX = 0, pivotY = 0, ppu = 0; }

        /// <summary>First run on a fresh checkout.</summary>
        public static void All()
        {
            Project();
            Sprites();
            try { Rebuild(); }
            catch // new pictures without the new scene: Stale has to say so next time
            {
                var half = AssetDatabase.LoadAssetAtPath<SpriteBank>(BankPath);
                half.crisp = null;
                EditorUtility.SetDirty(half);
                AssetDatabase.SaveAssets();
                throw;
            }
        }

        [MenuItem("Van Dao/Rebuild settings")]
        public static void Project()
        {
            Directory.CreateDirectory(Settings);
            AssetDatabase.Refresh();
            PlayerSettings.companyName = "KUVKO";
            PlayerSettings.productName = "VanDao";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.kuvko.vandao");
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;
            PlayerSettings.enableFrameTimingStats = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            var player = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            player.FindProperty("activeInputHandler").intValue = 1; // Input System only
            player.ApplyModifiedPropertiesWithoutUndo();
            EditorSettings.serializationMode = SerializationMode.ForceText;
            EditorSettings.spritePackerMode = SpritePackerMode.SpriteAtlasV2;
            EditorSettings.defaultBehaviorMode = EditorBehaviorMode.Mode2D;

            string rendererPath = Settings + "/Renderer2D.asset", pipelinePath = Settings + "/Pipeline.asset";
            var renderer = AssetDatabase.LoadAssetAtPath<Renderer2DData>(rendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<Renderer2DData>();
                AssetDatabase.CreateAsset(renderer, rendererPath);
                ResourceReloader.ReloadAllNullIn(renderer, "Packages/com.unity.render-pipelines.universal");
            }
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, pipelinePath);
            }
            pipeline.supportsHDR = false;
            pipeline.msaaSampleCount = 1; // whole pixels, no smoothed edges
            pipeline.supportsCameraDepthTexture = false;
            pipeline.supportsCameraOpaqueTexture = false;
            EditorUtility.SetDirty(pipeline);
            GraphicsSettings.defaultRenderPipeline = pipeline;
            int level = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = pipeline; QualitySettings.vSyncCount = 1; QualitySettings.globalTextureMipmapLimit = 0; }
            QualitySettings.SetQualityLevel(level, false);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Van Dao/Import placeholder sprites")]
        public static void Sprites()
        {
            Directory.CreateDirectory(Settings);
            AssetDatabase.Refresh();
            Entry[] entries = JsonUtility.FromJson<Sheet>(File.ReadAllText(Art + "/sprites.json")).sprites;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (Entry e in entries)
                {
                    var importer = (TextureImporter)AssetImporter.GetAtPath(Art + "/" + e.name + ".png");
                    var s = new TextureImporterSettings();
                    importer.ReadTextureSettings(s);
                    s.textureType = TextureImporterType.Sprite;
                    s.spriteMode = (int)SpriteImportMode.Single;
                    s.spritePixelsPerUnit = e.ppu;
                    s.spriteAlignment = (int)SpriteAlignment.Custom;
                    s.spritePivot = new Vector2(e.pivotX, e.pivotY);
                    s.spriteMeshType = SpriteMeshType.FullRect;
                    s.spriteGenerateFallbackPhysicsShape = false;
                    bool ui = e.kind == "ui"; // its pixels are already enlarged and it is shown at any size; the scene is shown one to one
                    s.mipmapEnabled = ui;
                    s.filterMode = ui ? FilterMode.Bilinear : FilterMode.Point;
                    s.alphaIsTransparency = true;
                    s.sRGBTexture = true;
                    s.wrapMode = e.name == Repeating ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                    importer.SetTextureSettings(s);
                    importer.maxTextureSize = 4096;
                    importer.textureCompression = TextureImporterCompression.Uncompressed; // compression smears single pixels
                    importer.SaveAndReimport();
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }

            Sprite[] sprites = entries.Select(e => AssetDatabase.LoadAssetAtPath<Sprite>(Art + "/" + e.name + ".png")).ToArray();
            string missing = string.Join(", ", entries.Where((e, i) => sprites[i] == null).Select(e => e.name));
            if (missing != "") throw new Exception("Sprites did not import: " + missing);

            Pack(Settings + "/Placeholder.spriteatlasv2", false, entries.Select((e, i) => (e, i)).Where(x => x.e.kind != "ui" && !Alone.Contains(x.e.name)).Select(x => (Object)sprites[x.i]).ToArray());
            Pack(Settings + "/Interface.spriteatlasv2", true, entries.Select((e, i) => (e, i)).Where(x => x.e.kind == "ui").Select(x => (Object)sprites[x.i]).ToArray());

            var bank = AssetDatabase.LoadAssetAtPath<SpriteBank>(BankPath);
            if (bank == null) { bank = ScriptableObject.CreateInstance<SpriteBank>(); AssetDatabase.CreateAsset(bank, BankPath); }
            bank.sprites = sprites;
            bank.lit = Paint("SpriteLit", "Universal Render Pipeline/2D/Sprite-Lit-Default");
            bank.unlit = Paint("SpriteUnlit", "Universal Render Pipeline/2D/Sprite-Unlit-Default");
            bank.flat = Paint("Flat", "VanDao/Flat");
            bank.flash = Paint("Flash", "VanDao/Flat");
            bank.flash.SetFloat("_Flash", 0.85f);
            bank.rain = Paint("Rain", "VanDao/Rain");
            bank.crisp = Paint("Crisp", "VanDao/Crisp");
            bank.mask = GraphicsSettings.defaultRenderPipeline == null ? null : GraphicsSettings.defaultRenderPipeline.default2DMaskMaterial; // the tide is cut with masks, and those made at run time bring no material along
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();
        }

        /// <summary>True when the drawn files have changed since the setup last ran, so an old scene is never built with new pictures.</summary>
        static bool Stale()
        {
            var bank = AssetDatabase.LoadAssetAtPath<SpriteBank>(BankPath);
            if (bank == null || bank.crisp == null || !File.Exists(ScenePath)) return true;
            var have = new System.Collections.Generic.HashSet<string>(bank.sprites.Where(s => s != null).Select(s => s.name));
            return !have.SetEquals(JsonUtility.FromJson<Sheet>(File.ReadAllText(Art + "/sprites.json")).sprites.Select(e => e.name));
        }

        static void Pack(string path, bool ui, Object[] pictures)
        {
            var atlas = new SpriteAtlasAsset();
            atlas.Add(pictures);
            SpriteAtlasAsset.Save(atlas, path);
            AssetDatabase.ImportAsset(path);
            var packer = (SpriteAtlasImporter)AssetImporter.GetAtPath(path);
            packer.packingSettings = new SpriteAtlasPackingSettings { enableRotation = false, enableTightPacking = false, enableAlphaDilation = true, padding = 8 };
            packer.textureSettings = new SpriteAtlasTextureSettings { generateMipMaps = ui, filterMode = ui ? FilterMode.Bilinear : FilterMode.Point, sRGB = true, readable = false, anisoLevel = 1 };
            TextureImporterPlatformSettings platform = packer.GetPlatformSettings("DefaultTexturePlatform");
            platform.maxTextureSize = 4096;
            platform.textureCompression = TextureImporterCompression.Uncompressed;
            packer.SetPlatformSettings(platform);
            packer.SaveAndReimport();
        }

        static Material Paint(string name, string shaderName)
        {
            string path = Settings + "/" + name + ".mat";
            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new Exception("Shader not found: " + shaderName);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            return m;
        }

        // ---- scene ----

        static SpriteBank bank;
        static CombatTuning tuning;

        static Transform Group(string name, Transform parent, Vector2 at = default)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            return t;
        }

        static SpriteRenderer Put(string sprite, Transform parent, Vector2 at, int order, bool lit = true)
        {
            SpriteRenderer r = bank.Make(sprite, parent, order, lit);
            r.transform.localPosition = at;
            return r;
        }

        static Light2D Lamp(Transform parent, Vector2 at, float radius, float intensity, Color color)
        {
            var light = Group("light", parent, at).gameObject.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.pointLightInnerRadius = 0.3f;
            light.pointLightOuterRadius = radius;
            light.falloffIntensity = 0.6f;
            light.intensity = intensity;
            light.color = color;
            light.targetSortingLayers = new[] { 0 };
            return light;
        }

        static Camera Eye(string name, Transform parent, Color background)
        {
            var cam = Group(name, parent).gameObject.AddComponent<Camera>();
            cam.transform.localPosition = new Vector3(0, 0, -10);
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 30;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            return cam;
        }

        /// <summary>A post with a hanging lantern. Returns the part that swings.</summary>
        static SpriteRenderer Lantern(Transform post, int order)
        {
            Put("lamp_post", post, Vector2.zero, order);
            return Put("lantern_lit", post, new Vector2(0.285f, 1.2f), order + 1, false);
        }

        [MenuItem("Van Dao/Rebuild scene")]
        public static void Rebuild()
        {
            bank = AssetDatabase.LoadAssetAtPath<SpriteBank>(BankPath);
            TextAsset Data(string file) => AssetDatabase.LoadAssetAtPath<TextAsset>(Home + "/Data/" + file) ?? throw new Exception("Missing data " + file);
            tuning = CombatTuning.Parse(Data("combat.p0.json").text);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            int Order(float y) => StageView.Order(tuning.Height, y);

            Transform place = Group("Ben Tro", null);
            var stage = place.gameObject.AddComponent<StageView>();
            stage.bank = bank;
            stage.view = Eye("Main Camera", null, new Color(0.05f, 0.06f, 0.10f));
            stage.view.tag = "MainCamera";
            stage.view.orthographicSize = StageView.HalfHeight;
            stage.view.transform.position = new Vector3(5, 5, -10);
            stage.view.gameObject.AddComponent<AudioListener>();

            stage.landing = Group("Landing only", place);
            stage.flats = Group("Reeds only", place);
            Put("ground", stage.landing, Vector2.zero, StageView.GroundOrder);
            stage.temple = Group("Temple only", place);
            FolkCatalog people = FolkCatalog.Parse(Data("folk.p1.json").text, tuning, NameCatalog.Parse(Data("names.p1.json").text));
            SearchDef search = people.Search;
            Put("ground_reeds", stage.flats, Vector2.zero, StageView.GroundOrder);
            stage.snags = search.Snags.Select(c => Put("snag", stage.flats, c.Position.ToUnityPoint(), Order(c.Position.Y))).ToArray();
            Put("ground_temple", stage.temple, Vector2.zero, StageView.GroundOrder);
            stage.pillars = people.Paths.Columns.Select(c => Put("column", stage.temple, c.Position.ToUnityPoint(), Order(c.Position.Y))).ToArray();
            stage.columns = tuning.Columns.Select(c => Put("column", stage.landing, c.Position.ToUnityPoint(), Order(c.Position.Y))).ToArray();
            stage.boat = Put("boat", place, new Vector2(2.7f, 9.55f), Order(9.6f)).transform;

            // Reeds stand in the water past the yard, thicker away from the boat.
            Transform bank2 = Group("Reeds", place);
            var random = new System.Random(5);
            float R(float a, float b) => a + (b - a) * (float)random.NextDouble();
            var spots = Enumerable.Range(0, 11).Select(i => new Vector2(6.6f + i * 1.65f + R(-0.4f, 0.4f), R(10.5f, 11.4f))).Concat(new[] { new Vector2(-4.7f, 8.8f), new Vector2(-3.4f, 9.1f), new Vector2(-2.1f, 8.75f), new Vector2(18.9f, 8.8f), new Vector2(20.2f, 9.0f), new Vector2(21.6f, 8.75f), new Vector2(22.9f, 9.1f), new Vector2(-1.6f, 11.1f), new Vector2(-4.0f, 11.3f) });
            stage.reeds = spots.Select((s, i) => { SpriteRenderer r = Put("reeds_" + i % 3, bank2, s, Order(s.y)); r.flipX = i % 2 == 1; return r.transform; }).ToArray();

            // Three bunches in front of each hiding place, and loose ones that hide nobody.
            stage.thickets = search.Spots.Select(s =>
            {
                Transform t = Group("Thicket", stage.flats, s.ToUnityPoint());
                for (int i = 0; i < 3; i++) Put("reeds_tall_" + i, t, new Vector2((i - 1) * 0.55f, -0.12f - 0.1f * (i % 2)), Order(s.Y - 0.12f) + 1 + i % 2).flipX = i == 1;
                return t;
            }).ToArray();
            for (int i = 0; i < 34; i++)
            {
                var at = new Vector2(R(-5.5f, 23.5f), R(-3.4f, 8.1f));
                bool inside = at.x > -0.3f && at.x < 18.3f && at.y > -0.3f;
                if (inside && (i % 3 != 0 || search.Spots.Any(s => (s.ToUnityPoint() - at).magnitude < 2) || (at - new Vector2(2.6f, 7)).magnitude < 2.5f)) continue;
                SpriteRenderer r = Put((inside || i % 2 == 0 ? "reeds_" : "reeds_tall_") + i % 3, stage.flats, at, Order(at.y));
                r.flipX = i % 2 == 1;
            }

            var warm = new Color(1, 0.72f, 0.40f);
            var posts = new[] { new Vector2(0.7f, 8.3f), new Vector2(16.6f, 8.2f) };
            Transform[] stands = posts.Select(p => Group("Lantern post", stage.landing, p)).ToArray();
            stage.lanterns = stands.Select((t, i) => Lantern(t, Order(posts[i].y)).transform).ToArray();
            stage.lanternLights = stands.Select(t => Lamp(t, new Vector2(0.28f, 0.7f), 5.2f, 1.35f, warm)).ToArray();

            // One lamp for each name. They hang from the same posts as the landing's lanterns.
            Vector2[] names = people.Paths.Lamps.Select(p => p.ToUnityPoint()).ToArray();
            Transform[] racks = names.Select(p => Group("Name lamp", stage.temple, p)).ToArray();
            stage.nameLamps = racks.Select((t, i) => Lantern(t, Order(names[i].y))).ToArray();
            stage.nameLights = racks.Select(t => Lamp(t, new Vector2(0.28f, 0.7f), 3.6f, 1.2f, warm)).ToArray();
            stage.nameHalos = racks.Select(t =>
            {
                SpriteRenderer h = Put("glow", t, new Vector2(0.285f, 0.92f), StageView.ArcOrder - 10, false);
                h.color = new Color(1, 0.70f, 0.36f, 0.30f);
                h.transform.localScale = Vector3.one * 0.55f;
                return h;
            }).ToArray();

            Transform lampStand = Group("Lamp with the white strip", stage.landing, tuning.Lamp.ToUnityPoint());
            stage.lamp = Lantern(lampStand, Order(tuning.Lamp.Y));
            stage.lampStrip = Put("strip", lampStand, new Vector2(-0.02f, 1.02f), Order(tuning.Lamp.Y) + 2).transform;
            stage.lampLight = Lamp(lampStand, new Vector2(0.28f, 0.7f), 5.4f, 1.5f, warm);
            stage.playerLight = Lamp(place, tuning.PlayerSpawn.ToUnityPoint(), 3.4f, 0.42f, new Color(1, 0.95f, 0.88f));
            stage.halos = stands.Concat(new[] { lampStand }).Select(t =>
            {
                SpriteRenderer h = Put("glow", t, new Vector2(0.285f, 0.92f), StageView.ArcOrder - 10, false);
                h.color = new Color(1, 0.70f, 0.36f, 0.30f);
                h.transform.localScale = Vector3.one * 0.62f;
                return h;
            }).ToArray();

            stage.sky = Group("Sky light", place).gameObject.AddComponent<Light2D>();
            stage.sky.lightType = Light2D.LightType.Global;
            stage.sky.intensity = 1;
            stage.sky.color = StageView.DuskSky;
            stage.sky.targetSortingLayers = new[] { 0 };

            stage.mist = new[] { 10.4f, -0.2f }.Select((y, i) =>
            {
                SpriteRenderer m = Put(Repeating, place, new Vector2(tuning.Width / 2, y), StageView.WeatherOrder + i);
                m.drawMode = SpriteDrawMode.Tiled;
                m.size = new Vector2(m.sprite.bounds.size.x * 5, m.sprite.bounds.size.y);
                m.color = new Color(1, 1, 1, i == 0 ? 0.75f : 0.5f);
                return m;
            }).ToArray();
            stage.rain = Rain(place);

            Transform fitting = Group("Portraits", null, new Vector2(200, 0));
            var portraits = fitting.gameObject.AddComponent<PortraitStage>();
            portraits.bank = bank;
            portraits.view = Eye("Portrait camera", fitting, new Color(0.13f, 0.16f, 0.22f));
            portraits.view.enabled = false;
            Lamp(fitting, new Vector2(-1.2f, 2.2f), 5, 0.75f, new Color(1, 0.86f, 0.66f));

            var hud = new GameObject("HUD").AddComponent<Hud>();
            var root = new GameObject("Game").AddComponent<GameRoot>();
            root.sfx = root.gameObject.AddComponent<Sfx>();
            root.stage = stage;
            root.portraits = portraits;
            root.hud = hud;
            root.combat = Data("combat.p0.json");
            root.abilities = Data("abilities.p0.json");
            root.cosmetics = Data("cosmetics.p0.json");
            root.text = Data("text.vi.json");
            root.names = Data("names.p1.json");
            root.folk = Data("folk.p1.json");
            root.items = Data("items.p1.json");

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new Exception("Could not save " + ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("Scene ready: " + ScenePath);
        }

        public static void SetupAndBuild() { All(); Build(); }

        static Vector2 ToUnityPoint(this Core.Vec2 v) => new Vector2(v.X, v.Y);

        static MeshRenderer Rain(Transform parent)
        {
            const int Drops = 520;
            string path = Settings + "/Rain.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool fresh = mesh == null;
            if (fresh) mesh = new Mesh { name = "Rain" };
            var random = new System.Random(9);
            var v = new Vector3[Drops * 4];
            var start = new Vector2[Drops * 4];
            var shape = new Vector2[Drops * 4];
            var index = new int[Drops * 6];
            for (int i = 0; i < Drops; i++)
            {
                var s = new Vector2((float)random.NextDouble(), (float)random.NextDouble());
                var k = new Vector2(9.5f + (float)random.NextDouble() * 5, 0.22f + (float)random.NextDouble() * 0.24f);
                for (int c = 0; c < 4; c++) { v[i * 4 + c] = new Vector3(c % 2, c / 2, 0); start[i * 4 + c] = s; shape[i * 4 + c] = k; }
                int n = i * 6, a = i * 4;
                index[n] = a; index[n + 1] = a + 2; index[n + 2] = a + 1; index[n + 3] = a + 1; index[n + 4] = a + 2; index[n + 5] = a + 3;
            }
            mesh.Clear();
            mesh.vertices = v;
            mesh.uv = start;
            mesh.uv2 = shape;
            mesh.triangles = index;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 60);
            if (fresh) AssetDatabase.CreateAsset(mesh, path); else EditorUtility.SetDirty(mesh);
            GameObject go = Group("Rain", parent).gameObject;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = bank.rain;
            r.sortingOrder = StageView.WeatherOrder + 5;
            return r;
        }

        // ---- build ----

        /// <summary>Windows Player with the automatic checks compiled in. No profiler attached, so its timing is the one a player gets.</summary>
        [MenuItem("Van Dao/Build Windows player")]
        public static void Build()
        {
            if (Stale()) All();
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath }, locationPathName = "Build/" + (Environment.GetEnvironmentVariable("VANDAO_BUILD") ?? "Windows") + "/VanDao.exe", target = BuildTarget.StandaloneWindows64, targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None, extraScriptingDefines = new[] { "VANDAO_DEV" }
            });
            Debug.Log("Build " + report.summary.result + ", " + report.summary.totalErrors + " errors, " + report.summary.totalSize / 1048576 + " MB, " + report.summary.totalTime);
            if (report.summary.result != BuildResult.Succeeded) throw new Exception("Build failed");
        }
    }
}
