# Kończyny i chwytanie

Kod: `LimbControl`, wspólne dane w `ClimberBody` i `LimbData`. Sterowanie na padzie: [dokument 02](../../analiza/02-fizyka-w-naszej-grze.md), sekcja 6.

| Stan | Znaczenie |
|---|---|
| `Planted` | trzyma chwyt i przenosi siłę |
| `Moving` | gracz trzyma przycisk i prowadzi ją gałką |
| `Placing` | gracz puścił przycisk, kończyna dochodzi do chwytu |
| `Free` | nie ma chwytu i zwisa z ciała |

## Od przycisku do chwytu

1. **Przycisk** odrywa kończynę, także ostatnią. Wtedy postać spada ([upadek](upadek.md)).
   **Jedna kończyna naraz** (`OnTheWay`): gdy poprzednia jest jeszcze w drodze do chwytu, wciśnięty przycisk czeka i rusza sam, zwykle po 0,03 s.
   Gałka w tym czasie nie rusza biodrami. Kończyna, która zwisa, nie blokuje pozostałych.
2. **Gałka** przesuwa celownik (`Aim`) z prędkością 1,3 m/s. Celownik może wyprzedzić kończynę o 25 cm, gdy ciało musi za nią pójść.
3. **Magnes** wybiera kandydata do 12 cm od celownika **albo od samej kończyny**. Wygrywa bliższy, a przy podobnej odległości lepiej ustawiony.
   Chwyt poza zasięgiem to `OutOfReach`.
4. **Ciało idzie do chwytu pod celownikiem** (`Goal`), nie do samego celownika. Gdy gracz pcha gałkę dalej, idzie za nim.
5. **Puszczenie przycisku** wysyła kończynę do kandydata, a bez niego z powrotem na stary chwyt. Kończyna wolna dalej zwisa.
6. **Brakuje do 3 cm? Sięga barkiem** (`StretchFor`). Gdy ręka puści chwyt, ciało od razu trochę opada i wisi na prostej drugiej ręce, a własny chwyt jest
   1–2 cm za daleko. Bark albo biodro wysuwa się o tyle w ułamek sekundy, dłoń łapie, a potem powoli podciąga za sobą ciało (5 cm na sekundę).
   Działa tylko w `Placing`, więc gracz prowadzący dłoń nie ma dłuższej ręki.
7. Kończyna, która przez 1 s nie dosięga chwytu, zostaje wolna. Ciało może tak stać spokojnie, a ona blokowałaby następny ruch.

Kończyna, która nie wytrzymała, też zostaje wolna. Stawia się ją z powrotem zwykłym ruchem.

**Dłoń mija bark od zewnątrz,** 28 cm od niego (`HandPass`), tak jak stopa biodro. Tuż przy barku idzie wolniej (45% prędkości), a gdy łokieć jest wciśnięty
w ścianę albo nadgarstek zgięty ponad granicę, prawie na nich czeka (`Speed`). Mały ruch dłoni przy barku to duży ruch łokcia.

## Dwie ręce na jednym chwycie

Obie dłonie mieszczą się na chwycie z `TwoHands`: klamie, krawądce 20 mm i obu oblakach.
Miniklama, mała krawądka, dziurki i ściskacze mają miejsce na jedną.

- **Każda ma swoją stronę,** 4 cm od środka (`HandRoom`). Sama dłoń trzyma środek, a gdy druga puści, zostaje tam, gdzie jest.
- **Pierwsza robi miejsce** w 0,2 s, przesuwając się po chwycie (`MakeRoom`). Nie skacze.
- **Każda ma pełną siłę chwytu,** bo liczba w tabeli to granica jednej dłoni, a nie wytrzymałość chwytu.
- **Magnes woli wolny chwyt.** Wspólny wybiera dopiero, gdy jest wyraźnie bliżej (`SharedPenalty`, pół promienia magnesu).
- **Ciało odchyla się o 20 cm** (`SharedRoom` w `HipPlanner`), inaczej łokcie spotykają się przed klatką.

Miejsce dłoni zawsze bierz z `ClimberBody.GripPoint`, a nie z pozycji chwytu.

## Kto może użyć chwytu

Chwyt ma dwie siły: `HandCapacity` dla dłoni i `FootCapacity` dla stopy. Zero znaczy, że nie jest dla tej kończyny. Tarcie jest wspólne.

- **Stopnie i zaznaczone pola tarcia są tylko dla stóp.** Ręka ich nie łapie.
- **Na każdym chwycie po ręce może potem stanąć stopa.** Im płytszy chwyt, tym mniej udźwignie: klama jak duży stopień, krawądka jak mały.
  Na bocznym stoi się tak źle jak na tarciu, bo oddaje w bok. To wynika z liczb, a nie z osobnej reguły.
- **Kierunek dla stopy odchylamy od ściany** (`DirectionFor`). Palce hakują się za krawędź, do ściany, a but stoi na chwycie i opiera się o nią
  czubkiem. **Ściskany klocek (`Squeezed`) nie ma góry ani dołu:** oddaje w górę, jakkolwiek go przykręcić, a leżący na boku oddaje na zewnątrz ciała.
  Klama wychodzi wtedy dokładnie jak duży stopień, a krawądka prawie jak mały.
- **Jeden chwyt, jedna kończyna.** Stopa nie stanie na chwycie, który trzyma ręka, a ręka nie złapie tego, na którym stoi stopa (`IsTaken`).
  Wyjątek to dwie dłonie na szerokim chwycie.
- **Magnes stopy widzi puszczone chwyty po rękach,** także gdy stopa tylko je mija.

## Stopa ustawia się do chwytu

Na stopniu i na chwycie po ręce stoją czubki palców, a pięta jest wyżej. Na gładkiej ścianie trzyma przyciśnięty przód buta, więc pięta schodzi
poniżej palców. Decyduje o tym, jak bardzo chwyt oddaje siłę prosto od ściany (`SolveLimb`), więc oblak jest pośrodku.

## Dłoń ustawia się do kierunku chwytu

Boczny, odwrotny boczny i podchwyt to te same kształty po obrocie, ale ręka łapie je inaczej. `BodyMotion.GripOf` podaje, w którą stronę oddaje
siłę chwyt w dłoni albo ten, do którego ona idzie. `SkeletonPose.SolveLimb` układa z tego nadgarstek i łokieć:

| Chwyt | Nadgarstek (mierzony od palców) | Łokieć |
|---|---|---|
| klama, krawądka, dziurka | 6–8 cm pod chwytem, przy brzuchu na jego wysokości | niżej niż bark |
| boczny | 8 cm po wewnętrznej stronie | niżej niż bark |
| odwrotny boczny | 8 cm po zewnętrznej stronie | 15 cm nad barkiem |
| podchwyt | na wysokości chwytu, przy brzuchu 4 cm nad nim | niżej niż bark |
| ściskacz | 3–5 cm niżej i ok. 9 cm od ściany: dłoń bierze klocek od przodu, na środku jego wysokości | niżej niż bark |
| oblak | 4–6 cm niżej i 8–9 cm od ściany: cała dłoń leży na powierzchni | niżej niż bark |

- **Dłoń obraca się po drodze** (`GripSpeed`), a nie w chwili chwytu. Od klamy do podchwytu trwa to 0,3 s.
- **Na oblaku nie ma czego hakować.** Chwyt, który opada od ściany o 20° lub więcej, dłoń przykrywa (`PalmSlope`). Przedtem zwisała jak z klamy
  i wbijała się w środek chwytu.
- **To sam wygląd.** Trudność wynika tylko z liczb i obrotu chwytu.

## Dzisiejsze uproszczenia

Zmieni je praca nad chwytami ([plan 4.4](../../plans/etap-4/4.4-dlon-i-stopa-na-chwycie.md)):

- Na jednym chwycie mieści się jedna stopa.
- Na ściskaczu nie widać kciuka po drugiej stronie klocka (5.4).
- W dziurkę wchodzi cała dłoń, a nie dwa albo trzy palce. Resztę palców na zewnątrz pokaże dopiero 5.4.
- Dłoń trafia zawsze w jeden punkt chwytu. Nie ma palców ani kciuka, więc nie widać, w którą stronę patrzy jej wnętrze (dopiero 5.4).

## Pułapki

- **Zaokrąglenie na granicy zasięgu.** Kończyna w pełni wyprostowana wisi dokładnie na granicy i ostatnia cyfra decydowała, czy jej własny chwyt jest
  w zasięgu. Stąd zapas 0,1 mm (`ReachRounding`).
- **Dłoń przenoszona tuż przy barku** odsuwa się od ściany o dodatkowe 5 cm (`HandLift`). Gdy sunęła po ścianie, złożona ręka wbijała w nią łokieć. Dlatego nie zakładaj, że dłoń nad ścianą ma zawsze to samo `z`: meta przez to nie zauważała dotknięcia.
- **Wolna kończyna to wahadło o stałej długości.** Gdy długość się zmieniała, łokieć ciągle się zginał i prostował. Prosta kończyna zgina się do niej powoli (`BendSpeed` 0,3 m/s),
  bo blisko pełnego wyprostu 1 cm krócej przesuwa kolano o 5 cm.
