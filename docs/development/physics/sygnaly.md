# Sygnały dla gracza

Kod: `ClimberFeedback` (liczy sygnały 0–1), `FeedbackMotion` (rusza obrazem), `HoldHighlight` (kolory i okręgi). Jak do tego doszliśmy:
[plan 2.7](../../plans/etap-2/2.7-widac-czemu-pozycja-jest-zla.md) i [wątpliwości z zagadek](../../concerns/2026-12-22-zagadki-czemu-pozycja-jest-zla.md).

**Zasada: drży ten, kto cierpi, a zjeżdża z chwytu to, co jest winne.** Winny rusza się mocniej, bo powód jest ważniejszy niż skutek.

| Sygnał | Kiedy | Co widać |
|---|---|---|
| `Tremble` | `Use` od 0,6 do 1,0 | łokieć lub kolano rusza się do 6 mm, nadgarstek do 3 mm, 8–10 razy na sekundę |
| `Slip` stopy | stopa na granicy tarcia (od 0,9) albo bez oparcia, na przykład na odwróconym stopniu, **i** ręka przez nią drży | stopa zjeżdża o 8 cm i wraca, czerwony okrąg |
| `Slip` dłoni | ręka drży, a żadna stopa nie jest winna | dłoń osuwa się o 1,5 cm, czerwony okrąg |
| `Sway` | `Wobble` od 0,03 do 0,15 | biodra powoli się kołyszą, do 3,5 cm |
| `Opening` | ciało się obraca | odwraca się od ściany jak drzwi |
| `Fresh` | kończyna właśnie złapała | biały błysk, 0,25 s |

Okrąg w kolorze jakości pokazuje następny chwyt, także przez ciało. Ciemny chwyt jest poza zasięgiem.

- **Bez opóźnienia w obie strony.** Drżenie pojawia się i znika w tym samym kroku. Na to skarżyli się gracze Cairn.
- **Drżenie rośnie do kwadratu:** na progu ledwie widoczne, przy granicy wyraźne.
- **Złe ustawienie ręki nie obwinia stóp.** Liczą się tylko od jakości chwytu 0,65, a w pełni od 0,9.
- **Okrąg dopiero od 25% sygnału.** Blade okręgi wszędzie zasłaniałyby ten ważny.
- **Żółty jest wolny** i czeka na zmęczenie (plan 3.2). Żółty okrąg właściciel wziął za utratę staminy.
- Siła drżenia to jedna liczba: `FeedbackMotion.ElbowTremble`. Właściciel uznał ją za dobrą 2026-12-23.
