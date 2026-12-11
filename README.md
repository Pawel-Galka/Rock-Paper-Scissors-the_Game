<div align="center">

<img src="Docs/images/logo.png" alt="THE RPS logo" width="260">

# Rock Paper Scissors the Game

**An online card duel for two players at a casino table, built on rock-paper-scissors.**

<sub>by <b>THE DOORS</b></sub>

<br>

![Unity](https://img.shields.io/badge/Unity-6000.3.11f1-000000?style=for-the-badge&logo=unity&logoColor=white)
![Netcode](https://img.shields.io/badge/Netcode_for_GameObjects-2.13.3-E8590C?style=for-the-badge)
![Platform](https://img.shields.io/badge/Platform-Windows-0078D6?style=for-the-badge&logo=windows&logoColor=white)
![Players](https://img.shields.io/badge/Players-2_(PVP)-D4A44C?style=for-the-badge)

**English** · [Polski](README.pl.md)

<br>

<img src="Docs/images/match_result.jpg" alt="A clash at the casino table" width="900">

<br>

[About](#about-the-game) · [Getting started](#getting-started) · [How to play](#how-to-play) · [Levels](#levels) · [Project structure](#project-structure) · [Assets](#assets-and-plugins) · [Team](#team)

</div>

---

## About the game

Two players sit opposite each other at a casino table, each with their own deck. Most of it is the usual **rock, paper and scissors**, but some cards bend the rules: a **pistol** beats everything, a **match** burns the opponent's card, a **coffin** brings a card back from the discard pile.

Both players pick a card at the same time. Their 3D hands count down *"rock, paper, scissors"* and throw. Whoever wins the clash deals damage.

**Goal:** bring your opponent's HP down to zero.

## Features

- **Online multiplayer** over Unity Multiplayer Services and Relay. No port forwarding, and the players don't have to be on the same network.
- **Server browser** with open public tables (name, players, level), refreshed every 5 seconds. Private tables are joined with a code.
- **Lobby with ready check.** Only the host can start, and only once the table is full and everyone is ready.
- **Deck building.** Every 3 rounds a shop offers 5 private cards; you can swap up to 3 of yours.
- **War on a tie.** Damage from ties piles up in a pot until someone wins.
- **3 levels** with different HP, hand size, turn time, damage and lighting. The host picks one in the lobby.
- **Match summary and voting:** rematch, next level or back to the lobby.
- **Stats and a wins ranking**, saved locally.
- **Chat** in the lobby and during the match, with a *typing…* indicator.
- **Warm-up against a bot**, offline.
- **A casino that moves:** animated hands, a security guard who points at the winner, a camera you can orbit 360° around the table, hit effects and sound.

## Screenshots

<table>
  <tr>
    <td width="50%"><img src="Docs/images/menu.jpg" alt="Main menu"><p align="center"><sub><b>Main menu</b><br>the casino behind the menu, ranking and stats on the right</sub></p></td>
    <td width="50%"><img src="Docs/images/server_browser.jpg" alt="Server browser"><p align="center"><sub><b>Server browser</b><br>open tables and joining by code</sub></p></td>
  </tr>
  <tr>
    <td width="50%"><img src="Docs/images/match_declare.jpg" alt="Choosing a card"><p align="center"><sub><b>Choosing a card</b><br>the hand is laid out as a fan</sub></p></td>
    <td width="50%"><img src="Docs/images/sudden_death.jpg" alt="Sudden Death level"><p align="center"><sub><b>Level 3: Sudden Death</b><br>red light, embers and only 15 HP</sub></p></td>
  </tr>
</table>

---

## Getting started

### Requirements

- Windows 10 or 11, 64-bit
- An internet connection (sessions go through Unity's servers)
- Both players on **the same version** of the game

### Running the build

1. Download the ZIP from [Releases](../../releases) and unpack all of it into one folder.
2. Run `Rock Paper Scissors the Game.exe`.
3. After a short intro you land in the main menu.

### Playing together

| Step | Host | Guest |
|:---:|---|---|
| 1 | Type a nickname in **PLAYER NAME** | Type a nickname in **PLAYER NAME** |
| 2 | **HOST SESSION** → table name → optionally **PRIVATE** → **CREATE TABLE** | **SERVER BROWSER** → click the table, or type its code and press **JOIN** |
| 3 | Pick the level with **< >**, then press **READY** | Press **READY** |
| 4 | Press **START**. Both players move to the casino table. | |

> **Tip:** two copies of the game on one computer can play each other, which is handy for testing.

### Playing against the bot

Press **WARM-UP VS BOT** in the main menu. No internet connection needed.

### Running from the Unity project

> [!NOTE]
> **Just want to play?** Download the build from [Releases](../../releases). It already contains every model and sound; the steps below are only for opening the source project.

Asset Store packages and licensed sounds may not be shared as raw files, so they are not in this repository. Before opening the project, put them back:

1. **Casino FREE - Low Poly Asset Pack** (ithappy): get it from the [Asset Store](https://assetstore.unity.com/packages/3d/environments/casino-free-low-poly-asset-pack-393074) and import it through **Window → Package Manager → My Assets**. Move the imported `ithappy` folder to `Assets/ThirdParty/`.
2. **Stylized - Simple Hands** (sametsylmz3d): get it from the [Asset Store](https://assetstore.unity.com/packages/3d/characters/stylized-simple-hands-221297), import it the same way and move its folder to `Assets/ThirdParty/SimpleHands`.
3. **Sounds:** download the seven tracks listed under [Sound](#sound) and save them in `Assets/Sounds` as MP3 files with exactly the names from the table, for example `click.mp3`. The Artlist tracks need an Artlist subscription; the Pixabay ones are free. Their `.meta` files are already in the repository, so Unity reconnects them on its own.

Then:

1. Open the project in **Unity 6000.3.11f1** through Unity Hub.
2. Open `Assets/Scenes/Main_Menu` and press **Play**.
   Pressing Play in the `RPS` scene starts a quick test match against the bot.
3. To build: **File → Build Profiles → Windows → Build**. The build contains `Main_Menu` (0) and `RPS` (1).

The project is linked to our Unity Cloud project. If you open it under a different Unity account, link it to your own project in **Edit → Project Settings → Services**, otherwise sessions and Relay won't work.

---

## How to play

### Controls

| Action | Input |
|---|---|
| Choose / play a card | Left click a card, then the action button |
| Orbit the camera | Right mouse button + drag |
| Zoom | Mouse wheel |
| Back to your seat | `R` or middle mouse button |
| Chat | `Enter` |

### A round, step by step

```mermaid
flowchart LR
    A[Deal cards] --> B[Mulligan]
    B --> C[Choose a card]
    C --> D[Countdown and reveal]
    D -->|tie| E[War: damage goes to the pot]
    E --> C
    D -->|someone hit| F{HP = 0?}
    F -->|no| G{Every 3rd round}
    G -->|yes| H[Shop]
    G -->|no| C
    H --> C
    F -->|yes| I[Summary and voting]
```

1. **Deal and mulligan.** You get your hand and can swap the cards you don't like, once.
2. **Choose.** Both players pick a card in secret, against the clock.
3. **Clash.** Special effects resolve first, then the shapes: rock beats scissors, scissors beat paper, paper beats rock, and the pistol beats everything. A card without a shape loses to any shape, but its effect still happens.
4. **War.** On a tie you play again and the damage goes into a pot.
5. **Shop.** Every 3 rounds you get 5 private offers and can swap up to 3 of your cards. A card given from your hand is replaced by a random draw.

The match ends when someone's HP reaches zero.

### Cards

| Card | Type | Effect |
|---|---|---|
| **Rock**, **Paper**, **Scissors** | Basic | Classic shapes, 5 damage |
| **Pistol** | Special | Beats every shape, 5 damage |
| **Match** | Special | Burns the opponent's card for good; its effect is cancelled |
| **Shuffle** | Special | Shuffles your discard pile back into your deck |
| **Eye** | Special | Shows the opponent's hand |
| **Coffin** | Special | Plays a card you choose from your discard pile |
| **Bigger Rock**, **Harder Paper**, **Sharper Scissors** | Upgraded | Classic shapes, 10 damage |
| **Double Barreled Pistol** | Upgraded | Beats every shape, 10 damage |
| **Shuffle & Draw** | Upgraded | Shuffle, then draw 1 card |
| **Laser Eye** | Upgraded | Shows the opponent's hand and knocks out one card you choose |

The starting deck has the basic cards and some specials. Upgraded cards, Coffin and Laser Eye only come from the shop.

---

## Levels

| # | Level | HP | Hand | Turn time | Damage | Mood |
|:---:|---|:---:|:---:|:---:|:---:|---|
| 1 | **Classic** | 30 | 4 | 30 s | ×1 | warm light, dust in the air |
| 2 | **High Stakes** | 50 | 4 | 25 s | ×2 | golden light, falling glitter |
| 3 | **Sudden Death** | 15 | 3 | 15 s | ×1 | red light, embers, heartbeat, muffled music |

The host picks the starting level in the lobby. After level 3, **NEXT LEVEL** goes back to level 1.

## End of the match

When a player's HP hits zero, the game stops for both sides and shows **VICTORY**, **DEFEAT** or **DRAW**, followed by a summary: the series score, each player's HP left, clashes won, damage dealt, biggest hit, cards played and burned, plus rounds, ties and match time.

Then both players vote. An option goes through only when both pick it:

| Button | Result |
|---|---|
| **REMATCH** | New match on the same level |
| **NEXT LEVEL** | New match on the next level |
| **BACK TO LOBBY** | Both players return to the same table's lobby |
| **MAIN MENU** | Leave without voting |

If your opponent leaves mid-match, you win by walkover.

---

## Project structure

```text
Assets/
├── Art/            animations, cards, fonts, materials, UI sprites
├── Data/           card art library
├── Prefabs/        NetworkManager, card
├── Resources/      sounds loaded at runtime, Unity Player Accounts settings
├── Scenes/         Main_Menu, RPS
├── Scripts/
│   ├── Audio/          music, sound effects, volume
│   ├── Cards/          card database, rules, player deck
│   ├── Gameplay/       game loop, levels, bot, statistics
│   ├── Networking/     sessions, lobby, Relay, chat, nickname
│   ├── Presentation/   3D table: camera, hands, guard, level mood, menu stage
│   └── UI/             menu, HUD, cards, chat, dialogs, effects
├── Sounds/         audio (MP3 files not in the repo, see Running from the Unity project)
└── ThirdParty/     Casino Free (ithappy), Simple Hands (not in the repo)
Docs/images/        screenshots for this README
```

The host is authoritative: it holds both decks and both hands, and each client only receives its own hand, so nobody can peek at the opponent's cards.

---

## Assets and plugins

### Graphics and 3D models

| Asset | Location | Used for |
|---|---|---|
| [**Casino FREE**](https://assetstore.unity.com/packages/3d/environments/casino-free-low-poly-asset-pack-393074) by ithappy (Unity Asset Store) | `Assets/ThirdParty/ithappy/Casino_Free` | The casino hall: tables, slot machines, decor, effects |
| [**Stylized - Simple Hands**](https://assetstore.unity.com/packages/3d/characters/stylized-simple-hands-221297) by sametsylmz3d (Unity Asset Store) | `Assets/ThirdParty/SimpleHands` | The players' hands |
| Card artwork | `Assets/Art/Cards` | Hand-drawn by Krzysztof Toch |
| Casino UI sprites | `Assets/Art/UI/Casino` | Panels, frames, chips, glows, made by a generator script (see [How we used AI](#how-we-used-ai)) |

### Fonts

| Font | Source | Used for |
|---|---|---|
| **Roboto** Bold | [Google Fonts](https://fonts.google.com/specimen/Roboto) | UI text and chat |
| **Caveat Brush** | [Google Fonts](https://fonts.google.com/specimen/Caveat+Brush), SIL Open Font License 1.1 (`Assets/Art/Fonts/CaveatBrush/OFL.txt`) | Titles, menu and HUD headings |

### Sound

| File | Used for | Source |
|---|---|---|
| `background_music` | Background music | [Artlist: *Sky Lobby*](https://artlist.io/royalty-free-music/song/sky-lobby/6001809) |
| `select_card` | Choosing / playing a card | [Artlist: *Credit Card - Taking Out Of ATM 01*](https://artlist.io/sfx/track/credit-card---taking-out-of-atm-01/131182) |
| `click` | Button click | [Artlist: *Modern UI - Perfect Click*](https://artlist.io/sfx/track/modern-ui---perfect-click/77184) |
| `hit_effect` | A hit (HP loss) | [Artlist: *Hit and Punch - Squishy Punch*](https://artlist.io/sfx/track/hit-and-punch---squishy-punch/59662) |
| `win_effect` | Match won | [Pixabay: *Victory sound*](https://pixabay.com/sound-effects/film-special-effects-11l-victory-sound-with-t-1749487415737-357605/) |
| `defeat_effect` | Match lost | [Pixabay: *Violin Defeat*](https://pixabay.com/sound-effects/musical-violin-defeat-634223/) |
| `game_open` | Intro | [Pixabay: *Horn Stabs Entrance*](https://pixabay.com/sound-effects/musical-horn-stabs-entrance-14741/) |
| Slot machine sounds | Slot machines in the hall | Included in Casino Free (ithappy) |

### Unity packages

| Package | Version | Used for |
|---|:---:|---|
| Netcode for GameObjects | 2.13.3 | State sync, RPCs, scene loading |
| Multiplayer Services | 2.5.1 | Sessions, lobby, server browser, Relay |
| Authentication, Services Core | 3.8.0, 1.18.0 | Anonymous sign-in to Unity Services |
| Multiplayer Play Mode | 2.0.2 | Testing two players in the editor |
| Multiplayer Tools, Multiplayer Center | 2.2.12, 1.0.1 | Network diagnostics |
| Input System | 1.19.0 | Input |
| uGUI, TextMesh Pro | 2.0.0 | UI and text |
| AI Navigation | 2.0.17 | Came with the project template |
| Unity Version Control | 2.11.4 | Version control (Plastic SCM) |
| Unity AI Assistant | 2.23.0-pre.1 | Its MCP server connects the editor to Claude Code |

---

## Team

<table>
  <tr>
    <td align="center" width="33%"><h3>Paweł Gałka</h3><sub>Programming · UI</sub></td>
    <td align="center" width="33%"><h3>Henryk Mucek</h3><sub>Programming · 2D and 3D graphics · Audio · Animation · VFX</sub></td>
    <td align="center" width="33%"><h3>Krzysztof Toch</h3><sub>Story · Research · Writing · Sound and music selection · Card artwork</sub></td>
  </tr>
</table>

## How we used AI

We worked with **Claude Code** (Anthropic), connected to the Unity editor through the MCP server in Unity AI Assistant. The game is ours: the design, the rules and cards, the look, and the gameplay, networking and UI code. We used AI for specific jobs where it saved us time:

- **Sprite generator.** AI wrote the editor script that generates the casino UI sprites (chips, frames, glows) and made the sprites with it.
- **Playtesting.** AI launched the game in the editor, played through matches and took screenshots, so we could check menus, flows and edge cases without clicking through each one by hand.
- **Debugging and review.** We had it look over our code and help track down bugs. A few small fixes came from it; we checked each one in the game.
- **Cleanup.** It found unused assets and other leftovers in the project and removed them, which cut around 100 MB.
- **UI design.** It helped us design the interface and work through the trickier UI elements, so the result looks as good as we wanted.
- **Brainstorming** mechanics and visuals.
- **Documentation.** This README was drafted with AI from our notes, then read and corrected by us.

---

## About this repository

- Development happened in **Unity Version Control (Plastic SCM)**. This GitHub repository is a copy of the finished project, so it has no earlier commit history.
- Third-party assets (Asset Store packages, sounds and fonts) belong to their authors and are used under their own licences.
- Asset Store packages and the sound files are not stored here, because their licences allow them inside a game but not as raw files. The build in Releases contains all of them.
- Both fonts come from Google Fonts and are free to use and share.

<div align="center">
<br>
<sub>✊ ✋ ✌️ &nbsp; <b>THE DOORS</b> · 2026</sub>
</div>
