// Everything made of stone that stands in the arena: the mages' stones (0 to 55, twenty-eight for each mage) and the arena's own columns (56 to 63).
// A square top is ground: you can land on it, fight on it and be knocked off it. Once cut, it is only something to slip off.
namespace SwordAndSpirit.Core
{
// top = its height, lower once it has been cut. down = seconds since a column was felled, 0 = whole. sink = seconds since a mage's stone started back into the ground, 0 = it stands
public struct Stone { public bool on; public float x; public float z; public float age; public float top; public float tall; public int cuts; public float down; public float sink; }

// A cut stone: which one, the plane the blade went through, and which way the pieces fly
// still = cut through, but it has not fallen yet. topple = which falling column this starts, -1 = none
public struct Slice { public int stone; public V at; public V normal; public V push; public bool whole; public bool still; public int topple; }

// The upper part of a column on its way down
public struct Topple { public bool on; public int stone; public float t; public float time; public float pace; public V way; public float high; public float length; }

public partial class Sim
{
    public const int OURS = 28, COLUMN = 56; // how many places each mage has in the list of stones, and the first column in it. A cut remembers what it has hit as one bit each, so the list can hold 64
    public const float COLUMN_RISE = 1.1f, COLUMN_SINK = 0.6f, STONE_SINK = 0.6f;

    public Stone[] stones = Stones(); public Topple[] topples = new Topple[8]; // shared by both teams
    public Slice[] slices = new Slice[4]; public int sliceCount = 0;   // for effects; the drawing side empties this
    public int crashes = 0; public V crashFrom, crashTo;                // the last column to hit the ground, and where it lies
    public float under = 0.0f;                                          // height of whatever is below him: 0 = the arena floor

    // ---- Shapes ----
    public static float ColumnYaw(int i) { return 22.5f + 360.0f / PILLARS * i; }
    static Stone NewColumn(int i)
    {
        Stone s = new Stone(); s.on = true; s.x = M.Sin(Rad(ColumnYaw(i))) * PILLAR_RING; s.z = M.Cos(Rad(ColumnYaw(i))) * PILLAR_RING; s.age = 100.0f; s.top = ColumnTop(i); return s;
    }
    static Stone[] Stones() { Stone[] s = new Stone[COLUMN + PILLARS]; for (int i = 0; i < PILLARS; i++) { s[COLUMN + i] = NewColumn(i); } return s; }
    static float ColumnTop(int i) { if (i == 3) { return 3.7f; } if (i == 1 || i == 5) { return 4.9f; } return 7.42f; } // three of the eight are broken from the start

    void ClearStones()
    {
        for (int i = 0; i < COLUMN; i++) { stones[i].on = false; } for (int i = 0; i < PILLARS; i++) { stones[COLUMN + i] = NewColumn(i); } for (int i = 0; i < topples.Length; i++) { topples[i].on = false; }
    }

    public float StoneR(int i) { return i < COLUMN ? STONE_R : PILLAR_R; }
    public float StoneYaw(int i) { return i < COLUMN ? i * 97.0f : ColumnYaw(i - COLUMN); }
    float StoneHalf(int i) { return i < COLUMN ? 0.86f : 0.98f; } // half as wide as its square top, and a few centimetres to spare
    public bool Square(int i) { if (i < COLUMN) { return stones[i].cuts == 0; } return stones[i].down <= 0.0f && stones[i].top > 7.0f; }
    public bool RopesHold() { return stones[COLUMN].down <= 0.0f && stones[COLUMN + 4].down <= 0.0f; } // the sandbag hangs between these two

    // How much of a stone is out of the ground, 0..1
    public float StoneUp(int i)
    {
        Stone s = stones[i]; if (!s.on) { return 0.0f; }
        if (i >= COLUMN) { float r = Smooth(s.age / COLUMN_RISE); if (s.down > 0.0f) { r = M.Min(r, Clamp((column_back - s.down) / COLUMN_SINK, 0.0f, 1.0f)); } return r; }
        float k = Clamp(s.age / RISE, 0.0f, 1.0f); float up = 1.0f - (1.0f - k) * (1.0f - k) * (1.0f - k); if (k < 1.0f) { up = up * 1.06f; }
        return M.Min(up, Clamp(1.0f - s.sink / STONE_SINK, 0.0f, 1.0f));
    }

    public float StoneTop(int i) { return StoneUp(i) * stones[i].top; }

    // ---- Standing on it ----
    public bool Grounded() { return y <= under && vy <= 0.0f; }

    // The highest square top at or just below this height, or the arena floor
    public float Under(float px, float py, float pz)
    {
        float best = 0.0f;
        for (int i = 0; i < stones.Length; i++) { float top = StoneTop(i); if (top > 0.3f && top > best && top <= py + 0.25f && Square(i) && OnTop(i, px, pz)) { best = top; } }
        return best;
    }

    bool OnTop(int i, float px, float pz)
    {
        float a = Rad(StoneYaw(i)); float dx = px - stones[i].x; float dz = pz - stones[i].z; float half = StoneHalf(i);
        return M.Abs(dx * M.Cos(a) - dz * M.Sin(a)) <= half && M.Abs(dx * M.Sin(a) + dz * M.Cos(a)) <= half;
    }

    // After he has moved: what is he above now? was = he stood on something before this step
    void FindGround(bool was)
    {
        float before = under; under = Under(x, M.Max(y, prevY), z);
        if (was && state == CUT && before > 0.3f && under < before - 0.3f && Under(prevX, prevY, prevZ) > before - 0.3f) { x = prevX; z = prevZ; vx = 0.0f; vz = 0.0f; under = Under(x, prevY, z); } // a cut never carries him over the edge
        if (was && vy <= 0.0f && under < before && before - under < 0.2f) { y = under; } // it is sinking, and he goes down with it
    }

    // ---- Walls ----
    // Stone blocks the way and the sandbag. Coming down on a broken top, he slips off its edge.
    void StoneWalls()
    {
        for (int i = 0; i < stones.Length; i++)
        {
            float top = StoneTop(i); if (top < 0.3f) { continue; } float r = StoneR(i) + BODY_R; bool column = i >= COLUMN;
            if (y < top - 0.1f) { if (y > under && y > top - (column ? 1.5f : 1.2f)) { SlideOff(stones[i].x, stones[i].z, r); } else { PushOut(stones[i].x, stones[i].z, r); } }
            if (column || !BagOn() || bagState != 0) { continue; }
            float dx = bagX - stones[i].x; float dz = bagZ - stones[i].z; float d = M.Sqrt(dx * dx + dz * dz); r = STONE_R + BAG_R; if (d >= r || d <= 0.01f) { continue; }
            float nx = dx / d; float nz = dz / d; bagX = stones[i].x + nx * r; bagZ = stones[i].z + nz * r;
            float into = bagVX * nx + bagVZ * nz; if (into < 0.0f) { bagVX = bagVX - nx * into * 1.5f; bagVZ = bagVZ - nz * into * 1.5f; }
        }
    }

    // ---- A mage raises one ----
    void Raise(float px, float pz, float high = STONE_H)
    {
        for (int i = 0; i < COLUMN; i++) { float dx = stones[i].x - px; float dz = stones[i].z - pz; if (stones[i].on && stones[i].cuts > 0 && dx * dx + dz * dz < 1.4f * 1.4f) { stones[i].on = false; } } // it takes the place of a stump
        int slot = -1; int oldest = -1; int standing = 0;
        for (int i = stoneBase; i < stoneBase + OURS; i++)
        {
            if (!stones[i].on) { if (slot < 0) { slot = i; } continue; } if (stones[i].sink > 0.0f) { continue; } standing = standing + 1; if (oldest < 0 || stones[i].age > stones[oldest].age) { oldest = i; }
        }
        if (oldest >= 0 && (float)standing >= Clamp(Magic() ? OURS - 1.0f : stone_most, 1.0f, OURS - 1.0f)) { stones[oldest].sink = 0.0001f; } // one too many: her oldest goes back into the ground
        if (slot < 0) { slot = stoneBase; for (int i = stoneBase; i < stoneBase + OURS; i++) { if (stones[i].sink > stones[slot].sink) { slot = i; } } }
        Stone s = new Stone(); s.on = true; s.x = px; s.z = pz; s.top = high; s.tall = high / STONE_H; stones[slot] = s;
    }

    // Stones stay, so a new one has to fit beside those that stand. Close to one, it moves over until they touch: that is how to build a wall.
    void MakeRoom(ref float px, ref float pz)
    {
        for (int turn = 0; turn < 3; turn++)
        {
            for (int i = 0; i < stones.Length; i++)
            {
                if (!stones[i].on || stones[i].sink > 0.0f || (i < COLUMN && stones[i].cuts > 0)) { continue; } float room = i < COLUMN ? 1.8f : 1.9f; float dx = px - stones[i].x; float dz = pz - stones[i].z; float d = M.Sqrt(dx * dx + dz * dz); if (d >= room) { continue; }
                if (d < 0.05f) { dx = -M.Sin(Rad(mageYaw)); dz = -M.Cos(Rad(mageYaw)); d = 1.0f; } px = stones[i].x + dx / d * room; pz = stones[i].z + dz / d * room; // right on top of one: this side of it
            }
        }
        float out_ = M.Sqrt(px * px + pz * pz); if (out_ > ARENA_R - 1.0f) { px = px * (ARENA_R - 1.0f) / out_; pz = pz * (ARENA_R - 1.0f) / out_; }
    }

    // ---- Time ----
    void StepStones(float dt)
    {
        for (int i = stoneBase; i < stoneBase + OURS; i++)
        {
            if (!stones[i].on) { continue; } stones[i].age = stones[i].age + dt; if (stones[i].sink > 0.0f || (stone_life > 0.0f && stones[i].age > stone_life - STONE_SINK)) { stones[i].sink = stones[i].sink + dt; }
            if (stones[i].sink > STONE_SINK) { stones[i].on = false; }
        }
        if (stoneBase != 0) { return; } // the columns belong to nobody, so one team keeps their time
        for (int i = COLUMN; i < stones.Length; i++)
        {
            stones[i].age = stones[i].age + dt; if (stones[i].down <= 0.0f) { continue; }
            float down = stones[i].down + dt; if (down > column_back - COLUMN_SINK && Crowded(i)) { down = M.Min(down, M.Max(stones[i].down, column_back - COLUMN_SINK)); } // not while someone stands there
            stones[i].down = down; if (down < column_back) { continue; }
            stones[i] = NewColumn(i - COLUMN); stones[i].age = 0.0f; rise = Vec(stones[i].x, 0.0f, stones[i].z); events = events | EV_RISE; AddShake(0.2f);
        }
        for (int i = 0; i < topples.Length; i++)
        {
            if (!topples[i].on) { continue; } topples[i].t = topples[i].t + dt; if (topples[i].t < topples[i].time) { continue; }
            Topple f = topples[i]; topples[i].on = false; V foot = Vec(stones[f.stone].x, 0.0f, stones[f.stone].z); crashFrom = Add(foot, Mul(f.way, 0.8f)); crashTo = Add(foot, Mul(f.way, 0.8f + f.length)); crashes = crashes + 1;
            AddShake(0.25f + 0.08f * f.length); if (rival != null) { rival.AddShake(0.25f + 0.08f * f.length); }
        }
    }

    bool Crowded(int i) { return Near(this, i) || (rival != null && Near(rival, i)); }
    static bool Near(Sim s, int i) { float dx = s.x - s.stones[i].x; float dz = s.z - s.stones[i].z; return dx * dx + dz * dz < 2.2f * 2.2f; }

    // How far over a falling column has tipped, in degrees. Slow at first, then all at once.
    public float Tipped(Topple f) { float e = M.Exp(f.pace * M.Min(f.t, f.time)); return Deg(TIP * (0.5f * (e + 1.0f / e) - 1.0f)); }
    const float TIP = 0.08f;

    // ---- Cutting it ----
    static float CutTilt(int k) { if (k == STRIKE1) { return 33.0f; } if (k == STRIKE2) { return 17.0f; } if (k == STRIKE3) { return 66.0f; } if (k == OVERHEAD) { return 88.0f; } if (k == THRUST) { return 62.0f; } return 0.0f; }

    float Tilt() { return weapon != SPEAR ? CutTilt(cut) : cut == STRIKE1 ? 14.0f : cut == STRIKE2 ? 24.0f : cut == STRIKE3 ? 62.0f : 5.0f; }
    void CutStone(int i, float top)
    {
        if (i >= COLUMN) { CutColumn(i, top); return; }
        // The first sideways cut takes the top off and leaves a stump he can jump. A heavy cut, or the last one it can take, clears it away.
        float tilt = Tilt(); float side = CutSide(); float high = Clamp(y + CutHigh(), 0.45f, top * 0.72f); bool heavy = tilt > 45.0f || HeavyCut(); stones[i].cuts = stones[i].cuts + 1;
        bool gone = heavy || (float)stones[i].cuts >= stone_strikes || high < 0.55f; V ahead = Turn(Vec(0.0f, 0.0f, 1.0f), yaw); V across = Turn(Vec(1.0f, 0.0f, 0.0f), yaw);
        Slice s = new Slice(); s.stone = i; s.topple = -1; s.at = Vec(stones[i].x, heavy && !Spears(OVERHEAD) ? top * 0.55f : high, stones[i].z); s.normal = Turn(RollBy(Vec(0.0f, 1.0f, 0.0f), tilt), yaw); s.whole = gone;
        s.push = Add(Mul(across, side * (heavy ? 0.6f : 2.2f)), Mul(ahead, cut == THRUST ? 5.5f : heavy ? 1.6f : 1.3f)); Show(s);
        if (gone) { stones[i].on = false; } else { stones[i].top = high; }
        events = events | EV_CUTSTONE; Landed(0.05f, heavy ? 0.7f : 0.4f);
    }

    // A column takes column_strikes cuts. Until the last one it stands, visibly sliced; then everything above the cut comes down. An overhead cut counts twice.
    void CutColumn(int i, float top)
    {
        float tilt = M.Min(Tilt() * 0.7f, 26.0f); float side = CutSide(); float slope = 0.72f * M.Sin(Rad(tilt)) / M.Cos(Rad(tilt)); float least = 0.35f + slope; float high = Clamp(y + CutHigh(), least, M.Max(least, top - 1.0f - slope));
        stones[i].cuts = stones[i].cuts + (cut == OVERHEAD ? 2 : 1); bool felled = stones[i].down > 0.0f; bool still = !felled && (float)stones[i].cuts < column_strikes; bool clear = felled && top < 1.9f;
        V ahead = Turn(Vec(0.0f, 0.0f, 1.0f), yaw); V across = Turn(Vec(1.0f, 0.0f, 0.0f), yaw);
        Slice s = new Slice(); s.stone = i; s.topple = -1; s.at = Vec(stones[i].x, high, stones[i].z); s.normal = Turn(RollBy(Vec(0.0f, 1.0f, 0.0f), tilt), yaw); s.whole = clear; s.still = still; s.push = Add(Mul(across, side * 1.6f), Mul(ahead, 1.6f));
        if (clear) { stones[i].on = false; }
        else if (!still)
        {
            Topple f = new Topple(); f.on = true; f.stone = i; f.high = high; f.length = top - high; f.pace = M.Sqrt(30.0f / M.Max(1.0f, f.length)); f.way = Norm(Add(Mul(ahead, 1.0f), Mul(across, side * 0.8f)));
            float c = 1.0f + Pi * 0.5f / TIP; f.time = M.Log(c + M.Sqrt(c * c - 1.0f)) / f.pace; // when it lies flat
            int slot = 0; for (int k = 0; k < topples.Length; k++) { if (!topples[k].on) { slot = k; break; } if (topples[k].t > topples[slot].t) { slot = k; } } topples[slot] = f; s.topple = slot;
            stones[i].top = high; if (!felled) { stones[i].down = 0.001f; }
        }
        Show(s); events = events | EV_CUTSTONE; Landed(still ? 0.05f : 0.09f, still ? 0.35f : 0.7f);
    }

    float CutSide() { return Spears(OVERHEAD) ? -1.0f : cut == STRIKE1 || cut == TO_LEFT ? -1.0f : cut == STRIKE2 || cut == TO_RIGHT ? 1.0f : 0.25f; }
    float CutHigh() { return Spears(OVERHEAD) ? 0.55f : cut == STRIKE2 ? 1.0f : 1.2f; }
    void Show(Slice s) { if (sliceCount < slices.Length) { slices[sliceCount] = s; sliceCount = sliceCount + 1; } }
}
}
