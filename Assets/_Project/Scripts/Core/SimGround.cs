// Two of the mage's cards change a place in the arena for a while.
// Quicksand: whoever wades in slows down, and arms of sand come up and hold his legs. A jump or a dash tears him loose, for a moment.
// Air shield: a shell of wind over the front and the top. Nothing of the other team's gets in that way, but the back is open. It stays where it was made.
namespace SwordAndSpirit.Core
{
public struct Sand { public bool on; public V at; public float t; }
public struct Gale { public bool on; public V at; public float yaw; public float t; public float left; public float hitT; public V hit; } // left = how much it can still take. hit = where something last struck it, and hitT how long ago

public partial class Sim
{
    public const int NOTE_SAND = 46, NOTE_GRAB = 47, NOTE_GUST = 48; // grab: power 0 = held, 1 = torn loose. gust: power 0 = made, 0.5 = struck, 1 = gone
    public const float SAND_GROW = 0.5f, GALE_GROW = 0.25f; const float OPEN = -0.22f; // the shell ends this far behind its middle, as a share of its radius
    public Sand[] sands = new Sand[3]; public Gale[] gales = new Gale[2]; float dueYaw = 0.0f;
    public float mired = 0.0f; public bool grabbed = false; public float grabT = 9.0f; float gripT = 0.0f; float looseFor = 0.0f; bool torn = false; // on whoever is in the sand. grabT = seconds since that last changed

    void ClearGround() { for (int i = 0; i < sands.Length; i++) { sands[i].on = false; } for (int i = 0; i < gales.Length; i++) { gales[i].on = false; } mired = 0.0f; grabbed = false; grabT = 9.0f; gripT = 0.0f; looseFor = 0.0f; torn = false; }

    // ---- Making them ----
    void Conjure(int kind)
    {
        if (kind == SAND)
        {
            int slot = 0; for (int i = 0; i < sands.Length; i++) { if (!sands[i].on) { slot = i; break; } if (sands[i].t > sands[slot].t) { slot = i; } }
            Sand s = new Sand(); s.on = true; s.at = Vec(dueX, 0.0f, dueZ); sands[slot] = s; Tell(NOTE_SAND, s.at, Vec(0.0f, 1.0f, 0.0f), 0.0f, false); return;
        }
        int at = 0; for (int i = 0; i < gales.Length; i++) { if (!gales[i].on) { at = i; break; } if (gales[i].t > gales[at].t) { at = i; } }
        float gx = dueX; float gz = dueZ; if (!fallen && Flat(gx - x, gz - z) < 2.4f) { gx = x; gz = z; } // close to her own swordsman: right around him
        Gale g = new Gale(); g.on = true; g.at = Vec(gx, 0.0f, gz); g.yaw = dueYaw; g.left = gale_health; g.hitT = 9.0f; gales[at] = g; Tell(NOTE_GUST, Add(g.at, Vec(0.0f, 1.2f, 0.0f)), Vec(M.Sin(Rad(g.yaw)), 0.0f, M.Cos(Rad(g.yaw))), 0.0f, false);
    }
    static float Flat(float a, float b) { return M.Sqrt(a * a + b * b); }

    // The computer's mage casts one of these where it pleases
    public bool Command(int kind, float px, float pz, float facing)
    {
        if (!Magic() || castDue || warding || downT > 0.0f || mana < Cost(kind)) { return false; } mana = mana - Cost(kind); castKind = kind; castT = 0.0f; castDue = true; fromChain = false; duePower = 1.0f; dueX = px; dueY = 0.0f; dueZ = pz; dueYaw = facing; events = events | EV_CAST; return true;
    }

    void StepGround(float dt)
    {
        for (int i = 0; i < sands.Length; i++) { if (sands[i].on) { sands[i].t = sands[i].t + dt; if (sands[i].t > sand_time) { sands[i].on = false; } } }
        for (int i = 0; i < gales.Length; i++) { if (gales[i].on) { gales[i].t = gales[i].t + dt; gales[i].hitT = gales[i].hitT + dt; if (gales[i].t > gale_time) { gales[i].on = false; Tell(NOTE_GUST, Add(gales[i].at, Vec(0.0f, 1.2f, 0.0f)), Vec(0.0f, 1.0f, 0.0f), 1.0f, false); } } }
    }

    // ---- The sand ----
    // Is this spot in sand that this team's mage made?
    public bool Sandy(float px, float pz) { for (int i = 0; i < sands.Length; i++) { if (!sands[i].on) { continue; } float r = sand_radius * Smooth(sands[i].t / SAND_GROW); if (Flat(px - sands[i].at.x, pz - sands[i].at.z) < r) { return true; } } return false; }

    void StepMire(float dt)
    {
        grabT = grabT + dt; looseFor = looseFor - dt; if (rival == null || !Magic()) { mired = 0.0f; grabbed = false; return; }
        bool deep = !fallen && under < 0.3f && y < 0.15f && rival.Sandy(x, z); mired = Clamp(mired + (deep ? 5.0f : -7.0f) * dt, 0.0f, 1.0f); if (state != DASH && Grounded()) { torn = false; }
        gripT = deep && looseFor <= 0.0f && state != DASH ? gripT + dt : 0.0f; bool hold = gripT > sand_grab; if (hold != grabbed) { grabbed = hold; grabT = 0.0f; if (hold) { Tell(NOTE_GRAB, Vec(x, 0.3f, z), Vec(0.0f, 1.0f, 0.0f), 0.0f, false); } }
    }

    // How much of his speed is left
    public float Wading() { return 1.0f - (1.0f - sand_slow * (grabbed ? 0.6f : 1.0f)) * mired; }

    // A jump or a dash pulls his legs out. It takes some of the strength of it
    float TearLoose()
    {
        torn = false; if (mired < 0.2f) { return 1.0f; } torn = true; if (grabbed) { Tell(NOTE_GRAB, Vec(x, 0.3f, z), Vec(0.0f, 1.0f, 0.0f), 1.0f, false); grabbed = false; grabT = 0.0f; } gripT = 0.0f; looseFor = 0.9f; return 0.72f;
    }

    // ---- The wind ----
    // The first place where something moving from a to b runs into the shell from outside. Its own team's things never ask
    public bool Shelters(V a, V b, out V where, out int which)
    {
        where = b; which = -1; float first = 2.0f; V d = Sub(b, a); float dd = Dot(d, d); if (dd < 0.0000001f) { return false; }
        for (int i = 0; i < gales.Length; i++)
        {
            if (!gales[i].on) { continue; } float r = gale_radius * Smooth(gales[i].t / GALE_GROW); V o = Sub(a, gales[i].at); float c = Dot(o, o) - r * r; if (c <= 0.0f) { continue; } float half = Dot(o, d); float disc = half * half - dd * c; if (disc <= 0.0f) { continue; }
            float k = (-half - M.Sqrt(disc)) / dd; if (k < 0.0f || k > 1.0f || k >= first) { continue; } V p = Add(o, Mul(d, k)); if (!Covered(gales[i], p, r)) { continue; } first = k; which = i; where = Add(gales[i].at, Mul(p, 1.02f));
        }
        return which >= 0;
    }
    static bool Covered(Gale g, V p, float r) { return p.y >= -0.05f && p.x * M.Sin(Rad(g.yaw)) + p.z * M.Cos(Rad(g.yaw)) > OPEN * r; }
    public bool Sheltered(V from) { V p; int i; return Shelters(from, Vec(x, y + 1.0f, z), out p, out i); }

    void Buffet(int i, float cost, V at)
    {
        gales[i].left = gales[i].left - cost; gales[i].hitT = 0.0f; gales[i].hit = at; bool gone = gales[i].left <= 0.0f; if (gone) { gales[i].on = false; } Tell(NOTE_GUST, at, Norm(Sub(at, gales[i].at)), gone ? 1.0f : 0.5f, false);
    }

    // The same for the other mage's minions. Sand slows them too
    Foe OnGround(Foe f, V was)
    {
        if (!f.on) { return f; } if (f.at.y < 0.3f && f.kind != MINION_BIRD && rival != null && rival.Sandy(f.at.x, f.at.z)) { f.at.x = was.x + (f.at.x - was.x) * sand_slow; f.at.z = was.z + (f.at.z - was.z) * sand_slow; }
        V met; int i; V up = Vec(0.0f, 0.5f, 0.0f); if (Shelters(Add(was, up), Add(f.at, up), out met, out i)) { f.at = was; f.v = Vec(-f.v.x * 0.6f, M.Max(f.v.y, 1.5f), -f.v.z * 0.6f); if (f.hurt > 0.5f) { f.hurt = 0.2f; Buffet(i, 3.0f, met); } } return f;
    }

    // The other swordsman cannot walk in through the front
    void WindWalls()
    {
        Sim r = rival; if (r == null || fallen) { return; }
        for (int i = 0; i < r.gales.Length; i++)
        {
            Gale g = r.gales[i]; if (!g.on || y > r.gale_radius) { continue; } float full = r.gale_radius * Smooth(g.t / GALE_GROW); float wide = M.Sqrt(M.Max(0.0f, full * full - y * y)) + 0.15f; float dx = x - g.at.x; float dz = z - g.at.z; float d = Flat(dx, dz); if (d >= wide || d < 0.01f || Flat(prevX - g.at.x, prevZ - g.at.z) < wide - 0.12f) { continue; }
            if (!Covered(g, Vec(dx, y, dz), full)) { continue; } float nx = dx / d; float nz = dz / d; x = g.at.x + nx * wide; z = g.at.z + nz * wide; float into = vx * nx + vz * nz; if (into < 0.0f) { vx = vx - nx * into * 1.15f; vz = vz - nz * into * 1.15f; } if (state == DASH) { t = M.Max(t, dash_time); r.Buffet(i, 4.0f, Vec(x, y + 1.0f, z)); }
        }
    }

    // A swing into the wind: it throws the blade back
    bool CutWind(V way)
    {
        Sim r = rival; if ((bodyCut & 4) != 0) { return false; } V chest = Vec(x, y + 1.15f, z); V to = Add(chest, Mul(Turn(Vec(0.0f, 0.0f, 1.0f), yaw), Reach(cut) * 0.9f)); V at; int i; if (!r.Shelters(chest, to, out at, out i)) { return false; }
        bodyCut = bodyCut | 4; r.Buffet(i, cut == OVERHEAD ? 30.0f : 15.0f, at); r.guardSpot = at; BounceBack(false, way); chain = 0; return true;
    }
}
}
