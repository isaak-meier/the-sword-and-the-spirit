# 9. The mage plays cards and lives off a tree

2026-12-30. Accepted.

## Why
She cast three spells as fast as they came back. There was little to decide and nowhere she had to be.

## What
- **Three pages of cards**: damage, stone, minions. Ten cards to begin with.
- **She casts what she likes.** Two systems were tried for an evening, one that drew a random card from a pattern and one that made her cast a hand in order. Both got in the way of playing, so they went. Mana is the only limit.
- **The cards are in the book**, not in a list on the screen: three on a page, four for stone. The faces are drafts from `Tools/CardMaker`.
- **Chains reward knowing the book.** She can line cards up and cast them in quick succession, first in, first out. It is never needed, and each card is paid for as it leaves, so a long chain is also a bet on her mana.
- **Everything costs mana**, and hardly any comes back by itself. The rest is inside the spirit tree, which only mages see. She goes in through a portal and plays a short game of timing: three to five dots, each clicked as its ring closes. It suits a game that is about timing everywhere else, and it means leaving her swordsman alone for three or four seconds.
- **Every visit grows a branch**, and a new portal opens at its tip. There are fewer portals than mages would like (one, then two, then three), so running dry at the same time is a race. The first version had blossoms to float past. It was a chore, not a decision.
- **Minions stay until someone kills them**, as many as she can pay for, up to 23 on each side. They take turns attacking, or nobody could stand against a crowd.
- **The mark** lets her jump away. Using it shows the other mage where it is, and a known mark can be trapped.

## What follows
- `duel_rules = 0` brings back the old three spells, unchanged.
- The computer's mage still picks among star, stone and a random minion. She pays for them, feeds, sets marks and lays traps.
- The list of stones is now 64 long, 28 for each mage, because a wall can cross the arena. A cut remembers what it hit as one bit each, so 64 is the limit.
