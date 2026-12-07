#!/usr/bin/env python3
"""Create missing Unity .meta files with deterministic GUIDs (md5 of the asset path).

Why: Unity writes .meta files when the editor opens a project, but agents often add files without
the editor. A missing .meta means a random GUID per checkout, which breaks every scene/prefab
reference to that asset. Run this after adding files under Assets/ and commit the result.
Existing .meta files are never modified. Usage: python3 tools/gen_meta.py [--check]
--check exits 1 if any .meta is missing (used by CI).
"""
import hashlib
import os
import sys

ROOTS = ["Assets"]
SKIP_DIRS_SUFFIX = ("~",)
SKIP_FILES = (".gitkeep", ".DS_Store")

COMMON_TAIL = "  externalObjects: {}\n"
FOLDER = "folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
DEFAULT = "DefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
MONO = ("MonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n"
        "  executionOrder: 0\n  icon: {instanceID: 0}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
ASMDEF = "AssemblyDefinitionImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
TEXT = "TextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
NATIVE = ("NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n  userData: \n"
          "  assetBundleName: \n  assetBundleVariant: \n")
SHADER = ("ShaderImporter:\n  externalObjects: {}\n  defaultTextures: []\n  nonModifiableTextures: []\n"
          "  preprocessorOverride: 0\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")

BY_EXT = {
    ".cs": MONO,
    ".asmdef": ASMDEF,
    ".asmref": ASMDEF,
    ".md": TEXT,
    ".txt": TEXT,
    ".json": TEXT,
    ".csv": TEXT,
    ".asset": NATIVE,
    ".mat": NATIVE,
    ".shader": SHADER,
}


def guid_for(path):
    return hashlib.md5(path.replace(os.sep, "/").encode("utf-8")).hexdigest()


def meta_body(path, is_dir):
    body = FOLDER if is_dir else BY_EXT.get(os.path.splitext(path)[1].lower(), DEFAULT)
    return "fileFormatVersion: 2\nguid: " + guid_for(path) + "\n" + body


def main():
    check = "--check" in sys.argv
    missing = []
    for root in ROOTS:
        if not os.path.isdir(root):
            continue
        for dirpath, dirnames, filenames in os.walk(root):
            dirnames[:] = [d for d in dirnames if not d.endswith(SKIP_DIRS_SUFFIX) and not d.startswith(".")]
            entries = [(os.path.join(dirpath, d), True) for d in dirnames]
            entries += [(os.path.join(dirpath, f), False) for f in filenames
                        if not f.endswith(".meta") and f not in SKIP_FILES and not f.startswith(".")]
            for path, is_dir in entries:
                if os.path.exists(path + ".meta"):
                    continue
                missing.append(path)
                if not check:
                    with open(path + ".meta", "w", newline="\n") as handle:
                        handle.write(meta_body(path, is_dir))
    if check and missing:
        print("Missing .meta files (run: python3 tools/gen_meta.py):")
        for path in missing:
            print("  " + path)
        return 1
    print(("Would create " if check else "Created ") + str(len(missing)) + " .meta file(s)")
    return 0


if __name__ == "__main__":
    sys.exit(main())
