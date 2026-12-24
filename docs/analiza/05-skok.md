# Skok na ścianie: pomiary i nasz model

Research z 2026-12-24 do podpunktu [3.12](../plans/etap-3/3.12-skok.md). Fakty ze źródeł są oddzielone od naszych decyzji. Wzory liczy i sprawdza
[jump_model.py](modele/jump_model.py). Jak działa kod, opisuje [skok](../development/physics/skok.md).

## 1. Co zmierzono u ludzi

**Skok z dwóch rąk i dwóch nóg w górę.** [Hugues, Oudar, Cahouet, Quaine 2025](https://mbj.episciences.org/articles/14571), CC BY 4.0, przeczytany w całości.
Siedem bardzo dobrych osób, start z prostych rąk i kolan ugiętych do 60°.

| | Pomiar |
|---|---|
| Wysokość dłoni nad chwytem startowym | 1,17 ± 0,14 m |
| Szczyt siły pionowej: ręce / nogi / razem | 0,84 / 1,57 / 2,26 ciężaru ciała |
| Średnia siła pionowa: ręce / nogi | 0,54 / 1,22 ciężaru ciała |
| Kto odrywa się pierwszy | stopy, u 6 z 7 osób, po 72% czasu wybicia. Ręce niosą wtedy jeszcze 23% ciężaru |

**Zapas wysokości.** Fuss i Niegl 2010 (znamy tylko streszczenia i cytowania, więc pewność średnia): udane skoki mają większą prędkość, niż trzeba. Dłoń łapie około 10 cm przed
najwyższym punktem, tuż zanim ciało stanie w powietrzu, i wtedy ręce dostają najmniej.

## 2. Jak robią to inne gry

- **Cairn:** poradniki sterowania wymieniają skok tylko przy chodzeniu i zeskoku. Na ścianie go nie ma, więc nasz skok **nie** jest odwzorowaniem Cairn.
- **New Heights:** ma skok (przytrzymaj, celuj, puść, a strzałka mówi, czy skok jest możliwy) i lekko przyciąga postać do chwytu. Według nieoficjalnej wiki w 2024 został
  osłabiony, bo w rankingach wygrywało samo skakanie. To ostrzeżenie dla nas.

## 3. Czego brakowało naszemu modelowi

**Oparcia stóp o ścianę.** Na dwóch klamach bez stóp solver nie znajdował równowagi (brakowało 0,15–0,28, granica to 0,08), bo ciężar jest przed dłońmi i nic nie odpychało
ciała od ściany. Prawdziwa osoba opiera wtedy stopy o ścianę. Dodaliśmy to: wisząca stopa dotyka ściany, a ściana ją tylko odpycha. **Tarcia nie ma**, więc stopa nie
niesie ciężaru i zasada „stopy tylko na oznaczonych polach" zostaje. Działa to tylko wtedy, gdy żadna stopa nie stoi na chwycie.

## 4. Nasz model

1. **Przysiad:** biodra schodzą tak nisko, jak pozwalają proste ręce i zgięte kolana. Droga wybicia to ok. 0,55 m.
2. **Wybicie:** przyspieszenie ogranicza słabsza z dwóch rzeczy: mięśnie (szczyt 2,26 ciężaru ciała, tym mniej, im szybciej ciało leci) i chwyty (solver sił).
3. **Same ręce:** gdy nogi są proste, stopy się odrywają, a ręce ciągną jeszcze chwilę. Nie unoszą ciężaru, więc ciało zwalnia, ale wolniej.
4. **Lot:** rzut ukośny, bez przyciągania do chwytu.
5. **Złapanie:** świeży chwyt ma 40% siły i dochodzi do pełnej w 0,3 s. O utrzymaniu decydują chwyt, zmęczenie i szarpnięcie.
6. **Cena:** skok na 1 m zabiera rękom 40% energii już w trakcie wybicia. Mięśnie pchają jeszcze z pełną siłą, ale chwyty liczą się jak po zapłaceniu, dlatego ze słabych chwytów
   skacze się krócej, a po doskoku ręce są słabsze.

**Podziału siły między ręce i nogi nie wpisujemy.** Wychodzi z solvera: 0,85 i 1,63 ciężaru ciała, pomiar mówi 0,84 i 1,57.

| Z modelu (Python) | Najwyższy zasięg |
|---|---|
| wypoczęta postać, klamy albo krawądki, stopnie | 1,10 m, czyli pewny skok na 1,0 m z zapasem 10 cm |
| stopy 25 cm wyżej (najlepsza pozycja) | 1,21 m |
| strome oblaki i małe stopnie / krawądki i stopy na gładkiej ścianie | 0,87 m / 0,85 m |
| pół przysiadu | 0,94 m |
| ręce na połowie sił / wszystko na połowie sił | 0,98 m / 0,82 m |

**Mięśnie są celowo słabsze niż w pomiarze.** Mięsień, który pcha do 13 m/s, daje 1,16 m, czyli tyle co zmierzone 1,17 m. U nas pcha do 10 m/s (`VMAX`). Właściciel wybrał ok. 1 m, żeby skok nie był sposobem na wszystko.

**Kto utrzyma się po skoku na 1 m, wisząc na dwóch rękach:**

| Siły w rękach przed skokiem | Utrzyma | Spadnie |
|---|---|---|
| pełne | klama, krawądka 20 mm, oba oblaki, szeroki ściskacz | mała krawądka, dziurki (na trzy palce w grze trzyma kilka sekund) |
| 70% | klama | wszystko inne |
| 50% | nic | wszystko |

Dwa skoki pod rząd bez odpoczynku kończą się więc upadkiem. Ręce odciąża dopiero postawienie stóp.

## 5. Decyzje (właściciel, 2026-12-24)

| Pytanie | Decyzja |
|---|---|
| Sterowanie | trzymasz A → przysiad, gałka celuje, puszczasz A → skok |
| Łapanie | postać łapie sama, jeśli naprawdę dosięga |
| Zasięg | ok. 1 m, z balansem |
| Rola | skrót na całej ścianie i 1–2 miejsca, które da się pokonać tylko skokiem |
