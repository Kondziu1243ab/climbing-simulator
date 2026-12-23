"""Liczby wszystkich chwytow. Nazwy jak HoldKind w Assets/Scripts/Core/HoldCatalog.cs, a zgodnosc sprawdza test HoldCatalogTests.

Kazdy chwyt: (kierunek g, tarcie mu, najwieksza sila w ciezarach ciala). Os x w prawo, y w gore po scianie, z od sciany.
Opis i pochodzenie liczb: docs/development/chwyty/README.md.
"""

HOLDS = {
    "Jug": ((0, 1, -0.5), 0.9, 1.0),
    "MiniJug": ((0, 1, -0.3), 0.75, 0.9),
    "Edge": ((0, 1, -0.2), 0.6, 0.74),
    "SmallEdge": ((0, 1, -0.2), 0.5, 0.6),
    "Sloper": ((0, 0.82, 0.57), 1.0, 0.6),     # powierzchnia opada od sciany o ok. 35 st.
    "Side": ((1, 0, -0.3), 0.6, 0.7),          # oddaje w prawo; obrot 180 st. = w lewo
    "Foothold": ((0, 1, 0.5), 0.8, 1.5),
    "Smear": ((0, 0, 1), 0.7, 0.8),
}
