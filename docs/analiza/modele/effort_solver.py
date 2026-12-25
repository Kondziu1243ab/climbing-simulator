#!/usr/bin/env python3
"""Referencyjny model "mozgu #2" (solver wysilku i stabilnosci). Wymaga tylko numpy.

Uruchom:  python3 docs/analiza/modele/effort_solver.py
To wzorzec do portu na C#, a nie kod gry. To NASZ model, nie kod z Cairn.

Uklad: x = prawo, y = gora, z = od sciany do gracza. Sily w ciezarach ciala (BW).
f_i to sila, ktora chwyt dziala na wspinacza.

min  sum_i (|f_i| / cap_i)^2
przy sum f_i = (0,1,0) - d,   sum (p_i - com) x f_i = 0,
     f_i w stozku (os g_i, tarcie mu_i),   |f_i| <= min(cap_i, miesien_i)

cap_i = ile sily ten chwyt pozwala przeniesc tej konczynie. Stopnie maja wieksze cap niz
        chwyty rak, wiec solver sam woli nogi, a slaby lub zmeczony chwyt sam odciaza.
miesien_i = ile da miesien zgietej konczyny (fatigue_model.py). To TYLKO granica i nie zmienia podzialu sil:
        w kucaku nogi dalej niosa cialo, dopoki moga. Gdyby byl waga jak cap, cialo samo uciekloby
        na rece i kucanie nic by nie kosztowalo (sprawdzone 2026-12-25).
g_i   = kierunek, w ktorym chwyt "oddaje" sile
d     = male zaburzenie (domyslnie 0)

Dwie rozne miary, ktorych NIE wolno mieszac:
  residual  - ile rownowagi brakuje bez zaburzenia; > 0 = pozycji nie da sie utrzymac
  wobble    - najgorszy residual przy zaburzeniu 0.1 BW w bok / od sciany;
              duzy = pozycja nie ma zapasu, cialo zacznie sie obracac

Porownanie z pomiarami jest na koncu wydruku i w docs/analiza/03-biomechanika.md.

"Barn door" (ta sama strona ciala) w pionie jest prawie neutralny, a rosnie
z przewieszeniem - zobacz przypadki F/G (pion) i L/M (przewieszenie).
"""
from dataclasses import dataclass

import numpy as np

from chwyty import HOLDS

K, OUTER, INNER = 50.0, 10, 50  # 500 krokow od zera wystarcza; w grze warm-start
PUSH = 0.1


@dataclass
class Contact:
    name: str
    limb: str
    p: tuple
    g: tuple
    mu: float
    cap: float
    muscle: float = float("inf")


def project(f, g, mu, cap):
    """Rzut na przeciecie stozka tarcia i kuli |f| <= cap (rozwiazanie jawne)."""
    n = f @ g
    t = f - n * g
    tl = np.linalg.norm(t)
    if tl > mu * n:
        if mu * tl <= -n:
            return np.zeros(3)
        n2 = (n + mu * tl) / (1 + mu * mu)
        f = n2 * g + (mu * n2 / max(tl, 1e-9)) * t
    m = np.linalg.norm(f)
    return f if m <= cap else f * cap / m


def cross_mat(r):
    return np.array([[0, -r[2], r[1]], [r[2], 0, -r[0]], [-r[1], r[0], 0]])


def solve(contacts, com, push=(0, 0, 0)):
    """Rozszerzony lagranzjan + FISTA. Zwraca (sily k x 3, residual)."""
    k = len(contacts)
    A = np.zeros((6, 3 * k))
    for i, c in enumerate(contacts):
        A[:3, 3 * i:3 * i + 3] = np.eye(3)
        A[3:, 3 * i:3 * i + 3] = cross_mat(np.array(c.p) - com)
    b = np.concatenate([np.array([0, 1.0, 0]) - push, np.zeros(3)])
    w = np.repeat([1 / c.cap ** 2 for c in contacts], 3)
    H = np.diag(w) + K * A.T @ A
    step = 1 / np.linalg.eigvalsh(H)[-1]
    dirs = [np.array(c.g) / np.linalg.norm(c.g) for c in contacts]
    x, lam = np.zeros(3 * k), np.zeros(6)
    for _ in range(OUTER):
        q = K * A.T @ (b + lam)
        y, t = x, 1.0
        for _ in range(INNER):
            z = y - step * (H @ y - q)
            xn = np.concatenate([project(z[3 * i:3 * i + 3], dirs[i], c.mu, min(c.cap, c.muscle))
                                 for i, c in enumerate(contacts)])
            tn = (1 + np.sqrt(1 + 4 * t * t)) / 2
            y = xn + (t - 1) / tn * (xn - x)
            x, t = xn, tn
        lam = lam + b - A @ x
    return x.reshape(k, 3), float(np.linalg.norm(A @ x - b))


def wobble(contacts, com):
    pushes = [(PUSH, 0, 0), (-PUSH, 0, 0), (0, 0, PUSH), (0, 0, -PUSH)]
    return max(solve(contacts, com, np.array(d))[1] for d in pushes)


MIN_QUALITY = 0.35


def quality(g, mu, axis):
    """Jak dobrze chwyt pasuje do ustawienia ciala: 1 = idealnie, MIN_QUALITY = wcale.

    axis: dla reki kierunek bark -> dlon (reka ciagnie), dla nogi stopa -> biodro (noga pcha).
    Liczy sie kat, o jaki os konczyny wystaje poza stozek tarcia chwytu. Bez tego chwyt odwrocony
    do gory nogami trzymalby tak samo dobrze, bo sam bilans sil nie wie, w ktora strone ciagnie reka.
    """
    g, axis = np.array(g, float), np.array(axis, float)
    cos = g @ axis / (np.linalg.norm(g) * np.linalg.norm(axis))
    outside = max(0.0, np.arccos(np.clip(cos, -1, 1)) - np.arctan(mu))
    return MIN_QUALITY + (1 - MIN_QUALITY) * max(0.0, np.cos(outside))


def make(lh=HOLDS["Jug"], rh=HOLDS["Jug"], lf=HOLDS["Foothold"], rf=HOLDS["Foothold"], pos=None):
    p = {"LH": (-.25, 1.7, 0), "RH": (.25, 1.7, 0), "LF": (-.2, 0, 0), "RF": (.2, 0, 0)}
    p.update(pos or {})
    kinds = {"LH": ("hand", lh), "RH": ("hand", rh), "LF": ("foot", lf), "RF": ("foot", rf)}
    return [Contact(n, l, p[n], *h) for n, (l, h) in kinds.items() if h is not None]


def overhang(contacts, com, deg):
    """Pochyla sciane w strone gracza (przewieszenie) o deg stopni."""
    a = np.radians(deg)
    R = np.array([[1, 0, 0], [0, np.cos(a), -np.sin(a)], [0, np.sin(a), np.cos(a)]])
    return [Contact(c.name, c.limb, tuple(R @ np.array(c.p)), tuple(R @ np.array(c.g)), c.mu, c.cap, c.muscle)
            for c in contacts], R @ com


def hand_share(deg):
    """Jaka czesc ciezaru (sily pionowej) niosa rece na krawadkach, przy dobrych stopniach."""
    f, _ = solve(*overhang(make(HOLDS["Edge"], HOLDS["Edge"]), np.array([0, 1.0, .30]), deg))
    return float(f[0, 1] + f[1, 1])


def with_legs(muscle, hand=HOLDS["Jug"]):
    """Dwie rece i dwie stopy, a kazda noga da najwyzej tyle. Zwraca (rece, nogi, residual)."""
    cs = make(hand, hand)
    for c in cs[2:]:
        c.muscle = muscle
    f, res = solve(cs, np.array([0, 1.0, .25]))
    size = np.linalg.norm(f, axis=1)
    return float(size[:2].sum()), float(size[2:].sum()), res


def main():
    com = np.array([0, 1.0, .25])
    weak = ((0, 1, -0.2), 0.45, 0.45)      # za slaby, zeby na nim wisiec; w grze nie ma takiego chwytu
    cases = {
        "A: 4 dobre chwyty, biodra blisko": (make(), com),
        "B: jak A, biodra odsuniete 0.5 m": (make(), np.array([0, 1.0, .50])),
        "C: jak A, oderwana prawa reka": (make(rh=None), com),
        "D: jak A, oderwana prawa noga": (make(rf=None), com),
        "E: jak D, biodra nad lewa noga": (make(rf=None), np.array([-.2, 1.0, .25])),
        "F: LH+LF, ta sama strona": (make(rh=None, rf=None), com),
        "G: LH+RF, po przekatnej": (make(rh=None, lf=None), com),
        "H: zwis na rekach": (make(lf=None, rf=None), np.array([0, .9, 0])),
        "I: slabe chwyty + stopy na tarcie": (make(weak, weak, HOLDS["Smear"], HOLDS["Smear"]), com),
        "J: jak A, przewieszenie 30 st.": overhang(make(), com, 30),
        "L: jak F, przewieszenie 30 st.": overhang(make(rh=None, rf=None), com, 30),
        "M: jak G, przewieszenie 30 st.": overhang(make(rh=None, lf=None), com, 30),
        "K: slabe chwyty, zwis na rekach": (make(weak, weak, None, None), np.array([0, .9, 0])),
    }
    print(f"{'przypadek':36} {'LH':>5} {'RH':>5} {'LF':>5} {'RF':>5}  residual wobble")
    out = {}
    for name, (cs, c) in cases.items():
        f, res = solve(cs, c)
        load = {k.name: float(np.linalg.norm(v)) for k, v in zip(cs, f)}
        wob = wobble(cs, c)
        out[name[0]] = (load, res, wob)
        row = " ".join(f"{load[n]:5.2f}" if n in load else "    -" for n in ("LH", "RH", "LF", "RF"))
        print(f"{name:36} {row}  {res:8.3f} {wob:6.3f}")
    return out


if __name__ == "__main__":
    o = main()

    def total(k, *names):
        return sum(o[k][0].get(n, 0) for n in names)

    def hands(k):
        return total(k, "LH", "RH")

    free, strong, tired = with_legs(float("inf")), with_legs(.75), with_legs(.2)
    weak_hold = ((0, 1, -0.2), 0.45, 0.25)
    checks = {
        "miesien, ktoremu nie brakuje sily, nie zmienia podzialu": np.allclose(free, strong, atol=1e-3),
        "zmeczone uda oddaja ciezar rekom, a cialo dalej sie trzyma": tired[1] < .41 and tired[0] > free[0] + .2 and tired[2] < .01,
        "zmeczone uda i slabe chwyty = brak rownowagi": with_legs(.2, weak_hold)[2] > .08 > with_legs(.75, weak_hold)[2],
        "nogi niosa wiecej niz rece (A)": total("A", "LF", "RF") > hands("A"),
        "odsuniete biodra mecza rece (B > A)": hands("B") > 1.2 * hands("A"),
        "biodra nad noga odciazaja rece (E < D)": hands("E") < hands("D"),
        "przewieszenie mecza rece (J > A)": hands("J") > 1.2 * hands("A"),
        "dobre pozycje sa w rownowadze (A-E, H, J)": all(o[k][1] < .01 for k in "ABCDEHJ"),
        "2 punkty nie maja zapasu, 3-4 maja (F,G vs A,C,D)":
            min(o[k][2] for k in "FG") > .02 > max(o[k][2] for k in "ACD"),
        "barn door rosnie z przewieszeniem (L > F)": o["L"][1] > .05 + o["F"][1],
        "w przewieszeniu przekatna lepsza niz ta sama strona (M < L)": o["M"][1] < o["L"][1],
        "zwis na slabych chwytach puszcza (K)": o["K"][1] > .05,
        "im bardziej stromo, tym wiecej niosa rece": hand_share(0) < hand_share(10) < hand_share(30),
    }
    print("\nUdzial rak w ciezarze: model "
          + ", ".join(f"{d} st. = {hand_share(d):.0%}" for d in (0, 10, 30))
          + " | pomiar (Noe i in. 2001): 0 st. = 43%, 10 st. = 62%\n")
    for n, ok in checks.items():
        print("OK  " if ok else "FAIL", n)
    raise SystemExit(0 if all(checks.values()) else 1)
