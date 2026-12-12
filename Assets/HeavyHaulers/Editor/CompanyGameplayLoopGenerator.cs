using UnityEditor;
using UnityEngine;

namespace HeavyHaulers.Editor
{
    /// <summary>
    /// Runs the existing screen generators in the approved company-career order.
    /// Each screen generator remains the owner of its own prefab and service bindings.
    /// </summary>
    public static class CompanyGameplayLoopGenerator
    {
        [MenuItem("Heavy Haulers/UI/Generate Complete Career UI Loop")]
        public static void GenerateCompleteCareerUiLoop()
        {
            bool confirmed = EditorUtility.DisplayDialog(
                "Generate Complete Career UI Loop",
                "This runs the existing screen generators in order and adds their generated instances to the open scene. Existing generated instances are not deleted automatically.",
                "Generate",
                "Cancel");

            if (!confirmed)
                return;

            CompanyMainMenuScreenGenerator.Generate();
            CompanyHubScreenGenerator.Generate();
            CompanyGarageScreenGenerator.Generate();
            WorkshopScreenGenerator.Generate();
            CompanyContractScreenGenerator.Generate();
            CompanyLoadingScreenGenerator.Generate();
            CompanyDrivingHudScreenGenerator.Generate();
            SettingsScreenGenerator.Generate();

            Debug.Log("[Heavy Haulers] Existing career UI generators have been invoked in design-book order. Review generated scene instances and assign any scene-specific gameplay services that were unavailable during generation.");
        }
    }
}
