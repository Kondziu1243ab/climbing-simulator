# Fizyka wspinaczki w naszej grze

Propozycja oparta na [researchu o Cairn](01-cairn-fizyka-wspinaczki.md). To **nasze** decyzje i hipotezy, nie
opis kodu Cairn. Liczby są punktem startu do strojenia na padzie.

## 1. Co zmienia wyścig

Cairn nagradza powolność, a my robimy pojedynek dwóch osób na dwóch identycznych ściankach. Dlatego:

- **Fizyka jest ta sama, tempo inne.** Szybki ruch ma być możliwy, ale droższy. Napięcie wyścigu to wybór:
  ryzykuję teraz czy strzepuję rękę.
- **Upadek kosztuje czas, a nie kończy gry.** Zasada „zawsze da się wrócić" z Cairn jest tu jeszcze ważniejsza.
- **Równe szanse.** Obie ścianki to ten sam prefab, a obaj gracze mają te same parametry i ten sam krok fizyki.
- **Bez przetrwania.** Jedzenie, plecak, haki i pogoda odpadają. Magnezja może zostać jako zasób taktyczny.

## 2. Architektura

**Decyzja: wspinaczka jest kinematyczna (IK + solver sił), a ragdoll włącza się dopiero przy upadku.**

| | IK + solver (wybrane) | Aktywny ragdoll na jointach |
|---|---|---|
| Zgodność z opisem Cairn | Tak | Nie ma na to dowodów |
| Precyzja dłoni | Dokładna | Dłoń goni cel, drży |
| Powtarzalność, równe szanse | Wysoka | Zależy od solvera PhysX |
| Strojenie | Jawne wzory i parametry | Dziesiątki sprężyn wpływających na siebie |
| Bezwładność, komizm | Trzeba dodać | Za darmo |

```
FixedUpdate, osobno dla każdego gracza
  1. Wejście       gałka → prędkość celu wybranej kończyny
  2. Chwyty        kandydaci w promieniu celu → najlepszy
  3. Mózg 1: poza  biodra → tułów → IK czterech kończyn
  4. Mózg 2: siły  kontakty + środek ciężkości → siły, residual, wobble
  5. Zmęczenie     siły → energia kończyn → drżenie
  6. Stan          Trzyma → Drży → Puszcza → Spada
LateUpdate: palce, drżenie, głowa, dźwięk, wibracje (tylko odczyt stanu)
```

Mózgi 2 i zmęczenie piszemy jako **czysty C# bez `MonoBehaviour`**. Da się je wtedy testować w EditMode, bez sceny.

## 3. Mózg 1: poza

1. **Cel kończyny** sunie po powierzchni ściany z prędkością z gałki, ograniczony do zasięgu.
2. **Biodra** dobieramy tak, by minimalizować koszt:
   `wyciągnięcie kończyn + odległość od ściany + wysiłek + zmiana od poprzedniej klatki`.
   Warunek twardy: każda trzymająca kończyna sięga swojego chwytu.
   Na start wystarczy próbkowanie kilkunastu punktów wokół obecnej pozycji.
3. **Kończyny:** analityczne IK dwóch kości, z podpowiedzią kierunku dla łokcia i kolana oraz limitami stawów.
   W Unity robi to `TwoBoneIKConstraint` z Animation Rigging albo własne kilkadziesiąt linii.
4. **Wygładzanie** sprężyną krytycznie tłumioną. Dłoń gracza reaguje **natychmiast**, dogania ją tylko reszta ciała.

Gdy cel jest za daleko, najpierw idą biodra, potem prostują się nogi, a na końcu ruch staje.
Automatyczne odrywanie stopy zostawiamy na później, bo w wyścigu łatwo odebrać je jako błąd gry.

## 4. Mózg 2: siły i stabilność

Model działa i jest przetestowany: [`modele/effort_solver.py`](modele/effort_solver.py).

Każdy chwyt opisują trzy liczby: kierunek `g`, w którym „oddaje" siłę, tarcie `μ` i maksymalna siła `cap`
(w ciężarach ciała, BW). Solver szuka najtańszego rozkładu sił:

```
min   Σ |f_i|² / s_i²                 s = siła kończyny: ręka 1,0, noga 2,5
przy  Σ f_i = (0, 1, 0)               ciężar podparty
      Σ (p_i − com) × f_i = 0         ciało się nie obraca
      f_i w stożku (g_i, μ_i),  |f_i| ≤ cap_i
```

| Miara | Znaczenie | Skutek w grze |
|---|---|---|
| `load_i / cap_i` | Jak blisko granicy jest chwyt | Drżenie, zużycie energii |
| `residual` | Ile równowagi brakuje już teraz | Pozycja nie do utrzymania, kończyny puszczają |
| `wobble` | Najgorszy residual przy pchnięciu 0,1 BW | Brak zapasu, ciało się kołysze |

Wyniki (siły w BW; LH = lewa ręka, RF = prawa stopa itd.):

| Pozycja | LH | RH | LF | RF | residual | wobble |
|---|---|---|---|---|---|---|
| 4 dobre chwyty | 0,10 | 0,10 | 0,44 | 0,44 | 0 | 0 |
| Biodra odsunięte na 0,5 m | 0,16 | 0,16 | 0,46 | 0,46 | 0 | 0 |
| Oderwana prawa stopa | 0,18 | 0,14 | 0,77 | – | 0 | 0 |
| 4 dobre chwyty, przewieszenie 30° | 0,23 | 0,23 | 0,35 | 0,35 | 0 | 0 |
| Zwis na dobrych chwytach | 0,50 | 0,50 | – | – | 0 | 0,06 |
| Zwis na krawądkach | 0,45 | 0,45 | – | – | **0,10** | 0,12 |
| LH + LF, pion | 0,23 | – | 0,89 | – | 0,01 | 0,03 |
| LH + LF, przewieszenie 30° | 0,46 | – | 0,70 | – | **0,12** | 0,14 |
| LH + RF, przewieszenie 30° | 0,44 | – | – | 0,71 | 0,08 | 0,11 |

Co z tego wynika:

- Zasady z Cairn wychodzą same: nogi niosą większość, a odsunięte biodra i przewieszenie męczą ręce.
- **Nie premiować na sztywno układu po przekątnej.** W pionie ta sama strona ciała jest prawie neutralna.
  „Drzwi od stodoły" rosną z przewieszeniem i dopiero przy 30° są gorsze od przekątnej.
- Dwa punkty podparcia nigdy nie mają pełnej równowagi, bo model pomija skręt dłoni i stopy na chwycie.
  Potrzebna jest tolerancja (na start `residual` ≤ 0,08), inaczej gra ukarze każdy szybki ruch.
- Trzy dobre punkty wystarczają. Naturalny rytm to jedna kończyna w ruchu, trzy trzymają.

**Wydajność:** 500 kroków od zera daje wynik nieodróżnialny od dokładnego; przy 200 błąd siły sięga 0,08 BW.
W grze startujemy z rozwiązania z poprzedniej klatki, więc powinno wystarczyć mniej. To trzeba zmierzyć w C#.

**Presety chwytów** (`g` względem ściany: x w prawo, y w górę, z do gracza). Pierwsze cztery są w modelu,
pozostałe dwa to propozycje bez testu:

| Typ | Dla | `g` | `μ` | `cap` |
|---|---|---|---|---|
| Klama | ręka | (0, 1, −0,5) | 0,9 | 1,2 |
| Krawądka | ręka | (0, 1, −0,2) | 0,45 | 0,45 |
| Stopień | stopa | (0, 1, 0,5) | 0,8 | 2,0 |
| Tarcie o ścianę | stopa | (0, 0, 1) | 0,7 | 1,0 |
| Oblak | ręka | (0, 0,6, 0,8) | 0,8 | 0,6 |
| Boczny | ręka | (±1, 0, −0,3) | 0,6 | 0,7 |

Obrót chwytu na ścianie obraca też `g`. Ten sam kształt przykręcony bokiem jest więc trudniejszy bez dodatkowych reguł.

## 5. Zmęczenie

Każda kończyna ma energię `E` od 0 do 1. Hipoteza startowa, **jeszcze nietestowana**:

```
u     = load / (cap · (0,5 + 0,5·E))           zmęczona ręka ma słabszy chwyt
dE/dt = −k_drain · max(0, u − 0,3)²  + k_rest · (1 − E)   gdy u < 0,3
```

- Poniżej 30% obciążenia kończyna odpoczywa, więc dobra pozycja sama leczy.
- Drżenie = `smoothstep(0,6; 1,0; u)`. Gracz widzi problem **przed** puszczeniem.
- Puszczenie: `u > 1` albo `residual` ponad tolerancją przez ok. 0,8 s. Pierwsza puszcza najbardziej obciążona kończyna.
- Strzepnięcie (Y / △) szybko oddaje energię, ale ręka nie trzyma, więc pozostałe trzy muszą wystarczyć.
- Cel strojenia: trasa bez odpoczynku kończy się upadkiem w okolicy 70% wysokości, a 1–2 dobre odpoczynki wystarczają.

## 6. Sterowanie na padzie

| Wejście | Działanie |
|---|---|
| LT / RT | Lewa / prawa ręka |
| LB / RB | Lewa / prawa noga |
| Lewa gałka | Ruch wybranej kończyny |
| Puszczenie przycisku | Chwyt (gdy nic nie ma w zasięgu, kończyna wraca) |
| Y / △ | Strzepnięcie |
| Prawa gałka | Spojrzenie w górę trasy |

To układ „przytrzymaj, przesuń, puść", który doświadczeni gracze Cairn ustawiali sobie sami. W wyścigu jest
szybszy niż osobny wybór i zatwierdzenie. **Drugi tryb** do porównania na testach to klasyka z Cairn: automatyczny
wybór, gałka i A / ✕. Automat wybiera kończynę, która niesie mało i jest źle ustawiona, tylko jeśli
po jej oderwaniu `residual` zostaje w tolerancji.

Niezależnie od trybu: przypisanie do **części ciała**, nigdy do położenia na ekranie. Celowanie ma magnes
(najlepszy chwyt w promieniu ok. 12 cm), bo dokładność co do piksela Cairn uznał za niesprawiedliwą.

## 7. Podzielony ekran w Unity

- Input System: `PlayerInputManager` tworzy gracza na każdy pad i dzieli ekran, jeśli prefab gracza ma
  ustawioną kamerę w `PlayerInput` ([dokumentacja](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.14/manual/PlayerInputManager.html)).
- Cinemachine: bez rozdzielenia **kanałów** obie kamery pokażą to samo. Każdy gracz dostaje własny kanał kamery
  i maskę w `CinemachineBrain` ([dokumentacja](https://docs.unity3d.com/Packages/com.unity.cinemachine@3.1/manual/CinemachineMultipleCameras.html)).
- Podział pionowy (lewo / prawo) pasuje do wspinania w górę. Wspólny pasek wysokości pokazuje, kto prowadzi.
- Unity obsługuje jeden aktywny `AudioListener`, więc oddechy obu graczy trzeba rozdzielić w panoramie samemu.
- Wibracje ustawiamy na konkretnym padzie danego gracza.

## 8. Upadek (ragdoll)

Zalecenia z [dokumentacji Unity 6.6](https://docs.unity.com/en-us/engine/6000.6/manual/physics-section/physics-overview/ragdoll/ragdoll-stability):
wyłączyć *Enable Preprocessing*, włączyć projekcję na jointach, dać 10–20 iteracji solvera przy drganiach,
unikać limitów kątowych mniejszych niż 5–15° i różnic mas rzędu 10:1. Kinematycznych ciał połączonych
jointami nie przesuwać przez `Transform`.

## 9. Kolejność prac

1. **Szare pudełka:** jedna ściana, 15–20 chwytów, postać z kapsuł, jeden pad, mózg 1. *Gotowe, gdy ruszanie kończynami samo w sobie sprawia frajdę.*
2. **Mózg 2:** port solvera na C# z testami na przypadkach z `effort_solver.py`, podgląd sił w Gizmos.
3. **Zmęczenie i upadek:** drżenie, puszczanie, ragdoll, powrót.
4. **Wyścig:** drugi gracz, podział ekranu, start, meta, rewanż.
5. **Odczucia:** dźwięk oddechu, wibracje, palce, siłownia, więcej tras.

## 10. Otwarte pytania

1. **Co się dzieje po upadku?** Propozycja: lina zatrzymuje 1–2 m niżej i wracasz po ok. 2 s. Inaczej: spadasz na materac i zaczynasz od dołu.
2. **Jak długi jest wyścig?** Propozycja: ścianka 12–15 m, runda 1,5–3 min, do dwóch wygranych.
3. **Czy gracze mogą sobie przeszkadzać?** Propozycja: na początek nie, czysty wyścig.
4. **Ile magnezji?** Propozycja: 3 użycia na rundę.
5. **Styl postaci:** realistyczny czy stylizowany? Od tego zależy, ile pracy pójdzie w dłonie i palce.
