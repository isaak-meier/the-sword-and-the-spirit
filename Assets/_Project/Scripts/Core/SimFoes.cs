// Where the sword meets the magic: cutting stones and enemy spirits, the enemies themselves, and the mage's shield.
namespace SwordAndSpirit.Core
{
// An enemy spirit. hunter = it flies up at the mage instead of hopping at the swordsman.
public struct Foe { public bool on; public bool hunter; public V at; public V v; public float health; public float age; public float wind; public float hurt; public float turn; public float rest; }

// A cut stone: which one, the plane the blade went through, and which way the pieces fly
public struct Slice { public int stone; public V at; public V normal; public V push; public bool whole; }

public partial class Sim
{
    public const float FOE_WIND = 0.42f; // seconds of warning before one strikes

    public bool foesOn = false; public Foe[] foes = new Foe[5]; float foeT = 0.0f; uint dice = 7u;
    int stonesCut = 0, foesCut = 0; // bit per target, so one swing hits each only once
    public Slice[] slices = new Slice[4]; public int sliceCount = 0;   // for effects; the drawing side empties this
    public V foeSpot; public V wardSpot;

    public float ward = 100.0f; public bool warding = false; public float wardT = 0.0f; bool wardBroken = false; bool wardWas = false;
    public float mageHurt = 9.0f; public int mageHealth = 3; public float downT = 0.0f; float fallV = 0.0f; float calm = 0.0f;

    float Dice() { dice = unchecked(dice * 1664525u + 1013904223u); return (dice >> 8) / 16777216.0f; }

    // ---- The sword against magic ----
    // Has the blade reached something r wide at this spot yet?
    bool Reached(float px, float pz, float r, float p)
    {
        float bx = px - x; float bz = pz - z; float d = M.Sqrt(bx * bx + bz * bz); if (d - r > Reach(cut)) { return false; }
        float rel = Wrap(Deg(M.Atan2(bx, bz)) - yaw); float edge = 90.0f; if (d > r + 0.02f) { edge = Deg(M.Atan2(r, M.Sqrt(d * d - r * r))); }
        float wide = 95.0f; if (cut == OVERHEAD) { wide = 20.0f + edge; } if (cut == THRUST) { wide = 12.0f + edge; } if (cut == STRIKE3) { wide = 45.0f + edge; }
        if (M.Abs(rel) > wide) { return false; }
        if (cut == OVERHEAD || cut == STRIKE3) { return p >= 0.55f; } if (cut == THRUST) { return p >= 0.3f; }
        if (cut == STRIKE1 || cut == TO_LEFT) { return Sweep(p) <= rel; } return Sweep(p) >= rel;
    }

    void HitMagic()
    {
        float u = (t - Windup(cut)) / Active(cut); if (u < 0.0f || u > 1.0f) { return; } float p = Whip(u);
        for (int i = 0; i < foes.Length; i++)
        {
            if (!foes[i].on || (foesCut & (1 << i)) != 0 || M.Abs(foes[i].at.y + 0.3f - (y + 1.0f)) > 1.5f || !Reached(foes[i].at.x, foes[i].at.z, 0.35f, p)) { continue; }
            foesCut = foesCut | (1 << i); float bx = foes[i].at.x - x; float bz = foes[i].at.z - z; float d = M.Max(0.01f, M.Sqrt(bx * bx + bz * bz));
            HurtFoe(i, Damage(cut), bx / d * Knock(cut) * 1.3f, bz / d * Knock(cut) * 1.3f); Landed(0.045f, 0.35f);
        }
        for (int i = 0; i < stones.Length; i++)
        {
            float top = StoneTop(i); if ((stonesCut & (1 << i)) != 0 || top < 0.35f || stones[i].age < RISE || y + 0.6f > top || !Reached(stones[i].x, stones[i].z, STONE_R, p)) { continue; }
            stonesCut = stonesCut | (1 << i); CutStone(i, top);
        }
    }

    void Landed(float hold, float jolt)
    {
        combo = combo + 1; comboT = 0.0f; guard = M.Min(guard_max, guard + guard_on_hit * 0.5f); freeze = M.Max(freeze, cut == STRIKE3 || cut == OVERHEAD ? hold * 1.7f : hold); AddShake(jolt);
        if (y > 0.0f && vy < 2.5f) { vy = 2.5f; } // a hit in the air holds him up
    }

    // The first sideways cut takes the top off and leaves a stump he can jump. A heavy cut, or the last one it can take, clears it away.
    void CutStone(int i, float top)
    {
        float tilt = 0.0f; if (cut == STRIKE1) { tilt = 33.0f; } if (cut == STRIKE2) { tilt = 17.0f; } if (cut == STRIKE3) { tilt = 66.0f; } if (cut == OVERHEAD) { tilt = 88.0f; } if (cut == THRUST) { tilt = 62.0f; }
        float side = cut == STRIKE1 || cut == TO_LEFT ? -1.0f : cut == STRIKE2 || cut == TO_RIGHT ? 1.0f : 0.25f;
        float high = Clamp(y + (cut == STRIKE2 ? 1.0f : 1.2f), 0.45f, top * 0.72f); bool heavy = tilt > 45.0f; stones[i].cuts = stones[i].cuts + 1;
        bool gone = heavy || (float)stones[i].cuts >= stone_strikes || high < 0.55f;
        V ahead = Turn(Vec(0.0f, 0.0f, 1.0f), yaw); V across = Turn(Vec(1.0f, 0.0f, 0.0f), yaw);
        Slice s = new Slice(); s.stone = i; s.at = Vec(stones[i].x, heavy ? top * 0.55f : high, stones[i].z); s.normal = Turn(RollBy(Vec(0.0f, 1.0f, 0.0f), tilt), yaw); s.whole = gone;
        s.push = Add(Mul(across, side * (heavy ? 0.6f : 2.2f)), Mul(ahead, cut == THRUST ? 5.5f : heavy ? 1.6f : 1.3f));
        if (sliceCount < slices.Length) { slices[sliceCount] = s; sliceCount = sliceCount + 1; }
        if (gone) { stones[i].on = false; } else { stones[i].top = high; }
        events = events | EV_CUTSTONE; Landed(0.05f, heavy ? 0.7f : 0.4f);
    }

    // ---- Enemy spirits ----
    int NearestFoe(V from, float within)
    {
        int best = -1; for (int i = 0; i < foes.Length; i++) { if (!foes[i].on || foes[i].at.y > 1.6f) { continue; } float d = Len(Sub(foes[i].at, from)); if (d < within) { within = d; best = i; } } return best;
    }

    void HurtFoe(int i, float damage, float pushX, float pushZ)
    {
        Foe f = foes[i]; f.health = f.health - damage; f.hurt = 0.0f; f.wind = 0.0f; f.rest = 0.45f; f.v = Vec(pushX, f.hunter ? 1.0f : 3.2f, pushZ); totalDamage = totalDamage + damage; foeSpot = Add(f.at, Vec(0.0f, 0.35f, 0.0f));
        if (f.health <= 0.0f) { f.on = false; events = events | EV_FOEDOWN; } else { events = events | EV_FOEHIT; }
        foes[i] = f;
    }

    void BlastFoes(V at, float radius, float damage)
    {
        for (int i = 0; i < foes.Length; i++)
        {
            if (!foes[i].on) { continue; } V d = Sub(foes[i].at, at); float l = Len(d); if (l > radius + 0.4f) { continue; }
            float flat = M.Max(0.05f, M.Sqrt(d.x * d.x + d.z * d.z)); HurtFoe(i, damage, d.x / flat * 6.0f, d.z / flat * 6.0f);
        }
    }

    void StepFoes(float dt)
    {
        if (foesOn)
        {
            int count = 0; int empty = -1; for (int i = 0; i < foes.Length; i++) { if (foes[i].on) { count++; } else { empty = i; } }
            foeT = foeT + dt; if ((float)count >= foe_most) { foeT = M.Min(foeT, foe_every * 0.5f); }
            if (foeT > foe_every && empty >= 0)
            {
                foeT = 0.0f; float a = Dice() * 2.0f * Pi; float r = 8.0f + 4.0f * Dice(); Foe f = new Foe(); f.on = true; f.hunter = Dice() < foe_hunt && downT <= 0.0f; f.health = f.hunter ? foe_health * 0.5f : foe_health;
                f.at = Vec(M.Sin(a) * r, 0.0f, M.Cos(a) * r); f.v = Vec(0.0f, 3.0f, 0.0f); f.rest = 0.8f; f.hurt = 9.0f; f.turn = Deg(a) + 180.0f; foes[empty] = f; foeSpot = f.at; events = events | EV_FOE;
            }
        }
        for (int i = 0; i < foes.Length; i++) { if (foes[i].on) { foes[i] = foes[i].hunter ? StepHunter(foes[i], i, dt) : StepHopper(foes[i], i, dt); } }
    }

    // On the ground: hop at the swordsman, crouch as a warning, then leap
    Foe StepHopper(Foe f, int i, float dt)
    {
        f.age = f.age + dt; f.hurt = f.hurt + dt; f.rest = f.rest - dt; bool flying = f.at.y > 0.0f;
        float dx = x - f.at.x; float dz = z - f.at.z; float d = M.Max(0.01f, M.Sqrt(dx * dx + dz * dz)); if (f.hurt > 0.3f) { f.turn = TurnTo(f.turn, Deg(M.Atan2(dx, dz)), 300.0f * dt); }
        if (!flying && f.rest <= 0.0f)
        {
            if (f.wind > 0.0f)
            {
                f.wind = f.wind + dt;
                if (f.wind >= FOE_WIND) { f.wind = 0.0f; f.v = Vec(M.Sin(Rad(f.turn)) * 9.0f, 3.0f, M.Cos(Rad(f.turn)) * 9.0f); f.rest = 0.05f; f.age = 100.0f; } // age 100 marks the leap
            }
            else if (d < 2.6f && y < 1.8f) { f.wind = dt; }
            else { float curve = 0.4f * M.Sin(f.age * 2.0f + (float)i * 1.7f); f.v = Vec((dx + dz * curve) / d * 3.6f, 2.8f, (dz - dx * curve) / d * 3.6f); f.rest = 0.18f; }
        }
        f.v.y = f.v.y - 17.0f * dt; f.at = Add(f.at, Mul(f.v, dt));
        bool leap = f.age >= 100.0f && f.at.y > 0.0f;
        if (leap && f.hurt > 0.3f && M.Sqrt((x - f.at.x) * (x - f.at.x) + (z - f.at.z) * (z - f.at.z)) < 0.75f && y < f.at.y + 0.8f && state != DASH)
        {
            f.age = 1.0f; bool parried = TakeHitFrom(f.at.x, f.at.z, false); f.v = Vec(-dx / d * 5.0f, 4.0f, -dz / d * 5.0f); f.rest = 1.1f; f.hurt = 0.0f;
            if (parried) { foes[i] = f; HurtFoe(i, 99.0f, -dx / d * 9.0f, -dz / d * 9.0f); return foes[i]; }
        }
        if (f.at.y <= 0.0f) { f.at.y = 0.0f; if (flying) { if (f.age >= 100.0f) { f.age = 1.0f; f.rest = 0.7f; } else { f.rest = M.Max(f.rest, 0.10f); } } f.v = Vec(0.0f, 0.0f, 0.0f); }
        KeepIn(ref f); return f;
    }

    // In the air: climb toward the mage, pause in front of her, then ram
    Foe StepHunter(Foe f, int i, float dt)
    {
        f.age = f.age + dt; f.hurt = f.hurt + dt; f.rest = f.rest - dt; V to = Sub(Vec(mageX, mageY - 0.35f, mageZ), f.at); float d = M.Max(0.01f, Len(to)); f.turn = TurnTo(f.turn, Deg(M.Atan2(to.x, to.z)), 200.0f * dt);
        // Fair play: it comes round to where she can see it before it strikes
        bool placed = d < 3.2f;
        if (mageMode && f.wind <= 0.0f)
        {
            float cy = Rad(mageYaw + ((float)(i % 3) - 1.0f) * 16.0f); float cp = Rad(Clamp(magePitch, -10.0f, 60.0f)); V post = Vec(mageX + M.Sin(cy) * M.Cos(cp) * 3.6f, mageY - M.Sin(cp) * 3.6f, mageZ + M.Cos(cy) * M.Cos(cp) * 3.6f);
            to = Sub(post, f.at); placed = Len(to) < 0.9f; if (d < 2.4f) { to = Add(to, Mul(Sub(f.at, Vec(mageX, mageY, mageZ)), 0.8f)); } // go around her, not through her
        }
        if (downT > 0.0f) { to = Vec(-f.at.x, 7.0f - f.at.y, -f.at.z); f.wind = 0.0f; d = 9.0f; } // she is down: circle and wait
        V want = Mul(to, 1.0f / M.Max(0.01f, Len(to))); float speed = f.rest > 0.0f ? 0.0f : M.Min(4.6f, 1.2f + Len(to) * 1.6f); float sway = M.Sin(f.age * 2.3f + (float)i * 2.0f) * 0.45f; want = Add(want, Vec(want.z * sway, 0.12f * M.Sin(f.age * 3.1f), -want.x * sway));
        if (f.wind > 0.0f)
        {
            f.wind = f.wind + dt; speed = f.wind < FOE_WIND + 0.15f ? -0.8f : 13.0f; // draw back, then go
            if (d < 0.75f) { return Ram(f, i); } if (f.wind > 1.3f) { f.wind = 0.0f; f.rest = 0.6f; }
        }
        else if (placed && downT <= 0.0f && f.rest <= 0.0f && f.age > 1.0f) { f.wind = dt; }
        f.v = Add(f.v, Mul(Sub(Mul(want, speed), f.v), 1.0f - M.Exp(-(f.wind > 0.0f ? 14.0f : 3.0f) * dt))); f.at = Add(f.at, Mul(f.v, dt)); if (f.at.y < 0.3f) { f.at.y = 0.3f; } return f;
    }

    Foe Ram(Foe f, int i)
    {
        V back = Mul(f.v, -0.7f); wardSpot = f.at;
        if (warding)
        {
            if (wardT <= ward_perfect) { ward = M.Min(ward_max, ward + 20.0f); events = events | EV_REFLECT; foes[i] = f; HurtFoe(i, 99.0f, back.x, back.z); AddShake(0.4f); return foes[i]; }
            ward = ward - ward_cost; events = events | EV_WARDHIT; AddShake(0.35f); if (ward <= 0.0f) { ward = 0.0f; wardBroken = true; warding = false; }
        }
        else if (downT <= 0.0f)
        {
            mageHealth = mageHealth - 1; mageHurt = 0.0f; calm = 0.0f; AddShake(0.9f); events = events | EV_MAGEHIT; castDue = false; mageVX = mageVX + f.v.x * 0.5f; mageVZ = mageVZ + f.v.z * 0.5f;
            if (mageHealth <= 0) { downT = mage_down; fallV = 1.5f; events = events | EV_FALL; }
        }
        f.v = back; f.wind = 0.0f; f.rest = 1.0f; f.hurt = 0.0f; return f;
    }

    static void KeepIn(ref Foe f) { float r = M.Sqrt(f.at.x * f.at.x + f.at.z * f.at.z); if (r > ARENA_R - 0.6f) { f.at.x = f.at.x * (ARENA_R - 0.6f) / r; f.at.z = f.at.z * (ARENA_R - 0.6f) / r; } }

    // ---- The mage's defence ----
    // Hold to raise it. It wears down while held and with every hit; raise it at the last moment and the attacker is thrown back.
    void StepWard(Controls c, float dt)
    {
        if (wardBroken && ward > ward_max * 0.35f) { wardBroken = false; }
        bool want = mageMode && c.block && !wardBroken && downT <= 0.0f;
        if (want && !warding && !wardWas) { warding = true; wardT = 0.0f; events = events | EV_WARD; }
        if (!want) { warding = false; } wardWas = c.block && !wardBroken;
        if (warding) { wardT = wardT + dt; ward = ward - ward_drain * dt; if (ward <= 0.0f) { ward = 0.0f; warding = false; wardBroken = true; } }
        else { ward = M.Min(ward_max, ward + ward_regen * dt); }
        mageHurt = mageHurt + dt; calm = calm + dt; if (calm > 8.0f && mageHealth < (int)mage_hits && downT <= 0.0f) { mageHealth = mageHealth + 1; calm = 4.0f; } // left alone, she recovers
    }

    // Three hits and she drops out of the sky. On the ground she cannot cast until she floats back up.
    void StepFall(float dt)
    {
        if (downT <= 0.0f)
        {
            if (mageY < 8.5f) { mageVY = M.Max(mageVY, 6.0f); } mageY = M.Min(24.0f, mageY + mageVY * dt); if (mageY < 8.5f && mageVY < 0.5f) { mageY = 8.5f; }
            if (mageVY < 0.0f && mageY < 8.6f) { mageY = M.Max(mageY, 8.5f); mageVY = 0.0f; } return;
        }
        fallV = fallV - 20.0f * dt; mageY = mageY + fallV * dt;
        if (mageY <= 1.25f) { if (fallV < -4.0f) { AddShake(1.0f); events = events | EV_LAND; } mageY = 1.25f; fallV = 0.0f; mageVX = mageVX * 0.9f; mageVZ = mageVZ * 0.9f; downT = downT - dt; if (downT <= 0.0f) { downT = 0.0f; mageHealth = (int)mage_hits; mageVY = 5.0f; } }
        float r = M.Sqrt(mageX * mageX + mageZ * mageZ); if (r > ARENA_R - 1.0f) { mageX = mageX * (ARENA_R - 1.0f) / r; mageZ = mageZ * (ARENA_R - 1.0f) / r; }
    }
}
}
