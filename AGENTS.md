# Heavy Haulers — Agent Instructions

These instructions apply to every task and response in this repository.

## Goal
Build a near-complete game around one truck only: MAN TGS 8×4. DAF is not the starter truck and must not be substituted. First make the complete playable loop work:

Main Menu → Career → Hub (Workshop, Garage, Contracts) → Loading → Driving → Delivery → Reward → Save → Continue.

Do not work on anything outside this loop until it works.

## Working method
1. Implement the smallest complete step that advances the playable loop. Do not add new documents, side experiments, or unrequested features.
2. Do not ask the owner technical questions. Make the technical decision and record it in one concise line. Ask the owner only about: default starting language, UI direction, and real contract numbers.
3. Never call anything working or complete unless it has actually been tested in Unity or on a phone. Otherwise label it: "Written, not tested".
4. Every user-facing response must contain exactly five lines:
   - Written: what changed.
   - Actually executed: evidence with file:line.
   - User test now: fewer than five steps.
   - Waiting for: what is needed from the owner.
   - Deferred: what was postponed and why.
   No introductions and no repetition of completed work.
5. Do not rewrite completed work or reopen settled decisions.

## Stop-after-two-failures rule
If the same repair fails twice, stop. State the likely root cause, what was tried, and what Unity evidence is needed. Do not repeat the same attempt and do not add a feature to distract from an unresolved defect.

## Mandatory checks before every push
- Run `python Tools/validate_unity_metadata.py` to validate metadata, GUIDs, asmdefs, and the final newline in every .meta file.
- Check brace/parenthesis balance and semicolons in modified files.
- Check missing `using` directives (including required Unity namespaces such as `UnityEngine.Rendering`) and verify every used built-in Unity module exists in `Packages/manifest.json`.
- Never edit `Packages/manifest.json`, `packages-lock.json`, or `ProjectSettings` manually. Unity is authoritative for these files. Pull the user's current version before any work.
- Never upload ZIP files, `ReviewPackages` directories, or `Library` directories.

## Always forbidden
- Do not change physics, gearbox, brakes, suspension, truck identity, or the truck model unless explicitly requested.
- Never invent specifications, prices, or locations. Put any test data in one file only and mark it `TEST_ONLY`.
- Do not delete existing systems. Before creating a system, search for and extend the existing implementation (for example, `ContextAwareVehicleHUD`).
- Never claim a test or build passed unless it was actually run.

## UI rules
- The authoritative reference is `Docs/HeavyHaulers_UI_Design_Book.html`; implement it as specified.
- Arabic and English must use `PlayerTextLocalization`.
- Language changes only in Settings.
- The driving screen stays LTR and must never be mirrored.
- Driving controls are contextual: show a control only when the truck has the corresponding equipment and its use is currently possible.

## Work order and exit gates
1. Clean localization and drive the MAN TGS 8×4 in a test scene.
2. Connect the complete gameplay loop through one Editor tool that generates the scenes.
3. Implement UI in the design-book order, Workshop first.
4. Android.
5. Only after those gates: additional trucks, world expansion, and polish.

Do not advance to the next stage until the current stage's exit gate has been demonstrated in Unity or on a phone.

## Conflicts
If a user request conflicts with these rules, flag the conflict in one line and carry out the user's explicit request.
