// Inside the spirit tree. She flies into a portal, and for a few seconds there is nothing but dots: each has a ring that closes on it, and she has to
// point at the dot and click as the ring shuts. Good timing is mana. Then she comes out where she went in, and the tree has grown.
namespace SwordAndSpirit.Core
{
// x, y = where on her screen, 0, 0 in the middle, 1 = half its height. when = seconds after she started. off = how far the click was from it
public struct Dot { public float x; public float y; public float when; public bool done; public int grade; public float off; public float doneT; }

public partial class Sim
{
    public const int OUTSIDE = 0, GOING_IN = 1, PLAYING = 2, COMING_OUT = 3, DOTS = 9;
    public const int NOTHIT = 0, ROUGH = 1, FINE = 2, PERFECT = 3; // how well she hit a dot
    public const float DIVE_IN = 0.45f, DIVE_OUT = 0.50f;
    public const int NOTE_DIVE = 49, NOTE_DOT = 50, NOTE_BRANCH = 51; // dive: power 0 = in, 1 = out. dot: power = grade / 3, perfect. branch: where the tree grew

    public int dive = OUTSIDE; public float diveT = 0.0f; public Dot[] dots = new Dot[DOTS]; public int dotCount = 0; public int dotNext = 0; public float diveX = 0.0f; public float diveY = 0.0f; // where she is pointing in there
    public float diveMana = 0.0f; public float lastDive = 99.0f; public bool diveFull = false; float diveLeft = 0.0f; V diveFrom; V divePort; bool diveShared = false; uint diveDice = 0u; // lastDive = seconds since she came out

    public bool Inside() { return dive != OUTSIDE; }
    public bool MageHere() { return !mageOut && dive == OUTSIDE; } // can anything see her, or reach her?
    public bool Thirsty() { return mana < mana_max * dive_below; }
    int Side() { return stoneBase == 0 ? 0 : 1; }

    void ClearDive() { if (dive == GOING_IN || dive == PLAYING) { tree.Leave(diveShared, false); } dive = OUTSIDE; diveT = 0.0f; dotCount = 0; dotNext = 0; lastDive = 99.0f; }

    public int DotsNow() { int n = (int)dive_dots + (tree.branches > 3 ? 1 : 0) + (tree.branches > 7 ? 1 : 0); return n < 1 ? 1 : n > DOTS ? DOTS : n; }

    // The nearest portal she can use. -1 = none
    public int NearestPortal(out float far)
    {
        int best = -1; far = 999.0f; for (int i = 0; i < Grove.PORTALS; i++) { if (!tree.Ready(i, Side())) { continue; } V p = tree.At(i); float d = M.Sqrt((p.x - mageX) * (p.x - mageX) + (p.z - mageZ) * (p.z - mageZ)); if (d < far) { far = d; best = i; } } return best;
    }

    void StepMana(float dt)
    {
        lastDive = lastDive + dt; mana = M.Min(mana_max, mana + mana_trickle * dt); if (stoneBase == 0) { tree.Step(dt); }
        if (dive != OUTSIDE || downT > 0.0f || mageOut || phase != FIGHT || lastDive < 0.8f || !Thirsty() || castDue || holding) { return; }
        float far; int p = NearestPortal(out far); if (p < 0 || far > dive_reach) { return; }
        diveShared = tree.portals[p].who == 0; divePort = tree.At(p); diveFrom = Vec(mageX, mageY, mageZ); tree.Enter(p, Side()); dive = GOING_IN; diveT = 0.0f; diveMana = 0.0f; warding = false; mageVX = 0.0f; mageVY = 0.0f; mageVZ = 0.0f; Tell(NOTE_DIVE, divePort, Vec(0.0f, 1.0f, 0.0f), 0.0f, false);
    }

    float DiveRoll() { diveDice = diveDice * 1664525u + 1013904223u; return (diveDice >> 8) / 16777216.0f; }

    // Every dot a hand's breadth from the last, and none on top of another
    void Deal()
    {
        diveDice = diveDice + 7919u * (uint)(1 + tree.branches) + (uint)(Side() * 31); dotCount = DotsNow(); dotNext = 0; diveX = 0.0f; diveY = 0.0f; diveFull = false; float px = DiveRoll() < 0.5f ? -0.30f : 0.30f; float py = -0.10f + 0.25f * DiveRoll();
        for (int i = 0; i < dotCount; i++)
        {
            for (int go = 0; i > 0 && go < 24; go++)
            {
                float a = DiveRoll() * 2.0f * Pi; float l = 0.36f + 0.26f * DiveRoll(); float nx = dots[i - 1].x + M.Sin(a) * l; float ny = dots[i - 1].y + M.Cos(a) * l * 0.8f; bool clear = M.Abs(nx) < 0.70f && ny > -0.38f && ny < 0.52f;
                for (int k = 0; k < i; k++) { float dx = dots[k].x - nx; float dy = dots[k].y - ny; if (dx * dx + dy * dy < 0.30f * 0.30f) { clear = false; } } if (clear || go == 23) { px = Clamp(nx, -0.70f, 0.70f); py = Clamp(ny, -0.38f, 0.52f); break; }
            }
            Dot d = new Dot(); d.x = px; d.y = py; d.when = dive_first + dive_beat * i; dots[i] = d;
        }
    }

    // The mouse or the stick moves the dot she points with. A stick is slower and shakier, so it is drawn to the next dot when it comes close
    void PointInside(float lookX, float lookY, bool pad, float dt)
    {
        diveX = Clamp(diveX + lookX * dive_sens, -1.5f, 1.5f); diveY = Clamp(diveY + lookY * dive_sens, -0.95f, 0.95f); if (!pad || dive != PLAYING || dotNext >= dotCount) { return; }
        float dx = dots[dotNext].x - diveX; float dy = dots[dotNext].y - diveY; if (dx * dx + dy * dy < dive_size * dive_size * 6.0f) { float k = 1.0f - M.Exp(-9.0f * dt); diveX = diveX + dx * k; diveY = diveY + dy * k; }
    }

    void Grade(int grade, float off)
    {
        Dot d = dots[dotNext]; d.done = true; d.grade = grade; d.off = off; d.doneT = diveT; dots[dotNext] = d; dotNext = dotNext + 1; diveMana = diveMana + dive_mana * (grade == PERFECT ? 1.0f : grade == FINE ? 0.7f : grade == ROUGH ? 0.4f : 0.0f);
        Tell(NOTE_DOT, Vec(mageX, mageY, mageZ), Vec(d.x, d.y, 0.0f), grade / 3.0f, grade == PERFECT); if (dotNext < dotCount) { return; }
        diveFull = true; for (int i = 0; i < dotCount; i++) { if (dots[i].grade == NOTHIT) { diveFull = false; } } if (diveFull) { diveMana = diveMana * 1.2f; } diveMana = M.Max(diveMana, dive_least);
    }

    // Returns what is left of her controls: nothing, while she is in there
    Controls StepDive(Controls c, float dt)
    {
        if (dive == OUTSIDE) { return c; } diveT = diveT + dt; mageVX = 0.0f; mageVY = 0.0f; mageVZ = 0.0f;
        if (dive == GOING_IN)
        {
            float k = Smooth(diveT / DIVE_IN); k = k * k; mageX = diveFrom.x + (divePort.x - diveFrom.x) * k; mageY = diveFrom.y + (divePort.y - diveFrom.y) * k; mageZ = diveFrom.z + (divePort.z - diveFrom.z) * k; if (diveT >= DIVE_IN) { dive = PLAYING; diveT = 0.0f; Deal(); }
        }
        else if (dive == PLAYING)
        {
            if (!Played()) { PointInside(c.lookX, c.lookY, false, dt); }
            if (dotNext < dotCount)
            {
                float off = diveT - dots[dotNext].when; if (off > dive_okay) { Grade(NOTHIT, off); }
                else if (c.light && off > -dive_ring * 0.6f)
                {
                    float dx = dots[dotNext].x - diveX; float dy = dots[dotNext].y - diveY; float a = M.Abs(off); if (dx * dx + dy * dy <= dive_size * dive_size) { Grade(a <= dive_perfect ? PERFECT : a <= dive_good ? FINE : a <= dive_okay ? ROUGH : NOTHIT, off); }
                }
            }
            if (dotNext >= dotCount && diveT > dots[dotCount - 1].when + 0.45f)
            {
                dive = COMING_OUT; diveT = 0.0f; mana = M.Min(mana_max, mana + diveMana); tree.Leave(diveShared, true); Tell(NOTE_DIVE, divePort, Vec(0.0f, 1.0f, 0.0f), 1.0f, false); Tell(NOTE_MANA, divePort, Vec(0.0f, 1.0f, 0.0f), M.Min(1.0f, diveMana / 60.0f), false); if (tree.branches <= Grove.LIMBS)
                {
                    // She comes out looking at the branch that grows, which is mostly across the arena
                    V tip = tree.buds[Grove.Tip(tree.branches - 1)].at; Tell(NOTE_BRANCH, tip, Vec(0.0f, 1.0f, 0.0f), 0.0f, false); float dx = tip.x - divePort.x; float dz = tip.z - divePort.z; if (Played()) { mageYaw = Deg(M.Atan2(dx, dz)); magePitch = Clamp(Deg(M.Atan2(M.Max(diveFrom.y, 9.0f) - tip.y, M.Sqrt(dx * dx + dz * dz))), 5.0f, 60.0f); }
                }
            }
        }
        else
        {
            float k = Smooth(diveT / DIVE_OUT); float up = Flies() ? M.Max(diveFrom.y, divePort.y + 1.0f) : M.Max(diveFrom.y, 9.0f); mageX = divePort.x; mageZ = divePort.z; mageY = divePort.y + (up - divePort.y) * k; if (diveT >= DIVE_OUT) { dive = OUTSIDE; diveT = 0.0f; lastDive = 0.0f; }
        }
        return new Controls();
    }

    // Is her camera inside the tree? It changes over while the screen is white
    public bool SeesInside() { return dive == PLAYING; }
    public float DiveWhite() { return dive == GOING_IN ? Smooth((diveT - DIVE_IN * 0.45f) / (DIVE_IN * 0.55f)) : dive == PLAYING ? M.Max(1.0f - diveT / 0.30f, dotNext >= dotCount && dotCount > 0 ? Smooth((diveT - dots[dotCount - 1].when - 0.25f) / 0.20f) : 0.0f) : dive == COMING_OUT ? 1.0f - Smooth(diveT / 0.30f) : 0.0f; }
    public static V Hollow(int side) { return Vec(side == 0 ? -60.0f : 60.0f, -90.0f, 0.0f); } // a place nobody else ever sees
}

public partial class Brain
{
    float dotOff = 0.0f; float dotAimX = 0.0f; float dotAimY = 0.0f; int dotSeen = -1;

    // She plays the same game as everybody else, with a hand that is not quite steady
    Controls Dots(Sim me)
    {
        Controls c = new Controls(); if (me.dive != Sim.PLAYING || me.dotNext >= me.dotCount) { dotSeen = -1; return c; } Dot d = me.dots[me.dotNext]; float shaky = 1.15f - skill;
        if (dotSeen != me.dotNext) { dotSeen = me.dotNext; dotOff = Roll(-1.0f, 1.0f) * Roll() * 0.30f * shaky; dotAimX = Roll(-1.0f, 1.0f) * me.dive_size * 1.1f * shaky; dotAimY = Roll(-1.0f, 1.0f) * me.dive_size * 1.1f * shaky; }
        float k = 1.0f - M.Exp(-11.0f * Sim.TICK); c.lookX = (d.x + dotAimX - me.diveX) * k / me.dive_sens; c.lookY = (d.y + dotAimY - me.diveY) * k / me.dive_sens; if (me.diveT >= d.when + dotOff) { c.light = true; } return c;
    }
}
}
