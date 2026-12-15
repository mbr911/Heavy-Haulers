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
            // Startup state: MainMenu is the only active screen; never delete it.
            bool mainMenuActivated = false;
            foreach (UnityEngine.Transform rootObject in UnityEngine.Object.FindObjectsByType<UnityEngine.Transform>(
                         UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
            {
                if (rootObject == null || rootObject.parent != null)
                    continue;
                if (rootObject.gameObject.name == "MainMenuScreen")
                {
                    if (!mainMenuActivated)
                    {
                        rootObject.gameObject.SetActive(true);
                        mainMenuActivated = true;
                    }
                    else
                    {
                        rootObject.gameObject.SetActive(false);
                    }
                }
                else if (rootObject.gameObject.name == "HubScreen" ||
                         rootObject.gameObject.name == "CompanyHubScreen" ||
                         rootObject.gameObject.name == "WorkshopScreen" ||
                         rootObject.gameObject.name == "CompanyContractScreen")
                {
                    rootObject.gameObject.SetActive(false);
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            UnityEngine.Debug.Log("[Heavy Haulers] Reference screens rebuilt in " + ScenePath);
        }
    }
}
