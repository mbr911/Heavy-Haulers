using System.Collections;
using HeavyHaulers.Vehicle;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace HeavyHaulers.PlayModeTests
{
    /// <summary>
    /// Play-mode gate for the first release loop: the Atbara scene boots, the career services start,
    /// the MAN TGS 8x4 spawns, and every hub panel opens from the career router.
    /// </summary>
    public sealed class AtbaraPlayableLoopPlayModeTests
    {
        [UnityTest]
        public IEnumerator CareerLoopStartsAndRoutesEveryPanel()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("Atbara_Main", LoadSceneMode.Single);
            Assert.That(load, Is.Not.Null, "Atbara_Main is not in Build Settings.");
            while (!load.isDone)
                yield return null;

            // Allow startup Awake/Start calls, career load and the truck spawn to finish.
            float settleUntil = Time.realtimeSinceStartup + 10f;
            while (Time.realtimeSinceStartup < settleUntil)
                yield return null;

            Assert.AreEqual("Atbara_Main", SceneManager.GetActiveScene().name,
                "The Atbara scene did not load in play mode.");

            CompanyCareerScreenRouter router =
                Object.FindAnyObjectByType<CompanyCareerScreenRouter>(FindObjectsInactive.Include);
            Assert.That(router, Is.Not.Null, "No career screen router is running in the Atbara scene.");

            CompanyCareerBootstrap bootstrap =
                Object.FindAnyObjectByType<CompanyCareerBootstrap>(FindObjectsInactive.Include);
            Assert.That(bootstrap, Is.Not.Null, "The career bootstrap is missing from the Atbara scene.");
            Assert.That(bootstrap.IsInitialized, Is.True, "The career save did not initialize in play mode.");

            CompanyContractBoard board =
                Object.FindAnyObjectByType<CompanyContractBoard>(FindObjectsInactive.Include);
            Assert.That(board, Is.Not.Null, "The contract board is missing from the Atbara scene.");
            Assert.That(board.AvailableContracts.Count, Is.GreaterThan(0),
                "The contract board offers no work, so the loop cannot start.");

            TruckGarageSpawnService garage =
                Object.FindAnyObjectByType<TruckGarageSpawnService>(FindObjectsInactive.Include);
            Assert.That(garage, Is.Not.Null, "The garage spawn service is missing from the Atbara scene.");
            Assert.That(garage.ActiveTruckInstance, Is.Not.Null, "The MAN TGS 8x4 starter truck did not spawn.");
            Assert.That(garage.ActiveTruckInstance.GetComponent<Rigidbody>(), Is.Not.Null,
                "The spawned starter truck has no Rigidbody.");

#if UNITY_EDITOR
            SerializedObject routerData = new SerializedObject(router);
            GameObject mainMenuPanel = Panel(routerData, "mainMenuPanel");
            GameObject hubPanel = Panel(routerData, "hubPanel");
            GameObject contractsPanel = Panel(routerData, "contractsPanel");
            GameObject garagePanel = Panel(routerData, "garagePanel");
            GameObject settingsPanel = Panel(routerData, "settingsPanel");
            GameObject drivingHudPanel = Panel(routerData, "drivingHudPanel");

            Assert.That(mainMenuPanel, Is.Not.Null, "The main menu panel is not assigned.");
            Assert.That(mainMenuPanel.activeSelf, Is.True, "The main menu is not the first screen in play mode.");
            Assert.That(hubPanel, Is.Not.Null, "The hub panel is not assigned.");
            Assert.That(hubPanel.activeSelf, Is.False, "The hub is visible before the career starts.");

            router.ShowHub();
            Assert.That(hubPanel.activeSelf, Is.True, "The hub did not open.");
            Assert.That(mainMenuPanel.activeSelf, Is.False, "The main menu stayed visible behind the hub.");

            router.ShowContracts();
            Assert.That(contractsPanel.activeSelf, Is.True, "The contracts panel did not open from the hub.");

            router.ShowSettings();
            Assert.That(settingsPanel.activeSelf, Is.True, "The settings panel did not open.");
            router.ReturnToPreviousPanel();
            Assert.That(contractsPanel.activeSelf, Is.True, "Settings back did not return to contracts.");

            router.ShowGarage();
            Assert.That(garagePanel.activeSelf, Is.True, "The garage panel did not open.");

            router.ShowMainMenu();
            Assert.That(mainMenuPanel.activeSelf, Is.True, "The main menu did not reopen.");

            router.StartDriving();
            Assert.That(drivingHudPanel, Is.Not.Null, "The driving HUD panel is not assigned.");
            Assert.That(router.IsDrivingHudVisible, Is.True,
                "Start driving did not show the driving HUD for the single-scene loop.");
#endif
        }

        [UnityTest]
        public IEnumerator MainMenuButtonsLandOnCareerSelectionAndContractsAreNeverEmpty()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("Atbara_Main", LoadSceneMode.Single);
            Assert.That(load, Is.Not.Null, "Atbara_Main is missing from Build Settings.");
            while (!load.isDone)
                yield return null;
            float settle = Time.realtimeSinceStartup + 8f;
            while (Time.realtimeSinceStartup < settle)
                yield return null;

            CompanyCareerScreenRouter router =
                Object.FindAnyObjectByType<CompanyCareerScreenRouter>(FindObjectsInactive.Include);
            Assert.That(router, Is.Not.Null, "No career screen router is running in the Atbara scene.");
            CompanyMainMenuController menu =
                Object.FindAnyObjectByType<CompanyMainMenuController>(FindObjectsInactive.Include);
            Assert.That(menu, Is.Not.Null, "No main menu controller in the Atbara scene.");
            CompanyContractBoard board =
                Object.FindAnyObjectByType<CompanyContractBoard>(FindObjectsInactive.Include);
            Assert.That(board, Is.Not.Null, "No contract board in the Atbara scene.");
            Assert.That(board.AvailableContracts.Count, Is.GreaterThanOrEqualTo(3),
                "Contracts must never be empty: sand, gravel and cement are required.");

#if UNITY_EDITOR
            SerializedObject routerData = new SerializedObject(router);
            GameObject hubPanel = Panel(routerData, "hubPanel");
            GameObject contractsPanel = Panel(routerData, "contractsPanel");
            GameObject mainMenuPanel = Panel(routerData, "mainMenuPanel");
            Assert.That(hubPanel, Is.Not.Null, "Hub panel is not assigned.");
            Assert.That(contractsPanel, Is.Not.Null, "Contracts panel is not assigned.");

            menu.ContinueCareer();
            yield return null;
            yield return null;
            GameObject selectionPanel = router.CareerSelectionPanel;
            Assert.That(selectionPanel, Is.Not.Null, "Continue did not create the career selection screen.");
            Assert.That(selectionPanel.activeSelf, Is.True, "Continue did not land on career selection.");
            Assert.That(selectionPanel.activeInHierarchy, Is.True, "Career selection is inactive in hierarchy (parented under a deactivated panel).");
            Assert.That(contractsPanel.activeSelf, Is.False, "Continue wrongly landed on Contracts.");
            Assert.That(mainMenuPanel.activeSelf, Is.False, "Main menu stayed visible behind career selection.");
            Assert.That(hubPanel.activeSelf, Is.False, "Continue skipped straight to the Hub.");

            router.ShowMainMenu();
            yield return null;
            menu.RequestNewCareer();
            yield return null;
            SerializedObject menuData = new SerializedObject(menu);
            SerializedProperty confirmationProperty = menuData.FindProperty("confirmationPanel");
            GameObject confirmation = confirmationProperty != null
                ? confirmationProperty.objectReferenceValue as GameObject
                : null;
            if (confirmation != null && confirmation.activeSelf)
                menu.ConfirmNewCareer();
            yield return null;
            yield return null;
            Assert.That(router.CareerSelectionPanel, Is.Not.Null, "New Journey did not create the career selection screen.");
            Assert.That(router.CareerSelectionPanel.activeSelf, Is.True, "New Journey did not land on career selection.");
            Assert.That(router.CareerSelectionPanel.activeInHierarchy, Is.True, "Career selection is inactive in hierarchy after New Journey.");
            Assert.That(contractsPanel.activeSelf, Is.False, "New Journey wrongly landed on Contracts.");
            Assert.That(hubPanel.activeSelf, Is.False, "New Journey skipped straight to the Hub.");
#endif
        }

#if UNITY_EDITOR
        private static GameObject Panel(SerializedObject data, string field)
        {
            SerializedProperty property = data.FindProperty(field);
            return property == null ? null : property.objectReferenceValue as GameObject;
        }
#endif
    }
}
