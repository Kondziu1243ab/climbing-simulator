#!/usr/bin/env python3
"""Referencyjny model skoku: przysiad, wybicie z czterech chwytow, lot i zlapanie wyzszego chwytu. Wymaga tylko numpy.

Uruchom:  python3 docs/analiza/modele/jump_model.py
To NASZ model, nie kod z Cairn (tam na scianie nie ma skoku). Pomiary i decyzje: docs/analiza/05-skok.md.

Wybicie ogranicza slabsza z dwoch rzeczy:
  miesnie   razem najwyzej PEAK ciezarow ciala, tym mniej, im szybciej cialo juz leci:  PEAK * sila * (1 - v / VMAX)
  chwyty    solver sil: przy przyspieszeniu a musza dac ciezar + a/g i utrzymac rownowage
Podzialu sily miedzy rece i nogi nie wpisujemy. Wychodzi z solvera i zgadza sie z pomiarem.
Gdy nogi sa juz proste, stopy sie odrywaja, a rece ciagna jeszcze chwile same. Nie uniosa calego ciezaru, wiec cialo zwalnia, ale wolniej.

Lot to rzut ukosny. Zlapany chwyt ma na poczatku 40% sily, wiec o utrzymaniu decyduje chwyt, zmeczenie i szarpniecie.
"""
import numpy as np

import effort_solver as es
import fatigue_model as fm
import test_boards as tb

G = 9.81
PEAK = 2.26             # szczyt sily wszystkich konczyn, pomiar: Hugues i in. 2025 (7 wspinaczy)
LEGS = .65              # jaka czesc szczytu daja nogi, z tego samego pomiaru (157% z 157% + 84%)
VMAX = 10.0             # przy tej predkosci miesnie juz nie pchaja (m/s). 13 daje 1.17 m jak w pomiarze, 10 daje pewny skok na 1 m
OVERSHOOT = .10         # dobry skok siega tyle ponad potrzebe (Fuss i Niegl 2010, ze streszczen)
KNEE = .45              # biodro-czubek buta w najglebszym przysiadzie: kolano ok. 60 stopni
SHOULDERS_OVER = .20    # rece puszczaja, gdy barki mina chwyt o tyle
HIPS_Z = .30
WALL_PUSH = .5          # najmocniejszy nacisk zwisajacej stopy na sciane (BW)
COST = .4               # tyle energii rak kosztuje pelny skok

ARM, LEG = .65, .94
HAND_X, FOOT_X, HANDS_Y = .25, .20, 1.5


def wall_contacts(com):
    """Zwisajace stopy dotykaja sciany. Sciana je tylko odpycha, bez tarcia, wiec nie niosa ciezaru."""
    return [es.Contact(n, "foot", (s * .12, com[1] - tb.COM - .85, 0), (0, 0, 1.0), 0.0, WALL_PUSH) for n, s in (("LF", -1), ("RF", 1))]


def ladder(hand, foot, feet_y=.1):
    return {"LH": tb.Hold(hand, -HAND_X, HANDS_Y), "RH": tb.Hold(hand, HAND_X, HANDS_Y),
            "LF": tb.Hold(foot, -FOOT_X, feet_y), "RF": tb.Hold(foot, FOOT_X, feet_y)}


def stroke(feet_y):
    """Biodra na dole i na gorze wybicia. Na dole trzymaja proste rece albo najmocniej zgiete kolana."""
    arms = HANDS_Y - np.sqrt(ARM ** 2 - HIPS_Z ** 2 - (HAND_X - .19) ** 2) - .5
    legs = feet_y + np.sqrt(max(0, KNEE ** 2 - HIPS_Z ** 2 - (FOOT_X - .09) ** 2))
    straight = feet_y + np.sqrt((.98 * LEG) ** 2 - HIPS_Z ** 2 - (FOOT_X - .09) ** 2)
    return max(arms, legs), min(straight, HANDS_Y + SHOULDERS_OVER - .5)


def strength(hands, feet):
    """Ile zostalo miesniom z pelnej sily, przy tej energii rak i nog."""
    return LEGS * fm.cap_scale(feet, fm.GAME) + (1 - LEGS) * fm.cap_scale(hands, fm.GAME)


def hands_only(holds, y, hands):
    """Ile ciezaru uniosa same rece, gdy stopy juz tylko opieraja sie o sciane."""
    com = np.array([0, y + tb.COM, HIPS_Z])
    cs = [holds[n].contact(n, com, fm.cap_scale(hands, fm.GAME)) for n in ("LH", "RH")] + wall_contacts(com)
    low, high = 0.0, 1.0
    for _ in range(6):
        middle = (low + high) / 2
        low, high = (middle, high) if es.solve(cs, com, np.array([0, 1 - middle, 0]))[1] <= .03 else (low, middle)
    return low


def best_push(holds, y, hands, feet):
    """Najwieksze przyspieszenie w gore (w g), przy ktorym chwyty daja sobie rade, i sily w tej chwili."""
    energy = {"LH": hands, "RH": hands, "LF": feet, "RF": feet}
    com = np.array([0, y + tb.COM, HIPS_Z])
    low, high, load = -.5, PEAK - 1, None
    for i in range(6):
        a = high if i == 0 else (low + high) / 2
        _, res, now, _ = tb.evaluate(com, holds, energy, 0, accel=np.array([0, a, 0]))
        if res <= tb.RESIDUAL_TOL:
            low, load = a, now
            if i == 0:
                break
        else:
            high = a
    return low, load


def take_off(hand="Jug", foot="Foothold", feet_y=.1, hands=1.0, feet=1.0, crouch=1.0):
    """Wybicie z pelna sila. Zwraca: predkosc, czas, zasieg dloni ponad chwyt startowy, sily w polowie drogi (zanim rece zaplaca), kiedy odrywaja sie stopy."""
    holds = ladder(hand, foot, feet_y)
    low, high = stroke(feet_y)
    ys = np.linspace(low, high, 5)
    grips = max(0.0, hands - COST)      # rece placa za skok w trakcie wybicia, wiec chwyty licza sie jak po zaplacie
    pushes = [best_push(holds, y, grips, feet) for y in ys]
    limit = [p[0] for p in pushes]
    load = best_push(holds, ys[2], hands, feet)[1]
    y, v, t, dt = low + (1 - crouch) * (high - low), 0.0, 0.0, .002
    while y < high and t < 2:
        a = min(np.interp(y, ys, limit), PEAK * strength(hands, feet) * (1 - v / VMAX) - 1)
        if a <= 0 and v <= 0:
            return 0.0, t, 0.0, load, t
        v = max(0.0, v + a * G * dt)
        y, t = y + v * dt, t + dt
    feet_off, top = t, HANDS_Y + SHOULDERS_OVER - .5
    pull = hands_only(holds, (high + top) / 2, grips) if top > y else 0.0
    while y < top and v > 0:
        v -= (1 - min(pull, PEAK * (1 - LEGS) * fm.cap_scale(hands, fm.GAME) * (1 - v / VMAX))) * G * dt
        y, t = y + v * dt, t + dt
    return v, t, y + v * v / 2 / G + .5 + arm_up() - HANDS_Y, load, feet_off


def arm_up():
    """Jak wysoko nad bark siega dlon, ktora sciana trzyma HIPS_Z od ciala."""
    return np.sqrt(ARM ** 2 - HIPS_Z ** 2 - (HAND_X - .19) ** 2)


def landing(hand, energy, overshoot=OVERSHOOT, wall=True):
    """Dwie rece zlapaly chwyt w locie w gore. Zwraca zuzyty zapas laski; ponad tb.GRACE cialo spada."""
    def residual(scale, up):
        com = np.array([0, HANDS_Y - arm_up() - .5 + tb.COM, HIPS_Z])
        cs = [tb.Hold(hand, s * HAND_X, HANDS_Y).contact(n, com, scale) for n, s in (("LH", -1), ("RH", 1))]
        return es.solve(cs + (wall_contacts(com) if wall else []), com, np.array([0, 1 - up, 0]))[1]

    # Najwieksza sila w gore przy pelnym chwycie, a slabszy chwyt daje proporcjonalnie mniej.
    low, high, scale = 0.0, 2.6, fm.cap_scale(energy, fm.GAME)
    for _ in range(7):
        middle = (low + high) / 2
        low, high = (middle, high) if residual(scale, middle) <= .03 else (low, middle)
    y, v, t, dt, grace = 0.0, np.sqrt(2 * G * overshoot), 0.0, .005, 0.0
    while t < 1.5 and grace <= tb.GRACE:
        give = low * min(1, tb.GRIP_START + (1 - tb.GRIP_START) * t / tb.GRIP_TIME)
        # Reka hamuje, gdy cialo wraca w dol. Leci w gore: chwyt niesie tylko tyle, ile trzeba.
        want = 1 + max(0.0, -v) / .12 / G if v <= 0 else 0.0
        missing = max(0.0, want - give)
        grace = grace + dt * min(missing / tb.RESIDUAL_TOL, tb.GRACE_SPEED) if missing > tb.RESIDUAL_TOL else max(0.0, grace - tb.RECOVER * dt)
        v += (min(give, want) - 1) * G * dt
        y, t = y + v * dt, t + dt
    return grace


def main():
    print("Zasieg dloni ponad chwyt startowy")
    cases = {
        "klamy, stopnie": {}, "krawadki, stopnie": dict(hand="Edge"), "oblaki, male stopnie": dict(hand="Sloper", foot="SmallFoothold"),
        "krawadki, stopy na tarciu": dict(hand="Edge", foot="Smear"), "klamy, stopy 45 cm wyzej": dict(feet_y=.55), "klamy, stopy 25 cm wyzej": dict(feet_y=.35),
        "pol przysiadu": dict(crouch=.5), "rece na polowie sil": dict(hands=.5), "wszystko na polowie sil": dict(hands=.5, feet=.5),
    }
    out = {name: take_off(**case) for name, case in cases.items()}
    for name, (v, t, reach, _, feet_off) in out.items():
        print(f"  {name:28} {reach:4.2f} m   predkosc {v:4.2f} m/s, wybicie {t:4.2f} s (stopy {feet_off:4.2f} s), lot w gore {v / G:4.2f} s")
    load = out["klamy, stopnie"][3]
    arms, legs = load["LH"] + load["RH"], load["LF"] + load["RF"]
    print(f"Szczyt sily: rece {arms:.2f}, nogi {legs:.2f} BW | pomiar: rece 0.84, nogi 1.57")

    print(f"Lapanie: zuzyty zapas laski [s], gdy rece mialy PRZED skokiem energie 1 / 0.7 / 0.5  (ponad {tb.GRACE} = spada)")
    kinds = ("Jug", "Edge", "SmallEdge", "PinchWide", "SloperEasy", "Sloper", "Pocket3", "Pocket2")
    land = {k: [landing(k, max(0.0, e - COST)) for e in (1.0, .7, .5)] for k in kinds}
    for k, row in land.items():
        print(f"  {k:11}" + "  ".join(f"{g:4.2f}{' spada ' if g > tb.GRACE else ' trzyma'}" for g in row))
    split = abs(arms / .84 - 1) < .15 and abs(legs / 1.57 - 1) < .15
    without = landing("Jug", 1.0 - COST, wall=False)

    def falls(kind, i):
        return land[kind][i] > tb.GRACE

    def reach(name):
        return out[name][2]

    best, feet_off = reach("klamy, stopnie"), out["klamy, stopnie"][4] / out["klamy, stopnie"][1]
    checks = {
        "pewny skok z klam: ok. 1 m ponad start (decyzja wlasciciela)": .95 <= best - OVERSHOOT <= 1.05,
        "stopy odrywaja sie pierwsze, po ok. 72% czasu": .65 <= feet_off <= .80,
        "z wysoko postawionych stop najwyzej 1.3 m, nawet na styk": max(reach("klamy, stopy 45 cm wyzej"), reach("klamy, stopy 25 cm wyzej")) <= 1.3,
        "podzial sily jak w pomiarze (+- 15%)": split,
        "gorsze chwyty skracaja skok": reach("krawadki, stopy na tarciu") < best - .01 and reach("oblaki, male stopnie") < best,
        "plytszy przysiad skraca skok": reach("pol przysiadu") < best - .1,
        "zmeczony skacze krocej": reach("wszystko na polowie sil") < reach("rece na polowie sil") < best - .03,
        "wypoczety utrzymuje klame, krawadke, oblaki i szeroki sciskacz": not any(falls(k, 0) for k in ("Jug", "Edge", "PinchWide", "SloperEasy", "Sloper")),
        "mala krawadka i dziurki nie utrzymaja ciala na samych rekach": all(falls(k, 0) for k in ("SmallEdge", "Pocket3", "Pocket2")),
        "lekko zmeczony utrzymuje klame, a krawadki nie": not falls("Jug", 1) and falls("Edge", 1),
        "drugi skok bez odpoczynku konczy sie upadkiem": all(falls(k, 2) for k in kinds),
        "bez oparcia stop o sciane spadlby nawet z klamy": without > tb.GRACE,
    }
    print()
    for n, ok in checks.items():
        print("OK  " if ok else "FAIL", n)
    raise SystemExit(0 if all(checks.values()) else 1)


if __name__ == "__main__":
    main()
