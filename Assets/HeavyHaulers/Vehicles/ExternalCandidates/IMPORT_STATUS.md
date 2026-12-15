# External truck candidate import

Package release: truck-model-candidates-2026-12-12-v6

| Candidate | Candidate prefab | Rig scaffold | Status |
|---|---|---|---|
| Tevy | Assets/HeavyHaulers/Vehicles/ExternalCandidates/Tevy/Prefabs/Tevy_Visual.prefab | 3 LODs + disabled WheelColliders + articulated visuals | Visual candidate only |
| MAN TGS 8×4 | Assets/HeavyHaulers/Vehicles/ExternalCandidates/MAN_TGS_8x4/Prefabs/MAN_TGS_8x4.prefab | 3 LODs + enabled 8-wheel physics + powertrain + disc brakes/ABS + fuel + dump controls | Runtime prefab authored; Unity validation pending |

## Remaining work
- Confirm imported scale, orientation, LOD transitions and texture appearance in Unity.
- Confirm wheel collider centres/radii and the generated axle groups against the imported geometry.
- Confirm the Tevy source bed pivot and calibrate the estimated MAN TGS 8×4 rear-bottom dump-body pivot; connect hydraulic actuation geometry.
- MAN TGS 8×4 is linked to the selected Medium Height factory reference. Unity axle-centre geometry must be checked against that build.
- MAN TGS 8×4 is registered in the approved fleet and runtime prefab catalog using the 2022 Medium Height TGS 35.400 reference build.
- The engine, TipMatic ratios, final drive, axle roles, brake architecture and diesel capacity are factory-sourced. The complete torque curve, compressor flow, PTO hydraulic demand, completed-body mass and factory payload/body volume remain unspecified.
- MAN wheel/suspension setup and dump-body volume are generated from imported geometry; gross payload ceiling is derived from legal GVW minus published kerb mass and is not a certified body-specific payload rating.
- Tevy remains a visual-only candidate outside the approved launch fleet.

This installer does not claim that Unity import, prefab generation, runtime, physics or device tests have passed.
