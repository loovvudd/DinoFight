using System;
using System.Linq;
using DinoFight.Audio;
using DinoFight.Core;
using DinoFight.EditorTools.Voxels;
using DinoFight.Fighters;
using DinoFight.Items;
using DinoFight.Stage;
using DinoFight.Vfx;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace DinoFight.EditorTools
{
    /// <summary>Prefabs reutilizables: luchador, objetos, peligros, efectos y sonido.</summary>
    internal static class PrefabBuilder
    {
        public const string FighterPath = ProjectPaths.Prefabs + "/Fighter.prefab";
        public const string PickupPath = ProjectPaths.Prefabs + "/ItemPickup.prefab";
        public const string EffectPath = ProjectPaths.Prefabs + "/FlipbookEffect.prefab";
        public const string VfxPath = ProjectPaths.Prefabs + "/VfxLibrary.prefab";
        public const string AudioPath = ProjectPaths.Prefabs + "/AudioPlayer.prefab";
        public const string WarningPath = ProjectPaths.Prefabs + "/HazardWarning.prefab";
        public const string MeteorPath = ProjectPaths.Prefabs + "/Meteor.prefab";
        public const string IciclePath = ProjectPaths.Prefabs + "/Icicle.prefab";

        public const string WaterPath = ProjectPaths.Prefabs + "/WaterBall.prefab";
        public const string BonePath = ProjectPaths.Prefabs + "/BoneBoomerang.prefab";
        public const string QuakePath = ProjectPaths.Prefabs + "/QuakeWave.prefab";
        public const string BombPath = ProjectPaths.Prefabs + "/VolcanicEgg.prefab";
        public const string BonesPath = ProjectPaths.Prefabs + "/OrbitingBones.prefab";

        public static void Run()
        {
            AssetKit.EnsureFolder(ProjectPaths.Prefabs);
            BuildFighter();
            BuildPickup();
            BuildVfx();
            BuildAudio();
            BuildHazards();
            BuildItemProps();
        }

        /// <summary>Las fichas de ataque los referencian, así que se crean antes que ellas.</summary>
        public static void BuildProjectiles()
        {
            AssetKit.EnsureFolder(ProjectPaths.Prefabs);
            BuildProjectile(WaterPath, "water", 10f, 0.4f, 0.85f, false);
            BuildProjectile(QuakePath, "quake", 8f, 0.5f, 0.42f, true);
            BuildProjectile(BonePath, "boomerang", 10f, 0.45f, 1.5f, false, returns: true);
        }

        private static void BuildProjectile(string path, string strip, float speed, float radius, float lifetime, bool hugsGround, bool returns = false)
        {
            var root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
            Sprite[] frames = AssetKit.LoadSprites($"{ProjectPaths.Art}/Vfx/{strip}.png");
            SpriteRenderer renderer = SceneKit.SpriteObject(SceneKit.Empty("Sprite", root.transform, new Vector3(0f, 0f, -0.35f)), frames[0], SceneKit.Glow, 3);
            AssetKit.Wire(root.AddComponent<Projectile>(), ("sprite", renderer), ("frames", frames), ("speed", speed), ("radius", radius),
                ("lifetime", lifetime), ("hugsGround", hugsGround), ("returns", returns));
            Save(root, path);
        }

        private static void BuildItemProps()
        {
            var bomb = new GameObject("VolcanicEgg");
            SpriteRenderer egg = SceneKit.SpriteObject(SceneKit.Empty("Sprite", bomb.transform, new Vector3(0f, 0f, -0.35f)),
                AssetKit.Load<Sprite>(ProjectPaths.Art + "/Items/bomb.png"), SceneKit.Glow, 3);
            AssetKit.Wire(bomb.AddComponent<TimedBomb>(), ("sprite", egg));
            Save(bomb, BombPath);

            var orbit = new GameObject("OrbitingBones");
            SpriteRenderer[] bones = Enumerable.Range(0, 3).Select(i => SceneKit.SpriteObject(SceneKit.Empty("Bone", orbit.transform),
                AssetKit.Load<Sprite>(ProjectPaths.Art + "/Items/bone.png"), SceneKit.Glow, 3)).ToArray();
            AssetKit.Wire(orbit.AddComponent<OrbitingBones>(), ("bones", bones));
            Save(orbit, BonesPath);
        }

        public static T Component<T>(string path) where T : Component => AssetKit.Load<GameObject>(path).GetComponent<T>();

        public static GameObject Save(GameObject root, string path)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static void BuildFighter()
        {
            var root = new GameObject("Fighter");
            var motor = root.AddComponent<FighterMotor>();
            var fighter = root.AddComponent<Fighter>();
            var hitbox = root.AddComponent<AttackHitbox>();

            GameObject hurtbox = SceneKit.Empty("Hurtbox", root.transform, new Vector3(0f, 0.5f, 0f));
            hurtbox.layer = LayerMask.NameToLayer(Layers.HurtboxName);
            var box = hurtbox.AddComponent<BoxCollider>();
            box.size = new Vector3(0.75f, 1f, 0.6f);
            box.isTrigger = true;
            var body = hurtbox.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            GameObject visual = SceneKit.Empty("Visual", root.transform, new Vector3(0f, 0f, -0.3f));
            visual.AddComponent<FixedStepInterpolator>();
            GameObject squash = SceneKit.Empty("Squash", visual.transform);
            GameObject sprite = SceneKit.Empty("Body", squash.transform);
            Sprite idle = AssetKit.LoadSprites(ProjectPaths.Characters + "/doux.png").First(s => s.name == "idle_00");
            SpriteRenderer bodyRenderer = SceneKit.SpriteObject(sprite, idle, SceneKit.Fighter, 1);
            bodyRenderer.shadowCastingMode = ShadowCastingMode.On;
            Sprite[] frames = AssetKit.LoadSprites(ProjectPaths.Art + "/Vfx/shield.png");
            GameObject shield = SceneKit.Empty("Shield", visual.transform, new Vector3(0f, 0.6f, -0.1f));
            SpriteRenderer shieldRenderer = SceneKit.SpriteObject(shield, frames[0], SceneKit.Glow, 2);
            shieldRenderer.enabled = false;
            var view = AssetKit.Wire(visual.AddComponent<FighterView>(), ("body", bodyRenderer), ("shield", shieldRenderer),
                ("shieldFrames", frames), ("squashPivot", squash.transform));
            AssetKit.Wire(fighter, ("motor", motor), ("view", view), ("hitbox", hitbox));
            Save(root, FighterPath);
        }

        private static void BuildPickup()
        {
            var root = new GameObject("ItemPickup");
            GameObject icon = SceneKit.Empty("Icon", root.transform);
            SpriteRenderer renderer = SceneKit.SpriteObject(icon, AssetKit.Load<Sprite>(ProjectPaths.Art + "/Items/meat.png"), SceneKit.Glow, 1);
            renderer.shadowCastingMode = ShadowCastingMode.On;
            AssetKit.Wire(root.AddComponent<ItemPickup>(), ("icon", renderer));
            Save(root, PickupPath);
        }

        private static void BuildVfx()
        {
            var effect = new GameObject("FlipbookEffect");
            Sprite[] first = AssetKit.LoadSprites(ProjectPaths.Art + "/Vfx/hit_light.png");
            SpriteRenderer renderer = SceneKit.SpriteObject(effect, first[0], SceneKit.Glow, 5);
            AssetKit.Wire(effect.AddComponent<FlipbookEffect>(), ("sprite", renderer));
            Save(effect, EffectPath);

            var library = new GameObject("VfxLibrary");
            (VfxId id, string file, float fps, float scale)[] entries =
            {
                (VfxId.HitLight, "hit_light", 22, 1f), (VfxId.HitHeavy, "hit_heavy", 22, 1.1f), (VfxId.GuardHit, "guard_hit", 20, 1f),
                (VfxId.Parry, "parry", 20, 1.2f), (VfxId.Dust, "dust", 16, 1f), (VfxId.JumpRing, "jump_ring", 18, 1f), (VfxId.KnockOut, "ko", 18, 1.5f),
                (VfxId.Sparkle, "sparkle", 16, 1.1f), (VfxId.Poison, "poison", 14, 1.1f), (VfxId.Explosion, "explosion", 18, 1.1f),
                (VfxId.IceBurst, "ice_burst", 18, 1.1f), (VfxId.EggShell, "egg_shell", 16, 1f),
                (VfxId.Splash, "splash", 20, 0.8f), (VfxId.Fangs, "fangs", 18, 0.65f), (VfxId.Rubble, "rubble", 18, 1f), (VfxId.Bolt, "bolt", 18, 0.9f),
                (VfxId.Roar, "roar", 18, 0.8f), (VfxId.FrostBreath, "frost_breath", 18, 1f), (VfxId.Shadow, "shadow", 18, 1.2f)
            };
            AssetKit.Wire(library.AddComponent<VfxLibrary>(),
                ("effectPrefab", Component<FlipbookEffect>(EffectPath)),
                ("entries", entries.Select(e => new (string, object)[]
                {
                    ("id", e.id), ("frames", AssetKit.LoadSprites($"{ProjectPaths.Art}/Vfx/{e.file}.png")), ("framesPerSecond", e.fps), ("scale", e.scale)
                }).ToArray()));
            Save(library, VfxPath);
        }

        private static void BuildAudio()
        {
            var root = new GameObject("AudioPlayer");
            AssetKit.Wire(root.AddComponent<AudioPlayer>(), ("channel", DataBuilder.Channel), ("bank", DataBuilder.Bank), ("settings", DataBuilder.Settings));
            Save(root, AudioPath);
        }

        private static void BuildHazards()
        {
            var warning = new GameObject("HazardWarning");
            SceneKit.SpriteObject(warning, AssetKit.Load<Sprite>(ProjectPaths.Art + "/Items/warning.png"), SceneKit.Glow, 4);
            Save(warning, WarningPath);
            Mesh meteor = SceneKit.Mesh("Meteor", () => VoxelModels.Meteor(5), 0.075f, Vector3.one * 0.5f);
            Mesh icicle = SceneKit.Mesh("Icicle", () => VoxelModels.Icicle(3), 0.075f, Vector3.one * 0.5f);
            BuildHazard(MeteorPath, meteor, 8.5f, 160f, 0.55f, 14f, light: true);
            BuildHazard(IciclePath, icicle, 10f, 0f, 0.45f, 11f, light: false);
        }

        private static void BuildHazard(string path, Mesh mesh, float speed, float spin, float radius, float damage, bool light)
        {
            var root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
            GameObject model = SceneKit.Prop(mesh, root.transform, Vector3.zero);
            if (light)
            {
                SceneKit.PointLight(root.transform, new Vector3(0f, 0f, -1f), SceneKit.Hex("#ff8a3c"), 8f, 6f);
                SceneKit.Motes(root.transform, "Trail", Vector3.zero, Vector3.one * 0.7f, new Vector3(0.2f, 1f, 0f), 45f, 0.6f, 0.2f,
                    SceneKit.Hex("#ffd060"), SceneKit.Hex("#ff6a1f"), true);
            }
            AssetKit.Wire(root.AddComponent<FallingHazard>(), ("speed", speed), ("spin", spin), ("radius", radius), ("damage", damage), ("model", model.transform));
            Save(root, path);
        }
    }
}
