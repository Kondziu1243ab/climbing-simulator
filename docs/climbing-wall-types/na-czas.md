# Znormalizowana ściana na czas

Dwie albo cztery identyczne drogi obok siebie, zawsze ten sam układ chwytów, sam sprint. Od niej pochodzi pomysł na nasz główny tryb.

**Pewność:** 🟢 przeczytane u źródła · 🟡 słabsze źródło lub streszczenie · 🔵 nasze obliczenie albo wniosek · 🔴 nie znaleźliśmy ([opis](README.md#jak-czytać-te-dokumenty))

## Czym jest

- 🟢 Ściana do jednej konkurencji: kto szybciej dotknie wyłącznika na szczycie. Chwyty i ich miejsca są wszędzie takie same, więc czasy da się
  porównywać na całym świecie [SL].
- 🟡 Drogę ułożył Jacky Godoffe w 2005 r. Miała być łatwiejsza szybko niż powoli [GH]. Trudność to ok. 6b [WS].
- 🟡 Przed nią ścigano się, na czym się dało. W ZSRR zwykłe zawody „kto szybszy na jednej drodze" w skałach były powszechne już ok. 1955 r. [GH].
- 🟢 Przepisy z 2026 r. mają też wersję na cztery tory: startują cztery osoby, a dalej przechodzą dwie najlepsze [PR][K4].

## Wymiary

| | Wartość | |
|---|---|---|
| Wysokość | 15 m, zaczyna się 20 cm nad ziemią | 🟢 [SL] |
| Szerokość | 3 m na tor | 🟢 [SL] |
| Nachylenie | przewieszenie 5° (dopuszczalne 4,5–6,5°) | 🟢 [SL] |
| Płyty | 1,5 × 1,5 m, otwory co 12,5 cm | 🟢 [SL] |
| Chwyty na tor | 20 dużych dla rąk i 11 małych stopni | 🟢 [SL] |
| Meta | wyłącznik 14,8 m nad ziemią | 🟢 [SL] |

## Chwyty, stopnie i ruchy

Przepisy podają otwór każdego chwytu, więc policzyliśmy z nich cały układ 🔵:

```text
15 m |. . . . . . M . . . . .|   M  wyłącznik
     |. . . . . . . . . . . .|   #  duży chwyt
     |. . . . . . . . . . . .|   2  dwa duże chwyty blisko siebie
     |. . . . . # . . . . . .|   o  mały stopień
     |. . . . . . . . # . . .|
     |. . . . . . # . . . . .|   jeden znak to 25 cm w bok
     |. # . . . . . . . . . .|   i 50 cm w górę
     |. . . . . . o . . . . .|
     |. . . . # # . . o . . .|
10 m |. . . # . . . o . . . .|
     |. . . . . # . . . . . .|
     |. . . . . . . . . . . .|
     |. . . # . . . . . . . .|
     |. . . . . # . . . . . .|
     |. . . . # . . . . . . .|
     |. . . . . . . . # . . .|
     |. . o . . o . . . . . .|
     |. . . . o . . # o . . .|
     |. . . . . # . . . . . .|
 5 m |. . . . . . . . . . . .|
     |. . . . . . . # . . . .|
     |. . . . . # . . . . . .|
     |. . . # . . . o . . . .|
     |. . . . . . . . . . . .|
     |. . . . . . # . . . . .|
     |. . . . . . . . . . . .|
     |. . . o . . . . . 2 . .|
     |. . . . . . o . . . . .|
     |. . . . . . . . . o . .|
 0 m |. . . . . . . . . . . .|
```

- 🔵 Kolejne duże chwyty dzieli średnio 0,61 m w pionie (najwyżej 0,88 m) i średnio 0,84 m w linii prostej (najwyżej 1,46 m).
- 🔵 Droga nie idzie prosto: chwyty zajmują 2 z 3 m szerokości, więc ciało cały czas przelatuje z boku na bok.
- 🟢 Mężczyźni robią to w 9 ruchach (mediana), kobiety w 11, po 0,60 i 0,73 s na ruch [FR]. To biegi i skoki, a nie zwykłe wspinanie.
- 🟡 Najsłynniejszy skrót to *Tomoa skip*: skok, który omija część chwytów na starcie [TS]. Po stałym układzie da się więc jechać różnymi drogami.

## Czas, zmęczenie, odpadanie, asekuracja

- 🟡 Rekordy: **4,54 s** (Zhao Yicheng, maj 2026) i **5,99 s** (Emma Hunt, lipiec 2026) [WS]. Rekord kobiet podaje też relacja organizatora z Krakowa [KH].
- 🟢 Dłoń dotyka chwytu przez ok. 0,25 s [FR]. 🔵 O wyniku decydują więc moc i dokładność, a nie zmęczone palce.
- 🟢 Asekuruje automat na szczycie. Odpadnięcie kończy próbę bez czasu, a falstart w pojedynku od razu daje zwycięstwo rywalowi [PR].
- 🟡 Falstarty i odpadnięcia są częste. Mistrzem zostaje niekoniecznie najszybszy, ale najrówniejszy [NB]. 🔴 Procentu odpadnięć nie znaleźliśmy.

## Co widzi widz

🔵 Wszystko widać bez tłumaczenia: dwa tory, jeden zegar, jedna meta. Najlepsze chwile to łeb w łeb i poślizg faworyta. Wadą jest to, że droga jest zawsze
ta sama i kończy się po kilku sekundach. 🟡 Część wspinaczy zarzuca jej właśnie brak łamigłówki [GH].

## Dla naszej gry

**Bierzemy oprawę, a nie układ.** Odstępy tej drogi wymagają skoków i kilku kończyn naraz, a u nas rusza się jedna. Dziś odstęp rzędów 0,7 m jest już za duży
([pomiar](../plans/etap-2/2.10-glowny-tryb.md#co-już-wiemy)).

| | |
|---|---|
| Chwyty | `Jug` i `MiniJug` jako duże chwyty, `SmallFoothold` jako stopnie |
| Fizyka już umie | pion, zegar, start, metę dotykaną dłonią, przesuwanie całego ciała na boki |
| Faza 2 albo później | przewieszenie 5° w głównym trybie. Skoków nie ma w żadnym planie |

**Pomysły:**

1. **Zygzak pojedynczych klam.** Chwyty na zmianę po lewej i prawej, 0,4–0,5 m wyżej i do 0,6 m w bok. Szybki odcinek, w którym liczy się dobra kolejność rąk.
2. **Skrót dla odważnych.** Na zygzaku jeden chwyt da się ominąć dalekim sięgiem z wysokich stóp. Oszczędza dwa ruchy, ale przestrzelenie kosztuje.
3. **Oprawa startu i mety.** Sygnał, falstart, wyłącznik i jedna niezmienna ściana, na której liczą się rekordy.

## Źródła

[SL]: https://images.ifsc-climbing.org/ifsc/image/private/t_q_good/prd/urwl7n2hnnyvhiwiq0xg.pdf
[PR]: https://images.ifsc-climbing.org/ifsc/image/private/t_q_good/prd/brsjsyh2ea4fxinl8nsa.pdf
[FR]: https://www.frontiersin.org/articles/10.3389/fspor.2022.790336/full
[WS]: https://en.wikipedia.org/wiki/Speed_climbing
[GH]: https://gripped.com/?p=35541
[TS]: https://arxiv.org/abs/2411.13696v1
[NB]: https://www.nbcolympics.com/news/sport-climbing-preview-new-format-paris-olympics-means-twice-many-medals?chrcontext=kyma
[K4]: https://www.worldclimbing.com/events/world-climbing-series-krakow-2026/news/four-lane-speed-era-begins-in-krakow
[KH]: https://www.worldclimbing.com/events/world-climbing-series-krakow-2026/news/hunt-makes-history-watson-and-kusuma-dewi-take-speed-golds-in-krakow

- [SL] Speed Licence Rules, specyfikacja ściany z planem drogi, 2022
- [PR] Przepisy zawodów World Climbing (dawniej IFSC), styczeń 2026, załącznik B
- [FR] Winkler i in. 2022, obciążenie w trzech konkurencjach (streszczenie pracy)
- [WS] Wikipedia, *Speed climbing*: rekordy i trudność
- [GH] Gripped 2020, historia zawodów na czas
- [TS] 2024, praca o skrócie *Tomoa skip* (znana ze streszczenia)
- [NB] NBC Olympics, zapowiedź igrzysk 2024
- [K4] World Climbing, Kraków 2026, pierwsze kwalifikacje na czterech torach
- [KH] World Climbing, Kraków 2026, finały (znane ze streszczenia wyszukiwarki)
