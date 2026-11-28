# I Dreamt of Ladders

> Made in one month for **[GitHub Game Off 2026](https://itch.io/jam/game-off-2026)** · Theme: **SHIFT**

▶ **Play it in your browser:** [evita-oikon.itch.io/gamejam](https://evita-oikon.itch.io/gamejam)

<!-- Add 1–3 screenshots or a GIF here, e.g. ![Screenshot](docs/screenshot_01.png) -->

---

## About the game

A small game about climbing through life without giving up on a dream. Dodge falling stuff on the ladders, solve puzzles in every room, and help Felicity keep her art alive.

## Chapters

| # | Chapter |
|---|---|
| 0 | Empty Memories |
| 1 | University |
| 2 | Work |
| 3 | House |
| 4 | Atelier |
| 5 | Gallery |
| 6 | Memories |

## Features

- 7 chapters and a final scene
- Climb the ladders and dodge falling objects, with 3 lives in each section
- A shifting puzzle in every room, with an optional memory to collect
- Characters with dialogue along the way
- Original music and sound effects made by the team
- Pause menu and options with separate volume sliders
- Plays right in the browser

---

## How to play

**On the ladders**

| Action | Key |
|---|---|
| Climb up | W |
| Switch ladder | A / D |

Avoid the obstacles. You have three lives in each section to reach the top.

**In the corridors**

| Action | Key |
|---|---|
| Move | W A S D |
| Sprint | Shift |

**In the puzzle rooms**

| Action | Key |
|---|---|
| Move around the grid | W A S D |
| Interact / shift the highlighted row | Space or E |
| Auto-solve the puzzle | F8 |

Reach the exit to solve the puzzle. Each puzzle has an optional memory you can collect.
Stuck? Press F8 to auto-solve it and keep going with the story.

**Anytime**

| Action | Key |
|---|---|
| Pause | P or Esc |

> Best played in fullscreen with sound on.

---

## Team

| Role | Members |
|---|---|
| Management, Tech & Build | Evita |
| Game Design | Konstantinos, Charis |
| Programming | Nikoleta, Eleni, Vasilis |
| Art | Alexandros, Elisavet |
| Audio | Loukas, Nikos |

---

## Built with

- Unity 6 (6000.3.27f2 LTS), Universal Render Pipeline
- C#
- WebGL build, hosted on itch.io

## Running the project locally

1. Clone the repo
   ```
   git clone https://github.com/evitaoik/gamejam2026.git
   ```
2. Open the folder with **Unity 6000.3.27f2** through Unity Hub.
3. Open `Assets/Scenes/Persistent.unity` and press **Play**.
   Persistent is the starting scene. It loads the main menu and the chapters by itself.

## Project structure

```
Assets/
├── Audio/              Music, sound effects and voice lines
├── Prefabs/            Reusable objects (UI, audio, props, NPCs)
├── Scenes/
│   ├── Persistent.unity    Starting scene (loads everything else)
│   ├── MainMenuScene.unity
│   └── GameScenes/         Chapter_00 – Chapter_06, FinalScene
├── Scripts/            Game code (Core, Audio, UI, Puzzle, Stair…)
└── Scriptable Objects/ Music, SFX and dialogue libraries
```

---

## Credits

All music, sound effects, voice lines, art and code were made by the team during the jam.

**Fonts**

- Titles: [The Bold Font](https://www.dafont.com/the-bold-font.font) (free version)
- Text: [Oxanium](https://www.dafont.com/oxanium.font)

<!-- Add here anything else we did not make ourselves: name, author, license, link -->

## License

<!-- To be decided. Fonts and any third-party assets keep their own licenses. -->
