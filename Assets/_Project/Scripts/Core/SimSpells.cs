// What the cards do once they leave her hand: the lance, the comet, pillars and walls, the quake and the boulder.
namespace SwordAndSpirit.Core
{
public struct Boulder { public bool on; public V at; public V v; public float t; public float hitT; public float power; }
public struct Quake { public bool on; public V at; public float t; public float power; public bool done; }

public partial class Sim
{
    public Boulder boulder; public Quake quake; public float lanceT = 9.0f; public V lanceFrom, lanceTo;
    public const float QUAKE_WAIT = 0.45f;

    void ReleaseCard()
    {
        float power = duePower;
        if (castKind == LANCE) { Lance(power); return; }
        if (castKind == COMET) { DropComet(Vec(dueX, dueY + 0.15f, dueZ), power); return; }
        if (castKind == PILLAR) { Grow(dueX, dueZ, dueHigh, power); return; }
        if (castKind == WALL)
        {
            float dx = dueEndX - dueX; float dz = dueEndZ - dueZ; float l = M.Sqrt(dx * dx + dz * dz); int n = 1 + (int)(l / WALL_STEP + 0.5f); if (l < 0.1f) { dx = 0.0f; dz = 0.0f; l = 1.0f; } if (n > OURS - 2) { n = OURS - 2; } if (n > wallDue) { n = wallDue; }
            for (int i = 0; i < n; i++) { float px = dueX + dx / l * WALL_STEP * i; float pz = dueZ + dz / l * WALL_STEP * i; if (!Taken(px, pz)) { Grow(px, pz, STONE_H, power); } } return;
        }
        if (castKind == SAND || castKind == GALE) { Conjure(castKind); return; }
        if (castKind == QUAKE) { quake.on = true; quake.done = false; quake.t = 0.0f; quake.at = Vec(dueX, 0.0f, dueZ); quake.power = power; Tell(NOTE_QUAKE, quake.at, Vec(0.0f, 1.0f, 0.0f), 0.0f, false); return; }
        if (castKind == BOULDER) { boulder.on = true; boulder.at = Vec(dueX, 0.3f, dueZ); boulder.v = Vec(0.0f, 7.0f, 0.0f); boulder.t = 0.0f; boulder.hitT = 0.3f; boulder.power = power; rise = Vec(dueX, 0.0f, dueZ); events = events | EV_RISE; AddShake(0.4f); return; }
        if (rival != null) { SummonMinion(castKind - SWORDMAN + 1, dueX, dueZ, power); return; } castKind = SPIRIT; Release(); // alone with the sandbag: a spirit that goes for it
    }
    int wallDue = 26;

    // A stone out of the ground, and whoever stands there goes with it
    void Grow(float px, float pz, float high, float power)
    {
        Raise(px, pz, high); rise = Vec(px, 0.0f, pz); events = events | EV_RISE; AddShake(0.12f);
        if (rival != null) { float ex = rival.x - px; float ez = rival.z - pz; if (ex * ex + ez * ez < 1.3f && rival.y < 0.6f) { rival.Toss(stone_damage * power); } }
        float ox = x - px; float oz = z - pz; if (ox * ox + oz * oz < 1.1f && y < 0.6f && !Untouchable()) { Toss(0.0f); }
        if (BagOn()) { Push(px, pz, 1.8f, 9.0f); } BlastFoes(Vec(px, 0.5f, pz), 1.0f, 12.0f * power);
    }
    bool Taken(float px, float pz) { for (int i = 0; i < stones.Length; i++) { if (!stones[i].on || stones[i].sink > 0.0f || (i < COLUMN && stones[i].cuts > 0)) { continue; } float dx = stones[i].x - px; float dz = stones[i].z - pz; if (dx * dx + dz * dz < 0.9f * 0.9f) { return true; } } return px * px + pz * pz > (ARENA_R - 0.8f) * (ARENA_R - 0.8f); }

    // A thin line of light, there at once. It wants a steady hand
    void Lance(float power)
    {
        lanceT = 0.0f; lanceFrom = MageHand(); lanceTo = Add(starSpot, Vec(0.0f, 0.2f, 0.0f)); float hurt = lance_damage * power;
        V stop; int wind; if (rival != null && !aimMage && rival.Shelters(lanceFrom, Vec(starSpot.x, starSpot.y + 0.8f, starSpot.z), out stop, out wind)) { lanceTo = stop; rival.Buffet(wind, 30.0f, stop); }
        else if (rival != null && aimMage) { V her = Vec(rival.mageX, rival.mageY - 0.6f, rival.mageZ); lanceTo = her; rival.wardSpot = her; V way = Norm(Sub(her, lanceFrom)); rival.MageStruck(Mul(way, 5.0f)); }
        else
        {
            V way = Norm(Sub(lanceTo, lanceFrom)); if (rival != null && !rival.fallen) { V him = Vec(rival.x, rival.y + 1.0f, rival.z); float on = Dot(Sub(him, lanceFrom), way); V near = Add(lanceFrom, Mul(way, on)); if (Len(Sub(him, near)) < lance_width + BODY_R) { lanceTo = near; if (rival.Suffer(near.x - way.x, near.z - way.z, hurt, way.x * 6.0f, way.z * 6.0f, false) == HURT) { totalDamage = totalDamage + hurt; events = events | EV_STARHIT; } } }
            BlastFoes(Vec(lanceTo.x, 0.4f, lanceTo.z), 0.7f, hurt); if (BagOn()) { float hit = Push(lanceTo.x, lanceTo.z, 0.9f, 8.0f); if (hit > 0.0f) { Count(Vec(bagX, 2.2f, bagZ), hurt, false); totalDamage = totalDamage + hurt; } }
        }
        blast = lanceTo; Tell(NOTE_LANCE, lanceTo, Norm(Sub(lanceTo, lanceFrom)), power, false); AddShake(0.3f);
    }

    // The comet is a star that takes its time
    void DropComet(V to, float power)
    {
        for (int i = 0; i < stars.Length; i++) { if (stars[i].on) { continue; } Star s = new Star(); s.on = true; s.big = true; s.power = power; s.to = to; float a = Rad(mageYaw); s.from = Add(to, Vec(-M.Sin(a) * 14.0f, 26.0f, -M.Cos(a) * 14.0f)); s.t = 0.0f; s.time = comet_time; stars[i] = s; return; }
    }

    void StepMagic(float dt)
    {
        lanceT = lanceT + dt; StepGround(dt);
        if (quake.on)
        {
            quake.t = quake.t + dt; if (quake.t >= QUAKE_WAIT && !quake.done) { quake.done = true; Shatter(); } if (quake.t > QUAKE_WAIT + 0.8f) { quake.on = false; }
        }
        if (boulder.on) { StepBoulder(dt); }
    }

    // Everyone with his feet on the ground goes over. A jump at the right moment saves you
    void Shatter()
    {
        V at = quake.at; float hurt = quake_damage * quake.power; AddShake(0.8f); Tell(NOTE_QUAKE, at, Vec(0.0f, 1.0f, 0.0f), 1.0f, true); BlastFoes(at, quake_radius, hurt);
        for (int i = 0; i < COLUMN; i++) { if (!stones[i].on || stones[i].sink > 0.0f) { continue; } float sx = stones[i].x - at.x; float sz = stones[i].z - at.z; if (sx * sx + sz * sz < quake_radius * quake_radius) { stones[i].sink = 0.0001f; } } // stones go back into the ground
        if (BagOn()) { Push(at.x, at.z, quake_radius, 5.0f); }
        if (rival == null) { return; } Sim r = rival; float dx = r.x - at.x; float dz = r.z - at.z; float d = M.Max(0.1f, M.Sqrt(dx * dx + dz * dz)); if (d > quake_radius || r.under > 0.3f) { return; }
        r.AddShake(1.0f); if (r.Trip(at.x, at.z, hurt, dx / d * 3.0f, dz / d * 3.0f, sweep_down) == HURT) { totalDamage = totalDamage + hurt; }
    }

    // It flies where she looks
    void StepBoulder(float dt)
    {
        Boulder b = boulder; b.t = b.t + dt; b.hitT = b.hitT - dt; V goal = aimMage && rival != null ? Vec(rival.mageX, rival.mageY - 0.6f, rival.mageZ) : Add(starSpot, Vec(0.0f, 1.1f, 0.0f)); V to = Sub(goal, b.at); float d = M.Max(0.01f, Len(to));
        if (b.t > 0.35f) { V want = Mul(to, M.Min(boulder_speed, d * 5.0f) / d); b.v = Add(b.v, Mul(Sub(want, b.v), 1.0f - M.Exp(-boulder_turn * dt))); } V was = b.at; b.at = Add(b.at, Mul(b.v, dt)); V met; int gust; if (rival != null && rival.Shelters(was, b.at, out met, out gust)) { boulder.at = met; rival.Buffet(gust, 55.0f, met); BreakBoulder(); return; } if (b.at.y < 0.8f && b.t > 0.35f) { b.at.y = 0.8f; }
        float fast = Len(b.v); boulder = b;
        if (b.hitT <= 0.0f && fast > 3.0f)
        {
            float hurt = boulder_damage * b.power; V way = Mul(b.v, 1.0f / fast); bool hit = false; Sim r = rival;
            if (r != null && !r.fallen && Len(Sub(Vec(r.x, r.y + 1.0f, r.z), b.at)) < 1.45f) { int came = r.Suffer(b.at.x - way.x, b.at.z - way.z, hurt, way.x * 10.0f, way.z * 10.0f, true); if (came == HURT) { totalDamage = totalDamage + hurt; } hit = came != MISSED; if (came == PARRIED) { BreakBoulder(); return; } }
            if (r != null && r.MageHere() && r.downT <= 0.0f && Len(Sub(Vec(r.mageX, r.mageY - 0.6f, r.mageZ), b.at)) < 1.7f) { r.wardSpot = b.at; hit = true; if (r.MageStruck(Mul(way, 6.0f))) { BreakBoulder(); return; } }
            for (int i = 0; i < foes.Length; i++) { if (foes[i].on && Len(Sub(foes[i].at, b.at)) < 1.5f) { HurtFoe(i, hurt, way.x * 9.0f, way.z * 9.0f); hit = true; } }
            if (BagOn() && b.at.y < 2.8f && Push(b.at.x, b.at.z, 0.9f, 12.0f) > 0.0f) { Count(Vec(bagX, 2.2f, bagZ), hurt, false); totalDamage = totalDamage + hurt; hit = true; }
            if (hit) { boulder.hitT = 0.7f; AddShake(0.5f); boulder.v = Mul(b.v, 0.45f); events = events | EV_STARHIT; blast = b.at; }
        }
        if (b.t > boulder_time || downT > 0.0f) { BreakBoulder(); }
    }

    void BreakBoulder()
    {
        boulder.on = false; blast = boulder.at; events = events | EV_BLAST; AddShake(0.6f); V low = Vec(boulder.at.x, M.Max(0.0f, boulder.at.y - 1.0f), boulder.at.z);
        BlastFoes(low, 2.4f, boulder_damage * 0.6f * boulder.power); if (BlastRival(low, 2.4f, boulder_damage * 0.6f * boulder.power)) { events = events | EV_STARHIT; }
    }
}
}
