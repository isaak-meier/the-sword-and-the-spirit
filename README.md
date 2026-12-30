# The Sword & The Spirit

A 2v2 anime arena game. Each team has one sword fighter and one mage. The sword fighter is fast, technical melee. The mage casts from a spell book: changing the arena, summoning minions and dealing damage.

**Where it is now:** full 2v2 matches against the computer. You play the swordsman or the mage, switching with Tab, and the computer plays the other three. First to two rounds wins. Couch and online play come next.

## Open it

1. Install [Git LFS](https://git-lfs.com) once per computer (`brew install git-lfs`, then `git lfs install`). Without it, models and pictures arrive as tiny text files.
2. Clone the repository, then add the folder in Unity Hub. It uses **Unity 6000.7.1f1** (6.7 LTS).
3. Open `Assets/_Project/Scenes/Arena_Daylight` and press Play in the **Game** tab.

## Controls

| | Keyboard and mouse | Controller |
| --- | --- | --- |
| Move, look | WASD, mouse | Sticks |
| Cut. Click again as the blade lands to go on; too early, or twice, drops the combo | Left click | X / Square |
| Finisher, at any point in a combo: goes through a guard, throws further the longer the combo | E. Hold A, D or S for left, right or below | Y / Triangle, with the left stick |
| Thrust | Q | RB / R1 |
| Footwork: held as you swing | W steps in, nothing stays planted, S cuts forward while stepping back | Left stick |
| Guard | Hold right click | LB / L1 |
| Feint: take a swing back | Right click early in the swing | LB / L1 |
| **When time slows:** parry | Move the crosshair onto the dot and click | Right stick, X or RT |
| **When time slows:** dodge | W, A, S or D: whichever takes you away from the blade | Left stick |
| Thrown: land on your feet | Space, Shift or right click just before the ground | A, B or LB |
| Dash | Left Shift | B / Circle |
| Jump | Space, tap for a short hop | A / Cross |
| Super jump | In guard, hold Space to charge, let go to launch. Hold Space on the way down to glide | LB + A |
| **Weapon** | 1 sword, 2 bow, 3 spear | D-pad left, right |
| Bow: quick shot, not very accurate | Left click | RT |
| Bow: aim, draw, shoot | Hold right click, hold left click, let go of left click. Let go as it turns gold for a perfect shot, a beam that strikes at once | Hold LT, hold RT, let go of RT |
| Spear: jab, jab, long jab | Left click x3 | X |
| Spear: spin to block | Hold right click | LB |
| Spear: sweep the feet, through any guard | E | Y |
| Spear: throw it | Q, or hold Q to aim and let go | RB, or hold RB |
| **Switch to the mage and back** | Tab | Select / Share |
| Mage: look, drift, up, down | Mouse, WASD, Space, Left Shift | Sticks, A, B |
| Mage: pick a spell | 1 star, 2 stone, 3 spirit, or scroll | D-pad left, right |
| Mage: cast. Point a star at the other mage to throw it at her | Left click | RT |
| Mage: shield | Hold right click. Raise it just before a hit to throw the attacker back | LB / L1 |
| Practice, and back to the fight | P | Start |
| Practice with the sandbag: enemy spirits on, off | R | D-pad down |
| Practice: next partner. The enemy stands still, guards, swings on a beat, only finishes, punishes misses or fights; then the sandbag | T | D-pad up |
| Hide the help text | H | |

## Tune the feel

Every number that shapes the feel is in `Assets/StreamingAssets/feel.txt`. Open it from the menu in Unity: The Sword and The Spirit > Open feel.txt. Change one and save while the game runs. It applies within a quarter of a second. `enemy_skill` is the difficulty: 0 is sleepy, 1 is ruthless. The sections on sword skill, finishers, the deadly moment, breath and standoffs hold the numbers behind the timing; `duel_rules = 0` turns all of it off.

## Change an animation

Press K while playing. Pick a move, then drag the dots on the swordsman: teal is his sword hand, gold the sword tip, pink his free left hand, green his feet. A foot you drag stays on the ground and leaves the other where it is. The sliders on the right change the selected key pose. Drag a key along the timeline to change when it happens. Everything saves by itself to `Assets/StreamingAssets/moves.txt`, and both teams use it.

The bow has moves of its own, on the Bow tab. There, pink is the hand that holds the bow, gold is its upper tip and teal is his free hand. The panel on the right has two tabs, one for him and one for the bow. In Shoot, everything after "let go" on the timeline is the follow-through. Pose the draw however you like: in the game he turns until the arrow points at the dot.

The spear has its own moves too, on the Spear tab. Teal is his right hand, gold is the point. "Grip further forward" slides the right hand along the shaft, and "Hands further apart" moves the left one. In Throw, it leaves his hand a little after "striking" begins.

Pick a sword at the bottom of the Sword list. That sets `sword` and `enemy_sword` in `feel.txt`.

Poses are for looks only. How fast a cut is, how far it reaches and how hard it hits are in `feel.txt`.

## Change the music

`Assets/_Project/Audio/Resources/Music` holds `practice.wav` and `battle.wav`. Replace either and keep its name. Each loops from the last sample to the first, so cut it to whole bars. The current practice track is 96 bars at 130 BPM, the battle track 104 bars at 128 BPM. `music_volume` and `battle_volume` in `feel.txt` set how loud they are.

## Change a sound

Every sound is a file in `Assets/_Project/Audio/Resources/Sounds`, named after what it is for: `block_1`, `star_cast_1`, `hit_heavy_2`. Replace a file and keep its name. To add another version of a sound, add the next number, such as `block_4`: the game picks between them. The sword swing is `Assets/_Project/Audio/SwordSwing.wav`. `sound_volume` in `feel.txt` turns all of them up or down together.

## Find your way around

| Folder | What is in it |
| --- | --- |
| `Assets/_Project/Scripts/Core` | The rules of the fight. No Unity code |
| `Assets/_Project/Scripts/Game` | Controls, sound, tuning file, on-screen display |
| `Assets/_Project/Scripts/Presentation` | Everything you see: fighter, arena, slash trail, effects |
| `Assets/_Project/Tests` | Tests that protect the feel |
| `Docs` | [How it works](Docs/ARCHITECTURE.md), [how we work](Docs/WORKFLOW.md), [the look](Docs/ART_DIRECTION.md), [decisions](Docs/decisions) |
| `Tools/SoundMaker` | Makes the current sounds from code and the recordings in `sources` |
| `Tools/ModelGenerator` | Makes the current models and sky |
| `Tools/ModelGenerator/spellpages.py` | Draws and writes the pages of the mage's spell book. Change her handwriting, words and drawings here |

The original grey-box prototype, in Unity and Unreal, is in the history under the tag `prototype-greybox`.
