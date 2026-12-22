# Jak działa fizyka wspinaczki w Cairn

Stan na 2026-12-21. Cairn (The Game Bakers) wyszedł 29 stycznia 2026 i jest zrobiony w **Unity** [U].

Studio nie opublikowało kodu ani wzorów. Poniżej jest to, co twórcy powiedzieli wprost, oraz to, co
widać w grze. Wszystko, co sami z tego wyprowadzamy, jest w [dokumencie 02](02-fizyka-w-naszej-grze.md).

**Pewność:** 🟢 twórca wprost, tekst przeczytany w całości · 🟡 poradnik, wiki, gracz albo artykuł znany
tylko ze streszczenia wyszukiwarki · 🔴 nie wiadomo.

Najważniejsze dla nas są sekcje 1, 5 (liczby z trybu debug), 7 (na co skarżą się gracze) i 10 (druga gra, która
wybrała inną drogę).

## 1. Najważniejsze: dwa współpracujące algorytmy

🟢 Emeric Thoa, dyrektor kreatywny [P]:

> Cairn's climbing system relies on two "big algorithms" that work together. One controls the
> character's movements. (…) This is called "IK" (inverted kinematics), but it's very advanced.
> The other algorithm calculates the effort required for these movements, the forces involved in
> relation to the orientation of the holds and the direction of the push. This determines whether
> you get tired, slip, or fall.

| | Mózg 1: ruch ciała | Mózg 2: wysiłek i stabilność |
|---|---|---|
| Pytanie | Jak ułożyć ciało, gdy dłoń idzie tam, gdzie wskazuje gałka? | Ile to kosztuje i czy się utrzyma? |
| Mechanizm | IK całego ciała i animacja proceduralna 🟢 [P][G] | Siły względem orientacji chwytu i kierunku pchania 🟢 [P] |
| Wynik | Poza | Zmęczenie, poślizg, upadek 🟢 [P] |

- 🟢 **Ruch idzie łańcuchem.** Gałka przesuwa dłoń, ta ciągnie łokieć i bark, a przy dalszym ruchu
  biodra, kolano i stopę [P]. 🟢 Potem obracają się biodra, a zbyt
  daleki sięg może nawet oderwać stopę od chwytu [D].
- 🟢 **Ruch na ścianie liczy kod, ale animacje pomagają.** Thoa mówi „There is no human-made animation" [G].
  Główny animator doprecyzowuje: kod tworzy *większość* ruchu, a programiści mieszają go z jego animacjami.
  Dają one „visual DNA": napięcie mięśni, oddech, przenoszenie ciężaru [A].
- 🟢 Drugi algorytm nazywają „stability solver". Śledzi obciążenie każdej kończyny i to, co się stanie,
  jeśli się nią ruszy [D].
- 🟡 **Kolejność ruchu:** najpierw rusza się sama kończyna, a reszta ciała stoi. Dopiero gdy skończy się jej
  zasięg, a gracz dalej ciągnie, pozostałe kończyny przesuwają ciało [W].
- 🟢 **Styl to parametry ciała, nie osobny system.** W DLC doszedł Marco: „He's not as flexible as Aava, but
  he has strong arms. His climbing style will change how you see some of Kami's routes" [N2].
- 🟢 Animator przygotował też animacje **referencyjne** dla programistów, a limity zgięcia stawów pilnują
  wiarygodności póz [A].
- 🟢 Skrócono czas reakcji rigu kosztem realizmu, bo opóźnienie po wciśnięciu przycisku psuło
  poczucie kontroli [A].

**Czego to nie oznacza:** żadne źródło nie mówi, że Cairn steruje ragdollem na silnikach stawów. Określenia
„complete body simulation, the physics" [R] są ogólnikowe, a opis techniczny mówi o IK i osobnym rachunku sił.

## 2. Sterowanie

- 🟢 Założenie od pierwszego dnia: **jedna gałka + jeden przycisk** [P].
- 🟢 Pętla: gra wybiera kończynę → lewa gałka ją przesuwa → przycisk (X / □) chwyta → gra wybiera
  następną. B / ○ cofa ostatni ruch [S].
- 🟢 **Automatyczny wybór** opiera się na dwóch rzeczach: „based on how much weight each of them are holding
  and your posture" [F].
- 🟢 Po premierze twórcy doprecyzowali: automat „will always pick the limb holding the least amount of
  weight/contributing the least amount to your grip" [F2]. 🟡 Nie patrzy przy tym na jakość chwytu [W].
- 🟢 Około **połowa graczy demo chciała wybierać kończynę sama** [N]. Studio dodało cztery tryby ręczne:
  przyciski frontowe, przyciski tylne, WASD i ćwiartki gałki [B].
- 🟢 Po premierze Thoa mówi, że sterowanie ręczne jest ważne „for a minority of players" [D]. Oba tryby są więc
  potrzebne: automat na wejście, ręczny dla wprawnych.
- 🟢 Tryb ręczny: przytrzymaj RB / R1 i wskaż kończynę gałką [S]. PlayStation Blog podaje prawą gałkę [PS],
  Shacknews lewą [S].
- 🟡 **Lekcja z forum:** wybór według *położenia* kończyny na ekranie irytował i powodował upadki, gdy dłonie
  i stopy były blisko siebie. Gracze woleli stałe przypisanie do *części ciała* (góra-prawo = prawa ręka)
  albo osobny przycisk na kończynę, przytrzymany w ruchu i puszczany przy chwycie [L].
- 🟢 LB / L1 oddala kamerę, żeby zaplanować trasę [S][PS].

## 3. Chwyty

- 🟢 Można łapać się wszystkiego, co ma objętość: szczeliny, dziurki, krawędzi. Płaska ściana daleko nie zaprowadzi [P].
- 🟡 **Chwyty są oznaczone ręcznie, a nie wykrywane.** Anthony Beyer (technical art director): „all interesting
  cracks/holds are flagged manually in the Wall Editor. We can tell that an edge of the mesh can be grabbed in a
  certain way by a limb, it's a climbing configuration" [TG]. Czyli nawet Cairn trzyma chwyt jako **dane**.
- 🟢 Potwierdza to Autodesk: programiści zrobili w silniku narzędzie, które oznacza krawędzie jako typy chwytów
  (szczelina, półka, ściskacz) [A].
- 🟢 **Skalowanie psuło chwyty.** W pomniejszonej skale szczeliny były za małe na dłoń, a w powiększonej półka robiła
  się gładką powierzchnią. Studio dodało osobne warianty małe i duże, które skrypt podmienia sam [A].
- 🟡 Trasa musi być czytelna z daleka, „even at a 50M distance" [TG].
- 🟡 Jakość zależy też od ustawienia ciała: pionowa szczelina złapana bokiem trzyma świetnie, a ta sama złapana
  na wprost już nie [W].
- 🟢 **Jakość zależy od orientacji chwytu względem kierunku siły** [P], a nie od samego faktu trafienia.
- 🟢 Małe chwyty męczą szybciej. Pionowe szczeliny wyglądają dobrze, a męczą. Duże półki dają odpoczynek [PS].
- 🟢 **Jakość widać na dłoni:** palce zaciśnięte to chwyt, płaska dłoń to tylko oparcie i szybkie zmęczenie [PS].
- 🟢 Magnezja wzmacnia następne 12 chwytów rękami [PS].
- 🟢 Brązowa, gładka skała jest śliska, ma mniejsze chwyty i nie przyjmuje haków [PS].

## 4. Zmęczenie, stabilność, upadek

- 🟢 Kończyna drży, gdy jest źle ustawiona albo **ciężar jest źle rozłożony**. Zbyt długo w takiej pozycji
  = upadek [PS].
- 🟢 Nogi są silniejsze od rąk: lepiej się wypychać niż podciągać. Wysoko postawiona noga wydłuża zasięg
  ręki po tej samej stronie [S].
- 🟢 △ / Y strzepuje zmęczoną kończynę. Działa w solidnej pozycji. Zielony błysk oznacza dobry odpoczynek,
  żółty ostrzeżenie [PS].
- 🟡 Są dwa rodzaje stabilnej pozycji [K]: **oparcie o ścianę** (wystarczy równowaga nad jedną dobrą stopą) i
  **wiszenie w przewieszeniu** (trzy dobre chwyty: dwa nad ciałem, jeden pod). Cztery dobre chwyty mogą nie
  wystarczyć, jeśli są za blisko siebie albo ciało jest poza nimi.
- 🟢 Rozpieranie w kominie działa: „make sure to put pressure on both of the outside walls (…) The simulation does
  take into account that type of force" [F3].
- 🟢 Pośpiech prowadzi do złych chwytów i wyczerpania [PS].
- 🟢 Porażka narasta etapami i zawsze jest droga powrotu: strzepnij rękę, popraw pozycję, wbij hak.
  „We try to make sure we can always make a comeback from a failure" [T].
- 🟡 Dziennikarz opisuje to jako „pasek zdrowia" malejący wraz z naciskiem na ciało [G]. W grze nie ma jednak
  klasycznego paska, stan czyta się z ciała (poradniki).

## 5. Liczby z trybu debug

🟡 Jeden użytkownik wiki odczytał je z ukrytego podglądu programistów [WT][WB]. Nie potwierdziło ich studio, ale
to jedyne konkretne liczby, jakie znaleźliśmy:

| Co widać | Wartość |
|---|---|
| Ukryta stamina każdej kończyny | **ręka 12, stopa 10** |
| E (Effort) | wysiłek potrzebny do utrzymania pozy |
| C (Contributions) | ile dokłada każda kończyna |
| Tempo staminy | powyżej 0 rośnie, od −0,19 do 0 stabilnie, poniżej −0,20 spada |
| Jakość chwytu (Grip) | z premiami najwyżej **1,0** |
| Napój „Grip" / magnezja | premia do chwytu **+0,75 / +1,5**, nie sumują się. Magnezja daje też +3 staminy kończyn |
| Kontakt dłoni | 2 punkty na dłoń (pewnie kciuk i palce) |
| Odpoczynek na ścianie | czasem wystarczą 2 stabilne kończyny |
| Oceniane części ciała | tylko dłonie i stopy, kolano na skale nic nie daje |

**Co z tego wynika.** Struktura jest taka jak w naszym modelu: siła potrzebna do utrzymania pozy, rozdział na
kończyny, jakość chwytu od 0 do 1 i osobna energia każdej kończyny. Między odpoczynkiem a męczeniem się jest też
**strefa neutralna**, w której nic się nie zmienia.

🟢 Twórcy: „Each limb has its own grip, stamina, and pressure" (wpis studia na X, znany ze streszczenia).

## 6. Informacja zwrotna zamiast paska

Drżenie kończyn 🟢 [PS] · przyspieszający oddech 🟢 [PS] · krzyki i stęknięcia jako wskaźnik zmęczenia 🟢 [M] ·
wibracje pada 🟢 [G] · blaknące kolory 🟡 [V] · kwestie w rodzaju „I'm gonna slip" 🟡 [V] · opcjonalne
podświetlenie wybranej kończyny 🟢 [F] i efekt przy dobrym chwycie 🟢 [T].

## 7. Skargi graczy i odpowiedzi studia

To darmowa lista błędów, których możemy uniknąć:

| Problem | Co wiadomo | Dla nas |
|---|---|---|
| **Spam ruchów** | 🟢 „something we've been wrestling with through development. We want to strike a balance of the game giving you enough leniency to feel satisfying without encouraging tactics that don't feel in the spirit of the game" [F3] | W wyścigu każdy będzie się spieszył, więc to nasz problem numer jeden |
| **Automat wybiera złą kończynę** | 🟡 Najczęstszy temat na forum. Na łatwych odcinkach działa, w kryzysie zawodzi [F4] | Domyślnie ręczny wybór |
| **Brak sterowania biodrami** | 🟢 Prosili o to prawdziwi wspinacze. Studio: „we worry it would be a bit tough to incorporate hip movement without making things overcomplicated" [F5] | Szansa, żeby się wyróżnić. Zobacz [dokument 02](02-fizyka-w-naszej-grze.md), sekcja 6 |
| **Nie widać, czy chwyt jest dobry** | 🟡 Ciało zasłania chwyt. Poradniki każą włączyć „hold feedback", czyli biały kwadrat przy dobrym chwycie [K][W] | Sygnał jakości włączony od początku |
| **Opóźnione drżenie i oddech** | 🟡 Reagują z opóźnieniem w obie strony. Szybszy jest pulsujący wskaźnik serca [K] | W wyścigu sygnał musi być natychmiastowy |
| **Za karząca energia** | 🟢 Krótsze ściany z DLC dostały dodatkowy limit energii na całą wspinaczkę, żeby utrzymać napięcie [N3]. Dwa tygodnie później studio go złagodziło: „It should feel less punitive, especially when holding on smooth surfaces" [N1] | Na krótkiej ścianie sama energia kończyn może nie dać napięcia. Zacząć łagodnie |
| **Ściany treningowe nie uczą** | 🟡 Gracze utykali na ścianach 4–8 bez wyjaśnienia techniki [F7] | Każda plansza uczy jednej rzeczy |

🟢 Tryb wyścigu nie jest obcy tej fizyce: studio robiło konkursy speedrunów i dodało do demo **duchy** innych
graczy („You'll be able to race the best") [N4].

## 8. Realizm kontra zabawa

- 🟢 Cel to „the sensations of climbing", a nie „realism at all costs" [P].
- 🟢 Bardziej realistyczne ograniczenie gibkości było **mniej zabawne i bardziej karzące**, więc je poluzowano.
  Dalej trzeba jednak trzymać pozycję, która „feels correct" [T].

### Synchronizacja obrazu z rozgrywką

🟢 Z artykułu na blogu Unity o skale, w którą nie da się wbić haka [U]:

- Rozgrywka i shader muszą czytać **te same dane**. Osobne obliczenia dawały widoczne przesunięcie na krawędziach.
- Test idealnie dokładny okazał się **niesprawiedliwy**. Studio sprawdza kilka punktów wokół gracza i bierze
  najbliższy poprawny. Ta sama zasada pasuje do celowania w chwyty.

## 9. Koszt i ryzyko

- 🟢 Ponad 3 lata badań i rozwoju samego systemu [N], około 25 osób [G] w szczycie, 15 w stałym składzie [A].
- 🟢 „Each time we improve something, we break something elsewhere". Zadanie na tydzień zajmowało 6–12 razy dłużej [GR].
- 🟢 Zaczęli od prototypu postaci, kawałków ściany i udawanego nagrania z gry („fake game footage") [A].
- 🟢 Animator nagrywał sam siebie na linie i na regałach jako wzór ruchu [A]. Możemy zrobić to samo na ściance.
- 🟢 Równie trudne jak postać były skały, po których da się wspinać: ponad 2 lata szukania formuły [P].

Wniosek: nie kopiujemy „wspinaczki po czymkolwiek". Ścianka na siłowni z gotowymi chwytami omija tę drugą,
bardzo drogą połowę problemu.

## 10. Druga gra: New Heights i przeciwna decyzja

🟢 New Heights (Wikkl Works, też Unity) to jedyna inna gra z tak szczegółową wspinaczką i jedyna, której autorzy
opisali technikę krok po kroku [NH1][NH2]. Wniosek mieli **odwrotny niż my**, więc trzeba go znać:

1. Zaczęli od IK i animacji. Postać była „snappy and responsive", ale „felt like it was floating instead of
   climbing. The character lacked 'weight'" i nigdy nie traciła równowagi.
2. Przeszli na **aktywny ragdoll**. IK liczy pozę wzorcową, a siły fizyczne dociągają do niej ragdoll.
3. 🟢 Tułów niosą cztery cele, po jednym na bark i biodro, każdy z budżetem energii w dżulach. Część budżetu (w przykładzie
   20%) gasi obecną prędkość, reszta porusza ciałem. Wcześniejsza wersja zerowała prędkość co klatkę, ale wtedy postać
   ignorowała grawitację i wyglądało to nienaturalnie [NH3].
4. 🟢 **Oparcie** kończyny od 0 do 1 to zgodność kierunku chwytu z siłą, której potrzebuje ciało (ruch plus grawitacja). Premię
   dają chwyty naprzeciw siebie (ściskanie, komin), a karę dźwignia, czyli odległość barku lub biodra od linii siły [NH4b].
5. 🟢 **Puszczanie pojedynczych kończyn myliło graczy.** Najpierw każda kończyna ślizgała się osobno, gdy nacisk przekraczał oparcie.
   Po testach zastąpili to jednym progiem dla całego ciała: poniżej niego ubywa staminy, a po jej wyczerpaniu postać spada [NH4b].
6. 🟢 W 2026 roku i tak przebudowali cały system, żeby był „much more consistent, flexible, realistic, performant
   and user friendly" [NH4].

🟡 Gracze obu gier: New Heights daje więcej kontroli nad ciałem, ale częściej się psuje, a chwyty w Cairn łatwiej
odczytać [F6].

**Co z tego bierzemy:** ostrzeżenie. IK bez wyczuwalnego ciężaru wygląda jak lewitacja. Cairn pokazuje, że da się
to pokonać rachunkiem sił, więc zostajemy przy tej drodze, ale „czy czuć ciężar" jest warunkiem przejścia
pierwszego etapu ([dokument 02](02-fizyka-w-naszej-grze.md), sekcja 2, i [roadmapa](../ROADMAP.md)).

## 11. Badania naukowe

🟢 Naderi i in. (Aalto, 2019) symulowali wspinacza **w Unity**, ucząc go przez ML-Agents [AA]: 1,75 m, 70 kg,
15 kości, chwyty jako kule 15 cm z przegubem kulowym. Ruch jest poprawny, gdy trzyma co najmniej jedna ręka,
odległości między kończynami mieszczą się w zasięgu ciała, a zmieniają się najwyżej dwie kończyny naraz.
Przydatne jako reguły poprawności i jako trop, gdybyśmy chcieli przeciwnika AI.

🟡 W robotyce wspinaczkowej równowagę liczy się jako optymalizację sił w stożkach tarcia. Przy ponad trzech
punktach podparcia rozkład sił jest niejednoznaczny ([arXiv 2106.07127](https://arxiv.org/pdf/2106.07127)),
więc trzeba dodać kryterium wyboru, np. najmniejszy wysiłek. Tak robi nasz model.

## 12. Czego nie wiemy 🔴

Wzorów na wysiłek i jakość chwytu · metody IK (analityczna, iteracyjna, optymalizacja) · tego, czy i gdzie używany
jest PhysX lub ragdoll · dokładnego progu, przy którym kończyna puszcza. Nie znaleźliśmy prezentacji technicznej
studia (np. z GDC). Wideo „Cairn Doesn't Have Animations It has Math-Based Movements" (wywiad z Thoą i Audrey
Leprince) istnieje, ale nie mamy jego treści: [YouTube](https://www.youtube.com/watch?v=fsrsHbJzsvA).

## Źródła

Przeczytane w całości:

- **[D]** [GameDaily: How Cairn Makes Every Climb Feel Like Life or Death](https://gamedaily.com/news/how-cairn-makes-every-climb-feel-like-life-or-death) i **[A]** [Autodesk: How The Game Bakers Reached New Heights](https://www.autodesk.com/blogs/media-and-entertainment/cairn-autodesk-maya/) (tekst wkleił właściciel projektu, strony blokują automaty)
- **[P]** [Point'n Think, wywiad z Emerikiem Thoa](https://www.pointnthink.fr/en/emeric-thoa-cairn-2/) (najważniejsze)
- **[G]** [Game Developer: „vertical Death Stranding"](https://www.gamedeveloper.com/design/cairn-s-manual-climbing-system-is-like-a-vertical-death-stranding-)
- **[U]** [Unity Blog: No-Piton Surfaces, Anthony Beyer](https://unity.com/blog/cairn-technical-art-rendering-gameplay-rock-materials)
- **[PS]** [PlayStation Blog: 8 advanced climbing tips](https://blog.playstation.com/2026/01/29/cairn-8-advanced-climbing-tips-to-make-it-to-the-summit/)
- **[GR]** [GamesRadar+](https://www.gamesradar.com/games/action/climbing-is-in-itself-a-game-with-rules-everybody-knows-cairns-tense-strategic-ascents-are-making-our-palms-sweat/) · **[T]** [TechRadar](https://www.techradar.com/gaming/cairn-climbing-game-interview) · **[N]** [NAG](https://www.nag.co.za/2025/01/28/cairn-interview-scaling-emotional-and-physical-peaks/)
- **[B]** [The Game Bakers: aktualizacja demo](https://www.thegamebakers.com/cairn-demo-update-february-2025/) · **[F]** [Steam: Demo FAQ](https://steamcommunity.com/app/1588550/discussions/0/4631485554953906402/) · **[L]** [Steam: wątek o wyborze kończyn](https://steamcommunity.com/app/1588550/discussions/0/601895436993706948/)
- **[S]** Shacknews: [jak się wspinać](https://www.shacknews.com/article/147628/how-to-climb-cairn), [sterowanie](https://www.shacknews.com/article/147627/cairn-controls-pc-keybindings) · **[V]** [VDGMS](https://www.vdgms.com/guides/cairn-top-20-tips-and-tricks)
- **[M]** [PreMortem Games](https://premortem.games/2025/12/08/shout-to-the-top-in-the-game-bakers-gorgeous-survival-climber-cairn/) · **[R]** [Gamereactor](https://www.gamereactor.eu/the-game-bakers-on-cairns-full-body-climbing-simulation-its-really-the-same-as-pro-climbing-but-dont-try-it-at-home-1433523)

- **[W]** Cairn Wiki: [Climbing](https://cairn.wiki.gg/wiki/Climbing) · **[WT]** [Talk:Climbing, „Debug Mode Findings"](https://cairn.wiki.gg/wiki/Talk:Climbing) · **[WB]** [Boosts](https://cairn.wiki.gg/wiki/Boosts)
- **[TG]** [TheGamer o wpisie Anthony'ego Beyera na ArtStation](https://www.thegamer.com/cairn-every-rock-hand-placed-no-procedural-generation/)
- **[K]** Poradnik na Steam: [„Unsolicited Advice"](https://steamcommunity.com/sharedfiles/filedetails/?id=3666783115) (najlepszy opis stabilnych pozycji)
- Odpowiedzi studia na forum Steam: **[F2]** [wybór kończyny](https://steamcommunity.com/app/1588550/discussions/0/569303380162427061/) · **[F3]** [komin i spam](https://steamcommunity.com/app/1588550/discussions/0/597386590728236305/) · **[F5]** [biodra](https://steamcommunity.com/app/1588550/discussions/0/569302217694146595/)
- Wątki graczy: **[F4]** [automatyczny wybór](https://steamcommunity.com/app/1588550/discussions/0/568179710393177391/) · **[F6]** [Cairn a New Heights](https://steamcommunity.com/app/1588550/discussions/0/765183962306890722/) · **[F7]** [ściany treningowe](https://steamcommunity.com/app/1588550/discussions/0/737035830380665443/)
- Aktualności Cairn na Steam: **[N1]** 1.1.627 (13.11.2026) · **[N2]** „Explore Kami freely" (30.10.2026) · **[N3]** zapowiedź DLC (20.09.2026) · **[N4]** „Demo Ghost Update" (30.09.2025)
- New Heights na Steam: **[NH1]** [część 1](https://store.steampowered.com/news/app/2179440/view/3658659836551228237) · **[NH2]** [część 2](https://store.steampowered.com/news/app/2179440/view/3650779172084924817) · **[NH4]** „Full Release" (2026)
- Blog New Heights: **[NH3]** [część 3, mięśnie ragdolla](https://newheightsgame.com/blog/how-we-created-our-climber-3-how-we-gave-muscles-to-our-ragdoll) · **[NH4b]** [część 4, liczenie oparcia](https://newheightsgame.com/blog/how-we-created-our-climber-4-calculating-support) (przeczytane 2026-12-22)

Przeczytany w części (założenia i metoda, bez wyników):

- **[AA]** [Naderi i in., A Reinforcement Learning Approach To Synthesizing Climbing Movements (PDF)](https://acris.aalto.fi/ws/portalfiles/portal/38172752/SCI_Naderi_A_Reinforcement.2019.pdf)
