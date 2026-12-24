using DinoFight.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DinoFight.EditorTools
{
    /// <summary>Ajustes del proyecto: capas, física, calidad y canalización de render.</summary>
    internal static class ProjectConfigurator
    {
        public static void Run()
        {
            AddLayers(Layers.SolidName, Layers.PlatformName, Layers.HurtboxName);
            ConfigurePlayer();
            ConfigurePipeline();
        }

        private static void AddLayers(params string[] names)
        {
            var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tags.FindProperty("layers");
            // Se reservan las capas 6 en adelante, sustituyendo las del prototipo anterior.
            for (int i = 6; i < layers.arraySize; i++)
                layers.GetArrayElementAtIndex(i).stringValue = i - 6 < names.Length ? names[i - 6] : "";
            tags.FindProperty("tags").ClearArray();
            tags.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigurePlayer()
        {
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.productName = "DinoFight";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            var time = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TimeManager.asset")[0]);
            SerializedProperty step = time.FindProperty("Fixed Timestep");
            // Unity 6 guarda el paso como fracción: cuenta / (numerador del ritmo).
            if (step.propertyType == SerializedPropertyType.Float) step.floatValue = 1f / 60f;
            else step.FindPropertyRelative("m_Count").longValue =
                step.FindPropertyRelative("m_Rate.m_Numerator").longValue / step.FindPropertyRelative("m_Rate.m_Denominator").longValue / 60;
            time.ApplyModifiedPropertiesWithoutUndo();
            Time.fixedDeltaTime = 1f / 60f;
        }

        private static void ConfigurePipeline()
        {
            AssetKit.EnsureFolder(ProjectPaths.Settings);
            string rendererPath = ProjectPaths.Settings + "/DinoFightRenderer.asset";
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                renderer.postProcessData = AssetKit.Load<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                AssetDatabase.CreateAsset(renderer, rendererPath);
            }

            string pipelinePath = ProjectPaths.Settings + "/DinoFightPipeline.asset";
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, pipelinePath);
            }
            pipeline.supportsHDR = true;
            pipeline.msaaSampleCount = 4;
            pipeline.shadowDistance = 45f;
            pipeline.shadowCascadeCount = 1;
            pipeline.mainLightShadowmapResolution = 4096;
            pipeline.supportsCameraDepthTexture = true;
            EditorUtility.SetDirty(pipeline);

            GraphicsSettings.defaultRenderPipeline = pipeline;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
                QualitySettings.vSyncCount = 1;
            }
            QualitySettings.SetQualityLevel(current, false);
            foreach (string generated in new[] { "DefaultVolumeProfile.asset", "UniversalRenderPipelineGlobalSettings.asset" })
                if (AssetDatabase.LoadMainAssetAtPath("Assets/" + generated) != null)
                    AssetDatabase.MoveAsset("Assets/" + generated, $"{ProjectPaths.Settings}/{generated}");
        }
    }
}
