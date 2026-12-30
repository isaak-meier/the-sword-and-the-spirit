// Knockback and combos in the manner of the platform fighters.
// The more hurt he is, the further he flies, and the further he flies, the longer he cannot act. How the attacker steps chooses the angle: forward
// sends him away, standing still pops him up, stepping back throws him high. A blow that lands can be broken off into a jump, a dash or another
// weapon, so one hit leads to the next. Doing the same thing again is worth less every time. Whoever is flying can lean on the stick to bend his path.
namespace SwordAndSpirit.Core
{
public partial class Sim
{
    public const int NOTE_LAUNCH = 43, NOTE_BOUNCE = 44, NOTE_CANCEL = 45;
    // Moves, for noticing repeats. A cut or a jab counts as a different move for each way of stepping
    const int M_CUT = 1, M_THRUST = 4, M_FINISH = 5, M_SMASH = 6, M_SPIKE = 7, M_JAB = 8, M_LONG = 11, M_SWEEP = 12, M_THROW = 13, M_QUICK = 14, M_ARROW = 15;

    public int juggle = 0; public float juggleHurt = 0.0f; public float flew = 0.0f;      // hits he has taken without a moment to himself, what they cost him, and how fast the last one sent him off
    public float reel = 0.0f;                                                             // seconds until he can do something about it while he flies
    float freeT = 9.0f; float layFrom = 0.0f; bool bend = false; bool spiked = false; bool bounced = false; readonly int[] used = new int[16]; int usedCount = 0;
    int nextKind = 0; float nextAge = 9.0f;                                               // an attack pressed while the other weapon was still on its way

    public bool Melee() { return Rules() && melee > 0.5f; }
    /// Being hit around, with no say in it
    public bool Trapped() { return state == STUN && juggle > 0 && !fallen && !(Grounded() && tripped && !flung); }
    public bool Airborne() { return y > under + 0.05f; }

    void ResetCombo() { juggle = 0; juggleHurt = 0.0f; flew = 0.0f; reel = 0.0f; freeT = 9.0f; layFrom = 0.0f; bend = false; spiked = false; bounced = false; usedCount = 0; nextKind = 0; nextAge = 9.0f; }

    // Can this blow be broken off? Only if it hit something and the rhythm is still there
    public bool HitCancel() { return Melee() && state == CUT && touched && !dropped && !stabbing && !smashing && t >= Windup(cut) + Active(cut) * 0.55f; }

    // How worn he is: 0 = fresh, 1 = about to go down
    public float Worn() { if (rival != null && rival.Testing()) { return Clamp(rival.labWorn + (rival.labLive ? rival.labHurt : 0.0f) / M.Max(1.0f, fighter_health), 0.0f, 1.0f); } return Clamp(1.0f - health / M.Max(1.0f, fighter_health), 0.0f, 1.0f); }

    int Repeats(int move) { int n = 0; for (int i = 0; i < usedCount; i++) { if (used[i] == move) { n = n + 1; } } return n; }

    // Sends him flying. speed = metres per second for someone who is fresh, angle = degrees up, grow = how much his wounds add. Returns the damage it did
    float Launch(Sim r, int move, V way, float speed, float angle, float grow, float hurt, bool tumble)
    {
        if (r.juggle == 0) { usedCount = 0; r.juggleHurt = 0.0f; r.bounced = false; } int again = Repeats(move); if (usedCount < used.Length) { used[usedCount] = move; usedCount = usedCount + 1; }
        hurt = hurt * System.MathF.Pow(combo_fade, again) * System.MathF.Pow(combo_tire, r.juggle); float s = speed * (1.0f + knock_grow * grow * r.Worn()) * (0.7f + 0.3f * System.MathF.Pow(combo_fade, again));
        r.juggle = r.juggle + 1; r.juggleHurt = r.juggleHurt + hurt; bool end = r.juggle >= (int)combo_limit; if (end) { s = M.Max(s, 9.0f) * 1.5f; angle = 34.0f; Tell(NOTE_AWAY, Vec(r.x, r.y + 1.2f, r.z), way, 0.0f, false); } // nobody is held for ever
        bool air = r.Airborne(); bool lift = air || s >= knock_lift || angle > 65.0f || angle < 0.0f; tumble = tumble || end || s >= knock_tumble || (air && r.tripped); s = M.Min(s, 22.0f); float a = Rad(angle);
        float flat = lift ? s * M.Cos(a) : s * 0.85f; float up = lift ? s * M.Sin(a) : 0.0f; if (air && angle > 0.0f) { up = M.Max(up, 3.4f); } float stun = knock_stun + s * knock_hold + (move == M_QUICK ? 0.16f : 0.0f); float lay = r.Lying(r.t); float wasT = r.airFor;
        r.hurtSide = Side(way, r.yaw); r.Stagger(tumble ? 9.0f : stun, way.x * flat, way.z * flat); r.reel = stun; r.flew = s; r.safeT = end ? 9.0f : 0.0f; r.bend = !end; r.spiked = angle < 0.0f; r.freeT = 0.0f; r.hurtHeavy = tumble; r.hurtRun = 0;
        if (tumble) { r.flung = true; r.tripped = true; r.techTried = false; r.techAge = 9.0f; r.airFor = 0.0f; r.layFrom = lay; } if (lift) { r.vy = up; r.y = M.Max(r.y, r.under + 0.01f); }
        float hold = Clamp(s / 16.0f, 0.0f, 1.0f); r.AddShake(0.5f + 0.6f * hold); r.Kick(0.3f + 0.5f * hold, r.hurtSide * (2.2f + 3.0f * hold)); r.events = r.events | EV_HURT;
        if (tumble) { r.Tell(NOTE_FLUNG, Vec(r.x, r.y + 1.0f, r.z), way, s, false); } if (tumble && s >= 11.0f) { Tell(NOTE_LAUNCH, Vec(r.x, r.y + 1.1f, r.z), Vec(way.x * M.Cos(a), M.Sin(a), way.z * M.Cos(a)), s, false); }
        return hurt;
    }

    // What the way he stepped makes of a quick blow: along, up, or straight up
    void Tilt(ref float speed, out float angle)
    {
        if (footing == RETREAT) { angle = 81.0f; speed = speed * 1.45f; } else if (footing == NEUTRAL) { angle = 58.0f; } else { angle = 26.0f; }
    }

    // A cut that got through
    void MeleeCut(Sim r, V way)
    {
        float speed; float angle; int move; if (cut == THRUST) { speed = thrust_knock; angle = 22.0f; move = M_THRUST; } else { speed = cut_knock; Tilt(ref speed, out angle); move = M_CUT + footing; }
        float hurt = Hurts(); if (hurt >= r.health && CanSlay(r)) { Slay(r, hurt); return; } hurt = Launch(r, move, way, speed, angle, 1.0f, hurt, false); Struck(r, hurt, r.flew >= 10.0f, way); r.Wound(hurt); Touch();
    }

    // A jab or a sweep that got through
    void MeleeSpear(Sim r, V way, bool held)
    {
        float speed; float angle; int move; if (cut == OVERHEAD) { speed = sweep_knock * 0.85f; angle = 79.0f; move = M_SWEEP; } else if (cut == STRIKE3) { speed = longjab_knock; angle = 32.0f; move = M_LONG; } else { speed = jab_knock; Tilt(ref speed, out angle); move = M_JAB + footing; }
        float hurt = Launch(r, move, way, speed, angle, 1.0f, Damage(cut), cut == OVERHEAD); bool big = cut != STRIKE1 && cut != STRIKE2; if (held) { r.events = r.events | EV_BREAK; }
        Struck(r, hurt, big, way); if (cut == OVERHEAD) { hitSpot = Vec(hitSpot.x, r.y + 0.35f, hitSpot.z); } guard = M.Min(guard_max, guard + guard_on_hit * 0.5f); r.Wound(hurt); Touch();
    }

    // An arrow or a thrown spear that got through
    void MeleeArrow(Sim r, Arrow a, V way, float strong)
    {
        bool heavy = a.perfect || a.spear; float speed = heavy ? 10.5f : a.quick ? (r.Airborne() ? 5.0f : 3.4f) : 3.0f + 5.5f * strong; float angle = heavy ? 30.0f : a.quick ? 62.0f : 40.0f;
        float hurt = Launch(r, a.spear ? M_THROW : a.quick ? M_QUICK : M_ARROW, way, speed, angle, a.quick ? 0.3f : 1.0f, a.damage, false); r.freeze = heavy ? 0.12f : 0.05f; r.Wound(hurt);
    }

    // The sword on its way down meets somebody in the air: he goes down with it, and comes up again
    void Spike(Sim r)
    {
        if (!Melee() || r == null || (bodyCut & 1) != 0 || r.fallen || r.safeT > 0.0f || r.Untouchable() || !r.Airborne()) { return; } float dx = r.x - x; float dz = r.z - z; if (dx * dx + dz * dz > 1.7f * 1.7f || r.y - y > 1.7f || r.y - y < -1.5f) { return; }
        bodyCut = bodyCut | 1; V way = Vec(smashX, 0.0f, smashZ); float hurt = Launch(r, M_SPIKE, way, 17.0f, -72.0f, 0.0f, smash_hurt * 0.7f, true); Struck(r, hurt, true, way); vy = -smash_speed; r.Wound(hurt);
    }

    // The end of a combo, thrown by a finisher or the jump smash. knock and up as in FlingRival
    void MeleeFling(Sim r, V way, float knock, float up, float hurt)
    {
        hurt = Launch(r, smashing ? M_SMASH : M_FINISH, way, M.Sqrt(knock * knock + up * up), Deg(M.Atan2(up, knock)), 0.45f, hurt, true); r.freeze = 0.12f; Struck(r, hurt, true, way); r.Wound(hurt);
    }

    // ---- Being hit around ----
    void StepReel(float wx, float wz, float mag, float dt)
    {
        nextAge = nextAge + dt; if (!Melee()) { return; } if (state != STUN) { freeT = freeT + dt; layFrom = 0.0f; if (freeT > 0.05f) { juggle = 0; } } reel = reel - dt;
        if (!bend) { return; } bend = false; if (mag < 0.3f || (rival != null && rival.Testing()) || (robot && !brain.Lands(this))) { return; }
        // Leaning across the line bends it sideways, leaning along it makes it flatter or steeper
        float s = M.Sqrt(vx * vx + vz * vz); if (s < 0.5f) { vx = vx + wx * 1.2f; vz = vz + wz * 1.2f; return; } float fx = vx / s; float fz = vz / s; float along = wx * fx + wz * fz; float across = wx * fz - wz * fx; float turn = Rad(knock_bend) * Clamp(across, -1.0f, 1.0f);
        float c = M.Cos(turn); float n = M.Sin(turn); float nx = fx * c + fz * n; float nz = fz * c - fx * n; float grow = 1.0f + 0.22f * Clamp(along, -1.0f, 1.0f); vx = nx * s * grow; vz = nz * s * grow; if (vy > 0.0f) { vy = vy * (1.0f - 0.12f * Clamp(along, -1.0f, 1.0f)); }
    }

    // The ground after a spike throws him up once more. True = he is not lying down yet
    bool Rebounds()
    {
        if (!spiked || techAge <= tech_window) { spiked = false; return false; } spiked = false; vy = 8.0f; y = under + 0.01f; vx = vx * 0.6f; vz = vz * 0.6f; reel = 0.55f; airFor = 0.0f; AddShake(0.5f); Tell(NOTE_BOUNCE, Vec(x, under, z), Vec(0.0f, 1.0f, 0.0f), 1.0f, false); return true;
    }

    // Thrown hard against the edge of the arena he comes back off it, once per combo
    void OffTheWall(float nx, float nz, float into)
    {
        if (!Melee() || !flung || bounced || into < 7.0f) { return; } bounced = true; vx = vx - nx * into * 0.55f; vz = vz - nz * into * 0.55f; vy = M.Max(vy, 6.0f); reel = M.Max(reel, 0.40f); freeze = 0.06f; AddShake(0.6f); Tell(NOTE_BOUNCE, Vec(x + nx * BODY_R, y + 0.9f, z + nz * BODY_R), Vec(-nx, 0.0f, -nz), 1.0f, true);
    }

    // Falls slower while it lasts, and so does whoever is in the air with him
    float Weight(float g)
    {
        if (!Melee() || super) { return g; } if (state == STUN && juggle > 0) { return knock_float; } if (rival != null && !smashing && rival.Trapped() && rival.Airborne() && touchAge < 0.6f && vy < 4.0f) { return knock_float; } return g;
    }

    // ---- Going after him ----
    // Someone he is hitting around, close enough to stay on
    bool Quarry(float far, out float dx, out float dz, out float d)
    {
        dx = 0.0f; dz = 1.0f; d = 99.0f; Sim r = rival; if (!Melee() || r == null || !r.Trapped() || r.safeT > 0.0f) { return false; }
        dx = r.x - x; dz = r.z - z; d = M.Max(0.05f, M.Sqrt(dx * dx + dz * dz)); dx = dx / d; dz = dz / d; return d < far && M.Abs(r.y - y) < 4.0f && M.Abs(Wrap(Deg(M.Atan2(dx, dz)) - (robot ? yaw : camYaw))) < 100.0f;
    }

    // A blow carries him along, so the next one reaches
    void Follow(ref float tx, ref float tz, ref float rate, bool ground)
    {
        float dx; float dz; float d; if (weapon == BOW || touched || cut == THRUST && weapon == SPEAR || !Quarry(knock_chase, out dx, out dz, out d)) { return; } float left = Windup(cut) + Active(cut) * 0.6f - t; if (left <= 0.0f) { return; } left = M.Max(left, 0.03f);
        float keep = weapon == SPEAR ? 1.9f : 1.25f; Sim r = rival; float go = Clamp((d - keep) / left + (r.vx * dx + r.vz * dz), -4.0f, 17.0f); tx = dx * go; tz = dz * go; rate = 400.0f; faceTo = Deg(M.Atan2(dx, dz)); if (!ground || (cut == OVERHEAD && weapon == SWORD && r.y - y > 0.9f)) { if (ground) { y = under + 0.01f; } vy = Clamp((r.y - 0.15f - y) / left + r.vy * 0.5f, -9.0f, cut == OVERHEAD ? 13.0f : 9.0f); }
    }

    // A dash at him stops beside him
    bool Arrives() { float dx; float dz; float d; return Quarry(3.0f, out dx, out dz, out d) && dashX * dx + dashZ * dz > 0.6f && d < (weapon == SPEAR ? 2.0f : 1.4f); }

    // A jump goes his way
    void LeapAfter() { float dx; float dz; float d; if (!Quarry(knock_chase + 2.0f, out dx, out dz, out d) || !(rival.Airborne() || rival.vy > 1.0f)) { return; } jumping = false; float go = Clamp((d - 1.1f) / 0.26f, 0.0f, 13.0f); vx = dx * go; vz = dz * go; yaw = Deg(M.Atan2(dx, dz)); vy = M.Max(vy, M.Min(12.0f, jump_speed * 0.8f + 0.45f * M.Max(0.0f, rival.vy) + 1.6f * M.Max(0.0f, rival.y - y - 1.0f))); }

    // ---- From one weapon to the next ----
    // The attack is pressed before the other weapon is in his hands: it waits for it
    bool Awaits(ref Controls c)
    {
        if (!Melee() || robot || wanted == weapon || state != CUT) { return false; } int kind = c.light ? 1 : c.heavy ? 2 : c.thrust ? 3 : 0; if (kind > 0) { nextKind = kind; nextAge = 0.0f; } c.light = false; c.heavy = false; c.thrust = false; return true;
    }
    void Arrived()
    {
        if (!Melee()) { return; } bowCd = 0.0f; if (nextKind == 0 || nextAge > 0.6f) { nextKind = 0; return; } float keep = input_buffer; int kind = nextKind; nextKind = 0;
        if (weapon == BOW) { bufShot = keep; } else if (weapon == SPEAR && kind == 3) { bufThrow = keep; } else { bufCut = keep; bufCutKind = kind == 2 ? OVERHEAD : kind == 3 ? THRUST : 0; pressAge = 0.0f; bufFlick = 0.0f; }
    }
}
}
