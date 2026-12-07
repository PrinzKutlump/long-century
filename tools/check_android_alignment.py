"""Check 16 KiB alignment of native libraries packaged in Android artifacts."""

import argparse
import json
import shutil
import subprocess
import sys
from pathlib import Path
from tempfile import TemporaryDirectory
from zipfile import BadZipFile, ZipFile

PAGE_SIZE = 16 * 1024


def check_elf(library):
    headers = subprocess.check_output(
        ["readelf", "--program-headers", "--wide", library], text=True
    )
    segments = [fields for line in headers.splitlines() if (fields := line.split())[:1] == ["LOAD"]]
    if not segments:
        raise ValueError("ELF has no LOAD segments")
    for segment in segments:
        offset, address = (int(field, 16) for field in segment[1:3])
        alignment = int(segment[-1], 16)
        if alignment < PAGE_SIZE or alignment & (alignment - 1):
            raise ValueError(f"LOAD segment at {offset:#x} has alignment {alignment:#x}")
        if (address - offset) % PAGE_SIZE:
            raise ValueError(f"LOAD segment at {offset:#x} is not congruent with address {address:#x}")


def check_artifact(artifact, zipalign, bundletool):
    failures = []
    with ZipFile(artifact) as archive, TemporaryDirectory() as directory:
        libraries = [
            member for member in archive.infolist()
            if not member.is_dir() and member.filename.endswith(".so")
        ]
        library = Path(directory) / "library.so"
        for member in libraries:
            try:
                with archive.open(member) as source, library.open("wb") as target:
                    shutil.copyfileobj(source, target)
                check_elf(library)
            except (ValueError, subprocess.CalledProcessError) as error:
                failures.append(f"{artifact}:{member.filename}: {error}")

    if artifact.suffix == ".apk":
        # zipalign checks the on-disk offsets of uncompressed shared libraries.
        if subprocess.run([zipalign, "-c", "-P", "16", "4", artifact]).returncode:
            failures.append(f"{artifact}: zipalign failed; use zipalign -c -P 16 -v 4 to show offsets")
    elif libraries:
        # An AAB is not installed directly. Its config controls generated APK offsets.
        config = subprocess.check_output(
            ["java", "-jar", bundletool, "dump", "config", f"--bundle={artifact}"],
            text=True,
        )
        optimizations = json.loads(config).get("optimizations", {})
        native = optimizations.get("uncompressNativeLibraries", {})
        if native.get("alignment") != "PAGE_ALIGNMENT_16K":
            failures.append(f"{artifact}: bundle config does not request PAGE_ALIGNMENT_16K")

    for failure in failures:
        print(failure, file=sys.stderr)
    if not failures:
        print(f"{artifact}: 16 KiB alignment checks passed ({len(libraries)} native libraries)")
    return not failures


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--zipalign", required=True)
    parser.add_argument("--bundletool", required=True)
    parser.add_argument("artifacts", nargs="+", type=Path)
    args = parser.parse_args()
    success = True
    for artifact in args.artifacts:
        if artifact.suffix not in {".apk", ".aab"}:
            parser.error(f"expected an APK or AAB: {artifact}")
        try:
            passed = check_artifact(artifact, args.zipalign, args.bundletool)
        except (BadZipFile, OSError, ValueError, subprocess.CalledProcessError) as error:
            print(f"{artifact}: {error}", file=sys.stderr)
            passed = False
        success &= passed
    return 0 if success else 1


if __name__ == "__main__":
    sys.exit(main())
