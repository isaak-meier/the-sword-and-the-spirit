// The spirit tree, which only mages see, and the mark a mage can jump back to.
// The tree stands in the middle of the arena and belongs to nobody. Every bit of mana taken from it makes it grow, and new blossoms open further out.
namespace SwordAndSpirit.Core
{
// from = the bud its branch grows out of. grown = how far the branch has come, fruit = how ripe the blossom is, both 0..1
public struct Bud { public V at; public int from; public float grown; public float fruit; public int taken; }

public class Grove
{
    public const int MOST = 56, FIRST = 5;
    public readonly Bud[] buds = new Bud[MOST]; public float fed = 0.0f; public int open = FIRST;

    public Grove()
    {
        // Six limbs around the trunk. Each forks in two and reaches for the edge of the arena
        buds[0].at = Sim.Vec(0.0f, 4.4f, 0.0f); buds[0].from = -1;
        for (int i = 1; i < MOST; i++)
        {
            int limb = (i - 1) % 6; int rank = (i - 1) / 6; float k = rank / 9.0f; float way = rank % 2 == 0 ? 1.0f : -1.0f; float a = Sim.Rad(limb * 60.0f + 14.0f * M.Sin(limb * 2.1f) + way * (5.0f + 11.0f * k) + 16.0f * k); float r = 2.6f + 17.2f * System.MathF.Pow(k, 0.92f) + 0.7f * M.Sin(i * 2.7f);
            Bud b = new Bud(); b.at = Sim.Vec(M.Sin(a) * r, 6.6f + 5.6f * System.MathF.Pow(k, 0.7f) + 1.5f * M.Sin(i * 1.9f), M.Cos(a) * r); b.from = rank == 0 ? 0 : rank == 1 ? i - 6 : i - 12; buds[i] = b;
        }
        Seed();
    }

    // A sapling again
    public void Seed() { fed = 0.0f; open = FIRST; for (int i = 0; i < MOST; i++) { buds[i].grown = i < FIRST ? 1.0f : 0.0f; buds[i].fruit = i < FIRST ? 1.0f : 0.0f; buds[i].taken = 0; } }
    public bool Fresh(int i) { return i >= open - 6 && i >= FIRST; } // the newest blossoms hold the most
    public float Size() { return (open - FIRST) / (float)(MOST - FIRST); }

    public void Step(float step, float back, float dt)
    {
        int now = FIRST + (int)(fed / M.Max(1.0f, step)); open = now > MOST ? MOST : now;
        for (int i = 0; i < open; i++)
        {
            if (buds[i].grown < 1.0f) { int f = buds[i].from; if (f < 0 || buds[f].grown > 0.7f) { buds[i].grown = M.Min(1.0f, buds[i].grown + dt / 2.2f); } continue; }
            buds[i].fruit = M.Min(1.0f, buds[i].fruit + dt / (buds[i].taken == 0 ? 1.0f : back * (1.0f + 0.7f * (buds[i].taken - 1)))); // the same blossom gives less and less often
        }
    }
}

public partial class Sim
{
    public Grove tree = new Grove(); public int feeding = -1; public float feedT = 0.0f; // which blossom she is drinking from, and how far along
    public bool markOn = false; public V mark; public bool markSeen = false; public bool trapped = false; public float markCool = 0.0f; public float blinkT = 9.0f; public V blinkFrom; float markT = 0.0f; bool markDone = false; float seenT = 0.0f;

    void ClearMark() { markOn = false; markSeen = false; trapped = false; markCool = 0.0f; markT = 0.0f; markDone = false; seenT = 0.0f; blinkT = 9.0f; feeding = -1; feedT = 0.0f; boulder.on = false; quake.on = false; lanceT = 9.0f; }

    void StepMana(float dt)
    {
        mana = M.Min(mana_max, mana + mana_trickle * dt); if (stoneBase == 0) { tree.Step(tree_step, tree_back, dt); }
        if (downT > 0.0f || mageOut || mana >= mana_max) { feeding = -1; feedT = 0.0f; return; } int best = -1; float near = 999.0f;
        for (int i = 0; i < tree.open; i++) { if (tree.buds[i].fruit < 1.0f) { continue; } V to = Sub(tree.buds[i].at, Vec(mageX, mageY, mageZ)); float flat = M.Sqrt(to.x * to.x + to.z * to.z); if (flat < tree_reach && M.Abs(to.y) < 7.0f && flat < near) { near = flat; best = i; } }
        if (best < 0) { feeding = -1; feedT = 0.0f; return; } if (best != feeding && (feeding < 0 || tree.buds[feeding].fruit < 1.0f || near < tree_reach * 0.5f)) { feeding = best; feedT = 0.0f; }
        feedT = feedT + dt; if (feedT < tree_time) { return; }
        float got = tree_mana * (tree.Fresh(feeding) ? 1.5f : 1.0f); mana = M.Min(mana_max, mana + got); tree.fed = tree.fed + got; tree.buds[feeding].fruit = 0.0f; tree.buds[feeding].taken = tree.buds[feeding].taken + 1; Tell(NOTE_MANA, tree.buds[feeding].at, Vec(0.0f, 1.0f, 0.0f), got / 24.0f, false); feeding = -1; feedT = 0.0f;
    }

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

    public void SetMark() { if (downT > 0.0f || mageOut) { return; } markOn = true; markSeen = false; trapped = false; seenT = 0.0f; mark = Vec(mageX, mageY, mageZ); Tell(NOTE_MARK, mark, Vec(0.0f, 1.0f, 0.0f), 0.0f, false); }
    public bool CanBlink() { return markOn && markCool <= 0.0f && downT <= 0.0f && !mageOut && mana >= mark_mana; }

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
