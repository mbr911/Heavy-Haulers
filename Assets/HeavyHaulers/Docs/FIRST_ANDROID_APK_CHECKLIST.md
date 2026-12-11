# First Android APK — execution checklist

Branch: `chatgpt-edits`  
Editor: Unity `6000.6.0f1`  
First device target: Android ARM64  
Purpose: a real on-device driving test, not the complete launch game.

## First APK scope

The first APK is the DAF 1600 F218 mobile test-drive scene on a bounded flat test ground. It is intended to validate the imported truck, wheel physics, camera, touch steering, throttle/brake/clutch, transmission controls, telemetry HUD and dump-body controls on a real Android device.

It does not claim to contain the production city, open-world streaming, construction-site network, contracts, company management UI, full fleet, final vehicle art or release-grade optimization.

## Repository evidence

- [x] Unity editor version is pinned to 6000.6.0f1.
- [x] The 24 DAF OBJ source parts are present under `Assets/HeavyHaulers/Vehicles/DAF1600F218/Models/LOD0_Parts/`.
- [x] The DAF Editor authoring tool creates the truck prefab and mobile test-drive scene.
- [x] The generated test-drive scene creates an EventSystem, mobile HUD, touch steering and pedal controls.
- [x] The Android manifest includes Internet and network-state permissions.
- [x] Android local build settings are configured for IL2CPP, ARM64 and landscape.
- [x] A local Editor menu entry exists at **Heavy Haulers → Build → Build Android Development APK**.
- [x] The build entry validates all 24 imported DAF OBJ parts before authoring.
- [x] The build entry selects **Both** input systems because the generated scene currently uses Unity's StandaloneInputModule while the project also includes the Input System package.
- [ ] A generated DAF prefab and test-drive scene have been saved by Unity in this branch.
- [ ] The generated test-drive scene is present and enabled in Build Settings.
- [ ] Unity has completed package resolution and script compilation without blocking errors.
- [ ] The DAF prefab passes its production setup validation inside Unity.
- [ ] The test-drive scene passes a short Play Mode check for spawning, camera, touch UI, steering, pedals, transmission and dump-body controls.
- [ ] A local Android development APK is built and installed on the target phone.
- [ ] The APK package identifier is reviewed and fixed before distributing builds that must install as updates.

## One-time Unity/PC checkpoint

1. Open the repository root in Unity 6000.6.0f1 on branch `chatgpt-edits`.
2. Let the first import and package resolution finish. Resolve compile errors before generating assets.
3. Confirm the 24 OBJ parts are imported as GameObjects. Do not re-export or modify the source geometry for this checkpoint.
4. Run **Heavy Haulers → Vehicle Tools → Build DAF 1600 F218 Production Truck** once. This creates the prefab, catalog and `DAF1600F218_TestDrive.unity`.
5. Inspect the generated truck orientation, wheel contact, dump-body hinge and camera. Correct only measured integration issues.
6. Run the generated scene in Play Mode and verify touch controls using the Game view/device input path.
7. Run **Heavy Haulers → Build → Build Android Development APK**.
8. Install the generated APK at `builds/HeavyHaulers-DAF-Android.apk` on the Android phone and perform the on-device control/thermal/frame-time check.

## Build safety

- This is a local Unity Editor build path. It does not require GitHub Actions to activate a Unity license.
- The repository validation workflow is static metadata validation only; it must not be changed to run Unity or use Unity credentials.
- Do not add `UNITY_EMAIL`, `UNITY_PASSWORD` or `UNITY_LICENSE` secrets or invoke a cloud Unity build.
- Do not treat source presence or a successful metadata workflow as proof that Unity compiled, the scene ran, or an APK was produced.

## Remaining release decisions

The current project settings do not store an explicit Android application identifier; Unity may derive a default from the company/product names. Choose and set a stable reverse-DNS package identifier before distributing repeat-installable test builds. This is intentionally not guessed in source.

The current scene is a flat-ground vehicle test. The first production city, terrain streaming, construction sites and career loop are later milestones, not blockers for this first driving APK.
