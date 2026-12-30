// The spirit tree, which only mages see, and the mark a mage can jump back to.
// The tree stands in the middle of the arena and belongs to nobody. A mage goes into it through a portal to gather mana (see SimDive.cs).
// Every time one comes out it grows a branch, and a new portal opens at the tip.
namespace SwordAndSpirit.Core
{
// from = the bud its branch grows out of. grown = how far the branch has come, 0..1
public struct Bud { public V at; public int from; public float grown; }

// who = 0: whoever gets there first. Otherwise one bit for each team that has not used it yet. age = seconds it has been open
public struct Portal { public bool on; public int bud; public int who; public float age; }

public class Grove
{
    public const int LIMBS = 18, EACH = 3, MOST = 1 + LIMBS * EACH, PORTALS = 5; // a branch is three buds: its elbow, its tip and a twig
    public readonly Bud[] buds = new Bud[MOST]; public readonly Portal[] portals = new Portal[PORTALS]; public int open = 1; public int branches = 0; public int inside = 0; // inside = mages who took one of the shared portals with them
    int lately = 0; uint dice = 91u;

    public Grove()
    {
        // Three rounds of six branches. Each round starts where the one before it ended and reaches further out
        buds[0].from = -1; int[] turn = { 0, 3, 1, 4, 2, 5 };
        for (int b = 0; b < LIMBS; b++)
        {
            int round = b / 6; int root = round == 0 ? 0 : Tip(b - 6); float a = Sim.Rad(turn[b % 6] * 60.0f + 25.0f + 15.0f * M.Sin(b * 2.1f) + (b % 2 == 0 ? 7.0f : -7.0f) * round); float far = round == 0 ? 5.6f : round == 1 ? 11.2f : 16.6f; far = far + 0.8f * M.Sin(b * 2.7f);
            V tip = Sim.Vec(M.Sin(a) * far, 6.2f + 1.9f * round + 0.9f * M.Sin(b * 1.9f), M.Cos(a) * far); V foot = round == 0 ? Sim.Vec(0.0f, 4.4f, 0.0f) : buds[root].at; V mid = Sim.Add(Sim.Mul(foot, 0.48f), Sim.Mul(tip, 0.52f)); float sx = M.Cos(a); float sz = -M.Sin(a); float way = b % 2 == 0 ? 1.0f : -1.0f;
            mid = Sim.Add(mid, Sim.Vec(sx * way * 0.8f, 0.9f, sz * way * 0.8f)); int i = 1 + b * EACH; buds[i].at = mid; buds[i].from = root; buds[i + 1].at = tip; buds[i + 1].from = i; buds[i + 2].at = Sim.Add(mid, Sim.Vec(sx * way * 2.4f + M.Sin(a) * 1.3f, 1.5f, sz * way * 2.4f + M.Cos(a) * 1.3f)); buds[i + 2].from = i;
        }
        Seed();
    }

    public static int Tip(int branch) { return 2 + branch * EACH; }

    // A sapling again, with a way in for each mage in the same place
    public void Seed()
    {
        open = 1; branches = 0; inside = 0; lately = 0; for (int i = 0; i < MOST; i++) { buds[i].grown = i == 0 ? 1.0f : 0.0f; } buds[0].at = Sim.Vec(0.0f, LOW, 0.0f);
        for (int i = 0; i < PORTALS; i++) { portals[i].on = false; } portals[0].on = true; portals[0].bud = 0; portals[0].who = 3; portals[0].age = 0.0f;
    }

    const float LOW = 2.5f; const float HIGH = 4.4f; // how tall the trunk is, young and old
    public float Size() { return (open - 1) / (float)(MOST - 1); }
    public V At(int portal) { V v = buds[portals[portal].bud].at; v.y = v.y + (portals[portal].bud == 0 ? 1.15f : 0.35f); return v; }
    public bool Ready(int portal, int side) { Portal p = portals[portal]; return p.on && p.age > 0.35f && (p.who == 0 || (p.who & (1 << side)) != 0); }

    // One for the first three branches, two for the next four, three until the end
    public int Allowed() { return branches == 0 ? 0 : branches <= 3 ? 1 : branches <= 7 ? 2 : 3; }

    public void Enter(int portal, int side)
    {
        if (portals[portal].who == 0) { portals[portal].on = false; inside = inside + 1; lately = portals[portal].bud; return; }
        portals[portal].who = portals[portal].who & ~(1 << side); if (portals[portal].who == 0) { portals[portal].on = false; }
    }

    // A mage comes out. grow = false if the round ended while she was in there
    public void Leave(bool shared, bool grow)
    {
        if (shared) { inside = inside > 0 ? inside - 1 : 0; } if (!grow) { return; }
        int fresh = -1; if (branches < LIMBS) { fresh = Tip(branches); open = open + EACH; } branches = branches + 1; if (Shared() + inside < Allowed()) { Open(fresh); }
    }

    int Shared() { int n = 0; for (int i = 0; i < PORTALS; i++) { if (portals[i].on && portals[i].who == 0) { n = n + 1; } } return n; }
    bool Taken(int bud) { for (int i = 0; i < PORTALS; i++) { if (portals[i].on && portals[i].bud == bud) { return true; } } return false; }

    // A portal at this bud, or else at the tip of some branch where there is none
    void Open(int bud)
    {
        if (bud < 0)
        {
            int have = branches < LIMBS ? branches : LIMBS; if (have == 0) { return; } dice = dice * 1664525u + 1013904223u; int first = (int)((dice >> 16) % (uint)have);
            for (int pass = 0; pass < 2 && bud < 0; pass++) { for (int k = 0; k < have; k++) { int t = Tip((first + k) % have); if (!Taken(t) && (pass == 1 || t != lately)) { bud = t; break; } } } if (bud < 0) { return; }
        }
        for (int i = 0; i < PORTALS; i++) { if (portals[i].on) { continue; } portals[i].on = true; portals[i].bud = bud; portals[i].who = 0; portals[i].age = 0.0f; return; }
    }

    public void Step(float dt)
    {
        float tall = LOW + (HIGH - LOW) * (branches >= 3 ? 1.0f : branches / 3.0f); if (buds[0].at.y < tall) { buds[0].at.y = M.Min(tall, buds[0].at.y + dt * 0.9f); }
        for (int i = 1; i < open; i++) { if (buds[i].grown < 1.0f && buds[buds[i].from].grown > 0.55f) { buds[i].grown = M.Min(1.0f, buds[i].grown + dt / 0.85f); } }
        for (int i = 0; i < PORTALS; i++) { if (portals[i].on && buds[portals[i].bud].grown > 0.85f) { portals[i].age = portals[i].age + dt; } }
        if (Shared() + inside < Allowed()) { Open(-1); }
    }
}

public partial class Sim
{
    public Grove tree = new Grove();
    public bool markOn = false; public V mark; public bool markSeen = false; public bool trapped = false; public float markCool = 0.0f; public float blinkT = 9.0f; public V blinkFrom; float markT = 0.0f; bool markDone = false; float seenT = 0.0f;

    void ClearMark() { ClearDive(); markOn = false; markSeen = false; trapped = false; markCool = 0.0f; markT = 0.0f; markDone = false; seenT = 0.0f; blinkT = 9.0f; boulder.on = false; quake.on = false; lanceT = 9.0f; }

    // ---- The mark ----
    // A tap jumps to it, or sets it if there is none. Holding the key moves it to where she is now
    void StepMark(Controls c, float dt)
    {
        markCool = M.Max(0.0f, markCool - dt); blinkT = blinkT + dt;
        if (c.thrustHeld && !markDone) { markT = markT + dt; if (markT > 0.45f) { markDone = true; SetMark(); } }
        else if (!c.thrustHeld) { if ((markT > 0.0f || c.thrust) && !markDone) { if (markOn) { Blink(); } else { SetMark(); } } markT = 0.0f; markDone = false; }
        // The other mage finds it if she passes close by, or if she sees it used
        if (markOn && !markSeen && rival != null && !rival.mageOut) { V to = Sub(mark, Vec(rival.mageX, rival.mageY, rival.mageZ)); seenT = Len(to) < mark_sight ? seenT + dt : M.Max(0.0f, seenT - dt); if (seenT > 1.2f) { markSeen = true; } }
    }

    public void SetMark() { if (downT > 0.0f || !MageHere()) { return; } markOn = true; markSeen = false; trapped = false; seenT = 0.0f; mark = Vec(mageX, mageY, mageZ); Tell(NOTE_MARK, mark, Vec(0.0f, 1.0f, 0.0f), 0.0f, false); }
    public bool CanBlink() { return markOn && markCool <= 0.0f && downT <= 0.0f && MageHere() && mana >= mark_mana; }

    public void Blink()
    {
        if (!CanBlink()) { if (markOn && mana < mark_mana) { Dry(); } return; }
        mana = mana - mark_mana; markCool = mark_every; blinkT = 0.0f; blinkFrom = Vec(mageX, mageY, mageZ); mageX = mark.x; mageY = mark.y; mageZ = mark.z; mageWasX = mageX; mageWasY = mageY; mageWasZ = mageZ; mageVX = 0.0f; mageVY = 0.0f; mageVZ = 0.0f; Tell(NOTE_BLINK, mark, Vec(0.0f, 1.0f, 0.0f), 0.0f, false);
        if (!trapped) { markSeen = rival != null; return; } // anyone could have seen where she came out
        markOn = false; trapped = false; mana = M.Max(0.0f, mana - 25.0f); mageHurt = 0.0f; events = events | EV_MAGEHIT; AddShake(1.2f); KnockDown(); fallV = -2.0f; Tell(NOTE_SNARED, Vec(mageX, mageY, mageZ), Vec(0.0f, 1.0f, 0.0f), 1.0f, true);
    }

    // Close by, she notices that something is wrong with it
    public bool SmellsTrap() { if (!trapped) { return false; } V to = Sub(mark, Vec(mageX, mageY, mageZ)); return Len(to) < mark_sight; }
    public void LayTrap() { rival.trapped = true; Tell(NOTE_TRAP, rival.mark, Vec(0.0f, 1.0f, 0.0f), 0.0f, false); }
}
}
