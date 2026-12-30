# The Sword & The Spirit

A 2v2 anime arena game. Each team has one sword fighter and one mage. The sword fighter is fast, technical melee. The mage casts from a spell book: changing the arena, summoning minions and dealing damage.

**Where it is now:** full 2v2 matches against the computer. You play the swordsman or the mage, switching with Tab, and the computer plays the other three. First to two rounds wins. Couch and online play come next.

## Open it

1. Install [Git LFS](https://git-lfs.com) once per computer (`brew install git-lfs`, then `git lfs install`). Without it, models and pictures arrive as tiny text files.
2. Clone the repository, then add the folder in Unity Hub. It uses **Unity 6000.7.1f1** (6.7 LTS).
3. Open `Assets/_Project/Scenes/Arena_Daylight` and press Play in the **Game** tab.

## Controls

Everything works at the same time: pick up a controller and the words on screen change to its buttons, touch the mouse and they change back.

| | Keyboard and mouse | Lefty (press L) | Xbox controller |
| --- | --- | --- | --- |
| Move, look | WASD, mouse | Arrow keys, mouse | Left stick, right stick |
| Cut. Again as the blade lands to go on; too early, or twice, drops the combo | Left click | Left click | RT |
| Finisher, at any point in a combo: goes through a guard, throws further the longer the combo | E. Hold A, D or S for left, right or below | Return or /, with an arrow | Y, with the left stick |
| **He is on his back:** a leap, and a stab through the heart | E, close by | Return or / | Y |
| Jump smash: down on the ground, sword first. Harder from higher up | Space, then E in the air | Right Option, then Return | A, then Y |
| Thrust | Q | . | B |
| Footwork: held as you swing | W steps in, nothing stays planted, S cuts while stepping back | Up, nothing, down | Left stick |
| Guard | Hold right click | Hold right click | LT |
| Feint: take a swing back | Right click early in the swing | Right click | LT |
| **When time slows:** parry | Move the crosshair onto the dot and click | The same | Right stick onto the dot, then RT |
| **When time slows:** dodge | W, A, S or D: whichever takes you away from the blade | Arrow keys | Flick the left stick |
| Thrown: land on your feet | Space, Shift or right click just before the ground | Right Option, right Shift or right click | A, X or LT |
| Dash | Left Shift | Right Shift | X |
| Jump | Space, tap for a short hop | Right Option (or Space) | A |
| Super jump | In guard, hold Space to charge, let go to launch. Hold it on the way down to glide | The same with right Option | LT and A |
| **Weapon** | 1 sword, 2 bow, 3 spear | 8, 9, 0 | LB, RB |
| Bow: quick shot, not very accurate | Left click | Left click | RT |
| Bow: aim, draw, shoot | Hold right click, hold left click, let go of left click. Let go as it turns gold for a perfect shot | The same | Hold LT, hold RT, let go of RT |
| Spear: jab, jab, long jab | Left click x3 | Left click x3 | RT |
| Spear: spin to block | Hold right click | Hold right click | LT |
| Spear: sweep the feet, through any guard | E | Return or / | Y |
| Spear: throw it | Q, or hold Q to aim and let go | . | B, or hold the right stick down to aim |
| **Switch to the mage and back** | Tab | \ | View |
| Mage: look and glide | Mouse, WASD | Mouse, arrows | Sticks |
| Mage: a beat of her wings. Hold it to climb | Space | Right Option | A |
| Mage: dive, and keep holding to land and walk | Left Shift | Right Shift | X |
| Mage: stop and stay where you are. After a moment she sits down in the air | Let go of everything | The same | The same |
| Mage: turn the pages of the book | 1, 2, 3 | 8, 9, 0 | D-pad left, right |
| Mage: choose a card on the page | The same number again, or scroll | The same number again, or scroll | D-pad up, down |
| Mage: chain cards. The one you chose joins the chain | F | , (or F) | RB |
| Mage: chain cards fast, if you know where they are | Hold F and type page, card, page, card: 1 3 2 1 is a comet and a pillar | Hold , and type 8 0 9 8 | Hold RB. X, Y, B, A, LT, RT are the cards on the page, D-pad left and right turn the page |
| Mage: cast the chain, one by one or all at once | Left click each time, or hold it | The same | RT, or hold it |
| Mage: take the last card off the chain. Hold for all | X | ; (or X) | LB |
| Mage: cast | Left click | Left click | RT |
| Mage: how tall a pillar, how long a wall | Hold left click and look up or down, or drag. Let go | The same | Hold RT |
| Mage: send your minions to what you look at. Twice sets them free | E | Return or / | Y |
| Mage: set a mark, then jump to it. Hold to move it. E on an enemy mark lays a trap | Q | . | B |
| Mage: mana. Fly close to a portal on the spirit tree when you run low | It pulls you in | It pulls you in | It pulls you in |
| Inside the tree: point at each dot and click as its ring closes | Mouse, left click | Mouse, left click | Right stick, RT |
| Mage: shield | Hold right click. Raise it just before a hit to throw the attacker back | The same | LT |
| **Players:** split screen, who plays whom | M | M | Hold Menu |
| Practice, and back to the fight | P | P | Menu |
| Practice: next partner. The enemy stands still, takes your combos, guards, swings on a beat, only finishes, punishes misses or fights; then the sandbag | T | O | D-pad up |
| Practice with the sandbag: enemy spirits on, off | R | I | D-pad down |
| **Combo test**, on and off: every hit, the damage and your timing | C | C | D-pad up, second partner |
| Combo test: start him fresh, hurt or nearly down | R | I | D-pad down |
| Hide or show the help text | H | H | Click the left stick |

**Lefty.** L goes round three settings: right-handed, arrow keys, and arrow keys with the mouse buttons swapped. Choose the last one only if your computer does not already swap them. On a full-size keyboard, End also finishes, Delete thrusts, Page Down dashes, and right Control or 0 on the number pad jumps. The setting is `lefty` in `feel.txt`.

**Xbox controller on a Mac.** Pair it over Bluetooth: hold the small round button on its top edge until the logo blinks fast, then connect it in System Settings. The oldest Xbox One controllers have no Bluetooth. PlayStation controllers work too. `rumble`, `stick_sens` and `pad_dot` in `feel.txt` set how it feels.

## Play together

Press M, or hold Menu on a controller. Everyone moves their own name with whatever they are holding: left and right for the team, up and down for swordsman or mage. Then Space or A starts. The computer plays whoever is left.

- One against one: opposite teams. Each of you can still change between swordsman and mage.
- Two friends against the computer: the same team. View or Tab asks the other one to trade places.
- Up to four people, with three controllers and the keyboard.

V, or Y on a controller, splits the screen the other way. While you play together, M or Menu brings the players screen back. Practice, the combo test and the animation workshop are for one person.

## Combos

Every hit sends the other swordsman somewhere, and the more he has taken, the further. How you stand as you swing decides where:

- **Walking forward** knocks him away.
- **Standing still** pops him up a little.
- **Stepping back** throws him straight up.

A hit that lands can go into anything: the next cut, another weapon (press its key, then attack), a jump, a dash, a finisher. A blow aimed at someone in the air carries you to him. So S and a cut, jump, cut, cut, finisher is a combo, and so is cut, spear, spear, sword, or throwing him up and shooting him before he lands. Repeating the same move does less each time, and after twelve hits he is thrown clear.

**When it happens to you,** lean on the movement keys as you are hit to bend your flight, and press Space, dash or guard just before the ground to land on your feet.

The combo test on C is the place to learn it. The numbers are under "Combos" in `feel.txt`; `melee = 0` brings the old knockback back.

## Quicksand and the air shield

Both are on the second page of the book. **Quicksand** slows whoever wades in, then arms of sand take him by the legs. A jump or a dash tears him loose, until they catch him again. The **air shield** stops everything from the front and above, and is open behind. It stays where you put it, closed towards the side you are looking to. Cast near your own swordsman, it goes up around him.

## Flying

The mage moves like a bird. A beat of her wings throws her up and a little forward, and moving is gliding, so she sinks slowly while she does it. Diving turns height into speed: hold the dive while you move, let go, and she swoops out of it twice as fast as she flies. The speed is hers to steer until it fades.

Let go of everything and she stops, anywhere, and does not sink. After a moment she crosses her legs and sits there. She can cast while sitting. She can also come all the way down, walk about, stand on columns, and take off again. On the ground a sword can reach her.

`feel.txt` has every number of it, starting with `fly_`. `fly_lean = 0` and `fly_fov = 0` keep the view completely level, and `fly = 0` brings the old drifting back.

## The spirit tree

Only mages see it. It starts as a sapling with a portal for each of them in the same place. Fly close to one with less than 80% of your mana and it pulls you in. Inside, three to five dots appear one after another, each with a ring that closes on it. Click them in time. More dots and better timing mean more mana, and hitting every one adds a fifth. Then you come out where you went in, the tree grows a branch, and a portal opens at its tip.

After the first visit the portals belong to whoever gets there first: one is open while the tree has up to three branches, two up to seven, and three from then on. A fourth dot comes with the fourth branch, and a fifth with the eighth. Nobody can touch you inside, but your swordsman is alone.

## Tune the feel

Every number that shapes the feel is in `Assets/StreamingAssets/feel.txt`. Open it from the menu in Unity: The Sword and The Spirit > Open feel.txt. Change one and save while the game runs. It applies within a quarter of a second. `enemy_skill` is the difficulty: 0 is sleepy, 1 is ruthless. The sections on sword skill, finishers, the deadly moment, breath, standoffs and kills hold the numbers behind the timing; `duel_rules = 0` turns all of it off.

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
