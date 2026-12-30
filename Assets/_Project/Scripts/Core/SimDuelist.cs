// How the computer fights by the new rules. It presses the same buttons as a person and has to keep the same rhythm. Its skill decides how well.
// It waits just out of reach, comes in for a short exchange, and backs off to breathe.
namespace SwordAndSpirit.Core
{
public partial class Brain
{
    const int WAIT = 0, COME = 1, PRESS = 2, LEAVE = 3;
    int mood = WAIT; int goal = 3; float pressIn = -1.0f; bool pressed_ = false; bool bluff = false; float openFor = 0.0f; float guardFor = 0.0f; float seen = 9.0f; int reply = 0; bool dashIn = false; float mashed = 0.0f; float turtle = 0.0f; bool wasNear = false; bool wasFlung = false; bool hunting = false;

    void ForgetDuel() { mood = WAIT; pressIn = -1.0f; pressed_ = false; bluff = false; openFor = 0.0f; guardFor = 0.0f; seen = 9.0f; reply = 0; dashIn = false; mashed = 0.0f; turtle = 0.0f; wasNear = false; wasFlung = false; hunting = false; }

    // A finisher is about to land on him: does he see it in time? Harder after a long combo, and when he is out of breath
    public int Answers(Sim me, Sim by)
    {
        int kind = by.training; if (kind == Sim.STANDS || kind == Sim.SWINGS || kind == Sim.FINISHES || kind == Sim.COMBOS) { return Sim.WRONG; }
        float chance = (0.12f + 0.62f * skill) * me.enemy_answers * System.MathF.Pow(0.80f, by.chain) * (me.winded ? 0.45f : 1.0f); if (!me.Handicapped()) { chance = 0.12f + 0.62f * skill; }
        if (by.stabbing) { chance = chance * 0.7f; } if (Roll() > chance) { return Sim.WRONG; } return Roll() < 0.36f ? Sim.PARRIES : Sim.SLIPS;
    }
    public bool Lands(Sim me) { if (me.rival != null && me.rival.Testing()) { return false; } return Roll() < 0.15f + 0.6f * skill; }

    Controls Duelist(Sim me, Sim r, float d, float high, bool man)
    {
        Controls c = new Controls(); float dt = Sim.TICK; me.botLane = (int)(Roll() * 3.999f); if (me.flung) { c.moveY = -1.0f; if (me.reel <= 0.0f && me.y > 1.2f && Roll() < (0.5f + 2.5f * skill) * dt) { c.dash = true; } return c; } if (me.grabbed && Roll() < (0.6f + 3.0f * skill) * dt) { Way(me, me.x - r.x, me.z - r.z, ref c); c.dash = true; return c; }
        mashed = M.Max(0.0f, mashed - 0.35f * dt); turtle = r.blocking && man ? M.Min(2.0f, turtle + dt) : M.Max(0.0f, turtle - 0.8f * dt);
        if (Dodge(me, r, ref c)) { return c; } if (FromArrow(me, r, dt, ref c)) { return c; }
        float reach = me.Reach(Sim.STRIKE1) + 0.25f;
        // He is off his feet: after him, before he is up again
        if (man && r.flung && !wasFlung) { hunting = Roll() < (0.22f + 0.55f * skill) * (me.Handicapped() ? me.enemy_stabs : 1.0f); } wasFlung = man && r.flung; if (!(r.flung || r.Down())) { hunting = false; }
        if (hunting && man && me.state == Sim.MOVE && !me.winded && me.guard > me.finish_breath + 4.0f)
        {
            if (me.StabReady()) { hunting = false; c.heavy = true; mood = LEAVE; left = 0.6f; return c; } Head(me, 0.0f, 1.0f, ref c); if (d > 5.0f && me.guard > me.finish_breath + me.dash_breath + 20.0f) { c.dash = true; } return c;
        }

        // Mid-swing: keep the rhythm, or lose it
        if (me.state == Sim.CUT)
        {
            c.moveY = 1.0f; if (me.cut == Sim.OVERHEAD) { if (bluff && me.t > 0.15f && !me.linked) { bluff = false; c.block = true; mood = COME; left = 1.0f; goal = 2; dashIn = false; } return c; }
            if (!me.touched) { pressIn = -1.0f; pressed_ = false; return c; } if (pressed_) { if (me.link == 0) { pressed_ = me.touchAge > 0.05f; } return c; }
            if (pressIn < 0.0f) { bool good = Roll() < 0.62f + 0.36f * skill; pressIn = good ? Roll(0.02f, 0.13f) : Roll(0.30f, 0.45f); }
            pressIn = pressIn - dt; if (pressIn > 0.0f) { return c; }
            pressed_ = true; pressIn = -1.0f; bool finish = me.chain >= goal || me.guard < me.finish_breath + 6.0f; if (finish) { c.heavy = true; } else { c.light = true; } mood = LEAVE; left = Roll(0.3f, 0.7f); return c;
        }
        pressIn = -1.0f; pressed_ = false; if (me.state != Sim.MOVE && me.state != Sim.SLIP && me.state != Sim.DASH) { return c; }

        // An opening: he missed, he bounced off a guard, he is out of breath
        bool open = man && (r.Missed() || (r.state == Sim.STUN && !r.flung && r.safeT <= 0.0f) || r.state == Sim.REBOUND || (r.state == Sim.CUT && r.dropped && r.touchAge > 0.02f) || (r.winded && !r.blocking)); openFor = open ? openFor + dt : 0.0f;
        if (open && openFor > 0.20f - 0.15f * skill && d < 4.0f && !me.winded && mood != PRESS && me.guard > 22.0f) { mood = COME; left = 0.7f; goal = 2 + (int)(Roll() * (1.5f + 2.0f * skill)); dashIn = d > 2.9f; guardFor = 0.0f; }

        // He is swinging at us
        bool swinging = man && r.state == Sim.CUT && r.t < r.Windup(r.cut) + r.Active(r.cut); if (swinging && r.t < seen) { float a = Roll(); if (r.cut == Sim.OVERHEAD && r.Skilled()) { reply = a < 0.30f + 0.25f * skill ? 4 : a < 0.62f ? 2 : 0; } else { float wary = 0.30f + 0.42f * skill + 0.4f * mashed; reply = a < wary ? 1 : a < wary + 0.14f ? 2 : 0; if (d < 4.0f) { mashed = M.Min(1.0f, mashed + 0.22f); } } } seen = swinging ? r.t : 9.0f;
        if (swinging && d < r.Reach(r.cut) + 1.4f && r.t > 0.21f - 0.15f * skill && (mood != COME || !open))
        {
            if (reply == 1 && me.guard > 18.0f) { guardFor = 0.30f; reply = 0; }
            else if (reply == 2 && me.guard > me.dash_breath + 8.0f) { reply = 0; Way(me, me.x - r.x, me.z - r.z, ref c); c.dash = true; mood = WAIT; left = Roll(0.2f, 0.5f); return c; }
            else if (reply == 4 && d < reach && !me.winded) { reply = 0; c.light = true; c.moveY = 1.0f; mood = PRESS; goal = 2; return c; } // a quick cut stops a slow one
        }
        // He comes into range: a quick cut is faster than anyone can react, so this is a guess
        bool near = man && d < 3.1f; if (near && !wasNear && !open && mood != COME && mood != PRESS && r.state != Sim.STUN)
        {
            float a = Roll(); if (a < 0.30f + 0.12f * skill && me.guard > 20.0f) { guardFor = Roll(0.35f, 0.75f); } else if (a < 0.62f + 0.12f * skill && me.guard > 40.0f) { mood = COME; left = 0.8f; goal = 1 + (int)(Roll() * (2.0f + 2.0f * skill)); dashIn = false; }
            else if (a < 0.84f && me.guard > me.dash_breath + 20.0f && r.vx * (me.x - r.x) + r.vz * (me.z - r.z) > 0.0f) { Way(me, me.x - r.x, me.z - r.z, ref c); c.dash = true; wasNear = near; return c; }
        }
        wasNear = man && d < (wasNear ? 3.7f : 3.1f);
        if (guardFor > 0.0f) { guardFor = guardFor - dt; c.block = true; if (r.state == Sim.REBOUND && d < 3.0f && Roll() < (4.0f + 8.0f * skill) * dt) { guardFor = 0.0f; mood = COME; left = 0.6f; goal = 2; dashIn = false; } return c; }

        if (left <= 0.0f)
        {
            side = Roll() < 0.5f ? -1.0f : 1.0f;
            if (mood == WAIT) { if (me.guard > 55.0f || r.winded) { mood = COME; left = 1.8f; goal = 1 + (int)(Roll() * (2.2f + 2.4f * skill)); dashIn = Roll() < 0.35f; } else { left = 0.25f; } }
            else if (mood == LEAVE || mood == PRESS) { mood = WAIT; left = Roll(1.1f, 3.4f) * (1.25f - 0.45f * skill); } else { mood = LEAVE; left = 0.4f; }
        }

        if (mood == WAIT)
        {
            if (d > 5.0f) { left = M.Max(left, 1.5f); } // the standoff starts when they are close enough for one
            // Circling, slowly enough to stay calm
            float in_ = d > 7.0f ? 1.0f : d > 4.9f ? 0.45f : d < 3.2f ? -0.48f : d < 4.0f ? -0.22f : 0.0f; Head(me, side * (M.Abs(in_) > 0.6f ? 0.2f : 0.36f), in_, ref c); if (man && d < 2.6f && r.state == Sim.MOVE && Roll() < 1.2f * dt * (1.0f + skill)) { left = 0.0f; } return c;
        }
        if (mood == LEAVE)
        {
            Head(me, side * 0.45f, -1.0f, ref c); if (d < 2.4f && me.guard > 62.0f && me.state == Sim.MOVE && Roll() < 2.2f * dt) { Way(me, me.x - r.x, me.z - r.z, ref c); c.dash = true; } if (d > 5.0f) { left = 0.0f; } return c;
        }
        // Coming in
        Head(me, 0.0f, d > 1.5f ? 1.0f : 0.2f, ref c); if (me.winded) { mood = LEAVE; left = 0.8f; return c; } if (M.Abs(high) > 1.8f) { return c; }
        if (dashIn && d > 2.9f && d < 5.2f && me.guard > me.dash_breath + 30.0f) { dashIn = false; c.dash = true; return c; }
        if (d < reach)
        {
            float a = Roll(); float heavy = man ? (open ? 0.10f : 0.22f) + 0.55f * M.Min(1.0f, turtle) : 0.0f; mood = PRESS; left = 0.9f;
            if (a < heavy) { c.heavy = true; bluff = man && !open && Roll() < 0.18f + 0.30f * skill; } else { c.light = true; }
        }
        else if (man && d < 3.2f && !dashIn && Roll() < 2.0f * dt) { c.thrust = true; mood = PRESS; left = 0.9f; }
        return c;
    }
}
}
