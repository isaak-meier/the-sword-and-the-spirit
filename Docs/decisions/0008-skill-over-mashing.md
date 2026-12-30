# 8. The sword is a game of timing, and any finisher can decide a round

**Date:** 2026-12-30. **Status:** accepted for the sword. The numbers are still being tuned

Clicking as fast as possible won 95% of simulated rounds against the normal enemy. The aim is the opposite: long looks, short exchanges, and blows that could end it, as in Thorfinn against Snake in Vinland Saga, with the freedom of Smash Bros. Melee.

- **You commit.** A swing that touches nothing holds you longer. It can be taken back while the blade is still going up (a feint), not after.
- **Combos are rhythm.** The next click counts from just before the blade lands until shortly after. Too early, or twice, drops the combo.
- **Everything costs breath.** Cuts, dashes, dodges and guarding share one bar. Rest brings it back. At zero you cannot attack or dash for a moment.
- **The finisher ends a combo at any point,** goes through a guard, and throws further the longer the combo was.
- **A finisher about to land slows time for whoever it is aimed at.** The point of the blade becomes a dot to click (parry), or one of four keys is the way out (away from the blade). A longer combo leaves less time.
- **Thrown is not beaten.** Steer in the air, and press jump, dash or guard just before landing to come down on your feet.
- **On your back is the most dangerous place to be.** Whoever threw you can reach you and stab: it always ends the round, unless you roll the right way in time. A longer combo throws further, so it is harder to follow up.
- **Calm is worth something.** Both holding still up close sharpens the blade for one stronger first cut.

`duel_rules = 0` in `feel.txt` brings the old combat back, and the tests of the old timing run that way.

## Checked with simulated players

Rounds won over 60 rounds each, against the normal enemy (`enemy_skill` 0.45) and the hardest (1.0):

| Player | Normal | Hardest |
| --- | --- | --- |
| Clicks as fast as possible | under 5% | 0% |
| Only guards and hits back | 70% | 36% |
| New, slow to react | 76% | 51% |
| Good | 93% | 75% |
| Great | 100% | 98% |

These players are programs. They show the order is right, not how it feels.

## To find out

- Whether rounds of 10 to 25 seconds are too short.
- Couch and online: time slows for everyone when one player is about to be hit. With two swordsmen that may be fine, with two busy mages it may not.
- The spear and bow still follow their old rules, apart from breath.
