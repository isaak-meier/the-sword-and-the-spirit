# 7. The enemy team is a second copy of the same simulation

**Date:** 2026-12-24. **Status:** accepted. The numbers are still being tuned

2v2 will be played both online and on one couch. So enemies are built as players from the start: the same rules, the same moves, and a computer that can only press buttons.

- **Fair by design.** Every change to the swordsman or mage reaches both sides at once.
- **Ready for people.** Couch and online play swap a computer player for a person. The fight does not change.
- **Two things are not equal, on purpose.** The enemy's cuts and spells give extra warning (`enemy_tell`, `enemy_spell_tell`), because a first strike of 0.08 seconds is too fast to react to. Against people both should probably be 0.

## How a round is won

A round ends when a swordsman falls. A mage who is cut down is out for the round, and her partner fights on alone. This keeps the swordsman at the centre and makes the mage worth protecting.

**To find out:** whether losing the mage hurts enough, whether rounds of about 30 seconds are too short, and whether a fallen swordsman should end the round or leave the mage a chance.
