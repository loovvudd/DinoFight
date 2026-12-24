using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DinoFight.EditorTools
{
    /// <summary>Regenera el contenido del juego a partir de las hojas de arte y las fichas en código.</summary>
    public static class GameBuilder
    {
        private static readonly string[] MenuScenes = { "MainMenu", "CharacterSelect" };

        [MenuItem("DinoFight/Regenerar contenido…")]
        private static void RebuildFromMenu()
        {
            if (!EditorUtility.DisplayDialog("Regenerar contenido",
                    "Se volverán a crear fichas, prefabs y escenas de Assets/DinoFight. Los cambios hechos a mano en ellos se perderán.",
                    "Regenerar", "Cancelar")) return;
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) BuildAll();
        }

        [MenuItem("DinoFight/Abrir menú principal")]
        private static void OpenMainMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene($"{ProjectPaths.Scenes}/MainMenu.unity");
        }

        public static void BuildAll()
        {
            ProjectConfigurator.Run();
            ArtImporter.Run();
            PrefabBuilder.BuildProjectiles();
            DataBuilder.Run();
            PrefabBuilder.Run();
            DataBuilder.BuildItems();
            BattleCoreBuilder.Run();
            AssetKit.EnsureFolder(ProjectPaths.Scenes);
            StageBuilder.Run();
            MenuBuilder.Run();
            EditorBuildSettings.scenes = MenuScenes.Concat(DataBuilder.StageScenes)
                .Select(name => new EditorBuildSettingsScene($"{ProjectPaths.Scenes}/{name}.unity", true)).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("DinoFight: contenido regenerado.");
        }
    }
}
