"""Short report from the JSON of `unity command test run`: test_report.py file name"""
import json
import sys

sys.stdout.reconfigure(encoding="utf-8")

text = open(sys.argv[1], encoding="utf-8", errors="replace").read()
passed, failed, seconds, slow = 0, {}, 0.0, []
decoder = json.JSONDecoder()
at = text.find('{"fullName"')
while at >= 0:
    try:
        test, end = decoder.raw_decode(text[at:])
    except ValueError:
        end = 1
    else:
        name = test["fullName"].split("Tests.", 1)[-1]
        seconds += test.get("duration", 0) or 0
        slow.append((test.get("duration", 0) or 0, name))
        if test.get("status") == "Failed":
            failed[name] = " ".join((test.get("message") or "").split())
        elif test.get("status") == "Passed":
            passed += 1
    at = text.find('{"fullName"', at + end)
print(f"{sys.argv[2]}: {passed} przeszło, {len(failed)} nie, {seconds:.1f} s w testach")
for name, message in failed.items():
    print(f"  X {name} | {message[:400]}")
if passed + len(failed) == 0:
    print("  brak wyników:", text[-400:])
if "-v" in sys.argv:
    for duration, name in sorted(slow, reverse=True)[:12]:
        print(f"  {duration:6.2f} s  {name}")
sys.exit(1 if failed or passed == 0 else 0)
