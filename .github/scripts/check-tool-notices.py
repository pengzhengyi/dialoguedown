"""Verify the third-party notices inside a packed ddown tool."""

import argparse
import json
import re
from pathlib import Path, PurePosixPath
from zipfile import BadZipFile, ZipFile


def notice_versions(text: str) -> dict[str, str]:
    versions = {}
    for line in text.splitlines():
        if not line.startswith("|"):
            continue
        columns = line.strip("|").split("|")
        if len(columns) != 5:
            continue
        for assembly in re.findall(r"`([^`]+\.dll)`", columns[4]):
            if assembly in versions:
                raise ValueError(f"{assembly} has more than one notice entry")
            versions[assembly] = columns[1].strip()
    return versions


def bundled_assemblies(package: ZipFile) -> dict[str, str]:
    manifests = [
        PurePosixPath(name)
        for name in package.namelist()
        if name.startswith("tools/") and name.endswith("/DialogueDown.Cli.deps.json")
    ]
    if len(manifests) != 1:
        raise ValueError("Expected one DialogueDown.Cli.deps.json in the tool package")

    manifest = manifests[0]
    deps = json.loads(package.read(str(manifest)))
    target = deps["targets"][deps["runtimeTarget"]["name"]]
    owners: dict[str, set[str]] = {}
    for library, assets in target.items():
        for kind in ("runtime", "resources", "runtimeTargets"):
            for asset in assets.get(kind, {}):
                owners.setdefault(PurePosixPath(asset).name, set()).add(library)

    bundled = {}
    for path in map(PurePosixPath, package.namelist()):
        if path.suffix.lower() != ".dll":
            continue
        if not path.is_relative_to(manifest.parent):
            raise ValueError(f"Assembly outside the tool payload: {path}")
        matches = owners.get(path.name, set())
        if len(matches) != 1:
            raise ValueError(f"Cannot identify a single dependency for {path}")
        (library,) = matches
        if deps["libraries"][library]["type"] == "package":
            bundled[path.name] = library.rsplit("/", 1)[1]
    if not bundled:
        raise ValueError("No third-party assemblies found in the tool package")
    return bundled


def verify(path: Path) -> int:
    with ZipFile(path) as package:
        notices = {}
        for name in ("THIRD-PARTY-NOTICES.md", "THIRD-PARTY-NOTICES-WEB-REPORT.md"):
            if name not in package.namelist() or not (text := package.read(name).decode().strip()):
                raise ValueError(f"Missing or empty package notice: {name}")
            notices[name] = text
        documented = notice_versions(notices["THIRD-PARTY-NOTICES.md"])
        bundled = bundled_assemblies(package)

    discrepancies = []
    for assembly, version in sorted(bundled.items()):
        if assembly not in documented:
            discrepancies.append(f"{assembly}: missing notice entry (packed version {version})")
        elif documented[assembly] != version:
            discrepancies.append(f"{assembly}: notice says {documented[assembly]}, package ships {version}")
    for assembly in sorted(documented.keys() - bundled.keys()):
        discrepancies.append(f"{assembly}: notice entry has no packed assembly")
    if discrepancies:
        raise ValueError("\n".join(discrepancies))
    return len(bundled)


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("package", type=Path)
    args = parser.parse_args()
    try:
        count = verify(args.package)
    except (BadZipFile, KeyError, OSError, ValueError) as error:
        raise SystemExit(f"{args.package}: {error}") from None
    print(f"{args.package.name}: both notices present; {count} third-party assemblies listed")


if __name__ == "__main__":
    main()
