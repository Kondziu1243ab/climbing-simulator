"""Liczby wszystkich chwytow. Nazwy jak HoldKind w Assets/Scripts/Core/HoldCatalog.cs, a zgodnosc sprawdza test HoldCatalogTests.

Kazdy chwyt: (kierunek g, tarcie mu, najwieksza sila w ciezarach ciala). Os x w prawo, y w gore po scianie, z od sciany.
Sila to granica dloni, a na stopniach granica stopy. Opis i pochodzenie liczb: docs/development/chwyty/README.md.
"""

import numpy as np

HOLDS = {
    "Jug": ((0, 1, -0.5), 0.9, 1.0),
    "MiniJug": ((0, 1, -0.3), 0.75, 0.9),
    "Edge": ((0, 1, -0.2), 0.6, 0.74),
    "SmallEdge": ((0, 1, -0.2), 0.5, 0.6),
    "SloperEasy": ((0, 0.94, 0.34), 1.2, 0.9), # powierzchnia opada od sciany o ok. 20 st.
    "Sloper": ((0, 0.82, 0.57), 1.2, 0.7),     # ... o ok. 35 st.
    "Pocket3": ((0, 1, -0.3), 0.6, 0.65),
    "Pocket2": ((0, 1, -0.3), 0.5, 0.46),
    "PinchWide": ((0, 1, 0), 0.9, 0.87),       # scisniete z dwoch stron, patrz SQUEEZED
    "PinchNarrow": ((0, 1, 0), 0.9, 0.62),
    "Side": ((1, 0, -0.3), 0.6, 0.7),          # oddaje w prawo; obrot 180 st. = w lewo
    "Foothold": ((0, 1, 0.5), 0.8, 1.5),
    "SmallFoothold": ((0, 1, 0.25), 0.7, 1.0),
    "Smear": ((0, 0, 1), 0.7, 0.8),
}

# Sila stopy, ktora staje na chwycie po rece. Im plytszy chwyt, tym mniej. Tarcie zostaje to samo.
FOOT_ON_HAND_HOLD = {
    "Jug": 1.5,
    "MiniJug": 1.2,
    "Edge": 1.0,
    "SmallEdge": 0.8,
    "SloperEasy": 1.2,
    "Sloper": 0.8,
    "Pocket3": 0.8,
    "Pocket2": 0.6,
    "PinchWide": 0.8,
    "PinchNarrow": 0.6,
    "Side": 0.8,
}


# Klocek trzymany miedzy kciukiem a palcami nie ma gory ani dolu: obrocony o 180 st. to ten sam chwyt.
SQUEEZED = ("PinchWide", "PinchNarrow")


def upright(kind, limb, g):
    """Kierunek g po obrocie chwytu na scianie. Sciskany chwyt oddaje w gore, a polozony poziomo na zewnatrz ciala."""
    outwards = .01 if limb[0] == "R" else -.01
    return tuple(-np.array(g)) if kind in SQUEEZED and g[1] + outwards * g[0] < 0 else g


def direction(kind, limb):
    """Palce hakuja sie za krawedz, do sciany. But stoi na chwycie i opiera sie czubkiem o sciane, wiec ona go odpycha."""
    x, y, z = HOLDS[kind][0]
    return (x, y, z if limb[1] == "H" else abs(z))


def capacity(kind, limb):
    """limb: "LH", "RH", "LF" albo "RF"."""
    own = HOLDS[kind][2]
    return own if limb[1] == "H" else FOOT_ON_HAND_HOLD.get(kind, own)
