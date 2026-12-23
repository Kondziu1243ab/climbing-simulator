# Kończyny i chwytanie

Kod: `LimbControl`, wspólne dane w `ClimberBody` i `LimbData`. Sterowanie na padzie: [dokument 02](../../analiza/02-fizyka-w-naszej-grze.md), sekcja 6.

| Stan | Znaczenie |
|---|---|
| `Planted` | trzyma chwyt i przenosi siłę |
| `Moving` | gracz trzyma przycisk i prowadzi ją gałką |
| `Placing` | gracz puścił przycisk, kończyna dochodzi do chwytu |
| `Free` | nie ma chwytu i zwisa z ciała |

## Od przycisku do chwytu

1. **Przycisk** odrywa kończynę. Ostatniego chwytu puścić się nie da, dopóki nie ma upadku (plan 3.5).
2. **Gałka** przesuwa celownik (`Aim`) z prędkością 1,3 m/s. Celownik może wyprzedzić kończynę o 25 cm, gdy ciało musi za nią pójść.
3. **Magnes** wybiera kandydata do 12 cm od celownika **albo od samej kończyny**. Wygrywa bliższy, a przy podobnej odległości lepiej ustawiony.
   Chwyt poza zasięgiem to `OutOfReach`.
4. **Ciało idzie do chwytu pod celownikiem** (`Goal`), nie do samego celownika. Gdy gracz pcha gałkę dalej, idzie za nim.
5. **Puszczenie przycisku** wysyła kończynę do kandydata, a bez niego z powrotem na stary chwyt. Kończyna wolna dalej zwisa.
6. Kończyna, która przez 1 s nie dosięga chwytu, zostaje wolna.

## Dwie ręce na jednym chwycie

Obie dłonie mieszczą się na chwycie z `TwoHands`: klamie i krawądce 20 mm. Miniklama i mała krawądka mają miejsce na jedną.

- **Każda ma swoją stronę,** 4 cm od środka (`HandRoom`). Sama dłoń trzyma środek, a gdy druga puści, zostaje tam, gdzie jest.
- **Pierwsza robi miejsce** w 0,2 s, przesuwając się po chwycie (`MakeRoom`). Nie skacze.
- **Każda ma pełną siłę chwytu,** bo liczba w tabeli to granica jednej dłoni, a nie wytrzymałość chwytu.
- **Magnes woli wolny chwyt.** Wspólny wybiera dopiero, gdy jest wyraźnie bliżej (`SharedPenalty`, pół promienia magnesu).
- **Ciało odchyla się o 20 cm** (`SharedRoom` w `HipPlanner`), inaczej łokcie spotykają się przed klatką.

Miejsce dłoni zawsze bierz z `ClimberBody.GripPoint`, a nie z pozycji chwytu.

## Dzisiejsze uproszczenia

Zmieni je praca nad chwytami ([plan 4.4](../../plans/etap-4/4.4-dlon-i-stopa-na-chwycie.md)):

- Chwyt jest albo dla rąk, albo dla stóp (`ForHands`), więc stopa nie stanie na klamie.
- Na jednym stopniu mieści się jedna stopa.
- Dłoń trafia zawsze w jeden punkt, a nadgarstek ma jedno domyślne ustawienie, bez względu na kierunek chwytu.

## Pułapki

- **Zaokrąglenie na granicy zasięgu.** Kończyna w pełni wyprostowana wisi dokładnie na granicy i ostatnia cyfra decydowała, czy jej własny chwyt jest
  w zasięgu. Stąd zapas 0,1 mm (`ReachRounding`).
- **Dłoń przenoszona tuż przy barku** odsuwa się od ściany o dodatkowe 5 cm (`HandLift`). Gdy sunęła po ścianie, złożona ręka wbijała w nią łokieć. Dlatego nie zakładaj, że dłoń nad ścianą ma zawsze to samo `z`: meta przez to nie zauważała dotknięcia.
- **Wolna kończyna to wahadło o stałej długości.** Gdy długość się zmieniała, łokieć ciągle się zginał i prostował.
