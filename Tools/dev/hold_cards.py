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


def percent(text):
    return " ".join(f"{float(value.replace(',', '.')) * 100:.0f}" for value in text.split())


def trembling(text):
    return "bez drżenia" if float(text.replace(",", ".")) == 0 else f"drży ({percent(text)}% najmocniejszego)"


def results(kind, table, date):
    mine = [line for line in table if line.split()[0] == kind]
    trial = re.search(r"pion ([\d,]+), 20° ([\d,]+), obrót co 45°: ([\d, ]+?)\s+postój: (\d+) mm/s, drżenie ([\d,]+), dwie ręce na jednym (-?[\d,]+)", mine[0])
    climbs = []
    for line in mine[1:]:
        tempo, ends = re.search(kind + r"\s+(.+?)\s{2,}(góra|spada w \d+\.|nie sięga w \d+\.)", line).groups()
        climbs.append(f"{tempo}: {ends}")
    calm = "spokojny" if int(trial[4]) < 5 else f"ciało rusza się, {trial[4]} mm/s"
    # Minus one means that there is no room for the second hand.
    shared = [] if trial[6].startswith("-") else [f"| Dwie ręce na jednym chwycie | mieszczą się, {trembling(trial[6])} |"]
    return "\n".join([
        f"| Próba ({date}) | Wynik |", "|---|---|", f"| Plansza w laboratorium | {', '.join(climbs)} |",
        f"| Jedna ręka: pion / przewieszenie 20° | {percent(trial[1])}% / {percent(trial[2])}% granicy |",
        f"| Obrót co 45°, ciało w miejscu, 20° | {percent(trial[3]).replace(' ', ' · ')}% |", f"| Postój | {calm}, {trembling(trial[5])} |"] + shared)


def main():
    table = io.open(os.path.join(ROOT, "Temp/dev-tests/hold-table.txt"), encoding="utf-8").read().splitlines()
    index = io.open(os.path.join(CARDS, "README.md"), encoding="utf-8").read()
    for kind, card in re.findall(r"(?m)^\| `(\w+)`.*\[karta\]\((.+?)\)", index):
        path = os.path.join(CARDS, card)
        text = io.open(path, encoding="utf-8", newline="").read()
        crlf, text = "\r\n" in text, text.replace("\r\n", "\n")
        head, rest = text.split(HEADING)
        # The old table, or the sentence that there are no results yet.
        rest = re.sub(r"\A(?:(?:\|.*\n?)+|Jeszcze ich nie ma\..*\n?)", "", rest)
        text = head + HEADING + results(kind, table, sys.argv[1]) + "\n" + rest
        io.open(path, "w", encoding="utf-8", newline="").write(text.replace("\n", "\r\n") if crlf else text)
        print(card)


if __name__ == "__main__":
    main()
