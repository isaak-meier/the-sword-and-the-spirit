// The computer player. It presses the same buttons a person would, so it can do nothing a person cannot.
// It notices things late, changes its mind, and leaves openings on purpose.
namespace SwordAndSpirit.Core
{
public partial class Brain
{
    const int NEAR = 0; const int CIRCLE = 1; const int STRIKE = 2; const int SMASH = 3; const int LUNGE = 4; const int GUARD = 5; const int AWAY = 6; const int LEAP = 7;

    public float skill = 0.45f; // 0 = sleepy, 1 = ruthless
    uint dice = 5u;

    // Swordsman
    int plan = NEAR; float left = 0.0f; float side = 1.0f; int blows = 0; float pressed = 9.0f; float leapT = 6.0f; float leapFor = 0.0f; bool flying = false;
    float theirT = 9.0f; int answer = 0; float pressure = 0.0f; bool counter = false; int starsSeen = 0; float dodgeT = 9.0f; float dodgeX = 0.0f; float dodgeZ = 0.0f;

    // Mage
    float castIn = 2.0f; int want = 0; float goalX = 0.0f; float goalY = 0.0f; float goalZ = 0.0f; bool goalSet = false; bool atMage = false; float drift = 0.0f; float wardFor = 0.0f; bool threatWas = false; float threatT = 0.0f; bool minded = false;

    public void Seed(uint s) { dice = s; }
    float Roll() { dice = unchecked(dice * 1664525u + 1013904223u); return (dice >> 8) / 16777216.0f; }
    float Roll(float low, float high) { return low + (high - low) * Roll(); }

    public void Forget()
    {
        plan = NEAR; left = Roll(0.1f, 0.5f); blows = 0; pressed = 9.0f; leapT = Roll(6.0f, 11.0f); flying = false; theirT = 9.0f; answer = 0; pressure = 0.0f; counter = false; starsSeen = 0; dodgeT = 9.0f; beat = 0.0f; beats = 0; backT = 9.0f; pounce = false; ForgetDuel();
        castIn = Roll(1.2f, 2.4f); goalSet = false; wardFor = 0.0f; threatWas = false; drift = Roll() * 6.0f;
    }

    // ---- The swordsman ----
    public Controls Fight(Sim me)
    {
        Controls c = new Controls(); Sim r = me.rival; float dt = Sim.TICK; left = left - dt; pressed = pressed + dt; leapT = leapT - dt; dodgeT = dodgeT + dt; pressure = M.Max(0.0f, pressure - 0.22f * dt); if (me.Handicapped()) { me.swordTell = counter ? me.enemy_tell * 0.35f : me.enemy_tell; } if (me.fallen || r.fallen) { return c; }

        if (plan == LEAP) { return Leap(me, r, c); }
        // Who to go for: usually the other swordsman; a spirit that is close; or their mage while she lies on the ground
        float gx = r.x; float gz = r.z; bool man = true; float d = Flat(gx - me.x, gz - me.z);
        if ((r.downT > 1.0f || (r.mageStands && r.downT <= 0.0f)) && r.MageHere() && r.mageY < 2.0f) { float m = Flat(r.mageX - me.x, r.mageZ - me.z); if (m < 12.0f && m < d * 1.6f) { gx = r.mageX; gz = r.mageZ; d = m; man = false; } }
        for (int i = 0; i < me.foes.Length; i++) { Foe f = me.foes[i]; if (!f.on || f.hunter) { continue; } float m = Flat(f.at.x - me.x, f.at.z - me.z); if (m < 2.8f && m < d - 1.0f) { gx = f.at.x; gz = f.at.z; d = m; man = false; } }
        float to = Sim.Deg(M.Atan2(gx - me.x, gz - me.z)); me.camYaw = Sim.TurnTo(me.camYaw, to, 420.0f * dt); float high = man ? r.y - me.y : 0.0f;
        if (me.Skilled()) { if (man && leapT <= 0.0f && r.MageHere() && r.downT <= 0.0f && mood == WAIT && me.state == Sim.MOVE && me.Grounded() && d > 3.2f && Flat(r.mageX - me.x, r.mageZ - me.z) < 15.0f) { leapT = Roll(12.0f, 20.0f); if (Roll() < 0.6f) { LeapNow(me); return Leap(me, r, c); } } return Climb(me, r, d, man, dt) ? Leap(me, r, c) : Duelist(me, r, d, high, man); }

        // The end of his combo, or a blow that bounced off: hit back
        if (man && d < 3.1f && me.state == Sim.MOVE && plan == GUARD && (r.state == Sim.STUN || r.state == Sim.REBOUND || (r.state == Sim.CUT && r.t > r.Windup(r.cut) + r.Active(r.cut) + 0.03f && r.cut != Sim.STRIKE1)) && Roll() < (3.0f + 9.0f * skill) * dt) { plan = STRIKE; blows = 3; left = 1.0f; counter = true; pressed = 9.0f; }
        if (Dodge(me, r, ref c)) { return c; } if (FromArrow(me, r, dt, ref c)) { return c; }
        if (man && Answer(me, r, d, ref c)) { return c; }

        bool free = me.state == Sim.MOVE; float reach = 2.2f + (me.robot ? 0.0f : 0.0f);
        // Someone standing up on a column: walk around below for a moment, then jump up after him
        bool above = man && r.under > me.under + 1.4f && r.Grounded(); perch = above ? perch + dt : 0.0f;
        if (above) { if (perch > perchFor && free && me.Grounded() && d > 1.5f) { perch = 0.0f; perchFor = Roll(1.0f, 3.0f); LeapUp(me, r); return Leap(me, r, c); } if (plan == NEAR || plan == STRIKE || plan == SMASH || plan == LUNGE) { plan = CIRCLE; left = 0.4f; } }
        if (left <= 0.0f && free) { Choose(me, r, d, man); }
        if (man && (r.state == Sim.STUN || r.state == Sim.REBOUND) && d < 3.0f && plan != STRIKE && plan != SMASH && free && r.safeT <= 0.0f) { plan = STRIKE; blows = 3; left = 1.2f; } // an opening

        float moveX = 0.0f; float moveY = 0.0f;
        if (plan == NEAR) { moveY = d > 2.6f ? 1.0f : 0.3f; if (d < 3.0f) { left = 0.0f; } else if (d > 7.0f && Roll() < (r.weapon == Sim.BOW ? 1.4f : 0.4f) * dt) { c.dash = true; } }
        if (plan == CIRCLE) { moveX = side * 0.62f; moveY = d > 4.6f ? 0.6f : d < 2.9f ? -0.5f : 0.05f; if (d > 7.5f) { left = 0.0f; } }
        if (plan == AWAY) { moveY = -0.9f; moveX = side * 0.4f; if (d > 5.0f) { left = 0.0f; } }
        if (plan == GUARD) { c.block = true; moveX = side * 0.5f; moveY = d > 3.0f ? 0.5f : 0.0f; }
        if (plan == STRIKE)
        {
            moveY = 1.0f; bool swinging = me.state == Sim.CUT;
            if (!swinging && d < reach && blows > 0 && pressed > 0.12f && M.Abs(high) < 1.8f) { c.light = true; pressed = 0.0f; blows = blows - 1; }
            else if (swinging && blows > 0 && pressed > 0.16f && me.t > me.Windup(me.cut) + me.Active(me.cut) * 0.6f && d < 3.0f) { c.light = true; pressed = 0.0f; blows = blows - 1; }
            if (blows <= 0 && !swinging && pressed > 0.2f) { counter = false; Rest(d); } if (left < -0.8f) { left = 0.0f; plan = CIRCLE; }
        }
        if (plan == SMASH) { moveY = d > 1.6f ? 1.0f : 0.0f; if (free && d < 2.7f && blows > 0) { c.heavy = true; blows = 0; pressed = 0.0f; } if (blows <= 0 && free && pressed > 0.4f) { Rest(d); } if (left < -0.8f) { left = 0.0f; plan = CIRCLE; } }
        if (plan == LUNGE) { moveY = d > 3.2f ? 1.0f : 0.2f; if (free && d < 3.5f && blows > 0) { c.thrust = true; blows = 0; pressed = 0.0f; } if (blows <= 0 && free && pressed > 0.4f) { Rest(d); } if (left < -0.8f) { left = 0.0f; plan = CIRCLE; } }
        Head(me, moveX, moveY, ref c); return c;
    }

    // Picks the next thing to do. Fresh every half second or so.
    void Choose(Sim me, Sim r, float d, bool man)
    {
        side = Roll() < 0.5f ? -1.0f : 1.0f; float a = Roll(); float push = 0.42f + 0.33f * skill; counter = false;
        if (man && d < 4.2f && Roll() < pressure * (0.45f + 0.75f * skill) && me.guard > 30.0f) { plan = GUARD; left = Roll(0.6f, 1.2f); return; } // he keeps swinging: let him
        if (man && leapT <= 0.0f && r.MageHere() && r.downT <= 0.0f && d > 3.2f && Flat(r.mageX - me.x, r.mageZ - me.z) < 15.0f)
        {
            leapT = Roll(9.0f, 15.0f); if (a < 0.8f) { LeapNow(me); return; }
        }
        if (d > 6.5f) { plan = NEAR; left = Roll(0.5f, 1.0f); return; }
        if (!man) { plan = STRIKE; blows = 3; left = 1.6f; return; }
        if (d > 3.4f)
        {
            if (a < push * 0.45f) { plan = STRIKE; blows = 1 + (int)(Roll() * 2.99f); left = 1.6f; }
            else if (a < push * 0.75f) { plan = LUNGE; blows = 1; left = 1.4f; }
            else { plan = CIRCLE; left = Roll(0.5f, 1.3f); }
            return;
        }
        if (r.blocking && a < 0.40f) { plan = SMASH; blows = 1; left = 1.2f; return; }
        if (a < push) { plan = STRIKE; blows = Roll() < 0.35f ? 2 : 3; left = 1.2f; return; }
        if (a < push + 0.12f) { plan = SMASH; blows = 1; left = 1.2f; return; }
        if (a < push + 0.40f) { plan = GUARD; left = Roll(0.5f, 1.1f); return; }
        plan = AWAY; left = Roll(0.3f, 0.7f);
    }

    // After attacking he gives ground for a moment. That is the player's turn.
    void Rest(float d) { side = Roll() < 0.5f ? -1.0f : 1.0f; if (Roll() < 0.35f + 0.25f * skill) { plan = GUARD; left = Roll(0.35f, 0.8f); } else { plan = d < 2.5f ? AWAY : CIRCLE; left = Roll(0.5f, 1.2f) * (1.3f - 0.5f * skill); } }

    // Reacts to a swing, but only once he has had time to see it, and not every time
    bool Answer(Sim me, Sim r, float d, ref Controls c)
    {
        bool swinging = r.state == Sim.CUT && r.t < r.Windup(r.cut) + r.Active(r.cut); if (!swinging) { theirT = 9.0f; answer = 0; return false; }
        if (r.t < theirT) { float a = Roll(); float guards = 0.25f + 0.55f * skill; answer = a < guards ? 1 : a < guards + 0.15f ? 2 : 3; if (d < 4.0f) { pressure = M.Min(1.0f, pressure + 0.22f); } } theirT = r.t; // one decision per swing
        if (r.weapon == Sim.SPEAR && r.cut == Sim.OVERHEAD) { if (answer != 3 && d < r.Reach(r.cut) + 1.0f && r.t > r.Windup(r.cut) - 0.15f && me.Grounded()) { answer = 3; c.jump = true; c.jumpHeld = true; return true; } return false; } // a guard is no use against a sweep
        if (answer == 3 || d > r.Reach(r.cut) + 1.3f || r.t < 0.24f - 0.14f * skill) { return false; }
        if (me.state != Sim.MOVE && !(me.state == Sim.CUT && me.Recovered())) { return false; }
        if (answer == 2) { answer = 3; Way(me, me.x - r.x, me.z - r.z, ref c); c.dash = true; plan = CIRCLE; left = 0.3f; return true; }
        c.block = true; return true;
    }

    int arrowSeen = 0; float arrowGuard = 0.0f;
    // An arrow on its way: guard it, dash aside, or not notice in time
    bool FromArrow(Sim me, Sim r, float dt, ref Controls c)
    {
        arrowGuard = arrowGuard - dt; if (arrowGuard > 0.0f && (me.state == Sim.MOVE || (me.state == Sim.CUT && me.Recovered()))) { c.block = true; me.camYaw = Sim.TurnTo(me.camYaw, Sim.Deg(M.Atan2(r.x - me.x, r.z - me.z)), 900.0f * dt); return true; }
        if (r.cocking && r.cockT > 0.15f && Roll() < (0.6f + 2.4f * skill) * dt) { arrowGuard = 0.55f; } // he is about to throw
        for (int i = 0; i < r.arrows.Length; i++)
        {
            Arrow a = r.arrows[i]; if (!a.on || a.stuck || a.id <= arrowSeen) { continue; } float dx = me.x - a.at.x; float dz = me.z - a.at.z; float d = Flat(dx, dz); float fast = M.Max(1.0f, Flat(a.v.x, a.v.z)); if (d / fast > 0.30f) { continue; }
            arrowSeen = a.id; if ((dx * a.v.x + dz * a.v.z) / (M.Max(0.1f, d) * fast) < 0.9f || Roll() > 0.12f + 0.55f * skill) { continue; }
            if (Roll() < 0.62f) { arrowGuard = 0.36f; c.block = true; } else { float way = Roll() < 0.5f ? -1.0f : 1.0f; dodgeX = -a.v.z * way; dodgeZ = a.v.x * way; dodgeT = 0.0f; Way(me, dodgeX, dodgeZ, ref c); c.dash = true; } return true;
        }
        return false;
    }

    // Gets out from under a falling star
    bool Dodge(Sim me, Sim r, ref Controls c)
    {
        if (dodgeT < 0.12f) { Way(me, dodgeX, dodgeZ, ref c); return true; }
        for (int i = 0; i < r.stars.Length; i++)
        {
            Star s = r.stars[i]; int bit = 1 << i; if (!s.on) { starsSeen = starsSeen & ~bit; continue; } if (s.high || (starsSeen & bit) != 0 || s.time - s.t > 0.42f) { continue; }
            starsSeen = starsSeen | bit; float dx = me.x - s.to.x; float dz = me.z - s.to.z; float d = Flat(dx, dz); if (d > r.star_radius + 0.5f || Roll() > 0.25f + 0.6f * skill) { continue; }
            if (d < 0.3f) { float a = Roll() * 6.28f; dx = M.Sin(a); dz = M.Cos(a); } dodgeX = dx; dodgeZ = dz; dodgeT = 0.0f; Way(me, dx, dz, ref c); c.dash = true; return true;
        }
        return false;
    }

    float perch = 0.0f; float perchFor = 1.6f; bool atMan = false;
    // Someone standing up on a column: after a moment he jumps up after him
    bool Climb(Sim me, Sim r, float d, bool man, float dt)
    {
        bool above = man && r.under > me.under + 1.4f && r.Grounded(); perch = above ? perch + dt : 0.0f; if (!above || perch < perchFor || me.state != Sim.MOVE || !me.Grounded() || d < 1.5f) { return false; }
        perch = 0.0f; perchFor = Roll(1.0f, 3.0f); LeapUp(me, r); return true;
    }
    void LeapUp(Sim me, Sim r) { plan = LEAP; flying = false; atMan = true; leapFor = Sim.Clamp((r.under - me.under + 2.6f) / me.super_height, me.super_least, 1.0f) * me.super_charge; left = leapFor + 4.0f; }
    public void LeapNow(Sim me) { plan = LEAP; flying = false; atMan = false; leapFor = Sim.Clamp((me.rival.mageY + 2.8f) / me.super_height, me.super_least, 1.0f) * me.super_charge; left = leapFor + 4.0f; }

    // The super jump, aimed at their mage
    Controls Leap(Sim me, Sim r, Controls c)
    {
        float theirX = atMan ? r.x : r.mageX; float theirY = atMan ? r.y + 1.4f : r.mageY; float theirZ = atMan ? r.z : r.mageZ; float dx = theirX - me.x; float dz = theirZ - me.z; float d = Flat(dx, dz); me.camYaw = Sim.TurnTo(me.camYaw, Sim.Deg(M.Atan2(dx, dz)), 420.0f * Sim.TICK);
        if (!flying)
        {
            if (me.state != Sim.MOVE || left <= 0.0f || (me.winded && !me.charging)) { plan = CIRCLE; left = 0.4f; return c; }
            c.block = true; c.jumpHeld = me.blocking; if (me.charging && me.charge * me.super_charge >= leapFor) { c.jumpHeld = false; flying = true; } return c;
        }
        if (d > 0.9f) { c.moveY = 1.0f; } me.swordTell = 0.0f; float soon = 0.14f; float up = theirY - 0.6f - (me.y + me.vy * soon + 1.1f); float nx = dx - (me.vx - (atMan ? r.vx : r.mageVX)) * soon; float nz = dz - (me.vz - (atMan ? r.vz : r.mageVZ)) * soon; if (M.Min(d, Flat(nx, nz)) < 1.7f && M.Abs(up) < 1.4f && pressed > 0.3f && me.state == Sim.MOVE) { c.light = true; pressed = 0.0f; }
        if (me.Grounded() && left < 3.4f || left <= 0.0f || me.state == Sim.STUN) { flying = false; plan = CIRCLE; left = 0.5f; } return c;
    }

    static float Flat(float x, float z) { return M.Sqrt(x * x + z * z); }

    // Pushes the stick toward a direction in the world
    static void Way(Sim me, float x, float z, ref Controls c)
    {
        float l = M.Max(0.01f, Flat(x, z)); x = x / l; z = z / l; float r = Sim.Rad(me.camYaw); c.moveX = x * M.Cos(r) - z * M.Sin(r); c.moveY = x * M.Sin(r) + z * M.Cos(r);
    }

    // Walks that way, but around pillars and stones, and never into the wall
    void Head(Sim me, float moveX, float moveY, ref Controls c)
    {
        float size = M.Min(1.0f, Flat(moveX, moveY)); if (size < 0.02f) { return; } float r = Sim.Rad(me.camYaw); float wx = (moveX * M.Cos(r) + moveY * M.Sin(r)) / size; float wz = (moveY * M.Cos(r) - moveX * M.Sin(r)) / size;
        for (int i = 0; i < me.stones.Length; i++)
        {
            bool stone = i < Sim.COLUMN; float top = me.StoneTop(i); if (top < 0.4f || me.y > top - 0.3f) { continue; }
            float ox = me.stones[i].x - me.x; float oz = me.stones[i].z - me.z; float d = Flat(ox, oz); float ahead = ox * wx + oz * wz; if (d > 2.6f || ahead <= 0.0f) { continue; }
            float across = ox * wz - oz * wx; if (M.Abs(across) > 1.25f) { continue; }
            if (stone && d < 1.5f && me.state == Sim.MOVE && pressed > 0.3f) { c.light = true; pressed = 0.0f; } // in the way: cut it down
            float turn = across > 0.0f ? 1.0f : -1.0f; float px = -oz / d * turn; float pz = ox / d * turn; if (px * wx + pz * wz < -0.2f) { px = -px; pz = -pz; } wx = wx * 0.35f + px; wz = wz * 0.35f + pz; float l = M.Max(0.01f, Flat(wx, wz)); wx = wx / l; wz = wz / l;
        }
        float out_ = Flat(me.x, me.z); if (out_ > Sim.ARENA_R - 2.5f && wx * me.x + wz * me.z > 0.0f) { wx = wx - me.x / out_ * 1.6f; wz = wz - me.z / out_ * 1.6f; side = -side; }
        Way(me, wx, wz, ref c); c.moveX = c.moveX * size; c.moveY = c.moveY * size;
    }

    // ---- The mage ----
    public Controls Cast(Sim me)
    {
        Controls c = new Controls(); Sim r = me.rival; float dt = Sim.TICK; castIn = castIn - dt; drift = drift + dt; if (me.Inside()) { goalSet = false; return Dots(me); } if (me.mageOut || me.downT > 0.0f) { goalSet = false; return c; }

        // She keeps to her own side and never stops drifting
        float home = me.stoneBase == 0 ? 180.0f : 0.0f; float a = Sim.Rad(home + 46.0f * M.Sin(drift * 0.23f) + 14.0f * M.Sin(drift * 0.71f)); float far = Sim.ARENA_R * 0.55f; float wx = M.Sin(a) * far - me.mageX; float wz = M.Cos(a) * far - me.mageZ;
        float up = me.mage_height + 1.5f * M.Sin(drift * 0.4f) - me.mageY; c.jumpHeld = up > 0.8f; c.sink = up < -0.8f;

        // Short of mana, she goes and gets some
        if (me.Magic())
        {
            thirsty = me.mana < 34.0f || (thirsty && me.Thirsty()); int gate = -1; float least = 999.0f; if (thirsty) { for (int i = 0; i < Grove.PORTALS; i++) { if (!me.tree.Ready(i, me.stoneBase == 0 ? 0 : 1)) { continue; } V p = me.tree.At(i); float e = Flat(p.x - me.mageX, p.z - me.mageZ) + (p.z * (me.stoneBase == 0 ? 1.0f : -1.0f) > 8.0f ? 5.0f : 0.0f); if (e < least) { least = e; gate = i; } } }
            if (gate >= 0) { V p = me.tree.At(gate); wx = (p.x - me.mageX) * 2.0f; wz = (p.z - me.mageZ) * 2.0f; }
            MindMarks(me, r, dt);
        }

        // Danger: something about to hit her
        bool threat = false;
        for (int i = 0; i < me.foes.Length; i++) { Foe f = me.foes[i]; if (f.on && f.hunter && f.wind > 0.30f) { threat = true; } }
        for (int i = 0; i < r.stars.Length; i++) { Star s = r.stars[i]; if (s.on && s.high && s.time - s.t < 0.45f) { threat = true; } }
        float jx = me.mageX - r.x; float jz = me.mageZ - r.z; float near = Flat(jx, jz); if (r.y > 5.0f && near < 4.0f && M.Abs(r.y + 1.7f - me.mageY) < 3.5f) { threat = true; wx = jx * 3.0f; wz = jz * 3.0f; }
        if (threat && !threatWas) { minded = Roll() < 0.30f + 0.6f * skill; threatT = 0.0f; } threatWas = threat; threatT = threatT + dt; if (threat && me.Magic() && me.mageHealth <= 1 && me.CanBlink() && Roll() < 0.02f * skill) { me.Blink(); } if (threat && minded && threatT > 0.20f - 0.12f * skill) { wardFor = 0.25f; }
        wardFor = wardFor - dt; if (wardFor > 0.0f) { c.block = true; }

        float l = M.Max(1.0f, Flat(wx, wz)); wx = wx / l; wz = wz / l; float t = Sim.Rad(me.mageYaw); c.moveX = (wx * M.Cos(t) - wz * M.Sin(t)) * 0.8f; c.moveY = (wx * M.Sin(t) + wz * M.Cos(t)) * 0.8f;

        // Spells: decide, turn to point, cast
        if (!goalSet && castIn <= 0.35f) { Pick(me, r); }
        float gx = goalX; float gy = goalY; float gz = goalZ; if (!goalSet) { gx = r.x; gy = 0.0f; gz = r.z; } else if (atMage) { gx = r.mageX; gy = r.mageY - 0.6f; gz = r.mageZ; }
        float dx = gx - me.mageX; float dz = gz - me.mageZ; float yaw = Sim.Deg(M.Atan2(dx, dz)); float pitch = Sim.Deg(M.Atan2(me.mageY - gy, M.Max(0.5f, Flat(dx, dz))));
        me.mageYaw = Sim.TurnTo(me.mageYaw, yaw, 150.0f * dt); me.magePitch = me.magePitch + Sim.Clamp(pitch - me.magePitch, -110.0f * dt, 110.0f * dt);
        if (goalSet && castIn <= 0.0f && wardFor <= 0.0f && M.Abs(Sim.Wrap(yaw - me.mageYaw)) < 2.0f && M.Abs(pitch - me.magePitch) < 1.5f)
        {
            c.spell = want + 1; c.light = true; goalSet = false; castIn = me.mage_pace * Roll(0.7f, 1.35f) * (1.25f - 0.5f * skill);
        }
        if (goalSet && castIn < -1.5f) { goalSet = false; castIn = 0.3f; }
        return c;
    }

    // Her own way out, and a surprise for whoever uses the other one
    bool thirsty = false; float markIn = 3.0f; float trapIn = 7.0f;
    void MindMarks(Sim me, Sim r, float dt)
    {
        markIn = markIn - dt; if (markIn <= 0.0f) { markIn = Roll(14.0f, 26.0f); if (!me.markOn || me.markSeen) { me.SetMark(); } }
        if (!r.markOn || !r.markSeen || r.trapped) { trapIn = Roll(4.0f, 11.0f); return; } trapIn = trapIn - dt; if (trapIn <= 0.0f && me.mana > me.trap_mana + 10.0f) { trapIn = 9.0f; if (Roll() < 0.25f + 0.6f * skill) { me.mana = me.mana - me.trap_mana; me.LayTrap(); } }
    }

    // Quicksand under whoever is after her partner, or wind around her partner when he is in trouble
    bool Ground(Sim me, Sim r)
    {
        if (me.training > 0 || r.fallen || me.fallen) { return false; } float d = Flat(r.x - me.x, r.z - me.z); float a = Roll();
        if (a < 0.10f + 0.06f * skill && r.under < 0.3f && r.y < 0.5f && !r.Sandy(r.x, r.z) && !me.Sandy(r.x, r.z) && me.mana > me.sand_mana + 8.0f) { float miss = (1.15f - skill) * 1.6f; return me.Command(Sim.SAND, r.x + r.vx * 0.35f + Roll(-miss, miss), r.z + r.vz * 0.35f + Roll(-miss, miss), 0.0f); }
        bool aimed = false; for (int i = 0; i < r.stars.Length; i++) { if (r.stars[i].on) { aimed = true; } } if (r.weapon == Sim.BOW && d > 5.0f) { aimed = true; }
        if (a > 0.90f - 0.06f * skill && d > 4.0f && (aimed || me.health < me.fighter_health * 0.45f) && !me.gales[0].on && me.under < 0.3f && me.mana > me.gale_mana + 8.0f) { return me.Command(Sim.GALE, me.x, me.z, Sim.Deg(M.Atan2(r.x - me.x, r.z - me.z))); } return false;
    }

    void Pick(Sim me, Sim r)
    {
        if (me.Magic() && Ground(me, r)) { goalSet = false; castIn = me.mage_pace * Roll(0.8f, 1.4f); return; }
        goalSet = true; atMage = false; float a = Roll(); int around = 0; for (int i = 0; i < r.foes.Length; i++) { if (r.foes[i].on) { around = around + 1; } }
        float miss = (1.15f - skill) * 2.0f; float lead = 0.55f + me.spellTell; float b = Roll() * 6.28f; float off = Roll() * miss; goalY = 0.0f;
        goalX = r.x + r.vx * lead * 0.6f + M.Sin(b) * off; goalZ = r.z + r.vz * lead * 0.6f + M.Cos(b) * off; want = Sim.STAR; if (r.under > 1.4f && a > 0.3f) { goalX = r.x + M.Sin(b) * off * 0.5f; goalY = r.under + 0.9f; goalZ = r.z + M.Cos(b) * off * 0.5f; return; }
        if (a < 0.22f && around < 2) { want = Sim.SPIRIT; goalX = (r.x + me.x) * 0.5f + M.Sin(b) * 3.0f; goalZ = (r.z + me.z) * 0.5f + M.Cos(b) * 3.0f; return; }
        if (a < 0.48f && r.MageHere() && r.downT <= 0.0f) { atMage = true; return; }
        if (a < 0.60f && Flat(r.x - me.x, r.z - me.z) > 3.2f && r.y < 0.5f) { want = Sim.STONE; goalX = r.x + r.vx * 0.3f; goalZ = r.z + r.vz * 0.3f; }
        float d = Flat(goalX, goalZ); if (d > Sim.ARENA_R - 1.5f) { goalX = goalX * (Sim.ARENA_R - 1.5f) / d; goalZ = goalZ * (Sim.ARENA_R - 1.5f) / d; }
    }
}
}
