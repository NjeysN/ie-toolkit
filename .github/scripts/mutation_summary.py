"""Reads a Stryker mutation-report.json, writes a small mutation.json for the website,
and prints a Markdown summary (with every surviving mutant) for the GitHub Actions run page."""
import json
import sys
from collections import Counter
from datetime import datetime, timezone

report_path, out_path = sys.argv[1], sys.argv[2]
with open(report_path, encoding="utf-8") as f:
    report = json.load(f)

counts = Counter()
survivors = []
for file_name, file in report["files"].items():
    for m in file["mutants"]:
        counts[m["status"]] += 1
        if m["status"] in ("Survived", "NoCoverage"):
            line = m["location"]["start"]["line"]
            survivors.append(f"| `{file_name.split('/')[-1]}:{line}` | {m['mutatorName']} | {m.get('replacement', '')[:60]} | {m['status']} |")

detected = counts["Killed"] + counts["Timeout"]
undetected = counts["Survived"] + counts["NoCoverage"]
score = round(100 * detected / (detected + undetected), 1) if detected + undetected else 0.0

with open(out_path, "w", encoding="utf-8") as f:
    json.dump({
        "score": score,
        "killed": counts["Killed"],
        "timeout": counts["Timeout"],
        "survived": counts["Survived"],
        "noCoverage": counts["NoCoverage"],
        "ignored": counts["Ignored"] + counts["CompileError"],
        "date": datetime.now(timezone.utc).strftime("%Y-%m-%d"),
    }, f)

print(f"## Mutation score: {score}%\n")
print(f"Caught {detected} of {detected + undetected} mutants "
      f"(killed {counts['Killed']}, timeout {counts['Timeout']}, survived {counts['Survived']}, "
      f"no coverage {counts['NoCoverage']}). Compile errors and ignored: {counts['CompileError'] + counts['Ignored']}.\n")
if survivors:
    print("### Mutants the tests didn't catch\n")
    print("| Where | Mutator | Change | Status |\n|---|---|---|---|")
    print("\n".join(survivors))
