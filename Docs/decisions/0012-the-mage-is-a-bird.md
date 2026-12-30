# 12. The mage is a bird

2026-12-30. Accepted.

## Why
She drifted at one speed, could not come lower than 8.5 metres, and up and down were an elevator. The swordsman had weight and she had none.

## What
- **Height is something she spends.** A beat of her wings gives it, gliding costs a little, and a dive turns it into speed.
- **Where she looks does not steer her up or down.** A real bird dives where it looks, but she looks down at the arena all the time to aim. Diving has its own key.
- **Letting go always means stopping.** No key is needed to hover, and she never sinks while she rests, so aiming a spell is as calm as before. Sitting shows everyone that she is resting. It changes nothing else.
- **She may walk.** The ground is a choice with a price: a sword reaches her there, and the computer's swordsman goes for her.
- **The view stays almost level** in turns, for people who get motion sick. Both the lean and the widening can be set to 0.

## What follows
- There is one model of her. `MageFigure` bends it into sitting and flying once at the start, so there are no new model files to keep in step.
- The computer's mage uses the same keys, so she beats and glides too.
- `fly = 0`, or `duel_rules = 0`, runs the old drifting unchanged.
