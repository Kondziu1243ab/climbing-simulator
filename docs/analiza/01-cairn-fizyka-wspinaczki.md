# Jak działa fizyka wspinaczki w Cairn

Stan na 2026-12-21. Cairn (The Game Bakers) wyszedł 29 stycznia 2026 i jest zrobiony w **Unity** [U].

Studio nie opublikowało kodu ani wzorów. Poniżej jest to, co twórcy powiedzieli wprost, oraz to, co
widać w grze. Wszystko, co sami z tego wyprowadzamy, jest w [dokumencie 02](02-fizyka-w-naszej-grze.md).

**Pewność:** 🟢 twórca wprost, tekst przeczytany w całości · 🟡 poradnik, recenzja albo artykuł znany
tylko ze streszczenia wyszukiwarki · 🔴 nie wiadomo.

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
  biodra, kolano i stopę [P]. 🟡 Zbyt daleki sięg może oderwać stopę od chwytu [D].
- 🟢 **Brak ręcznych animacji na ścianie**: „There is no human-made animation" [G].
- 🟡 Drugi algorytm nazywają „stability solver". Śledzi obciążenie każdej kończyny i to, co się stanie,
  jeśli się nią ruszy [D].
- 🟡 Animator przygotował animacje **referencyjne** dla programistów, a limity zgięcia stawów pilnują
  wiarygodności póz [A].
- 🟡 Skrócono czas reakcji rigu kosztem realizmu, bo opóźnienie po wciśnięciu przycisku psuło
  poczucie kontroli [A].

**Czego to nie oznacza:** żadne źródło nie mówi, że Cairn steruje ragdollem na silnikach stawów. Określenia
„complete body simulation, the physics" [R] są ogólnikowe, a opis techniczny mówi o IK i osobnym rachunku sił.

## 2. Sterowanie

- 🟢 Założenie od pierwszego dnia: **jedna gałka + jeden przycisk** [P].
- 🟢 Pętla: gra wybiera kończynę → lewa gałka ją przesuwa → przycisk (X / □) chwyta → gra wybiera
  następną. B / ○ cofa ostatni ruch [S].
- 🟢 **Automatyczny wybór** opiera się na dwóch rzeczach: „based on how much weight each of them are holding
  and your posture" [F].
- 🟢 Około **połowa graczy demo chciała wybierać kończynę sama** [N]. Studio dodało cztery tryby ręczne:
  przyciski frontowe, przyciski tylne, WASD i ćwiartki gałki [B].
- 🟢 Tryb ręczny: przytrzymaj RB / R1 i wskaż kończynę gałką [S]. PlayStation Blog podaje prawą gałkę [PS],
  Shacknews lewą [S].
- 🟡 **Lekcja z forum:** wybór według *położenia* kończyny na ekranie irytował i powodował upadki, gdy dłonie
  i stopy były blisko siebie. Gracze woleli stałe przypisanie do *części ciała* (góra-prawo = prawa ręka)
  albo osobny przycisk na kończynę, przytrzymany w ruchu i puszczany przy chwycie [L].
- 🟢 LB / L1 oddala kamerę, żeby zaplanować trasę [S][PS].

## 3. Chwyty

- 🟢 Można łapać się wszystkiego, co ma objętość: szczeliny, dziurki, krawędzi. Płaska ściana daleko nie zaprowadzi [P].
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
- 🟢 Pośpiech prowadzi do złych chwytów i wyczerpania [PS].
- 🟢 Porażka narasta etapami i zawsze jest droga powrotu: strzepnij rękę, popraw pozycję, wbij hak.
  „We try to make sure we can always make a comeback from a failure" [T].
- 🟡 Dziennikarz opisuje to jako „pasek zdrowia" malejący wraz z naciskiem na ciało [G]. W grze nie ma jednak
  klasycznego paska, stan czyta się z ciała (poradniki).

## 5. Informacja zwrotna zamiast paska

Drżenie kończyn 🟢 [PS] · przyspieszający oddech 🟢 [PS] · krzyki i stęknięcia jako wskaźnik zmęczenia 🟢 [M] ·
wibracje pada 🟢 [G] · blaknące kolory 🟡 [V] · kwestie w rodzaju „I'm gonna slip" 🟡 [V] · opcjonalne
podświetlenie wybranej kończyny 🟢 [F] i efekt przy dobrym chwycie 🟢 [T].

## 6. Realizm kontra zabawa

- 🟢 Cel to „the sensations of climbing", a nie „realism at all costs" [P].
- 🟢 Bardziej realistyczne ograniczenie gibkości było **mniej zabawne i bardziej karzące**, więc je poluzowano.
  Dalej trzeba jednak trzymać pozycję, która „feels correct" [T].

## 7. Synchronizacja obrazu z rozgrywką

🟢 Z artykułu na blogu Unity o skale, w którą nie da się wbić haka [U]:

- Rozgrywka i shader muszą czytać **te same dane**. Osobne obliczenia dawały widoczne przesunięcie na krawędziach.
- Test idealnie dokładny okazał się **niesprawiedliwy**. Studio sprawdza kilka punktów wokół gracza i bierze
  najbliższy poprawny. Ta sama zasada pasuje do celowania w chwyty.

## 8. Koszt i ryzyko

- 🟢 Ponad 3 lata badań i rozwoju samego systemu [N], około 25 osób [G].
- 🟢 „Each time we improve something, we break something elsewhere". Zadanie na tydzień zajmowało 6–12 razy dłużej [GR].
- 🟢 Równie trudne jak postać były skały, po których da się wspinać: ponad 2 lata szukania formuły [P].

Wniosek: nie kopiujemy „wspinaczki po czymkolwiek". Ścianka na siłowni z gotowymi chwytami omija tę drugą,
bardzo drogą połowę problemu.

## 9. Badania naukowe

🟢 Naderi i in. (Aalto, 2019) symulowali wspinacza **w Unity**, ucząc go przez ML-Agents [AA]: 1,75 m, 70 kg,
15 kości, chwyty jako kule 15 cm z przegubem kulowym. Ruch jest poprawny, gdy trzyma co najmniej jedna ręka,
odległości między kończynami mieszczą się w zasięgu ciała, a zmieniają się najwyżej dwie kończyny naraz.
Przydatne jako reguły poprawności i jako trop, gdybyśmy chcieli przeciwnika AI.

🟡 W robotyce wspinaczkowej równowagę liczy się jako optymalizację sił w stożkach tarcia. Przy ponad trzech
punktach podparcia rozkład sił jest niejednoznaczny ([arXiv 2106.07127](https://arxiv.org/pdf/2106.07127)),
więc trzeba dodać kryterium wyboru, np. najmniejszy wysiłek. Tak robi nasz model.

## 10. Czego nie wiemy 🔴

Dokładnych wzorów i parametrów wysiłku · metody IK (analityczna, iteracyjna, optymalizacja) · sposobu
wykrywania chwytów na dowolnej skale · tego, czy i gdzie używany jest PhysX lub ragdoll · progów, przy których
kończyna puszcza. Nie znaleźliśmy prezentacji technicznej studia (np. z GDC).

## Źródła

Przeczytane w całości:

- **[P]** [Point'n Think, wywiad z Emerikiem Thoa](https://www.pointnthink.fr/en/emeric-thoa-cairn-2/) (najważniejsze)
- **[G]** [Game Developer: „vertical Death Stranding"](https://www.gamedeveloper.com/design/cairn-s-manual-climbing-system-is-like-a-vertical-death-stranding-)
- **[U]** [Unity Blog: No-Piton Surfaces, Anthony Beyer](https://unity.com/blog/cairn-technical-art-rendering-gameplay-rock-materials)
- **[PS]** [PlayStation Blog: 8 advanced climbing tips](https://blog.playstation.com/2026/01/29/cairn-8-advanced-climbing-tips-to-make-it-to-the-summit/)
- **[GR]** [GamesRadar+](https://www.gamesradar.com/games/action/climbing-is-in-itself-a-game-with-rules-everybody-knows-cairns-tense-strategic-ascents-are-making-our-palms-sweat/) · **[T]** [TechRadar](https://www.techradar.com/gaming/cairn-climbing-game-interview) · **[N]** [NAG](https://www.nag.co.za/2025/01/28/cairn-interview-scaling-emotional-and-physical-peaks/)
- **[B]** [The Game Bakers: aktualizacja demo](https://www.thegamebakers.com/cairn-demo-update-february-2025/) · **[F]** [Steam: Demo FAQ](https://steamcommunity.com/app/1588550/discussions/0/4631485554953906402/) · **[L]** [Steam: wątek o wyborze kończyn](https://steamcommunity.com/app/1588550/discussions/0/601895436993706948/)
- **[S]** Shacknews: [jak się wspinać](https://www.shacknews.com/article/147628/how-to-climb-cairn), [sterowanie](https://www.shacknews.com/article/147627/cairn-controls-pc-keybindings) · **[V]** [VDGMS](https://www.vdgms.com/guides/cairn-top-20-tips-and-tricks)
- **[M]** [PreMortem Games](https://premortem.games/2025/12/08/shout-to-the-top-in-the-game-bakers-gorgeous-survival-climber-cairn/) · **[R]** [Gamereactor](https://www.gamereactor.eu/the-game-bakers-on-cairns-full-body-climbing-simulation-its-really-the-same-as-pro-climbing-but-dont-try-it-at-home-1433523)

Przeczytany w części (założenia i metoda, bez wyników):

- **[AA]** [Naderi i in., A Reinforcement Learning Approach To Synthesizing Climbing Movements (PDF)](https://acris.aalto.fi/ws/portalfiles/portal/38172752/SCI_Naderi_A_Reinforcement.2019.pdf)

Tylko streszczenie z wyszukiwarki (strony odrzuciły pobranie), warto przeczytać ręcznie:

- **[D]** [GameDaily: How Cairn Makes Every Climb Feel Like Life or Death](https://gamedaily.com/news/how-cairn-makes-every-climb-feel-like-life-or-death)
- **[A]** [Autodesk: Cairn and Maya](https://www.autodesk.com/blogs/media-and-entertainment/cairn-autodesk-maya/)
