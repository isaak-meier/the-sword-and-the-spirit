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

## Two characters, one simulation

`SimMage.cs` runs in the same fixed steps as the sword fight, so a stone she raises is solid for him in the same instant. `Sim.mageMode` says who the player controls; the other one stands still until there is a second player. `MageView` draws her hands and book, `SpellView` draws the spells.

New models: add a `Mesh` field to `ArtSet` and a `.partmesh` with the same name. It is linked automatically.

## The figure

`SimMotion.cs` works out the body from the fight's timing, not from recorded animation: where each foot plants, how weight shifts, and the path of every cut. Changing a cut's speed never needs new art. `FighterView` puts models on those bones. When hand-made animation arrives, it replaces `SimMotion` and `FighterView`; the rules stay as they are.

## Scenes and settings

`ProjectSetup` created the scene, materials and renderer settings on first open. They are ordinary assets now: edit them by hand. The menu **The Sword and The Spirit > Rebuild Daylight Scene** starts them over.
