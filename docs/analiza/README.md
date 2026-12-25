# Dokumenty z analizy

Aktualny etap prac jest w [roadmapie](../ROADMAP.md).

| Plik | Co zawiera |
|---|---|
| [01-cairn-fizyka-wspinaczki.md](01-cairn-fizyka-wspinaczki.md) | Research: jak działa wspinaczka w Cairn, liczby z trybu debug, skargi graczy, porównanie z New Heights. Same ustalenia, ze źródłami i poziomem pewności. |
| [02-fizyka-w-naszej-grze.md](02-fizyka-w-naszej-grze.md) | Nasz projekt: decyzje, architektura, wzory, sterowanie, split-screen, kolejność prac, otwarte pytania. |
| [03-biomechanika.md](03-biomechanika.md) | Pomiary prawdziwych wspinaczy i porównanie z naszym modelem: rozkład sił, siła chwytu, zmęczenie. |
| [04-plansze-testowe-i-szkielet.md](04-plansze-testowe-i-szkielet.md) | Wymiary szkieletu i 11 plansz testowych na pierwszy etap w Unity, z wynikami symulacji. |
| [05-skok.md](05-skok.md) | Skok: pomiary u wspinaczy, inne gry, nasz model i decyzje właściciela. |
| [06-technika-wspinania.md](06-technika-wspinania.md) | Poprawna technika, najczęstsze błędy i to, ile mają kosztować w grze. |

**Modele** (`python3 plik.py`, potrzebne tylko numpy). Każdy sam sprawdza swoje założenia i jest wzorcem do portu na C#:

| Plik | Co liczy |
|---|---|
| [modele/effort_solver.py](modele/effort_solver.py) | Siły na kończynach, równowaga, jakość chwytu |
| [modele/fatigue_model.py](modele/fatigue_model.py) | Zmęczenie i odpoczynek jednej kończyny, siła zgiętej nogi |
| [modele/test_boards.py](modele/test_boards.py) | Wszystko razem: szkielet wspina się po planszach testowych |
| [modele/jump_model.py](modele/jump_model.py) | Skok: wybicie, lot, złapanie i cena |

Jak działa dzisiejszy kod i co w nim naprawiliśmy: [docs/development](../development/README.md).

Skrót do codziennej pracy to skill `climbing-physics` (`.claude/skills/climbing-physics/SKILL.md`).

**Zasady:** kolejny dokument dostaje następny numer i wiersz w tej tabeli. Fakty ze źródeł
oddzielamy od naszych decyzji. Gdy decyzja się zmienia, poprawiamy dokument i skill w tym samym commicie.
