# 10. Several people on one screen

2026-12-30. Accepted.

## Why
The game is meant for two against two. Online comes later, so for now everyone sits on one couch.

## What
- **Any mix of people and computers.** Each team is played by nobody, by one person who can change between the swordsman and the mage, or by two people, one of each. The computer takes whoever is left. That gives one against one, two friends against the computer, and up to two against two.
- **The rules hardly changed.** Both teams always obeyed the same rules, so a second person only needed a camera and a way in: `Sim.FrameCouch` in `SimCouch.cs`. One simulation still steps everything.
- **Everyone holds one thing**: the keyboard and mouse, or a controller.
- **Time slows for all.** A deadly blow gives the person it is aimed at their moment, and the attacker waits it out with them.
- **What only one person may see sits on a layer of its own**: her hands, her aiming circle, the tree for mages. `Audience` in the drawing code knows who looks from where. Sparks and glows face the camera, so everyone gets their own sheet of them.

## What follows
- The computer's own team gives warning before it strikes and answers less often. A computer that plays next to a person does neither.
- Practice, the combo test and the animation workshop stay for one person.
- `FrameCouch` takes button presses for all four fighters and nothing else. Online play can feed it the same way.
