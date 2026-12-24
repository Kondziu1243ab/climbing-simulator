# Skok

Kod: `JumpControl` (kolejność i wybór chwytów), `Leap` (fizyka i przewidywanie, port `jump_model.py`), `BodyMotion.Crouch` i `Carry` (ruch ciała), `LimbControl.Fly` (dłonie i stopy).
Pomiary i decyzje: [05-skok](../../analiza/05-skok.md). Testy: [plan 3.12](../../plans/etap-3/3.12-skok.md).

**Skok to jedyny ruch, w którym w powietrzu jest więcej niż jedna kończyna** ([C4](../../concerns/2026-12-22-zagadki-czemu-pozycja-jest-zla.md)).

## Kolejność

| `JumpPhase` | Co się dzieje | Jak długo |
|---|---|---|
| `Crouch` | A (albo spacja) trzymane. Biodra schodzą na proste ręce i kolana zgięte do ok. 60°, a gałka przesuwa celownik | ile gracz chce, pełny przysiad po ok. 0,5 s |
| `Push` | A puszczone. Ciało przyspiesza na chwytach, najpierw odrywają się stopy, potem ręce | 0,3–0,5 s, najwyżej 0,9 s |
| `Flight` | nic nie trzyma, zwykły rzut ukośny | 0,1–0,3 s |
| `Catch` | pierwsza dłoń złapała, ciało jeszcze leci w górę. Potem wraca zwykły krok | ok. 0,1 s |

- **Start** wymaga obu rąk i co najmniej jednej stopy na chwytach. Kto wciśnie A za wcześnie, przykucnie sam, gdy ostatnia kończyna złapie.
- **Rezygnacja:** wciśnięcie kończyny albo puszczenie A bez chwytu pod celownikiem. Postać wstaje.
- **Stopy stawia gracz.** Do tego czasu ciało wisi na rękach i [opiera stopy o ścianę](sily-i-rownowaga.md#wolne-stopy-oparte-o-ścianę).

## Wybór chwytów

Celownik leży między dłońmi. Magnes (`jumpMagnet` 0,35 m) szuka pary: po jednym chwycie dla każdej dłoni, najwyżej 1,1 m od siebie i bez krzyżowania rąk. Gorszy wybór to jeden
chwyt dla obu dłoni, a najgorszy chwyt tylko dla jednej.

## Kolor mówi prawdę

| `JumpChance` | Kolor | Znaczenie |
|---|---|---|
| `Sure` | zielony | ręce wyjdą co najmniej 8 cm ponad potrzebę |
| `Barely` | żółty | dolecą, ale na styk albo tylko jedną ręką |
| `TooFar` | czerwony | nie dolecą |

`Leap` rozgrywa cały skok w głowie **tymi samymi wzorami i krokiem**, którymi potem rusza się ciało. Dlatego przewidywanie zgadza się z wynikiem: na siatce 84 skoków zielony zawsze
doleciał, a czerwony nigdy. **Kolor obiecuje dolot, a nie utrzymanie.** Zmęczona ręka doleci na krawądkę i z niej spadnie. Z małej krawądki, dziurki na dwa palce i wąskiego ściskacza spada nawet wypoczęta, a na stromym oblaku i dziurce na trzy palce ma kilka sekund, żeby postawić stopy.

## Skąd bierze się siła

W każdym kroku wybicia decyduje słabsza z dwóch rzeczy:

- **Mięśnie:** razem najwyżej 2,26 ciężaru ciała (65% nogi), tym mniej, im szybciej ciało leci (`jumpSpeed`) i im bardziej kończyny są zmęczone.
- **Chwyty:** solver sprawdza, jakie przyspieszenie uniosą. Osobnych reguł dla chwytów nie ma: oblak i gładka ściana skracają skok same z siebie.

Ciało puszcza chwyty, gdy ma dość prędkości, żeby dłonie wyszły ok. 10 cm ponad cel (`jumpSpare`).

| Start | Pewny skok |
|---|---|
| klamy, krawądki albo łagodny oblak, stopnie, wypoczęty | 0,95–1,0 m |
| to samo, stopy 25 cm wyżej (najlepsza pozycja) | 1,05 m |
| klamy, stopy na gładkiej ścianie | 0,9 m |
| krawądki, stopy na gładkiej ścianie | 0,7 m |
| stromy oblak, stopnie | 0,7 m |
| klamy, wszystkie kończyny z połową energii | 0,7 m |

Na styk da się o 10 cm więcej. Zmierzone co 5 cm.

## Cena

Skok na 1 m zabiera 40% energii każdej ręki (`jumpCost`), niższy mniej. Ręce płacą w trakcie wybicia, więc już w tym samym skoku chwyty liczą się jak po zapłaceniu.
Odzyskanie tych sił w trakcie zwykłej wspinaczki po klamach zajmuje ok. 15 s.

**To ta cena trzyma balans** (pomiar 2026-12-24, ośmiu wirtualnych graczy):

| Gracz | Ściana 25 m | Ściana prób |
|---|---|---|
| skacze z głową | średnio 5,2% szybciej niż bez skoków | 8,7% szybciej |
| skacze zawsze | wszyscy spadają | jeden z ośmiu spada, reszta jest tak samo szybka jak bez skoków |
| skacze zawsze, gdyby skok nic nie kosztował | nie mierzone | 33% szybciej |

„Z głową" znaczy: obie ręce mają ponad 85% sił, cel jest zielony, a powyżej są trzy rzędy dobrych chwytów, na których siły wrócą. Wyjątek: jedna
wolno myśląca osoba jest na ścianie prób o 6% szybsza, gdy skacze zawsze, bo w przerwach i tak odpoczywa.

## Pudło

Gdy ciało już spada, a żadna dłoń nie sięgnie, `FallJudge.Miss` zrzuca je z powodem `ShortJump`. Działa to także przy wyłączonym `canFall`, bo nic już nie trzyma ciała.
Skok tak słaby, że ciało nie oderwałoby się od chwytów, w ogóle się nie zaczyna: postać wstaje.

## Pułapki

- **Przewidywanie i ruch muszą iść tą samą drogą,** razem z hamowaniem przysiadu. Każde uproszczenie w przewidywaniu dawało zły kolor.
- **Kończyna puszcza krok przed wyprostowaniem.** Inaczej ostatni krok szarpie całym ciałem. `ClampToReach` jest dziś w obu miejscach tylko zabezpieczeniem: w 189 skokach ani razu nie zadziałał.
- **Pomiar chwytów jest drogi** (9 miejsc po kilka rachunków). W przysiadzie liczymy jedno miejsce na krok, całość tylko na początku i przy puszczeniu przycisku (4–5 ms raz).
- **Skok daleko w bok wychyla ciało jak wahadło.** Do 0,6 m w bok postać się utrzymuje, a od 0,7 m im niżej leży cel, tym częściej dolatuje i spada. Pamiętaj o tym przy układaniu ścian.
- **Łokieć rzuconej ręki przesuwa się do 9 cm na krok,** bo dłoń leci 5 m/s. Ponad to, co przesunęła dłoń, staw rusza się dalej najwyżej 5 cm na krok.
