// Two teams against each other. Each Sim is one team: a swordsman, a mage and their magic, all under the same rules.
// This file holds what crosses between them: blows, health, knockouts and rounds.
namespace SwordAndSpirit.Core
{
// A number to float up from whoever was hurt. friend = it was one of this team
public struct Hurt { public V at; public float amount; public bool friend; }

public partial class Sim
{
    public const int KO = 4; public const int REBOUND = 5;                     // more states for the swordsman: down for the round, and sword knocked away by a guard
    public const int READY = 0; public const int FIGHT = 1; public const int OVER = 2; // the parts of a round
    public const int HURT = 0; public const int BLOCKED = 1; public const int PARRIED = 2; public const int MISSED = 3; // what became of a blow
    public const float START_Z = 9.0f;

    public Sim rival;                         // the other team. null = practice
    public bool robot = false;                // true = the computer presses the swordsman's buttons
    public bool autoplay = false;             // true = the computer plays you as well: for tests, and for watching
    public bool mageDriven = false;           // true = the computer plays the mage
    public Brain brain = new Brain();
    public int stoneBase = 0;                 // both teams' stones share one list. These are ours: stoneBase to stoneBase + 11
    public float swordTell = 0.0f; public float spellTell = 0.0f; // extra warning before this team's attacks

    public float health = 140.0f; public float hurtT = 9.0f; public int hurtRun = 0; public float safeT = 0.0f; public bool fallen = false; public float fallT = 0.0f;
    public float mageLife = 60.0f; public bool mageOut = false;
    public int matches = 0; // how many matches have started
    public int wins = 0; public int phase = FIGHT; public float phaseT = 9.0f; public bool matchOver = false; public int lastWinner = 0; // 1 = us, 2 = them
    public V hitSpot; public V hitWay; public V guardSpot;                     // where the last blow landed and was stopped, for effects
    public float lockT = 0.0f;                                                 // seconds until he can attack again after a rebound
    public float stopT = 9.0f; public bool stopHeavy = false;                  // seconds since he stopped a blow with his guard
    public float hurtSide = 0.0f; public bool hurtHeavy = false; public bool parried = false; float bounceP = 0.0f; // for the way his body reacts
    float punch = 0.0f; float punchRoll = 0.0f; float slowFor = 0.0f;
    int bodyCut = 0; bool nextHunter = false;
    public bool aimMage = false; bool dueMage = false;                         // the mage is pointing at the other mage

    public bool Fighting() { return rival != null; }
    public bool BagOn() { return rival == null && RopesHold(); }

    // What aiming, steering and guarding look at: the sandbag in practice, the other swordsman in a match
    float MarkX() { return rival == null ? bagX : rival.x; }
    float MarkZ() { return rival == null ? bagZ : rival.z; }

    // ---- Setting up ----
    public void StartMatch(Sim other)
    {
        rival = other; other.rival = this; other.robot = true; other.mageDriven = true; other.stones = stones; other.topples = topples; other.stoneBase = OURS; other.brain.Seed(977u); brain.Seed(31u);
        other.tree = tree; tree.Seed();
        matches = matches + 1; wins = 0; other.wins = 0; matchOver = false; bagFights = false; foesOn = false; training = 0; NewRound();
    }

    public void EndMatch()
    {
        if (rival != null) { rival.rival = null; rival.tree = new Grove(); rival = null; } tree.Seed(); robot = false; mageDriven = false; training = 0; phase = FIGHT; ClearStones(); Reset(-5.0f, 0.0f);
    }

    public void NewRound()
    {
        if (matchOver) { matches = matches + 1; wins = 0; rival.wins = 0; matchOver = false; }
        ClearStones();
        rival.swordTell = enemy_tell; rival.spellTell = enemy_spell_tell; rival.brain.skill = enemy_skill; brain.skill = partner_skill; if (couch) { swordTell = enemy_tell; spellTell = enemy_spell_tell; brain.skill = Handicapped() ? enemy_skill : partner_skill; rival.brain.skill = rival.Handicapped() ? enemy_skill : partner_skill; }
        if (training > 0) { NewTraining(); return; }
        Reset(-START_Z, 0.0f); rival.Reset(START_Z, 180.0f); phase = READY; phaseT = 0.0f; rival.phase = READY; lastWinner = 0;
    }

    // Everyone back on their feet, on their own side
    void Reset(float atZ, float facing)
    {
        x = 0.0f; y = 0.0f; under = 0.0f; z = atZ; vx = 0.0f; vy = 0.0f; vz = 0.0f; yaw = facing; camYaw = facing; camPitch = 14.0f; prevX = x; prevY = y; prevZ = z; prevYaw = yaw; camX = x; camY = 0.0f; camZ = z;
        blocking = false; blockWas = false; charging = false; charge = 0.0f; super = false; jumping = false; freeze = 0.0f; stunFor = 0.0f; combo = 0; strike = 0; bufCut = 0.0f; bufDash = 0.0f; bufJump = 0.0f; ClearQueue();
        health = fighter_health; guard = guard_max; fallen = false; fallT = 0.0f; hurtRun = 0; hurtT = 9.0f; safeT = 0.0f; lockT = 0.0f; stopT = 9.0f; punch = 0.0f; punchRoll = 0.0f; slowFor = 0.0f; parried = false; state = MOVE; t = 0.0f; StartMotion();
        for (int i = 0; i < foes.Length; i++) { foes[i].on = false; } for (int i = 0; i < stars.Length; i++) { stars[i].on = false; } for (int i = 0; i < spirits.Length; i++) { spirits[i].on = false; }
        mageLife = mage_life; mageOut = false; mageHealth = (int)mage_hits; downT = 0.0f; ward = ward_max; warding = false; wardBroken = false; castDue = false; mageHurt = 9.0f; for (int i = 0; i < SPELLS; i++) { ready[i] = 0.0f; }
        mageX = 0.0f; mageY = mage_height; mageZ = Fighting() ? atZ * 1.35f : -11.0f; mageVX = 0.0f; mageVY = 0.0f; mageVZ = 0.0f; mageWasX = mageX; mageWasY = mageY; mageWasZ = mageZ; mageYaw = facing; magePitch = 34.0f;
        sliceCount = 0; numberCount = 0; ResetBow(); ResetSpear(); ResetSkill(); ResetKill(); brain.Forget(); ClearCards(); ClearMinions(); ClearMark(); ClearFlight();
    }

    // ---- One step of a match ----
    // Asks whoever is playing each of the four fighters what to do, then moves both teams by the same rules.
    void StepTeams(Controls sword, Controls mage)
    {
        if (training > 0) { StepTraining(sword, mage); return; }
        Sim r = rival; phaseT = phaseT + TICK; robot = mageMode || autoplay; mageDriven = autoplay || (!mageMode && partner_helps > 0.5f); if (couch) { Seats(); r.Seats(); } Controls none = new Controls(); Controls theirSword = none; Controls theirMage = none;
        if (phase == READY)
        {
            sword = none; mage = none; if (phaseT > round_wait) { phase = FIGHT; phaseT = 0.0f; }
        }
        else if (phase == FIGHT)
        {
            if (robot && (autoplay || (couch ? Helped() : partner_helps > 0.5f))) { sword = brain.Fight(this); } if (mageDriven) { mage = brain.Cast(this); }
            theirSword = couch && !(r.robot && r.Helped()) ? r.held : r.brain.Fight(r); theirMage = couch && !r.mageDriven ? r.mageHeld : r.brain.Cast(r);
        }
        r.phase = phase; r.phaseT = phaseT;
        Step(sword); StepMage(mage, TICK); r.Step(theirSword); r.StepMage(theirMage, TICK);
        if (phase == FIGHT && (fallen || r.fallen))
        {
            phase = OVER; phaseT = 0.0f; lastWinner = fallen && r.fallen ? 0 : fallen ? 2 : 1; if (lastWinner == 1) { wins = wins + 1; } if (lastWinner == 2) { r.wins = r.wins + 1; }
            matchOver = (float)wins >= rounds_to_win || (float)r.wins >= rounds_to_win;
        }
        if (phase == OVER && !matchOver && phaseT > 2.9f) { NewRound(); }
    }

    // A knockout plays in slow motion
    float Pace(float dt)
    {
        if (!Fighting()) { return 1.0f; } float slow; if (Slowed(out slow)) { return slow; } if (KillPace(out slow)) { return slow; } slowFor = slowFor - dt; if (slowFor > 0.0f) { return 0.30f; } // a parry earns a breath of slow motion
        return phase == OVER && phaseT < 0.55f ? 0.35f : 1.0f;
    }

    // ---- The sword against the other team ----
    void HitRival()
    {
        if (rival == null) { return; }
        float u = (t - Windup(cut)) / Active(cut); if (u < 0.0f || u > 1.0f) { return; } float p = Whip(u); Sim r = rival; if (Magic() && p > 0.3f && weapon != BOW && CutWind(Throw())) { return; } bool covered = Magic() && r.Sheltered(Vec(x, y + 1.1f, z));
        if (!covered && !(Skilled() && cut == OVERHEAD) && (bodyCut & 1) == 0 && !r.fallen && !r.Untouchable() && r.safeT <= 0.0f && (Spears(OVERHEAD) ? M.Abs(r.under - y) < 0.6f && r.y < r.under + 0.35f : (M.Abs(r.y - y) < 1.9f || (Melee() && r.Trapped() && r.y > y && r.y - y < 2.5f))) && Reached(r.x, r.z, BODY_R, p)) { bodyCut = bodyCut | 1; if (Skilled()) { CutRival(r); } else { StrikeSwordsman(r); } if (state != CUT) { return; } }
        if ((bodyCut & 2) == 0 && r.MageHere() && M.Abs(r.mageY - 0.6f - (y + 1.1f)) < 1.8f && Reached(r.mageX, r.mageZ, 0.45f, p)) { bodyCut = bodyCut | 2; StrikeMage(r); }
    }

    bool HeavyCut() { return (cut == STRIKE3 && !Skilled()) || cut == OVERHEAD; }

    // Which way this cut throws whatever it hits
    V Throw()
    {
        float fx = M.Sin(Rad(yaw)); float fz = M.Cos(Rad(yaw)); float side = cut == STRIKE1 ? -0.35f : cut == STRIKE2 ? 0.35f : 0.0f; if (weapon == SPEAR) { side = cut == OVERHEAD ? -0.7f : 0.0f; }
        return Vec(fx + fz * side, 0.0f, fz - fx * side);
    }

    void StrikeSwordsman(Sim r)
    {
        V way = Throw(); if (Melee() && weapon == SPEAR && (Spears(OVERHEAD) || !r.Guards(-way.x, -way.z, true))) { MeleeSpear(r, way, r.blocking); return; } bool heavy = HeavyCut(); float push = heavy ? 9.5f : cut == THRUST ? 7.5f : 3.2f; // light hits keep him close enough for the next one
        if (weapon == SPEAR) { push = Knock(cut); }
        int came = Spears(OVERHEAD) ? r.Trip(x, z, Damage(cut), way.x * push, way.z * push, sweep_down) : r.Suffer(x, z, Damage(cut), way.x * push, way.z * push, heavy || cut == THRUST);
        if (came == MISSED) { bodyCut = bodyCut & ~1; return; }
        if (came == PARRIED) { BounceBack(true, way); freeze = 0.17f; r.freeze = 0.17f; AddShake(0.6f); Sim eyes = stoneBase == 0 ? this : r; eyes.slowFor = 0.28f; return; }
        if (came == BLOCKED) { BounceBack(false, way); return; }
        float dx = r.x - x; float dz = r.z - z; float d = M.Max(0.01f, M.Sqrt(dx * dx + dz * dz)); hitSpot = Vec(x + dx / d * (d - 0.25f), M.Max(r.y, y) + (Spears(OVERHEAD) ? 0.35f : 1.15f), z + dz / d * (d - 0.25f)); hitWay = way;
        totalDamage = totalDamage + Damage(cut); combo = combo + 1; comboT = 0.0f; guard = M.Min(guard_max, guard + guard_on_hit); freeze = Freeze(cut) * hit_stop; r.freeze = freeze + 0.02f; AddShake(Damage(cut) / 28.0f);
        Kick(heavy ? -0.55f : -0.22f, (cut == STRIKE1 ? 1.0f : -1.0f) * (heavy ? 2.6f : 1.3f));
        events = events | (heavy ? EV_BIGHIT : EV_HIT); if (y > under && vy < 2.5f) { vy = 2.5f; }
    }

    // Reaching her takes a super jump, or waiting until magic has knocked her down
    void StrikeMage(Sim r)
    {
        V way = Throw(); r.wardSpot = Vec(r.mageX - way.x * 0.5f, r.mageY - 0.6f, r.mageZ - way.z * 0.5f);
        if (r.warding)
        {
            if (r.wardT <= ward_perfect) { r.events = r.events | EV_REFLECT; r.ward = M.Min(ward_max, r.ward + 20.0f); r.AddShake(0.4f); super = false; BounceBack(true, way); vx = -way.x * 11.0f; vz = -way.z * 11.0f; vy = 3.0f; freeze = 0.10f; return; }
            r.WearWard(ward_cost * 1.4f); BounceBack(false, way); freeze = 0.08f; return;
        }
        r.Count(Vec(r.mageX, r.mageY + 0.35f, r.mageZ), Damage(cut), true); r.mageLife = r.mageLife - Damage(cut); r.mageHurt = 0.0f; r.calm = 0.0f; r.castDue = false; r.events = r.events | EV_MAGEHIT; r.AddShake(0.9f); r.mageVX = way.x * 4.0f; r.mageVZ = way.z * 4.0f;
        if (r.downT <= 0.0f) { r.KnockDown(); r.fallV = -3.0f; }
        if (r.mageLife <= 0.0f) { r.mageLife = 0.0f; r.mageOut = true; r.events = r.events | EV_KO; }
        hitSpot = r.wardSpot; hitWay = way; events = events | (HeavyCut() ? EV_BIGHIT : EV_HIT); totalDamage = totalDamage + Damage(cut); combo = combo + 1; comboT = 0.0f; freeze = Freeze(cut); AddShake(0.5f); if (y > under && vy < 2.5f) { vy = 2.5f; }
    }

    // ---- Damage numbers ----
    public Hurt[] numbers = new Hurt[16]; public int numberCount = 0; // the drawing side empties this
    void Count(V at, float amount, bool friend) { if (amount < 0.5f || numberCount >= numbers.Length) { return; } Hurt h = new Hurt(); h.at = at; h.amount = amount; h.friend = friend; numbers[numberCount] = h; numberCount = numberCount + 1; }

    // ---- Being hit ----
    // A blow from (px, pz). Guard and parry work against all of them. Returns what became of it.
    public int Suffer(float px, float pz, float damage, float pushX, float pushZ, bool heavy)
    {
        if (fallen || safeT > 0.0f || Untouchable()) { return MISSED; }
        float bx = px - x; float bz = pz - z; float bl = M.Max(0.01f, M.Sqrt(bx * bx + bz * bz)); guardSpot = Vec(x + bx / bl * 0.55f, y + 1.2f, z + bz / bl * 0.55f);
        bool facing = bl < 0.3f || M.Abs(Wrap(Deg(M.Atan2(bx, bz)) - yaw)) < 90.0f;
        if (blocking && facing)
        {
            if (blockT <= parry_window) { guard = M.Min(guard_max, guard + parry_refund); freeze = 0.17f; AddShake(0.35f); stopT = 0.0f; stopHeavy = false; Kick(-0.35f, 0.0f); events = events | EV_PARRY; return PARRIED; }
            if (Rules()) { Spend(guard_wear * (heavy ? 1.6f : 1.0f)); } else { guard = guard - guard_wear * (heavy ? 1.6f : 1.0f); } freeze = heavy ? 0.12f : 0.08f; AddShake(heavy ? 0.6f : 0.4f); stopT = 0.0f; stopHeavy = heavy; Kick(heavy ? 0.45f : 0.28f, 0.0f); vx = pushX * (heavy ? 0.75f : 1.1f); vz = pushZ * (heavy ? 0.75f : 1.1f); events = events | EV_BLOCK;
            if (guard <= 0.0f) { guard = guard_max * 0.4f; Stagger(0.9f, pushX * 0.6f, pushZ * 0.6f); events = events | EV_BREAK; }
            return BLOCKED;
        }
        if (Melee() && Trapped() && Airborne()) // magic, arrows and spirits join in without letting him off
        {
            damage = damage * System.MathF.Pow(combo_tire, juggle); juggle = juggle + 1; juggleHurt = juggleHurt + damage; vx = vx * 0.5f + pushX * 0.6f; vz = vz * 0.5f + pushZ * 0.6f; vy = M.Max(vy, heavy ? 6.0f : 3.4f); reel = M.Max(reel, heavy ? 0.5f : 0.3f); if (!flung) { stunFor = M.Max(stunFor, t + reel); } if (juggle >= (int)combo_limit) { safeT = flung ? 9.0f : 0.6f; }
            freeze = heavy ? 0.10f : 0.05f; AddShake(heavy ? 1.0f : 0.6f); events = events | EV_HURT; Wound(damage); return HURT;
        }
        float across = pushX * M.Cos(Rad(yaw)) - pushZ * M.Sin(Rad(yaw)); hurtSide = Clamp(across / M.Max(0.1f, M.Sqrt(pushX * pushX + pushZ * pushZ)) * 2.5f, -1.0f, 1.0f); // which way it throws him, as he sees it
        hurtRun = hurtT < 0.9f ? hurtRun + 1 : 1; Stagger(heavy ? 0.55f : 0.36f, pushX, pushZ); hurtHeavy = heavy; freeze = heavy ? 0.12f : 0.07f; AddShake(heavy ? 1.1f : 0.75f); Kick(heavy ? 0.8f : 0.4f, hurtSide * (heavy ? 5.0f : 2.8f)); events = events | EV_HURT;
        if (heavy) { vy = 3.4f; y = M.Max(y, under + 0.01f); }
        if (heavy || hurtRun >= 4) { safeT = stunFor + 0.25f; } // no blow keeps him down for ever
        Wound(damage); return HURT;
    }

    // Is his guard up against something moving this way? towards = the direction is the one he would have to look in
    bool Guards(float wx, float wz, bool towards = false) { if (!blocking) { return false; } float s = towards ? 1.0f : -1.0f; return M.Abs(Wrap(Deg(M.Atan2(wx * s, wz * s)) - yaw)) < 90.0f; }

    void Wound(float damage)
    {
        if (!fallen) { Count(Vec(x, y + 2.0f, z), damage, true); } if (rival != null && rival.Testing() && !fallen) { rival.LabWrite(damage); } hurtT = 0.0f; health = health - damage; if (health > 0.0f || fallen) { return; }
        health = 0.0f; fallen = true; fallT = 0.0f; Enter(KO); freeze = 0.14f; vy = M.Max(vy, 3.2f); y = M.Max(y, under + 0.01f); events = events | EV_KO;
    }

    void Stagger(float seconds, float pushX, float pushZ)
    {
        blocking = false; charging = false; charge = 0.0f; combo = 0; strike = 0; ClearQueue(); bufCut = 0.0f; stunFor = seconds; Enter(STUN); vx = pushX; vz = pushZ; parried = false; tripped = false; cocking = false; aiming = false; flung = false; chain = 0; link = 0; early = 0;
    }

    // The sword meets a guard and springs back the way it came. Until it settles he cannot attack.
    void BounceBack(bool wide, V way)
    {
        float p = Clamp(BladePath(M.Max(0.0f, t - Windup(cut))), 0.25f, 1.0f); float time = wide ? parry_stagger : Skilled() ? block_recoil : HeavyCut() ? rebound_heavy : rebound_time; float push = wide ? rebound_push * 1.25f : rebound_push;
        Stagger(time, -way.x * push, -way.z * push); if (!wide) { state = REBOUND; } lockT = time; bounceP = p; parried = wide; freeze = 0.09f; AddShake(0.45f); Kick(0.35f, cut == STRIKE2 ? 2.2f : -2.2f);
    }

    public bool Rebounding() { return state == REBOUND || (state == STUN && parried); }

    // back = metres the camera is thrown back (negative = in), roll = degrees
    void Kick(float back, float roll) { punch = back * hit_kick; punchRoll = roll * hit_kick; }

    // A stone rising underneath: up he goes
    void Toss(float damage)
    {
        if (fallen || Untouchable() || safeT > 0.0f) { return; }
        ClearQueue(); blocking = false; charging = false; charge = 0.0f; Enter(MOVE); vy = stone_launch; y = 0.02f; super = true; jumping = false; airT = coyote + 1.0f; events = events | EV_LAUNCH;
        if (damage > 0.0f) { events = events | EV_HURT; AddShake(0.6f); Wound(damage); }
    }

    // ---- Magic against the other team ----
    // Returns true if it reached him, guard or no guard
    bool BlastRival(V at, float radius, float damage, bool heavy = false)
    {
        if (rival == null) { return false; } Sim r = rival; float dx = r.x - at.x; float dz = r.z - at.z; float d = M.Sqrt(dx * dx + dz * dz); float gap = M.Max(0.0f, d - BODY_R); if (gap > radius || M.Abs(r.y - at.y) > 2.2f || r.Sheltered(Vec(at.x, at.y + 0.6f, at.z))) { return false; }
        float k = 1.0f - 0.55f * gap / radius; float flat = M.Max(0.2f, d); int came = r.Suffer(at.x, at.z, damage * k, dx / flat * 5.5f, dz / flat * 5.5f, heavy); if (came == HURT) { totalDamage = totalDamage + damage * k; combo = combo + 1; comboT = 0.0f; } return came != MISSED;
    }

    // Something strikes the mage. Returns true if perfect timing threw it back.
    bool MageStruck(V push)
    {
        if (warding)
        {
            if (wardT <= ward_perfect) { ward = M.Min(ward_max, ward + 20.0f); events = events | EV_REFLECT; AddShake(0.4f); return true; }
            WearWard(ward_cost); return false;
        }
        if (downT > 0.0f || !MageHere()) { return false; }
        mageHealth = mageHealth - 1; mageHurt = 0.0f; calm = 0.0f; AddShake(0.9f); events = events | EV_MAGEHIT; castDue = false; mageVX = mageVX + push.x; mageVZ = mageVZ + push.z;
        if (mageHealth <= 0) { KnockDown(); }
        return false;
    }

    void WearWard(float cost) { ward = ward - cost; events = events | EV_WARDHIT; AddShake(0.35f); if (ward <= 0.0f) { ward = 0.0f; wardBroken = true; warding = false; } }
    void KnockDown() { mageHealth = 0; holding = false; warding = false; castDue = false; downT = mage_down; fallV = 1.5f; events = events | EV_FALL; }

    // A stone about to rise, and how close it is, 0..1
    public bool StoneComing(out V spot, out float k)
    {
        spot = Vec(dueX, 0.0f, dueZ); k = 0.0f; if (!castDue || castKind != STONE) { return false; } k = Clamp(castT / (CAST_LEAD + spellTell), 0.0f, 1.0f); return true;
    }

    // Our spirits are the other team's problem, so they live in the other team's list of attackers
    void Summon(float atX, float atZ)
    {
        Sim r = rival; int slot = -1; int count = 0; int oldest = 0;
        for (int i = 0; i < OLD_FOES; i++) { if (!r.foes[i].on) { slot = i; continue; } count = count + 1; if (!r.foes[oldest].on || r.foes[i].life > r.foes[oldest].life) { oldest = i; } }
        if (slot < 0 || (float)count >= foe_most) { slot = oldest; }
        Foe f = new Foe(); f.on = true; f.hunter = nextHunter && !r.mageOut; nextHunter = !nextHunter; f.health = f.hunter ? foe_health * 0.5f : foe_health; f.at = Vec(atX, 0.0f, atZ); f.v = Vec(0.0f, 3.0f, 0.0f); f.rest = 0.7f; f.hurt = 9.0f; f.turn = mageYaw;
        r.foes[slot] = f; bonk = f.at; events = events | EV_SPIRIT;
    }

    // Swordsmen are solid to each other, except in a dash
    void PushApart()
    {
        if (rival == null || fallen || rival.fallen || state == DASH || rival.state == DASH || M.Abs(rival.y - y) > 1.7f || (state == CUT && stabbing) || (rival.state == CUT && rival.stabbing)) { return; }
        float dx = x - rival.x; float dz = z - rival.z; float d = M.Sqrt(dx * dx + dz * dz); float r = BODY_R * 1.9f; if (d >= r) { return; } if (d < 0.01f) { dz = z < 0.0f ? -1.0f : 1.0f; dx = 0.0f; d = 1.0f; }
        float nx = dx / d; float nz = dz / d; float move = M.Min((r - d) * 0.5f, 6.0f * TICK); x = x + nx * move; z = z + nz * move; float into = vx * nx + vz * nz; if (into < 0.0f) { vx = vx - nx * into; vz = vz - nz * into; }
    }

    // Lays the figure on its back, or on its face. k: 0 = standing, 1 = flat on the ground.
    float laid = -86.0f;
    void LayDown(float k)
    {
        laid = fallen && slain == SLICED ? 84.0f : -86.0f;
        for (int i = 0; i < B_BAG; i++) { Bone b = bones[i]; b.a = Fell(b.a, k); b.b = Fell(b.b, k); b.up = Turn(Tip(Turn(b.up, -figFace), laid * k), figFace); bones[i] = b; }
    }
    V Fell(V p, float k) { V q = Turn(Tip(Turn(Sub(p, figAt), -figFace), laid * k), figFace); q.y = q.y + 0.20f * k; q = Add(q, figAt); q.y = M.Max(q.y, under + 0.05f); return q; }
}
}
