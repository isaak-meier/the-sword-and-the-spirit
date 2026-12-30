// Training against the other swordsman. No rounds and no mages: he does one thing over and over, so you can work on your answer to it.
// Whoever is left alone for a moment heals, and whoever goes down gets up again.
namespace SwordAndSpirit.Core
{
public partial class Sim
{
    public const int STANDS = 1, GUARDS = 2, SWINGS = 3, FINISHES = 4, PUNISHES = 5, FIGHTS = 6, COMBOS = 7; // what the training partner does. 0 = a real match, or the sandbag
    const float TRAIN_Z = 2.2f;
    public int training = 0;

    public void StartTraining(Sim other, int kind)
    {
        if (training != kind) { ClearLab(); } if (rival != null && training > 0) { training = kind; rival.blocking = false; rival.brain.Forget(); return; } // he only changes his mind: nobody moves
        rival = other; other.rival = this; other.robot = true; other.mageDriven = false; other.stones = stones; other.topples = topples; other.stoneBase = OURS; other.tree = tree; tree.Seed(); other.brain.Seed(977u);
        training = kind; wins = 0; other.wins = 0; matchOver = false; bagFights = false; foesOn = false; NewRound();
    }

    void NewTraining()
    {
        Reset(-TRAIN_Z, 0.0f); rival.Reset(TRAIN_Z, 180.0f); if (Magic()) { mageZ = -12.0f; mageWasZ = mageZ; }  rival.mageOut = true; phase = FIGHT; phaseT = 9.0f; rival.phase = FIGHT; lastWinner = 0;
    }

    void StepTraining(Controls sword, Controls mage)
    {
        Sim r = rival; phaseT = phaseT + TICK; robot = mageMode; mageDriven = false; Controls none = new Controls(); Controls his = none;
        if (phase == FIGHT) { his = r.brain.Train(r, training); } if (Testing() && !r.fallen) { r.health = r.fighter_health; r.guard = r.guard_max; r.winded = false; }
        r.phase = phase; r.phaseT = phaseT; Step(sword); StepMage(mage, TICK); r.Step(his); r.StepMage(none, TICK); Heal(TICK); r.Heal(TICK); if (Testing()) { StepLab(TICK); }
        if (phase == FIGHT && (fallen || r.fallen)) { phase = OVER; phaseT = 0.0f; lastWinner = fallen ? 2 : 1; }
        if (phase == OVER && phaseT > (slain != WHOLE || r.slain != WHOLE ? 2.7f : 1.7f))
        {
            if (fallen) { NewTraining(); return; }
            float atX = r.x; float atZ = r.z; r.Reset(atZ, Deg(M.Atan2(x - atX, z - atZ))); r.x = atX; r.prevX = atX; r.StartMotion(); r.mageOut = true; phase = FIGHT; phaseT = 9.0f; // he gets up where he fell
        }
    }

    void Heal(float dt) { if (!fallen && hurtT > 2.0f) { health = M.Min(fighter_health, health + fighter_health * dt); } }

    // His swing is over and it touched nobody
    public bool Missed() { return state == CUT && (bodyCut & 1) == 0 && !touched && t > Windup(cut) + Active(cut); }
}

public partial class Brain
{
    float beat = 0.0f; int beats = 0; float backT = 9.0f; bool pounce = false;

    public Controls Train(Sim me, int kind)
    {
        if (kind == Sim.FIGHTS) { return Fight(me); }
        Controls c = new Controls(); Sim r = me.rival; float dt = Sim.TICK; me.swordTell = me.enemy_tell; float dx = r.x - me.x; float dz = r.z - me.z; float d = Flat(dx, dz); beat = beat + dt; backT = backT + dt;
        float to = Sim.Deg(M.Atan2(dx, dz)); me.camYaw = Sim.TurnTo(me.camYaw, to, 540.0f * dt); bool free = me.state == Sim.MOVE; if (free && Flat(me.vx, me.vz) < 0.6f) { me.yaw = Sim.TurnTo(me.yaw, to, 400.0f * dt); }
        if (kind == Sim.COMBOS)
        {
            // Takes everything, then comes back for more
            if (free && !r.labLive && r.labAge > 0.35f && r.Grounded() && d > 2.0f) { Head(me, 0.0f, M.Min(1.0f, (d - 1.7f) * 0.8f), ref c); } return c;
        }
        // Knocked a long way from the middle: he walks back, unless you are on him
        if (kind != Sim.SWINGS && Flat(me.x, me.z) > 7.0f && d > 3.5f && me.hurtT > 1.2f) { Way(me, -me.x, -me.z, ref c); c.moveX = c.moveX * 0.6f; c.moveY = c.moveY * 0.6f; return c; }
        if (kind == Sim.GUARDS) { c.block = true; return c; }
        if (kind == Sim.SWINGS)
        {
            // Two cuts and an overhead, always on the same beat
            float ahead = d > 2.0f ? M.Min(1.0f, (d - 1.7f) * 0.8f) : d < 1.3f ? -0.4f : 0.0f; if (free) { Head(me, 0.0f, ahead, ref c); }
            if (free && beat > 1.5f && d < 2.4f) { beat = 0.0f; beats = beats + 1; me.botLane = (beats / 3) % 4; if (beats % 3 == 0) { c.heavy = true; } else { c.light = true; } }
            return c;
        }
        if (kind == Sim.FINISHES)
        {
            // Walks up and finishes, from a different side every time: the dot, or the way out
            float ahead = d > 2.0f ? M.Min(1.0f, (d - 1.6f) * 0.8f) : d < 1.3f ? -0.4f : 0.0f; if (free) { Head(me, 0.0f, ahead, ref c); }
            if (free && beat > 1.9f && d < 2.4f && r.state != Sim.STUN && r.safeT <= 0.0f) { beat = 0.0f; beats = beats + 1; me.botLane = (beats + (int)(Roll() * 2.999f)) % 4; c.heavy = true; }
            return c;
        }
        if (kind == Sim.PUNISHES)
        {
            // Stays just out of reach, slips back if you swing close enough to hit him, and comes in behind the blade if it missed
            me.swordTell = me.enemy_tell * 0.25f; bool swinging = r.state == Sim.CUT && r.t < r.Windup(r.cut) + r.Active(r.cut);
            if (swinging && !pounce && free && r.t > 0.05f && d < r.Reach(r.cut) + 3.0f) { pounce = true; if (d < r.Reach(r.cut) + 1.0f && backT > 0.45f) { Way(me, -dx, -dz, ref c); c.dash = true; backT = 0.0f; return c; } }
            if (pounce && r.Missed() && free) { pounce = false; c.moveY = 1.0f; if (d < 5.0f) { c.thrust = true; } return c; }
            if (r.state != Sim.CUT) { pounce = false; }
            if (free) { Head(me, 0.35f * side, d > 3.6f ? 0.6f : d < 2.9f ? -0.6f : 0.0f, ref c); } if (beat > 2.4f) { beat = 0.0f; side = -side; }
        }
        return c;
    }
}
}
