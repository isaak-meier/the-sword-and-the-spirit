// The mage's minions: swordsmen, bowmen and birds. They live in the list of attackers of the team they are after, and they listen to whoever summoned them.
namespace SwordAndSpirit.Core
{
public struct Bolt { public bool on; public V at; public V v; public float age; }

public partial class Sim
{
    public const int OLD_FOES = 5, MINION_SWORD = 1, MINION_BOW = 2, MINION_BIRD = 3;      // the first five places are for the old spirits
    public const int FREE = 0, AT_SWORDSMAN = 1, AT_MAGE = 2, RALLY = 3;                   // what she has told them
    public const float MINION_WIND = 0.55f, BOW_WIND = 0.80f;
    public int minionOrder = FREE; public float rallyX = 0.0f; public float rallyZ = 0.0f; public float orderT = 9.0f; public Bolt[] bolts = new Bolt[24]; float turnT = 0.0f; // turnT: they take turns, or nobody could stand against a crowd

    void ClearMinions() { minionOrder = FREE; orderT = 9.0f; turnT = 0.0f; for (int i = 0; i < bolts.Length; i++) { bolts[i].on = false; } }
    public int Minions() { if (rival == null) { return 0; } int n = 0; for (int i = OLD_FOES; i < rival.foes.Length; i++) { if (rival.foes[i].on) { n = n + 1; } } return n; }

    void SummonMinion(int kind, float atX, float atZ, float power)
    {
        Sim r = rival; int slot = -1; int oldest = OLD_FOES; for (int i = OLD_FOES; i < r.foes.Length; i++) { if (!r.foes[i].on) { slot = i; break; } if (r.foes[i].life > r.foes[oldest].life) { oldest = i; } } if (slot < 0) { slot = oldest; }
        Foe f = new Foe(); f.on = true; f.kind = kind; f.hunter = kind == MINION_BIRD; f.health = (kind == MINION_SWORD ? swordman_health : kind == MINION_BOW ? bowman_health : bird_health) * power; f.at = Vec(atX, 0.0f, atZ); f.v = Vec(0.0f, 4.0f, 0.0f); f.rest = 0.6f + 0.13f * (slot % 5); f.hurt = 9.0f; f.turn = mageYaw;
        r.foes[slot] = f; bonk = f.at; events = events | EV_SPIRIT;
    }

    // Where she points decides: him, her, or a place to hold. Twice quickly lets them choose for themselves
    void Order()
    {
        if (rival == null) { return; } bool again = orderT < 0.35f; orderT = 0.0f; V eye = Vec(mageX, mageY, mageZ); float a = Rad(mageYaw); float p = Rad(magePitch); V look = Vec(M.Sin(a) * M.Cos(p), -M.Sin(p), M.Cos(a) * M.Cos(p)); Sim r = rival; V at = Vec(spotX, 0.0f, spotZ);
        if (r.markOn && r.markSeen && !r.trapped && Dot(Norm(Sub(r.mark, eye)), look) > 0.993f) { if (mana < trap_mana) { Dry(); return; } mana = mana - trap_mana; LayTrap(); return; }
        if (again) { minionOrder = FREE; }
        else if (r.MageHere() && Dot(Norm(Sub(Vec(r.mageX, r.mageY - 0.6f, r.mageZ), eye)), look) > 0.985f) { minionOrder = AT_MAGE; at = Vec(r.mageX, r.mageY - 0.6f, r.mageZ); }
        else if (!r.fallen && Dot(Norm(Sub(Vec(r.x, r.y + 0.9f, r.z), eye)), look) > 0.985f) { minionOrder = AT_SWORDSMAN; at = Vec(r.x, r.under + 0.05f, r.z); }
        else { minionOrder = RALLY; rallyX = spotX; rallyZ = spotZ; }
        Tell(NOTE_ORDER, at, Vec(0.0f, 1.0f, 0.0f), minionOrder, false);
    }

    // ---- What one of them does. This is the team it is after ----
    Foe StepMinion(Foe f, int i, float dt)
    {
        Sim o = rival; int order = o == null ? FREE : o.minionOrder; bool her = order == AT_MAGE || ((order == FREE || order == RALLY) && (f.kind == MINION_BIRD ? i % 2 == 0 : f.kind == MINION_BOW ? i % 3 == 0 : downT > 0.0f)); if (!MageHere()) { her = false; } if (fallen && !mageOut) { her = true; }
        if (f.kind == MINION_BIRD && her && order != RALLY) { return StepHunter(f, i, dt); }
        f.age = f.age + dt; f.hurt = f.hurt + dt; f.rest = f.rest - dt; float tx = her ? mageX : x; float ty = her ? mageY - 0.6f : y + 1.0f; float tz = her ? mageZ : z; bool idle = fallen && mageOut;
        if (order == RALLY && !idle) { float ex = tx - o.rallyX; float ez = tz - o.rallyZ; if (ex * ex + ez * ez > 7.0f * 7.0f) { idle = true; f.wind = 0.0f; tx = o.rallyX + M.Sin(i * 2.4f) * 1.6f; tz = o.rallyZ + M.Cos(i * 2.4f) * 1.6f; ty = 1.0f; } }
        if (f.kind == MINION_BIRD) { return StepBird(f, i, tx, ty, tz, idle, dt); }

        float dx = tx - f.at.x; float dz = tz - f.at.z; float d = M.Max(0.01f, M.Sqrt(dx * dx + dz * dz)); dx = dx / d; dz = dz / d; bool stunned = f.hurt < 0.35f; float go = 0.0f; bool bow = f.kind == MINION_BOW;
        if (!stunned) { f.turn = TurnTo(f.turn, Deg(M.Atan2(dx, dz)), 420.0f * dt); }
        if (f.wind > 0.0f)
        {
            f.wind = f.wind + dt;
            if (bow && f.wind >= BOW_WIND) { f.wind = 0.0f; f.rest = bowman_every; Shoot(f, tx, ty, tz); }
            if (!bow && f.wind >= MINION_WIND)
            {
                f.wind = 0.0f; f.rest = 1.1f; f.v = Vec(dx * 6.0f, f.v.y, dz * 6.0f); if (d < 2.3f && M.Abs(ty - 1.0f - f.at.y) < 1.5f) { if (her) { wardSpot = f.at; if (MageStruck(Vec(dx * 3.0f, 0.0f, dz * 3.0f))) { foes[i] = f; HurtFoe(i, 99.0f, -dx * 6.0f, -dz * 6.0f); return foes[i]; } } else if (Struck(f, swordman_damage, dx, dz)) { foes[i] = f; HurtFoe(i, 99.0f, -dx * 7.0f, -dz * 7.0f); return foes[i]; } }
            }
        }
        else if (!stunned && idle) { go = d > 0.6f ? 1.0f : 0.0f; }
        else if (!stunned && bow) { go = d > 12.0f ? 1.0f : d < 5.5f ? -0.8f : 0.0f; if (d < 13.0f && f.rest <= 0.0f && turnT <= 0.0f && f.at.y <= 0.0f) { f.wind = dt; turnT = minion_turn; } }
        else if (!stunned) { go = d > 1.7f ? 1.0f : d < 1.1f ? -0.4f : 0.0f; if (d < 2.1f && f.rest <= 0.0f && turnT <= 0.0f && M.Abs(ty - 1.0f - f.at.y) < 1.5f) { f.wind = dt; turnT = minion_turn; } }
        float curve = (d > 3.0f && !idle ? 0.35f : 0.0f) * M.Sin(f.age * 1.3f + i * 1.7f); float gx = (dx + dz * curve) * go * minion_speed; float gz = (dz - dx * curve) * go * minion_speed; float k = 1.0f - M.Exp(-(stunned ? 3.0f : 10.0f) * dt); f.v.x = f.v.x + (gx - f.v.x) * k; f.v.z = f.v.z + (gz - f.v.z) * k;
        f.v.y = f.v.y - 17.0f * dt; f.at = Add(f.at, Mul(f.v, dt)); if (f.at.y <= 0.0f) { f.at.y = 0.0f; f.v.y = 0.0f; } Room(ref f, i, 0.75f, dt);
        for (int s = 0; s < stones.Length; s++) { if (StoneTop(s) < 0.4f) { continue; } float sx = f.at.x - stones[s].x; float sz = f.at.z - stones[s].z; float r = StoneR(s) + 0.35f; float e = M.Sqrt(sx * sx + sz * sz); if (e < r && e > 0.01f) { f.at.x = stones[s].x + sx / e * r + sz / e * minion_speed * 0.6f * dt; f.at.z = stones[s].z + sz / e * r - sx / e * minion_speed * 0.6f * dt; } } // round it, not through it
        KeepIn(ref f); return f;
    }

    // Circles over his head, screams, and dives
    Foe StepBird(Foe f, int i, float tx, float ty, float tz, bool idle, float dt)
    {
        float a = f.age * 1.5f + i * 2.1f; V post = Vec(tx + M.Sin(a) * 4.2f, ty + 3.8f + 0.5f * M.Sin(f.age * 2.3f), tz + M.Cos(a) * 4.2f); V to = Sub(post, f.at); float speed = M.Min(10.0f, Len(to) * 4.5f); V want = Mul(Norm(to), speed); float grip = 4.0f; if (f.hurt < 0.35f) { want = f.v; }
        if (f.wind > 0.0f)
        {
            f.wind = f.wind + dt; V at = Sub(Vec(tx, ty, tz), f.at); float d = Len(at); if (f.wind < FOE_WIND) { want = Vec(0.0f, 0.8f, 0.0f); f.dive = Norm(at); } else { want = Mul(f.dive, 15.0f); grip = 16.0f; }
            if (f.wind > FOE_WIND && d < 0.95f) { f.wind = 0.0f; f.rest = 2.0f; bool back = Struck(f, bird_damage, f.dive.x, f.dive.z); f.v = Vec(-f.dive.x * 4.0f, 7.0f, -f.dive.z * 4.0f); if (back) { foes[i] = f; HurtFoe(i, 99.0f, f.v.x, f.v.z); return foes[i]; } }
            else if (f.wind > FOE_WIND + 0.8f || (f.at.y < 0.4f && f.wind > FOE_WIND)) { f.wind = 0.0f; f.rest = 1.6f; f.v.y = 5.0f; }
        }
        else if (!idle && f.rest <= 0.0f && turnT <= 0.0f && Len(to) < 3.5f) { f.wind = dt; turnT = minion_turn; }
        f.v = Add(f.v, Mul(Sub(want, f.v), 1.0f - M.Exp(-grip * dt))); f.at = Add(f.at, Mul(f.v, dt)); if (f.at.y < 0.3f) { f.at.y = 0.3f; } f.turn = TurnTo(f.turn, Deg(M.Atan2(f.wind > 0.0f ? tx - f.at.x : f.v.x, f.wind > 0.0f ? tz - f.at.z : f.v.z)), 400.0f * dt); Room(ref f, i, 0.9f, dt); KeepIn(ref f); return f;
    }

    // A blow from one of them. True if he parried it
    bool Struck(Foe f, float damage, float wayX, float wayZ) { if (Sheltered(Add(f.at, Vec(0.0f, 0.7f, 0.0f)))) { return false; } return Suffer(f.at.x - wayX * 0.3f, f.at.z - wayZ * 0.3f, damage, wayX * 3.0f, wayZ * 3.0f, false) == PARRIED; }

    void Room(ref Foe f, int i, float wide, float dt) { for (int j = OLD_FOES; j < foes.Length; j++) { if (j == i || !foes[j].on) { continue; } float ex = f.at.x - foes[j].at.x; float ez = f.at.z - foes[j].at.z; float e = M.Sqrt(ex * ex + ez * ez); if (e < wide && M.Abs(f.at.y - foes[j].at.y) < 1.0f) { if (e < 0.02f) { ex = i % 2 == 0 ? 1.0f : -1.0f; ez = 0.3f; e = 1.0f; } f.at.x = f.at.x + ex / e * 2.5f * dt; f.at.z = f.at.z + ez / e * 2.5f * dt; } } }

    void Shoot(Foe f, float tx, float ty, float tz)
    {
        V from = Add(f.at, Vec(M.Sin(Rad(f.turn)) * 0.4f, 0.7f, M.Cos(Rad(f.turn)) * 0.4f)); V way = Norm(Sub(Vec(tx, ty, tz), from)); for (int i = 0; i < bolts.Length; i++) { if (bolts[i].on) { continue; } Bolt b = new Bolt(); b.on = true; b.at = from; b.v = Mul(way, bolt_speed); bolts[i] = b; Tell(NOTE_BOLT, from, way, 0.4f, false); return; }
    }

    void StepBolts(float dt)
    {
        turnT = turnT - dt;
        for (int i = 0; i < bolts.Length; i++)
        {
            Bolt b = bolts[i]; if (!b.on) { continue; } b.age = b.age + dt; V was = b.at; b.at = Add(b.at, Mul(b.v, dt)); V met; int wind; if (Shelters(was, b.at, out met, out wind)) { Buffet(wind, 5.0f, met); b.on = false; bolts[i] = b; continue; } if (b.age > 2.5f || b.at.y < 0.0f) { b.on = false; bolts[i] = b; continue; } float l = Len(b.v);
            if (!fallen && Len(Sub(Vec(x, y + 1.0f, z), b.at)) < 0.62f) { b.on = false; Suffer(b.at.x - b.v.x / l, b.at.z - b.v.z / l, bowman_damage, b.v.x / l * 2.5f, b.v.z / l * 2.5f, false); }
            else if (MageHere() && downT <= 0.0f && Len(Sub(Vec(mageX, mageY - 0.6f, mageZ), b.at)) < 0.95f) { b.on = false; wardSpot = b.at; MageStruck(Mul(b.v, 0.12f)); }
            for (int s = 0; s < stones.Length && b.on; s++) { if (b.at.y > StoneTop(s)) { continue; } float sx = b.at.x - stones[s].x; float sz = b.at.z - stones[s].z; float r = StoneR(s); if (sx * sx + sz * sz < r * r) { b.on = false; } } // stone is cover
            bolts[i] = b;
        }
    }
}
}
