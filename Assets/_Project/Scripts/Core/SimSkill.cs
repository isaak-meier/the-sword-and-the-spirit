// What makes the sword a game of skill.
// A swing that touches nothing leaves him open. A combo goes on only if the next press comes as the blade lands. Everything costs breath.
// E finishes, at any point in a combo: the longer the combo, the further it throws. Just before a finisher lands time slows down, and whoever
// it is about to hit gets one chance: click the point of the blade to parry it, or dodge away from it.
namespace SwordAndSpirit.Core
{
public partial class Sim
{
    public const int SLIP = 6;                                                     // another state: getting out of the way of a finisher, or beating it aside
    public const int HIGH = 0, LOW = 1, FROM_LEFT = 2, FROM_RIGHT = 3;             // where a finisher comes from, as whoever it is meant for sees it
    public const int UP = 0, DOWN = 1, LEFT = 2, RIGHT = 3, BEAT = 4;              // ways out of it. BEAT = parried
    public const int UNDECIDED = 0, PARRIES = 1, SLIPS = 2, WRONG = 3;             // what will become of it
    public const int NOTE_ONTIME = 14, NOTE_DROP = 15, NOTE_DEADLY = 16, NOTE_BEAT = 17, NOTE_SLIP = 18, NOTE_FLUNG = 19, NOTE_GLINT = 20, NOTE_WINDED = 21, NOTE_FEINT = 22, NOTE_TECH = 23, NOTE_FUMBLE = 24, NOTE_AWAY = 25;

    // The only way out: away from the blade. From above, drop back under it. From below, hop over it.
    public static int WayOut(int lane) { return lane == HIGH ? DOWN : lane == LOW ? UP : lane == FROM_LEFT ? RIGHT : LEFT; }

    public bool Rules() { return duel_rules > 0.5f; }
    public bool Skilled() { return Rules() && weapon == SWORD; }
    public static bool IsChain(int k) { return k >= STRIKE1 || k == THRUST || k == TO_LEFT || k == TO_RIGHT; }
    public bool Person() { return !robot; }

    // This swing
    public bool touched = false; public float touchAge = 9.0f; // has the blade met anything, and how long ago
    public bool linked = false;                                // it carries on from the one before
    public int link = 0;                                       // the next one is on its way: 1 = cut, 2 = finisher, 3 = thrust
    public bool dropped = false;                               // pressed too early, or twice: the combo is over
    int early = 0; float earlyAge = 9.0f; bool blockHeld = false;
    public int chain = 0;                                      // hits so far in this combo
    public int lane = HIGH; float keyX = 0.0f; float keyY = 0.0f; public int botLane = HIGH;
    public float dotReach = 0.1f;                              // how close to the dot counts right now
    public float tempo = 1.0f;                                 // how fast the fight is running: 1 = real time
    float offX = 0.0f; float offY = 0.0f;                      // how far the crosshair has been moved off his chest
    public bool sharp = false;                                 // struck out of a calm: hits harder
    float slipOpen = 0.0f; bool landed = false; float landAt = 0.0f;

    // Breath: the bar at the bottom
    float restT = 0.0f; public bool winded = false;

    // Being thrown, and getting up
    public bool flung = false; float techAge = 9.0f; bool techTried = false; float airFor = 0.0f;

    // The deadly moment
    public Sim doomer; public float doomAge = 0.0f; public float doomFor = 0.0f; // whose finisher is about to land on him. Real seconds since it began, and how long he has
    public int fate = UNDECIDED; public bool fumbled = false; public int slipWay = -1; float wasX = 0.0f; float wasY = 0.0f;
    public float tipX = 0.0f; public float tipY = 0.0f;                          // the point of the blade on the screen, for him to click
    float doomFar = 3.1f; float doomSide = 1.35f;                               // where the camera goes for it. Further back when he is lying down
    public float doomIn = 0.0f;                                                  // 0..1, how far the camera has closed in
    public int edge = 0; float edgeT = 0.0f;                                     // he answered a finisher: his next combo starts further along

    // The standoff
    public float still = 0.0f; public bool focused = false; float focusLeft = 0.0f; public float tension = 0.0f;

    void ResetSkill()
    {
        ResetCombo(); touched = false; touchAge = 9.0f; linked = false; link = 0; dropped = false; early = 0; chain = 0; sharp = false; slipOpen = 0.0f; landed = false; restT = 0.0f; winded = false; flung = false; techAge = 9.0f; techTried = false;
        doomer = null; fate = UNDECIDED; fumbled = false; slipWay = -1; edge = 0; edgeT = 0.0f; still = 0.0f; focused = false;
    }

    // ---- Breath ----
    void Spend(float cost)
    {
        if (!Rules()) { return; } guard = M.Max(0.0f, guard - cost); restT = breath_wait;
        if (guard <= 0.0f && !winded) { winded = true; Tell(NOTE_WINDED, Vec(x, y + 1.5f, z), Vec(0.0f, 1.0f, 0.0f), 0.0f, false); }
    }
    void Gain(float some) { guard = M.Min(guard_max, guard + some); if (guard >= winded_until) { winded = false; } }

    void Breathe(float dt)
    {
        restT = restT - dt; if (restT > 0.0f || fallen || state == CUT || state == DASH || state == STUN) { return; }
        Gain(breath_back * (blocking ? 0.1f : 1.0f) * (still > 0.3f ? 1.35f : 1.0f) * dt);
    }

    // Can this blow reach him at all right now?
    public bool Untouchable() { return state == SLIP || (state == DASH && (!Rules() || t < dash_safe)); }

    // ---- Presses ----
    // Runs even while everything is frozen on a hit, so the timing is the same with or without the freeze
    void DuelPresses(ref Controls c)
    {
        touchAge = touchAge + TICK; earlyAge = earlyAge + TICK; bool raise_ = c.block && !blockHeld; blockHeld = c.block; keyX = c.moveX; keyY = c.moveY; techAge = techAge + TICK;
        if (Melee() && flung && c.dash && reel <= 0.0f && !Grounded() && !airDash && !winded && airFor > 0.1f) { flung = false; tripped = false; Enter(MOVE); } // he has his wits back before he lands: out of it
        if (flung && !techTried && (c.dash || c.jump || raise_)) { techTried = true; techAge = 0.0f; } if (flung) { c.dash = false; c.jump = false; }
        if (doomer != null) { c = new Controls(); return; }
        if (!Rules()) { return; }
        if (winded) { c.dash = false; c.jump = false; if (!charging && Grounded()) { c.jumpHeld = false; } if (weapon == SWORD) { c.light = false; c.heavy = false; c.thrust = false; } }
        if (Awaits(ref c) || (Melee() && touched && !dropped && state == CUT && (bufJump > 0.0f || c.jump))) { return; } if (!Skilled() || state != CUT || t >= EndOf()) { return; }
        // A feint: guard, while the blade is still going back
        if (raise_ && !linked && t < Windup(cut) * 0.92f && (rival == null || rival.doomer != this)) { Spend(feint_breath); Tell(NOTE_FEINT, bones[B_BLADE].b, Vec(0.0f, 1.0f, 0.0f), 0.0f, false); Enter(MOVE); return; }
        int want = c.light ? 1 : c.heavy ? 2 : c.thrust ? 3 : 0; if (want == 0) { return; }
        if (!IsChain(cut)) { if (t < EndOf() - input_buffer) { c.light = false; c.heavy = false; c.thrust = false; } return; } // nothing follows a finisher
        if (touched && link == 0 && !dropped && touchAge > combo_window + (want == 2 ? 0.08f : 0.0f)) { LabPress(CLICK_LATE, touchAge); return; } // too late for this combo: the start of a new one
        c.light = false; c.heavy = false; c.thrust = false;
        if (dropped) { return; } if (link > 0 || early > 0) { LabPress(CLICK_TWICE, touched ? touchAge : 0.0f); Drop(); return; }
        if (touched) { LabPress(CLICK_GOOD, touchAge); Link(want); } else { early = want; earlyAge = 0.0f; }
    }

    void Link(int want) { link = want; Tell(NOTE_ONTIME, hitSpot, Vec(0.0f, 1.0f, 0.0f), chain, want == 2); }
    void Drop() { dropped = true; link = 0; early = 0; if (touched) { Tell(NOTE_DROP, bones[B_BLADE].b, Vec(0.0f, 1.0f, 0.0f), 0.0f, false); } }

    // The blade has met something
    void Touch()
    {
        if (touched) { return; } if (!Skilled()) { if (Melee() && weapon == SPEAR) { touched = true; touchAge = 0.0f; } return; } touched = true; touchAge = 0.0f; chain = chain + 1; Gain(breath_hit); if (early == 0) { return; }
        LabPress(dropped ? CLICK_TWICE : earlyAge <= combo_early ? CLICK_GOOD : CLICK_EARLY, -earlyAge); if (earlyAge <= combo_early && !dropped) { int want = early; early = 0; Link(want); } else { Drop(); }
    }

    // How long this swing holds him, all in all
    float EndOf() { return Windup(cut) + Active(cut) + Recovery(cut) + (dropped && touched ? drop_more : 0.0f); }
    bool Free() // may he do something else already?
    {
        float on = t - Windup(cut) - Active(cut); if (on < 0.0f) { return false; } if (!touched || dropped) { return t >= EndOf(); }
        return on >= Recovery(cut) * (link > 0 ? chain_cancel : IsChain(cut) ? 0.55f : CancelAt(cut));
    }

    // Called as a cut starts
    void Commit(int kind, bool on)
    {
        linked = on; link = 0; dropped = false; early = 0; touched = false; touchAge = Melee() ? touchAge : 9.0f; slipOpen = 0.0f; landed = false; if (!Skilled()) { return; }
        if (!on) { chain = edgeT > 0.0f ? edge : 0; sharp = focused; focused = false; still = 0.0f; if (Melee() && rival != null && rival.Trapped()) { chain = chain > rival.juggle ? chain : rival.juggle; linked = true; } } edgeT = 0.0f;
        Spend(smashing ? smash_breath : kind == OVERHEAD ? finish_breath : kind == THRUST ? thrust_breath : strike_breath);
        // The keys choose where a finisher comes from: A his left, D his right, S low. Otherwise high.
        lane = robot ? botLane : keyX < -0.4f ? FROM_RIGHT : keyX > 0.4f ? FROM_LEFT : keyY < -0.4f ? LOW : HIGH;
    }

    // ---- What a hit does ----
    // The damage of this swing to a swordsman, before it lands
    public float Hurts()
    {
        float hurt; if (cut == OVERHEAD) { hurt = finish_hurt + finish_more * (Melee() && chain > 4 ? 4 : chain); } else { hurt = cut_hurt * (cut == STRIKE3 ? 1.2f : cut == THRUST ? 0.9f : 1.0f) * (Melee() ? 1.0f : System.MathF.Pow(combo_fade, chain)); }
        return hurt * (sharp && !linked ? focus_power : 1.0f);
    }

    void CutRival(Sim r)
    {
        V way = Throw(); float bx = x - r.x; float bz = z - r.z; float bl = M.Max(0.01f, M.Sqrt(bx * bx + bz * bz)); r.guardSpot = Vec(r.x + bx / bl * 0.55f, r.y + 1.2f, r.z + bz / bl * 0.55f);
        bool facing = bl < 0.3f || M.Abs(Wrap(Deg(M.Atan2(bx, bz)) - r.yaw)) < 90.0f;
        if (r.blocking && facing)
        {
            float push = 5.2f; r.Spend(block_breath); r.freeze = 0.08f; r.AddShake(0.35f); r.stopT = 0.0f; r.stopHeavy = cut == THRUST; r.Kick(0.28f, 0.0f); r.vx = way.x * push; r.vz = way.z * push; r.events = r.events | EV_BLOCK;
            if (r.guard <= 0.0f) { r.Stagger(break_time, way.x * push, way.z * push); r.events = r.events | EV_BREAK; r.guard = winded_until * 0.5f; }
            BounceBack(false, way); chain = 0; return;
        }
        if (Melee()) { MeleeCut(r, way); return; } float hurt = Hurts(); if (hurt >= r.health && CanSlay(r)) { Slay(r, hurt); return; } r.hurtSide = Side(way, r.yaw); r.hurtHeavy = false; float kick = cut_push + 0.45f * chain; if (chain >= (int)combo_most - 1) { FlingRival(r, way, 6.0f, 3.6f, hurt); Tell(NOTE_AWAY, hitSpot, way, 0.0f, false); Touch(); dropped = true; link = 0; chain = 0; return; } // nobody is held for ever
        r.Stagger(cut_stun, way.x * kick, way.z * kick); r.hurtRun = r.hurtRun + 1; r.freeze = 0.07f; r.AddShake(0.6f); r.Kick(0.35f, r.hurtSide * 2.4f); r.events = r.events | EV_HURT; Struck(r, hurt, false, way); r.Wound(hurt); Touch();
    }

    // What the attacker sees and feels of a hit that got through
    void Struck(Sim r, float hurt, bool big, V way)
    {
        float dx = r.x - x; float dz = r.z - z; float d = M.Max(0.01f, M.Sqrt(dx * dx + dz * dz)); hitSpot = Vec(x + dx / d * (d - 0.25f), M.Max(r.y, y) + (big && lane == LOW ? 0.6f : 1.15f), z + dz / d * (d - 0.25f)); hitWay = way;
        totalDamage = totalDamage + hurt; combo = combo + 1; comboT = 0.0f; freeze = Freeze(cut) * hit_stop * (big ? 1.25f : 1.0f); r.freeze = freeze + 0.02f; AddShake(big ? 0.9f : 0.36f);
        Kick(big ? -0.55f : -0.22f, (cut == STRIKE1 ? 1.0f : -1.0f) * (big ? 2.6f : 1.3f)); events = events | (big ? EV_BIGHIT : EV_HIT); if (y > under && vy < 2.5f) { vy = 2.5f; }
    }

    static float Side(V way, float facing) { float across = way.x * M.Cos(Rad(facing)) - way.z * M.Sin(Rad(facing)); return Clamp(across * 2.5f, -1.0f, 1.0f); }

    void FlingRival(Sim r, V way, float knock, float up, float hurt)
    {
        if (Melee()) { MeleeFling(r, way, knock, up, hurt); return; }
        r.hurtSide = Side(way, r.yaw); r.Stagger(9.0f, way.x * knock, way.z * knock); r.flung = true; r.tripped = true; r.techTried = false; r.techAge = 9.0f; r.airFor = 0.0f; r.safeT = 9.0f; r.hurtHeavy = true; r.hurtRun = 0; r.vy = up; r.y = M.Max(r.y, r.under + 0.01f);
        r.freeze = 0.12f; r.AddShake(1.0f); r.Kick(0.8f, r.hurtSide * 5.0f); r.events = r.events | EV_HURT; r.Tell(NOTE_FLUNG, Vec(r.x, r.y + 1.0f, r.z), way, knock, false); Struck(r, hurt, true, way); r.Wound(hurt);
    }

    // In the air after a finisher: steer, then land on your feet or on your back
    void StepFlung(float wx, float wz, float dt)
    {
        airFor = airFor + dt; if (!Grounded()) { vx = vx + wx * fling_steer * dt; vz = vz + wz * fling_steer * dt; if (robot && vy < 0.0f && !techTried && y - under < 0.45f) { techTried = true; if (brain.Lands(this)) { techAge = 0.0f; } } return; }
        if (airFor < 0.10f || fallen || Rebounds()) { return; } juggle = 0; flung = false; airFor = 0.0f;
        if (techAge <= tech_window)
        {
            float l = M.Sqrt(wx * wx + wz * wz); float s = M.Max(0.01f, M.Sqrt(vx * vx + vz * vz)); dashX = l > 0.2f ? wx / l : vx / s; dashZ = l > 0.2f ? wz / l : vz / s; tripped = false; ClearQueue(); Enter(DASH); safeT = dash_time + 0.1f; Tell(NOTE_TECH, Vec(x, y + 0.2f, z), Vec(dashX, 0.0f, dashZ), 0.0f, false); return;
        }
        stunFor = t + down_time; safeT = down_time + 0.12f; landT = 0.0f; AddShake(0.4f); events = events | EV_LAND;
    }

    // ---- The deadly moment ----
    bool CanReach(Sim r)
    {
        if (stabbing) { if (r.fallen || r.flung || !r.tripped || r.state != STUN || r.doomer != null || doomer != null) { return false; } float sx = r.ChestX() - x; float sz = r.ChestZ() - z; return sx * sx + sz * sz < 1.5f * 1.5f; }
        if (r.fallen || r.safeT > 0.0f || r.Sheltered(Vec(x, y + 1.1f, z)) || r.Untouchable() || r.doomer != null || doomer != null || (M.Abs(r.y - y) > 1.7f && !(Melee() && r.Trapped() && r.y > y && r.y - y < 2.5f))) { return false; }
        float dx = r.x - x; float dz = r.z - z; float d = M.Sqrt(dx * dx + dz * dz); return d <= Reach(cut) + BODY_R + 0.15f && (d < 0.5f || M.Abs(Wrap(Deg(M.Atan2(dx, dz)) - yaw)) < 55.0f);
    }

    float Impact() { return Windup(cut) + Active(cut) * (stabbing ? 0.95f : 0.5f); }

    void StepFinisher(Sim r)
    {
        if (landed || touched || r == null) { return; }
        if (Melee() && !stabbing && r.doomer == null && r.Trapped() && r.y > r.under + 0.25f) { if (t >= Impact() && t < Windup(cut) + Active(cut) && CanReach(r)) { r.fate = UNDECIDED; Land(r); } return; } // in the air there is no way out
        if (r.doomer == this) { r.StepDoomed(this); if (t >= landAt) { Land(r); } return; }
        if (t >= Impact() - deadly_lead && t < Windup(cut) + Active(cut) * (stabbing ? 1.0f : 0.7f) && CanReach(r)) { landAt = M.Max(Impact(), t + deadly_lead * 0.6f); r.Doom(this); }
    }

    void Doom(Sim by)
    {
        bool held = state == STUN; if (!held) { Enter(MOVE); } else { stunFor = M.Max(stunFor, t + deadly_lead + 0.12f); }
        blocking = false; charging = false; charge = 0.0f; cocking = false; aiming = false; pulling = false; ClearQueue(); bufCut = 0.0f; bufDash = 0.0f; bufJump = 0.0f; link = 0; vx = vx * 0.3f; vz = vz * 0.3f; freeze = 0.0f; by.freeze = 0.0f;
        doomer = by; doomAge = 0.0f; doomFar = by.stabbing ? 4.7f : 3.1f; doomSide = by.stabbing ? 0.45f : 1.35f; fate = UNDECIDED; fumbled = false; slipWay = -1; offX = 0.0f; offY = 0.0f; float less = M.Max(0.45f, 1.0f - deadly_less * by.chain) * (winded ? 0.8f : 1.0f);
        doomFor = Person() ? deadly_time * less : by.Person() ? deadly_watch : 0.0f;
        Tell(NOTE_DEADLY, by.bones[B_BLADE].b, Vec(0.0f, 1.0f, 0.0f), by.lane, Person());
    }

    // The computer makes up its mind halfway through
    void StepDoomed(Sim by) { if (robot && fate == UNDECIDED && by.t >= by.landAt - deadly_lead * 0.55f) { int now = brain.Answers(this, by); if (now == PARRIES) { Beat(by); } else if (now == SLIPS) { SlipAway(WayOut(by.lane), by); } else { fate = WRONG; } } }

    // Real time runs on while the fight crawls: what is left of the swing is stretched over what is left of the moment
    bool Slowed(out float pace)
    {
        pace = 1.0f; Sim v = doomer != null ? this : rival != null && rival.doomer != null ? rival : null; if (v == null || (!v.Person() && !v.doomer.Person())) { return false; }
        float left = v.doomer.landAt - v.doomer.t; float real = v.doomFor - v.doomAge; if (left <= 0.0f || real <= 0.0f) { return true; } pace = Clamp(left / real, 0.02f, 1.0f); return true;
    }

    // Everything the player does while it lasts: once per drawn frame
    void DoomInput(ref Controls c, float dt)
    {
        dotReach = dot_size * (c.pad ? pad_dot : 1.0f); doomAge = doomAge + dt; float unit = 0.017453293f / TanHalf() * dot_speed; offX = Clamp(offX + c.lookX * unit, -2.0f, 2.0f); offY = Clamp(offY + c.lookY * unit, -1.4f, 1.4f);
        Sim by = doomer; float chestX; float chestY; Onto(Vec(by.x, by.y + 1.15f, by.z), out chestX, out chestY); dotX = Clamp(chestX + offX, -1.55f, 1.55f); dotY = Clamp(chestY + offY, -0.95f, 0.95f); offX = dotX - chestX; offY = dotY - chestY; // it starts on him, so it is about as far to every side
        Onto(by.bones[B_BLADE].b, out tipX, out tipY); tipX = Clamp(tipX, -1.45f, 1.45f); tipY = Clamp(tipY, -0.88f, 0.88f); V from = Toward(by); float to = Deg(M.Atan2(from.x, from.z)) - 14.0f; float ease = 1.0f - M.Exp(-7.0f * dt); camYaw = Wrap(camYaw + Wrap(to - camYaw) * ease); camPitch = camPitch + ((by.stabbing ? 18.0f : 7.0f) - camPitch) * ease;
        int way = -1; if (c.moveX < -0.5f && wasX >= -0.5f) { way = LEFT; } if (c.moveX > 0.5f && wasX <= 0.5f) { way = RIGHT; } if (c.moveY > 0.5f && wasY <= 0.5f) { way = UP; } if (c.moveY < -0.5f && wasY >= -0.5f) { way = DOWN; }
        if (fate == UNDECIDED && doomAge > 0.05f)
        {
            if (c.light && !fumbled) { float dx = tipX - dotX; float dy = tipY - dotY; if (dx * dx + dy * dy <= dotReach * dotReach) { Beat(by); } else { fumbled = true; Tell(NOTE_FUMBLE, by.bones[B_BLADE].b, Vec(0.0f, 1.0f, 0.0f), 0.0f, false); } }
            else if (way >= 0) { SlipAway(way, by); }
        }
    }

    // Which way the blow comes from. A man on his back has the other one standing over him, so there it is the way he came
    V Toward(Sim by) { return by.stabbing ? Vec(-by.killX, 0.0f, -by.killZ) : Norm(Vec(by.x - x, 0.0f, by.z - z)); }

    void Beat(Sim by) { fate = PARRIES; slipWay = BEAT; OffTheFloor(); Enter(SLIP); by.landAt = by.t; }
    void OffTheFloor() { if (tripped && state == STUN) { getUp = 0.18f; } tripped = false; }

    void SlipAway(int way, Sim by)
    {
        bool right = way == WayOut(by.lane); fate = right ? SLIPS : WRONG; slipWay = way; doomFor = M.Min(doomFor, doomAge + (right ? 0.16f : 0.12f)); V to = Toward(by); V side = Vec(to.z, 0.0f, -to.x); float fast = right ? 1.0f : 0.45f; yaw = Deg(M.Atan2(to.x, to.z));
        if (way == UP) { vx = -to.x * 0.8f; vz = -to.z * 0.8f; vy = 5.4f * fast; y = M.Max(y, under + 0.01f); } else if (way == DOWN) { vx = -to.x * slip_speed * 0.8f * fast; vz = -to.z * slip_speed * 0.8f * fast; } else { float s = way == RIGHT ? slip_speed * fast : -slip_speed * fast; vx = side.x * s; vz = side.z * s; }
        OffTheFloor(); Enter(SLIP);
    }

    // What came of it
    void Land(Sim r)
    {
        landed = true; r.doomer = null; V way = Norm(Vec(r.x - x, 0.0f, r.z - z)); r.guardSpot = Vec(r.x - way.x * 0.55f, r.y + 1.25f, r.z - way.z * 0.55f);
        if (r.fate == PARRIES)
        {
            r.Gain(parry_breath); r.edge = 2; r.edgeT = parry_stagger + 0.3f; r.stopT = 0.0f; r.stopHeavy = false; r.events = r.events | EV_PARRY; r.Tell(NOTE_BEAT, r.guardSpot, way, 1.0f, true); r.freeze = 0.16f; r.AddShake(0.5f); r.Kick(-0.35f, 0.0f);
            chain = 0; BounceBack(true, way); freeze = 0.16f; Sim eyes = stoneBase == 0 ? this : r; eyes.slowFor = 0.22f; return;
        }
        if (r.fate == SLIPS)
        {
            slipOpen = slip_open + (stabbing ? stab_stuck : 0.0f); r.edge = 1; r.edgeT = 0.9f; r.Spend(slip_breath); r.Tell(NOTE_SLIP, Vec(r.x, r.y + 1.0f, r.z), way, 1.0f, true); chain = 0; AddShake(0.2f); return;
        }
        if (r.state == SLIP) { r.Enter(MOVE); }
        if (stabbing) { Stab(r); return; } if (Hurts() >= r.health && CanSlay(r)) { Slay(r, Hurts()); return; }
        int hits = Melee() && chain > 4 ? 4 : chain; float knock = finish_knock + finish_push * hits; float up = finish_lift + 0.55f * hits; V right = Vec(way.z, 0.0f, -way.x);
        if (lane == LOW) { up = up * 1.45f; knock = knock * 0.7f; } if (lane == FROM_LEFT) { way = Norm(Sub(way, Mul(right, 0.55f))); } if (lane == FROM_RIGHT) { way = Norm(Add(way, Mul(right, 0.55f))); }
        FlingRival(r, way, knock, up, Hurts()); Touch(); chain = 0;
    }

    // Where a spot in the world is on the screen. 1 = half the screen height
    public bool Onto(V p, out float sx, out float sy)
    {
        float a = Rad(lookYaw); float b = Rad(lookPitch); V d = Vec(p.x - eyeX, p.y - eyeY, p.z - eyeZ); float side = d.x * M.Cos(a) - d.z * M.Sin(a); float flat = d.x * M.Sin(a) + d.z * M.Cos(a);
        float deep = flat * M.Cos(b) - d.y * M.Sin(b); float high = d.y * M.Cos(b) + flat * M.Sin(b); if (deep < 0.05f) { sx = 0.0f; sy = 0.0f; return false; } float th = TanHalf(); sx = side / deep / th; sy = high / deep / th; return true;
    }

    // ---- Every step ----
    void StepSkill(float dt)
    {
        edgeT = edgeT - dt; if (doomer != null && (doomer.state != CUT || doomer.landed || doomer.fallen || fallen || rival != doomer)) { doomer = null; if (state == SLIP && fate != UNDECIDED) { fate = UNDECIDED; } }
        // The standoff: both of them near, and neither doing anything
        float d = 99.0f; if (rival != null) { float dx = rival.x - x; float dz = rival.z - z; d = M.Sqrt(dx * dx + dz * dz); }
        bool quiet = Rules() && rival != null && !fallen && !rival.fallen && phase == FIGHT && state == MOVE && Grounded() && !charging && !aiming && doomer == null && hurtT > 0.5f && d > 1.9f && d < 11.0f && vx * vx + vz * vz < 3.9f * 3.9f;
        still = quiet ? still + dt : M.Max(0.0f, still - 5.0f * dt);
        if (quiet) { focusLeft = 0.9f; if (!focused && still >= focus_time && weapon == SWORD && focus_power > 1.0f) { focused = true; Tell(NOTE_GLINT, bones[B_BLADE].b, Vec(0.0f, 1.0f, 0.0f), 0.0f, false); } }
        else { focusLeft = focusLeft - dt; if (focusLeft <= 0.0f || state == STUN) { focused = false; } }
        bool both = quiet && still > 0.35f && rival.still > 0.35f; tension = Clamp(tension + (both ? 1.1f : -4.5f) * dt, 0.0f, 1.0f);
    }
}
}
