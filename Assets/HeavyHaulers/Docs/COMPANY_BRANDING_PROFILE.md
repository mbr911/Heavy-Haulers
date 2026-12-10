# Company Branding Profile

## Implemented source foundation

CompanyBrandingProfile stores the player's editable company identity independently from the career economy record:

- company display name (1–32 characters);
- selected logo asset key (safe identifier only; no external path or URL);
- primary and secondary brand colors in #RRGGBB format.

The default profile is a neutral starter identity. The name, logo key and colors are editable data, not a final art direction or a locked company name. Logo keys are intended to resolve to locally bundled logo/emblem assets; this implementation does not download images or load arbitrary filesystem paths.

CompanyBrandingProfileFile writes JSON under Unity's Application.persistentDataPath, validates values before saving/loading, writes through a temporary file, and keeps a previous valid backup. The feature has no server, account, subscription or network dependency.

## Integration still required

- [ ] Add a company identity screen to the production Canvas.
- [ ] Populate a curated local logo/emblem library and bind each safe logo key to its Sprite.
- [ ] Add name editing and primary/secondary color selection controls.
- [ ] Apply the selected branding to truck liveries/decals, company premises, documents and employee uniforms where those assets exist.
- [ ] Decide whether the initial career flow asks the player to name the company or starts with the default profile.

## Verification boundary

Focused Edit Mode test source covers defaults, valid round-trip persistence, invalid names/logo keys/colors and backup recovery. Tests have not been executed in Unity in this environment. The logo is represented by a local asset key; no final logo artwork or production UI has been created.
