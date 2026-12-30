// The bow. A click fires a quick, loose shot. Hold guard to aim with the dot, hold attack to draw, let go to shoot.
// The longer the draw, the harder it hits. Let go in the moment it reaches full draw and the shot is perfect: a beam that strikes at once.
namespace SwordAndSpirit.Core
{
public struct Arrow
{
    public bool on; public V at; public V was; public V v; public float age; public float power; public float damage; public bool perfect; public bool quick; public int id;
    public bool stuck; public int stone; public int cuts; public bool inBag; public V off; public int missed; public bool spear; public V start; public float far; // where it was let go, and how far off the thing it was aimed at was
    // where it is stuck. missed = bit per fighter it has already gone past
}

// Something that happened with a bow, for sounds and effects. The drawing side empties the list.
public struct BowNote { public int kind; public V at; public V way; public float power; public bool perfect; }

public partial class Sim
{
    public const int SWORD = 1, BOW = 2;
    public const int NOTE_DRAW = 1, NOTE_READY = 2, NOTE_LOOSE = 3, NOTE_HIT = 4, NOTE_STICK = 5, NOTE_BLOCKED = 6, NOTE_PARRIED = 7, NOTE_SWITCH = 8, NOTE_LATE = 9;
    const float STRING = 0.17f; // metres from the grip back to the string at rest

    public int weapon = SWORD; int wanted = SWORD;
    public bool aiming = false; public bool pulling = false; public float pullT = 0.0f; public float looseT = 9.0f; public float snapT = 0.0f; public float bowCd = 0.0f; public bool loosePerfect = false; float bufShot = 0.0f;
    public Arrow[] arrows = new Arrow[24]; int arrowId = 0; uint bowDice = 99u;
    public BowNote[] notes = new BowNote[16]; public int noteCount = 0;
    public V bowTarget; public bool bowOnEnemy = false; public float aimIn = 0.0f; float bowTilt = 0.0f;       // what the dot is on, and how far the camera has moved in
    public V bowGrip, bowUp, bowAhead, nock; public float strung = 0.0f; float raise = 0.0f, raiseWas = 0.0f; // for drawing the bow

    float BowDice() { bowDice = unchecked(bowDice * 1664525u + 1013904223u); return (bowDice >> 8) / 16777216.0f; }
    void Tell(int kind, V at, V way, float power, bool perfect) { if (noteCount >= notes.Length) { return; } BowNote n = new BowNote(); n.kind = kind; n.at = at; n.way = way; n.power = power; n.perfect = perfect; notes[noteCount] = n; noteCount = noteCount + 1; }

    // 0 = string at rest, 1 = full draw
    public float Drawn() { return pulling ? Clamp(pullT / bow_full, 0.0f, 1.0f) : 0.0f; }
    public bool Sweet() { return pulling && pullT >= bow_full && pullT <= bow_full + bow_perfect; }
    bool BowUp() { return weapon == BOW && state == MOVE && !charging && !fallen && (aiming || snapT > 0.0f || looseT < bow_follow); }

    void ResetBow() { aiming = false; pulling = false; pullT = 0.0f; looseT = 9.0f; snapT = 0.0f; bowCd = 0.0f; bufShot = 0.0f; noteCount = 0; for (int i = 0; i < arrows.Length; i++) { arrows[i].on = false; } }

    // ---- Every step ----
    // Before anything else: which weapon, and what the attack button means with it
    void BowPresses(ref Controls c)
    {
        if (robot) { wanted = SWORD; } else if (c.weapon >= SWORD && c.weapon <= SPEAR) { wanted = c.weapon; }
        if (weapon != BOW) { return; }
        if (c.light) { bufShot = Melee() && rival != null && rival.Trapped() ? 0.30f : input_buffer; } c.light = false; c.heavy = false; c.thrust = false;
    }

    void BowStep(Controls c, float dt)
    {
        if (wanted != weapon && (state == MOVE || state == DASH || (state == CUT && Recovered()) || HitCancel()))
        {
            weapon = wanted; ClearQueue(); bufCut = 0.0f; strike = 0; blocking = false; pulling = false; aiming = false; snapT = 0.0f; looseT = 9.0f; bowCd = 0.12f; cocking = false; if (HitCancel()) { Tell(NOTE_CANCEL, Vec(x, y + 1.2f, z), Vec(0.0f, 1.0f, 0.0f), 0.0f, false); } if (state == CUT) { Enter(MOVE); } Arrived(); Tell(NOTE_SWITCH, Vec(x, y + 1.2f, z), Vec(0.0f, 1.0f, 0.0f), 0.0f, false);
        }
        bowCd = bowCd - dt; looseT = looseT + dt; bufShot = bufShot - dt; if (weapon != BOW) { aiming = false; pulling = false; return; }
        if (state != MOVE) { aiming = false; pulling = false; snapT = 0.0f; return; }
        aiming = c.block && !charging;
        if (!aiming) { pulling = false; } // letting go of the aim eases the string back
        else if (snapT <= 0.0f)
        {
            if (!pulling && bowCd <= 0.0f && (c.lightHeld || bufShot > 0.0f)) { pulling = true; pullT = 0.0f; bufShot = 0.0f; Tell(NOTE_DRAW, Vec(x, y + 1.4f, z), Vec(0.0f, 1.0f, 0.0f), 0.0f, false); }
            if (pulling)
            {
                float before = pullT; pullT = pullT + dt; if (before < bow_full && pullT >= bow_full) { Tell(NOTE_READY, Vec(x, y + 1.4f, z), Vec(0.0f, 1.0f, 0.0f), 1.0f, true); }
                if (!c.lightHeld && pullT >= 0.07f) { bool sweet = Sweet(); float k = Drawn(); pulling = false; Loose(k, sweet, false); }
            }
        }
        if (snapT > 0.0f) { snapT = snapT - dt; if (snapT <= 0.0f) { snapT = 0.0f; Loose(0.0f, false, true); } }
        else if (!aiming && !charging && bufShot > 0.0f && bowCd <= 0.0f) { bufShot = 0.0f; snapT = 0.10f; PickQuick(); }
    }

    // ---- Aiming ----
    // What the dot in the middle of the screen is on
    void BowAim()
    {
        if (weapon != BOW && weapon != SPEAR) { return; }
        float cy = Rad(camYaw); float cp = Rad(M.Min(camPitch + tilt, 72.0f)); V f = Vec(M.Sin(cy) * M.Cos(cp), -M.Sin(cp), M.Cos(cy) * M.Cos(cp)); float skip = camBack * 0.95f;
        V eye = Vec(camX - f.x * camBack + M.Cos(cy) * CamSide(), M.Max(0.25f, camY + CamHigh() - f.y * camBack), camZ - f.z * camBack - M.Sin(cy) * CamSide()); V from = Add(eye, Mul(f, skip)); V d = Mul(f, 70.0f);
        int what; float k = Meets(from, d, 0.06f, 0, out what); bowTarget = Add(from, Mul(d, M.Min(k, 1.0f))); bowOnEnemy = k <= 1.0f && (what == ON_RIVAL || what == ON_MAGE || what == ON_BAG || what >= ON_FOE);
        if (Dot(Sub(bowTarget, Vec(x, y + 1.42f, z)), f) < 1.2f) { bowTarget = Add(Vec(x, y + 1.42f, z), Mul(f, 25.0f)); } // too close to aim at: straight ahead
    }

    V quickAt;
    // A quick shot goes at whoever is nearest to where you look, roughly
    void PickQuick()
    {
        BowAim(); quickAt = bowTarget; V chest = Vec(x, y + 1.42f, z); if (Len(Sub(quickAt, chest)) < 6.0f && !bowOnEnemy) { quickAt = Add(chest, Mul(Turn(Vec(0.0f, 0.0f, 1.0f), camYaw), 20.0f)); }
        float cy = Rad(camYaw); float cp = Rad(camPitch - 8.0f); V look = Vec(M.Sin(cy) * M.Cos(cp), -M.Sin(cp), M.Cos(cy) * M.Cos(cp)); float best = 0.90f; // about 25 degrees
        if (BagOn()) { Nearer(Vec(bagX, 1.2f, bagZ), chest, look, ref best); }
        if (rival != null) { if (!rival.fallen) { Nearer(Vec(rival.x, rival.y + 1.15f, rival.z), chest, look, ref best); } if (rival.MageHere()) { Nearer(Vec(rival.mageX, rival.mageY - 0.6f, rival.mageZ), chest, look, ref best); } }
        float qx; float qz; float qd; if (weapon != SWORD && Quarry(16.0f, out qx, out qz, out qd)) { quickAt = Vec(rival.x + rival.vx * 0.05f, rival.y + 1.0f + rival.vy * 0.05f, rival.z + rival.vz * 0.05f); return; } // whoever he is hitting around
        for (int i = 0; i < foes.Length; i++) { if (foes[i].on) { Nearer(Add(foes[i].at, Vec(0.0f, 0.3f, 0.0f)), chest, look, ref best); } }
    }
    void Nearer(V spot, V chest, V look, ref float best) { float k = Dot(Norm(Sub(spot, chest)), look); if (k > best) { best = k; quickAt = spot; } }

    V BowSpot() { return snapT > 0.0f || (looseT < bow_follow && !aiming) ? quickAt : bowTarget; }
    // Which way the arrow must point to hit it. The arrow lies a little to one side of him and at the height of his hands, so it points slightly back across.
    float BowYaw() { V s = BowSpot(); float dx = s.x - x; float dz = s.z - z; float d = M.Sqrt(dx * dx + dz * dz); if (d < 1.0f) { return camYaw; } return Deg(M.Atan2(dx, dz) - M.Atan2(lineSide, d)); }
    float BowPitch() { V s = BowSpot(); float dx = s.x - x; float dz = s.z - z; return Clamp(Deg(M.Atan2(s.y - (y + lineHigh), M.Max(1.0f, M.Sqrt(dx * dx + dz * dz)))), -60.0f, 75.0f); }

    // A pose decides how he holds the bow, and with it which way the arrow on the string points. He turns and tips as a whole until that is where he aims, so any pose shoots straight.
    float bowTurn = 0.0f, bowRise = 0.0f, lineSide = 0.0f, lineHigh = 1.42f; bool posing = false; // the arrow as posed: degrees right of straight ahead, degrees up, metres beside him and above his feet. posing = in the workshop
    void ReadLine(float clock)
    {
        Pose p = Tilted(Hold(BOW_AIM, M.Max(0.45f, clock))); V at = figAt; float face = figFace, drop = figDrop, bob = figBob, sway = figSway, lean = figLean, roll = figRoll, low = figLow; // borrowed, and put back below
        figAt = Vec(0.0f, 0.0f, 0.0f); figFace = 0.0f; figDrop = p.drop; figBob = 0.0f; figSway = 0.0f; figLean = 0.0f; figRoll = 0.0f; figLow = 0.0f; V rs, ls, hand, lh, blade;
        V hip = Hips(p.lean, p.squash); V neck = Upper(Vec(0.0f, 1.45f - figDrop * 0.4f, 0.0f), p.lean, p.squash); p.grip = 0.0f; Reach(p, neck, Norm(Sub(neck, hip)), Turn(Vec(1.0f, 0.0f, 0.0f), p.twist), out rs, out ls, out hand, out lh, out blade);
        figAt = at; figFace = face; figDrop = drop; figBob = bob; figSway = sway; figLean = lean; figRoll = roll; figLow = low;
        lh.y = lh.y + p.slide + 0.03f; V d = Sub(lh, hand); float flat = M.Sqrt(d.x * d.x + d.z * d.z); if (flat < 0.12f) { return; } // hands together: no telling
        float turn = Clamp(Deg(M.Atan2(d.x, d.z)), -100.0f, 100.0f); float rise = Clamp(Deg(M.Atan2(d.y, flat)) - bowTilt, -45.0f, 45.0f); float side = lh.x * M.Cos(Rad(turn)) - lh.z * M.Sin(Rad(turn)); float high = lh.y - (lh.x * M.Sin(Rad(turn)) + lh.z * M.Cos(Rad(turn))) * d.y / flat; // where its line passes him
        if (raise < 0.02f) { bowTurn = turn; bowRise = rise; lineSide = side; lineHigh = high; } else { bowTurn = Chase(bowTurn, turn, 20.0f); bowRise = Chase(bowRise, rise, 20.0f); lineSide = Chase(lineSide, side, 20.0f); lineHigh = Chase(lineHigh, high, 20.0f); }
    }

    // ---- Shooting ----
    void Loose(float k, bool perfect, bool quick)
    {
        V to = quick ? quickAt : bowTarget; V chest = Vec(x, y + 1.42f, z); V way = Norm(Sub(to, chest)); V from = Add(chest, Mul(way, 0.75f)); float speed = quick ? bow_speed * 0.60f : bow_speed * (0.45f + 0.55f * k);
        float loose = quick ? bow_spread : 3.0f * Clamp(1.0f - k / 0.6f, 0.0f, 1.0f); V fly = Lob(from, to, speed, bow_drop);
        if (loose > 0.0f) { float a = BowDice() * 6.2832f; float r = M.Sqrt(BowDice()) * Rad(loose); V side = Norm(Cross(Vec(0.0f, 1.0f, 0.0f), way)); V over = Cross(way, side); fly = Mul(Norm(Add(Norm(fly), Add(Mul(side, M.Cos(a) * r), Mul(over, M.Sin(a) * r)))), speed); }
        float damage = quick ? bow_quick : (bow_least + (bow_damage - bow_least) * k) * (perfect ? bow_critical : 1.0f);
        if (perfect) { Beam(from, way, damage, false); } else { Fly(from, fly, quick ? 0.0f : k, damage, false, quick, Len(Sub(to, from))); } looseT = 0.0f; loosePerfect = perfect; strung = 0.0f; float qx; float qz; float qd; bowCd = quick ? (Quarry(16.0f, out qx, out qz, out qd) ? bow_quick_every * 0.6f : bow_quick_every) : bow_reload;
        Tell(NOTE_LOOSE, from, way, quick ? 0.15f : k, perfect); AddShake(perfect ? 0.38f : 0.10f + 0.16f * k); Kick(perfect ? -0.30f : -0.12f * k, 0.0f);
    }

    // A perfect shot is a beam of light: dead straight, and there the moment he lets go
    public int beams = 0; public V beamFrom, beamTo; // the last one, for effects
    public bool beamSpear = false;
    void Beam(V from, V way, float damage, bool spear)
    {
        Arrow a = new Arrow(); a.on = true; a.v = Mul(way, bow_speed); a.power = 1.0f; a.damage = damage; a.perfect = !spear; a.spear = spear; a.stone = -1; V d = Mul(way, 80.0f); V end = Add(from, d);
        V met = end; int wind = 0; bool blown = false; if (rival != null) { blown = rival.Shelters(from, end, out met, out wind); } float upTo = blown ? Len(Sub(met, from)) / 80.0f : 9.0f;
        for (int i = 0; i < 3; i++)
        {
            int what; float k = Meets(from, d, 0.08f, a.missed, out what); if (blown && k >= upTo) { end = met; a.on = false; rival.Buffet(wind, 35.0f, met); break; } if (k > 1.0f) { end = Add(from, d); a.on = false; break; }
            end = Add(from, Mul(d, k)); a.at = end; int before = a.missed; a = Struck(a, what); if (a.missed == before) { break; } // otherwise he dashed out of its way, and it goes on
        }
        beamSpear = spear; if (spear) { spearStuck = a.on && a.stuck; spearInBag = a.inBag; spearAt = a.inBag ? a.off : a.at; spearWay = way; } else if (a.on) { a.was = a.at; a.start = from; Keep(a); } beams = beams + 1; beamFrom = from; beamTo = end;
    }

    public void Fly(V from, V fly, float power, float damage, bool perfect, bool quick, float far)
    {
        Arrow a = new Arrow(); a.on = true; a.at = from; a.was = from; a.v = fly; a.power = power; a.damage = damage; a.perfect = perfect; a.quick = quick; a.stone = -1; a.start = from; a.far = far; Keep(a);
    }

    void Keep(Arrow a)
    {
        int slot = 0; for (int i = 0; i < arrows.Length; i++) { if (!arrows[i].on) { slot = i; break; } if (arrows[i].stuck && (!arrows[slot].stuck || arrows[i].age > arrows[slot].age)) { slot = i; } }
        arrowId = arrowId + 1; a.id = arrowId; arrows[slot] = a;
    }

    // The way to shoot at this speed so that the arrow, falling as it goes, passes through a spot
    static V Lob(V from, V to, float speed, float drop)
    {
        V d = Sub(to, from); float time = Len(d) / speed; V v = d;
        for (int i = 0; i < 4; i++) { v = Add(d, Vec(0.0f, 0.5f * drop * time * time, 0.0f)); time = Len(v) / speed; }
        return Mul(Norm(v), speed);
    }

    void StepArrows(float dt)
    {
        for (int i = 0; i < arrows.Length; i++)
        {
            if (!arrows[i].on) { continue; } Arrow a = arrows[i]; a.age = a.age + dt; a.was = a.at;
            if (a.stuck)
            {
                if (a.inBag) { a.at = Add(Vec(bagX, 0.0f, bagZ), a.off); a.was = Add(Vec(prevBagX, 0.0f, prevBagZ), a.off); if (!BagOn()) { a.on = false; } }
                if (a.stone >= 0 && (!stones[a.stone].on || stones[a.stone].cuts != a.cuts || StoneUp(a.stone) < 0.98f)) { a.on = false; } // the stone it was in is gone
                if (a.age > 12.0f) { a.on = false; } arrows[i] = a; continue;
            }
            a.v.y = a.v.y - bow_drop * dt; V d = Mul(a.v, dt); int what; V met; int wind; if (rival != null && rival.Shelters(a.at, Add(a.at, d), out met, out wind)) { rival.Buffet(wind, 10.0f + 10.0f * a.power, met); a.on = false; arrows[i] = a; continue; } float k = Meets(a.at, d, 0.05f, a.missed, out what);
            if (k > 1.0f) { a.at = Add(a.at, d); if (a.age > 5.0f || a.at.y < -2.0f) { a.on = false; } arrows[i] = a; continue; }
            a.at = Add(a.at, Mul(d, k)); arrows[i] = Struck(a, what);
        }
    }

    // ---- What an arrow does to whatever it meets ----
    Arrow Struck(Arrow a, int what)
    {
        V way = Norm(a.v); float flat = M.Max(0.05f, M.Sqrt(way.x * way.x + way.z * way.z)); float px = way.x / flat; float pz = way.z / flat; float strong = a.quick ? 0.0f : a.power;
        if (what == ON_RIVAL)
        {
            Sim r = rival; if (Melee() && !r.fallen && r.safeT <= 0.0f && !r.Untouchable() && !r.Guards(px, pz)) { a.on = false; MeleeArrow(r, a, Norm(Vec(px, 0.0f, pz)), strong); Hit(a, way); return a; } bool heavy = a.perfect || a.spear; float push = heavy ? 8.0f : 1.2f + 3.0f * strong; int came = r.Suffer(r.x - px * 3.0f, r.z - pz * 3.0f, a.damage, px * push, pz * push, heavy);
            if (came == MISSED) { a.missed = a.missed | 1; return a; } // a dash goes straight past it
            a.on = false;
            if (came == PARRIED && a.spear) { r.Tell(NOTE_PARRIED, a.at, way, 1.0f, false); return a; }
            if (came == PARRIED) { V back = Lob(a.at, Vec(x, y + 1.2f, z), bow_speed * 0.6f, r.bow_drop); r.Fly(a.at, back, a.power, a.damage, false, false, 0.0f); r.Tell(NOTE_PARRIED, a.at, way, 1.0f, false); return a; } // knocked straight back
            if (came == BLOCKED) { r.guard = M.Min(guard_max, r.guard + guard_wear * 0.7f * (1.0f - strong)); Tell(NOTE_BLOCKED, a.at, way, strong, false); return a; }
            if (!heavy) { r.stunFor = 0.12f + 0.22f * strong; } Hit(a, way); return a;
        }
        if (what == ON_MAGE)
        {
            Sim r = rival; r.wardSpot = a.at; a.on = false;
            if (r.warding)
            {
                if (r.wardT <= ward_perfect) { r.events = r.events | EV_REFLECT; r.ward = M.Min(ward_max, r.ward + 20.0f); if (a.spear) { return a; } r.Fly(a.at, Lob(a.at, Vec(x, y + 1.2f, z), bow_speed * 0.6f, r.bow_drop), a.power, a.damage, false, false, 0.0f); return a; }
                r.WearWard(ward_cost * (0.3f + 0.9f * strong)); Tell(NOTE_BLOCKED, a.at, way, strong, false); return a;
            }
            float hurt = a.damage * bow_mage; r.Count(Vec(r.mageX, r.mageY + 0.35f, r.mageZ), hurt, true); r.mageLife = r.mageLife - hurt; r.mageHurt = 0.0f; r.calm = 0.0f; r.events = r.events | EV_MAGEHIT;
            r.mageVX = r.mageVX + px * (1.0f + 3.0f * strong); r.mageVZ = r.mageVZ + pz * (1.0f + 3.0f * strong);
            if (r.downT <= 0.0f && strong >= 0.6f) { r.castDue = false; r.mageHealth = a.perfect ? 0 : r.mageHealth - (a.spear ? 2 : 1); if (r.mageHealth <= 0) { r.KnockDown(); } } // three good hits bring her down, one perfect one does too
            if (r.mageLife <= 0.0f) { r.mageLife = 0.0f; r.mageOut = true; r.events = r.events | EV_KO; }
            Hit(a, way); return a;
        }
        if (what == ON_BAG)
        {
            float k = 1.5f + 6.0f * strong + (a.perfect || a.spear ? 4.0f : 0.0f); bagVX = bagVX + px * k; bagVZ = bagVZ + pz * k; bagSquash = M.Max(bagSquash, 0.15f + 0.45f * strong); Count(Vec(bagX, 2.2f, bagZ), a.damage, false); if (bagState == 1) { bagState = 0; bagT = 0.0f; }
            Hit(a, way); a.stuck = true; a.inBag = true; a.age = 0.0f; a.at = Add(a.at, Mul(way, 0.13f)); a.off = Sub(a.at, Vec(bagX, 0.0f, bagZ)); return a;
        }
        if (what >= ON_FOE) { int i = what - ON_FOE; float push = 3.0f + 5.0f * strong; HurtFoe(i, a.damage, px * push, pz * push); totalDamage = totalDamage - a.damage; Hit(a, way); a.on = false; return a; }
        a.stuck = true; a.age = 0.0f; a.at = Add(a.at, Mul(way, 0.09f)); a.was = a.at; if (what >= ON_STONE) { a.stone = what - ON_STONE; a.cuts = stones[a.stone].cuts; }
        Tell(NOTE_STICK, a.at, way, strong, a.perfect); return a;
    }

    void Hit(Arrow a, V way) { totalDamage = totalDamage + a.damage; combo = combo + 1; comboT = 0.0f; Tell(a.spear ? NOTE_PIERCE : NOTE_HIT, a.at, way, a.quick ? 0.1f : a.power, a.perfect); if (a.perfect) { AddShake(0.3f); } }

    // ---- What lies along a line ----
    const int ON_FLOOR = 1, ON_WALL = 2, ON_RIVAL = 3, ON_MAGE = 4, ON_BAG = 5, ON_STONE = 100, ON_FOE = 200;

    // The first thing between a and a + d, as a share of the way. More than 1 = nothing. pad makes living things a little easier to hit.
    float Meets(V a, V d, float pad, int skip, out int what)
    {
        what = 0; float best = 9.0f; float k;
        if (d.y < 0.0f) { k = -a.y / d.y; if (k >= 0.0f && k < best) { best = k; what = ON_FLOOR; } }
        k = Leaves(a, d, ARENA_R + 0.15f); if (k < best) { float h = a.y + d.y * k; if (h < 1.6f) { best = k; what = ON_WALL; } }
        for (int i = 0; i < stones.Length; i++) { float top = StoneTop(i); if (top < 0.3f) { continue; } k = Post(a, d, stones[i].x, stones[i].z, StoneR(i), 0.0f, top); if (k < best) { best = k; what = ON_STONE + i; } }
        for (int i = 0; i < foes.Length; i++) { if (!foes[i].on) { continue; } k = Orb(a, d, Add(foes[i].at, Vec(0.0f, 0.3f, 0.0f)), 0.42f + pad); if (k < best) { best = k; what = ON_FOE + i; } }
        if (BagOn()) { k = Post(a, d, bagX, bagZ, BAG_R + pad, 0.40f, 1.90f); if (k < best) { best = k; what = ON_BAG; } }
        if (rival == null) { return best; }
        if (!rival.fallen && (skip & 1) == 0) { k = Post(a, d, rival.x, rival.z, BODY_R + pad, rival.y, rival.y + 1.88f); if (k < best) { best = k; what = ON_RIVAL; } }
        if (rival.MageHere()) { k = Orb(a, d, Vec(rival.mageX, rival.mageY - 0.55f, rival.mageZ), 0.62f + pad); if (k < best) { best = k; what = ON_MAGE; } }
        return best;
    }

    static float Leaves(V a, V d, float r)
    {
        float qa = d.x * d.x + d.z * d.z; float qc = a.x * a.x + a.z * a.z - r * r; if (qa < 0.000001f || qc > 0.0f) { return 9.0f; } float qb = a.x * d.x + a.z * d.z; return (-qb + M.Sqrt(qb * qb - qa * qc)) / qa;
    }

    // An upright post from low to high
    static float Post(V a, V d, float cx, float cz, float r, float low, float high)
    {
        float ox = a.x - cx; float oz = a.z - cz; float qc = ox * ox + oz * oz - r * r; float qa = d.x * d.x + d.z * d.z; float qb = ox * d.x + oz * d.z; float enter = 0.0f; float leave = 9.0f;
        if (qa < 0.000001f) { if (qc > 0.0f) { return 9.0f; } }
        else { float disc = qb * qb - qa * qc; if (disc < 0.0f) { return 9.0f; } disc = M.Sqrt(disc); enter = (-qb - disc) / qa; leave = (-qb + disc) / qa; if (leave < 0.0f) { return 9.0f; } if (enter < 0.0f) { enter = 0.0f; } }
        float h = a.y + d.y * enter; if (h >= low && h <= high) { return enter; }
        if (h > high && d.y < 0.0f) { float k = (high - a.y) / d.y; if (k >= enter && k <= leave) { return k; } } // comes down on its top
        if (h < low && d.y > 0.0f) { float k = (low - a.y) / d.y; if (k >= enter && k <= leave) { return k; } }
        return 9.0f;
    }

    static float Orb(V a, V d, V c, float r)
    {
        V o = Sub(a, c); float qa = Dot(d, d); float qb = Dot(o, d); float qc = Dot(o, o) - r * r; if (qc < 0.0f) { return 0.0f; } float disc = qb * qb - qa * qc; if (disc < 0.0f || qb > 0.0f || qa < 0.000001f) { return 9.0f; } return (-qb - M.Sqrt(disc)) / qa;
    }

    // ---- How he holds it ----
    // The bow comes up with his arms and tips with his aim
    void StepBowPose(float dt) { if (weapon == BOW) { ReadLine(BowMoment()); } raiseWas = raise; raise = Chase(raise, BowUp() ? 1.0f : 0.0f, 26.0f); bowTilt = Chase(bowTilt, BowUp() && !posing ? BowPitch() - bowRise : 0.0f, 24.0f); strung = weapon == BOW && BowUp() && (aiming || snapT > 0.0f) && (pulling || snapT > 0.0f || (bowCd <= 0.05f && looseT > bow_follow)) ? Chase(strung, 1.0f, 30.0f) : 0.0f; }

    // How far the draw has come, on the clock of the key poses. 1 from letting go on: he stays turned that way through the follow-through
    float BowMoment() { return pulling ? BowClock(pullT) : looseT < bow_follow ? 1.0f : snapT > 0.0f ? 0.45f : 0.0f; }
    Pose BowPose()
    {
        Pose p = Tilted(Hold(BOW_AIM, pulling || looseT >= bow_follow ? BowMoment() : 1.0f + looseT / bow_follow)); p.swing = p.turn; p.tip = p.pitch; p.cant = p.roll; p.turn = 0.0f; p.pitch = 90.0f; p.roll = 0.0f; p.grip = 0.0f; return p; // aiming decides how the bow points, and the pose turns it from there
    }
    // Quick at first, then heavy: the last hand's width is the hardest
    public float BowClock(float seconds) { float u = Clamp(seconds / bow_full, 0.0f, 1.0f); return 1.0f - (1.0f - u) * (1.0f - u); }

    V bowX, bowY, bowZ; public float bowBend = 0.0f, bowArrow = 0.0f; // the bow's own directions before the pose turns it
    static V Spun(V a, float t) { return Vec(a.x * M.Cos(t) + a.z * M.Sin(t), a.y, a.z * M.Cos(t) - a.x * M.Sin(t)); }
    V FromBow(V a) { return Add(Add(Mul(bowX, a.x), Mul(bowY, a.y)), Mul(bowZ, a.z)); }
    // For the workshop: how far to tip and lean the bow so that its upper end points this way, at the swing it has
    public void TurnBowTo(V way, float swing, out float tip, out float lean)
    {
        V a = Spun(Vec(Dot(way, bowX), Dot(way, bowY), Dot(way, bowZ)), -Rad(swing)); tip = Deg(M.Atan2(a.z, M.Sqrt(a.x * a.x + a.y * a.y))); lean = Deg(M.Atan2(a.x, a.y));
    }

    // It falls with him, and stays in his hand
    void DropBow(float k)
    {
        bowGrip = Fell(bowGrip, k); nock = Fell(nock, k); bowUp = Turn(Tip(Turn(bowUp, -figFace), -86.0f * k), figFace); bowAhead = Turn(Tip(Turn(bowAhead, -figFace), -86.0f * k), figFace);
    }
    public V BowLimb() { return Add(bowGrip, Mul(bowUp, 0.68f)); }                 // straight up the bow from his hand
    // How far the limbs are bent: by the string, and by the pose on top of that. 0 = at rest, 1 = full draw
    public float BowBent() { float back = M.Max(STRING, Dot(Sub(bowGrip, nock), bowAhead) - 0.275f * bowBend); return Clamp(Clamp((back - STRING) / 0.58f, 0.0f, 1.0f) + bowBend, -0.4f, 1.5f); }
    // Where the upper tip really is: the limbs curve back, and come down and further back as they bend. The same curve as in BowView
    public V BowTip() { float b = BowBent(); return Add(bowGrip, Add(Mul(bowUp, 0.68f * (1.0f - 0.13f * b)), Mul(bowAhead, -0.18f - 0.275f * b))); }

    // Bends the whole archer up or down, partly from the hips, the rest at the shoulders
    Pose Tilted(Pose p)
    {
        p.lean = p.lean - bowTilt * 0.35f; float a = Rad(bowTilt * 0.65f); p.hand = Raised(p.hand, a); p.left = Raised(p.left, a); return p;
    }
    static V Raised(V p, float a) { float h = p.y - 1.40f; return Vec(p.x, 1.40f + h * M.Cos(a) + p.z * M.Sin(a), p.z * M.Cos(a) - h * M.Sin(a)); }

    // Where the bow is, once the hands are known. limb and front = where the pose points its upper tip and the side away from the string
    void PlaceBow(V hand, V left, V limb, V front, V ahead, V right, Pose p)
    {
        float up = raiseWas + (raise - raiseWas) * alpha; V y1 = Vec(0.0f, 1.0f, 0.0f); float a = Rad(bowTilt); ahead = Turn(ahead, bowTurn); right = Turn(right, bowTurn); // along the arrow
        V aimF = Add(Mul(ahead, M.Cos(a)), Mul(y1, M.Sin(a))); if (strung > 0.6f) { aimF = Norm(Mid(aimF, Norm(Sub(left, hand)), (strung - 0.6f) / 0.4f * 0.8f)); }
        V aimU = Add(Add(Mul(y1, M.Cos(a)), Mul(ahead, -M.Sin(a))), Mul(right, 0.16f)); 
        bowAhead = Norm(Mid(front, aimF, up)); V u = Mid(limb, aimU, up); bowUp = Norm(Sub(u, Mul(bowAhead, Dot(u, bowAhead)))); 
        // Turned, tipped and leaned from there by the pose. While the arrow is on the string that turns the bow around it.
        bowX = Cross(bowUp, bowAhead); bowY = bowUp; bowZ = bowAhead; float t1 = Rad(p.tip); float t2 = Rad(p.cant); float t3 = Rad(p.swing);
        V u1 = Vec(M.Cos(t1) * M.Sin(t2), M.Cos(t1) * M.Cos(t2), M.Sin(t1)); V f1 = Vec(-M.Sin(t1) * M.Sin(t2), -M.Sin(t1) * M.Cos(t2), M.Cos(t1)); bowUp = FromBow(Spun(u1, t3)); bowAhead = FromBow(Spun(f1, t3));
        bowGrip = Add(left, Mul(bowUp, p.slide)); bowBend = p.bend; bowArrow = p.arrow; float held_ = M.Max(Clamp(strung * 1.6f - 0.6f, 0.0f, 1.0f), Clamp(p.onString, 0.0f, 1.0f));
        nock = Sub(Mid(Sub(bowGrip, Mul(bowAhead, STRING + 0.275f * bowBend)), hand, held_), Mul(bowAhead, p.stringBack));
    }
}
}
