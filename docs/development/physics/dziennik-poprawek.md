# Dziennik poprawek

Co się psuło, dlaczego i jaki test tego pilnuje. Zanim zmienisz fizykę, sprawdź, czy nie cofasz którejś z tych poprawek.
Pomiary są w planach i w [concerns](../../concerns/README.md), tu jest tylko istota.

**Nowy wpis:** objaw widziany w grze → prawdziwa przyczyna → poprawka → test. Bez testu błąd wróci.

Gwiazdka przy teście: poprawki pilnuje przejście całej planszy, a nie osobny test. Sprawdzone w [2.12](../../plans/etap-2/2.12-testy-i-tabela-chwytow.md):
po cofnięciu każdej z tych poprawek podany test nie przechodzi. W nawiasie jest plansza, która to pokazuje.

## Ciężar i równowaga

| Objaw | Przyczyna | Poprawka | Test |
|---|---|---|---|
| Postać lewituje | ruchu ciała nikt nie płacił | przyspieszenie trafia do solvera, brak siły = opadanie | `HoldsCarryEveryMovementOfTheBody` |
| Na trudnych planszach ciało nie nadąża ([2.1](../../plans/etap-2/2.1-cialo-nadaza-za-modelem.md)) | przyspieszało do 7 m/s² i samo zrywało się ze słabych chwytów | 3 m/s² | `P1_CanBeClimbedToTheTop`* |
| Ręka nie sięga, bo ciało opadło (2.1) | opadanie zabierało zasięg | opada najwyżej tak, żeby kończyna sięgała (`SpareReach`), 5 cm zamiast 10 | `BoardCanBeClimbedWithASecondInTheAir`* (P4, P6k, P7) |
| Ciało powoli odchodzi od ściany (2.1) | ściągał je nawet brak równowagi w granicach tolerancji | do 0,08 BW nic się nie dzieje | `BoardCanBeClimbedWithASecondInTheAir`* (P7) |
| Na trudnych chwytach biodra za nisko (2.1) | jedna ręka nie umiała ich potem podnieść | `heightWeight` | `ModelAscentEndsAsTheBoardPromises`* (P5) |
| Każdy szybki ruch kręci postacią ([2.5](../../plans/etap-2/2.5-p10-drzwi-od-stodoly.md)) | obrót liczony z momentu ciała w ruchu | z momentu w spoczynku | `ModelAscentEndsAsTheBoardPromises`* (P6) |
| Solver twierdzi, że brakuje równowagi, choć już wróciła (2.7) | mnożniki rosły bez końca | limit `MaxLambda` | `BalanceIsSeenAtOnceAfterALongLackOfIt` |
| Ruch ciała sam zabiera równowagę (2.7) | mięśnie nie patrzyły na chwyty | `pushLimit` | `BoardCanBeClimbedWithASecondInTheAir`* (P4) |

## Miejsce bioder

| Objaw | Przyczyna | Poprawka | Test |
|---|---|---|---|
| Biodra utykają nisko pod podchwytem ([2.3](../../plans/etap-2/2.3-p4-zegar.md)) | szukanie krokiem 12 cm nie widziało miejsca pół metra wyżej | kroki 25 i 50 cm | `BodyRisesUnderAnUpsideDownHold` |
| Postać kuca pod dobrymi chwytami (2.7, C6) | model nie wiedział, że zgięta noga męczy | `legEffort` | `ClimberStandsOnStraightLegsUnderGoodHolds` |
| Postać chodzi jak pająk: zgięta noga obok zgiętej ([2.13](../../plans/etap-2/2.13-nogi-wypychaja-cialo.md), C11) | z ręką w drodze zgięte nogi kosztowały 5 razy mniej, więc ciało zostawało w kucaku | ulga usunięta, `legEffort` 2, a wygoda znika już od 30% granicy | `LegsPushTheBodyUpBeforeAHandGrabs` |
| Na Sprincie znowu pająk, choć na ścianie 25 m nie ([C20](../../concerns/2026-12-25-pajak-na-sprincie.md#c20-na-starcie-wchodzi-jak-pająk)) | układ, a nie fizyka: chwyty co 50 cm i stopnie 1,3 m pod nimi, więc dłonie na wysokości pasa | stopa 1,55 m pod chwytem, chwyty co 35–40 cm, najpierw stopa tej samej strony | `LegsStandAtTheStart` |
| W kucaku można stać bez końca ([C21](../../concerns/2026-12-25-pajak-na-sprincie.md#c21-zgięte-nogi-nie-męczą)) | noga męczyła się tylko od słabego stopnia | liczy się też siła uda (`Fatigue.MuscleLimit`) | `CrouchTiresTheLegs`, `BentLegCostsAsInPython` |
| Pająk nic nie kosztuje ([C22](../../concerns/2026-12-25-pajak-na-sprincie.md#c22-pająk-ma-kosztować)) | zmęczone udo dalej unosiło ciało z głębokiego kucaka, bo liczył się tylko stopień | udo jest granicą siły nogi (`Contact.Muscle`). **Tylko granicą:** gdy wchodziło do `Capacity`, ciało uciekało na ręce i pająk był tańszy niż przedtem | `SpiderBurnsItsLegsAndThenItsHands`, `SpiderThatFallsHearsAboutItsLegs` |
| Zmęczona noga na siłę kuca pod dobrymi chwytami (3.13) | plan bioder nie widział, że udo jest puste | zmęczone udo liczy się w planie (`HipPlanner.burning`), wypoczęte nie | `EmptyLegsStayStraight` |
| Ręka z całym ciężarem mocno zgięta (2.7, C2) | nic to nie kosztowało | `armEffort` i przesunięcie nad pewną stopę | `BoardCanBeClimbedWithASecondInTheAir`* (P4) |
| Dwa miejsca wygrywają na zmianę, ciało się waha (2.7) | próby startowały jedna z drugiej | każda startuje z sił planu | `HandToBlameStaysOnItsHold` |
| Gracz bez przerw traci równowagę na bocznych (2.7, C10) | ciało szykowało się dopiero na czterech chwytach | gotowość liczy kończynę w drodze | `BodyGetsReadyWhileALimbIsOnItsWayToAHold` |
| Dłoń nie łapie chwytu 3 cm dalej (2.7, C10) | ciało szło za celownikiem | idzie do chwytu pod celownikiem (`Goal`) | `BodyComesToTheHoldEvenWhenTheStickIsLetGoNearIt` |

## Łokcie, kolana, kończyny

| Objaw | Przyczyna | Poprawka | Test |
|---|---|---|---|
| Przy szybkim wciskaniu ciało wisi na dwóch kończynach albo jednej ([C4](../../concerns/2026-12-22-zagadki-czemu-pozycja-jest-zla.md)) | nowy przycisk odrywał kończynę, choć poprzednia była jeszcze w drodze | następna czeka, aż poprzednia złapie (`OnTheWay`) | `ThreeLimbsAlwaysHold`, `ButtonPressedTooEarlyWaitsForItsTurn`, `HangingLimbDoesNotStopTheOthers` |
| Dłoń wykręcona przy barku, nadgarstek zgięty do 131° ([4.5](../../plans/etap-4/4.5-poligon-chwytow.md)) | dłoń zawsze stała pionowo, bez względu na łokieć | dłoń przechyla się do łokcia (`MaxWristBend`). Zniknęły też przerzuty łokcia na głównej ścianie z [2.13](../../plans/etap-2/2.13-nogi-wypychaja-cialo.md) | `BodyStaysHealthyOnTheBoard` |
| Ręka na bocznym, odwrotnym bocznym i podchwycie wygląda jak na klamie ([4.4](../../plans/etap-4/4.4-dlon-i-stopa-na-chwycie.md#wynik-grupy-2-2026-12-23)) | nadgarstek miał jedno ustawienie | dłoń ustawia się do kierunku chwytu (`GripOf`), a łokieć przy odwrotnym unosi się | `SidepullIsTakenFromTheInsideAndGastonFromTheOutside`, `GastonLiftsTheElbow`, `HandDoesNotHangFromAnUndercling` |
| Łokieć wchodzi w ścianę (1,8 cm), gdy stopy stoją na klamach i krawądkach ([4.4](../../plans/etap-4/4.4-dlon-i-stopa-na-chwycie.md#wynik-grupy-3-2026-12-23)) | stopa miała kierunek palców, do ściany. Nogi nie mogły odepchnąć ciała i biodra zbliżały się do ściany o 7 cm | dla stopy kierunek odchyla się od ściany (`DirectionFor`) | `BodyStaysHealthyOnTheBoard` (`JugStep`, `EdgeStep`), `HandHoldsAreGoodFootholdsWhenTheyAreDeep` |
| Stromy oblak odpada ze swojej planszy, a łokieć wchodzi 2,1 cm od ściany ([4.4](../../plans/etap-4/4.4-dlon-i-stopa-na-chwycie.md#wynik-grupy-4-2026-12-23)) | przy tarciu 1,0 jedna ręka mogła ciągnąć tylko 10° w stronę ściany, więc nie trzymała przy niej ciała | tarcie 1,2 ze źródłem i siła 0,7 | `BoardIsClimbedInEveryTempo`, `OnlyTheEasyOneHoldsOnAnOverhang` |
| Dłoń wbija się w oblak, a przy barku nadgarstek zgina się do 96° (4.4, grupa 4) | układała się jak na klamie, z nadgarstkiem pod krawędzią, której oblak nie ma | leży wzdłuż powierzchni (`PalmSlope`) | `PalmLiesOnTheSloper`, `BodyStaysHealthyOnTheBoard` |
| Ciało odjeżdża o 36 cm w bok, a ręka krzyżuje się przez całą klatkę (4.4, grupa 4) | ze stopą w powietrzu prawie każde miejsce kosztuje tyle samo | mała kara za rękę w poprzek klatki (`CrossedArmWeight`) | `BodyStaysHealthyOnTheBoard` (łagodny oblak) |
| Dłoń przenoszona tuż przy barku wbija łokieć w ścianę, 2,9 cm od niej (4.4, grupa 2) | złożona ręka odpycha nadgarstek od barku, a kierunek bywał przypadkowy, także w ścianę | ustępuje w bok (`OffTheWall`) | `BodyStaysHealthyOnTheBoard` (krawądka) |
| Łokieć szarpie w dół, choć nic go nie popycha (4.4, grupa 2) | opadał do wygodnego miejsca z pełną prędkością | opada wolniej (`Unpushed`), a pełną prędkość ma tylko przy ścianie i tułowiu. Na 39 przejściach 2 przerzuty zamiast 13 | `BodyStaysHealthyOnTheBoard` |
| Przy dwóch rękach na jednej klamie łokcie spotykają się przed klatką ([4.4](../../plans/etap-4/4.4-dlon-i-stopa-na-chwycie.md)) | ciało stało tak blisko ściany jak zwykle | odchyla się o 20 cm (`SharedRoom`) | `BodyStaysHealthyOnTheBoard` |
| Ręka idąca do środka wbija łokieć w ścianę, do 1,5 cm od niej (4.4) | dłoń sunęła po ścianie tuż przy barku | odsuwa się tam o dodatkowe 5 cm (`HandLift`) | `BodyStaysHealthyOnTheBoard` |
| Przycisk na mecie zatrzymuje zegar 1,7 s po dotknięciu (4.4) | meta liczyła tylko dłoń tuż przy ścianie, a przy barku dłoń jest od niej odsunięta | próg mety uwzględnia `HandLift` | `ButtonNextToTheShoulderStopsTheClock` |
| Ściskacz przykręcony do góry nogami zrzuca postać, choć to ten sam klocek (4.2, grupa 6) | każdy chwyt miał jeden kierunek, więc odwrócony pchał w dół | `Squeezed`: oddaje w górę po każdym obrocie | `UpsideDownIsTheSameHold`, `ItNeverPushesDown` |
| Dłoń tkwi w dolnej połowie szerokiego ściskacza (4.4, grupa 6) | zwisała jak z krawądki | bierze klocek od przodu, ułożona jak na oblaku | `HandClosesAroundTheBlockFromTheFront` |
| Łokieć przeskakuje o pół metra (2.3, 2.7, C1) | kierunek szukany co krok od nowa, głowa nie była przeszkodą, ciało za blisko ściany | staw pamięta, gdzie był, omija głowę, ma miejsce | `ElbowsAndKneesDoNotJump` |
| Łokieć wchodzi w tułów (2.3) | nic go nie omijało | 16 cm od osi tułowia | `TraverseKeepsElbowsOutOfTheTorsoAndEndsUnderTheLastHolds` |
| Łokieć po błędzie skacze o 14 cm na klatkę filmu (3.8) | ściana wypychała go 3,3 raza szybciej, niż sam się rusza | 1,6 raza (`PushedByWall`), najwyżej 8 cm. Na chwilę podchodzi do ściany na 2–3 cm | `KneeGoesAroundEvenAfterMistakes` |
| Kolano przeskakuje na drugą stronę w 0,1 s ([C19](../../concerns/2026-12-25-pajak-na-sprincie.md#c19-noga-przeskakuje)) | ciało opada poniżej własnych stóp, ściana wypycha kolano, a jego własny obrót dodaje się do tego | stopnie niżej, a kolano pchane przez ścianę idzie wolniej i samo się nie obraca (`KneePushedByWall`) | `KneesAndElbowsDoNotFlip`, `KneeGoesAroundEvenAfterMistakes` |
| Udo pająka idzie za plecy, a nogi kręcą się same ([C23](../../concerns/2026-12-25-pajak-na-sprincie.md#c23-nogi-obracają-się-nienaturalnie)) | biodro nie miało zakresu, kolano ciągnęło od ściany, a przy ciele tuż przy ścianie nie było na nie miejsca | zakres biodra, wolniejsze kolano i miednica cofnięta w kucaku. **Tylko w pozie:** siły jej nie widzą | `SpiderHasHumanLegs`, `HipHasTheRangeOfAHuman`, `CrouchSitsBackWithoutMovingTheWeight` |
| Trudne chwyty puszczają po zmianie wyglądu kolana (3.14) | udo waży jedną siódmą ciała, więc inna strona kolana przesuwała środek ciężkości nawet o 4 cm | ciężar liczy kolano zawsze po tej samej stronie | `KneeDoesNotMoveTheWeight` |
| Kolano podnoszonej nogi skacze (2.7) | stopa przechodziła przez biodro | omija je z boku | `LiftedFootGoesAroundTheHip` |
| Drży ręka, która nic nie trzyma (2.7, C8) | nadgarstek prostował się w 10 skokach | płynne prostowanie, stała długość zwisu | `HangingLimbSwingsWithoutChangingItsLength`, `JointMovesSmoothlyWhenTheLimbStraightens` |
| Tułów skręca się w złą stronę przy sięganiu (2.5) | błędny znak | obrót do sięgającej strony | `FarReachTurnsHipsAndShouldersTowardsTheWall` |
| Własny chwyt „poza zasięgiem" w 1,3% naciśnięć ([2.10](../../plans/etap-2/2.10-glowny-tryb.md)) | zaokrąglenie na granicy zasięgu | zapas 0,1 mm | `PressingAButtonNeverPutsTheOwnHoldOutOfReach` |

| Lewy łokieć zawija się nad głowę na prostej drodze w górę i tak zostaje ([3.2](../../plans/etap-3/3.2-drzenie.md#poprawki-po-ocenie-właściciela-2026-12-24), C14) | ciało stało do 25 cm z boku dłoni, więc dłoń mijała bark od środka. Przy ścianie łokieć nie ma jak wrócić | ciało trzyma się pod złożoną ręką (`InnerSideWeight`), dłoń mija bark od zewnątrz (`HandPass`), a tuż przy barku zwalnia i czeka na łokieć (`Speed`) | `ElbowAcross` w `BodyStaysHealthyOnTheBoard`, `ElbowsAndKneesDoNotJump` i `BodyStaysHealthy` na ścianie prób |
| Nadgarstek zgina się do 95°, gdy łokieć wraca na swoją stronę (3.2) | łokieć uciekał szybciej, niż dłoń umie się obrócić | łokieć nie idzie tam, gdzie nadgarstek by się złamał (`WristWeight`) | `BodyStaysHealthyOnTheBoard` (stromy oblak) |

## Sygnały

| Objaw | Przyczyna | Poprawka | Test |
|---|---|---|---|
| Nikt nie zauważa zmęczonej ręki (3.2, C15) | stały kolor od początku sceny wygląda jak zwykły kolor postaci | żółty pulsuje, 1,2 raza na sekundę (`Throb`) | `TiredForearmThrobsSlowly` |
| Nie widać, że ręka puściła chwyt (3.2, C16) | podniesiona dłoń wisiała tuż nad własnym chwytem | na obrazie opada o 12 cm i odchodzi od ściany, dopóki gracz nie ruszy gałką (`Loose`) | `LiftedLimbDropsOffItsHoldUntilItGoesSomewhere` |
| Drżenie za mocne (2.7, C3) | pięć ruchów naraz na jednej ręce | łokieć 6 mm, dłoń 1,5 cm, okrąg nieruchomy | `TremblingIsFaintUntilTheLimitIsNear` |
| Nie wiadomo, czemu ręka drży (2.7, C2) | cierpiący ruszał się mocniej niż winny | winna stopa zjeżdża o 8 cm | `SlippingFootGoesDownFromItsHoldAndMovesNothingElse` |
| Stopa dostaje winę za zły kąt ręki (2.7, C7) | znak nie patrzył na jakość chwytu | wina stóp tylko przy dobrym ustawieniu ręki | `BadAngleDoesNotBlameTheFeet` |
| Odwrócony stopień: obraz wini rękę, a winna jest stopa (4.4, grupa 3) | stopa bez obciążenia nie miała siły, więc nie liczyła się jako śliska | liczy się też kierunek samej nogi (`along` w `Balance`), ważny tylko bez obciążenia | `BadFootholdIsBlamedAndNotTheHand` |
| Żółty okrąg wygląda jak utrata staminy (2.7, C5) | dwa okręgi o różnym znaczeniu | został tylko czerwony, dla powodu | – (sam wygląd) |
| Zmęczyła się prawa ręka, a wygląda, jakby odpadła lewa (3.2, [C17](../../concerns/2026-12-24-zagadki-zmeczenia.md)) | lewa była w powietrzu, a prawej, która nie utrzymała, nic nie wyróżniało | najpierw widocznie puszcza kończyna na granicy (`FallJudge`), 0,3 s później spada ciało. Jest czerwona, a na jej chwycie zostaje okrąg | `HandThatDidNotHoldLetsGoFirst` |
| Podany powód upadku to „za słabe chwyty", choć gracz sięgał za daleko (3.5) | próba bez dźwigni tłumaczyła albo wszystko, albo nic | sprawdzamy cztery prawdziwe miejsca ciała obok i niżej (`Places`) | `LimbWithStrengthLeftNeverSlips` |
| Od pierwszego sygnału do odpadnięcia 0,4 s, a przy najgorszym błędzie 0,08 s ([3.2](../../plans/etap-3/3.2-drzenie.md)) | łaska ubywała bez limitu, proporcjonalnie do braku równowagi | najwyżej 1,5 raza szybciej (`graceSpeed`) | `EvenTheWorstMistakeLeavesHalfASecond`, `SuddenMistakeLeavesTimeToAnswer` |

## Upadek

| Objaw | Przyczyna | Poprawka | Test |
|---|---|---|---|
| Po nagłym błędzie dłoń nie łapie własnego chwytu, choć gracz zareagował od razu ([3.4](../../plans/etap-3/3.4-tempo-i-zapas-laski.md), 3.5) | ciało opadło o 2 cm i wisi na prostej ręce, więc chwyt jest 1–2 cm poza zasięgiem i dłoń oddala się razem z ciałem | bark sięga do 3 cm dalej, a potem powoli podciąga ciało (`StretchFor`) | `SuddenMistakeCanBePutRight` |
| Kończyna podniesiona zaraz po złapaniu traci własny chwyt o ułamek milimetra (3.5) | wysunięty bark cofał się, gdy gracz już prowadził dłoń | w `Moving` nic się nie cofa | `PressingAButtonNeverPutsTheOwnHoldOutOfReach` |
| Ciało kopie kończynami w chwili puszczenia ([3.6](../../plans/etap-3/3.6-ragdoll.md)) | mięśnie ragdolla i stawy rozciągnięte na ścianie działały z pełną siłą od pierwszego kroku | narastają przez 0,3 s (`SettleSeconds`) | `BodyFallsInOnePiece` |
| Przy uderzeniu o ziemię stawy rozchodzą się o 7 cm (3.6) | zwykłe wykrywanie szybkich zderzeń zatrzymuje jedną część, a reszta leci dalej | tryb przewidujący (`ContinuousSpeculative`) i ciaśniejsza projekcja | `BodyFallsInOnePiece` |
| Ciało wisi na linie głową w dół ([3.7](../../plans/etap-3/3.7-lina-i-powrot.md)) | lina ciągnęła za biodra, a cięższa góra przeważała | trzy czwarte siły idzie na klatkę (`ChestPart`) | `RopeCatchesTheBody` |
| Umyślny upadek daje siły szybciej niż odpoczynek (3.7) | po powrocie każda kończyna miała co najmniej 0,5 energii | 0,2 (`energyAfterFall`) | `FallOnPurposeIsNoShortcut` |
| Dłonie wracają z liny przez ścianę, do 20 cm w głąb (3.7) | kości obracały się najkrótszą drogą | dłonie idą łukiem przed ciałem, a łokcie i kolana omijają ścianę (`Regrab`) | `ClimberCatchesTheHoldsOneByOne` |
| Gracz odpada 9 razy w tym samym miejscu ([3.8](../../plans/etap-3/3.8-plansze-trudne.md)) | lina wracała na strome oblaki, gdzie samo czekanie zabiera siły (z 0,73 do 0,28 w 20 s) | powrót na chwyty, na których da się odpocząć (`RestingLoad`) | `TiredClimberComesBackToRest`, `EverybodyGetsToTheTopOfTheTrialWall` |
| Postać „magicznie" wraca z liny na chwyty (ocena właściciela, 3.7) | całe ciało płynęło na miejsce naraz przez 0,5 s, bez łapania | wraca 1,2 s i łapie kończyna po kończynie, z rozpędem z liny (`Regrab`). Bez sterowania dalej 2,5 s | `ClimberCatchesTheHoldsOneByOne` |
| Łokieć przeskakuje w czasie łapania (3.7) | kierunek zgięcia liczony co krok od nowa odwraca się, gdy dłoń mija bark, a prosta ręka zgina się o centymetry po ruchu o milimetr | staw obraca się razem z kończyną, z ograniczoną szybkością | `ClimberCatchesTheHoldsOneByOne` |
| Po powrocie na przewieszeniu ciało leci jak rzucone (3.7) | lina wisiała ze szczytu, kilka metrów przed ścianą pod nim | biegnie przez punkt najwyżej 1 m od postaci (`ClimberRope.Top`) | `RopeCatchesTheBody` (P6) |
| Długa ostatnia szansa zrzuca drugą kończynę (3.5) | sędzia brał ją za odzyskany zapas łaski | powrót do trzymania liczy się od poziomu tuż po puszczeniu (`Steady`) | `HandThatDidNotHoldLetsGoFirst` |

## Skok

| Objaw | Przyczyna | Poprawka | Test |
|---|---|---|---|
| Postać na dwóch klamach bez stóp zawsze spada ([3.12](../../plans/etap-3/3.12-skok.md)) | ciężar jest przed dłońmi, a nic nie odpychało ciała od ściany | wolne stopy [opierają się o ścianę](sily-i-rownowaga.md#wolne-stopy-oparte-o-ścianę), bez tarcia | `RestedHandsHoldAndTiredOnesDoNot` |
| Postać wisząca na rękach podciąga się | plan bioder nagradzał wysokość | w zwisie tej nagrody nie ma | `BodyHangsStillAfterTheCatch` |
| Zielony cel, a skok nie dolatuje | przewidywanie liczyło prościej niż ruch: bez hamowania przysiadu, bez napiętych kończyn i z uśrednioną siłą w miejscu, gdzie puszcza stopa | `Leap.Try` robi te same kroki co ciało | `ColourOfTheTargetIsTrue` |
| Postać ze zbyt słabym skokiem podryguje i dalej stoi | wybicie bez szans i tak się zaczynało | postać po prostu wstaje (`IsHopeless`) | `TooWeakToLeaveTheHoldsStandsUpAgain` |
| Skaczący gracz po upadku sam zaczyna od nowa | A to skok i „od nowa" | restart dopiero 0,5 s po upadku albo mecie (`PauseAfterRun`) | tylko Play Mode |
| Kolano puszczonej nogi rzuca o 5 cm | prosta kończyna od razu wracała do lekko zgiętej | zgina się powoli (`BendSpeed`) | `ArmsAndLegsDoNotTwitch` |

## Pomiary i narzędzia

| Objaw | Przyczyna | Poprawka |
|---|---|---|
| Plansze wyglądały na łatwiejsze, niż są ([2.4](../../plans/etap-2/2.4-p3-stopy-na-tarcie.md)) | automat puszczał przycisk od razu | `airTime`: ręka 0,6–1 s w powietrzu, jak u człowieka |
| Suwaki i kod mówiły co innego (2.1) | scena miała własną kopię parametrów | parametry tylko w `ClimberTuning` |
| Refaktor zmienił 5 z 52 przebiegów ([2.11](../../plans/etap-2/2.11-porzadki-w-kodzie.md)) | wynik zależał od ostatniej cyfry | wzorzec co do bitu przed każdym refaktorem |
| Wirtualny gracz w Play Mode zaliczał same pudła ([4.6](../../plans/etap-4/4.6-lista-scian-i-wirtualny-gracz.md)) | oceniał ruch, zanim puszczenie przycisku doszło przez pad do gry | czeka, aż gra puści kończynę (`InputThatComesLateIsNotAMiss`) |
| Wirtualny gracz mieszający kolejność spada na starcie Sprintu ([4.7](../../plans/etap-4/4.7-dwie-sciany-testowe.md#wynik-ściany-sprint-2026-12-25)) | sięgał najpierw do wyższego z dwóch chwytów | bierze najpierw niższy (`AnyOrderOfLimbsGetsOverTheStart`) |
| Kolano przeskakuje o 24 cm, a test pokazuje 5 cm (4.7) | test mierzy jeden krok 10 ms i jednego gracza | mierz przez 3 kroki, czyli klatkę filmu, i na kilku graczach (`KneesAndElbowsDoNotFlip`) |
| Test ściany prób odwracał wynik po każdej drobnej zmianie (C21) | sprawdzał jedno tempo na samej granicy upadku | dziesięć temp i łączny czas bez równowagi (`TrialWallTests`) |
| Pomiar „kucak jest rzadki" był fałszywy (2.7, C6) | sprawdzony na sztucznej scenie | mierzymy na głównej ścianie |

## Sprawdzone i odrzucone

Nie próbuj ich ponownie bez nowego powodu:

- **Szybsze biodra** i **osobny ogranicznik mięśni** (2.1): gorzej albo bez różnicy.
- **Słabszy automat bioder** (2.5): przy 0,3 działa tak samo, a bez niego spada się na 6 z 10 plansz.
- **Odchylenie bioder gałką tuż przed ruchem** (2.5): naprawia jeden ruch, psuje inne.
- **Słabsza gotowość** (2.7): pomaga na planszy P4 z fazy 2, a psuje główną ścianę.
- **`legEffort` 3 i więcej** (2.13): nogi jeszcze prostsze, ale w przewieszeniu ciało staje 10 cm wyżej i bardziej obciąża ręce (0,34 zamiast 0,29).
- **Samo usunięcie ulgi dla nóg** albo mocniejsza wygoda tylko z ręką w drodze (2.13): nogi proste, ale P4 spada w 5–6 z 13 wariantów.
- **Miękka ściana dla łokcia** (kara już od 8–12 cm) i **mocniejsze odpychanie** (4.4): łokieć dalej od ściany, ale więcej przerzutów albo skoki powyżej 5 cm.
- **Większy łuk dłoni przy barku,** 10–20 cm zamiast 5 (4.4): nadgarstek zgina się ponad 80°, a stawy skaczą nawet o 40 cm.
- **Złożony łokieć trzymany z tyłu** (4.4): łokieć dalej od ściany, ale do 2 przerzutów na planszy klamy i P4.
- **Osobna kara dla barku przy odwrotnym bocznym** (4.4, grupa 2): niepotrzebna, większą trudność daje sam kierunek.
- **Wspólny podchwyt dla dwóch rąk na planszach** (4.4, grupa 2): spokojnie stoi, ale przy 0,6 s na ruch łokcie przeskakują do 2 razy, a nadgarstek
  zgina się do 132°.
- **Łokieć pchany przy podchwycie w tył lub do środka** (4.4, grupa 2): do 46 przerzutów zamiast 17 na tych samych planszach.
- **Natychmiastowy obrót dłoni** (4.4, grupa 2): nadgarstek zgina się do 90° zamiast 75°, a staw skacze o 5,7 cm zamiast 4,3. Pilnuje tego
  `ElbowsAndKneesDoNotJump` (P4).
- **Próg zysku dla skoku planu bioder o 50 cm** (4.4, grupa 2): na P4 ciało nurkuje czasem o pół metra tuż przed ruchem ręki, bo dwa odległe miejsca
  kosztują prawie tyle samo. Próg wyglądał dobrze na jednym zestawie liczb, a na dwóch zestawach po 13 wariantów nic nie dawał albo szkodził.
- **Ogólnie wolniejszy łokieć** (4.4, grupa 2), 120–240° na sekundę także przy ścianie i tułowiu: łokieć 6–8 cm od osi tułowia.
- **Dłoń przy barku odsunięta od ściany mocniej niż w bok** (4.4, grupa 2): stawy skaczą o 7–25 cm, a nadgarstek zgina się do 158°.
- **Łokieć, który sam wybiera bliższą stronę wokół ręki** (4.4, grupa 2): do 7 przerzutów na głównej ścianie zamiast 3.
- **Wolniejsze odrywanie dłoni od ściany** (4.4, grupa 4), 0,7–1,5 m/s zamiast 4: nadgarstek zgina się mniej, ale łokieć na małej krawądce zbliża się
  do tułowia na 12 cm. Wystarczyło ułożyć dłoń płasko.
- **Biodra ściągane do środka chwytów** (4.4, grupa 4): dwa razy więcej zużytego zapasu łaski i łokcie bliżej ściany.
- **Złożony łokieć odchodzący w tył, gdy ciało jest przy ścianie** (4.4, grupa 4): wchodzi w tułów, nawet na 1,5 cm od osi.
- **Kara za rękę w poprzek już od 38 cm** (4.4, grupa 4): na P4 nadgarstek zgina się do 82°. Od 45 cm waga 2 i 5 działają tak samo.
- **Łaska ubywająca najwyżej 1,3 raza szybciej** (3.2): ostrzeżenie dłuższe o 0,06–0,08 s, ale pośpiech przestaje kosztować. Na ścianie prób z „ręka za ręką" spada
  1 z 4 graczy zamiast 3. Krótsza łaska z mniejszym limitem (0,7 s i 1,1) działa tak samo. Pilnuje tego `HandAfterHandInAHurryCostsBalanceOnTheSmoothPart`.
- **Ostatnia szansa 0,3 s zapasu** (3.5): naprawdę 0,2 s, ratuje tylko tego, kto puścił przycisk w tej samej chwili. **0,6 s:** ciało opada o 56 cm, a stopy dalej stoją.
- **Puszcza zawsze najbardziej obciążona kończyna** (3.5), także z połową sił: zjeżdża stopa, która stała pewnie, i gracz szuka błędu w złym miejscu.
- **Zmęczenie liczone z sił w spoczynku** (3.1): szarpnięcia kosztują najwyżej 0,04 energii, więc liczymy z tych samych sił, które widzi gracz.
- **Siły wracające coraz wolniej** (3.1, zmienione po ocenie właściciela w 3.2): od połowy energii odpoczynek trwał kilka razy dłużej niż zmęczenie.
- **Szybszy odpoczynek bez szybszego męczenia** (3.2): przy `recovery` 1,86 i `reserve` 8 zmęczenie znika. Na ścianie prób nikt nie odpada bez odpoczynku.
- **Dłoń bliżej barku niż 28 cm albo dalej niż 28 cm** (3.2, od 26 do 29) i **inna prędkość przy barku niż 0,45** (od 0,35 do 0,75): więcej wygiętych nadgarstków i skoków.
- **Mocniejsze trzymanie ciała pod złożoną ręką** (3.2, waga 24–30, próg 2,5 cm) i to samo przy zwisającej drugiej ręce: zwis na jednej ręce traci równowagę.
  Wyłączone przy dwóch rękach na jednym chwycie: łokcie na oblakach gorsze, a zmiana rąk bez różnicy.
- **Ściana, która wypycha łokieć na zewnętrzną stronę,** i **kara za łokieć przed klatką** (3.2): bez zysku, za to więcej skoków.
- **Dłoń, która najpierw idzie w bok pod barkiem, a potem w górę** (3.2): łokieć dłużej po złej stronie (9,2 s zamiast 6,6 s na 42 przejściach).
- **Mocniejsza kara za wygięty nadgarstek** (3.2, waga 40 albo bez marginesu 5°): stawy skaczą o 5,5 cm.
- **Stopnie przesuwane w dół zamiast w górę,** gdy kolidują z chwytem (4.7): na start Sprintu wchodzi 1 z 12 losowych kolejności zamiast 6.
- **Stopnie rzędu po pojedynczych chwytach niżej o 20–40 cm** (4.7): kolano dalej przeskakuje, a gracz nie sięga do następnego chwytu.
- **Stopa 1,4 m pod następnym chwytem przy chwytach co 50 cm** (4.7): nikt nie przechodzi. Przy chwytach co 35–40 cm dobre jest 1,55 m, a 1,6 m już nie.
- **Kara za biodra poniżej stóp** w planie bioder (C19): kolano skacze najwyżej o 9 cm zamiast 30, ale przerwę na Sprincie da się przejść bez skoku, a na stromym oblaku łokieć stoi przed klatką 11 s.
  Włączona tylko ze stopą w powietrzu nic nie daje (skoki do 41 cm).
- **Odsuwanie całego ciała od ściany w kucaku** (3.14, w planie bioder). Miednicę cofa dziś sama poza.
  - Dla każdego kucaka: przerwę na skok da się przejść bez skoku, a pająk jest tańszy i nie spada.
  - Tylko dla głębokiego albo z mniejszą wagą: ciało wstaje, a dłoń w drodze wygina się o 97°.
  - Bez premii za wstawanie: na stromym oblaku łokieć stoi przed klatką do 19 s, a jedno przejście kończy się upadkiem.
  - Tylko na chwytach dalekich od granicy: pająkowi już nie pomaga.
- **Kolano skierowane mocniej na bok** (3.14): bliżej ściany jest lżej, więc przerwę na skok da się przejść bez skoku. Jako sam wygląd częściej utyka poza zakresem.
- **Ściana, która pcha kolano jeszcze wolniej** (C19, `KneePushedByWall` 1 zamiast 1,5): kolano wchodzi 6–10 cm w ścianę. Przy 2 skacze o 15 cm zamiast 13.
- **Stopa omijająca biodro także w trakcie stawiania** (C19): w kilku scenach lepiej, w siatce 60 trudnych póz prawie bez zmian.
- **Blokowanie zbyt bliskiego chwytu** (etap 1): psuło ruch. Zamiast tego odwraca się nadgarstek.
