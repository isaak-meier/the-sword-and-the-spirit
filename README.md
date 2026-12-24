# The Sword & The Spirit

A 2v2 anime arena game. Each team has one sword fighter and one mage. The sword fighter is fast, technical melee. The mage casts from a spell book: changing the arena, summoning minions and dealing damage.

**Where it is now:** one swordsman, one arena and one sandbag. Nothing else gets added until moving and cutting feel amazing.

## Open it

1. Install [Git LFS](https://git-lfs.com) once per computer (`brew install git-lfs`, then `git lfs install`). Without it, models and pictures arrive as tiny text files.
2. Clone the repository, then add the folder in Unity Hub. It uses **Unity 6000.7.1f1** (6.7 LTS).
3. The first open builds the daylight scene by itself. Open `Assets/_Project/Scenes/Arena_Daylight` and press Play in the **Game** tab.

## Controls

| | Keyboard and mouse | Controller |
| --- | --- | --- |
| Move, look | WASD, mouse | Sticks |
| Side cut | Left click. Flick the mouse or hold A/D to pick the side | X / Square |
| Overhead | E | Y / Triangle |
| Thrust | Q | RB / R1 |
| Guard, parry | Hold right click. Raise it just before a hit to parry | LB / L1 |
| Dash | Left Shift | B / Circle |
| Jump | Space, tap for a short hop | A / Cross |
| Sandbag swings back | T | D-pad up |
| Hide the help text | H | |

## Tune the feel

Every number that shapes the feel is in `Assets/StreamingAssets/feel.txt`. Change one and save while the game runs. It applies within a quarter of a second.

## Find your way around

| Folder | What is in it |
| --- | --- |
| `Assets/_Project/Scripts/Core` | The rules of the fight. No Unity code |
| `Assets/_Project/Scripts/Game` | Controls, sound, tuning file, on-screen display |
| `Assets/_Project/Scripts/Presentation` | Everything you see: fighter, arena, slash trail, effects |
| `Assets/_Project/Tests` | Tests that protect the feel |
| `Docs` | [How it works](Docs/ARCHITECTURE.md), [how we work](Docs/WORKFLOW.md), [the look](Docs/ART_DIRECTION.md), [decisions](Docs/decisions) |
| `Tools/ModelGenerator` | Makes the current models and sky |

The original grey-box prototype, in Unity and Unreal, is in the history under the tag `prototype-greybox`.
