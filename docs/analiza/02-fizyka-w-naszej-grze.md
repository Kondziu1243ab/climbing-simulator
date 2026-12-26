# Fizyka wspinaczki w naszej grze

Projekt oparty na [researchu o Cairn](01-cairn-fizyka-wspinaczki.md) i [biomechanice](03-biomechanika.md).
To **nasze** decyzje i hipotezy, nie opis kodu Cairn. Liczby są punktem startu do strojenia na padzie.
**Jak działa dzisiejszy kod** i co się w nim psuło, opisuje [dokumentacja techniczna](../development/physics/README.md).

**Ustalone z właścicielem projektu (2026-12-21):**

- Gracze **nie mogą sobie przeszkadzać**. Każdy ma swoją ściankę i swój ekran, a ścianki są symetryczne.
- Postać będzie **realistyczna**.
- Zaczynamy od **plansz z chwytami i szkieletu postaci**, żeby skupić się na fizyce ([dokument 04](04-plansze-testowe-i-szkielet.md)).
- **Grafika na samym końcu.** Unity instalujemy po zakończeniu researchu.
- Po odpadnięciu gracza **zatrzymuje lina**. Magnezja: na start 3 użycia, szczegóły później.
- Długością ścianki i liczbą rund na razie się nie zajmujemy.

## 1. Co zmienia wyścig

Cairn nagradza powolność, a my robimy pojedynek dwóch osób na dwóch identycznych ściankach. Dlatego:

- **Fizyka jest ta sama, tempo inne.** Szybki ruch ma być możliwy, ale droższy. Napięcie wyścigu to wybór:
  ryzykuję teraz czy strzepuję rękę.
- **Upadek kosztuje czas, a nie kończy gry.** Zasada „zawsze da się wrócić" z Cairn jest tu jeszcze ważniejsza.
- **Równe szanse.** Obie ścianki to ten sam prefab ustawiony dwa razy, a obaj gracze mają te same parametry i ten sam krok fizyki.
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

**Ryzyko tej decyzji:** New Heights zaczął od IK i porzucił je, bo postać „lewitowała" i nie miała ciężaru
([dokument 01](01-cairn-fizyka-wspinaczki.md), sekcja 10). Ciężar musi więc wynikać z rachunku sił: biodra opadają pod
obciążeniem, ciało kołysze się przy małym zapasie, a przeniesienie ciężaru trwa. Jeśli po planszy P1 dalej nie
będzie go czuć, wracamy do wyboru architektury, zanim powstanie reszta.

```
FixedUpdate, osobno dla każdego gracza
  1. Wejście       gałka → prędkość celu wybranej kończyny
  2. Chwyty        kandydaci w promieniu celu → najlepszy
  3. Mózg 1: poza  biodra → tułów → IK czterech kończyn
  4. Mózg 2: siły  kontakty + środek ciężkości + przyspieszenie → siły, residual
  5. Zmęczenie     siły → energia kończyn → drżenie, zapas łaski
  6. Stan          Trzyma → Drży → Puszcza → Spada
LateUpdate: palce, drżenie, głowa, dźwięk, wibracje (tylko odczyt stanu)
```

Mózgi 2 i zmęczenie piszemy jako **czysty C# bez `MonoBehaviour`**. Da się je wtedy testować w EditMode, bez sceny.

## 3. Mózg 1: poza

1. **Cel kończyny** sunie po powierzchni ściany z prędkością z gałki, ograniczony do zasięgu.
2. **Biodra** dobieramy tak, by minimalizować `Σ (load/cap)² + 20·residual`, czyli wprost wynik mózgu 2, z poprawkami na wygodę (niżej).
   Warunek twardy: każda trzymająca kończyna sięga swojego chwytu, a ruszająca się sięga celu.
   Jak szuka tego kod i na co uważać: [poza i ruch](../development/physics/poza-i-ruch.md).
3. **Kończyny:** analityczne IK dwóch kości, z podpowiedzią kierunku dla łokcia i kolana oraz limitami stawów.
   W Unity robi to `TwoBoneIKConstraint` z Animation Rigging albo własne kilkadziesiąt linii.
4. **Wygładzanie** sprężyną krytycznie tłumioną. Dłoń gracza reaguje **natychmiast**, dogania ją tylko reszta ciała.

5. **Domieszka animacji** (później): oddech, napięcie i drobne ruchy nałożone na pozę z IK, jak w Cairn. Nie zmieniają
   pozycji dłoni i stóp na chwytach ani wyniku solvera.

Każdy ruch ma trzy fazy, jak u prawdziwych wspinaczy: **przesuń ciężar → przełóż kończynę → ustabilizuj się**.

Najpierw rusza się sama kończyna. Gdy cel jest za daleko, idą biodra, potem prostują się nogi, a na końcu ruch staje.
Automatyczne odrywanie stopy zostawiamy na później, bo w wyścigu łatwo odebrać je jako błąd gry.

**Ciało idzie do chwytu, nie do celownika.** Magnes obejmuje 12 cm wokół celownika, więc gracz może puścić gałkę trochę przed chwytem i też złapie.

**Limity stawów:** łokieć zgina się najmocniej do ok. 35°, kolano do ok. 30° (kąt wewnętrzny) i żadne z nich nie wchodzi w ścianę ani w tułów.
Gdy chwyt jest bardzo blisko, odwraca się nadgarstek albo pięta. Chwytu nie blokujemy, bo to psuło ruch.

### Wygoda, czyli czemu ciało nie kuca i nie wisi na zgiętych rękach

Same siły nie wystarczą: na dobrych chwytach dziesiątki pozycji kosztują prawie tyle samo i ciało stawało w głębokim kucaku tuż przy ścianie.
Dlatego do kosztu bioder dochodzą małe dodatki: za zgięte nogi, za zgiętą rękę z całym ciężarem, za brak miejsca na łokieć i za pozycję, z której nie da
się ruszyć którejś kończyny. **Wygoda znika na trudnych chwytach,** bo tam liczy się samo utrzymanie. Wagi są nasze, nie z Cairn, i opisuje je
[poza i ruch](../development/physics/poza-i-ruch.md#gdzie-mają-być-biodra).

### Ciężar ciała, czyli co chroni przed lewitacją

**Każdy ruch ciała płacą chwyty.** Przyspieszenie bioder trafia do solvera jako `a/g`, a czego chwyty nie dadzą, o to ciało opada. Po oderwaniu
kończyny pozostałe przejmują jej siłę przez ok. 0,12 s. Obciążone ciało rusza się wolniej i wisi niżej, a bez zapasu równowagi się buja.
Tolerancja jest jedna dla ruchu i upadku: brak równowagi do 0,08 BW nie zużywa zapasu łaski i nie ściąga ciała ze ściany.

Pilnuje tego **miara lewitacji**, czyli siła, która porusza ciałem, a nie pochodzi z chwytów (RMS poniżej 0,05 BW).
Szczegóły: [jak ciało tam idzie](../development/physics/poza-i-ruch.md#jak-ciało-tam-idzie).

### Zgodność z Cairn (rewizja etapu 1, 2026-12-22)

| Cairn ([dokument 01](01-cairn-fizyka-wspinaczki.md)) | U nas |
|---|---|
| Najpierw kończyna, ciało dopiero przy końcu zasięgu | Tak: po 0,2 s dłoń przeszła 30 cm, biodra 1 cm |
| Ruch idzie łańcuchem od dłoni do bioder i nóg | Tak |
| Siły zależą od orientacji chwytu i kierunku pchania | Tak, te same wyniki co w Pythonie |
| Szybka reakcja na przycisk kosztem realizmu | Tak: dłoń rusza w tym samym kroku fizyki |
| Wysoko postawiona noga wydłuża zasięg ręki | Tak: plansza P9 |
| Biodra obracają się przy dalekim sięgu | Tak, razem z barkami, do 10°. Osobno całe ciało obraca się, gdy brakuje równowagi (do 60°) |
| Zbyt daleki sięg odrywa stopę | **Nie**, świadomie (wyżej) |
| Automatyczny wybór kończyny | **Nie**, to drugi tryb (sekcja 6) |
| Animacje domieszane do ruchu, palce, oddech | **Nie**, etap 5 |

## 4. Mózg 2: siły i stabilność

Model działa i jest przetestowany: [`modele/effort_solver.py`](modele/effort_solver.py).

Każdy chwyt opisują trzy liczby: kierunek `g`, w którym „oddaje" siłę, tarcie `μ` i maksymalna siła `cap`
(w ciężarach ciała, BW). Solver szuka rozkładu, który najmniej wykorzystuje chwyty:

```
min   Σ (|f_i| / cap_i)²
przy  Σ f_i = góra + a/g              ciężar podparty, a = przyspieszenie ciała
      Σ (p_i − com) × f_i = 0         ciało się nie obraca
      f_i w stożku (g_i, μ_i),  |f_i| ≤ cap_i
cap_i = cap_chwytu · jakość_i · siła_zmęczonej_kończyny_i
```

**Jakość chwytu** (od 0,35 do 1) mówi, czy ciało jest ustawione tak, jak chwyt „lubi". Liczymy kąt, o jaki oś
kończyny (dla ręki bark → dłoń, dla nogi stopa → biodro) wystaje poza stożek tarcia chwytu:
`jakość = 0,35 + 0,65 · max(0, cos(kąt))`. To odpowiednik „Grip 0–1" z podglądu Cairn. Bez tego chwyt
odwrócony do góry nogami trzyma jak prosty.

**Stopa na chwycie po ręce** ma własną siłę i kierunek odchylony od ściany (`|z|` zamiast `z`). Palce hakują się za krawędź, a but stoi na chwycie
i opiera się czubkiem o ścianę. Liczby: [`modele/chwyty.py`](modele/chwyty.py).

| Miara | Znaczenie | Skutek w grze |
|---|---|---|
| `load_i / cap_i` | Jak blisko granicy jest chwyt **teraz** | Drżenie, zużycie energii |
| kąt siły / kąt tarcia | Jak blisko poślizgu jest kończyna | Tylko obraz: stopa zjeżdża z chwytu, gdy przez nią drżą ręce |
| `residual` | Ile równowagi brakuje | Kończy się zapas łaski, potem upadek |
| `wobble` | Najgorszy residual przy pchnięciu 0,1 BW | Brak zapasu, ciało się kołysze |

Wyniki (siły w BW; LH = lewa ręka, RF = prawa stopa itd.):

| Pozycja | LH | RH | LF | RF | residual | wobble |
|---|---|---|---|---|---|---|
| 4 dobre chwyty | 0,17 | 0,17 | 0,35 | 0,35 | 0 | 0 |
| Biodra odsunięte na 0,5 m | 0,21 | 0,21 | 0,38 | 0,38 | 0 | 0 |
| Oderwana prawa stopa | 0,27 | 0,25 | 0,55 | – | 0 | 0 |
| 4 dobre chwyty, przewieszenie 30° | 0,25 | 0,25 | 0,30 | 0,30 | 0 | 0 |
| Zwis na dobrych chwytach | 0,50 | 0,50 | – | – | 0 | 0,06 |
| Zwis na za słabych chwytach (siła 0,45) | 0,45 | 0,45 | – | – | **0,10** | 0,12 |
| LH + LF, pion | 0,36 | – | 0,72 | – | 0,01 | 0,03 |
| LH + LF, przewieszenie 30° | 0,50 | – | 0,61 | – | **0,12** | 0,14 |
| LH + RF, przewieszenie 30° | 0,49 | – | – | 0,60 | 0,08 | 0,11 |

Co z tego wynika:

- Zasady z Cairn wychodzą same: nogi niosą większość, a odsunięte biodra i przewieszenie męczą ręce.
  Porównanie z pomiarami prawdziwych wspinaczy jest w [dokumencie 03](03-biomechanika.md), sekcja 1.
- **Nie premiować na sztywno układu po przekątnej.** W pionie ta sama strona ciała jest prawie neutralna.
  „Drzwi od stodoły" rosną z przewieszeniem, a przesunięcie bioder je zamyka.
- Dwa punkty podparcia rzadko mają pełną równowagę, bo model pomija skręt dłoni i stopy na chwycie.
  Potrzebna jest tolerancja (na start `residual` ≤ 0,08), inaczej gra ukarze każdy szybki ruch.
- Trzy dobre punkty wystarczają. Naturalny rytm to jedna kończyna w ruchu, trzy trzymają. Od 2026-12-24 to zasada: następna czeka, aż poprzednia złapie
  (decyzja właściciela, [C4](../concerns/2026-12-22-zagadki-czemu-pozycja-jest-zla.md)).

**W kodzie** solver startuje z rozwiązania z poprzedniej klatki, więc cały krok trwa średnio 0,59 ms w edytorze. Pułapki tego startu opisują
[siły i równowaga](../development/physics/sily-i-rownowaga.md#pułapki).

**Liczby wszystkich chwytów** (`g`, `μ`, `cap` i skąd są) stoją w jednej tabeli: [katalog chwytów](../development/chwyty/README.md#wszystkie-chwyty).

**Chwytów nie skalujemy w scenie.** Większy lub mniejszy chwyt to osobny prefab z własnymi danymi. W Cairn skalowanie
skał psuło chwyty.

Obrót chwytu na ścianie obraca też `g`, więc ten sam kształt przykręcony bokiem jest trudniejszy bez dodatkowych reguł.

## 5. Zmęczenie, tempo i odpadnięcie

Każda kończyna ma energię `E` od 0 do 1. Wzór opiera się na **sile krytycznej** zmierzonej u wspinaczy
([dokument 03](03-biomechanika.md), sekcja 3), a testy są w [`modele/fatigue_model.py`](modele/fatigue_model.py).
Tempo jest nasze, do strojenia.

```
u  = obciążenie / siła wypoczętego chwytu
     dla nogi: większe z tego i  siła · ramię_kolana / 0,3      ramię = odległość kolana od linii biodro–kostka
CF = 0,35    W = 6 s    REST = 1,4

u > CF:  dE/dt = −(u − CF) / W
u < CF:  dE/dt = +REST · (CF − u) / W
siła_zmęczonej_kończyny = CF + (1 − CF) · E
```

| Obciążenie chwytu | Skutek |
|---|---|
| 90% / 75% / 60% / 50% | poślizg po ok. 2 / 6 / 15 / 31 s |
| poniżej 35% | odpoczynek |
| strzepywanie (Y / △) | z 20% do 80% energii w ok. 7 s |
| spokojne wiszenie na klamach | to samo w ok. 14 s |

- **Siły wracają tak szybko, jak ubywają** (decyzja właściciela, 2026-12-24). U prawdziwych wspinaczy wracają coraz wolniej, ale w grze było to zdecydowanie za wolno.
- **Zgięta noga męczy udo** także na najlepszym stopniu (2026-12-25, [C21](../concerns/2026-12-25-pajak-na-sprincie.md#c21-zgięte-nogi-nie-męczą)). Prosta odpoczywa.
- **Zgięta noga niesie najwyżej tyle, ile uniesie udo,** a zmęczone udo unosi mniej. Resztę przejmują ręce ([dokument 06](06-technika-wspinania.md)). To cały „system kar" za złą technikę: gra nie rozpoznaje stylu i niczego nie zabrania.
- Zmęczona ręka jest słabsza, ale nie bezsilna. Solver sam przerzuca ciężar na wypoczęte kończyny.
- **Odpadnięcie ma jedną przyczynę: brak równowagi.** Zmęczenie, zły chwyt i zła pozycja działają tylko przez `cap`.
  Nie dopisujemy osobnych progów puszczania.
- **Zapas łaski** 0,8 s ubywa, gdy `residual` > 0,08 (tym szybciej, im więcej brakuje, ale najwyżej 1,5 raza), i wraca 4 razy wolniej.
  Po wyczerpaniu puszcza najbardziej obciążona kończyna (tylko jeśli naprawdę jest na granicy, od 90% siły), a po 0,3 s bez równowagi spada cała postać.
  Jak to działa w kodzie i skąd się bierze podany powód: [upadek](../development/physics/upadek.md).
- Drżenie = `smoothstep(0,6; 1,0; load/cap)`. Sygnał bez opóźnienia w obie strony, bo w Cairn opóźnienie myliło graczy.
  Obraz pokazuje go do kwadratu: na progu ledwie, przy granicy wyraźnie (łokieć 6 mm).
  Wszystkie sygnały liczy `ClimberFeedback`, a co znaczą dla gracza, opisuje [plan 2.7](../plans/etap-2/2.7-widac-czemu-pozycja-jest-zla.md).

**Tempo.** W wyścigu każdy będzie próbował spamować ruchy. Cairn też z tym walczył. U nas pilnują tego:

1. **Bezwładność:** szybkie przesunięcie ciała dodaje siłę `a/g`, którą muszą dać chwyty.
2. **Świeży chwyt** zaczyna od 40% siły i dochodzi do 100% w 0,3 s.
3. **Zapas łaski wraca powoli**, więc nie da się przebiec przez serię złych pozycji.

Razem dają złoty środek tempa zależny od trudności: na klamach opłaca się pędzić, na krawądkach w przewieszeniu
zbyt szybki ruch zrywa z trasy, a zbyt wolny wyczerpuje ręce.
W pionie pośpiech kosztuje tylko na trudnych odcinkach, na przykład ręka za ręką nad gładką ścianą
([pomiary](../plans/etap-3/3.4-tempo-i-zapas-laski.md#wynik-2026-12-24)).

4. **Skok kosztuje siły rąk:** 40% energii za 1 m. Bez tej ceny kto skacze zawsze, byłby o jedną trzecią szybszy od reszty. Z nią spada albo nic nie zyskuje
   ([dokument 05](05-skok.md), [pomiary](../development/physics/skok.md#cena)).

Gdyby na krótkiej ściance brakowało napięcia, Cairn w DLC dodał wspólny limit energii na całą wspinaczkę. Trzymamy to w odwodzie.

## 6. Sterowanie na padzie

| Wejście | Działanie |
|---|---|
| LT / RT | Lewa / prawa ręka |
| LB / RB | Lewa / prawa noga |
| Lewa gałka z przyciskiem | Ruch wybranej kończyny |
| Lewa gałka bez przycisku | Przesunięcie bioder (propozycja, patrz niżej) |
| Puszczenie przycisku | Chwyt (gdy nic nie ma w zasięgu, kończyna wraca, a wolna dalej zwisa) |
| A / ✕ przytrzymane, z gałką | Przysiad i celowanie skokiem. Puszczenie = skok ([dokument 05](05-skok.md)) |
| Y / △ | Strzepnięcie |
| Prawa gałka | Spojrzenie w górę trasy |

To układ „przytrzymaj, przesuń, puść", który doświadczeni gracze Cairn ustawiali sobie sami. W wyścigu jest
szybszy niż osobny wybór i zatwierdzenie. **Drugi tryb** do porównania na testach to klasyka z Cairn: automatyczny
wybór, gałka i A / ✕. Automat wybiera kończynę, która niesie mało i jest źle ustawiona, tylko jeśli
po jej oderwaniu `residual` zostaje w tolerancji.

**Biodra pod gałką** to nasz pomysł na coś, czego Cairn nie ma, a o co prosili go prawdziwi wspinacze. Studio
bało się, że będzie za trudno. U nas gałka bez przycisku jest wolna, a biodra i tak ustawiają się same, więc gracz
początkujący może tego nie używać. Gałka tylko odchyla biodra od pozycji wybranej przez mózg 1, najwyżej o ok. 20 cm.
Pomiar na P10: automat sam zamyka „drzwi od stodoły" w ok. 0,6 s, a gałka głównie przeszkadza. Bez automatu gałka działa, ale spada się
na 6 z 10 plansz, więc automat zostaje ([plan 2.5](../plans/etap-2/2.5-p10-drzwi-od-stodoly.md)).

Dobry chwyt daje od razu dźwięk, krótką wibrację i błysk. Gracze Cairn skarżyli się, że ciało zasłania chwyt,
więc następny i zagrożony chwyt mają u nas obrys widoczny przez ciało.

Niezależnie od trybu: przypisanie do **części ciała**, nigdy do położenia na ekranie. Celowanie ma magnes
(najlepszy chwyt w promieniu ok. 12 cm od celu albo od samej dłoni, bo przy dalekim sięgu cel ją wyprzedza), bo dokładność co do piksela Cairn uznał za niesprawiedliwą.

## 7. Podzielony ekran w Unity

- Input System: `PlayerInputManager` tworzy gracza na każdy pad i dzieli ekran, jeśli prefab gracza ma
  ustawioną kamerę w `PlayerInput` ([dokumentacja](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.14/manual/PlayerInputManager.html)).
- Cinemachine: bez rozdzielenia **kanałów** obie kamery pokażą to samo. Każdy gracz dostaje własny kanał kamery
  i maskę w `CinemachineBrain` ([dokumentacja](https://docs.unity3d.com/Packages/com.unity.cinemachine@3.1/manual/CinemachineMultipleCameras.html)).
- Podział pionowy (lewo / prawo) pasuje do wspinania w górę. Wspólny pasek wysokości pokazuje, kto prowadzi.
- Unity obsługuje jeden aktywny `AudioListener`, więc oddechy obu graczy trzeba rozdzielić w panoramie samemu.
- Wibracje ustawiamy na konkretnym padzie danego gracza.

## 8. Upadek (lina i ragdoll)

Gracza zatrzymuje lina 1–2 m niżej, a po 2,5 s postać wraca na ostatnie dobre chwyty. Jak to działa: [upadek](../development/physics/upadek.md#lina).

Zalecenia z [dokumentacji Unity 6.6](https://docs.unity.com/en-us/engine/6000.6/manual/physics-section/physics-overview/ragdoll/ragdoll-stability):
wyłączyć *Enable Preprocessing*, włączyć projekcję na jointach, dać 10–20 iteracji solvera przy drganiach,
unikać limitów kątowych mniejszych niż 5–15° i różnic mas rzędu 10:1. Kinematycznych ciał połączonych
jointami nie przesuwać przez `Transform`.

## 9. Kolejność prac

Etapy, warunki ukończenia i aktualny stan są w [roadmapie](../ROADMAP.md).

## 10. Otwarte pytania

1. **Czy zostawiamy przesuwanie bioder gałką?** Symulacja nie pokazała korzyści. Rozstrzygną testy na padzie.

Odłożone: długość ścianki, liczba rund, szczegóły magnezji.
