"""Writes the results of the trials into the cards of the holds: python Tools/dev/hold_cards.py 2026-12-23

Run `bash Tools/dev/test.sh Holds` first: it leaves the numbers in Temp/dev-tests/hold-table.txt. Only the table under the heading
"Wyniki prób" is replaced, the notes below it stay.
"""
import io
import os
import re
import sys

sys.stdout.reconfigure(encoding="utf-8")
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../..")
CARDS = os.path.join(ROOT, "docs/development/chwyty")
HEADING = "## Wyniki prób\n\n"
FOR_FEET = ("Foothold", "SmallFoothold", "Smear", "JugStep", "EdgeStep")


def percent(text):
    return " ".join(f"{float(value.replace(',', '.')) * 100:.0f}" for value in text.split())


def trembling(text):
    return "bez drżenia" if float(text.replace(",", ".")) == 0 else f"drży ({percent(text)}% najmocniejszego)"


def results(name, table):
    """What the trials say about one hold: name of the trial -> result."""
    mine = [line for line in table if line.split()[0] == name]
    trial = re.search(r"pion ([\d,]+), 20° ([\d,]+), brzuch ([\d,]+), nad głową ([\d,]+), dwie: ([\d,]+), obrót co 45°: ([\d, ]*?)\s+"
                      r"postój: (\d+) mm/s, drżenie ([\d,]+), dwie ręce na jednym (-?[\d,]+)\s+jako stopień (-?[\d,]+)", mine[0])
    climbs = []
    for line in mine[1:]:
        tempo, ends = re.search(name + r"\s+(.+?)\s{2,}(góra|spada w \d+\.|nie sięga w \d+\.)", line).groups()
        climbs.append(f"{tempo}: {ends}")
    calm = "spokojny" if int(trial[7]) < 5 else f"ciało rusza się, {trial[7]} mm/s"
    found = {"Plansza w laboratorium": ", ".join(climbs), "Jedna ręka: pion / przewieszenie 20°": f"{percent(trial[1])}% / {percent(trial[2])}% granicy"}
    if name not in FOR_FEET:
        found["Jedna ręka w pionie: przy brzuchu / nad głową"] = f"{percent(trial[3])}% / {percent(trial[4])}%"
        found["Obie ręce w pionie"] = f"{percent(trial[5])}%"
    # A turned hold has no dial of its own: it would be the same one.
    if trial[6]:
        found["Obrót co 45°, ciało w miejscu, 20°"] = percent(trial[6]).replace(" ", " · ") + "%"
    found["Postój"] = f"{calm}, {trembling(trial[8])}"
    # Minus one means that there is no room for the second hand.
    if not trial[9].startswith("-"):
        found["Dwie ręce na jednym chwycie"] = f"mieszczą się, {trembling(trial[9])}"
    if not trial[10].startswith("-"):
        found["Obie stopy na tym chwycie, jedna ręka na klamie, pion"] = f"ręka zużywa {percent(trial[10])}% granicy"
    return found


def as_table(names, columns, date):
    """One column for every hold of the card."""
    head = ["Wynik"] if len(columns) == 1 else names
    lines = [f"| Próba ({date}) | {' | '.join(head)} |", "|---" * (len(head) + 1) + "|"]
    return "\n".join(lines + [f"| {trial} | {' | '.join(column[trial] for column in columns)} |" for trial in columns[0]])


def main():
    table = io.open(os.path.join(ROOT, "Temp/dev-tests/hold-table.txt"), encoding="utf-8").read().splitlines()
    index = io.open(os.path.join(CARDS, "README.md"), encoding="utf-8").read()
    cards = {}
    for name, title, card in re.findall(r"(?m)^\| `(\w+)` \| (.+?) \|.*\[karta\]\((.+?)\)", index):
        cards.setdefault(card, {})[name] = title
    for card, holds in cards.items():
        path = os.path.join(CARDS, card)
        text = io.open(path, encoding="utf-8", newline="").read()
        crlf, text = "\r\n" in text, text.replace("\r\n", "\n")
        head, rest = text.split(HEADING)
        # The old table, or the sentence that there are no results yet.
        rest = re.sub(r"\A(?:(?:\|.*\n?)+|Jeszcze ich nie ma\..*\n?)", "", rest)
        text = head + HEADING + as_table(list(holds.values()), [results(name, table) for name in holds], sys.argv[1]) + "\n" + rest
        io.open(path, "w", encoding="utf-8", newline="").write(text.replace("\n", "\r\n") if crlf else text)
        print(card)


if __name__ == "__main__":
    main()
