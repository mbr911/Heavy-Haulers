#!/usr/bin/env python3
import json
import re
import sys
from pathlib import Path

try:
    import yaml
except ImportError:
    yaml = None

ROOT = Path(".")
ASSETS = ROOT / "Assets"
errors = []
guid_owners = {}

# Every Unity asset and folder must have a sibling metadata file.
for asset in ASSETS.rglob("*"):
    if asset.name.endswith(".meta"):
        continue
    if not asset.is_file() and not asset.is_dir():
        continue
    meta = Path(str(asset) + ".meta")
    if not meta.is_file():
        errors.append(f"Missing .meta: {asset}")

for meta in ASSETS.rglob("*.meta"):
    try:
        raw_content = meta.read_bytes()
        if not raw_content.endswith(b"\n"):
            errors.append(f"Missing final newline: {meta}")
        content = raw_content.decode("utf-8")
    except Exception as exc:
        errors.append(f"Cannot read {meta}: {exc}")
        continue

    if yaml is None:
        errors.append("Cannot validate .meta YAML: install PyYAML (python -m pip install PyYAML)")
    else:
        try:
            yaml.safe_load(content)
        except yaml.YAMLError as exc:
            errors.append(f"Invalid YAML in {meta}: {exc}")

    asset_path = Path(str(meta)[:-5])
    expected_importer = None
    if asset_path.is_dir():
        expected_importer = "DefaultImporter"
        if "folderAsset: yes" not in content:
            errors.append(f"Folder metadata is missing folderAsset: yes: {meta}")
    elif asset_path.suffix == ".cs":
        expected_importer = "MonoImporter"
    elif asset_path.suffix == ".md":
        expected_importer = "TextScriptImporter"
    elif asset_path.suffix.lower() in {".ogg", ".mp3", ".wav"}:
        expected_importer = "AudioImporter"
    if expected_importer and not re.search(r"^" + expected_importer + r":\\s*$", content, re.MULTILINE):
        errors.append(f"Unexpected or missing {expected_importer} block: {meta}")

    match = re.search(r"^guid:\s*([0-9a-fA-F]{32})\s*$", content, re.MULTILINE)
    if not match:
        errors.append(f"Missing or malformed GUID: {meta}")
        continue
    guid = match.group(1).lower()
    if guid in guid_owners:
        errors.append(f"Duplicate GUID {guid}: {guid_owners[guid]} and {meta}")
    else:
        guid_owners[guid] = meta

asmdefs = {}
asmdef_data = {}
for asmdef in ASSETS.rglob("*.asmdef"):
    try:
        data = json.loads(asmdef.read_text(encoding="utf-8"))
    except Exception as exc:
        errors.append(f"Invalid asmdef JSON {asmdef}: {exc}")
        continue
    name = data.get("name")
    if not name:
        errors.append(f"Assembly definition has no name: {asmdef}")
        continue
    if name in asmdefs:
        errors.append(f"Duplicate assembly name {name}: {asmdefs[name]} and {asmdef}")
    asmdefs[name] = asmdef
    asmdef_data[asmdef] = data

for asmdef, data in asmdef_data.items():
    for reference in data.get("references", []):
        if reference in asmdefs or reference.startswith("Unity."):
            continue
        if re.fullmatch(r"[0-9a-fA-F]{32}", reference) and reference.lower() in guid_owners:
            continue
        errors.append(f"Unresolved asmdef reference '{reference}' in {asmdef}")

# Validate known package namespaces against the assembly owning each C# file.
namespace_assemblies = {
    "UnityEngine.UI": "Unity.ugui",
    "UnityEngine.EventSystems": "Unity.ugui",
    "UnityEngine.InputSystem": "Unity.InputSystem",
    "UnityEngine.InputSystem.UI": "Unity.InputSystem",
    "UnityEditor.UI": "Unity.ugui",
}
for source in ASSETS.rglob("*.cs"):
    owning_asmdef = None
    for parent in (source.parent, *source.parents):
        candidates = sorted(parent.glob("*.asmdef"))
        if candidates:
            owning_asmdef = candidates[0]
            break
    if owning_asmdef is None:
        continue

    data = asmdef_data[owning_asmdef]
    references = set(data.get("references", []))
    optional_references = set(data.get("optionalUnityReferences", []))
    try:
        source_text = source.read_text(encoding="utf-8")
    except Exception as exc:
        errors.append(f"Cannot read C# source {source}: {exc}")
        continue

    for namespace, assembly in namespace_assemblies.items():
        if not re.search(r"^\s*using\s+" + re.escape(namespace) + r"(?:\s*;|\.)", source_text, re.MULTILINE):
            continue
        if assembly not in references:
            errors.append(f"{source} uses {namespace}, but {owning_asmdef} does not reference {assembly}")

    if re.search(r"^\s*using\s+NUnit\.Framework(?:\s*;|\.)", source_text, re.MULTILINE):
        if "TestAssemblies" not in optional_references and "nunit.framework.dll" not in data.get("precompiledReferences", []):
            errors.append(f"{source} uses NUnit.Framework, but {owning_asmdef} does not enable TestAssemblies")

    if re.search(r"^\s*using\s+UnityEngine\.TestTools(?:\s*;|\.)", source_text, re.MULTILINE):
        if "TestAssemblies" not in optional_references:
            errors.append(f"{source} uses UnityEngine.TestTools, but {owning_asmdef} does not enable TestAssemblies")

    if data.get("name") != "HeavyHaulers.Runtime":
        for match in re.finditer(r"^\s*using\s+(HeavyHaulers(?:\.[A-Za-z0-9_.]+)?)\s*;", source_text, re.MULTILINE):
            namespace = match.group(1)
            required_assembly = "HeavyHaulers.Editor" if namespace.startswith("HeavyHaulers.Editor") else "HeavyHaulers.Runtime"
            if required_assembly != data.get("name") and required_assembly not in references:
                errors.append(f"{source} uses {namespace}, but {owning_asmdef} does not reference {required_assembly}")

for required in (ASSETS / "Plugins.meta", ASSETS / "Plugins" / "Android.meta"):
    if not required.is_file():
        errors.append(f"Required Unity folder metadata is missing: {required}")

if errors:
    print("Unity metadata / assembly validation FAILED:")
    for error in errors:
        print(" - " + error)
    sys.exit(1)

print(f"Unity metadata / assembly validation passed: {len(guid_owners)} unique GUIDs, {len(asmdefs)} assembly definitions.")
