<div align="center">

<img src="Docs/images/logo.png" alt="Logo THE RPS" width="260">

# Rock Paper Scissors the Game

**Sieciowy pojedynek karciany dla dwóch graczy przy stole w kasynie, oparty na „kamień, papier, nożyce”.**

<sub>studio <b>THE DOORS</b></sub>

<br>

![Unity](https://img.shields.io/badge/Unity-6000.3.11f1-000000?style=for-the-badge&logo=unity&logoColor=white)
![Netcode](https://img.shields.io/badge/Netcode_for_GameObjects-2.13.3-E8590C?style=for-the-badge)
![Platforma](https://img.shields.io/badge/Platforma-Windows-0078D6?style=for-the-badge&logo=windows&logoColor=white)
![Gracze](https://img.shields.io/badge/Gracze-2_(PVP)-D4A44C?style=for-the-badge)

[English](README.md) · **Polski**

<br>

<img src="Docs/images/match_result.jpg" alt="Starcie przy stole w kasynie" width="900">

<br>

[O grze](#o-grze) · [Uruchomienie](#uruchomienie) · [Jak grać](#jak-grać) · [Poziomy](#poziomy) · [Struktura projektu](#struktura-projektu) · [Assety](#assety-i-pluginy) · [Zespół](#zespół)

</div>

---

## O grze

Dwóch graczy siedzi naprzeciw siebie przy stole w kasynie, każdy z własną talią. Większość kart to zwykły **kamień, papier i nożyce**, ale niektóre naginają zasady: **pistolet** bije wszystko, **zapałka** spala kartę przeciwnika, **trumna** przywraca kartę ze stosu odrzuconych.

Obaj gracze wybierają kartę w tym samym momencie. Dłonie 3D odliczają „kamień, papier, nożyce” i pokazują gest. Kto wygra starcie, zadaje obrażenia.

**Cel:** zbić HP przeciwnika do zera.

## Funkcje

- **Gra przez internet** na Unity Multiplayer Services i Relay. Bez przekierowywania portów; gracze nie muszą być w jednej sieci.
- **Wyszukiwarka serwerów** z listą otwartych stołów publicznych (nazwa, gracze, poziom), odświeżana co 5 sekund. Do stołów prywatnych dołącza się kodem.
- **Lobby z potwierdzaniem gotowości.** Tylko host może wystartować, i to dopiero gdy stół jest pełny, a wszyscy są gotowi.
- **Budowanie talii.** Co 3 rundy sklep daje 5 prywatnych ofert; można wymienić do 3 swoich kart.
- **Wojna przy remisie.** Obrażenia z remisów trafiają do puli, aż ktoś wygra.
- **3 poziomy** z innym HP, liczbą kart w ręce, czasem tury, obrażeniami i oświetleniem. Host wybiera poziom w lobby.
- **Podsumowanie meczu i głosowanie:** rewanż, następny poziom albo powrót do lobby.
- **Statystyki i ranking wygranych**, zapisywane lokalnie.
- **Czat** w lobby i w trakcie meczu, ze wskaźnikiem *pisze…*.
- **Rozgrzewka z botem**, offline.
- **Kasyno, które żyje:** animowane dłonie, ochroniarz wskazujący zwycięzcę, kamera obracana o 360° wokół stołu, efekty trafień i dźwięki.

## Zrzuty ekranu

<table>
  <tr>
    <td width="50%"><img src="Docs/images/menu.jpg" alt="Menu główne"><p align="center"><sub><b>Menu główne</b><br>kasyno w tle, ranking i statystyki po prawej</sub></p></td>
    <td width="50%"><img src="Docs/images/server_browser.jpg" alt="Wyszukiwarka serwerów"><p align="center"><sub><b>Wyszukiwarka serwerów</b><br>otwarte stoły i dołączanie kodem</sub></p></td>
  </tr>
  <tr>
    <td width="50%"><img src="Docs/images/match_declare.jpg" alt="Wybór karty"><p align="center"><sub><b>Wybór karty</b><br>ręka ułożona w wachlarz</sub></p></td>
    <td width="50%"><img src="Docs/images/sudden_death.jpg" alt="Poziom Sudden Death"><p align="center"><sub><b>Poziom 3: Sudden Death</b><br>czerwone światło, żar i tylko 15 HP</sub></p></td>
  </tr>
</table>

---

## Uruchomienie

### Wymagania

- Windows 10 lub 11, 64-bit
- Połączenie z internetem (sesje idą przez serwery Unity)
- Obaj gracze muszą mieć **tę samą wersję** gry

### Uruchomienie buildu

1. Pobierz plik ZIP z [Releases](../../releases) i rozpakuj go w całości do jednego folderu.
2. Uruchom `Rock Paper Scissors the Game.exe`.
3. Po krótkim intro pojawi się menu główne.

### Gra we dwóch

| Krok | Host | Gość |
|:---:|---|---|
| 1 | Wpisz nick w polu **PLAYER NAME** | Wpisz nick w polu **PLAYER NAME** |
| 2 | **HOST SESSION** → nazwa stołu → opcjonalnie **PRIVATE** → **CREATE TABLE** | **SERVER BROWSER** → kliknij stół albo wpisz jego kod i kliknij **JOIN** |
| 3 | Wybierz poziom strzałkami **< >** i kliknij **READY** | Kliknij **READY** |
| 4 | Kliknij **START**. Obaj gracze przechodzą do stołu w kasynie. | |

> **Wskazówka:** dwie kopie gry na jednym komputerze też mogą ze sobą zagrać, co przydaje się do testów.

### Gra z botem

Kliknij **WARM-UP VS BOT** w menu głównym. Internet nie jest potrzebny.

### Uruchomienie z projektu Unity

> [!NOTE]
> **Chcesz tylko zagrać?** Pobierz build z [Releases](../../releases). Ma w sobie wszystkie modele i dźwięki; poniższe kroki są potrzebne tylko do otwarcia projektu źródłowego.

Paczek z Asset Store i licencjonowanych dźwięków nie wolno udostępniać jako surowych plików, dlatego nie ma ich w repozytorium. Przed otwarciem projektu trzeba je dograć:

1. **Casino FREE - Low Poly Asset Pack** (ithappy): pobierz z [Asset Store](https://assetstore.unity.com/packages/3d/environments/casino-free-low-poly-asset-pack-393074) i zaimportuj przez **Window → Package Manager → My Assets**. Zaimportowany folder `ithappy` przenieś do `Assets/ThirdParty/`.
2. **Stylized - Simple Hands** (sametsylmz3d): pobierz z [Asset Store](https://assetstore.unity.com/packages/3d/characters/stylized-simple-hands-221297), zaimportuj tak samo i przenieś jego folder do `Assets/ThirdParty/SimpleHands`.
3. **Dźwięki:** pobierz siedem utworów z tabeli w sekcji [Dźwięki](#dźwięki) i zapisz je w `Assets/Sounds` jako pliki MP3 z dokładnie tymi nazwami, np. `click.mp3`. Utwory z Artlist wymagają subskrypcji Artlist; te z Pixabay są darmowe. Ich pliki `.meta` są już w repozytorium, więc Unity samo je podepnie.

Potem:

1. Otwórz projekt w **Unity 6000.3.11f1** przez Unity Hub.
2. Otwórz scenę `Assets/Scenes/Main_Menu` i kliknij **Play**.
   Play w scenie `RPS` uruchamia szybki mecz testowy z botem.
3. Build: **File → Build Profiles → Windows → Build**. W buildzie są sceny `Main_Menu` (0) i `RPS` (1).

Projekt jest połączony z naszym projektem w Unity Cloud. Jeśli otwierasz go na innym koncie Unity, podłącz go do własnego projektu w **Edit → Project Settings → Services**, inaczej sesje i Relay nie zadziałają.

---

## Jak grać

### Sterowanie

| Akcja | Klawisz / mysz |
|---|---|
| Wybór / zagranie karty | Lewy przycisk myszy na karcie, potem przycisk akcji |
| Obrót kamery | Prawy przycisk myszy + przeciągnięcie |
| Przybliżenie | Kółko myszy |
| Powrót na swoje miejsce | `R` albo środkowy przycisk myszy |
| Czat | `Enter` |

### Runda krok po kroku

```mermaid
flowchart LR
    A[Rozdanie kart] --> B[Wymiana kart]
    B --> C[Wybór karty]
    C --> D[Odliczanie i odsłonięcie]
    D -->|remis| E[Wojna: obrażenia do puli]
    E --> C
    D -->|trafienie| F{HP = 0?}
    F -->|nie| G{Co 3. runda}
    G -->|tak| H[Sklep]
    G -->|nie| C
    H --> C
    F -->|tak| I[Podsumowanie i głosowanie]
```

1. **Rozdanie i wymiana.** Dostajesz rękę i raz możesz wymienić karty, które Ci nie pasują.
2. **Wybór.** Obaj gracze w tajemnicy wybierają kartę, na czas.
3. **Starcie.** Najpierw działają efekty specjalne, potem symbole: kamień bije nożyce, nożyce biją papier, papier bije kamień, a pistolet bije wszystko. Karta bez symbolu przegrywa z każdym symbolem, ale jej efekt i tak działa.
4. **Wojna.** Przy remisie gracie jeszcze raz, a obrażenia trafiają do puli.
5. **Sklep.** Co 3 rundy dostajesz 5 prywatnych ofert i możesz wymienić do 3 swoich kart. Karta oddana z ręki jest zastępowana losowym dobraniem z talii.

Mecz kończy się, gdy HP któregoś gracza spadnie do zera.

### Karty

| Karta | Rodzaj | Działanie |
|---|---|---|
| **Rock**, **Paper**, **Scissors** | Podstawowa | Klasyczne symbole, 5 obrażeń |
| **Pistol** | Specjalna | Bije każdy symbol, 5 obrażeń |
| **Match** | Specjalna | Spala kartę przeciwnika na stałe; jej efekt nie działa |
| **Shuffle** | Specjalna | Wtasowuje stos odrzuconych z powrotem do talii |
| **Eye** | Specjalna | Pokazuje rękę przeciwnika |
| **Coffin** | Specjalna | Zagrywa kartę wybraną ze swojego stosu odrzuconych |
| **Bigger Rock**, **Harder Paper**, **Sharper Scissors** | Ulepszona | Klasyczne symbole, 10 obrażeń |
| **Double Barreled Pistol** | Ulepszona | Bije każdy symbol, 10 obrażeń |
| **Shuffle & Draw** | Ulepszona | Jak Shuffle, potem dobiera 1 kartę |
| **Laser Eye** | Ulepszona | Pokazuje rękę przeciwnika i wyrzuca z niej wybraną kartę |

Talia startowa ma karty podstawowe i część specjalnych. Karty ulepszone, Coffin i Laser Eye są dostępne tylko w sklepie.

---

## Poziomy

| # | Poziom | HP | Ręka | Czas tury | Obrażenia | Nastrój |
|:---:|---|:---:|:---:|:---:|:---:|---|
| 1 | **Classic** | 30 | 4 | 30 s | ×1 | ciepłe światło, kurz w powietrzu |
| 2 | **High Stakes** | 50 | 4 | 25 s | ×2 | złote światło, spadający brokat |
| 3 | **Sudden Death** | 15 | 3 | 15 s | ×1 | czerwone światło, żar, bicie serca, stłumiona muzyka |

Host wybiera poziom startowy w lobby. Po poziomie 3 **NEXT LEVEL** wraca do poziomu 1.

## Koniec meczu

Gdy HP gracza spadnie do zera, gra zatrzymuje się u obu graczy i pokazuje **VICTORY**, **DEFEAT** albo **DRAW**, a potem podsumowanie: wynik serii, pozostałe HP każdego gracza, wygrane starcia, zadane obrażenia, największe trafienie, zagrane i spalone karty, a także liczbę rund i remisów oraz czas meczu.

Potem obaj gracze głosują. Opcja przechodzi tylko wtedy, gdy obaj wybiorą to samo:

| Przycisk | Efekt |
|---|---|
| **REMATCH** | Nowy mecz na tym samym poziomie |
| **NEXT LEVEL** | Nowy mecz na następnym poziomie |
| **BACK TO LOBBY** | Obaj gracze wracają do lobby tego samego stołu |
| **MAIN MENU** | Wyjście bez głosowania |

Gdy przeciwnik wyjdzie w trakcie meczu, wygrywasz walkowerem.

---

## Struktura projektu

```text
Assets/
├── Art/            animacje, karty, czcionki, materiały, sprite'y UI
├── Data/           biblioteka grafik kart
├── Prefabs/        NetworkManager, karta
├── Resources/      dźwięki wczytywane w grze, ustawienia Unity Player Accounts
├── Scenes/         Main_Menu, RPS
├── Scripts/
│   ├── Audio/          muzyka, efekty dźwiękowe, głośność
│   ├── Cards/          baza kart, zasady, talia gracza
│   ├── Gameplay/       pętla gry, poziomy, bot, statystyki
│   ├── Networking/     sesje, lobby, Relay, czat, nick
│   ├── Presentation/   stół 3D: kamera, dłonie, ochroniarz, nastrój poziomu, scena menu
│   └── UI/             menu, HUD, karty, czat, okna dialogowe, efekty
├── Sounds/         dźwięki (plików MP3 nie ma w repo, patrz Uruchomienie z projektu Unity)
└── ThirdParty/     Casino Free (ithappy), Simple Hands (nie ma ich w repo)
Docs/images/        zrzuty ekranu do tego README
```

Host jest autorytatywny: trzyma obie talie i obie ręce, a każdy klient dostaje tylko swoją rękę, więc nikt nie podejrzy kart przeciwnika.

---

## Assety i pluginy

### Grafika i modele 3D

| Asset | Gdzie w projekcie | Do czego |
|---|---|---|
| [**Casino FREE**](https://assetstore.unity.com/packages/3d/environments/casino-free-low-poly-asset-pack-393074) od ithappy (Unity Asset Store) | `Assets/ThirdParty/ithappy/Casino_Free` | Sala kasyna: stoły, automaty, wystrój, efekty |
| [**Stylized - Simple Hands**](https://assetstore.unity.com/packages/3d/characters/stylized-simple-hands-221297) od sametsylmz3d (Unity Asset Store) | `Assets/ThirdParty/SimpleHands` | Dłonie graczy |
| Grafiki kart | `Assets/Art/Cards` | Rysowane ręcznie przez Krzysztofa Tocha |
| Sprite'y UI w stylu kasyna | `Assets/Art/UI/Casino` | Panele, ramki, żetony, poświaty ze skryptu generującego (patrz [Jak używaliśmy AI](#jak-używaliśmy-ai)) |

### Czcionki

| Czcionka | Źródło | Do czego |
|---|---|---|
| **Roboto** Bold | [Google Fonts](https://fonts.google.com/specimen/Roboto) | Teksty interfejsu i czatu |
| **Caveat Brush** | [Google Fonts](https://fonts.google.com/specimen/Caveat+Brush), SIL Open Font License 1.1 (`Assets/Art/Fonts/CaveatBrush/OFL.txt`) | Tytuły, napisy menu i HUD |

### Dźwięki

| Plik | Do czego | Źródło |
|---|---|---|
| `background_music` | Muzyka w tle | [Artlist: *Sky Lobby*](https://artlist.io/royalty-free-music/song/sky-lobby/6001809) |
| `select_card` | Wybór / zagranie karty | [Artlist: *Credit Card - Taking Out Of ATM 01*](https://artlist.io/sfx/track/credit-card---taking-out-of-atm-01/131182) |
| `click` | Kliknięcie przycisku | [Artlist: *Modern UI - Perfect Click*](https://artlist.io/sfx/track/modern-ui---perfect-click/77184) |
| `hit_effect` | Trafienie (utrata HP) | [Artlist: *Hit and Punch - Squishy Punch*](https://artlist.io/sfx/track/hit-and-punch---squishy-punch/59662) |
| `win_effect` | Wygrana meczu | [Pixabay: *Victory sound*](https://pixabay.com/sound-effects/film-special-effects-11l-victory-sound-with-t-1749487415737-357605/) |
| `defeat_effect` | Przegrana meczu | [Pixabay: *Violin Defeat*](https://pixabay.com/sound-effects/musical-violin-defeat-634223/) |
| `game_open` | Intro | [Pixabay: *Horn Stabs Entrance*](https://pixabay.com/sound-effects/musical-horn-stabs-entrance-14741/) |
| Dźwięki automatów | Automaty w sali | Z paczki Casino Free (ithappy) |

### Pakiety Unity

| Pakiet | Wersja | Do czego |
|---|:---:|---|
| Netcode for GameObjects | 2.13.3 | Synchronizacja stanu, RPC, wczytywanie scen |
| Multiplayer Services | 2.5.1 | Sesje, lobby, wyszukiwarka stołów, Relay |
| Authentication, Services Core | 3.8.0, 1.18.0 | Anonimowe logowanie do Unity Services |
| Multiplayer Play Mode | 2.0.2 | Testy dwóch graczy w edytorze |
| Multiplayer Tools, Multiplayer Center | 2.2.12, 1.0.1 | Diagnostyka sieci |
| Input System | 1.19.0 | Obsługa wejścia |
| uGUI, TextMesh Pro | 2.0.0 | Interfejs i teksty |
| AI Navigation | 2.0.17 | Z szablonu projektu |
| Unity Version Control | 2.11.4 | Kontrola wersji (Plastic SCM) |
| Unity AI Assistant | 2.23.0-pre.1 | Jego serwer MCP łączy edytor z Claude Code |

---

## Zespół

<table>
  <tr>
    <td align="center" width="33%"><h3>Paweł Gałka</h3><sub>Programowanie · UI</sub></td>
    <td align="center" width="33%"><h3>Henryk Mucek</h3><sub>Programowanie · Grafika 2D i 3D · Audio · Animacje · VFX</sub></td>
    <td align="center" width="33%"><h3>Krzysztof Toch</h3><sub>Fabuła · Research · Teksty · Wybór dźwięków i muzyki · Grafiki kart</sub></td>
  </tr>
</table>

## Jak używaliśmy AI

Pracowaliśmy z **Claude Code** (Anthropic), podłączonym do edytora Unity przez serwer MCP z Unity AI Assistant. Gra jest nasza: projekt, zasady i karty, wygląd oraz kod rozgrywki, sieci i interfejsu. AI używaliśmy do konkretnych zadań, przy których oszczędzało nam czas:

- **Generator sprite'ów.** AI napisało skrypt edytora, który generuje sprite'y UI w stylu kasyna (żetony, ramki, poświaty), i wygenerowało nim te sprite'y.
- **Testy rozgrywki.** AI uruchamiało grę w edytorze, rozgrywało mecze i robiło zrzuty ekranu, dzięki czemu mogliśmy sprawdzać menu, przebieg gry i przypadki brzegowe bez ręcznego przeklikiwania każdego z nich.
- **Debugowanie i przegląd kodu.** Prosiliśmy je o przejrzenie naszego kodu i pomoc w szukaniu błędów. Kilka drobnych poprawek pochodzi od niego; każdą sprawdzaliśmy w grze.
- **Porządki w projekcie.** Znalazło nieużywane assety i inne pozostałości, po czym je usunęło. Projekt schudł o około 100 MB.
- **Projektowanie UI.** Pomagało nam projektować interfejs i dopracować bardziej skomplikowane elementy UI, żeby całość wyglądała jak najlepiej.
- **Burza mózgów** nad mechanikami i wyglądem.
- **Dokumentacja.** To README zostało napisane z pomocą AI na podstawie naszych notatek, a potem przeczytane i poprawione przez nas.

---

## O repozytorium

- Projekt powstawał w **Unity Version Control (Plastic SCM)**. To repozytorium na GitHubie jest kopią gotowego projektu, dlatego nie ma w nim wcześniejszej historii commitów.
- Assety zewnętrzne (paczki z Asset Store, dźwięki i czcionki) należą do ich autorów i są używane na warunkach ich licencji.
- Paczek z Asset Store i plików dźwięków nie ma w repozytorium, bo ich licencje pozwalają na użycie w grze, ale nie na udostępnianie surowych plików. Build w Releases zawiera je wszystkie.
- Obie czcionki pochodzą z Google Fonts i można je swobodnie używać i udostępniać.

<div align="center">
<br>
<sub>✊ ✋ ✌️ &nbsp; <b>THE DOORS</b> · 2026</sub>
</div>
