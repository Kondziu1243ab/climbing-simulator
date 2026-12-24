# 2026-12-23: schemat ruchów i zbyt idealny gracz

Dwie uwagi właściciela po nagraniu grupy 2 chwytów.

| Nr | Wątpliwość | Stan | Plan |
|---|---|---|---|
| [C12](#c12-postać-idzie-zawsze-tym-samym-schematem) | Postać idzie zawsze tym samym schematem | wyjaśnione 2026-12-23 | 4.7 |
| [C13](#c13-czy-wirtualny-gracz-jest-zbyt-idealny) | Czy wirtualny gracz jest zbyt idealny? | naprawione 2026-12-24: umie się mylić. Potknięcia sprawdzi 3.11 | 4.6, 3.11 |

## C12. Postać idzie zawsze tym samym schematem

**Prawda, ale to scenariusz, a nie fizyka.** Kolejność ruchów jest częścią układu planszy. W laboratorium każdy rząd to prawa stopa, prawa ręka, lewa stopa,
lewa ręka. Na głównej ścianie strona, która zaczyna, zwykle zmienia się co rząd, a w pięciu rzędach z dalekim sięganiem najpierw idą obie stopy.

Główna ściana przechodzi też w siedmiu innych kolejnościach, 0,3 s na ruch (zwykła: 111 s):

| Kolejność | Czas |
|---|---|
| obie stopy, obie ręce | 126 s |
| zawsze prawa strona pierwsza | 122 s |
| na krzyż | 117 s |
| obie ręce, obie stopy | 119 s |
| ręka przed stopą | 120 s |
| mieszanka sześciu | 125 s |
| ręce na przemian co drugi rząd | 110 s |

Tylko daleki sięg wymaga obu stóp najpierw, i tak miało być.

**Wniosek.** Człowiek może wybierać kolejność. Ściana jest jednak drabiną i do tego nie zachęca, więc nowe ściany będą ułożone inaczej (4.7).
**Decyzja właściciela:** przy chwytach zostawiamy jeden schemat. Dzięki temu między planszami zmienia się tylko chwyt.

## C13. Czy wirtualny gracz jest zbyt idealny?

**Tak, błędów dotąd nie było.** Ośmiu graczy z pomiarów ma różną pewność ręki i tempo, a testy sprawdzają też losowe wejście. Nikt jednak nie bierze
złego chwytu, nie puszcza za wcześnie i nie waha się w złej pozycji. Upadków w grze jeszcze nie ma.

Próba z doklejonym zmęczeniem (wzór z `fatigue_model.py`, bez świeżego chwytu z 3.4) na głównej ścianie:

| Ściana | Gracz | Wynik |
|---|---|---|
| dzisiejsza | w układzie, 0,15–1 s na ruch | traci równowagę na odcinku bez stopni (rzędy 20–27) |
| ze stopniami na tym odcinku | w układzie, 0,15 / 0,3 / 0,6 / 1 s | nikt nie odpada, najniższa energia rąk 0,83 / 0,82 / 0,78 / 0,75 |
| ze stopniami na tym odcinku | losowa kolejność, dwóch graczy | jeden odpada, zaraz za dalekim sięganiem |

**Wniosek.** Pośpiech się dziś opłaca, a potknięcia same się nie pojawią. Gracz z błędami powstanie w 4.6, a sprawdzian na obu ścianach jest w 3.11.

**Stan 2026-12-24.** Gracz z błędami jest gotowy ([4.6](../plans/etap-4/4.6-lista-scian-i-wirtualny-gracz.md#wynik-2026-12-24)): bierze zły chwyt, puszcza za wcześnie,
waha się i zmienia kolejność. Na głównej ścianie ośmiu graczy zrobiło po 32–50 błędów i każdy doszedł do mety, 14–61% wolniej. Bez zmęczenia i upadków
błąd kosztuje więc tylko czas. Potknięcia i spadanie dojdą w etapie 3.

**Ze zmęczeniem błędy już kosztują** (2026-12-24, [3.1](../plans/etap-3/3.1-zmeczenie.md#wynik-2026-12-24)). Na ścianie prób ośmiu bezbłędnych graczy przechodzi,
jeśli odpocznie. Z tymi samymi błędami czterech z ośmiu traci równowagę. Samo odpadnięcie jeszcze nie działa, dojdzie w 3.5.
