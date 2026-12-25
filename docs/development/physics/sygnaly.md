# Sygnały dla gracza

Kod: `ClimberFeedback` (liczy sygnały 0–1), `FeedbackMotion` (rusza obrazem), `ClimberView` (kolory ciała), `HoldHighlight` (kolory i okręgi chwytów).
Jak do tego doszliśmy: [plan 2.7](../../plans/etap-2/2.7-widac-czemu-pozycja-jest-zla.md), [plan 3.2](../../plans/etap-3/3.2-drzenie.md) i [wątpliwości z zagadek](../../concerns/2026-12-22-zagadki-czemu-pozycja-jest-zla.md).

**Zasada: drży ten, kto cierpi, a zjeżdża z chwytu to, co jest winne.** Winny rusza się mocniej, bo powód jest ważniejszy niż skutek.

| Sygnał | Kiedy | Co widać |
|---|---|---|
| `Tremble` | `Use` od 0,6 do 1,0 | łokieć lub kolano rusza się do 6 mm, nadgarstek do 3 mm, 8–10 razy na sekundę |
| `Slip` stopy | stopa na granicy tarcia (od 0,9) albo bez oparcia, na przykład na odwróconym stopniu, **i** ręka przez nią drży | stopa zjeżdża o 8 cm i wraca, czerwony okrąg |
| `Slip` dłoni | ręka drży, a żadna stopa nie jest winna | dłoń osuwa się o 1,5 cm, czerwony okrąg |
| `Sway` | `Wobble` od 0,03 do 0,15 | biodra powoli się kołyszą, do 3,5 cm |
| `Tired` | energia kończyny od 0,85 do 0,55, także gdy stoi bezpiecznie | dłoń i przedramię (stopa i łydka) żółkną i puchną do 60%, a kolor pulsuje. Bark zmęczonej ręki opada do 5 cm |
| `Loose` | kończyna podniesiona, ale gałka jeszcze jej nigdzie nie wysłała | dłoń opada 12 cm pod chwyt i odchodzi od ściany, stopa opada o 6 cm |
| `Losing` | zużyta część zapasu łaski, od pierwszego kroku bez równowagi | tułów i głowa czerwienieją. Przy 1 postać odpada |
| `Shaking` | to samo, ale tylko gdy równowagi brakuje teraz | całe ciało się trzęsie, 1–2,5 cm. Ustaje w kroku, w którym gracz się uratował |
| `Slipped` | kończyna nie wytrzymała i sama puściła | cała kończyna robi się czerwona, a na straconym chwycie zostaje czerwony okrąg. Po ratunku gaśnie w 1,2 s, po upadku zostaje |
| `Opening` | ciało się obraca | odwraca się od ściany jak drzwi |
| `Fresh` | kończyna właśnie złapała | biały błysk, 0,25 s |

**Cztery stopnie, od najsłabszego:** zmęczona (żółta, powoli pulsuje) → na granicy (drży ta kończyna) → zaraz odpadniesz (całe ciało czerwone i się trzęsie)
→ puściła (czerwona kończyna, a ułamek sekundy później spada całe ciało). Po upadku powód jest napisany na ekranie (`FallText`, [upadek](upadek.md#powód)).

Okrąg w kolorze jakości pokazuje następny chwyt, także przez ciało. Ciemny chwyt jest poza zasięgiem.

- **Bez opóźnienia w obie strony.** Drżenie pojawia się i znika w tym samym kroku. Na to skarżyli się gracze Cairn.
- **Drżenie rośnie do kwadratu:** na progu ledwie widoczne, przy granicy wyraźne.
- **Udo drży dopiero zmęczone.** Wypoczęta noga wypycha ciało blisko swojej granicy i to jest zwykły ruch, a nie ostrzeżenie. Gdy granicą jest udo (`MuscleUse`), drżenie mnożymy przez `Tired`.
- **Złe ustawienie ręki nie obwinia stóp.** Liczą się tylko od jakości chwytu 0,65, a w pełni od 0,9.
- **Okrąg dopiero od 25% sygnału.** Blade okręgi wszędzie zasłaniałyby ten ważny.
- **Żółty znaczy tylko zmęczenie.** Tak właściciel odczytał go sam (C5). Ramię i udo zostają niebieskie albo pomarańczowe, żeby było widać, która to strona.
- **Zmęczenie pulsuje** 1,2 raza na sekundę, między 35% a 100% (`Throb`). Stałego koloru właściciel nie zauważył. Drżenie jest 7 razy szybsze, więc się nie mylą.
- **Podniesiona dłoń opada tylko na obrazie.** Symulacja trzyma ją przy chwycie, więc puszczenie przycisku dalej łapie go od razu.
- **Strefa neutralna:** powyżej 0,85 energii nic się nie zmienia. Przez połowę czasu na ścianie słabsza ręka ma co najmniej 0,86–0,99, zależnie od gracza.
  Pełny kolor jest już przy 0,55, bo w pionie odpada się zwykle z energią 0,65–0,85.
- **Czerwone ciało blednie powoli,** tak jak wraca zapas łaski. Mówi: „uratowałeś się, ale na drugi błąd masz mniej czasu".
- **Ile czasu daje ostrzeżenie:** przy powolnym zmęczeniu ponad 1,5 s, przy nagłym błędzie zwykle 0,6–0,7 s, a w najgorszym razie pół sekundy. To gwarantuje `graceSpeed`
  ([siły i równowaga](sily-i-rownowaga.md#pośpiech)). Pilnują tego `WarningTests`.
- Siła drżenia to jedna liczba: `FeedbackMotion.ElbowTremble`. Właściciel uznał ją za dobrą 2026-12-23.
