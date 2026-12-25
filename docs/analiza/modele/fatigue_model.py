#!/usr/bin/env python3
"""Referencyjny model zmeczenia jednej konczyny. Czysty Python, bez bibliotek.

Uruchom:  python3 docs/analiza/modele/fatigue_model.py
To NASZ model, nie kod z Cairn. Oparty na "sile krytycznej" (critical force, CF) z badan wspinaczy.

u = load / cap   wykorzystanie WYPOCZETEGO chwytu, 0..1
E = energia konczyny, 0..1

  u > CF:  dE/dt = -(u - CF) / W                  ponad progiem rezerwa ubywa
  u < CF:  dE/dt = +REST * (CF - u) / W           ponizej progu wraca

  cap_eff = cap * (CF + (1 - CF) * E)             zmeczona konczyna jest slabsza, ale nie bezsilna

Noga ma dwie granice: chwyt stopnia i miesien uda. Liczy sie gorsza z nich (knee_use).

W solverze sil zamiast cap uzywamy cap_eff. Dzieki temu zmeczona reka sama oddaje ciezar innym,
a odpadniecie ma JEDNA przyczyne: brakuje rownowagi (residual), bo limity sil sa za male.
"""
from dataclasses import dataclass
from math import cos, radians, sqrt


@dataclass(frozen=True)
class Params:
    cf: float    # prog, ponizej ktorego konczyna odpoczywa (ulamek cap)
    w: float     # rezerwa ponad progiem, w sekundach * cap
    rest: float  # mnoznik odpoczynku


# Giles i in. 2019, Tabela 1: srednie MVC 1005 N, W' 30882 N*s, CF 41% MVC.
REAL = Params(cf=0.41, w=30882 / 1005, rest=1.0)
# Czas gry skrocony ok. 5 razy. Decyzja wlasciciela z 2026-12-24: sily wracaja tak szybko, jak ubywaja.
# Na klamach reka odzyskuje to, co stracila na oblakach, w tym samym czasie (sciana prob).
GAME = Params(cf=0.35, w=6.0, rest=1.4)


def step(e, u, dt, p):
    rate = -(u - p.cf) / p.w if u > p.cf else p.rest * (p.cf - u) / p.w
    return min(1.0, max(0.0, e + rate * dt))


def cap_scale(e, p):
    return p.cf + (1 - p.cf) * e


BONE = (.42 + .43) / 2     # udo i golen: srednia, w metrach
# Moment prostownikow kolana, jedna noga: 2,8-3,2 Nm/kg (Sarabon i in. 2021, metaanaliza 411 badan) = ok. 0,3 ciezaru ciala * m.
KNEE = .3


def knee_use(load, hip_to_ankle):
    """Jaka czesc sily uda zabiera obciazenie nogi [ciezar ciala]. Ramie = odleglosc kolana od linii biodro-kostka."""
    return load * sqrt(max(0.0, BONE ** 2 - (hip_to_ankle / 2) ** 2)) / KNEE


def hip_to_ankle(angle):
    """angle: kat w kolanie, 180 = noga prosta."""
    return 2 * BONE * cos(radians((180 - angle) / 2))


def time_to_empty(u, p):
    """Do wyczerpania rezerwy (tak definiuja to badania)."""
    return float("inf") if u <= p.cf else p.w / (u - p.cf)


def time_to_slip(u, p, dt=0.02):
    """Do chwili, gdy chwyt nie niesie juz obciazenia u (tak dzieje sie w grze)."""
    if u <= p.cf:
        return float("inf")
    e, t = 1.0, 0.0
    while cap_scale(e, p) >= u:
        e, t = step(e, u, dt, p), t + dt
    return t


def time_to_recover(u, p, start=0.2, goal=0.8, dt=0.02):
    if u >= p.cf:
        return float("inf")
    e, t = start, 0.0
    while e < goal:
        e, t = step(e, u, dt, p), t + dt
    return t


def main():
    print("Prawdziwi wspinacze: czas do wyczerpania [s]")
    measured = {0.80: (75, 29), 0.60: (235, 150), 0.45: (626, 360)}
    ok_real = True
    for u, (m, sd) in measured.items():
        t = time_to_empty(u, REAL)
        ok_real &= abs(t - m) <= sd
        print(f"  {u:.0%} sily maks.: model {t:4.0f}, pomiar {m} +- {sd}")

    print("Gra: ile sekund do poslizgu i ile trwa odpoczynek z 20% do 80%")
    for u in (0.4, 0.5, 0.6, 0.75, 0.9):
        print(f"  obciazenie {u:.0%} chwytu: poslizg po {time_to_slip(u, GAME):5.1f} s")
    for u, what in ((0.0, "strzepywanie"), (0.17, "wiszenie na klamach w pionie"), (0.25, "slaby odpoczynek")):
        print(f"  obciazenie {u:.0%} ({what}): odpoczynek {time_to_recover(u, GAME):5.1f} s")

    print("Noga niesie pol ciezaru ciala: ile sily uda to kosztuje i po ilu sekundach zabraknie rezerwy")
    for a in (170, 150, 130, 110, 90, 70):
        u = knee_use(.5, hip_to_ankle(a))
        print(f"  kolano {a:3} stopni: {u:4.0%}, {time_to_empty(u, GAME):5.1f} s")

    def bent(load, angle):
        return knee_use(load, hip_to_ankle(angle))

    checks = {
        "na prawie prostych nogach mozna stac bez konca, takze na jednej": bent(.5, 150) < GAME.cf and bent(1, 170) < GAME.cf,
        "kucanie na dwoch nogach meczy": bent(.5, 90) > GAME.cf and bent(.5, 70) > bent(.5, 90),
        "przysiad na jednej nodze to granica sily": .9 < bent(1, 90) < 1.1,
        "model REAL miesci sie w rozrzucie pomiarow Gilesa": ok_real,
        "wieksze obciazenie = krotszy czas": time_to_slip(.9, GAME) < time_to_slip(.6, GAME) < time_to_slip(.4, GAME),
        "ponizej progu mozna wisiec bez konca": time_to_slip(.34, GAME) == float("inf"),
        "calkiem zmeczona konczyna dalej niesie obciazenie ponizej progu": cap_scale(0, GAME) == GAME.cf,
        "strzepywanie to sekundy, nie minuty": 3 < time_to_recover(0, GAME) < 15,
        "sily wracaja na klamach (17%) tak szybko, jak ubywaja na trudnym chwycie (60%)":
            abs((step(.5, .17, 1, GAME) - .5) / (.5 - step(.5, .6, 1, GAME)) - 1) < .1,
        "lepsza pozycja szybciej regeneruje": time_to_recover(0, GAME) < time_to_recover(.25, GAME),
    }
    for n, ok in checks.items():
        print("OK  " if ok else "FAIL", n)
    return all(checks.values())


if __name__ == "__main__":
    raise SystemExit(0 if main() else 1)
