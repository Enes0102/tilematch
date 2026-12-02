<div align="center">

# TileMatch

**English** | [Türkçe](README.tr.md)

A mobile-friendly triple tile-match puzzle game made with Unity.<br>
Pick tiles from a layered board, fill the 7-slot tray, match three of a kind and clear the board.

### [▶ Play Now](https://enes0102.github.io/tilematch/)

</div>

## About

Clear every tile before the tray fills up. Tiles buried under other tiles are locked, so you have to plan what to uncover first. Match three identical tiles to clear them from the tray, chain matches to build your combo and earn up to three stars on every level.

> Works in any modern browser, including phones. Add `?fps` to the end of the address to show an FPS counter.

## Why I Built This

I built TileMatch to learn Unity and mobile game development: layered board logic, blocked-tile detection, a tray and matching system, level generation that always stays solvable, and a complete game loop from the menu to the win and lose screens.

AI assistance was used while developing this project.

## How to Play

| Action | Result |
| --- | --- |
| Tap / click a free tile | Sends it to the tray |
| Match 3 identical tiles | They are cleared from the tray |
| Tray fills up (7 tiles) | You lose |
| Clear the whole board | You win |

## Features

- **Layered board** with blocked tiles that unlock when the tiles on top are removed
- **7-slot tray** and 3-of-a-kind matching
- **Win / lose screens**, combo and score system, up to 3 stars per level
- **Power-ups**: undo, shuffle and magic wand
- **Levels that are always solvable**, with a difficulty that grows over time
- **Effects and sound** for a satisfying game feel
- **Local save**: unlocked levels and stars are stored in your own browser or device
- **Mobile layout** that adapts to the screen size

## Running Locally

Playing in the browser needs no installation: [enes0102.github.io/tilematch](https://enes0102.github.io/tilematch/).

To open the project in Unity:

- Requires **Unity 6000.6.6f1** (Universal Render Pipeline); don't open it with a different version.
- Clone the repository: `git clone https://github.com/Enes0102/tilematch.git`
- Unity Hub → **Add project from disk** → select the folder.
- Open `Assets/_Project/Scenes/Game.unity` and press **Play**.

## Project Structure

```
tilematch/
├── Assets/
│   └── _Project/
│       ├── Art/         # Tile and UI sprites
│       ├── Audio/       # Sound effects
│       ├── Levels/      # Level data
│       ├── Scenes/      # Main game scene
│       ├── Scripts/     # Board, tray, core game logic, level generation, UI and effects
│       └── Tests/       # Edit mode tests
├── Packages/            # Unity package list
├── ProjectSettings/     # Unity project settings
├── README.md            # English documentation
└── README.tr.md         # Turkish documentation
```

## Built With

- Unity 6 (Universal Render Pipeline)
- C#
- WebGL, published with GitHub Pages

## Author

**Enescan Güleryüz** — [@Enes0102](https://github.com/Enes0102)
