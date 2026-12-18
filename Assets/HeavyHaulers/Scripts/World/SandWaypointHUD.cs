using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using HeavyHaulers.Vehicle;

namespace HeavyHaulers.World
{
    /// <summary>
    /// Active-contract-only waypoint for Atbara_Main. Auto-creates at runtime (no scene wiring).
    /// Shows one beacon, one top-screen compass and one distance line. While a contract is active:
    /// EMPTY -> that contract's loading site; LOADED -> that contract's delivery site.
    /// Other work sites never create a waypoint. After completion, the HUD hides until a contract
    /// is accepted again. Delete this file to remove it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SandWaypointHUD : MonoBehaviour
    {
        private static bool created;

        private Transform target;
        private Transform truck;
        private TruckVehicleController truckController;
        private TruckGarageSpawnService garage;
        private CompanyContractBoard board;
        private MaterialLoadingStation loadStation;
        private ContractDeliveryZone deliveryZone;
        private GameObject beaconRoot;
        private string activeContractId;
        private bool pointingToDelivery;
        private PayloadMaterialType targetMaterial;
        private GUIStyle labelStyle;
        private GUIStyle boxStyle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateForAtbaraMain()
        {
            if (created || !Application.isPlaying)
                return;
            if (SceneManager.GetActiveScene().name != "Atbara_Main")
                return;
            created = true;
            GameObject go = new GameObject("SandWaypointHUD");
            DontDestroyOnLoad(go);
            go.AddComponent<SandWaypointHUD>();
        }

        private void OnDestroy()
        {
            created = false;
            if (beaconRoot != null)
                Destroy(beaconRoot);
        }

        private void Update()
        {
            if (truck == null || truckController == null)
                ResolveTruck();
            if (board == null)
                board = FindAnyObjectByType<CompanyContractBoard>(FindObjectsInactive.Include);

            ResolveTargets();
            if (target != null)
                EnsureBeacon();
        }

        private void ResolveTargets()
        {
            DeliveryContractDefinition contract = board == null ? null : board.ActiveContract;
            if (contract == null)
            {
                if (target != null || beaconRoot != null)
                {
                    target = null;
                    loadStation = null;
                    deliveryZone = null;
                    activeContractId = string.Empty;
                    pointingToDelivery = false;
                    RebuildBeacon();
                }
                return;
            }

            if (!string.Equals(activeContractId, contract.ContractId, StringComparison.OrdinalIgnoreCase))
            {
                activeContractId = contract.ContractId;
                loadStation = null;
                deliveryZone = null;
                RebuildBeacon();
            }

            targetMaterial = contract.RequiredMaterial;
            bool wantDelivery = board.IsTruckCarryingActiveContractMaterial(truckController);
            Transform desired;

            if (wantDelivery)
            {
                if (deliveryZone == null ||
                    !string.Equals(deliveryZone.DeliverySiteId, contract.DeliverySiteId,
                        StringComparison.OrdinalIgnoreCase))
                {
                    deliveryZone = FindDeliveryZone(contract.DeliverySiteId);
                }
                desired = deliveryZone != null ? deliveryZone.transform : null;
            }
            else
            {
                if (loadStation == null || !board.IsLoadingStationForActiveContractMaterial(loadStation))
                    loadStation = FindLoadingStation(contract);
                desired = loadStation != null ? loadStation.transform : null;
            }

            if (desired != target || wantDelivery != pointingToDelivery)
            {
                target = desired;
                pointingToDelivery = wantDelivery;
                RebuildBeacon();
            }
        }

        private MaterialLoadingStation FindLoadingStation(DeliveryContractDefinition contract)
        {
            foreach (MaterialLoadingStation station in
                     FindObjectsByType<MaterialLoadingStation>(FindObjectsInactive.Include))
            {
                if (board != null && board.IsLoadingStationForActiveContractMaterial(station))
                    return station;
            }
            return null;
        }

        private static ContractDeliveryZone FindDeliveryZone(string deliverySiteId)
        {
            foreach (ContractDeliveryZone zone in
                     FindObjectsByType<ContractDeliveryZone>(FindObjectsInactive.Include))
            {
                if (string.Equals(zone.DeliverySiteId, deliverySiteId, StringComparison.OrdinalIgnoreCase))
                    return zone;
            }
            return null;
        }

        private void ResolveTruck()
        {
            if (garage == null)
                garage = FindAnyObjectByType<TruckGarageSpawnService>(FindObjectsInactive.Include);
            TruckVehicleController vehicle = garage != null ? garage.ActiveVehicle : null;
            if (vehicle == null)
                vehicle = FindAnyObjectByType<TruckVehicleController>(FindObjectsInactive.Exclude);
            truckController = vehicle;
            truck = vehicle != null ? vehicle.transform : null;
        }

        private void RebuildBeacon()
        {
            if (beaconRoot != null)
            {
                Destroy(beaconRoot);
                beaconRoot = null;
            }
        }

        private void EnsureBeacon()
        {
            if (beaconRoot != null || target == null)
                return;

            beaconRoot = new GameObject("ActiveContractWaypointBeacon");
            beaconRoot.transform.SetParent(target, false);
            beaconRoot.transform.localPosition = Vector3.zero;

            CreateBeaconPart("Beam", PrimitiveType.Cylinder,
                new Vector3(0f, 30f, 0f), new Vector3(0.6f, 30f, 0.6f),
                new Color(1f, 0.75f, 0.1f, 1f));

            CreateBeaconPart("ArrowA", PrimitiveType.Cube,
                new Vector3(0f, 62f, 0f), new Vector3(3.5f, 3.5f, 0.5f),
                new Color(1f, 0.55f, 0f, 1f), Quaternion.Euler(0f, 0f, 45f));
            CreateBeaconPart("ArrowB", PrimitiveType.Cube,
                new Vector3(0f, 62f, 0f), new Vector3(0.5f, 3.5f, 3.5f),
                new Color(1f, 0.55f, 0f, 1f), Quaternion.Euler(45f, 0f, 0f));

            CreateBeaconPart("Ring", PrimitiveType.Cylinder,
                new Vector3(0f, 0.2f, 0f), new Vector3(8f, 0.1f, 8f),
                new Color(1f, 0.8f, 0.2f, 1f));
        }

        private void CreateBeaconPart(string name, PrimitiveType type, Vector3 localPos,
            Vector3 localScale, Color color, Quaternion? localRot = null)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(beaconRoot.transform, false);
            part.transform.localPosition = localPos;
            part.transform.localRotation = localRot ?? Quaternion.identity;
            part.transform.localScale = localScale;
            Collider col = part.GetComponent<Collider>();
            if (col != null)
                Destroy(col);
            Renderer rend = part.GetComponent<Renderer>();
            if (rend != null)
                rend.material.color = color;
        }

        private void OnGUI()
        {
            if (!Application.isPlaying || target == null)
                return;

            EnsureStyles();

            Camera cam = Camera.main;
            Vector3 origin = truck != null ? truck.position : (cam != null ? cam.transform.position : Vector3.zero);
            Vector3 toTarget = target.position - origin;
            toTarget.y = 0f;
            float distance = toTarget.magnitude;

            float signedAngle = 0f;
            bool hasDirection = cam != null && toTarget.sqrMagnitude > 0.01f;
            if (hasDirection)
            {
                Vector3 camForward = cam.transform.forward;
                camForward.y = 0f;
                if (camForward.sqrMagnitude > 0.001f)
                    signedAngle = Vector3.SignedAngle(camForward.normalized, toTarget.normalized, Vector3.up);
            }

            float panelWidth = 360f;
            float panelHeight = 74f;
            Rect panel = new Rect((Screen.width - panelWidth) * 0.5f, 18f, panelWidth, panelHeight);
            GUI.Box(panel, GUIContent.none, boxStyle);

            string materialName = targetMaterial.ToString();
            string label = pointingToDelivery
                ? "Unload site (" + materialName + "): "
                : (targetMaterial == PayloadMaterialType.Sand
                    ? "Sand (loading site): "
                    : "Load site (" + materialName + "): ");
            GUI.Label(new Rect(panel.x, panel.y + 6f, panel.width, 28f),
                label + FormatDistance(distance), labelStyle);

            Rect compassRect = new Rect(panel.x + 20f, panel.y + 40f, panel.width - 40f, 24f);
            DrawCompass(compassRect, signedAngle, hasDirection);
        }

        private void DrawCompass(Rect rect, float signedAngle, bool hasDirection)
        {
            Color prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.25f);
            GUI.DrawTexture(new Rect(rect.x, rect.y + rect.height * 0.5f - 1f, rect.width, 2f), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 1f, 1f, 0.7f);
            GUI.DrawTexture(new Rect(rect.x + rect.width * 0.5f - 1f, rect.y + 2f, 2f, rect.height - 4f), Texture2D.whiteTexture);

            if (hasDirection)
            {
                float clamped = Mathf.Clamp(signedAngle, -90f, 90f);
                float t = 0.5f + (clamped / 180f);
                float x = rect.x + t * rect.width;
                GUI.color = new Color(1f, 0.7f, 0.1f, 1f);
                GUI.DrawTexture(new Rect(x - 6f, rect.y + 2f, 12f, rect.height - 4f), Texture2D.whiteTexture);

                if (Mathf.Abs(signedAngle) > 90f)
                {
                    string hint = signedAngle > 0f ? "> TURN RIGHT >" : "< TURN LEFT <";
                    GUI.color = new Color(1f, 0.8f, 0.2f, 1f);
                    GUI.Label(new Rect(rect.x, rect.y - 18f, rect.width, 18f), hint, labelStyle);
                }
            }

            GUI.color = prev;
        }

        private static string FormatDistance(float meters)
        {
            if (meters >= 1000f)
                return (meters / 1000f).ToString("0.00") + " km";
            return Mathf.RoundToInt(meters) + " m";
        }

        private void EnsureStyles()
        {
            if (labelStyle != null && boxStyle != null)
                return;

            labelStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(1f, 0.86f, 0.3f, 1f) }
            };
            boxStyle = new GUIStyle(GUI.skin.box)
            {
                normal = { background = MakeSolidTexture(new Color(0.04f, 0.05f, 0.07f, 0.82f)) }
            };
        }

        private static Texture2D MakeSolidTexture(Color color)
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }
    }
}
