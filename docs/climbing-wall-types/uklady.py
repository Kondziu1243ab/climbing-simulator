#!/usr/bin/env python3
"""Szkice trzech scian z propozycja-scian.md i ich proba w modelu z docs/analiza/modele. Wymaga numpy.

Uruchom z katalogu glownego repo:
  python docs/climbing-wall-types/uklady.py 0.6             cale sciany, reka w powietrzu 0,6 s
  python docs/climbing-wall-types/uklady.py 2 odcinki       kazdy odcinek osobno, gracz sie waha (2 s)
  python docs/climbing-wall-types/uklady.py rysunki         mapa scian i liczba chwytow
Na koncu mozna dopisac, ktore sciany liczyc, np.: uklady.py 0.6 1A 3B

To szkic do rozmowy, a nie uklad gry. Model w Pythonie jest w pionie lagodniejszy niz gra w Unity.
"""
import math
import sys
from collections import Counter
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "analiza" / "modele"))
import test_boards as tb  # noqa: E402
from test_boards import Hold  # noqa: E402

FIRST_HANDS, LAST_HANDS, BUTTON = 1.5, 24.5, 25.0
FEET_BELOW, FOOT_STEP = 1.2, .35     # stopa idzie w gore, gdy zostaje dalej pod nowym chwytem; stopnie na zmiane co 35 cm
FEET = ("Foothold", "SmallFoothold", "Smear")


# --- jak opisujemy odcinek: (nazwa, rodzaj stopni, [(reka, chwyt, x, o ile wyzej, obrot)], postoj [s])

def hands(kinds, xs, total):
    """Pojedyncze chwyty na zmiane: prawa, lewa. Razem dokladnie total metrow w gore."""
    ys = [round(total * i / len(xs), 2) for i in range(len(xs) + 1)]
    return [(("RH", "LH")[i % 2], kinds[i % len(kinds)], x, round(ys[i + 1] - ys[i], 2), 0) for i, x in enumerate(xs)]


def shelf(name, rest):
    return name, "Foothold", [("RH", "Jug", .25, .4, 0), ("LH", "Jug", -.25, .05, 0)], rest


# Boczny chwyt przekrecony o 30 st. oddaje troche w gore. Zwykly boczny zrzucal gracza, ktory sie wahal.
SWING = [("RH", "MiniJug", .35, .45, 0), ("LH", "Side", -.4, .35, 150), ("RH", "MiniJug", .15, .45, 0), ("LH", "MiniJug", -.25, .4, 0),
         ("RH", "Side", .4, .35, 30), ("LH", "MiniJug", -.15, .45, 0), ("RH", "MiniJug", .25, .4, 0), ("LH", "Side", -.4, .35, 150),
         ("RH", "MiniJug", .15, .45, 0), ("LH", "MiniJug", -.25, .4, 0)]


# Linia prawdziwej drogi na czas (na-czas.md): wysokosc duzych chwytow i odchylenie od srodka toru, w metrach. Odczytane z mapy co 0,5 m.
SPEED_ROUTE = [(1.5, .75), (2.5, 0), (3.5, -.75), (4, -.25), (4.5, .25), (5.5, -.25), (6, .25), (7, .5), (7.5, -.5), (8, -.25), (8.5, -.75),
               (9.5, -.25), (10, -.75), (10.5, -.38), (11.5, -1.25), (12, 0), (12.5, .5), (13, -.25), (14.8, 0)]


def line(y):
    """Srodek ciala na wysokosci y: linia prawdziwej drogi rozciagnieta na nasza sciane, wygladzona."""
    top, bottom = SPEED_ROUTE[-1][0], SPEED_ROUTE[0][0]
    real = bottom + (y - FIRST_HANDS) / (BUTTON - FIRST_HANDS) * (top - bottom)
    near = [(math.exp(-((real - h) / .5) ** 2), x) for h, x in SPEED_ROUTE]
    fade = min(1, (y - FIRST_HANDS) / 6)    # start jest na srodku
    return .8 * fade * sum(w * x for w, x in near) / sum(w for w, _ in near)


def speed(bold):
    """Same duze chwyty, bez polek. Reka co 0,5 m, a skrot omija najwiekszy luk prosto w gore co 0,58 m."""
    out, y, i = [], FIRST_HANDS, 0
    for name, count, rise in (("Start", 10, .5), ("Srodek", 16, .5), ("Skrot" if bold else "Luk", 8 if bold else 10, .58 if bold else .464),
                              ("Finisz", 10, .536)):
        holds, base = [], y
        for k in range(count):
            y = round(base + rise * (k + 1), 2)
            x = (.2 if name == "Skrot" else line(y)) + (.2 if i % 2 == 0 else -.2)
            holds.append((("RH", "LH")[i % 2], "MiniJug" if name == "Skrot" or k % 4 > 1 else "Jug", round(x, 2),
                          round(y - (round(base + rise * k, 2) if k else base), 2), 0))
            i += 1
        out.append((name, "Foothold", holds, 0))
    return out


def waves(_):
    return [("Wejscie", "Foothold", hands(["Jug"], [.3, -.3] * 2, 2.05), 0),
            ("Fala 1: krawadki", "SmallFoothold",
             hands(["Edge", "Edge", "SmallEdge", "SmallEdge"], [.25, -.25, .2, -.2, .3, -.3] * 2, 5.4), 0),
            shelf("Polka 1", 8),
            ("Fala 2: sciskacze i dziurki", "SmallFoothold",
             hands(["PinchWide", "PinchWide", "PinchNarrow", "Pocket3"], [.25, -.25, .25, -.2, .3, -.25, .2, -.2, .25, -.25, .25, -.2, .3, -.25], 5.9), 0),
            shelf("Polka 2", 8),
            ("Fala 3: oblaki i podchwyt", "SmallFoothold",
             hands(["SloperEasy", "SloperEasy", "Sloper", "Sloper"], [.25, -.25, .2, -.2], 1.6)
             + [("RH", "Jug", .2, .15, 180), ("LH", "SloperEasy", -.25, .45, 0)]
             + hands(["Sloper", "Sloper", "SloperEasy", "SloperEasy"], [.25, -.25, .2, -.2, .25, -.25], 2.5), 0),
            shelf("Polka 3", 8),
            ("Ostatnie metry", "SmallFoothold", hands(["Edge", "SmallEdge", "Pocket2", "SmallEdge"], [.2, -.2] * 4, 3.6), 0)]


def dam(bold):
    first = hands(["PinchWide", "PinchWide", "PinchNarrow", "PinchNarrow"], [-.2, -.65, -.35, -.8, -.35, -.8, -.35, -.8, -.2, -.5], 5.5) if bold else \
        hands(["Jug", "MiniJug"], [.55, .2, .8, .45, 1.05, .6, 1.2, .75, 1.2, .75, 1.2, .7, 1.0, .45, .7, 0], 5.5)
    second = hands(["Edge", "SloperEasy", "Pocket3"], [.25, -.25, .2, -.2, .25, -.25, .2, -.25, .2, -.25], 5.4) if bold else \
        hands(["Jug", "MiniJug"], [.5, .05, .7, .25, .7, .25, .55, .1, .3, -.2, .05, -.45, -.05, -.55, 0, -.45], 5.4)
    last = hands(["SloperEasy", "SloperEasy", "Pocket2", "SmallEdge"], [.05, -.45] * 5, 4.7) if bold else \
        hands(["MiniJug", "MiniJug", "Jug"], [.5, .15, .75, .35, .9, .45, .95, .5, .9, .4, .7, .2, .35, -.2], 4.7)
    # Odcinka na samym tarciu tu nie ma: wynik zalezal od drobiazgow, a nie od decyzji gracza.
    return [("Wejscie", "Foothold", hands(["Jug"], [.3, -.3] * 2, 2.0), 0),
            ("Rozjazd: " + ("sciskacze" if bold else "schody z klam"), "Foothold", first, 0), shelf("Polka 1", 8),
            ("Chmura: " + ("prosto" if bold else "od klamy do klamy"), "Foothold", second, 0), shelf("Polka 2", 8),
            ("Most", "Foothold", SWING, 0), shelf("Polka 3", 8),
            ("Ostatnia decyzja: " + ("prosto" if bold else "lukiem"), "Foothold", last, 0)]


WALLS = {"1A Sprint, caly luk": speed(False), "1B Sprint, skrot": speed(True), "2 Trzy fale": waves(False),
         "3A Zapora, droga bezpieczna": dam(False), "3B Zapora, droga smiala": dam(True)}


def build(sections):
    """Zwraca start, ruchy, gdzie zaczyna sie ktory odcinek, wszystkie chwyty. Stopnie uklada sam, na zmiane lewy i prawy."""
    start = {"LH": Hold("Jug", -.25, FIRST_HANDS), "RH": Hold("Jug", .25, FIRST_HANDS), "LF": Hold("Foothold", -.2, .1), "RF": Hold("Foothold", .2, .1)}
    on, placed, moves, marks = dict(start), list(start.values()), [], []
    y, foot_y, side = FIRST_HANDS, .1, .18
    for name, foot, holds, rest in sections:
        marks.append((len(moves), name))
        for limb, kind, x, rise, turn in holds:
            y = round(y + rise, 2)
            while foot_y + FOOT_STEP <= y - FEET_BELOW + 1e-6:
                foot_y = round(foot_y + FOOT_STEP, 2)
                fx, fy = round((on["LH"].x + on["RH"].x + 2 * x) / 4 + side, 2), foot_y
                while any(abs(h.x - fx) < .14 and abs(h.y - fy) < .14 for h in placed):
                    fy = round(fy + .02, 2)
                moves.append(("RF" if side > 0 else "LF", Hold(foot, fx, fy)))
                placed.append(moves[-1][1])
                side = -side
            on[limb] = Hold(kind, x, y, turn)
            placed.append(on[limb])
            moves.append((limb, on[limb]))
        if rest:
            moves.append(("rest", rest))
    return start, moves, marks, placed


def attempt(job):
    """Wspina sie i zapisuje najnizsza energie rak w kazdym odcinku."""
    name, sections, pace = job
    start, moves, marks, _ = build(sections)
    seen, find = [], tb.find_pose

    def spy(com, holds, energy, angle, target=None):    # wolane 2 razy na ruch i raz na postoj
        seen.append(min(energy["LH"], energy["RH"]))
        return find(com, holds, energy, angle, target)

    tb.find_pose = spy
    try:
        result = tb.climb(start, moves, 0, pace)
    finally:
        tb.find_pose = find
    at = [0]
    for limb, _ in moves:
        at.append(at[-1] + (1 if limb == "rest" else 2))
    ends = [first for first, _ in marks[1:]] + [len(moves)]
    lows = [(n, float(min(seen[at[a]:at[b] + 1], default=math.nan))) for (a, n), b in zip(marks, ends)]
    where = next((n for (a, n), b in zip(marks, ends) if a < result.step <= b), "") if result.status != "gora" else ""
    return name, result, lows, where


def parts():
    out = {}
    for wall, sections in WALLS.items():
        for s in sections:
            if not s[0].startswith(("Polka", "Wejscie")) and s not in out.values():
                out[f"{wall.split()[0]} {s[0]}"] = s
    return {name: [s] for name, s in out.items()}


def show():
    """Trzy sciany obok siebie, same chwyty dla rak: znak to 25 cm w bok i 50 cm w gore. Obie drogi naraz."""
    sign = {"Jug": "O", "MiniJug": "o", "Edge": "E", "SmallEdge": "e", "Side": "S", "PinchWide": "P", "PinchNarrow": "p", "SloperEasy": "b", "Sloper": "B",
            "Pocket3": "3", "Pocket2": "2"}
    maps, notes = [], []
    for number in "123":
        ways = [n for n in WALLS if n[0] == number]
        holds = list({(h.type, h.x, h.y, h.rot): h for n in ways for h in build(WALLS[n])[3]}.values())
        on_hands = [h for h in holds if h.type not in FEET]
        grid = {(math.floor(h.y / .5), round(h.x / .25)): "U" if h.type == "Jug" and h.rot else sign[h.type] for h in on_hands}
        close = sum(math.dist((a.x, a.y), (b.x, b.y)) < .13 for i, a in enumerate(on_hands) for b in on_hands[:i])
        maps.append(grid)
        notes.append(f"{number}: chwyty dla rak {len(on_hands)} (na mapie {len(grid)}), stopnie {len(holds) - len(on_hands)}, za blisko siebie {close}, "
                     f"{dict(Counter(h.type for h in on_hands))}")
        for n in ways:
            start, moves, _, _ = build(WALLS[n])
            on, up = {"LH": start["LH"], "RH": start["RH"]}, 0.0
            for limb, h in moves:
                if limb in on:
                    up = max(up, h.y - on["RH" if limb == "LH" else "LH"].y)
                    on[limb] = h
            count = Counter(limb[1] for limb, _ in moves)
            notes.append(f"   {n}: ruchy rak {count['H']}, ruchy nog {count['F']}, chwyt najwyzej {up:.2f} m nad druga reka, "
                         f"ostatni na {max(h.y for h in on.values()):.2f} m")
    top = round(BUTTON / .5)
    for row in range(top, 1, -1):
        label = f"{row // 2:2} m " if row % 10 == 0 else " " * 5
        print(label + "   ".join("|" + "".join("M" if (row, c) == (top, 0) else g.get((row, c), " ") for c in range(-5, 6)) + "|" for g in maps))
    print("\n".join(notes))


def main(args):
    if "rysunki" in args:
        show()
        return
    pace, rest = float(args[0]) if args else .6, args[1:]
    walls = parts() if "odcinki" in rest else WALLS
    chosen = [a for a in rest if a != "odcinki"]
    jobs = [(n, s, pace) for n, s in walls.items() if not chosen or n.split()[0] in chosen]
    with ProcessPoolExecutor(3) as pool:
        for name, result, lows, where in pool.map(attempt, jobs):
            print(f"{name:42} {result}" + (f"  <- {where}" if where else ""))
            if walls is WALLS:
                print("      " + " | ".join(f"{n} {low:.2f}" for n, low in lows), flush=True)


if __name__ == "__main__":
    main(sys.argv[1:])
