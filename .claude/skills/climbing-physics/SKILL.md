---
name: climbing-physics
description: Jak ma działać fizyka wspinaczki w tej grze (wzór - Cairn). Użyj ZAWSZE przed projektowaniem, pisaniem, strojeniem lub debugowaniem czegokolwiek, co dotyczy ruchu kończyn, IK, pozy ciała, chwytów, chwytania, sił, stabilności, środka ciężkości, zmęczenia, staminy, drżenia, odpadnięcia, ragdolla, sterowania wspinaczką na padzie albo budowy ścianki i tras. Use for any climbing, limb, hold, grip, stamina, balance, fall or wall-design work in this game.
---

# Fizyka wspinaczki

Zasady wiążące dla kodu wspinaczki. Uzasadnienia i źródła:

- `docs/analiza/02-fizyka-w-naszej-grze.md`: decyzje, wzory, presety, sterowanie. **Przeczytaj przed pisaniem kodu wspinaczki.**
- `docs/analiza/04-plansze-testowe-i-szkielet.md`: wymiary szkieletu i plansze P1–P13. Przeczytaj przy budowie postaci, ścianki lub testów.
- `docs/analiza/01-cairn-fizyka-wspinaczki.md`: co wiadomo o Cairn i New Heights, a czego nie. Przeczytaj przy pytaniu „jak to robi Cairn".
- `docs/analiza/03-biomechanika.md`: pomiary prawdziwych wspinaczy. Przeczytaj, zanim zmienisz `cap`, zmęczenie lub rozkład sił.
- `docs/analiza/06-technika-wspinania.md`: poprawna technika, błędy i ich koszt. Przeczytaj, zanim zmienisz siłę mięśni, ułożysz stopnie na ścianie albo zechcesz karać styl.
- `docs/analiza/05-skok.md` i `docs/development/physics/skok.md`: skok. Przeczytaj, zanim zmienisz jego siłę, zasięg, cenę albo kolory celu.
- `docs/analiza/modele/*.py`: działające modele z testami (`python3`, numpy), wzorzec do portu na C#. **Zmiana wzoru zaczyna się
  tutaj**, a dopiero potem trafia do Unity. Po zmianie uruchom wszystkie cztery.

Jak działa dzisiejszy kod (`docs/development/`). Przeczytaj plik o tym, co zmieniasz, i popraw go w tym samym commicie:

| Pracujesz nad | Przeczytaj |
|---|---|
| czymkolwiek w `Assets/Scripts/Core` | `physics/README.md` (mapa kroku) i `physics/dziennik-poprawek.md` (czego nie cofnąć) |
| solverem, równowagą, jakością chwytu | `physics/sily-i-rownowaga.md` |
| biodrami, opadaniem, łokciami, kolanami | `physics/poza-i-ruch.md` |
| wyborem kończyny, celowaniem, magnesem | `physics/konczyny-i-chwytanie.md` |
| drżeniem, okręgami, kołysaniem | `physics/sygnaly.md` |
| testami i pomiarami | `physics/jak-testowac.md` |
| chwytami | `chwyty/README.md` i karta danego chwytu |

## Model w skrócie

Dwa współpracujące moduły, jak w Cairn:

1. **Poza (IK).** Gracz przesuwa jedną kończynę, a biodra, tułów i reszta dostosowują się proceduralnie. Bez gotowych animacji na ścianie.
2. **Wysiłek i stabilność.** Z kontaktów, środka ciężkości i przyspieszenia liczymy siłę na każdej kończynie. Z niej wynika zmęczenie, drżenie i odpadnięcie.

Kolejność w `FixedUpdate`: wejście → wybór chwytu → poza → siły → zmęczenie → stan. Grafika, dźwięk i wibracje tylko czytają stan.
Każdy ruch ma trzy fazy: przesuń ciężar → przełóż kończynę → ustabilizuj się.
Biodra stają tam, gdzie siły są najmniejsze, z małymi dodatkami na wygodę (proste nogi, miejsce na łokieć, gotowość do ruchu). Dodatki znikają, gdy
chwyt jest blisko granicy. Bez nich postać kuca przy ścianie. Ciało idzie do chwytu pod celownikiem, a nie do samego celownika.

## Zasady

1. **Na ścianie IK + solver, ragdoll dopiero przy upadku.** Nie buduj wspinaczki na sprężynach jointów. Znane ryzyko: samo IK
   wygląda jak lewitacja, więc ciężar musi być widać (opadanie, kołysanie, czas przeniesienia ciała).
2. **Solver i zmęczenie to czysty C#** bez `MonoBehaviour`, z testami EditMode odtwarzającymi przypadki z `modele/`.
3. **Chwyt to dane** (inny rozmiar = osobny prefab, bez skalowania w scenie)**:** kierunek `g`, tarcie `μ`, maksymalna siła `cap`, osobna dla dłoni i dla stopy. Trudność wynika z tych liczb i z obrotu chwytu, a nie z wyjątków w kodzie.
4. **Orientacja decyduje.** `cap` mnożymy przez jakość: kąt między osią kończyny a stożkiem tarcia chwytu. Bez tego chwyt do góry nogami trzyma jak prosty.
5. **Nie mieszaj miar.** `load/cap` = drżenie i zużycie energii. `residual` = brak równowagi teraz. `wobble` = brak zapasu.
6. **Odpadnięcie ma jedną przyczynę: `residual` ponad tolerancją dłużej niż zapas łaski.** Zmęczenie, zły chwyt i zła pozycja działają tylko przez `cap`.
   Najpierw widocznie puszcza kończyna, która była na granicy, a chwilę później spada ciało. Powód liczy solver, nie zgadujemy go (`docs/development/physics/upadek.md`).
   Potem łapie lina, a postać wraca na ostatnie dobre chwyty. Miejsce i czas powrotu liczy symulacja, a ragdoll jest tylko obrazem. Upadek nie może być szybszym odpoczynkiem niż odpoczynek.
7. **Zmęczona kończyna jest słabsza, ale nie bezsilna** (zostaje jej 35% siły). Z każdej słabej pozycji da się wrócić.
   **Zła technika jest dozwolona, ale kosztuje:** zgięta noga szybciej się męczy i niesie najwyżej tyle, ile udo (`Contact.Muscle`). Gra nie rozpoznaje stylu i nie daje punktów karnych.
8. **Szybkość musi kosztować.** Bezwładność, świeży chwyt łapiący siłę przez 0,3 s i wolno wracający zapas łaski. Bez nich wygrywa spam ruchów.
   Skok kosztuje dodatkowo siły rąk. Bez tej ceny kto skacze zawsze, jest o jedną trzecią szybszy od reszty (pilnuje tego `JumpBalanceTests`).
9. **Nie dopisuj reguł, które solver już daje** (premia za nogi, kara za przewieszenie, bonus za przekątną, osobny kod komina).
10. **Wybrana dłoń reaguje natychmiast.** Wygładzamy tylko resztę ciała.
11. **W ruchu jest jedna kończyna naraz,** jedyny wyjątek to skok. **Kończynę wybiera się po części ciała** (stały przycisk), nigdy po położeniu na ekranie. Automat jest tylko trybem dodatkowym.
12. **Celowanie z magnesem.** Bierz najlepszy chwyt w promieniu, nie wymagaj trafienia co do piksela.
13. **Ostrzeżenie przed karą i bez opóźnienia.** Drżenie, oddech i wibracje przychodzą przed puszczeniem. Dobry chwyt od razu daje sygnał.
14. **Równe szanse.** Dwie identyczne ścianki, każda na swoim ekranie, te same parametry ciała i krok fizyki. Gracze nie wpływają na siebie. Zero losowości.
15. **Frajda przed realizmem.** Twórcy Cairn poluzowali gibkość, bo realistyczna mniej bawiła.
16. **Najpierw fizyka na planszach i szkielecie, dopiero potem grafika.** Każda plansza sprawdza jedno zjawisko.

## Praca ze skillami Unity

Szczegóły Unity bierz przez skill `unity:using-unity`: `craft-game-floors` (kamera, ruch postaci, odczucia),
`fix-3d-physics-collisions` (kolizje, raycasty), `unity-cli` i `unity-pipeline` (kompilacja, testy, Play Mode).

## Uczciwość

Wzory, presety i progi są **nasze**. Cairn ich nie ujawnił, więc nie przypisuj ich tej grze (jedyne liczby z Cairn to
odczyty gracza z trybu debug, dokument 01, sekcja 5). Zmęczenie ma podstawę w pomiarach, ale jego tempo w grze to hipoteza.
Model odciąża ręce mocniej niż prawdziwy wspinacz i zostało to świadomie. Symulacja w Pythonie nie mówi nic o odczuciach.
Gdy testy na padzie pokażą coś innego, popraw model, dokument i ten skill w tym samym commicie.
