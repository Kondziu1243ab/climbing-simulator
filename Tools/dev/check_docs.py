"""Sprawdza dokumentacje: linki i kotwice, naglowki planow, ich zaleznosci i obecnosc w roadmapie. Uruchom z katalogu repo."""
import glob
import os
import re
import sys
import urllib.parse

sys.stdout.reconfigure(encoding="utf-8")
os.chdir(os.path.join(os.path.dirname(os.path.abspath(__file__)), "../.."))
problems = []


def read(path):
    with open(path, encoding="utf-8") as file:
        return file.read()


def anchors(text):
    return {re.sub(r"[^\w\- ]", "", title.strip().lower()).replace(" ", "-") for title in re.findall(r"^#+ (.*)$", text, re.M)}


documents = ["CLAUDE.md"] + glob.glob(".claude/skills/**/*.md", recursive=True) + glob.glob("docs/**/*.md", recursive=True)
for path in documents:
    text = re.sub(r"`[^`\n]*`", "", read(path))  # przyklady w kodzie to nie linki
    for link in re.findall(r"\]\(([^)\s]+)\)", text):
        if re.match(r"[a-z]+:", link):
            continue
        target, _, anchor = urllib.parse.unquote(link).partition("#")
        target = os.path.normpath(os.path.join(os.path.dirname(path), target)) if target else path
        if not os.path.exists(target):
            problems.append(f"{path}: nie ma pliku {link}")
        elif anchor and anchor not in anchors(read(target)):
            problems.append(f"{path}: nie ma naglowka {link}")

roadmap = read("docs/ROADMAP.md")
order = re.findall(r"\[(\d\.\d+)\]\(plans/etap-\d/\1-[^)]*\) ", roadmap)
plans = {}
for path in sorted(glob.glob("docs/plans/etap-*/*.md")):
    text = read(path)
    number = re.match(r"# (\d\.\d+) ", text).group(1)
    depends = re.search(r"\*\*Zależy od:\*\*([^\n]*)", text)
    if not os.path.basename(path).startswith(number + "-") or f"etap-{number[0]}" not in path:
        problems.append(f"{path}: numer w nazwie nie zgadza się z tytułem")
    if number not in order:
        problems.append(f"{path}: brak w roadmapie")
    if not depends or "## Cel" not in text or "## Gotowe, gdy" not in text:
        problems.append(f"{path}: brak nagłówka albo sekcji Cel / Gotowe, gdy")
    plans[number] = set(re.findall(r"\d\.\d+", depends.group(1))) if depends else set()
for number, needs in plans.items():
    for other in needs:
        if other not in plans:
            problems.append(f"plan {number} zależy od nieznanego {other}")
        elif number in order and other in order and order.index(other) > order.index(number):
            problems.append(f"plan {number} zależy od późniejszego {other}")

print("\n".join(problems) or f"dokumentacja w porządku: {len(documents)} plików, {len(plans)} planów")
sys.exit(1 if problems else 0)
