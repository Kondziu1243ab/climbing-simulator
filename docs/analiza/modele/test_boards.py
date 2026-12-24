#!/usr/bin/env python3
"""Plansze testowe + szkielet + oba "mozgi" + zmeczenie, razem. Wymaga numpy.

Uruchom:  python3 docs/analiza/modele/test_boards.py
Sprawdza dwie rzeczy, zanim powstanie kod w Unity:
  1. czy szkielet 1,75 m w ogole siega chwytow na kazdej planszy,
  2. czy kazda plansza pokazuje to jedno zjawisko, dla ktorego powstala.

Uklad PLANSZY: x = prawo, y = w gore po scianie, z = od sciany. Przewieszenie to obrot grawitacji.
Uproszczenia: tulow rownolegly do sciany, srodek ciezkosci staly wzgledem bioder.
"""
from concurrent.futures import ProcessPoolExecutor
from dataclasses import dataclass

import numpy as np

import effort_solver as es
import fatigue_model as fm
from chwyty import HOLDS, capacity, direction, upright

es.OUTER, es.INNER = 5, 40  # 200 krokow: blad sily do ok. 0.01 BW, wystarcza do prob pozy

# Szkielet 1,75 m (docs/analiza/04-plansze-testowe-i-szkielet.md). Punkty wzgledem srodka ciezkosci.
COM = .16                    # srodek ciezkosci nad biodrami: srednia z symulacji w Unity (P1 19 cm, P6 13 cm)
SHOULDER = {"LH": (-.19, .50 - COM, 0), "RH": (.19, .50 - COM, 0)}
HIP = {"LF": (-.09, -COM, 0), "RF": (.09, -COM, 0)}
ROOT = {n: np.array(v) for n, v in {**SHOULDER, **HIP}.items()}
REACH = {"LH": .65, "RH": .65, "LF": .94, "RF": .94}     # bark-palce, biodro-czubek buta
FOLD = {"LH": .15, "RH": .15, "LF": .30, "RF": .30}      # najmocniejsze zgiecie
BODY_Z = (.20, .55)                                       # srodek ciezkosci od sciany

RESIDUAL_TOL, GRACE = .08, .8   # tolerancja rownowagi i czas laski [s]
T_MOVE, T_SETTLE = 1.0, .4      # czas przenoszenia konczyny i stabilizacji [s]

GRIP_TIME, GRIP_START = .3, .4  # swiezy chwyt lapie pelna sile dopiero po chwili
RECOVER = .25                   # jak wolno wraca zapas laski (1 = tak szybko, jak znika)
GRACE_SPEED = 1.5               # najwyzej tyle razy szybciej ucieka, gdy brakuje duzo: gracz musi zdazyc zareagowac
ANTI_SPAM = True                # False pokazuje, co sie psuje bez dwoch linii wyzej


@dataclass(frozen=True)
class Hold:
    type: str
    x: float
    y: float
    rot: float = 0.0    # obrot w plaszczyznie sciany [stopnie]

    @property
    def p(self):
        return np.array([self.x, self.y, 0.0])

    def contact(self, limb, com, scale=1.0):
        g, mu = direction(self.type, limb), HOLDS[self.type][1]
        a = np.radians(self.rot)
        g = (g[0] * np.cos(a) - g[1] * np.sin(a), g[0] * np.sin(a) + g[1] * np.cos(a), g[2])
        g = upright(self.type, limb, g)
        out = self.p - (com + ROOT[limb])                  # bark -> dlon albo biodro -> stopa
        q = es.quality(g, mu, out if limb[1] == "H" else -out)
        return es.Contact(limb, "hand" if limb[1] == "H" else "foot", tuple(self.p), g, mu, capacity(self.type, limb) * scale * q)


def up_vector(deg):
    a = np.radians(deg)
    return np.array([0, np.cos(a), -np.sin(a)])


def reaches(com, limb, hold):
    d = np.linalg.norm(hold.p - (com + ROOT[limb]))
    return FOLD[limb] <= d <= REACH[limb]


def evaluate(com, holds, energy, angle, grip=None, accel=0.0):
    """accel: przyspieszenie srodka ciezkosci w g. Chwyty musza dac te sile dodatkowo."""
    cs = [h.contact(n, com, fm.cap_scale(energy[n], fm.GAME) * (grip or {}).get(n, 1.0))
          for n, h in holds.items()]
    f, res = es.solve(cs, com, np.array([0, 1.0, 0]) - up_vector(angle) - accel)
    load = {c.name: float(np.linalg.norm(v)) for c, v in zip(cs, f)}
    use = {c.name: load[c.name] / c.cap for c in cs}       # wzgledem chwytu tu i teraz: drzenie
    cost = sum(u * u for u in use.values()) + 20 * res
    return cost, res, load, use


def find_pose(start, holds, energy, angle, target=None):
    """Mozg 1: gdzie dac srodek ciezkosci. target = (konczyna, chwyt), ktory tez musi byc w zasiegu."""
    must = list(holds.items()) + ([target] if target else [])

    def valid(c):
        return BODY_Z[0] <= c[2] <= BODY_Z[1] and all(reaches(c, n, h) for n, h in must)

    pts = np.array([[h.x, h.y] for _, h in must])
    grid = [np.array([x, y, z]) for x in np.arange(pts[:, 0].min() - .3, pts[:, 0].max() + .31, .1)
            for y in np.arange(pts[:, 1].min() + .2, pts[:, 1].max() + .21, .1) for z in (.2, .35, .5)]
    ok = [c for c in [start] + grid if valid(c)]
    if not ok:
        return None
    best = min(ok, key=lambda c: np.linalg.norm(c - start))
    score = evaluate(best, holds, energy, angle)[0]
    h = .16
    while h > .03:                                         # przeszukiwanie wzorcem
        moves = [best + h * np.array(d) for d in
                 ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))]
        scored = [(evaluate(c, holds, energy, angle)[0], i) for i, c in enumerate(moves) if valid(c)]
        if scored and min(scored)[0] < score - 1e-4:
            score, i = min(scored)
            best = moves[i]
        else:
            h /= 2
    return best


@dataclass
class Result:
    status: str       # "gora" | "nie siega" | "spada"
    step: int
    of: int
    min_energy: float
    max_use: float
    max_residual: float
    end_energy: dict
    seconds: float

    def __str__(self):
        return (f"{self.status:9} ruch {self.step:2}/{self.of:<2} {self.seconds:5.0f} s  min E {self.min_energy:4.2f}"
                f"  maks. wykorzystanie {self.max_use:4.2f}  residual {self.max_residual:4.2f}")


def climb(start, moves, angle=0.0, pace=1.0):
    """moves: lista (konczyna, Hold) albo ("rest", sekundy)."""
    holds, energy = dict(start), dict.fromkeys(("LH", "RH", "LF", "RF"), 1.0)
    grip = {}
    min_e, max_u, max_r, bad, total = 1.0, 0.0, 0.0, 0.0, 0.0
    ys = [h.y for h in holds.values()]
    com = np.array([0, (min(ys) + max(ys)) / 2, .3])

    def spend(seconds, on, shift=np.zeros(3)):
        """shift: przesuniecie ciala w tym czasie; pol drogi rozpedza, pol hamuje."""
        nonlocal min_e, max_u, max_r, bad, total, grip
        t, a = 0.0, 4 * shift / seconds ** 2 / 9.81
        while t < seconds - 1e-9:
            half = seconds / 2 if t < seconds / 2 - 1e-9 else seconds
            dt = min(.1 if any(g < 1 for g in grip.values()) or bad else .5, half - t)
            accel = 0.0 if not shift.any() else a if t < seconds / 2 - 1e-9 else -a
            _, res, load, use = evaluate(com, on, energy, angle, grip, accel)
            for n in energy:                                # u wzgledem chwytu wypoczetego, ale w tej pozie
                fresh = fm.cap_scale(energy[n], fm.GAME) * grip.get(n, 1.0)
                energy[n] = fm.step(energy[n], use[n] * fresh if n in on else 0.0, dt, fm.GAME)
            if ANTI_SPAM:
                grip = {n: min(1.0, g + dt * (1 - GRIP_START) / GRIP_TIME) for n, g in grip.items()}
                bad = bad + dt * min(res / RESIDUAL_TOL, GRACE_SPEED) if res > RESIDUAL_TOL else max(0.0, bad - RECOVER * dt)
            else:
                bad = bad + dt if res > RESIDUAL_TOL else 0.0
            min_e, max_u, max_r = min(min_e, *energy.values()), max(max_u, *use.values()), max(max_r, res)
            t, total = t + dt, total + dt
            if bad > GRACE:
                return False
        return True

    def result(status, i):
        return Result(status, i, len(moves), min_e, max_u, max_r, dict(energy), total)

    for i, (limb, hold) in enumerate(moves, 1):
        if limb == "rest":
            com = find_pose(com, holds, energy, angle)
            if not spend(hold, holds):
                return result("spada", i)
            continue
        three = {n: h for n, h in holds.items() if n != limb}
        new = find_pose(com, three, energy, angle, (limb, hold))    # 1. przesun ciezar
        if new is None:
            return result("nie siega", i)
        shift, com = new - com, new
        if not spend(T_MOVE * pace, three, shift):                       # 2. przeloz konczyne
            return result("spada", i)
        holds[limb] = hold
        if ANTI_SPAM:
            grip[limb] = GRIP_START
        com = find_pose(com, holds, energy, angle)                  # 3. ustabilizuj sie
        if not spend(T_SETTLE * pace, holds):
            return result("spada", i)
    return result("gora", len(moves))


def ladder(hand, foot, rows, dy=.35, hand_rot=(0, 0)):
    """Prosta drabinka: rece co dy, stopnie co dy. Zwraca (start, ruchy)."""
    H = lambda side, k: Hold(hand, (-.25, .25)[side], 1.5 + k * dy, hand_rot[side])
    F = lambda side, k: Hold(foot, (-.2, .2)[side], .1 + k * dy)
    start = {"LH": H(0, 0), "RH": H(1, 0), "LF": F(0, 0), "RF": F(1, 0)}
    moves = []
    for k in range(1, rows + 1):
        moves += [("RF", F(1, k)), ("RH", H(1, k)), ("LF", F(0, k)), ("LH", H(0, k))]
    return start, moves


def rest_row(moves, row, hand, seconds):
    """W podanym rzedzie daje lepsze chwyty dla rak i postoj."""
    out = []
    for i, (limb, h) in enumerate(moves):
        if i // 4 == row and limb[1] == "H":
            h = Hold(hand, h.x, h.y)
        out.append((limb, h))
        if i == 4 * row + 3:
            out.append(("rest", seconds))
    return out


FRESH = dict.fromkeys(("LH", "RH", "LF", "RF"), 1.0)


def static(holds, angle):
    """Najlepsza poza na danych chwytach: (residual, najwieksze wykorzystanie, srodek ciezkosci)."""
    com = find_pose(np.array([0, .9, .3]), holds, FRESH, angle)
    _, res, _, use = evaluate(com, holds, FRESH, angle)
    return res, max(use.values()), com


def one_hand(foot):
    """Ile swojej granicy zuzywa jedna reka na klamie, gdy obie stopy stoja na danym chwycie."""
    holds = {"RH": Hold("Jug", .25, 1.5), "LF": Hold(foot, -.2, .1), "RF": Hold(foot, .2, .1)}
    return evaluate(find_pose(np.array([0, .9, .3]), holds, FRESH, 0), holds, FRESH, 0)[3]["RH"]


def clock(rot, angle, kind="Edge"):
    feet = {"LF": Hold("Foothold", -.2, .1), "RF": Hold("Foothold", .2, .1)}
    return static({"LH": Hold(kind, -.25, 1.5, -rot), "RH": Hold(kind, .25, 1.5, rot), **feet}, angle)


def chimney(push):
    """Komin: dwie sciany 1 m od siebie, konczyny rozpieraja sie na boki. push=False: tylko jedna sciana."""
    side = {"LH": -.5, "LF": -.5, "RH": .5, "RF": .5} if push else dict.fromkeys(("LH", "LF", "RH", "RF"), -.5)
    ys = {"LH": 1.2, "RH": 1.2, "LF": .3, "RF": .3}
    cs = [es.Contact(n, "", (x, ys[n], .15 if n[0] == "L" else -.15), (-np.sign(x), 0, 0), *HOLDS["Smear"][1:])
          for n, x in side.items()]
    return es.solve(cs, np.array([0, .8, 0]))[1]


L = ladder
CRUX = L("SmallEdge", "Foothold", 7)
BOARDS = {
    "P1  drabinka: klamy, pion": (*L("Jug", "Foothold", 5),),
    "P2  krawadki 20 mm, pion": (*L("Edge", "Foothold", 5),),
    "P2m male krawadki, pion": (*L("SmallEdge", "Foothold", 5),),
    "P3  klamy, stopy na tarcie": (*L("Jug", "Smear", 5),),
    "P3m klamy, male stopnie": (*L("Jug", "SmallFoothold", 5),),
    "P3k klamy, stopy na klamach": (*L("Jug", "Jug", 5),),
    "P3e klamy, stopy na krawadkach": (*L("Jug", "Edge", 5),),
    "P4n krawadki odwrocone (180 st.)": (*L("Edge", "Foothold", 5, hand_rot=(180, 180)),),
    "P5  oblaki, pion": (*L("Sloper", "Foothold", 5),),
    "P5p oblaki, przewieszenie 15 st.": (*L("Sloper", "Foothold", 5), 15),
    "P5l oblaki lagodne, przewieszenie 15 st.": (*L("SloperEasy", "Foothold", 5), 15),
    "P2d dziurki na dwa palce, pion": (*L("Pocket2", "Foothold", 5),),
    "P2dp dziurki na dwa palce, 15 st.": (*L("Pocket2", "Foothold", 5), 15),
    "P2tp dziurki na trzy palce, 15 st.": (*L("Pocket3", "Foothold", 5), 15),
    "P2sp sciskacze szerokie, 15 st.": (*L("PinchWide", "Foothold", 5), 15),
    "P2wp sciskacze waskie, 15 st.": (*L("PinchNarrow", "Foothold", 5), 15),
    "P6  klamy, przewieszenie 45 st.": (*L("Jug", "Foothold", 5), 45),
    "P6k krawadki 20 mm, 30 st.": (*L("Edge", "Foothold", 5), 30),
    "P8w jak P6k, ruch trwa 2 s zamiast 1 s": (*L("Edge", "Foothold", 5), 30, 2),
    "P8s jak P6k, ruch trwa 0,4 s": (*L("Edge", "Foothold", 5), 30, .4),
    "P7  male krawadki 25,5 st., bez odpoczynku": (*CRUX, 25.5),
    "P7o jak P7, klamy i 10 s postoju w 3. rzedzie": (CRUX[0], rest_row(CRUX[1], 2, "Jug", 10), 25.5),
    "P8x spam na malych krawadkach 30 st.": (*L("SmallEdge", "Foothold", 4), 30, .3),
    "P9  daleki chwyt, stopy nisko": (L("Jug", "Foothold", 0)[0], [("RH", Hold("Jug", .25, 2.15))]),
    "P9w daleki chwyt, najpierw stopy wyzej": (L("Jug", "Foothold", 0)[0], [
        ("RF", Hold("Foothold", .2, .55)), ("LF", Hold("Foothold", -.2, .55)), ("RH", Hold("Jug", .25, 2.15))]),
}


def _climb(args):
    return climb(*args)


def main():
    with ProcessPoolExecutor() as pool:                    # plansze sa niezalezne
        out = dict(zip(BOARDS, pool.map(_climb, BOARDS.values())))
    for name, res in out.items():
        print(f"{name:46} {res}")
    R = {name.split()[0]: res for name, res in out.items()}

    dial = {rot: clock(rot, 15)[1] for rot in (0, 45, 90, 135, 180)}
    print("\nP4 zegar, krawadka 20 mm, 15 st. przewieszenia, wykorzystanie chwytu wg obrotu:",
          "  ".join(f"{k} st.={v:.2f}" for k, v in dial.items()))
    pinch = {rot: clock(rot, 15, "PinchNarrow")[1] for rot in (0, 45, 90, 180, 225)}
    print("Zegar, sciskacz waski:", "  ".join(f"{k} st.={v:.2f}" for k, v in pinch.items()))
    support = {k: one_hand(k) for k in ("Jug", "Foothold", "Edge", "SmallFoothold", "Smear")}
    print("Jedna reka na klamie, stopy na:", "  ".join(f"{k}={v:.2f}" for k, v in support.items()))
    J, F = (lambda x: Hold("Jug", x, 1.5)), (lambda x: Hold("Foothold", x, .1))
    centre = np.array([0, .8, .3])
    same, diag = ({"LH": J(-.25), "LF": F(-.2)}, {"LH": J(-.25), "RF": F(.2)})
    door = {k: evaluate(centre, h, FRESH, 30)[1] for k, h in (("same", same), ("diag", diag))}
    door["po przesunieciu bioder"] = static(same, 30)[0]
    print("P10 drzwi od stodoly, 30 st., residual:", "  ".join(f"{k}={v:.2f}" for k, v in door.items()))
    stem = {p: chimney(p) for p in (True, False)}
    print(f"P11 komin, residual: rozpieranie={stem[True]:.2f}  tylko jedna sciana={stem[False]:.2f}\n")

    ok = {
        "P1 da sie przejsc prawie bez zmeczenia": R["P1"].status == "gora" and R["P1"].min_energy > .9,
        "trudnosc w pionie: klamy < krawadki 20 mm < male krawadki":
            R["P1"].min_energy > R["P2"].min_energy > R["P2m"].min_energy,
        "zle stopnie bola nawet na klamach": R["P3"].min_energy < R["P1"].min_energy - .15,
        "gorszy stopien obciaza reke: duzy < maly < tarcie":
            1.5 * support["Foothold"] < 1.2 * support["SmallFoothold"] < support["Smear"],
        "stopa na chwycie po rece: klama jak duzy stopien, krawadka jak maly":
            support["Jug"] < 1.1 * support["Foothold"] and support["Edge"] < 1.1 * support["SmallFoothold"]
            and R["P3k"].status == R["P3e"].status == R["P3m"].status == "gora",
        "orientacja: odwrocony chwyt meczy wyraznie mocniej": R["P4n"].min_energy < R["P2"].min_energy - .1,
        "zegar: obrot o 90 st. i wiecej jest wyraznie gorszy": min(dial[90], dial[135], dial[180]) > 1.5 * dial[0],
        "stromy oblak trzyma tylko w pionie, lagodny takze w przewieszeniu":
            (R["P5"].status, R["P5p"].status, R["P5l"].status) == ("gora", "spada", "gora"),
        "dziurka na dwa palce: w pionie jak mala krawadka, w przewieszeniu wyraznie gorsza niz na trzy":
            R["P2d"].status == R["P2dp"].status == R["P2tp"].status == "gora" and abs(R["P2d"].min_energy - R["P2m"].min_energy) < .05
            and R["P2dp"].min_energy < R["P2tp"].min_energy - .1,
        "sciskacz nie ma gory ani dolu: po obrocie o 180 st. trzyma tak samo":
            abs(pinch[180] - pinch[0]) < 1e-6 and abs(pinch[225] - pinch[45]) < 1e-6 < pinch[45] - pinch[0],
        "sciskacz w przewieszeniu: waski gorszy niz szeroki": R["P2sp"].status == R["P2wp"].status == "gora"
            and R["P2wp"].min_energy < R["P2sp"].min_energy and R["P2wp"].max_use > 1.2 * R["P2sp"].max_use,
        "przewieszenie meczy bardziej niz pion": R["P6k"].min_energy < R["P2"].min_energy,
        "za wolno = zmeczenie, za szybko = zerwanie":
            R["P8w"].min_energy < R["P6k"].min_energy and R["P8s"].status == "spada",
        "odpoczynek ratuje trase, ktora bez niego konczy sie upadkiem":
            R["P7"].status == "spada" and R["P7o"].status == "gora",
        "spamowaniem nie da sie oszukac fizyki": R["P8x"].status == "spada",
        "daleki chwyt wymaga podniesienia stop":
            (R["P9"].status, R["P9w"].status) == ("nie siega", "gora"),
        "drzwi od stodoly: przesuniecie bioder pomaga": door["po przesunieciu bioder"] < door["same"],
        "komin dziala bez specjalnego kodu": stem[True] < .01 < stem[False],
    }
    for n, good in ok.items():
        print("OK  " if good else "FAIL", n)
    return all(ok.values())


if __name__ == "__main__":
    raise SystemExit(0 if main() else 1)
