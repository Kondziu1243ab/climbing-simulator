# Siły i równowaga

Kod: `EffortSolver`, `Balance`, `GripQuality`. Wzór i jego uzasadnienie: [dokument 02](../../analiza/02-fizyka-w-naszej-grze.md), sekcja 4.

## Solver

Dostaje kontakty (pozycja, kierunek, tarcie, siła), środek ciężkości i siłę, którą trzeba dać. Zwraca siłę na każdej kończynie i `residual`, czyli ile
równowagi brakuje. Szuka rozkładu, który najmniej wykorzystuje chwyty, więc **sam woli nogi i dobre chwyty**. Nie trzeba do tego reguł.

| Gdzie | Kroki (zewnętrzne × wewnętrzne) |
|---|---|
| Zmiana trzymających kończyn, start od zera | 10 × 50 |
| Zwykły krok, start z poprzedniego wyniku | 3 × 20 |
| Próba innego miejsca bioder | 4 × 20 |
| Próba „a gdyby puścić tę kończynę" | 3 × 15 |
| Pchnięcie dla `wobble`, jedno z czterech na krok | 5 × 25 |
| Próba „a gdyby nie ten kłopot” dla [powodu upadku](upadek.md#powód), jedna na krok i tylko bez równowagi | 10 × 50 |

## Dwa rachunki w każdym kroku

`Balance` liczy te same kontakty dwa razy:

- **w ruchu** (`Push` dodany do ciężaru, świeże chwyty słabsze): `Force`, `Use`, `Slip` i `Residual`, czyli to, co widzi gracz,
- **w spoczynku** (`Still`, chwyty w pełnej sile): plan bioder, obrót ciała i ocena stabilności. Liczone z ruchem wprawiały ciało w drgania.

| Miara | Co znaczy | Do czego |
|---|---|---|
| `Use` = obciążenie / siła chwytu teraz (w nodze: chwytu albo uda, zależnie co słabsze) | blisko granicy | drżenie. [Zmęczenie](zmeczenie.md) liczy się inaczej, względem wypoczętego chwytu |
| `Slip` = kąt siły / kąt tarcia | blisko poślizgu. Kończyna bez obciążenia nie ma siły, więc liczy się kierunek, w którym by pchnęła | tylko obraz: winna stopa |
| `Quality` 0,35–1 | czy ciało stoi tak, jak chwyt lubi | mnoży siłę chwytu |
| `Residual` | ile równowagi brakuje | zapas łaski. Do 0,08 BW nic się nie dzieje |
| `Wobble` | brak równowagi przy pchnięciu 0,1 BW | kołysanie |

## Pośpiech

Szybkość kosztuje na trzy sposoby. Liczby są w `ClimberTuning`, te same co w `test_boards.py`, a pomiary w planie [3.4](../../plans/etap-3/3.4-tempo-i-zapas-laski.md#wynik-2026-12-24).

1. **Bezwładność:** każde przyspieszenie ciała płacą chwyty.
2. **Świeży chwyt** (`Grip`): zaraz po złapaniu daje 40% siły (`gripStart`), a pełną po 0,3 s (`gripTime`). Także po złapaniu tego samego chwytu.
3. **Zapas łaski** (`GraceUsed`): 0,8 s bez równowagi (`grace`). Ubywa tym szybciej, im więcej jej brakuje, ale najwyżej 1,5 raza szybciej (`graceSpeed`), więc na reakcję zostaje co najmniej pół sekundy. Wraca 4 razy wolniej (`graceReturn`).
   Co się dzieje, gdy się skończy: [upadek](upadek.md).

Na dobrych chwytach pośpiech jest darmowy, i tak ma być. Kosztuje, gdy druga ręka puszcza zaraz po pierwszej, a stopy słabo trzymają.

## Wolne stopy oparte o ścianę

Kto wisi na samych rękach, opiera stopy o ścianę (`ClimberBody.Leans`, `HangsOnHands`). Ciężar jest przed dłońmi, więc bez tego nawet na dwóch klamach brakowało 0,15–0,28 równowagi
i każdy doskok kończyłby się upadkiem.

- **Ściana tylko odpycha,** najwyżej 0,5 BW na stopę. Tarcia nie ma, więc stopa nie niesie ciężaru: stoi się dalej tylko na oznaczonych stopniach.
- **Działa tylko, gdy żadna stopa nie stoi na chwycie.** Druga stopa wtedy zwisa luźno, a „drzwi od stodoły" otwierają się jak dawniej.
- **`ContactMask`** ma oprócz czterech kończyn dwa bity na takie stopy. Zmiana maski, tak jak zmiana chwytu, każe liczyć siły od zera.

## Pułapki

- **`Use` nie widzi świeżego chwytu.** Liczy się względem pełnej siły, inaczej ręka drżałaby przez chwilę po każdym złapaniu.

- **Rozwiązanie dla innych kończyn to zły start.** Po każdej zmianie zestawu liczymy od zera.
- **Mnożniki rosną, dopóki brakuje równowagi.** Bez limitu (`MaxLambda` 0,5) solver jeszcze długo twierdził, że jej nie ma, choć już wróciła.
  Ciało w równowadze potrzebuje mniej niż 0,25.
- **Próba przerwana za wcześnie udaje brak równowagi.** Przy 30 krokach biodra stawały w złym miejscu. Dlatego jest ich 80, a pierwsze 0,005 BW
  (przy próbach puszczenia 0,02) pomijamy.
- **Każda próba startuje z tych samych sił.** Gdy jedna startowała z drugiej, dwa miejsca wygrywały na zmianę i ciało się wahało.
- **Bilans sił nie wie, w którą stronę ciągnie ręka.** Dlatego istnieje `GripQuality`. Bez niej chwyt do góry nogami trzyma jak prosty.
- **Dwa punkty podparcia prawie nigdy nie mają pełnej równowagi,** bo model pomija skręt dłoni i stopy. Stąd tolerancja 0,08.
