# How it works

The fight and the picture are separate. That is the most important rule in this project.

```
controls  ->  Core.Sim  ->  Presentation
(Game)        (the rules)   (what you see)
```

- **Core** decides everything that matters: position, timing, hits, guard. It is plain C# with no Unity code, and its assembly is set up so Unity code cannot creep in.
- **Presentation** only reads the simulation and draws it. New art can never change how the game plays.
- **Game** connects the two, once per frame, in `DuelController`.

## Why the rules run in fixed steps

`Sim` always advances in steps of 1/120 second, whatever the frame rate. The same inputs always give the same fight. Three things depend on it:

1. **Feel** is identical at 60 and 144 fps.
2. **Tests** can check exact timings.
3. **Online play** later: machines can replay each other's inputs and agree on the result. Whether that holds across different processors still has to be tested.

## Two teams, two simulations

One `Sim` is one team: a swordsman, a mage and their magic. A match is two of them, linked by `rival` and stepped together in `StepTeams`. Both teams run exactly the same code, so nothing the enemy does is a special case.

- `SimDuel.cs` holds what crosses between teams: blows, health, knockouts and rounds.
- `SimSkill.cs` is what makes the sword a game of timing: rhythm, breath, finishers, the moment when time slows, and the standoff. `duel_rules` turns it off. [Why](decisions/0008-skill-over-mashing.md).
- `SimCombo.cs` is knockback and combos: where a hit sends him, what may follow it, and how he gets out. Every weapon goes through `Launch`. `melee` turns it off. [Why](decisions/0011-hits-that-lead-into-hits.md).
- `SimKill.cs` is how a sword fight ends: the stab for someone on his back and the slice for someone on his feet.
- `SimSmash.cs` is the jump smash.
- `SimLab.cs` writes down what happens in the combo test.
- `SimCards.cs` holds the mage's cards and what they cost, `SimSpells.cs` what they do, `SimGround.cs` quicksand and the air shield, `SimMinions.cs` the minions, `SimFly.cs` how the mage flies, sits and walks, `SimTree.cs` the spirit tree, its portals and the teleport mark, `SimDive.cs` the game inside the tree. While a mage is in there, `MageHere()` is false: ask it before anything aims at her or hits her. `MageFigure` is how others see her: one model, bent into sitting and flying at the start, with wings. `HollowView` is what she sees in the tree, and `DuelHud` draws the dots. `MagicView`, `GroundView`, `TreeView` and `CardView` draw all of it.
- `SimCouch.cs` is split screen: who plays which fighter, and one frame for everybody. In the game code each `Player` has a camera, controls, words for the buttons, a `DuelHud` and rumble. `PlayersScreen` is where they choose. `Audience` tells the drawing code who looks from where, and which layer only one of them can see.
- `SimBot.cs` is the computer player. `SimDuelist.cs` is how it handles the sword. It returns `Controls`, the same button presses a person sends, so it cannot do anything a person cannot.
- `SimBow.cs` is the bow: drawing, arrows in flight, and what each does to whatever it meets. Events had run out of bits, so it reports to sounds and effects through a short list, `notes`, which the drawing side empties.
- `SimStone.cs`: both teams' stones and the arena's columns sit in one shared list, 0 to 7 raised, 8 to 15 columns. `Sim.under` is the height of whatever a swordsman stands on, so ask `Grounded()`, not `y <= 0`. Your spirits live in the *other* team's list of attackers.
- `Sim.autoplay` lets the computer play all four. The tests use it to play whole matches and check that they replay exactly.

**For couch and online play:** each of the four fighters already takes its own `Controls`. A second player or a remote one replaces a `Brain`.

## Two characters, one simulation

`SimMage.cs` runs in the same fixed steps as the sword fight, so a stone she raises is solid for him in the same instant. `Sim.mageMode` says who the player controls; the other one stands still until there is a second player. `MageView` draws her hands and book, `SpellView` draws the spells.

`SimFoes.cs` holds everything that connects the two: the sword cutting stones, the enemy spirits, the mage's shield and her being hit. The rules only record where a blade went through a stone. `StoneView` and `MeshSlicer` then cut the actual model there and close the cut faces.

`HandRig` bends one hand model with fifteen finger bones. The bone positions are the same numbers as in `Tools/ModelGenerator/mage.c`, so change both together.

New models: add a `Mesh` field to `ArtSet` and a `.partmesh` with the same name. It is linked automatically.

## The figure

The upper body follows key poses from `Assets/StreamingAssets/moves.txt`. `Moves.cs` reads them and draws a smooth curve through them. Cuts run on their own clock (0 = button, 1 = the blade turns dangerous, 2 = it stops, 3 = back to rest), so changing a cut's speed in `feel.txt` never needs new poses.

`SimMotion.cs` does the rest: it blends from whatever he was doing into the next move, plants the feet, shifts his weight and bends elbows and knees to fit. `FighterView` puts models on those bones. The rules never read any of it, and the test `NewPosesNeverChangeTheFight` keeps it that way.

A stance decides what a cut does to his position: in, nowhere or back. `Sim.stance` follows the movement keys; `footing` is the one the current cut started in, so letting go mid-swing changes nothing until the next cut. Stepping back, he aims ahead of the camera and not the way he is walking. Each stance has its own footwork in `SimMotion.cs` (`CutFeet`, `PlantedFeet`, `RetreatFeet`). The computer always fights in attack stance.

The swords come from `Tools/ModelGenerator`: hilts are sculpted in `parts.c`, blades are built from flat facets in `generate.py`. To add one, add it there, then to `ArtSet` and `TeamColours`.

`AnimationWorkshop.cs` is the editor (K). It shows moves through `SimPreview.cs`, which runs the same code as the game. `StandardMoves.cs` is the built-in copy behind "Show original" and "Reset this move". To make the current moves the new original, copy the text of `moves.txt` into it.

## Hits, blocks and the rebound

The rules decide what happened and raise an event. `HitEffects`, `FighterView`, `DuelHud` and `SwordAudio` each react to the same event, so what you see and hear always agrees with the result.

A cut that is guarded puts the attacker in the `REBOUND` state. `lockT` counts down until he may attack again; he can still move and guard. The lengths are `rebound_time`, `rebound_heavy` and `rebound_guard` in `feel.txt`.

## Staying fast

Measured in the editor on an M1 MacBook Air at 2880x1542: about 180 frames a second as the swordsman and 155 as the mage, with no frame over 16.7 ms.

- Budgets: a fighter up to 50,000 triangles, scenery up to 3,000 each. The scene draws up to about 0.8 million, shadows included.
- `sharpness` in `feel.txt` sets how finely the picture is drawn. `SteadyPicture` lowers it further only if the game drops below 60.
- Materials without an outline skip that pass (`SRPDefaultUnlit` is disabled on them).

## Scenes and settings

`ProjectSetup` created the scene, materials and renderer settings on first open. They are ordinary assets now: edit them by hand. The menu **The Sword and The Spirit > Rebuild Daylight Scene** starts them over.
