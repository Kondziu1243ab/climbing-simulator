# Fizyka wspinaczki w naszej grze

Projekt oparty na [researchu o Cairn](01-cairn-fizyka-wspinaczki.md) i [biomechanice](03-biomechanika.md).
To **nasze** decyzje i hipotezy, nie opis kodu Cairn. Liczby są punktem startu do strojenia na padzie.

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
   Szukanie po 6 kierunkach z malejącym krokiem (16 → 2 cm) wystarcza we wszystkich planszach testowych.
   W C# szukanie rusza z bieżącej pozycji bioder i zmienia ją tylko przy wyraźnej poprawie, żeby ciało nie skakało.
   C# próbuje też kroku 25 cm, a na czterech chwytach 50 cm: bez tego biodra zostawały nisko pod podchwytem, choć pół metra wyżej było dużo lżej.
   Próby potrzebują ok. 80 kroków solvera. Przy 30 niedokładność udaje brak równowagi i biodra stają w złym miejscu.
   Wszystkie próby startują z tych samych sił (z sił planu). Gdy startowały jedna z drugiej, dwa miejsca na zmianę wychodziły najlepsze.
3. **Kończyny:** analityczne IK dwóch kości, z podpowiedzią kierunku dla łokcia i kolana oraz limitami stawów.
   W Unity robi to `TwoBoneIKConstraint` z Animation Rigging albo własne kilkadziesiąt linii.
4. **Wygładzanie** sprężyną krytycznie tłumioną. Dłoń gracza reaguje **natychmiast**, dogania ją tylko reszta ciała.

5. **Domieszka animacji** (później): oddech, napięcie i drobne ruchy nałożone na pozę z IK, jak w Cairn. Nie zmieniają
   pozycji dłoni i stóp na chwytach ani wyniku solvera.

Każdy ruch ma trzy fazy, jak u prawdziwych wspinaczy: **przesuń ciężar → przełóż kończynę → ustabilizuj się**.

Najpierw rusza się sama kończyna. Gdy cel jest za daleko, idą biodra, potem prostują się nogi, a na końcu ruch staje.
Automatyczne odrywanie stopy zostawiamy na później, bo w wyścigu łatwo odebrać je jako błąd gry.

**Ciało idzie do chwytu, nie do celownika.** Magnes obejmuje 12 cm wokół celownika, więc gracz może puścić gałkę kilka centymetrów przed
chwytem. Dopóki chwyt jest pod celownikiem, to on jest celem ciała. Inaczej ciało stawało 2–3 cm za wcześnie i delikatny gracz utykał.
Gdy celownik wyprzedzi chwyt, gracz chce iść dalej i ciało idzie za nim.
Ciało nie odchodzi też od chwytu, który kończyna właśnie łapie.

**Limity stawów:** łokieć zgina się najmocniej do ok. 35°, kolano do ok. 30° (kąt wewnętrzny) i żadne z nich nie wchodzi w ścianę.
Gdy chwyt jest bardzo blisko, odwraca się nadgarstek albo pięta. Chwytu nie blokujemy, bo to psuło ruch.
Stopa podnoszona obok biodra omija je z boku, bo żadna noga nie złoży się do zera.
Łokieć i przedramię omijają głowę i tułów (16 cm od jego osi), gdy dłoń trzyma chwyt po drugiej stronie ciała.
**Łokieć i kolano pamiętają, gdzie były.** Szukają najlepszego kierunku w pobliżu poprzedniego, a nie od nowa w całym kole, bo wtedy dwa równie
dobre kierunki wygrywały na zmianę i łokieć przeskakiwał o 40–50 cm. To tylko wygląd, siły liczymy bez tego.

### Wygoda, czyli czemu ciało nie kuca i nie wisi na zgiętych rękach

Same siły nie wystarczą: na dobrych chwytach dziesiątki pozycji kosztują prawie tyle samo i ciało stawało w głębokim kucaku tuż przy ścianie.
Dlatego do kosztu bioder dochodzą małe dodatki. Wszystkie wagi są w `ClimberTuning` i są **nasze**, nie z Cairn.

| Dodatek | Co robi |
|---|---|
| zgięta noga: `load² · (prosta² − odległość²)` | postać stoi na prostych nogach, bo mięśnie zgiętej nogi trzymają więcej |
| zgięta ręka, tak samo, ale dopiero blisko granicy | ręka z całym ciężarem się prostuje |
| miejsce między barkiem a dłonią (36 cm) i między biodrami a ścianą (30 cm) | łokieć ma gdzie się zgiąć |
| gotowość: ile równowagi zabraknie po puszczeniu każdej kończyny | ciało stoi tam, skąd da się ruszyć dowolną |

**Gotowość liczymy już wtedy, gdy kończyna dochodzi do chwytu,** jakby go trzymała. Gracz bez przerw prawie nigdy nie stoi na czterech chwytach
i bez tego tracił równowagę przy wejściu na chwyty boczne.

**Wygoda znika na trudnych chwytach.** Od 40% granicy chwytu maleje, a przy 100% nie liczy się wcale. Liczy się wtedy samo utrzymanie i wysokość bioder.
Odległość w bok pomijamy, bo inaczej postać robiła krok w bok, żeby wyprostować nogi, i stała obok swoich stopni.

### Ciężar ciała, czyli co chroni przed lewitacją

1. **Każdy ruch ciała płacą chwyty.** Przyspieszenie bioder trafia do solvera jako `a/g`. Czego chwyty nie dadzą, o to
   ciało nie przyspieszy, tylko opada.
2. **Oderwana kończyna zostawia dziurę.** Pozostałe przejmują jej siłę przez ok. 0,12 s i w tym czasie ciało opada.
3. **Obciążone ciało** rusza się wolniej i wisi niżej, a bez zapasu równowagi się buja.
4. **Opadanie nie zabiera zasięgu.** Biodra obniżają się najwyżej o tyle, żeby ruszająca się kończyna dalej sięgała celu.
5. **Ciało przyspiesza łagodnie** (do 3 m/s²). Przy 7 m/s² samo zrywało się ze słabych chwytów.
6. **Pchanie się nie opłaca.** Ruch, który sam zabiera równowagę, ciało robi wolniej: tak, żeby zabrakło jej najwyżej 0,06 BW.
7. **Jedna tolerancja dla ruchu i upadku.** Brak równowagi do 0,08 BW nie zużywa zapasu łaski i nie ściąga ciała ze ściany.
8. **Na trudnych chwytach biodra nie wiszą niżej, niż muszą,** bo jedna ręka by ich potem nie podniosła. Decydują siły
   w spoczynku. Liczone z sił w ruchu sprawiało, że po oderwaniu stopy ciało podjeżdżało o 15 cm zamiast opaść.

**Miara lewitacji:** `|a/g + góra − Σf|`, czyli siła, która porusza ciałem, a nie pochodzi z chwytów. Test pilnuje, żeby na P1
średnio (RMS) była poniżej 0,05 BW. Przed rewizją etapu 1 wynosiła 0,20, po niej 0,02.
Planowanie bioder i ocena stabilności liczą siły w spoczynku. Liczone z przyspieszeniem wprawiały ciało w drgania.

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
| Zwis na małych krawądkach | 0,45 | 0,45 | – | – | **0,10** | 0,12 |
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
- Trzy dobre punkty wystarczają. Naturalny rytm to jedna kończyna w ruchu, trzy trzymają.

**Wydajność:** 200 kroków od zera daje błąd siły do 0,01 BW. W grze startujemy z rozwiązania z poprzedniej
klatki. Cały krok symulacji w C# trwa średnio 0,59 ms w edytorze.
**Pułapka ciepłego startu:** gdy równowagi brakuje, mnożniki `λ` rosną bez końca, a solver jeszcze długo po jej odzyskaniu twierdzi, że jej nie ma.
Dlatego przed ciepłym startem ograniczamy `|λ|` do 0,5. Ciało w równowadze potrzebuje mniej niż 0,25.

**Presety chwytów** (`g` względem ściany: x w prawo, y w górę, z do gracza):

| Typ | Dla | `g` | `μ` | `cap` | Skąd `cap` |
|---|---|---|---|---|---|
| Klama | ręka | (0, 1, −0,5) | 0,9 | 1,0 | szacunek |
| Krawądka 20 mm | ręka | (0, 1, −0,2) | 0,6 | 0,74 | **pomiar** |
| Mała krawądka | ręka | (0, 1, −0,2) | 0,45 | 0,45 | szacunek |
| Oblak | ręka | (0, 0,82, 0,57) | 1,0 | 0,6 | szacunek |
| Boczny | ręka | (±1, 0, −0,3) | 0,6 | 0,7 | szacunek |
| Stopień | stopa | (0, 1, 0,5) | 0,8 | 1,5 | dobrane do rozkładu ręce–nogi |
| Tarcie o ścianę | stopa | (0, 0, 1) | 0,7 | 0,8 | szacunek |

**Chwytów nie skalujemy w scenie.** Większy lub mniejszy chwyt to osobny prefab z własnymi danymi. W Cairn skalowanie
skał psuło chwyty.

Obrót chwytu na ścianie obraca też `g`, więc ten sam kształt przykręcony bokiem jest trudniejszy bez dodatkowych reguł.

## 5. Zmęczenie, tempo i odpadnięcie

Każda kończyna ma energię `E` od 0 do 1. Wzór opiera się na **sile krytycznej** zmierzonej u wspinaczy
([dokument 03](03-biomechanika.md), sekcja 3), a testy są w [`modele/fatigue_model.py`](modele/fatigue_model.py).
Tempo jest nasze, do strojenia.

```
u  = obciążenie / siła wypoczętego chwytu
CF = 0,35    W = 8 s    REST = 3

u > CF:  dE/dt = −(u − CF) / W
u < CF:  dE/dt = +REST · (CF − u) / W · (1 − E)
siła_zmęczonej_kończyny = CF + (1 − CF) · E
```

| Obciążenie chwytu | Skutek |
|---|---|
| 90% / 75% / 60% / 50% | poślizg po ok. 2 / 8 / 20 / 41 s |
| poniżej 35% | odpoczynek |
| strzepywanie (Y / △) | z 20% do 80% energii w ok. 11 s |
| spokojne wiszenie na klamach | to samo w ok. 21 s |

- Zmęczona ręka jest słabsza, ale nie bezsilna. Solver sam przerzuca ciężar na wypoczęte kończyny.
- **Odpadnięcie ma jedną przyczynę: brak równowagi.** Zmęczenie, zły chwyt i zła pozycja działają tylko przez `cap`.
  Nie dopisujemy osobnych progów puszczania.
- **Zapas łaski** 0,8 s ubywa, gdy `residual` > 0,08 (tym szybciej, im więcej brakuje), i wraca 4 razy wolniej.
  Po wyczerpaniu puszcza najbardziej obciążona kończyna, a jeśli to nie pomoże, spada cała postać.
- Drżenie = `smoothstep(0,6; 1,0; load/cap)`. Sygnał bez opóźnienia w obie strony, bo w Cairn opóźnienie myliło graczy.
  Obraz pokazuje go do kwadratu: na progu ledwie, przy granicy wyraźnie (łokieć 6 mm).
  Wszystkie sygnały liczy `ClimberFeedback`, a co znaczą dla gracza, opisuje [plan 2.7](../plans/etap-2/2.7-widac-czemu-pozycja-jest-zla.md).

**Tempo.** W wyścigu każdy będzie próbował spamować ruchy. Cairn też z tym walczył. U nas pilnują tego:

1. **Bezwładność:** szybkie przesunięcie ciała dodaje siłę `a/g`, którą muszą dać chwyty.
2. **Świeży chwyt** zaczyna od 40% siły i dochodzi do 100% w 0,3 s.
3. **Zapas łaski wraca powoli**, więc nie da się przebiec przez serię złych pozycji.

Razem dają złoty środek tempa zależny od trudności: na klamach opłaca się pędzić, na krawądkach w przewieszeniu
zbyt szybki ruch zrywa z trasy, a zbyt wolny wyczerpuje ręce.

Gdyby na krótkiej ściance brakowało napięcia, Cairn w DLC dodał wspólny limit energii na całą wspinaczkę. Trzymamy to w odwodzie.

## 6. Sterowanie na padzie

| Wejście | Działanie |
|---|---|
| LT / RT | Lewa / prawa ręka |
| LB / RB | Lewa / prawa noga |
| Lewa gałka z przyciskiem | Ruch wybranej kończyny |
| Lewa gałka bez przycisku | Przesunięcie bioder (propozycja, patrz niżej) |
| Puszczenie przycisku | Chwyt (gdy nic nie ma w zasięgu, kończyna wraca, a wolna dalej zwisa) |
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

Gracza zatrzymuje lina. Wartości startowe, do strojenia: zatrzymanie 1–2 m niżej i powrót na ścianę po ok. 2 s.

Zalecenia z [dokumentacji Unity 6.6](https://docs.unity.com/en-us/engine/6000.6/manual/physics-section/physics-overview/ragdoll/ragdoll-stability):
wyłączyć *Enable Preprocessing*, włączyć projekcję na jointach, dać 10–20 iteracji solvera przy drganiach,
unikać limitów kątowych mniejszych niż 5–15° i różnic mas rzędu 10:1. Kinematycznych ciał połączonych
jointami nie przesuwać przez `Transform`.

## 9. Kolejność prac

Etapy, warunki ukończenia i aktualny stan są w [roadmapie](../ROADMAP.md).

## 10. Otwarte pytania

1. **Czy zostawiamy przesuwanie bioder gałką?** Symulacja nie pokazała korzyści. Rozstrzygną testy na padzie.

Odłożone: długość ścianki, liczba rund, szczegóły magnezji.
