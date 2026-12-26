# Poza i ruch ciała

Kod: `HipPlanner` (gdzie mają być biodra), `BodyMotion` (jak tam idą), `SkeletonPose` (stawy). Uzasadnienia: [dokument 02](../../analiza/02-fizyka-w-naszej-grze.md), sekcja 3.

## Gdzie mają być biodra

`HipPlanner.Search` próbuje sześciu kierunków wokół planu i bierze najtańszy. Krok kurczy się od 50 cm do 1,5 cm i wraca do największego.
Krok 50 cm jest tylko dla ciała na czterech chwytach. Bez długich kroków biodra zostawały nisko pod podchwytem, choć pół metra wyżej było dużo lżej.

Koszt miejsca składa się z części:

| Część | Waga w `ClimberTuning` | Po co |
|---|---|---|
| zasięg: każda kończyna sięga, i nie jest za blisko | `reachWeight` 1000 | warunek prawie twardy |
| wysiłek chwytów, suma `use²` | 1 | odciąża słabe chwyty |
| brak równowagi | `residualWeight` 20 | najpierw nie spaść |
| zgięta noga pod obciążeniem | `legEffort` 2 | nogi prostują się i wypychają ciało, także pod ręką w drodze |
| zgięta ręka blisko granicy | `armEffort` 1 | ręka z całym ciężarem się prostuje |
| miejsce na łokieć: bark–dłoń 36 cm, biodra–ściana 30 cm | `armRoomWeight` 10, `wallRoomWeight` 15 | łokieć ma gdzie się zgiąć |
| ręka w poprzek klatki: dłoń ponad 45 cm po drugiej stronie swojego barku | 2, stała `CrossedArmWeight` | ciało nie odjeżdża w bok |
| złożona ręka po złej stronie: dłoń ponad 3 cm do środka od swojego barku i mniej niż 30 cm nad nim lub pod nim | 20, stała `InnerSideWeight` | łokieć nie zawija się nad głowę. Nie działa, gdy druga ręka zwisa |
| gotowość: ile równowagi zabraknie bez każdej z kończyn | `readyWeight` 8 | da się ruszyć dowolną |
| wysokość bioder na trudnych chwytach | `heightWeight` 1,2 | jedna ręka by ich potem nie podniosła. W zwisie na samych rękach nie działa |

- **Wygoda znika na trudnych chwytach.** Od 30% granicy maleje, przy 100% liczy się samo utrzymanie.
- **Ręka w drodze:** nogi pracują tak samo, więc wypychają ciało wyżej. Druga ręka zostaje wtedy tuż przy barku, dlatego miejsce na jej łokieć
  liczy się podwójnie (`ReachingRoom`).
- **Dwie ręce na jednym chwycie:** biodra stoją 20 cm dalej od ściany (`SharedRoom`), żeby łokcie nie spotkały się przed klatką.
- **Z jedną stopą w powietrzu prawie każde miejsce w poziomie kosztuje tyle samo,** od −40 do +35 cm. Ciało potrafiło odjechać o 36 cm w bok,
  a ręka krzyżowała się przed klatką. Stąd mała kara za rękę w poprzek.
- **Gotowość liczy też kończynę, która dopiero dochodzi do chwytu.** Gracz bez przerw prawie nigdy nie stoi na czterech.
- **Nowe miejsce musi być wyraźnie lepsze** (o 0,002), inaczej ciało by drgało.
- Odległość w bok pomijamy w koszcie nóg i rąk. Inaczej postać robi krok w bok, żeby je wyprostować, i stoi obok swoich stopni.

## Jak ciało tam idzie

`BodyMotion.Move` to sprężyna z ograniczeniami:

1. **Mięśnie** ciągną biodra do celu, najwyżej 3 m/s². Im bliżej granicy są chwyty, tym wolniej.
2. **Ruch, który sam zabiera równowagę, słabnie** (`pushLimit` 0,06 BW), aż do 10%.
3. **Oderwana kończyna zostawia dziurę** (`MissingForce`), którą inne przejmują w ok. 0,12 s. Wtedy ciało opada.
4. **Brak równowagi ponad 0,08 BW** ściąga ciało ze ściany. Poniżej nie robi nic.
5. **Obciążone ciało wisi niżej,** najwyżej 5 cm (`sag`) i nigdy tak nisko, żeby ruszająca się kończyna straciła cel (`SpareReach`).
6. **Napięta kończyna zatrzymuje ciało jak lina.** Szarpnięcie rozkłada się na 0,05 s.
7. **Ciało nie odchodzi od chwytu, który kończyna właśnie łapie** (`StayWithTheHold`).

Przyspieszenie mięśni wraca do solvera jako `Push`, więc chwyty muszą je zapłacić. Pilnuje tego **miara lewitacji**: `|a/g + góra − Σf|`,
czyli siła, która porusza ciałem, a nie pochodzi z chwytów. Na P1 średnio (RMS) musi być poniżej 0,05 BW. Kiedyś było 0,20, teraz 0,02.

**Obrót całego ciała** (drzwi od stodoły) rusza, gdy moment siły w spoczynku przekroczy 0,08. Najwyżej 60°. **Daleki sięg** zbliża do ściany bark
i biodro sięgającej strony, do 10°.

[Skok](skok.md) ma własny ruch ciała: `BodyMotion.Crouch` (przysiad, do 7 m/s²) i `BodyMotion.Carry` (wybicie i lot, o przyspieszeniu decyduje `Leap`). Ciało jest wtedy zwrócone przodem do ściany.

## Łokcie, kolana i nadgarstki

- **Pamiętają, gdzie były** i idą do najbliższego dobrego miejsca, najwyżej 360° na sekundę. Szukane od nowa w całym kole przeskakiwały o pół metra,
  bo dwa równie dobre miejsca wygrywały na zmianę.
- **Łokieć, którego nic nie popycha, opada wolniej,** 144° na sekundę (`Unpushed`). Pełną prędkość ma tylko wtedy, gdy ucieka przed ścianą
  albo tułowiem. Szybkie opadanie wyglądało jak szarpnięcie.
- **Omijają** ścianę (5 cm, w szybkim ruchu na chwilę 3–4 cm, a kolano nawet 1–2 cm), a łokieć i środek przedramienia także tułów i głowę (16 cm od osi).
- **Prawie prosta kończyna** zatrzymuje się na 99,5% długości i jej kości trochę ustępują. Inaczej 1 mm ruchu przesuwa staw o 2 cm.
- **Ściana może wypchnąć staw szybciej:** łokieć 1,6 raza, kolano 1,5 raza. Przy 3,3 łokieć po błędzie skakał o 14 cm na klatkę filmu ([3.8](../../plans/etap-3/3.8-plansze-trudne.md)). Kolano pchane przez ścianę nie dodaje do tego własnego obrotu, inaczej przeskakuje na drugą stronę.
- **Udo zostaje w zakresie ludzkiego biodra** (`OverHipRange`, [3.14](../../plans/etap-3/3.14-ludzkie-nogi.md)): do przodu 130°, na bok 75°, do tyłu 17°. Kolano, które utknęło
  ponad 10° poza zakresem, szuka miejsca w całym kole.
- **Kolano jest wolniejsze od łokcia:** 120° na sekundę (`KneeSpeed`, `KneeTime`). W kucaku mały ruch ciała obracał całe udo.
- **W kucaku miednica się cofa** (`SitBack`): gdy biodra są mniej niż 50 cm nad palcami stopy, idzie w stronę 40 cm od ściany, a tułów się pochyla. Barki stoją.
- **Ciężar nie widzi ani cofniętej miednicy, ani strony, po której stoi kolano.** `Build` liczy środek ciężkości przed nimi. Fizyka czyta `ClimberBody.Hips`, a nie `Pose.Hips`.
- **Najmocniejsze zgięcie:** łokieć 35°, kolano 30°. Gdy chwyt jest jeszcze bliżej, odwraca się nadgarstek albo pięta.
- **Nadgarstek zgina się najwyżej o ok. 65°** (`MaxWristBend`). Gdy dłoń jest tuż przy barku, łokieć leży z boku, więc dłoń przechyla się w jego stronę.
  Przedtem sterczała prosto w górę, a nadgarstek zginał się nawet o 131°.
- **Łokieć nie idzie tam, gdzie nadgarstek by się złamał** (`WristWeight`, od 70°). Dłoń obraca się wolniej, niż łokieć potrafi uciec.
- **Łokieć ma jedną dobrą stronę.** Gdy złożona dłoń minie bark od środka, łokieć trafia nad głowę, a ściana nie pozwala mu wrócić. Dlatego pilnujemy
  drogi dłoni i miejsca ciała, a nie samego łokcia. Mierzy to `ElbowAcross`: sekundy z łokciem przed klatką lub nad głową.
- **Ustawienie dłoni zależy od kierunku chwytu:** [tabela](konczyny-i-chwytanie.md#dłoń-ustawia-się-do-kierunku-chwytu).
- **Dłoń przenoszona tuż przy barku ustępuje w bok, a nie w ścianę** (`OffTheWall`). Złożona ręka musi odepchnąć nadgarstek od barku, a kierunek
  bywał tam przypadkowy.
- **Podnoszona stopa omija biodro, a dłoń bark, z boku** (`LimbControl.PastTheJoint`), bo kończyna nie złoży się do zera.

To prawie sam wygląd. Siły zależą od chwytów i środka ciężkości, a łokcie przesuwają go tylko trochę. Kolana wcale.
