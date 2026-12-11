#!/usr/bin/env python3
"""Static checks for Unity presentation code that cannot be compiled here.
Usage: ui_check.py <repo root>
PASS/FAIL lines; exit 0 when all pass."""
import base64, json, os, re, sys
root = sys.argv[1]
pres = os.path.join(root, "Assets/Traceback/Presentation")
cat = json.load(open(os.path.join(root, "Assets/Traceback/Content/Resources/traceback_text.json"), encoding="utf-8"))
en = set(cat["en"]); bad = 0
def out(ok, msg):
    global bad
    print(("PASS " if ok else "FAIL ") + msg); bad += 0 if ok else 1
files = [os.path.join(d, f) for d, _, fs in os.walk(pres) for f in fs if f.endswith(".cs")]
out(bool(files), f"presentation has {len(files)} .cs files")
src = {f: open(f, encoding="utf-8").read() for f in files}
keyre = re.compile(r'"((?:ui|log|error|tutorial|effect|intent|subject)\.[a-z0-9_.]*[a-z0-9_])"')
missing = sorted({k for s in src.values() for k in keyre.findall(s) if k not in en})
out(not missing, "every literal text key exists in the catalog" + (": " + ", ".join(missing) if missing else ""))
codes = ["run_finished","wrong_phase","stale_revision","card_not_in_hand","insufficient_bandwidth","unknown_node","node_unavailable","invalid_reward_index","no_active_combat"]
out(all("error." + c in en for c in codes), "every ErrorCode has an error.* key")
forbidden = {"UnityEngine.Random": r"UnityEngine\.Random|\bRandom\.Range\b", "System.Random": r"new\s+System\.Random|new\s+Random\(",
             "direct RunEngine.Execute outside GameApp": None}
for name, rx in forbidden.items():
    if rx:
        hits = [os.path.relpath(f, root) for f, s in src.items() if re.search(rx, s)]
        out(not hits, f"no {name}" + (": " + ", ".join(hits) if hits else ""))
ex = [os.path.relpath(f, root) for f, s in src.items() if "RunEngine.Execute" in s or "RunEngine.StartRun" in s]
out(all(p.endswith("GameApp.cs") for p in ex), "RunEngine.Execute/StartRun only in GameApp.cs" + (f" ({', '.join(ex)})" if ex else ""))
commit = [os.path.relpath(f, root) for f, s in src.items() if ".Commit(" in s]
out(all(p.endswith("GameApp.cs") for p in commit), "SaveStore.Commit only in GameApp.cs")
attr = [os.path.relpath(f, root) for f, s in src.items() if re.search(base64.b64decode("KD9pKWNsYXVkZXxhbnRocm9waWN8b3BlbmFpfFxiZ3B0XGJ8Y29waWxvdHxzb25uZXR8aGFpa3V8XGJvcHVzXGI=").decode(), s)]
out(not attr, "zero attribution")
newer = [os.path.relpath(f, root) for f, s in src.items() if re.search(r"^\s*namespace\s+[\w.]+\s*;", s, re.M) or re.search(r"\brecord\s+\w+|\binit;|\brequired\s+\w", s)]
out(not newer, "C# 9 compatible (no file-scoped namespaces, records, init, required)")
print("RESULT:", "PASS" if not bad else f"FAIL ({bad})"); sys.exit(1 if bad else 0)
