#!/usr/bin/env python3
"""Fail if the Unity version pin in ProjectVersion.txt is malformed or inconsistent with docs/AGENTS."""
import re
import sys

text = open("ProjectSettings/ProjectVersion.txt", encoding="utf-8").read()
version = re.search(r"m_EditorVersion: (\S+)", text)
with_rev = re.search(r"m_EditorVersionWithRevision: (\S+) \(([0-9a-f]{12})\)", text)
if not version or not with_rev or version.group(1) != with_rev.group(1):
    print("ProjectVersion.txt is malformed")
    sys.exit(1)
if not re.fullmatch(r"6000\.\d+\.\d+f\d+", version.group(1)):
    print("Expected a Unity 6 version (6000.x.yfz), got " + version.group(1))
    sys.exit(1)
agents = open("AGENTS.md", encoding="utf-8").read()
if version.group(1) not in agents:
    print("AGENTS.md must mention the pinned Unity version " + version.group(1))
    sys.exit(1)
print("Unity version pin OK: " + version.group(1))
