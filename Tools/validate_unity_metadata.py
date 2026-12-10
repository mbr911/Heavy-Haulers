#!/usr/bin/env python3
import json
import re
import sys
from pathlib import Path

ROOT = Path(".")
ASSETS = ROOT / "Assets"
errors = []
guid_owners = {}

for meta in ASSETS.rglob("*.meta"):
    try:
        content = meta.read_text(encoding="utf-8")
    except Exception as exc:
        errors.append(f"Cannot read {meta}: {exc}")
        continue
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
for asmdef in ASSETS.rglob("*.asmdef"):
    meta = Path(str(asmdef) + ".meta")
    if not meta.is_file():
        errors.append(f"Assembly definition has no .meta: {asmdef}")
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

for asmdef in ASSETS.rglob("*.asmdef"):
    try:
        data = json.loads(asmdef.read_text(encoding="utf-8"))
    except Exception:
        continue
    for reference in data.get("references", []):
        if reference in asmdefs or reference.startswith("Unity."):
            continue
        if re.fullmatch(r"[0-9a-fA-F]{32}", reference) and reference.lower() in guid_owners:
            continue
        errors.append(f"Unresolved asmdef reference '{reference}' in {asmdef}")

for required in (ASSETS / "Plugins.meta", ASSETS / "Plugins" / "Android.meta"):
    if not required.is_file():
        errors.append(f"Required Unity folder metadata is missing: {required}")

if errors:
    print("Unity metadata / assembly validation FAILED:")
    for error in errors:
        print(" - " + error)
    sys.exit(1)

print(f"Unity metadata / assembly validation passed: {len(guid_owners)} unique GUIDs, {len(asmdefs)} assembly definitions.")
