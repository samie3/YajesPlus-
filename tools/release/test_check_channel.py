#!/usr/bin/env python3
"""Tests for check-channel.py: a version with notes but no marker fails, one marker passes, both fail."""
import importlib.util, os, sys, tempfile

here = os.path.dirname(os.path.abspath(__file__))
spec = importlib.util.spec_from_file_location("cc", os.path.join(here, "check-channel.py"))
cc = importlib.util.module_from_spec(spec); sys.dont_write_bytecode = True; spec.loader.exec_module(cc)

def make(files):
    d = tempfile.mkdtemp()
    os.makedirs(os.path.join(d, "docs", "release-notes"))
    open(os.path.join(d, "YajesPlus.csproj"), "w").write("<Project><PropertyGroup><Version>9.9.9</Version></PropertyGroup></Project>")
    for f in files:
        open(os.path.join(d, "docs", "release-notes", f), "w").write("x")
    return d

fails = 0
def expect(name, cond):
    global fails
    print(("PASS " if cond else "FAIL ") + name)
    fails += 0 if cond else 1

expect("notes without a marker fail (the 1.0.33 case)", cc.main(["--root", make(["9.9.9.md"])]) == 1)
expect("notes + .prerelease pass", cc.main(["--root", make(["9.9.9.md", "9.9.9.prerelease"])]) == 0)
expect("notes + .release pass", cc.main(["--root", make(["9.9.9.md", "9.9.9.release"])]) == 0)
expect("both markers fail", cc.main(["--root", make(["9.9.9.md", "9.9.9.prerelease", "9.9.9.release"])]) == 1)
expect("missing notes fail", cc.main(["--root", make([])]) == 1)
repo = os.path.abspath(os.path.join(here, "..", ".."))
expect("this repository's csproj version has notes and a marker", cc.main(["--root", repo]) == 0)
sys.exit(1 if fails else 0)
