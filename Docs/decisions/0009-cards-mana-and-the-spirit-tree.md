# 9. The mage plays cards and lives off a tree

2026-12-30. Accepted, both card systems on trial.

## Why
She cast three spells as fast as they came back. There was little to decide and nowhere she had to be.

## What
- **Three pages of cards**: damage, stone, minions. Ten cards to begin with.
- **Two ways to hold them**, switched with V. Pattern: name three cards and one comes up; the mixed pattern is a gamble, so it hits harder. Queue: pick a whole hand, then cast it in order. One of them will go.
- **Everything costs mana**, and hardly any comes back by itself. The rest is in the blossoms of the spirit tree, which only mages see. Both mages feed from the same tree. What they take makes it grow, and the newest and richest blossoms open further out, so she has to leave safety to be strong.
- **Minions stay until someone kills them**, as many as she can pay for, up to 23 on each side. They take turns attacking, or nobody could stand against a crowd.
- **The mark** lets her jump away. Using it shows the other mage where it is, and a known mark can be trapped.

## What follows
- `card_system = 0` or `duel_rules = 0` brings back the old three spells, unchanged.
- The computer's mage still picks among star, stone and a random minion. She pays for them, feeds, sets marks and lays traps.
- The list of stones is now 64 long, 28 for each mage, because a wall can cross the arena. A cut remembers what it hit as one bit each, so 64 is the limit.
