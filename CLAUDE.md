# Climbing Simulator

Gra na PC, sterowana padami, w Unity. Dwie osoby spotykają się przy ściankach na siłowni i ścigają się na
**podzielonym ekranie** (jak w It Takes Two): każdy ma swoją kamerę i swoją, identyczną ściankę. Kto pierwszy na górze, wygrywa.
Wspinaczka wzorowana na **Cairn**: gracz przełącza się między kończynami i steruje każdą ręką i nogą osobno.
Gracze nie mogą sobie przeszkadzać. Postać będzie realistyczna.

**Etap: Unity z planszami testowymi i szkieletem postaci** (P1 i P9 czekają na ocenę właściciela na padzie). Dalej: wyścig → grafika na samym końcu.
Długością ścianki i liczbą rund na razie się nie zajmujemy.

Z użytkownikiem rozmawiamy po polsku. Dokumenty po polsku, nazwy w kodzie po angielsku.

**Nie masz pewności, na jakim etapie jesteśmy albo co robić dalej? Zajrzyj do `docs/ROADMAP.md`.** Jest tam aktualny etap,
zadania i decyzje właściciela. Po skończonej pracy zaktualizuj ją w tym samym commicie.

## Skille

- **`climbing-physics`** (`.claude/skills/climbing-physics/`): jak ma działać fizyka. **Załaduj go przed każdą pracą** nad
  kończynami, IK, chwytami, siłami, zmęczeniem, upadkiem, sterowaniem wspinaczką lub budową ścianki.
- **`unity:using-unity`** (plugin Unity): indeks skilli Unity. Użyj go przed każdym zadaniem w Unity. Przy rozgrywce,
  odczuciach, dźwięku i menu sięgnij w nim po `craft-game-floors`.

Gdy oba pasują, o zachowaniu wspinaczki decyduje `climbing-physics`, a o technikaliach Unity skill Unity.

## Struktura

- `docs/ROADMAP.md`: etapy projektu, stan prac i decyzje właściciela.
- `docs/analiza/`: research i decyzje projektowe, spis w `docs/analiza/README.md`. Nowe analizy trafiają tutaj.
- `docs/analiza/modele/`: modele fizyki w Pythonie z testami, wzorce do portu na C#. Po każdej zmianie uruchom wszystkie trzy.
- Projekt Unity 6000.7.1f1 (URP) leży w katalogu głównym repo:
  - `Assets/Scripts/Core/`: solver sił, szkielet i symulacja wspinacza, bez `MonoBehaviour`. Testy w `Assets/Tests/EditMode/`.
  - `Assets/Scripts/Game/`: pad, chwyty, widok z kapsuł, kamera, podgląd do strojenia.
  - `Assets/Editor/TestBoardsBuilder.cs`: buduje scenę `TestBoards` z `BoardLayouts` (menu *Climbing → Rebuild Test Boards*).
    Nadpisuje scenę, więc układ plansz zmieniaj w `BoardLayouts`, a nie ręcznie.

## Zasady pracy

- Pliki `.meta` zawsze commitujemy razem z zasobem.
- Sesja w chmurze nie ma edytora Unity. Bez niego nie twierdź, że kod się kompiluje ani że działa. Powiedz, co trzeba sprawdzić na komputerze użytkownika.
- Otwarte pytania projektowe są w `docs/analiza/02-fizyka-w-naszej-grze.md`, sekcja 10. Nie rozstrzygaj ich po cichu.
