using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace HeavyHaulers.Editor
{
    /// <summary>
    /// Rebuilds the reference-driven screens inside the playable Atbara scene and saves it.
    /// Batch entry point: -executeMethod HeavyHaulers.Editor.AtbaraUiReferenceBuild.Rebuild
    /// </summary>
    public static class AtbaraUiReferenceBuild
    {
        private const string ScenePath = "Assets/HeavyHaulers/Scenes/Atbara_Main.unity";

        [MenuItem("Heavy Haulers/UI/Rebuild Atbara UI Screens")]
        public static void Rebuild()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            WorkshopScreenGenerator.Generate();
            CompanyContractScreenGenerator.Generate();
            CompanyHubScreenGenerator.Generate();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            UnityEngine.Debug.Log("[Heavy Haulers] Reference screens rebuilt in " + ScenePath);
        }
    }
}
