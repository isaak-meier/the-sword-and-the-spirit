// The spear. Left click: two short jabs and a long one. Guard spins it like a staff. E sweeps the feet, and no guard stops that.
// Q throws it: a beam that strikes at once, like a perfect arrow. Then his hands are empty until it comes back to him.
namespace SwordAndSpirit.Core
{
public partial class Sim
{
    public const int SPEAR = 3, WEAPONS = 3;
    public const int NOTE_THROW = 10, NOTE_PIERCE = 11, NOTE_SPUN = 12, NOTE_RETURN = 13;
    public const float SPEAR_TIP = 1.55f, SPEAR_BUTT = 0.50f, SPREAD = 0.52f; // metres from his right hand to the tip, to the other end, and to his left hand

    public bool cocking = false; public float cockT = 0.0f; float bufThrow = 0.0f; bool hurled = true; // drawn back to throw, and since when
    public float spearAway = 0.0f;                                                                     // seconds until it is back in his hands. 0 = he has it
    public bool spearStuck = false; public V spearWay; V spearAt; bool spearInBag = false;             // where it is meanwhile
    public bool tripped = false;                                                                       // his feet were swept from under him
    float spin = 0.0f, spinWas = 0.0f, spinOn = 0.0f; int spun = 0;                                     // turns of the staff, and how much of it is a staff right now

    bool Spears(int kind) { return weapon == SPEAR && cut == kind; }
    static float Of(int k, float jab, float far, float sweep, float hurl) { return k == STRIKE3 ? far : k == OVERHEAD ? sweep : k == THRUST ? hurl : jab; }

    void ResetSpear() { cocking = false; bufThrow = 0.0f; hurled = true; spearAway = 0.0f; spearStuck = false; tripped = false; spin = 0.0f; spinWas = 0.0f; spinOn = 0.0f; }

    // Before anything else each step: Q means throw, and without the spear there is nothing to fight with
    void SpearPresses(ref Controls c)
    {
        if (weapon != SPEAR || robot) { return; }
        if (c.thrust) { bufThrow = input_buffer; } c.thrust = false;
        if (spearAway > 0.0f) { c.light = false; c.heavy = false; c.block = false; if (spearAway > input_buffer) { bufThrow = 0.0f; } }
        if (cocking) { c.block = false; c.light = false; c.heavy = false; }
    }

    void SpearStep(Controls c, float dt)
    {
        bufThrow = bufThrow - dt;
        if (spearAway > 0.0f) { spearAway = spearAway - dt; if (spearAway <= 0.0f) { spearAway = 0.0f; spearStuck = false; if (weapon == SPEAR) { Tell(NOTE_RETURN, Vec(x, y + 1.2f, z), Vec(0.0f, 1.0f, 0.0f), 1.0f, false); } } }
        if (weapon != SPEAR) { cocking = false; return; }
        bool ready = state == MOVE || (state == CUT && Recovered()) || (state == DASH && t > dash_time * 0.6f);
        if (!cocking && bufThrow > 0.0f && ready && spearAway <= 0.0f && lockT <= 0.0f && !charging) { if (state != MOVE) { Enter(MOVE); } cocking = true; cockT = 0.0f; bufThrow = 0.0f; strike = 0; blocking = false; ClearQueue(); PickQuick(); }
        if (state != MOVE) { cocking = false; } if (!cocking) { aiming = false; return; }
        // A tap throws at whoever is nearest to where you look. Hold it and the camera comes in, and it goes where the dot is.
        cockT = cockT + dt; aiming = c.thrustHeld && (aiming || cockT > 0.16f); if (aiming) { quickAt = bowTarget; } else if (cockT < 0.16f) { PickQuick(); }
        cutPitch = SpearPitch(); if (cockT < throw_windup || c.thrustHeld) { return; }
        cocking = false; aiming = false; hurled = false; cut = THRUST; cutHit = true; swung = true; dotCut = false; drawn = false; cutRoll = 0.0f; cutAngle = 0.0f; footing = ATTACK; faceTo = SpearYaw(); stepFoot = 1; Enter(CUT); t = throw_windup;
    }

    float SpearYaw() { float dx = quickAt.x - x; float dz = quickAt.z - z; return dx * dx + dz * dz < 0.5f ? camYaw : Deg(M.Atan2(dx, dz)); }
    float SpearPitch() { float dx = quickAt.x - x; float dz = quickAt.z - z; return Clamp(Deg(M.Atan2(quickAt.y - (y + 1.5f), M.Max(0.8f, M.Sqrt(dx * dx + dz * dz)))), -55.0f, 65.0f); }

    void Hurl()
    {
        hurled = true; V chest = Vec(x, y + 1.42f, z); V way = Norm(Sub(quickAt, chest)); V from = Add(chest, Mul(way, 0.75f)); Tell(NOTE_THROW, from, way, 1.0f, true);
        spearAway = M.Max(0.05f, spear_back); Beam(from, way, throw_damage, true); AddShake(0.40f); Kick(-0.32f, 0.0f);
    }

    // The middle of the thrown spear, while it stands in something
    public V SpearSpot() { return spearInBag ? Add(Vec(bagX, 0.0f, bagZ), spearAt) : spearAt; }
    // How solid the spear in his hands is: 0 = thrown, 1 = there. It comes back out of light.
    public float SpearHere() { return spearAway <= 0.0f ? 1.0f : 0.0f; }

    // ---- What it touches ----
    // rel = degrees off to the side of whatever it might hit, edge = half its width in degrees, p = how far the blow has come
    bool Pierced(float rel, float edge, float p)
    {
        if (cut == THRUST) { return false; } if (cut == OVERHEAD) { return M.Abs(rel) <= 125.0f && Sweep(p) <= rel; }
        return p >= 0.45f && M.Abs(rel) <= (cut == STRIKE3 ? 9.0f : 11.0f) + edge;
    }

    // The sweep: over a jump, but through any guard
    int Trip(float px, float pz, float damage, float pushX, float pushZ, float seconds)
    {
        if (fallen || safeT > 0.0f || Untouchable() || y > under + 0.35f) { return MISSED; }
        float bx = px - x; float bz = pz - z; float bl = M.Max(0.01f, M.Sqrt(bx * bx + bz * bz)); guardSpot = Vec(x + bx / bl * 0.55f, y + 1.2f, z + bz / bl * 0.55f); bool held = blocking;
        float across = pushX * M.Cos(Rad(yaw)) - pushZ * M.Sin(Rad(yaw)); hurtSide = Clamp(across / M.Max(0.1f, M.Sqrt(pushX * pushX + pushZ * pushZ)) * 2.5f, -1.0f, 1.0f);
        Stagger(seconds, pushX, pushZ); tripped = true; hurtHeavy = true; hurtRun = 1; freeze = 0.12f; AddShake(1.0f); Kick(0.7f, hurtSide * 6.0f); events = events | EV_HURT; if (held) { events = events | EV_BREAK; }
        vy = 3.0f; y = M.Max(y, under + 0.01f); safeT = seconds + 0.35f; Wound(damage); return HURT;
    }

    // 0 = on his feet, 1 = flat on his back
    float Lying(float since) { if (state != STUN || !tripped) { return 0.0f; } return M.Max(layFrom * (flung ? 1.0f : 0.0f), Smooth(since / 0.24f)) * (1.0f - Smooth((since - (stunFor - 0.40f)) / 0.38f)); }

    // ---- Spinning it ----
    void StepSpin(float dt)
    {
        spinWas = spin; bool on = weapon == SPEAR && blocking && !charging; spinOn = Chase(spinOn, on ? 1.0f : 0.0f, on ? 26.0f : 16.0f);
        if (on) { spin = spin + spin_speed * dt * (1.0f - 0.85f * Jolt(stopT, 9.0f)); } // a blow against it slows it for a moment
        else if (Frac(spin) > 0.0f) { float whole = System.MathF.Floor(spin) + 1.0f; spin = M.Min(whole, spin + spin_speed * 2.2f * dt); if (spin >= whole) { spin = 0.0f; spinWas = spinWas - whole; } } // it finishes the turn it is in
        int half = (int)System.MathF.Floor(spin * 2.0f); if (on && half != spun) { Tell(NOTE_SPUN, Vec(x, y + 1.2f, z), Vec(0.0f, 1.0f, 0.0f), 0.0f, false); } spun = half;
        if (spin > 4096.0f) { spin = spin - 4096.0f; spinWas = spinWas - 4096.0f; }
    }
    public float spinning { get { return spinOn; } }                          // 0..1, for the blur it leaves
    public float spinTurn { get { return Clamp(spin_speed / 2.6f, 0.3f, 1.4f); } } // how long that blur is
    public V SpinWay() { return Turn(Vec(0.0f, 0.0f, 1.0f), figFace); }
}
}
