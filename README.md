# [Game Title]

> Made in one month for **[GitHub Game Off 2026](https://itch.io/jam/game-off-2026)** · Theme: **SHIFT**

▶ **Play it in your browser:** [evita-oikon.itch.io/gamejam](https://evita-oikon.itch.io/gamejam)

<!-- Add 1–3 screenshots or a GIF here, e.g. ![Screenshot](docs/screenshot_01.png) -->

---

## About the game

<!-- Description: to be decided by the team -->

## How the theme SHIFT fits in

<!-- To be added together with the description -->

## Features

- 7 chapters and a final scene
- Climb the stairs and switch between ladders to reach new rooms
- A puzzle waiting in every room
- Characters with dialogue along the way
- Original music and sound effects made by the team
- Pause menu and options with separate volume sliders
- Plays right in the browser

---

## Controls

**On the stairs**

| Action | Key |
|---|---|
| Climb up | W |
| Switch ladder | A / D |

**In the rooms**

| Action | Key |
|---|---|
| Move | W A S D |
| Run | Left Shift |
| Interact | E |
| Restart puzzle | R |

**Anytime**

| Action | Key |
|---|---|
| Pause | P |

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
├── Audio/              Music and sound effects
├── Prefabs/            Reusable objects (UI, audio, props)
├── Scenes/
│   ├── Persistent.unity    Starting scene (loads everything else)
│   ├── MainMenuScene.unity
│   └── GameScenes/         Chapter_00 – Chapter_06, FinalScene
├── Scripts/            Game code (Core, Audio, UI, Puzzle…)
└── Scriptable Objects/ Music and SFX libraries
```

---

## Third-party assets & credits

<!-- List any fonts, sounds, models or packages we did not make ourselves: name, author, license, link -->

## License

<!-- To be decided. Third-party assets keep their own licenses. -->
