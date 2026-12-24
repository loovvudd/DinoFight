using System;
using DinoFight.Core;
using DinoFight.Data;
using DinoFight.EditorTools.Voxels;
using DinoFight.Stage;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DinoFight.EditorTools
{
    /// <summary>Piezas comunes para montar escenas: decorado, luces, cielo, partículas y posproceso.</summary>
    internal static class SceneKit
    {
        public const float Voxel = 0.125f;
        private static readonly Vector3 FootPivot = new(0.5f, 0f, 0.5f);

        // ---------------------------------------------------------------- materiales

        public static Material Voxels => Material("Voxels", "DinoFight/Voxel Lit", null);
        public static Material Fighter => Material("Fighter", "DinoFight/Sprite Lit", m => m.SetFloat("_LightInfluence", 0.45f));
        public static Material Glow => Material("SpriteGlow", "DinoFight/Sprite Lit", m =>
        {
            m.SetFloat("_LightInfluence", 0f);
            m.SetFloat("_Boost", 1.35f);
        });

        public static Material Material(string name, string shader, Action<Material> setup)
        {
            string path = $"{ProjectPaths.Materials}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                AssetKit.EnsureFolder(ProjectPaths.Materials);
                Shader found = Shader.Find(shader);
                if (found == null) throw new InvalidOperationException("Falta el sombreador " + shader);
                material = new Material(found);
                AssetDatabase.CreateAsset(material, path);
            }
            setup?.Invoke(material);
            EditorUtility.SetDirty(material);
            return material;
        }

        public static Color Hex(string hex, float intensity = 1f)
        {
            ColorUtility.TryParseHtmlString(hex, out Color color);
            return new Color(color.r * intensity, color.g * intensity, color.b * intensity, color.a);
        }

        // ---------------------------------------------------------------- objetos

        public static GameObject Empty(string name, Transform parent, Vector3 position = default)
        {
            var created = new GameObject(name);
            created.transform.SetParent(parent, false);
            created.transform.localPosition = position;
            return created;
        }

        public static Mesh Mesh(string name, Func<VoxelGrid> build, float voxel = Voxel, Vector3? pivot = null, bool skipBack = false) =>
            AssetKit.SaveMesh(VoxelMesher.Build(build(), voxel, pivot ?? FootPivot, skipBack), name);

        public static GameObject Prop(Mesh mesh, Transform parent, Vector3 position, float turn = 0f, float scale = 1f, bool shadows = true)
        {
            GameObject prop = Empty(mesh.name, parent, position);
            prop.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
            prop.transform.localScale = Vector3.one * scale;
            prop.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = prop.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Voxels;
            renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return prop;
        }

        public static void Sway(GameObject target, Vector3 move, Vector3 tilt, float period) =>
            AssetKit.Wire(target.AddComponent<AmbientMotion>(), ("amplitude", move), ("tilt", tilt), ("period", period));

        public static void Dino(string id, Transform parent, Vector3 position, FighterClip clip, bool flip, float scale, float offset)
        {
            GameObject dino = Empty("Dino " + id, parent, position);
            dino.transform.localScale = new Vector3(flip ? -scale : scale, scale, 1f);
            var clips = AssetKit.Load<SpriteClipSet>($"{ProjectPaths.Data}/Fighters/{id}_clips.asset");
            SpriteRenderer sprite = SpriteObject(dino, clips.Get(clip).FrameAt(0f), Fighter);
            sprite.shadowCastingMode = ShadowCastingMode.On;
            AssetKit.Wire(dino.AddComponent<SceneryDino>(), ("sprite", sprite), ("clips", clips), ("clip", clip), ("timeOffset", offset));
        }

        public static SpriteRenderer SpriteObject(GameObject target, Sprite sprite, Material material, int order = 0)
        {
            var renderer = target.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
            return renderer;
        }

        public static void Liquid(Transform parent, string name, float y, string deep, string mid, string light, string crest, float glow, Vector2 speed)
        {
            Material material = Material(name, "DinoFight/Pixel Flow", m =>
            {
                m.SetColor("_Deep", Hex(deep));
                m.SetColor("_Mid", Hex(mid));
                m.SetColor("_Light", Hex(light));
                m.SetColor("_Crest", Hex(crest));
                m.SetFloat("_Glow", glow);
                m.SetVector("_Speed", speed);
            });
            GameObject plane = GameObject.CreatePrimitive(PrimitiveType.Quad);
            UnityEngine.Object.DestroyImmediate(plane.GetComponent<Collider>());
            plane.name = name;
            plane.transform.SetParent(parent, false);
            plane.transform.localPosition = new Vector3(0f, y, 45f);
            plane.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            plane.transform.localScale = new Vector3(220f, 140f, 1f);
            plane.GetComponent<MeshRenderer>().sharedMaterial = material;
            plane.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        // ---------------------------------------------------------------- atmósfera

        public static Light Sun(Transform parent, Vector3 angles, Color color, float intensity)
        {
            GameObject sun = Empty("Sun", parent);
            sun.transform.localRotation = Quaternion.Euler(angles);
            var light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.75f;
            RenderSettings.sun = light;
            return light;
        }

        public static void PointLight(Transform parent, Vector3 position, Color color, float intensity, float range)
        {
            var light = Empty("Light", parent, position).AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
        }

        public static void Atmosphere(string id, Action<Material> sky, string ambientSky, string ambientSide, string ambientGround, string fog, float fogStart, float fogEnd)
        {
            RenderSettings.skybox = Material("Sky_" + id, "DinoFight/Pixel Sky", sky);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Hex(ambientSky);
            RenderSettings.ambientEquatorColor = Hex(ambientSide);
            RenderSettings.ambientGroundColor = Hex(ambientGround);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Hex(fog);
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        }

        public static void PostProcess(Transform parent, string id, float bloom, float saturation, float blurStart, Color filter)
        {
            string path = $"{ProjectPaths.Settings}/Post_{id}.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            var glow = Add<Bloom>(profile);
            glow.threshold.Override(1.05f);
            glow.intensity.Override(bloom);
            glow.scatter.Override(0.6f);
            var vignette = Add<Vignette>(profile);
            vignette.intensity.Override(0.24f);
            vignette.smoothness.Override(0.5f);
            var grade = Add<ColorAdjustments>(profile);
            grade.saturation.Override(saturation);
            grade.contrast.Override(8f);
            grade.colorFilter.Override(filter);
            var focus = Add<DepthOfField>(profile);
            focus.mode.Override(DepthOfFieldMode.Gaussian);
            focus.gaussianStart.Override(blurStart);
            focus.gaussianEnd.Override(blurStart + 45f);
            focus.gaussianMaxRadius.Override(0.7f);
            EditorUtility.SetDirty(profile);

            var volume = Empty("Post Processing", parent).AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        private static T Add<T>(VolumeProfile profile) where T : VolumeComponent
        {
            T component = profile.Add<T>();
            component.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }

        public static Camera Camera(GameObject target, float fieldOfView)
        {
            target.tag = "MainCamera";
            var camera = target.AddComponent<Camera>();
            camera.fieldOfView = fieldOfView;
            camera.nearClipPlane = 0.5f;
            camera.farClipPlane = 220f;
            camera.clearFlags = CameraClearFlags.Skybox;
            target.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            target.AddComponent<AudioListener>();
            return camera;
        }

        /// <summary>Motas cuadradas que flotan: polen, brasas o nieve.</summary>
        public static void Motes(Transform parent, string name, Vector3 center, Vector3 box, Vector3 velocity, float rate, float lifetime, float size, Color colorA, Color colorB, bool glow)
        {
            GameObject target = Empty(name, parent, center);
            var particles = target.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = particles.main;
            main.startLifetime = lifetime;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.4f);
            main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
            main.maxParticles = Mathf.CeilToInt(rate * lifetime * 1.2f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.prewarm = true;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = rate;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = box;
            ParticleSystem.VelocityOverLifetimeModule drift = particles.velocityOverLifetime;
            drift.enabled = true;
            drift.space = ParticleSystemSimulationSpace.World;
            drift.x = new ParticleSystem.MinMaxCurve(velocity.x * 0.5f, velocity.x * 1.5f);
            drift.y = new ParticleSystem.MinMaxCurve(velocity.y * 0.6f, velocity.y * 1.4f);
            drift.z = new ParticleSystem.MinMaxCurve(velocity.z, velocity.z);
            ParticleSystem.NoiseModule noise = particles.noise;
            noise.enabled = true;
            noise.strength = 0.4f;
            noise.frequency = 0.3f;
            ParticleSystem.SizeOverLifetimeModule fade = particles.sizeOverLifetime;
            fade.enabled = true;
            fade.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.15f, 1f), new Keyframe(0.8f, 1f), new Keyframe(1f, 0f)));

            var renderer = target.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = Material(glow ? "MotesGlow" : "Motes", "DinoFight/Sprite Lit", m =>
            {
                m.SetTexture("_MainTex", AssetKit.Load<Texture2D>(ProjectPaths.Art + "/UI/white.png"));
                m.SetFloat("_LightInfluence", 0f);
                m.SetFloat("_Boost", glow ? 2.6f : 1f);
            });
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>Colisionador de suelo cuya cara superior queda en la altura del objeto.</summary>
        public static BoxCollider Ground(GameObject target, float width, float thickness, bool oneWay)
        {
            target.layer = LayerMask.NameToLayer(oneWay ? Layers.PlatformName : Layers.SolidName);
            var box = target.AddComponent<BoxCollider>();
            box.size = new Vector3(width, thickness, 3f);
            box.center = new Vector3(0f, -thickness * 0.5f, 0f);
            return box;
        }
    }
}
