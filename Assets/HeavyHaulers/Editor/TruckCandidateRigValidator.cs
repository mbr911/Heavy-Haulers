#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HeavyHaulers.Vehicle;
using UnityEditor;
using UnityEngine;

namespace HeavyHaulers.Editor
{
    public static class TruckCandidateRigValidator
    {
        private static readonly string[] PrefabPaths =
        {
            "Assets/HeavyHaulers/Vehicles/ExternalCandidates/Tevy/Prefabs/Tevy_Visual.prefab",
            "Assets/HeavyHaulers/Vehicles/ExternalCandidates/MAN_TGS_8x4/Prefabs/MAN_TGS_8x4.prefab"
        };

        [MenuItem("Heavy Haulers/Assets/Validate Tevy and MAN TGS 8x4 Rigs")]
        public static void ValidateCandidateRigs()
        {
            StringBuilder report = new StringBuilder();
            report.AppendLine("# Truck runtime rig structural validation");
            report.AppendLine();
            report.AppendLine("Structural prefab check only; it does not validate handling, factory specifications, suspension calibration or runtime behaviour.");
            report.AppendLine();

            int passed = 0;
            int failed = 0;
            for (int i = 0; i < PrefabPaths.Length; i++)
            {
                string path = PrefabPaths[i];
                List<string> issues = new List<string>();
                GameObject prefab = PrefabUtility.LoadPrefabContents(path);
                if (prefab == null)
                {
                    failed++;
                    report.AppendLine("## FAIL — " + path);
                    report.AppendLine("- Prefab could not be loaded. Run the candidate installer first.");
                    report.AppendLine();
                    continue;
                }

                try
                {
                    int expectedWheels = i == 0 ? 6 : 8;
                    int expectedAxles = i == 0 ? 3 : 4;
                    TruckCandidateModelMarker marker = prefab.GetComponent<TruckCandidateModelMarker>();
                    TruckCandidateRigDescriptor rig = prefab.GetComponent<TruckCandidateRigDescriptor>();
                    LODGroup lodGroup = prefab.GetComponent<LODGroup>();
                    WheelCollider[] colliders = prefab.GetComponentsInChildren<WheelCollider>(true);
                    Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>(true);

                    if (marker == null) issues.Add("Missing TruckCandidateModelMarker.");
                    if (i == 1 && marker != null && marker.FactoryReferenceId != "man-tgs-8x4-medium-height-tipper-uk-2022")
                        issues.Add("MAN TGS 8×4 is missing its factory reference link.");
                    if (i == 0 && marker != null && !string.IsNullOrWhiteSpace(marker.FactoryReferenceId))
                        issues.Add("Tevy must not inherit MAN TGS 8×4 reference metadata.");
                    Transform cabSteeringWheel = prefab.GetComponentsInChildren<Transform>(true)
                        .FirstOrDefault(transform => string.Equals(
                            transform.name, "Steering_Wheel", StringComparison.OrdinalIgnoreCase));
                    if (i == 1 && cabSteeringWheel == null)
                        issues.Add("MAN TGS 8×4 is missing the source Steering_Wheel transform required by the model-relative cab camera.");
                    if (rig == null) issues.Add("Missing TruckCandidateRigDescriptor.");
                    if (lodGroup == null)
                        issues.Add("Missing LODGroup.");
                    else
                    {
                        LOD[] lods = lodGroup.GetLODs();
                        if (lods.Length != 3 || lods.Any(lod => lod.renderers == null || lod.renderers.Length == 0))
                            issues.Add("Expected three populated LOD levels.");
                        else
                        {
                            if (lods[0].renderers.Length != lods[1].renderers.Length ||
                                lods[0].renderers.Length != lods[2].renderers.Length)
                                issues.Add("LOD renderer counts differ; verify all moving parts exist at every detail level.");
                            if (!(lods[0].screenRelativeTransitionHeight > lods[1].screenRelativeTransitionHeight &&
                                  lods[1].screenRelativeTransitionHeight > lods[2].screenRelativeTransitionHeight &&
                                  lods[2].screenRelativeTransitionHeight > 0f))
                                issues.Add("LOD transition thresholds are not in descending order.");

                            HashSet<Renderer> seenLodRenderers = new HashSet<Renderer>();
                            for (int lodIndex = 0; lodIndex < lods.Length; lodIndex++)
                            {
                                foreach (Renderer lodRenderer in lods[lodIndex].renderers)
                                {
                                    if (lodRenderer == null)
                                    {
                                        issues.Add("LOD" + lodIndex + " contains a null renderer reference.");
                                        continue;
                                    }
                                    if (!lodRenderer.transform.IsChildOf(prefab.transform))
                                        issues.Add("LOD" + lodIndex + " references a renderer outside the candidate prefab.");
                                    if (!seenLodRenderers.Add(lodRenderer))
                                        issues.Add("A renderer is duplicated across LOD levels: " + lodRenderer.name + ".");
                                    if (lodRenderer.sharedMaterials == null || lodRenderer.sharedMaterials.Length == 0 ||
                                        lodRenderer.sharedMaterials.Any(material => material == null))
                                        issues.Add("A renderer has missing material slots: " + lodRenderer.name + ".");
                                }
                            }
                        }
                    }
                    if (marker != null && marker.WheelMeshes.Length != expectedWheels)
                        issues.Add("Expected " + expectedWheels + " wheel mesh roots; found " + marker.WheelMeshes.Length + ".");
                    if (colliders.Length != expectedWheels)
                        issues.Add("Expected " + expectedWheels + " WheelCollider anchors; found " + colliders.Length + ".");
                    if (i == 0 && colliders.Any(w => w.enabled))
                        issues.Add("Tevy visual-candidate WheelColliders must remain disabled.");
                    if (i == 1 && colliders.Any(w => !w.enabled))
                        issues.Add("Every MAN TGS 8×4 production WheelCollider must be enabled.");
                    if (colliders.Any(w => !IsFinite(w.radius) || w.radius < 0.2f || w.radius > 1.5f))
                        issues.Add("One or more WheelCollider radii are invalid or outside the supported candidate range.");
                    if (colliders.Any(w => !IsFinite(w.suspensionDistance) ||
                        w.suspensionDistance < 0.05f || w.suspensionDistance > 0.5f))
                        issues.Add("One or more WheelCollider suspension distances are invalid or outside the candidate inspection range.");
                    if (prefab.transform.localScale != Vector3.one)
                        issues.Add("Candidate prefab root scale is not one; verify import normalization before physics calibration.");

                    WheelVisualSync wheelVisualSync = prefab.GetComponent<WheelVisualSync>();
                    if (wheelVisualSync == null)
                    {
                        issues.Add("WheelVisualSync is missing.");
                    }
                    else
                    {
                        WheelVisualBinding[] bindings = wheelVisualSync.WheelBindings;
                        if (bindings == null || bindings.Length != expectedWheels)
                        {
                            issues.Add("WheelVisualSync must contain one binding per physical wheel end.");
                        }
                        else
                        {
                            foreach (WheelVisualBinding binding in bindings)
                            {
                                if (binding == null || binding.wheelCollider == null ||
                                    !colliders.Contains(binding.wheelCollider))
                                {
                                    issues.Add("A wheel visual binding has no matching candidate WheelCollider.");
                                    continue;
                                }
                                if (binding.visualRoots == null || binding.visualRoots.Length != 3 ||
                                    binding.visualRoots.Any(visual => visual == null))
                                {
                                    issues.Add("Each wheel collider must drive a matching wheel visual in all three LOD levels.");
                                    continue;
                                }
                                if (lodGroup != null)
                                {
                                    LOD[] wheelLods = lodGroup.GetLODs();
                                    if (wheelLods.Length == 3)
                                    {
                                        for (int lodIndex = 0; lodIndex < 3; lodIndex++)
                                        {
                                            if (wheelLods[lodIndex].renderers == null)
                                            {
                                                issues.Add("LOD" + lodIndex + " has no renderer list for wheel visual validation.");
                                                continue;
                                            }
                                            Renderer[] wheelRenderers =
                                                binding.visualRoots[lodIndex].GetComponentsInChildren<Renderer>(true);
                                            if (wheelRenderers.Length == 0 ||
                                                wheelRenderers.Any(renderer => !wheelLods[lodIndex].renderers.Contains(renderer)))
                                                issues.Add("A wheel visual binding points outside its matching LOD" + lodIndex + " renderer set.");
                                        }
                                    }
                                }
                            }
                            if (bindings.Select(binding => binding == null ? null : binding.wheelCollider)
                                .Where(collider => collider != null).Distinct().Count() != expectedWheels)
                                issues.Add("Wheel visual bindings do not map uniquely to every wheel collider.");
                        }
                    }

                    if (rig != null)
                    {
                        if (rig.AxleGroups == null || rig.AxleGroups.Length != expectedAxles)
                            issues.Add("Expected " + expectedAxles + " axle groups.");
                        else
                        {
                            foreach (TruckCandidateAxleGroup axle in rig.AxleGroups)
                            {
                                if (axle == null || axle.wheelMeshes == null || axle.wheelMeshes.Length != 2)
                                    issues.Add("An axle group does not contain exactly two wheel ends.");
                                if (axle == null || axle.wheelColliders == null || axle.wheelColliders.Length != 2 ||
                                    axle.wheelColliders.Any(w => w == null))
                                    issues.Add("An axle group has missing WheelCollider references.");
                            }
                        }
                        if (rig.DumpBodyPivot == null) issues.Add("Dump-body pivot reference is missing.");
                        if (rig.EstimatedAxleCount != expectedAxles)
                            issues.Add("Stored axle count does not match the candidate layout.");

                        if (i == 0)
                        {
                            if (!rig.IsArticulated || rig.ArticulationPivot == null)
                                issues.Add("Tevy is missing its articulated front-frame pivot.");
                            if (rig.AxleGroups != null && rig.AxleGroups.Any(axle => axle != null && axle.steeringCandidate))
                                issues.Add("Tevy must steer through frame articulation, not steerable wheel axles.");
                            TruckArticulatedSteeringController articulatedController =
                                prefab.GetComponent<TruckArticulatedSteeringController>();
                            if (articulatedController == null || articulatedController.ArticulationPivot != rig.ArticulationPivot)
                                issues.Add("Tevy articulated steering controller is missing or points to the wrong frame pivot.");
                            TruckHydraulicActuatorVisual[] hydraulicVisuals =
                                prefab.GetComponents<TruckHydraulicActuatorVisual>();
                            if (hydraulicVisuals.Length != 12)
                                issues.Add("Tevy must have four hydraulic visual pairs across all three LODs.");
                            foreach (TruckHydraulicActuatorVisual hydraulicVisual in hydraulicVisuals)
                            {
                                if (hydraulicVisual.BarrelAnchor == null || hydraulicVisual.RodAnchor == null ||
                                    hydraulicVisual.BarrelAnchor.GetComponentsInChildren<Renderer>(true).Length == 0 ||
                                    hydraulicVisual.RodAnchor.GetComponentsInChildren<Renderer>(true).Length == 0)
                                {
                                    issues.Add("A Tevy hydraulic visual has missing or renderer-free source anchors.");
                                    continue;
                                }
                                string actuatorName = hydraulicVisual.BarrelAnchor.name.ToLowerInvariant();
                                if (actuatorName.Contains("steer_ram") &&
                                    !hydraulicVisual.RodAnchor.IsChildOf(rig.ArticulationPivot))
                                    issues.Add("A Tevy steering ram rod is not attached to the articulated front frame.");
                                if (actuatorName.Contains("hoist_ram") &&
                                    !hydraulicVisual.RodAnchor.IsChildOf(rig.DumpBodyPivot))
                                    issues.Add("A Tevy hoist ram rod is not attached to the dump-body pivot.");
                            }
                            if (prefab.GetComponents<TruckProceduralHydraulicActuator>().Length != 0)
                                issues.Add("Tevy should use its supplied hydraulic meshes, not the procedural MAN TGS 8×4 ram.");
                        }
                        else
                        {
                            if (rig.IsArticulated || rig.ArticulationPivot != null)
                                issues.Add("MAN TGS 8×4 should use conventional wheel steering, not frame articulation.");
                            if (rig.AxleGroups != null && rig.AxleGroups.Length == 4)
                            {
                                if (!rig.AxleGroups[0].steeringCandidate || !rig.AxleGroups[1].steeringCandidate ||
                                    rig.AxleGroups[2].steeringCandidate || rig.AxleGroups[3].steeringCandidate)
                                    issues.Add("MAN TGS 8×4 steering axle hints do not match the first two axles.");
                                if (rig.AxleGroups[0].driveCandidate || rig.AxleGroups[1].driveCandidate ||
                                    !rig.AxleGroups[2].driveCandidate || !rig.AxleGroups[3].driveCandidate)
                                    issues.Add("MAN TGS 8×4 drive axle hints do not match the rear tandem.");
                                if (rig.AxleGroups.Any(axle => axle == null || !axle.hasExplicitBrakeCircuit) ||
                                    !rig.AxleGroups[0].usesFrontBrakeCircuit || !rig.AxleGroups[1].usesFrontBrakeCircuit ||
                                    rig.AxleGroups[2].usesFrontBrakeCircuit || rig.AxleGroups[3].usesFrontBrakeCircuit)
                                    issues.Add("MAN TGS 8×4 pneumatic brake circuits are not mapped to front steering axles and rear tandem axles.");
                            }
                            TruckTipperTailgateController tailgateController =
                                prefab.GetComponent<TruckTipperTailgateController>();
                            if (tailgateController == null || tailgateController.DumpBody != prefab.GetComponent<TruckDumpBodyController>() ||
                                tailgateController.TailgatePivot == null)
                                issues.Add("MAN TGS 8×4 top-hinged tailgate controller is missing or has incomplete references.");
                            else if (!tailgateController.TailgatePivot.IsChildOf(rig.DumpBodyPivot))
                                issues.Add("MAN TGS 8×4 tailgate pivot is not attached to the moving dump body.");
                            if (prefab.GetComponents<TruckHydraulicActuatorVisual>().Length != 0)
                                issues.Add("MAN TGS 8×4 should not reference non-existent source hydraulic meshes.");
                            TruckProceduralHydraulicActuator[] proceduralActuators =
                                prefab.GetComponents<TruckProceduralHydraulicActuator>();
                            if (proceduralActuators.Length != 1)
                                issues.Add("MAN TGS 8×4 must have one generated front hydraulic ram visual.");
                            foreach (TruckProceduralHydraulicActuator actuator in proceduralActuators)
                            {
                                if (actuator.BaseAnchor == null || actuator.RodAnchor == null ||
                                    actuator.BarrelVisual == null || actuator.RodVisual == null)
                                {
                                    issues.Add("MAN TGS 8×4 generated front ram has missing anchor or visual references.");
                                    continue;
                                }
                                if (actuator.BaseAnchor.parent == null ||
                                    !string.Equals(actuator.BaseAnchor.parent.name, "Body", StringComparison.OrdinalIgnoreCase))
                                    issues.Add("MAN TGS 8×4 front ram base anchor is not attached to the chassis Body.");
                                if (!actuator.RodAnchor.IsChildOf(rig.DumpBodyPivot))
                                    issues.Add("MAN TGS 8×4 front ram rod anchor is not attached to the moving dump body.");
                            }

                            if (rig.DumpBodyPivot != null && rig.AxleGroups != null &&
                                rig.AxleGroups.Length == 4 && rig.AxleGroups[3] != null &&
                                rig.AxleGroups[3].wheelMeshes != null &&
                                rig.AxleGroups[3].wheelMeshes.Length == 2 &&
                                rig.AxleGroups[3].wheelMeshes.All(wheel => wheel != null))
                            {
                                Vector3 rearAxleCenter =
                                    (rig.AxleGroups[3].wheelMeshes[0].position +
                                     rig.AxleGroups[3].wheelMeshes[1].position) * 0.5f;
                                float hingeOffset = Mathf.Abs(rig.DumpBodyPivot.position.z - rearAxleCenter.z);
                                if (hingeOffset > 0.05f)
                                    issues.Add("MAN TGS 8×4 dump-body hinge is not aligned with the rear axle centreline (" +
                                        hingeOffset.ToString("F3") + " m offset).");

                                Transform bedRoot = marker == null || marker.DumpBodyMeshes.Length == 0
                                    ? null : marker.DumpBodyMeshes[0];
                                if (bedRoot == null)
                                    issues.Add("MAN TGS 8×4 bed root is missing for front-lift direction validation.");
                                else
                                {
                                    Bounds bedBounds = GetRendererBounds(bedRoot);
                                    if (bedBounds.max.z <= rig.DumpBodyPivot.position.z + 0.5f)
                                        issues.Add("MAN TGS 8×4 dump body has no forward section ahead of its rear hinge to lift.");
                                }
                            }
                            else
                            {
                                issues.Add("MAN TGS 8×4 rear axle references are unavailable for dump-body hinge validation.");
                            }
                        }

                        TruckDumpBodyController dumpController = prefab.GetComponent<TruckDumpBodyController>();
                        if (dumpController == null)
                            issues.Add("TruckDumpBodyController is missing.");
                        else
                        {
                            if (dumpController.DumpBodyPivot != rig.DumpBodyPivot)
                                issues.Add("Dump-body controller and rig descriptor use different pivots.");
                            if (Vector3.Dot(dumpController.LocalRotationAxis.normalized, Vector3.left) < 0.99f)
                                issues.Add("Dump-body lift axis is not set to negative X for the normalized +Z model.");
                        }
                    }

                    if (marker != null && marker.DumpBodyMeshes.Length == 0)
                        issues.Add("No dump-body mesh/root was classified.");
                    if (renderers.Length == 0)
                        issues.Add("No renderers were found in the prefab.");
                    TruckVehicleController runtimeVehicle = prefab.GetComponent<TruckVehicleController>();
                    if (i == 0 && runtimeVehicle != null)
                        issues.Add("Tevy visual candidate must not contain a production TruckVehicleController.");
                    if (i == 1)
                    {
                        if (runtimeVehicle == null || runtimeVehicle.Profile == null)
                            issues.Add("MAN TGS 8×4 is missing its runtime TruckVehicleController/profile.");
                        else
                        {
                            TruckPhysicsProfile profile = runtimeVehicle.Profile;
                            if (profile.truckId != "man-tgs-8x4-medium-height-tipper" ||
                                profile.forwardGears != 12 || profile.forwardGearRatios == null ||
                                profile.forwardGearRatios.Length != 12 ||
                                Mathf.Abs(profile.finalDriveRatio - 3.7f) > 0.001f)
                                issues.Add("MAN runtime profile does not match the selected D1556/TipMatic 12-speed/3.70 reference setup.");
                            if (profile.totalAxles != 4 || profile.drivenAxles != 2)
                                issues.Add("MAN runtime profile does not specify four axles with two driven rear axles.");
                        }

                        TruckAirBrakeSystem airBrakes = prefab.GetComponent<TruckAirBrakeSystem>();
                        if (airBrakes == null || airBrakes.FoundationBrakeType != TruckFoundationBrakeType.Disc ||
                            prefab.GetComponent<TruckAbsController>() == null)
                            issues.Add("MAN runtime pneumatic disc brakes and ABS are incomplete.");
                        TruckFuelSystem fuel = prefab.GetComponent<TruckFuelSystem>();
                        if (fuel == null || Mathf.Abs(fuel.TankCapacityLitres - 300f) > 0.01f)
                            issues.Add("MAN runtime 300 L diesel fuel system is missing or misconfigured.");
                        if (prefab.GetComponent<Rigidbody>() == null || prefab.GetComponent<BoxCollider>() == null ||
                            prefab.GetComponent<TruckInstanceIdentity>() == null ||
                            prefab.GetComponent<TruckWorkshopSystem>() == null)
                            issues.Add("MAN runtime Rigidbody, chassis collider, identity or workshop persistence component is missing.");
                        if (rig != null && rig.DumpBodyPivot != null &&
                            rig.DumpBodyPivot.GetComponent<BoxCollider>() == null)
                            issues.Add("MAN moving dump body is missing its collision hull.");
                    }

                    Bounds bounds = new Bounds();
                    if (renderers.Length > 0)
                    {
                        bounds = renderers[0].bounds;
                        for (int r = 1; r < renderers.Length; r++)
                            bounds.Encapsulate(renderers[r].bounds);
                    }

                    if (issues.Count == 0)
                    {
                        passed++;
                        report.AppendLine("## PASS — " + (marker == null ? path : marker.DisplayName));
                    }
                    else
                    {
                        failed++;
                        report.AppendLine("## FAIL — " + (marker == null ? path : marker.DisplayName));
                    }

                    report.AppendLine("- Prefab: " + path);
                    report.AppendLine("- Wheel meshes: " + (marker == null ? 0 : marker.WheelMeshes.Length));
                    report.AppendLine("- WheelCollider anchors: " + colliders.Length +
                        (i == 1 ? " (all enabled: " + colliders.All(w => w.enabled) + ")" :
                            " (all disabled: " + colliders.All(w => !w.enabled) + ")"));
                    report.AppendLine("- Prefab root scale: " + prefab.transform.localScale.ToString("F4"));
                    foreach (WheelCollider wheelCollider in colliders.OrderBy(wheel => wheel.name, StringComparer.Ordinal))
                    {
                        report.AppendLine("  - " + wheelCollider.name +
                            ": radius " + wheelCollider.radius.ToString("F3") + " m, suspension " +
                            wheelCollider.suspensionDistance.ToString("F3") + " m, world centre " +
                            wheelCollider.transform.position.ToString("F3") + ", enabled " + wheelCollider.enabled);
                    }
                    WheelVisualSync reportWheelSync = prefab.GetComponent<WheelVisualSync>();
                    report.AppendLine("- Wheel visual bindings: " + (reportWheelSync == null || reportWheelSync.WheelBindings == null
                        ? 0 : reportWheelSync.WheelBindings.Length));
                    report.AppendLine("- Wheel LOD visuals per binding: " + (reportWheelSync == null ||
                        reportWheelSync.WheelBindings == null || reportWheelSync.WheelBindings.Length == 0 ||
                        reportWheelSync.WheelBindings[0] == null || reportWheelSync.WheelBindings[0].visualRoots == null
                        ? 0 : reportWheelSync.WheelBindings[0].visualRoots.Length));
                    report.AppendLine("- LOD levels: " + (lodGroup == null ? 0 : lodGroup.GetLODs().Length));
                    report.AppendLine("- Axle groups: " + (rig == null || rig.AxleGroups == null ? 0 : rig.AxleGroups.Length));
                    int hydraulicCount = rig == null || rig.HydraulicActuators == null ? 0 : rig.HydraulicActuators.Length;
                    report.AppendLine("- Hydraulic actuator transforms: " + hydraulicCount);
                    report.AppendLine("- Source hydraulic visual controllers: " + prefab.GetComponents<TruckHydraulicActuatorVisual>().Length);
                    report.AppendLine("- Procedural hydraulic actuator controllers: " + prefab.GetComponents<TruckProceduralHydraulicActuator>().Length);
                    report.AppendLine("- Articulated steering controller: " + (prefab.GetComponent<TruckArticulatedSteeringController>() != null));
                    report.AppendLine("- Tailgate controller: " + (prefab.GetComponent<TruckTipperTailgateController>() != null));
                    report.AppendLine("- MAN TGS 8×4 cab camera anchor: " + (i == 1
                        ? (cabSteeringWheel == null ? "missing" : "Steering_Wheel transform found; eye offset requires visual calibration")
                        : "not applicable"));
                    report.AppendLine("- Dump-body lift axis: " + (prefab.GetComponent<TruckDumpBodyController>() == null
                        ? "missing" : prefab.GetComponent<TruckDumpBodyController>().LocalRotationAxis.ToString("F3")));
                    if (i == 1 && rig != null && rig.DumpBodyPivot != null &&
                        rig.AxleGroups != null && rig.AxleGroups.Length == 4 &&
                        rig.AxleGroups[3] != null && rig.AxleGroups[3].wheelMeshes != null &&
                        rig.AxleGroups[3].wheelMeshes.Length == 2 &&
                        rig.AxleGroups[3].wheelMeshes.All(wheel => wheel != null))
                    {
                        Vector3 rearCenter = (rig.AxleGroups[3].wheelMeshes[0].position +
                                              rig.AxleGroups[3].wheelMeshes[1].position) * 0.5f;
                        report.AppendLine("- MAN TGS 8×4 rear axle / dump hinge longitudinal offset: " +
                            Mathf.Abs(rig.DumpBodyPivot.position.z - rearCenter.z).ToString("F3") + " m");
                        report.AppendLine("- MAN TGS 8×4 front lift direction: +Z front rotates upward around -X.");
                    }
                    if (hydraulicCount == 0)
                        report.AppendLine("- Note: no separate named hydraulic actuator mesh or generated ram anchors were found.");
                    report.AppendLine("- Steering axle candidates: " + (rig == null || rig.AxleGroups == null
                        ? 0 : rig.AxleGroups.Count(axle => axle != null && axle.steeringCandidate)));
                    report.AppendLine("- Drive axle candidates: " + (rig == null || rig.AxleGroups == null
                        ? 0 : rig.AxleGroups.Count(axle => axle != null && axle.driveCandidate)));
                    report.AppendLine("- Renderer bounds: " + (renderers.Length == 0 ? "unavailable" :
                        bounds.size.x.ToString("F3") + " × " + bounds.size.y.ToString("F3") + " × " + bounds.size.z.ToString("F3") + " Unity units"));
                    foreach (string issue in issues)
                        report.AppendLine("- [ ] " + issue);
                    report.AppendLine();
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(prefab);
                }
            }

            report.AppendLine("## Summary");
            report.AppendLine("- Passed: " + passed);
            report.AppendLine("- Failed: " + failed);
            report.AppendLine("- Result: " + (failed == 0 ? "Structural scaffold checks passed." : "Resolve the listed structural issues."));
            string folder = "Assets/HeavyHaulers/Docs/Asset_Reports";
            EnsureFolder(folder);
            string output = folder + "/TRUCK_CANDIDATE_RIG_VALIDATION.md";
            File.WriteAllText(output, report.ToString(), new UTF8Encoding(false));
            AssetDatabase.Refresh();
            Debug.Log("[Heavy Haulers] Candidate rig validation: " + passed + " passed, " + failed + " failed. Report: " + output);
            EditorUtility.DisplayDialog("Candidate rig validation",
                passed + " passed, " + failed + " failed.\n\nThe report was saved to " + output, "OK");
        }

        private static Bounds GetRendererBounds(Transform root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                return new Bounds(root.position, Vector3.zero);

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
#endif
