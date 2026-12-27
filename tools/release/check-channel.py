#!/usr/bin/env python3
"""Release channel check (CI, build-msi.yml step "Release channel marker").

A tag v<version> publishes docs/release-notes/<version>.md as a GitHub release. Without
docs/release-notes/<version>.prerelease it becomes the public latest release, which every installed copy is
offered (ReleaseFeed reads releases/latest). 1.0.33 shipped that way by accident, so the channel must now be chosen
on purpose: the release notes of the csproj version need exactly one marker,
  <version>.prerelease  -> pre-release, not latest (default for anything not yet checked on the owner's PC)
  <version>.release     -> public latest
Neither (or both) fails the build. Run from the repository root; --version overrides the csproj version (tests).
"""
import os, re, sys

def csproj_version(root):
    text = open(os.path.join(root, "YajesPlus.csproj"), encoding="utf-8-sig").read()
    m = re.search(r"<Version>\s*([^<\s]+)\s*</Version>", text)
    if not m:
        raise SystemExit("No <Version> in YajesPlus.csproj.")
    return m.group(1)

def check(root, version):
    notes = os.path.join(root, "docs", "release-notes")
    md = os.path.join(notes, f"{version}.md")
    pre = os.path.exists(os.path.join(notes, f"{version}.prerelease"))
    rel = os.path.exists(os.path.join(notes, f"{version}.release"))
    if not os.path.exists(md):
        return [f"docs/release-notes/{version}.md is missing (release notes of the csproj version)."]
    if pre and rel:
        return [f"docs/release-notes/{version} has both .prerelease and .release; keep one."]
    if not pre and not rel:
        return [f"docs/release-notes/{version}.md has no channel marker: add docs/release-notes/{version}.prerelease "
                f"(pre-release, not latest) or docs/release-notes/{version}.release (public latest)."]
    return []

def main(argv):
    root = "."
    version = None
    if "--version" in argv:
        version = argv[argv.index("--version") + 1]
    if "--root" in argv:
        root = argv[argv.index("--root") + 1]
    version = version or csproj_version(root)
    errors = check(root, version)
    if errors:
        for e in errors:
            print(f"::error::{e}")
        return 1
    channel = "pre-release (not latest)" if os.path.exists(os.path.join(root, "docs", "release-notes", f"{version}.prerelease")) else "public latest"
    print(f"Release channel for {version}: {channel}")
    return 0

if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
