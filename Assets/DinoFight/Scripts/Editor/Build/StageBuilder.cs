using System;
using System.IO;
using DinoFight.Audio;
using DinoFight.CameraRig;
using DinoFight.Data;
using DinoFight.EditorTools.Voxels;
using DinoFight.Match;
using DinoFight.Stage;
using DinoFight.Vfx;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DinoFight.EditorTools
{
    /// <summary>Monta los tres escenarios de combate: isla jugable en primer plano y mundo 3D detrás.</summary>
    internal static class StageBuilder
    {
        private static readonly Vector3 TopFront = new(0.5f, 1f, 0.28f);
        // Las plataformas quedan casi por detrás del plano de juego para no tapar a quien las atraviesa.
        private static readonly Vector3 PlatformPivot = new(0.5f, 1f, 0.15f);

        public static void Run()
        {
            Build(0, Jungle);
            Build(1, Volcano);
            Build(2, Glacier);
        }

        private static void Build(int index, Action<Transform, MatchController> decorate)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var core = (GameObject)PrefabUtility.InstantiatePrefab(AssetKit.Load<GameObject>(BattleCoreBuilder.Path));
            var match = core.GetComponentInChildren<MatchController>();
            Transform world = new GameObject("World").transform;
            decorate(world, match);
            EditorSceneManager.SaveScene(scene, $"{ProjectPaths.Scenes}/{DataBuilder.StageScenes[index]}.unity");
            CaptureThumbnail(index, core.GetComponentInChildren<BattleCamera>().GetComponent<Camera>());
        }

        // ---------------------------------------------------------------- escenarios

        private static void Jungle(Transform world, MatchController match)
        {
            Collider floor = MainIsland(world, 17f, 34, 48, BiomePalette.Jungle, 11, false, true, 1f);
            Mesh log = SceneKit.Mesh("Jungle_Log", () => VoxelModels.LogPlatform(30, BiomePalette.Jungle, 2), SceneKit.Voxel, PlatformPivot);
            Platform(world, log, new Vector3(-5.2f, 1.75f, 0f), 3.75f);
            Platform(world, log, new Vector3(5.2f, 1.75f, 0f), 3.75f);
            GameObject moving = Platform(world, log, new Vector3(-4.2f, 3.5f, 0f), 3.75f);
            AssetKit.Wire(moving.AddComponent<MovingPlatform>(), ("travel", new Vector2(8.4f, 0f)), ("period", 11f));
            Arena(world, match, floor, 4f);
            JungleScenery(world);
        }

        /// <summary>Ambiente selvático, compartido con el menú principal.</summary>
        public static void JungleScenery(Transform world)
        {
            BiomePalette palette = BiomePalette.Jungle;
            Mesh[] trees = { SceneKit.Mesh("Jungle_TreeA", () => VoxelModels.BroadleafTree(palette, 3)), SceneKit.Mesh("Jungle_TreeB", () => VoxelModels.BroadleafTree(palette, 8)) };
            Mesh[] palms = { SceneKit.Mesh("Jungle_PalmA", () => VoxelModels.Palm(palette, 4)), SceneKit.Mesh("Jungle_PalmB", () => VoxelModels.Palm(palette, 9)) };
            Mesh rock = SceneKit.Mesh("Jungle_Rock", () => VoxelModels.Rock(palette, 6, true));
            Mesh fern = SceneKit.Mesh("Jungle_Fern", () => VoxelModels.Fern(palette, 2), 0.09f);
            Mesh flowers = SceneKit.Mesh("Jungle_Flowers", () => VoxelModels.Flowers(palette, 5), 0.1f);
            Mesh nest = SceneKit.Mesh("Nest", () => VoxelModels.Nest(1), 0.1f);

            Tree(trees[0], world, new Vector3(-6.4f, 0f, 3.1f), 20f, 0.85f);
            Tree(palms[0], world, new Vector3(6.2f, 0f, 3.2f), 0f, 0.8f);
            Tree(palms[1], world, new Vector3(7.4f, 0f, 2.2f), 140f, 0.62f);
            SceneKit.Prop(rock, world, new Vector3(-4f, 0f, 3.2f), 30f, 0.7f);
            SceneKit.Prop(nest, world, new Vector3(3.3f, 0f, 2.8f));
            foreach ((float x, float z, float turn) in new[] { (-7.4f, 1.6f, 0f), (-5.1f, 2.4f, 60f), (-1.8f, 3.4f, 20f), (1.2f, 3.6f, 90f), (5f, 2.3f, 40f), (7.7f, 1.3f, 10f) })
                SceneKit.Prop(fern, world, new Vector3(x, 0f, z), turn, 0.7f);
            foreach (float x in new[] { -6.6f, -2.9f, 0.1f, 2.2f, 4.3f, 6.9f })
                SceneKit.Prop(flowers, world, new Vector3(x, 0f, 1.6f + Mathf.Abs(x) % 1.3f), x * 40f, 0.75f, false);

            // Islas vecinas, una con costillar fósil.
            Mesh small = SceneKit.Mesh("Jungle_Islet", () => VoxelModels.Island(64, 30, 40, palette, 23, false, false), 0.16f, new Vector3(0.5f, 1f, 0.5f));
            Mesh ribs = SceneKit.Mesh("Ribcage", () => VoxelModels.Ribcage(3), 0.11f);
            foreach ((float x, float y, float z, int kind) in new[] { (-14.5f, -2f, 14f, 0), (15f, 0.5f, 17f, 1), (-3f, -3.6f, 24f, 2), (-24f, 3f, 30f, 1), (25f, 5f, 36f, 0) })
            {
                GameObject islet = SceneKit.Prop(small, world, new Vector3(x, y, z), x * 7f, 1f, false);
                if (kind == 2) SceneKit.Prop(ribs, islet.transform, new Vector3(0f, -0.3f, 0f), 25f, 1f, false);
                else
                {
                    SceneKit.Prop(trees[kind], islet.transform, new Vector3(-1.6f, 0f, 0.4f), 50f, 0.9f, false);
                    SceneKit.Prop(palms[kind], islet.transform, new Vector3(2.2f, 0f, -0.6f), 0f, 0.8f, false);
                }
                SceneKit.Sway(islet, new Vector3(0f, 0.25f, 0f), Vector3.zero, 7f + z * 0.1f);
            }

            Mesh hills = SceneKit.Mesh("Jungle_Hills", () => VoxelModels.Mountains(150, 26, 34, palette.Leaf, palette.Top, 0.62f, 5), 0.9f, new Vector3(0.5f, 0f, 0f), true);
            SceneKit.Prop(hills, world, new Vector3(0f, -8f, 58f), 0f, 1f, false);
            Mesh volcano = SceneKit.Mesh("Jungle_FarVolcano", () => VoxelModels.VolcanoCone(new BiomePalette
            {
                Rock = new Ramp("#5a5a86", "#6c6c96", "#8484a8", "#a0a0bc"), Accent = BiomePalette.Volcano.Accent
            }, 4, false), 0.62f, new Vector3(0.5f, 0f, 0f), true);
            SceneKit.Prop(volcano, world, new Vector3(24f, -8f, 84f), 0f, 1f, false);
            Clouds(world, new Ramp("#c8d4ec", "#e4ecf8", "#ffffff"), 9f);
            SceneKit.Liquid(world, "JungleSea", -8f, "#2a6a9c", "#3a8cba", "#6cc0dc", "#e8fbff", 1f, new Vector2(0.25f, 0.1f));

            SceneKit.Sun(world, new Vector3(46f, -32f, 0f), SceneKit.Hex("#fff0cc"), 1.5f);
            SceneKit.Atmosphere("Jungle", m => Sky(m, "#3f86d8", "#8cc8f0", "#ffeec4", "#fff6d0", new Vector3(-0.35f, 0.32f, 1f), 0.07f, 0f, "#00000000"),
                "#9cc4ee", "#8fa890", "#5a5a50", "#bfe0ee", 26f, 130f);
            SceneKit.PostProcess(world, "Jungle", 0.5f, 10f, 26f, Color.white);
            SceneKit.Motes(world, "Pollen", new Vector3(0f, 3f, 0f), new Vector3(22f, 9f, 8f), new Vector3(0.35f, 0.12f, 0f), 7f, 7f, 0.06f, SceneKit.Hex("#fff6b0"), SceneKit.Hex("#d8ff9c"), true);
        }

        private static void Volcano(Transform world, MatchController match)
        {
            BiomePalette palette = BiomePalette.Volcano;
            Collider floor = MainIsland(world, 14.5f, 34, 48, palette, 5, true, false, 1f);
            Mesh slab = SceneKit.Mesh("Volcano_Slab", () => VoxelModels.SlabPlatform(26, palette, 4, true, false), SceneKit.Voxel, PlatformPivot);
            foreach (Vector3 spot in new[] { new Vector3(-4.6f, 1.75f, 0f), new Vector3(4.6f, 1.75f, 0f), new Vector3(0f, 3.4f, 0f) }) Platform(world, slab, spot, 3.25f);
            Arena(world, match, floor, 3.6f);
            Hazards(world, match, PrefabBuilder.MeteorPath, VfxId.Explosion, SoundCue.Explosion, 4.2f);

            Mesh basalt = SceneKit.Mesh("Volcano_Basalt", () => VoxelModels.BasaltColumns(palette, 7, true));
            Mesh dead = SceneKit.Mesh("Volcano_DeadTree", () => VoxelModels.DeadTree(palette, 6));
            Mesh rock = SceneKit.Mesh("Volcano_Rock", () => VoxelModels.Rock(palette, 3, false));
            Mesh ribs = SceneKit.Mesh("Ribcage", () => VoxelModels.Ribcage(3), 0.11f);
            SceneKit.Prop(basalt, world, new Vector3(-5f, 0f, 3.3f), 0f, 0.62f);
            SceneKit.Prop(dead, world, new Vector3(4.8f, 0f, 3.1f), 20f, 0.8f);
            SceneKit.Prop(rock, world, new Vector3(2.8f, 0f, 3.4f), 60f, 0.7f);
            SceneKit.Prop(ribs, world, new Vector3(-0.8f, -0.2f, 3.4f), 8f, 0.62f);

            Mesh islet = SceneKit.Mesh("Volcano_Islet", () => VoxelModels.Island(64, 30, 40, palette, 31, true, false), 0.16f, new Vector3(0.5f, 1f, 0.5f));
            foreach ((float x, float y, float z) in new[] { (-14f, -2.5f, 13f), (14.5f, -1f, 16f), (-22f, 1.5f, 32f), (23f, 3f, 34f) })
            {
                GameObject rockIsle = SceneKit.Prop(islet, world, new Vector3(x, y, z), x * 9f, 1f, false);
                SceneKit.Prop(basalt, rockIsle.transform, new Vector3(-1f, -0.2f, 0f), 30f, 1.1f, false);
                SceneKit.Prop(dead, rockIsle.transform, new Vector3(2.4f, 0f, -0.4f), 0f, 0.9f, false);
            }
            Mesh cone = SceneKit.Mesh("Volcano_Cone", () => VoxelModels.VolcanoCone(palette, 9, true), 0.75f, new Vector3(0.5f, 0f, 0f), true);
            SceneKit.Prop(cone, world, new Vector3(3f, -8f, 48f), 0f, 1f, false);
            Mesh ridge = SceneKit.Mesh("Volcano_Ridge", () => VoxelModels.Mountains(150, 26, 34, palette.Rock, palette.Top, 0.8f, 8), 0.95f, new Vector3(0.5f, 0f, 0f), true);
            SceneKit.Prop(ridge, world, new Vector3(0f, -8f, 74f), 0f, 1f, false);
            Clouds(world, new Ramp("#4a2c3c", "#6a3a44", "#94504a"), 13f);
            SceneKit.Liquid(world, "Lava", -6.2f, "#8c1f14", "#d9401a", "#ff8a26", "#ffe27a", 1.9f, new Vector2(0.16f, 0.07f));

            SceneKit.Sun(world, new Vector3(40f, 28f, 0f), SceneKit.Hex("#ffc49a"), 1.25f);
            SceneKit.PointLight(world, new Vector3(-6f, -3.5f, -2.5f), SceneKit.Hex("#ff6a2a"), 30f, 11f);
            SceneKit.PointLight(world, new Vector3(6f, -3.5f, -2.5f), SceneKit.Hex("#ff6a2a"), 30f, 11f);
            SceneKit.Atmosphere("Volcano", m => Sky(m, "#23152e", "#6a2838", "#e0683a", "#ffd890", new Vector3(0.4f, 0.24f, 1f), 0.06f, 0.35f, "#00000000"),
                "#8c6a86", "#9c5c50", "#c04a26", "#8a3a36", 26f, 125f);
            SceneKit.PostProcess(world, "Volcano", 0.85f, 8f, 28f, SceneKit.Hex("#fff4ec"));
            SceneKit.Motes(world, "Embers", new Vector3(0f, 0f, 3f), new Vector3(28f, 12f, 14f), new Vector3(0.4f, 1.4f, 0f), 26f, 5f, 0.08f, SceneKit.Hex("#ffd060"), SceneKit.Hex("#ff5a1f"), true);
        }

        private static void Glacier(Transform world, MatchController match)
        {
            BiomePalette palette = BiomePalette.Glacier;
            Collider floor = MainIsland(world, 17.5f, 34, 48, palette, 17, false, false, 0.14f);
            Mesh slab = SceneKit.Mesh("Glacier_Slab", () => VoxelModels.SlabPlatform(32, palette, 9, false, true), SceneKit.Voxel, PlatformPivot);
            foreach (Vector3 spot in new[] { new Vector3(-3.9f, 1.75f, 0f), new Vector3(3.9f, 1.75f, 0f) }) Platform(world, slab, spot, 4f);
            Arena(world, match, floor, 4.2f);
            Hazards(world, match, PrefabBuilder.IciclePath, VfxId.IceBurst, SoundCue.IceBreak, 4.8f);

            Mesh pine = SceneKit.Mesh("Glacier_Pine", () => VoxelModels.Pine(palette, 4));
            Mesh crystal = SceneKit.Mesh("Glacier_Crystal", () => VoxelModels.Crystal(palette, 6));
            Mesh igloo = SceneKit.Mesh("Glacier_Igloo", () => VoxelModels.Igloo(palette, 2), 0.1f);
            Mesh rock = SceneKit.Mesh("Glacier_Rock", () => VoxelModels.Rock(palette, 9, true));
            Tree(pine, world, new Vector3(-7f, 0f, 3f), 0f, 0.8f);
            Tree(pine, world, new Vector3(-5.6f, 0f, 3.7f), 90f, 0.6f);
            Tree(pine, world, new Vector3(7.4f, 0f, 2.9f), 45f, 0.72f);
            SceneKit.Prop(igloo, world, new Vector3(4.4f, 0f, 3.1f), -12f, 0.85f);
            SceneKit.Prop(crystal, world, new Vector3(-2.6f, 0f, 3.5f), 10f, 0.5f);
            SceneKit.Prop(rock, world, new Vector3(1f, 0f, 3.7f), 0f, 0.6f);

            Mesh islet = SceneKit.Mesh("Glacier_Islet", () => VoxelModels.Island(64, 30, 40, palette, 41, false, false), 0.16f, new Vector3(0.5f, 1f, 0.5f));
            foreach ((float x, float y, float z) in new[] { (-14.5f, -1.5f, 15f), (15.5f, 0.5f, 18f), (-2f, -3.4f, 26f), (25f, 4f, 36f), (-25f, 3f, 34f) })
            {
                GameObject floe = SceneKit.Prop(islet, world, new Vector3(x, y, z), x * 5f, 1f, false);
                SceneKit.Prop(pine, floe.transform, new Vector3(-1.4f, 0f, 0.2f), 0f, 0.9f, false);
                SceneKit.Prop(crystal, floe.transform, new Vector3(1.8f, -0.1f, 0f), 30f, 0.8f, false);
                SceneKit.Sway(floe, new Vector3(0f, 0.2f, 0f), Vector3.zero, 8f + z * 0.1f);
            }
            Mesh peaks = SceneKit.Mesh("Glacier_Peaks", () => VoxelModels.Mountains(150, 36, 34, palette.Rock, palette.Top, 0.34f, 12), 0.95f, new Vector3(0.5f, 0f, 0f), true);
            SceneKit.Prop(peaks, world, new Vector3(0f, -9f, 60f), 0f, 1f, false);
            Clouds(world, new Ramp("#6c86b8", "#93add4", "#c4daf0"), 14f);
            SceneKit.Liquid(world, "GlacierSea", -7f, "#17406c", "#23608c", "#4aa0c0", "#dffaff", 1f, new Vector2(0.12f, 0.05f));

            SceneKit.Sun(world, new Vector3(42f, -26f, 0f), SceneKit.Hex("#dce8ff"), 1.1f);
            SceneKit.Atmosphere("Glacier", m => Sky(m, "#142650", "#3a62a0", "#a8d4ea", "#f4fbff", new Vector3(0.42f, 0.36f, 1f), 0.05f, 0.7f, "#46e8b0"),
                "#7c9cd0", "#6480a8", "#4c6c90", "#7ba4c8", 28f, 135f);
            SceneKit.PostProcess(world, "Glacier", 0.55f, 6f, 28f, SceneKit.Hex("#f4f9ff"));
            SceneKit.Motes(world, "Snow", new Vector3(0f, 5f, 2f), new Vector3(30f, 14f, 14f), new Vector3(-0.6f, -1.1f, 0f), 34f, 7f, 0.08f, Color.white, SceneKit.Hex("#cfe8ff"), false);
        }

        // ---------------------------------------------------------------- piezas jugables

        private static Collider MainIsland(Transform world, float width, int height, int depth, BiomePalette palette, int seed, bool cracks, bool fossil, float grip)
        {
            int voxels = Mathf.RoundToInt(width / SceneKit.Voxel);
            string biome = palette == BiomePalette.Jungle ? "Jungle" : palette == BiomePalette.Volcano ? "Volcano" : "Glacier";
            Mesh mesh = SceneKit.Mesh(biome + "_Island", () => VoxelModels.Island(voxels, height, depth, palette, seed, cracks, fossil), SceneKit.Voxel, TopFront);
            GameObject island = SceneKit.Prop(mesh, world, Vector3.zero);
            island.name = "Main Island";
            BoxCollider box = SceneKit.Ground(island, width - 0.3f, 0.75f, false);
            if (grip < 1f) AssetKit.Wire(island.AddComponent<SurfaceGrip>(), ("value", grip));
            return box;
        }

        private static GameObject Platform(Transform world, Mesh mesh, Vector3 position, float width)
        {
            GameObject platform = SceneKit.Prop(mesh, world, position);
            platform.name = "Platform";
            SceneKit.Ground(platform, width, 0.3f, true);
            return platform;
        }

        private static void Arena(Transform world, MatchController match, Collider floor, float startX)
        {
            GameObject root = SceneKit.Empty("Arena", world);
            Transform Point(string name, float x, float y) => SceneKit.Empty(name, root.transform, new Vector3(x, y, 0f)).transform;
            var arena = AssetKit.Wire(root.AddComponent<BattleArena>(),
                ("startPoints", new[] { Point("Start 1", -startX, 0f), Point("Start 2", startX, 0f), Point("Start 3", -startX * 0.36f, 0f), Point("Start 4", startX * 0.36f, 0f) }),
                ("respawnPoints", new[] { Point("Respawn 1", -1.7f, 5f), Point("Respawn 2", 1.7f, 5f), Point("Respawn 3", -4.6f, 5f), Point("Respawn 4", 4.6f, 5f) }),
                ("mainFloor", floor), ("blastZone", new Rect(-14f, -7f, 28f, 20f)), ("cameraZone", new Rect(-10f, -2.5f, 20f, 11f)));
            AssetKit.Wire(match, ("arena", arena));
        }

        private static void Hazards(Transform world, MatchController match, string prefab, VfxId effect, SoundCue cue, float interval)
        {
            var spawner = AssetKit.Wire(SceneKit.Empty("Hazards", world).AddComponent<HazardSpawner>(),
                ("prefabs", new[] { PrefabBuilder.Component<FallingHazard>(prefab) }), ("rangeX", new Vector2(-6.5f, 6.5f)), ("spawnHeight", 10f),
                ("interval", interval), ("warningTime", 0.9f), ("warningPrefab", PrefabBuilder.Component<SpriteRenderer>(PrefabBuilder.WarningPath)),
                ("vfx", match.transform.root.GetComponentInChildren<VfxLibrary>()), ("impactEffect", effect),
                ("audioChannel", DataBuilder.Channel), ("impactCue", cue));
            AssetKit.Wire(match, ("hazards", spawner));
        }

        private static void Tree(Mesh mesh, Transform world, Vector3 position, float turn, float scale) =>
            SceneKit.Sway(SceneKit.Prop(mesh, world, position, turn, scale), Vector3.zero, new Vector3(0f, 0f, 1.1f), 5f + scale);

        private static void Clouds(Transform world, Ramp ramp, float height)
        {
            string biome = "Cloud_" + ColorUtility.ToHtmlStringRGB(ramp.At(0f));
            Mesh[] clouds = { SceneKit.Mesh(biome + "A", () => VoxelModels.Cloud(ramp, 3), 0.28f), SceneKit.Mesh(biome + "B", () => VoxelModels.Cloud(ramp, 11), 0.28f) };
            for (int i = 0; i < 9; i++)
            {
                float x = -48f + i * 12f, z = 30f + i * 7 % 23;
                GameObject cloud = SceneKit.Prop(clouds[i % 2], world, new Vector3(x, height + i * 5 % 7 - 2f, z), 0f, 0.8f + i % 3 * 0.25f, false);
                SceneKit.Sway(cloud, new Vector3(3f, 0f, 0f), Vector3.zero, 40f + i * 3f);
            }
        }

        private static void Sky(Material sky, string top, string middle, string bottom, string sun, Vector3 direction, float size, float stars, string aurora)
        {
            sky.SetColor("_Top", SceneKit.Hex(top));
            sky.SetColor("_Middle", SceneKit.Hex(middle));
            sky.SetColor("_Bottom", SceneKit.Hex(bottom));
            sky.SetColor("_SunColor", SceneKit.Hex(sun));
            sky.SetVector("_SunDirection", direction);
            sky.SetFloat("_SunSize", size);
            sky.SetFloat("_Stars", stars);
            sky.SetColor("_Aurora", SceneKit.Hex(aurora));
        }

        // ---------------------------------------------------------------- miniaturas

        private static void CaptureThumbnail(int index, Camera camera)
        {
            const int width = 160, height = 90;
            AssetKit.EnsureFolder(ProjectPaths.Thumbnails);
            string path = $"{ProjectPaths.Thumbnails}/{DataBuilder.StageScenes[index]}.png";
            camera.transform.SetPositionAndRotation(new Vector3(0f, 4.6f, -21f), Quaternion.Euler(6f, 0f, 0f));
            File.WriteAllBytes(path, Snapshot(camera, width, height));
            AssetDatabase.ImportAsset(path);
            ArtImporter.ImportSingle(path, Vector4.zero, Vector2.one * 0.5f);
            AssetKit.Wire(AssetKit.Load<StageDefinition>($"{ProjectPaths.Data}/Stages/{DataBuilder.StageScenes[index]}.asset"), ("thumbnail", AssetKit.Load<Sprite>(path)));
        }

        public static byte[] Snapshot(Camera camera, int width, int height)
        {
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture previous = RenderTexture.active;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            camera.targetTexture = null;
            RenderTexture.active = previous;
            byte[] png = image.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(image);
            target.Release();
            return png;
        }
    }
}
