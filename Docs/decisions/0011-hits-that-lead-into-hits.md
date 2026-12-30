# 11. Hits that lead into hits

2026-12-30. Accepted.

## Why
A combo was three cuts on a beat, ending in a throw. Changing weapon in the middle of one did nothing. We wanted what makes Super Smash Bros. Melee last: hits that send people somewhere, and players who work out what reaches them there.

## What
- **Knockback grows with damage.** The same cut that holds a fresh fighter in place throws a tired one across the arena. So the best combo changes during a round.
- **Your footwork is the angle.** Forward sends him away, standing still pops him up, stepping back launches him. It was already the way to swing, so there is no new button.
- **A hit that lands can be broken off** into another weapon, a jump, a dash or a finisher. A miss cannot, so swinging at the air is still a mistake.
- **A blow chases someone in the air** for a few metres. In first and third person, judging height is much harder than from the side.
- **The one being hit plays too.** He bends his flight with the movement keys and can land on his feet.
- **There is always an end.** Repeats get weaker, every hit does a little less than the last, and the twelfth throws him clear. A typical good combo costs a third to half of his health.

## What follows
- Every weapon goes through one function, `Launch`. A new weapon needs a speed and an angle, nothing else.
- `melee = 0` runs exactly the old rules. A test compares them with a recording.
