using System.Collections.Generic;
using HeavyHaulers.Vehicle;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HeavyHaulers.Tests
{
    /// <summary>
    /// Verifies that the one-click Atbara generator produced a playable scene:
    /// GIS terrain and OSM roads, MAN TGS 8x4 spawn, career services and every career screen.
    /// </summary>
    public sealed class AtbaraMainSceneTests
    {
        private const string ScenePath = "Assets/HeavyHaulers/Scenes/Atbara_Main.unity";
        private const string ManTruckId = "man-tgs-8x4-medium-height-tipper";
        private Scene scene;

        [SetUp]
        public void OpenGeneratedScene()
        {
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath), Is.Not.Null,
                "Generate the Atbara scene before running this test.");
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            Assert.That(scene.IsValid(), Is.True, "The generated Atbara scene could not be opened.");
        }

        [TearDown]
        public void CloseGeneratedScene()
        {
            if (scene.IsValid() && scene.isLoaded)
                EditorSceneManager.CloseScene(scene, true);
        }

        [Test]
        public void GeneratedSceneContainsTerrainRoadsAndCityMarker()
        {
            Assert.That(FindRoot("Atbara - FABDEM GIS Terrain"), Is.Not.Null, "Missing GIS terrain.");
            Assert.That(FindRoot("Atbara City Centre - OSM place node"), Is.Not.Null, "Missing city marker.");

            List<GameObject> roads = FindRootsStartingWith("OSM Roads - ");
            Assert.That(roads.Count, Is.GreaterThanOrEqualTo(8),
                "The OSM MultiLineString roads did not reach the scene. Found " + roads.Count + " road groups.");

            foreach (GameObject road in roads)
            {
                MeshFilter filter = road.GetComponent<MeshFilter>();
                Assert.That(filter, Is.Not.Null, road.name + " has no MeshFilter.");
                Assert.That(filter.sharedMesh, Is.Not.Null, road.name + " has no mesh.");
                Assert.That(filter.sharedMesh.vertexCount, Is.GreaterThanOrEqualTo(4),
                    road.name + " produced an empty road mesh.");
                Assert.That(road.GetComponent<MeshRenderer>(), Is.Not.Null, road.name + " has no renderer.");
            }

            List<GameObject> buildings = FindRootsStartingWith("OSM Buildings - ");
            Assert.That(buildings.Count, Is.GreaterThanOrEqualTo(6),
                "The OSM building footprints did not reach the scene as detailed building meshes. Found " +
                buildings.Count + " building groups.");
            Assert.That(buildings.TrueForAll(b => b.name.Contains("_C")), Is.True,
                "The OSM buildings were not split into spatial chunks for culling.");
            int upper = 0, ground = 0, trim = 0;
            foreach (GameObject building in buildings)
            {
                MeshFilter filter = building.GetComponent<MeshFilter>();
                MeshRenderer renderer = building.GetComponent<MeshRenderer>();
                Assert.That(filter, Is.Not.Null, building.name + " has no MeshFilter.");
                Assert.That(filter.sharedMesh, Is.Not.Null, building.name + " has no mesh.");
                Assert.That(filter.sharedMesh.vertexCount, Is.GreaterThanOrEqualTo(4),
                    building.name + " produced an empty building mesh.");
                Assert.That(filter.sharedMesh.uv, Is.Not.Null, building.name + " has no facade UVs.");
                Assert.That(renderer, Is.Not.Null, building.name + " has no renderer.");
                Assert.That(renderer.sharedMaterial, Is.Not.Null, building.name + " has no material.");
                if (building.name.EndsWith("_Upper")) upper++;
                if (building.name.EndsWith("_Ground")) ground++;
                if (building.name.EndsWith("_Trim")) trim++;
            }
            Assert.That(upper, Is.GreaterThan(0), "No mapped upper-floor facades were generated.");
            Assert.That(ground, Is.GreaterThan(0), "No mapped ground floors were generated.");
            Assert.That(trim, Is.GreaterThan(0), "No mapped roof edges were generated.");
        }

        [Test]
        public void GeneratedSceneContainsManTruckSpawnAndCareerServices()
        {
            GameObject spawn = FindInScene("MAN TGS 8x4 Starter Spawn");
            Assert.That(spawn, Is.Not.Null, "Missing MAN TGS 8x4 starter spawn.");

            GameObject services = FindRoot("Atbara MVP Career Services");
            Assert.That(services, Is.Not.Null, "Missing career services.");

            foreach (System.Type type in new[]
                     {
                         typeof(CompanySaveSystem), typeof(TruckGarageSpawnService),
                         typeof(CompanyContractBoard), typeof(CompanyCareerBootstrap)
                     })
                Assert.That(services.GetComponent(type), Is.Not.Null, "Career services are missing " + type.Name + ".");

            TruckGarageSpawnService garage = services.GetComponent<TruckGarageSpawnService>();
            SerializedObject garageData = new SerializedObject(garage);
            Assert.That(garageData.FindProperty("prefabCatalog").objectReferenceValue, Is.Not.Null,
                "The garage has no truck prefab catalog.");
            Assert.That(garageData.FindProperty("spawnedTruckParent").objectReferenceValue, Is.Not.Null,
                "The garage has no active truck parent.");

            TruckPrefabCatalog catalog =
                garageData.FindProperty("prefabCatalog").objectReferenceValue as TruckPrefabCatalog;
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.TryGetPrefab(ManTruckId, out GameObject manPrefab), Is.True,
                "The catalog does not contain the MAN TGS 8x4.");
            Assert.That(manPrefab.GetComponent<TruckVehicleController>(), Is.Not.Null);
            Assert.That(manPrefab.GetComponent<TruckWorkshopSystem>(), Is.Not.Null);
            Assert.That(manPrefab.GetComponent<Rigidbody>(), Is.Not.Null);

            Assert.That(AssetDatabase.GetAssetPath(manPrefab), Is.EqualTo(
                    "Assets/HeavyHaulers/Vehicles/ExternalCandidates/MAN_TGS_8x4/Prefabs/MAN_TGS_8x4.prefab"),
                "The garage is not spawning the imported MAN TGS 8x4 prefab.");
            LODGroup lods = manPrefab.GetComponent<LODGroup>();
            Assert.That(lods, Is.Not.Null, "The MAN prefab has no LODGroup.");
            Assert.That(lods.GetLODs().Length, Is.GreaterThanOrEqualTo(3), "The MAN prefab has no detailed LOD set.");
            int meshRenderers = 0;
            int importedMeshes = 0;
            foreach (MeshRenderer renderer in manPrefab.GetComponentsInChildren<MeshRenderer>(true))
            {
                meshRenderers++;
                MeshFilter filter = renderer.GetComponent<MeshFilter>();
                if (filter != null && filter.sharedMesh != null &&
                    AssetDatabase.GetAssetPath(filter.sharedMesh).StartsWith("Assets/"))
                    importedMeshes++;
            }
            Assert.That(meshRenderers, Is.GreaterThanOrEqualTo(30), "The MAN prefab has too few rendered parts.");
            Assert.That(importedMeshes, Is.GreaterThanOrEqualTo(30),
                "The MAN prefab is not using its imported FBX meshes.");

            CompanyCareerBootstrap bootstrap = services.GetComponent<CompanyCareerBootstrap>();
            SerializedObject bootstrapData = new SerializedObject(bootstrap);
            Assert.That(bootstrapData.FindProperty("starterTruckId").stringValue, Is.EqualTo(ManTruckId));
            Assert.That(bootstrapData.FindProperty("spawnActiveTruck").boolValue, Is.True);
            Assert.That(bootstrapData.FindProperty("deliveryNavigationCatalog").objectReferenceValue, Is.Not.Null,
                "The career bootstrap has no delivery road catalog.");
            Assert.That(bootstrapData.FindProperty("initialTruckSpawnPoint").objectReferenceValue, Is.Not.Null);
        }

        [Test]
        public void GeneratedSceneContainsLoadingDeliveryWorkshopAndContractWiring()
        {
            GameObject supplier = FindRoot("Atbara Sand Supplier");
            Assert.That(supplier, Is.Not.Null, "Missing sand loading station.");
            Assert.That(supplier.GetComponent<MaterialLoadingStation>(), Is.Not.Null);

            GameObject delivery = FindRoot("Atbara East Construction Delivery Site");
            Assert.That(delivery, Is.Not.Null, "Missing delivery site.");
            Assert.That(delivery.GetComponent<ContractDeliveryZone>(), Is.Not.Null);

            GameObject yard = FindRoot("Atbara Physical Workshop Yard");
            Assert.That(yard, Is.Not.Null, "Missing workshop yard.");
            TruckWorkshopZone zone = yard.GetComponent<TruckWorkshopZone>();
            Assert.That(zone, Is.Not.Null);
            SerializedObject zoneData = new SerializedObject(zone);
            GameObject workshopScreen = zoneData.FindProperty("workshopScreen").objectReferenceValue as GameObject;
            Assert.That(workshopScreen, Is.Not.Null,
                "The workshop bay has no workshop screen, so parking the truck opens nothing.");
            Assert.That(workshopScreen.activeSelf, Is.False,
                "The workshop screen must start hidden and open only inside the workshop bay.");

            CompanyContractBoard board = FindRoot("Atbara MVP Career Services").GetComponent<CompanyContractBoard>();
            SerializedObject boardData = new SerializedObject(board);
            SerializedProperty contracts = boardData.FindProperty("availableContracts");
            Assert.That(contracts.arraySize, Is.GreaterThan(0), "The contract board has no contracts.");
            DeliveryContractDefinition contract =
                contracts.GetArrayElementAtIndex(0).objectReferenceValue as DeliveryContractDefinition;
            Assert.That(contract, Is.Not.Null);
            Assert.That(contract.ContractId, Is.Not.Empty);
            Assert.That(contract.RewardFunds, Is.GreaterThan(0));
        }

        [Test]
        public void GeneratedSceneContainsEveryCareerScreen()
        {
            GameObject routerObject = FindRoot("Company Career Screen Router");
            Assert.That(routerObject, Is.Not.Null, "The scene has no career screen router.");
            CompanyCareerScreenRouter router = routerObject.GetComponent<CompanyCareerScreenRouter>();
            Assert.That(router, Is.Not.Null, "The career screen router object has no router component.");
            SerializedObject routerData = new SerializedObject(router);

            foreach (string panel in new[]
                     {
                         "mainMenuPanel", "hubPanel", "contractsPanel", "garagePanel",
                         "deliveryPanel", "settingsPanel", "drivingHudPanel"
                     })
                Assert.That(routerData.FindProperty(panel).objectReferenceValue, Is.Not.Null,
                    "The career router has no " + panel + ".");

            Assert.That(routerData.FindProperty("settingsBackButton").objectReferenceValue, Is.Not.Null,
                "The Settings screen has no working Back button.");
            foreach (string panel in new[] { "workshopPanel", "truckCustomizationPanel", "loadingPanel" })
                Assert.That(routerData.FindProperty(panel).objectReferenceValue, Is.Not.Null,
                    "The career router has no " + panel + ".");

            Assert.That(routerData.FindProperty("mainMenu").objectReferenceValue, Is.Not.Null);
            Assert.That(routerData.FindProperty("hubDashboard").objectReferenceValue, Is.Not.Null);
            Assert.That(routerData.FindProperty("contractBoardUI").objectReferenceValue, Is.Not.Null);

            Assert.That(AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/HeavyHaulers/Generated/UI/Settings/SettingsScreen.prefab"), Is.Not.Null,
                "The Settings screen prefab is missing.");

            int canvases = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
                canvases += root.GetComponentsInChildren<Canvas>(true).Length;
            Assert.That(canvases, Is.GreaterThan(0), "The scene has no gameplay Canvas.");
        }

        private GameObject FindRoot(string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name == name) return root;
            return null;
        }

        private GameObject FindInScene(string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                    if (child.name == name) return child.gameObject;
            return null;
        }

        private List<GameObject> FindRootsStartingWith(string prefix)
        {
            List<GameObject> matches = new List<GameObject>();
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.name.StartsWith(prefix)) matches.Add(root);
            return matches;
        }
    }
}
