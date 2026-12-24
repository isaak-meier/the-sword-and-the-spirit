// How the swordsman's body moves: footsteps, weight, and the shape of every cut.
// Everything here is for show. It reads the fight and never changes it, so motion can be polished without changing the rules.
namespace SwordAndSpirit.Core
{
public struct Pose
{
    public V hand;                      // sword hand, relative to the body
    public V blade; public V edge;      // where the blade points, and which way its cutting edge faces
    public float lean; public float twist; // body, degrees
    public float squash;                // 1 = normal height
}

// One foot. at = the ball of the foot; down = degrees the toes point down.
public struct Foot
{
    public V at; public float yaw; public float down;
    public bool planted; public float s; public V from; // s = how far through the current step, 0..1
}

// Everything about the body that changes smoothly from step to step
public struct Body
{
    public V footR; public V footL; public float yawR; public float yawL; public float downR; public float downL;
    public float drop; public float bob; public float sway; public float lean; public float roll; public float hipTurn; public float chestTurn; public float arms; public float go; public float low;
}

public partial class Sim
{
    const float Pi = 3.14159265f;
    const float Thigh = 0.44f, Shin = 0.44f, Ankle = 0.09f, Ball = 0.13f;

    // Pieces of the figure, by position in bones[]
    public const int B_TORSO = 0; public const int B_HEAD = 1; public const int B_BLADE = 2; public const int B_ARMS = 3; public const int B_LEGS = 7;
    public const int B_BAG = 13; public const int B_ROPE = 14; public const int BONES = 15;
    public Bone[] bones = new Bone[BONES];
    public float drawYaw = 0.0f;

    // ---- Footsteps ----
    public Foot[] feet = new Foot[2]; // 0 = right, 1 = left
    public float gait = 0.0f;         // 0..1 over one step of each foot. A foot lands when its own count wraps to 0
    Body body = new Body(), bodyWas = new Body();
    int footMode = 0; bool walking = false; bool loose = false; int stepFoot = -1; float calmX = 0.0f; float calmZ = 0.0f; float breath = 0.0f;

    void StartMotion()
    {
        pose = IdlePose(); prevPose = pose; poseFrom = pose;
        for (int i = 0; i < 2; i++) { feet[i].at = Rest(i, 0.0f); feet[i].yaw = yaw; feet[i].planted = true; feet[i].s = 1.0f; }
        body.drop = 0.05f; Gather(); bodyWas = body;
    }

    static float Side(int i) { return i == 0 ? 1.0f : -1.0f; }
    static float Smooth(float v) { v = Clamp(v, 0.0f, 1.0f); return v * v * (3.0f - 2.0f * v); }
    static float Frac(float v) { return v - System.MathF.Floor(v); }
    float Chase(float from, float to, float rate) { return from + (to - from) * (1.0f - M.Exp(-rate * TICK)); }

    // Standing: left foot leads, right foot back, weight between them
    V Rest(int i, float wider) { return Add(Vec(x, y, z), Turn(Vec(Side(i) * (0.15f + wider * 0.3f), 0.0f, -Side(i) * (0.17f + wider) + 0.06f), yaw)); }

    void StepMotion(float dt)
    {
        bodyWas = body;
        float speed = M.Sqrt(vx * vx + vz * vz); V way = Turn(Vec(0.0f, 0.0f, 1.0f), yaw); V face = way;
        if (speed > 0.2f) { way = Vec(vx / speed, 0.0f, vz / speed); }
        float go = Clamp(speed / run_speed, 0.0f, 1.0f); bool grounded = y <= 0.0f && vy <= 0.0f;
        float sprint = Smooth((speed - 2.2f) / 3.0f);

        // Faster means longer steps, and less of each step spent on the ground
        float length = (1.25f + 0.27f * speed) * step_length; if (blocking) { length = length * 0.72f; }
        float duty = Clamp(0.80f / length, 0.24f, 0.62f);

        if (!grounded || state == DASH) { FreeFeet(dt); walking = false; loose = true; }
        else
        {
            if (loose) { loose = false; for (int i = 0; i < 2; i++) { feet[i].from = feet[i].at; feet[i].s = 0.0f; feet[i].planted = false; } gait = 0.88f; if (landT < 0.02f) { gait = 0.95f; } }
            bool walk = state == MOVE && speed > 0.6f; int mode = walk ? 1 : state == CUT ? 1 + cut : 0;
            if (mode != footMode || (state == CUT && t < TICK * 1.5f)) { footMode = mode; for (int i = 0; i < 2; i++) { if (!feet[i].planted) { feet[i].from = feet[i].at; feet[i].s = 0.0f; } } }
            if (state == CUT) { CutFeet(dt, face); walking = false; }
            else if (walk) { WalkFeet(dt, speed, way, length, duty, go); }
            else { StandFeet(dt); walking = false; }
        }

        // Feet keep up with the body, however fast it goes
        for (int i = 0; i < 2; i++)
        {
            float dx = feet[i].at.x - x; float dz = feet[i].at.z - z; float far = M.Sqrt(dx * dx + dz * dz); float most = feet[i].planted ? 0.86f : 0.74f; if (far <= most) { continue; }
            V pull = Vec(-dx * (1.0f - most / far), 0.0f, -dz * (1.0f - most / far)); feet[i].at = Add(feet[i].at, pull);
            if (feet[i].planted) { Lift(i); } else { feet[i].from = Add(feet[i].from, pull); }
        }

        // Weight: the body dips onto each landing foot, sways over it, and hips and shoulders turn against each other
        float move = walking ? 1.0f : 0.0f; float beat = 2.0f * Pi * (gait - duty * 0.5f);
        float bob = -M.Cos(2.0f * beat) * (-0.016f + 0.058f * sprint) * move;
        breath = breath + dt;
        body.bob = Chase(body.bob, bob + 0.006f * M.Sin(breath * 1.9f), 30.0f);
        body.sway = Chase(body.sway, M.Cos(beat) * (0.030f - 0.012f * sprint) * move, 25.0f);
        body.hipTurn = Chase(body.hipTurn, -M.Cos(beat + 0.5f) * 9.0f * move * go, 25.0f);
        body.chestTurn = Chase(body.chestTurn, M.Cos(beat + 0.3f) * (5.0f + 8.0f * sprint) * move, 25.0f);
        body.arms = Chase(body.arms, M.Cos(beat + 0.3f) * move, 28.0f);
        body.go = Chase(body.go, state == MOVE && grounded ? go : 0.0f, 14.0f);
        float drop = 0.05f + 0.05f * go; if (state == CUT) { drop = cut == STRIKE3 ? 0.20f : 0.13f; } if (blocking) { drop = 0.11f; } if (charging) { drop = 0.13f + 0.26f * Smooth(charge * 1.2f); }
        if (slamT < 0.45f && grounded) { drop = M.Max(drop, 0.40f * slam * (1.0f - Smooth((slamT - 0.12f) / 0.33f))); }
        body.drop = Chase(body.drop, drop, 18.0f);

        // Lean into a start or a turn, and back when braking
        calmX = Chase(calmX, vx, 8.0f); calmZ = Chase(calmZ, vz, 8.0f);
        V lag = Turn(Vec(vx - calmX, 0.0f, vz - calmZ), -yaw); float feel = state == MOVE && grounded ? 1.0f : 0.0f;
        body.lean = Chase(body.lean, Clamp(lag.z * 2.6f, -13.0f, 12.0f) * feel, 14.0f);
        body.roll = Chase(body.roll, Clamp(lag.x * 2.4f, -11.0f, 11.0f) * feel, 14.0f);
        Gather(); body.low = Chase(body.low, Sink(), 38.0f);
    }

    static void PlaceFoot(Body b, int i, out V ankle, out V toe, out V sole)
    {
        V up = Vec(0.0f, 1.0f, 0.0f); V along = Turn(Vec(0.0f, 0.0f, 1.0f), (i == 0 ? b.yawR : b.yawL) + Side(i) * 7.0f); float down = Rad(i == 0 ? b.downR : b.downL);
        toe = Sub(Mul(along, M.Cos(down)), Mul(up, M.Sin(down))); sole = Add(Mul(up, M.Cos(down)), Mul(along, M.Sin(down)));
        ankle = Add(i == 0 ? b.footR : b.footL, Add(Mul(toe, -Ball), Mul(sole, Ankle)));
    }

    // How far the hips must sink for the standing legs to reach their feet
    float Sink()
    {
        figAt = Vec(x, y, z); figFace = yaw; figDrop = body.drop; figBob = body.bob; figSway = body.sway; figLean = body.lean; figRoll = body.roll; figLow = 0.0f;
        V hip = Hips(pose.lean, pose.squash); V side = Turn(Vec(1.0f, 0.0f, 0.0f), yaw + body.hipTurn); float sink = 0.0f;
        for (int i = 0; i < 2; i++)
        {
            if (!feet[i].planted) { continue; }
            V ankle; V toe; V sole; PlaceFoot(body, i, out ankle, out toe, out sole); V d = Sub(ankle, Add(hip, Mul(side, Side(i) * 0.10f)));
            float room = 0.868f * 0.868f - d.x * d.x - d.z * d.z; float fits = room > 0.01f ? M.Sqrt(room) : 0.1f; sink = M.Max(sink, -d.y - fits);
        }
        return Clamp(sink, 0.0f, 0.24f);
    }

    void Gather()
    {
        body.footR = feet[0].at; body.footL = feet[1].at; body.yawR = feet[0].yaw; body.yawL = feet[1].yaw; body.downR = feet[0].down; body.downL = feet[1].down;
    }

    // Walking and running. A planted foot does not move at all; the other swings to where the body is about to be.
    void WalkFeet(float dt, float speed, V way, float length, float duty, float go)
    {
        if (!walking)
        {
            walking = true;
            if (feet[0].planted && feet[1].planted) // set off with whichever foot is further behind
            {
                bool right = Dot(Sub(feet[0].at, feet[1].at), way) < 0.0f;
                gait = Frac(duty + (right ? 0.0f : 0.5f));
            }
        }
        float on = speed * dt / length; gait = Frac(gait + on);
        V here = Vec(x, 0.0f, z); V side = Turn(Vec(1.0f, 0.0f, 0.0f), yaw); float lead = duty * length * 0.42f + 0.04f * go;
        for (int i = 0; i < 2; i++)
        {
            float count = Frac(gait + 0.5f * i); float away = Dot(Sub(here, feet[i].at), way);
            if (feet[i].planted)
            {
                float stray = Len(Sub(here, feet[i].at));
                if ((count >= duty && count < 0.86f) || stray > duty * length * 0.6f + 0.35f) { Lift(i); }
                else
                {
                    feet[i].down = Chase(feet[i].down, Smooth((away - 0.05f) / 0.45f) * (35.0f + 25.0f * go), 35.0f); // the heel peels off as the body passes over
                    feet[i].yaw = TurnTo(feet[i].yaw, yaw, 260.0f * dt);
                    continue;
                }
            }
            float left = 1.0f - count; float s = feet[i].s; s = s + (1.0f - s) * M.Min(1.0f, on / M.Max(on, left)); feet[i].s = s;
            V to = Add(here, Add(Mul(way, left * length + lead), Mul(side, Side(i) * (0.13f - 0.055f * go))));
            Swing(i, to, 0.075f + 0.30f * go * go, 12.0f + 58.0f * go);
            if (s > 0.995f && Len(Sub(feet[i].at, to)) < 0.12f) { Plant(i, speed > 1.0f); }
        }
    }

    // Standing or guarding: take small steps until both feet are where they are comfortable
    void StandFeet(float dt)
    {
        float wider = blocking ? 0.08f : 0.0f; int worst = -1; float most = 0.10f;
        for (int i = 0; i < 2; i++)
        {
            V rest = Rest(i, wider); feet[i].down = Chase(feet[i].down, i == 0 ? 9.0f : 0.0f, 20.0f);
            if (!feet[i].planted)
            {
                feet[i].s = feet[i].s + dt / 0.17f; Swing(i, rest, 0.07f, 14.0f);
                if (feet[i].s >= 1.0f) { Plant(i, false); }
                worst = -2; continue;
            }
            float off = Len(Sub(rest, feet[i].at)) + M.Abs(Wrap(yaw - feet[i].yaw)) * 0.004f;
            if (off > most && worst != -2) { most = off; worst = i; }
        }
        if (worst >= 0) { Lift(worst); }
    }

    // Every cut is a step: one foot drives forward and lands as the blade arrives, the other holds the ground.
    void CutFeet(float dt, V face)
    {
        float w = Windup(cut); float land = w + Active(cut) * 0.55f; int i = stepFoot; int o = 1 - i; V side = Turn(Vec(1.0f, 0.0f, 0.0f), yaw); V here = Vec(x, 0.0f, z);
        float reach = cut == STRIKE3 ? 0.50f : cut == THRUST ? 0.52f : 0.36f;
        if (t < land && t > w * 0.2f)
        {
            if (feet[i].planted) { Lift(i); }
            float left = land - t; feet[i].s = feet[i].s + (1.0f - feet[i].s) * M.Min(1.0f, dt / M.Max(dt, left));
            V to = Add(here, Add(Mul(face, reach + Dot(Vec(vx, 0.0f, vz), face) * left), Mul(side, Side(i) * 0.13f)));
            Swing(i, to, cut == STRIKE3 ? 0.20f : 0.10f, 16.0f);
        }
        if (t >= land && !feet[i].planted) { Plant(i, true); }
        if (feet[i].planted) { feet[i].down = Chase(feet[i].down, 0.0f, 40.0f); }

        V back = Add(here, Add(Mul(face, -0.34f), Mul(side, Side(o) * 0.16f)));
        if (feet[o].planted)
        {
            float away = Dot(Sub(here, feet[o].at), face);
            feet[o].down = Chase(feet[o].down, Smooth((away - 0.08f) / 0.5f) * 58.0f, 30.0f);
            if (feet[i].planted && t > land && Len(Sub(here, feet[o].at)) > 0.66f) { Lift(o); }
        }
        else { feet[o].s = feet[o].s + dt / 0.14f; Swing(o, back, 0.05f, 25.0f); if (feet[o].s >= 1.0f) { Plant(o, false); } }
    }

    // In the air and in a dash the feet travel with the body
    void FreeFeet(float dt)
    {
        for (int i = 0; i < 2; i++)
        {
            float f = -0.12f; float u = 0.13f; float down = 40.0f;                                  // rising: right leg trails
            if (i == 1) { f = 0.24f; u = 0.40f; down = 15.0f; }                                     // left knee tucks
            if (vy < 0.0f) { float k = Smooth(-vy / 7.0f); f = f + ((i == 1 ? 0.20f : -0.10f) - f) * k; u = u + ((i == 1 ? 0.12f : 0.02f) - u) * k; down = down + (8.0f - down) * k; }
            if (super && vy > 4.0f) { f = i == 1 ? 0.10f : -0.16f; u = i == 1 ? 0.30f : -0.02f; down = i == 1 ? 40.0f : 68.0f; }                       // legs stream behind on the way up
            if (state == DASH) { f = i == 1 ? 0.46f : -0.50f; u = i == 1 ? 0.0f : 0.10f; down = i == 1 ? -4.0f : 60.0f; }
            V want = Add(Vec(x, y, z), Turn(Vec(Side(i) * 0.12f, u, f), yaw));
            V at = Add(feet[i].at, Vec(x - prevX, y - prevY, z - prevZ)); feet[i].at = Mid(at, want, 1.0f - M.Exp(-20.0f * dt));
            if (feet[i].at.y < 0.0f) { feet[i].at.y = 0.0f; }
            feet[i].down = Chase(feet[i].down, down, 18.0f); feet[i].yaw = TurnTo(feet[i].yaw, yaw, 1500.0f * dt); feet[i].planted = false;
        }
    }

    void Lift(int i) { feet[i].planted = false; feet[i].s = 0.0f; feet[i].from = feet[i].at; }
    void Plant(int i, bool heard) { if (feet[i].at.y > 0.07f) { return; } feet[i].planted = true; feet[i].s = 1.0f; feet[i].at.y = 0.0f; if (heard) { events = events | EV_STEP; } }

    void Swing(int i, V to, float high, float toes)
    {
        float s = Clamp(feet[i].s, 0.0f, 1.0f); V at = Mid(feet[i].from, to, Smooth(s));
        float up = M.Sin(Pi * s * (1.35f - 0.35f * s)); // rises quickly behind, comes down gently in front
        at.y = feet[i].from.y * (1.0f - Smooth(s)) + high * up;
        V body = Add(feet[i].at, Vec(x - prevX, 0.0f, z - prevZ)); // no foot swings faster than a leg can throw it
        feet[i].at = Within(body, at, 0.13f); feet[i].down = Chase(feet[i].down, toes * (1.0f - s) * (1.0f - s) * 1.3f - 11.0f * s, 32.0f);
        feet[i].yaw = TurnTo(feet[i].yaw, yaw, 1400.0f * TICK);
    }

    // ---- Poses ----
    public void Enter(int s) { state = s; t = 0.0f; poseFrom = pose; }

    // by, bp = blade direction in degrees: by turns it right, bp raises it
    static Pose Hold(float hx, float hy, float hz, float by, float bp, float lean, float twist, V edge)
    {
        Pose p = new Pose(); float a = Rad(by); float b = Rad(bp);
        p.hand = Vec(hx, hy, hz); p.blade = Vec(M.Sin(a) * M.Cos(b), M.Sin(b), M.Cos(a) * M.Cos(b)); p.edge = edge; p.lean = lean; p.twist = twist; p.squash = 1.0f; return p;
    }
    static Pose IdlePose() { return Hold(0.27f, 1.00f, 0.40f, -14.0f, 42.0f, 3.0f, 12.0f, Vec(0.0f, -1.0f, 0.3f)); }
    static Pose RunPose() { return Hold(0.44f, 0.90f, -0.16f, 158.0f, -10.0f, 11.0f, 8.0f, Vec(0.2f, -1.0f, 0.0f)); }
    static Pose ChargePose() { return Hold(0.40f, 0.78f, -0.22f, 165.0f, 4.0f, 26.0f, 22.0f, Vec(0.2f, -1.0f, 0.0f)); }  // coiled, sword behind
    static Pose SoarPose() { return Hold(0.34f, 0.74f, -0.20f, 172.0f, -48.0f, -7.0f, 6.0f, Vec(0.0f, -0.4f, -1.0f)); }   // rising, chest open, sword trailing
    static Pose DivePose() { return Hold(0.46f, 1.12f, -0.12f, 140.0f, 34.0f, 20.0f, 10.0f, Vec(0.2f, -1.0f, 0.0f)); }    // coming down, sword high
    static Pose GuardPose() { return Hold(-0.26f, 1.18f, 0.46f, 68.0f, 28.0f, -2.0f, -14.0f, Vec(0.1f, 0.0f, 1.0f)); }

    static V Cross(V a, V b) { return Vec(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x); }
    static V Spin(V p, V axis, float rad) { float c = M.Cos(rad); return Add(Add(Mul(p, c), Mul(Cross(axis, p), M.Sin(rad))), Mul(axis, Dot(axis, p) * (1.0f - c))); }

    // Turns from one direction to another at an even pace. Near-opposites go over the top, never through the body.
    static V Toward(V a, V b, float k)
    {
        a = Norm(a); b = Norm(b); if (k <= 0.0f) { return a; } if (k >= 1.0f) { return b; }
        V n = Cross(a, b); float sin = Len(n); float angle = M.Atan2(sin, Dot(a, b)); if (angle < 0.002f) { return Norm(Mid(a, b, k)); }
        if (sin > 0.0001f) { n = Mul(n, 1.0f / sin); }
        float opposed = Smooth((angle - 2.2f) / 0.8f);
        if (opposed > 0.0f) { V over = Cross(a, Vec(0.25f, 0.8f, 0.5f)); if (Len(over) > 0.05f) { n = Norm(Mid(n, Norm(over), opposed)); } }
        V end = Spin(a, n, angle); return Norm(Add(Spin(a, n, angle * k), Mul(Sub(b, end), k)));
    }
    static Pose Mix(Pose a, Pose b, float k)
    {
        Pose p = new Pose(); p.hand = Mid(a.hand, b.hand, k);
        float r = M.Sqrt(p.hand.x * p.hand.x + p.hand.z * p.hand.z); // keep the hands outside the chest
        if (r < 0.30f && r > 0.001f && p.hand.y < 1.5f) { p.hand.z = p.hand.z + (0.30f - r); }
        p.blade = Toward(a.blade, b.blade, k); p.edge = Toward(a.edge, b.edge, k);
        p.lean = a.lean + (b.lean - a.lean) * k; p.twist = a.twist + (b.twist - a.twist) * k; p.squash = a.squash + (b.squash - a.squash) * k; return p;
    }

    // ---- Cuts ----
    // A blade has weight: it starts slow, whips through the middle and is still moving when it leaves.
    static float Whip(float u) { u = Clamp(u, 0.0f, 1.0f); float c = u * u * u; float q = u * u; return (c - 2.0f * q + u) * 0.25f + 3.0f * q - 2.0f * c + (c - q) * 0.55f; }

    // How far through its path the blade is, u seconds after the cut turns dangerous. 1 = the end; a little more is follow-through.
    public float BladePath(float u)
    {
        float a = Active(cut); if (u <= a) { return Whip(u / a); }
        float extra = cut == THRUST ? 0.04f : cut == OVERHEAD ? 0.05f : 0.15f;
        return 1.0f + extra * (1.0f - M.Exp(-(u - a) * 0.55f / a / extra));
    }

    // The angle of a sideways cut along its path. 0 = straight ahead, positive = to his right.
    public float Sweep(float p)
    {
        if (cut == STRIKE1) { return 118.0f - 222.0f * p; }                        // high right to low left
        if (cut == STRIKE2) { return -112.0f + 216.0f * p; }                       // back across, rising
        if (cut == TO_LEFT) { return 120.0f - 240.0f * p; }
        return -120.0f + 240.0f * p;
    }

    // Where the sword and body are during a cut. p: 0 = drawn back, 1 = fully through.
    public Pose CutPose(int k, float p)
    {
        float early = Clamp(p + 0.7f * p * (1.0f - p), 0.0f, 1.2f); // hips and shoulders lead, the blade follows
        if (k == OVERHEAD) { return Swept(150.0f - 185.0f * p, 90.0f, -1.0f, 0.50f, Vec(0.04f, 1.32f, 0.08f), -9.0f + 32.0f * early, 10.0f - 16.0f * early); }
        if (k == STRIKE3) { return Swept(152.0f - 194.0f * p, 66.0f, -1.0f, 0.52f, Vec(0.04f, 1.30f - 0.12f * p, 0.08f), -11.0f + 38.0f * early, 34.0f - 62.0f * early); }
        if (k == THRUST)
        {
            float tip = Rad(cutPitch); float push = -0.28f + 1.02f * p; Pose q = Hold(0.32f - 0.24f * p, 1.14f + 0.08f * p + M.Sin(tip) * push, M.Cos(tip) * push, 0.0f, cutPitch, -4.0f + 22.0f * early, 38.0f - 62.0f * early, Vec(0.0f, -1.0f, 0.0f));
            return q;
        }
        float a = Sweep(p); float way = k == STRIKE1 || k == TO_LEFT ? -1.0f : 1.0f; float body = Sweep(early) * 0.40f;
        if (k == STRIKE1) { return Swept(a, 33.0f, way, 0.53f, Vec(0.0f, 1.17f, 0.06f), 1.0f + 13.0f * early, body); }
        if (k == STRIKE2) { return Swept(a, 17.0f, way, 0.53f, Vec(0.0f, 1.12f + 0.06f * p, 0.06f), 11.0f - 8.0f * early, body); }
        return Swept(a, 0.0f, way, 0.53f, Vec(0.0f, 1.16f, 0.06f), 4.0f + 6.0f * p, body);
    }

    // A blade on a tilted circle around the chest. tilt: 0 = flat, 90 = straight up and down.
    static Pose Swept(float angle, float tilt, float way, float radius, V centre, float lean, float twist)
    {
        float a = Rad(angle); Pose p = new Pose(); p.squash = 1.0f; p.lean = lean; p.twist = twist;
        p.blade = RollBy(Vec(M.Sin(a), 0.0f, M.Cos(a)), tilt); p.edge = Mul(RollBy(Vec(M.Cos(a), 0.0f, -M.Sin(a)), tilt), way);
        V reach = Mul(p.blade, radius); reach.y = reach.y * 0.72f; p.hand = Add(centre, reach); return p;
    }

    void StepPose(float dt)
    {
        if (state == CUT)
        {
            float w = Windup(cut); float a = Active(cut); float r = Recovery(cut);
            if (t < w) { float u = t / w; float q = u + u * u - u * u * u; pose = Mix(poseFrom, CutPose(cut, 0.0f), q); return; } // off at once, settling as it loads
            float e = Smooth(((t - w - a) / r - 0.30f) / 0.70f);
            pose = Mix(CutPose(cut, BladePath(t - w)), IdlePose(), e);
            return;
        }
        Pose goal = IdlePose(); float speed = M.Sqrt(vx * vx + vz * vz); float rate = 13.0f;
        if (state == DASH) { goal = RunPose(); goal.lean = 26.0f; goal.squash = 0.86f; rate = 34.0f; }
        else if (state == KO) { goal = Hold(0.44f, 0.86f, 0.04f, 84.0f, -34.0f, -6.0f, 0.0f, Vec(0.0f, 0.0f, 1.0f)); rate = 9.0f; } // the sword falls to his side
        else if (Rebounding())
        {
            // The blade springs back along its own path, past where it started, shivers, and comes down slowly
            float all = parried ? 0.42f : 0.36f; float u = Clamp(t / (stunFor * all), 0.0f, 1.0f); float out_ = 1.0f - (1.0f - u) * (1.0f - u) * (1.0f - u); float over = parried ? 0.30f : 0.10f;
            Pose back = CutPose(cut, bounceP - (bounceP + over) * out_); float fade = M.Exp(-t * 9.0f); float hum = M.Sin(t * 82.0f) * fade;
            back.lean = back.lean - (parried ? 34.0f : 20.0f) * out_; back.twist = back.twist + hum * 7.0f; back.hand.y = back.hand.y + (parried ? 0.16f : 0.07f) * out_ + hum * 0.02f; back.blade = Norm(Add(back.blade, Vec(hum * 0.10f, hum * 0.14f, 0.0f)));
            pose = Mix(back, IdlePose(), Smooth((t / stunFor - 0.62f) / 0.38f)); if (t < 0.03f) { pose = Mix(poseFrom, pose, t / 0.03f); } return;
        }
        else if (state == STUN)
        {
            // Thrown toward the side the blow came from, hardest at first
            float hard = (hurtHeavy ? 1.0f : 0.72f) * (1.0f - 0.45f * Clamp(t / M.Max(0.05f, stunFor), 0.0f, 1.0f)); goal = Hold(0.40f + 0.10f * hurtSide, 0.96f, 0.18f, 40.0f + 30.0f * hurtSide, -28.0f, -38.0f * hard, -46.0f * hurtSide * hard, Vec(0.0f, -1.0f, 0.2f)); goal.squash = 1.0f - 0.07f * hard; rate = 38.0f;
        }
        else if (charging) { goal = Mix(GuardPose(), ChargePose(), Smooth(charge * 2.5f)); rate = 26.0f; }
        else if (blocking) { goal = GuardPose(); rate = 45.0f; if (stopT < 0.30f) { float give = (stopHeavy ? 1.0f : 0.65f) * M.Exp(-stopT * 11.0f); goal.hand.z = goal.hand.z - 0.20f * give; goal.hand.y = goal.hand.y + 0.06f * give; goal.lean = goal.lean - 22.0f * give; goal.twist = goal.twist - 16.0f * give; rate = 60.0f; } } // the blow drives his guard back
        else if (super) { goal = Mix(DivePose(), SoarPose(), Smooth((vy + 9.0f) / 16.0f)); rate = vy > 10.0f ? 24.0f : 8.0f; }
        else { goal = Mix(goal, RunPose(), Smooth(speed / run_speed)); }
        if (slamT < 0.40f && y <= 0.0f && state == MOVE) { goal.lean = 24.0f; goal.squash = 1.0f - 0.10f * slam; rate = 40.0f; }
        if (y > 0.0f && state == MOVE) { goal.squash = 1.0f + Clamp(vy * 0.012f, -0.04f, 0.10f); }
        if (landT < 0.10f) { goal.squash = 0.80f; rate = 32.0f; }
        pose = Mix(pose, goal, 1.0f - M.Exp(-rate * dt));
    }

    // ---- The figure: where every piece of the body is for the drawn frame ----
    V figAt; float figFace, figDrop, figBob, figSway, figLean, figRoll, figLow;

    V Clear(V hand, V blade)
    {
        float lowest = Clamp((0.05f - hand.y) / 1.32f, -0.98f, 0.9f); if (blade.y >= lowest) { return blade; }
        float flat = M.Sqrt(blade.x * blade.x + blade.z * blade.z); if (flat < 0.02f) { return blade; }
        float k = M.Sqrt(1.0f - lowest * lowest) / flat; return Vec(blade.x * k, lowest, blade.z * k);
    }

    // A point on the upper body. It bends at the hips, so the feet stay under him.
    V Upper(V local, float lean, float squash)
    {
        float high = 0.95f - figDrop; local.y = (local.y - figDrop * 0.6f - high) * squash;
        if (figRoll != 0.0f) { local = RollBy(local, -figRoll); }
        return Add(Hips(lean, squash), Turn(Tip(local, lean + figLean), figFace));
    }
    V Hips(float lean, float squash)
    {
        float high = (0.95f - figDrop) * squash + figBob - figLow; float r = Rad((lean + figLean) * 0.4f);
        return Add(figAt, Turn(Vec(figSway + high * M.Sin(Rad(figRoll * 0.4f)), high * M.Cos(r), high * M.Sin(r)), figFace));
    }

    void BuildFigure(float dt)
    {
        V up = Vec(0.0f, 1.0f, 0.0f); Pose p = Mix(prevPose, pose, alpha); Body b = Between(bodyWas, body, alpha);
        figAt = Vec(prevX + (x - prevX) * alpha, prevY + (y - prevY) * alpha, prevZ + (z - prevZ) * alpha);
        figFace = prevYaw + Wrap(yaw - prevYaw) * alpha; drawYaw = figFace;
        figDrop = b.drop; figBob = b.bob; figSway = b.sway; figLean = b.lean; figRoll = b.roll; figLow = b.low;
        V ahead = Turn(Vec(0.0f, 0.0f, 1.0f), figFace); V right = Turn(Vec(1.0f, 0.0f, 0.0f), figFace);

        V hipR = Turn(right, b.hipTurn); V[] ankle = { default, default }; V[] toe = { default, default }; V[] sole = { default, default };
        for (int i = 0; i < 2; i++) { PlaceFoot(b, i, out ankle[i], out toe[i], out sole[i]); }
        V hip = Hips(p.lean, p.squash); V neck = Upper(Vec(0.0f, 1.45f - figDrop * 0.4f, 0.0f), p.lean, p.squash);
        float chest = p.twist + b.chestTurn; V chestF = Turn(ahead, chest); V chestR = Turn(right, chest);
        bones[B_TORSO] = Piece(hip, neck, chestF, 0.36f);
        V headLow = Add(neck, Mul(up, 0.05f)); bones[B_HEAD] = Piece(headLow, Add(headLow, Add(Mul(up, 0.29f), Mul(ahead, 0.03f))), Turn(ahead, chest * 0.18f), 0.25f);

        // Sword
        V hand = Upper(Add(p.hand, Vec(0.0f, 0.02f * b.arms * b.go, -0.13f * b.arms * b.go)), p.lean, p.squash);
        V blade = Turn(p.blade, figFace); V edge = Turn(p.edge, figFace);
        V rs = Add(neck, Add(Mul(chestR, 0.23f), Mul(up, -0.06f))); V ls = Add(neck, Add(Mul(chestR, -0.23f), Mul(up, -0.06f)));
        hand = Within(rs, hand, 0.645f); blade = Clear(hand, blade);
        bones[B_BLADE] = Piece(Add(hand, Mul(blade, 0.16f)), Add(hand, Mul(blade, 1.28f)), edge, 0.022f);

        // Arms: right hand leads, left joins the grip except when running or reaching
        V hang = Add(Mul(up, -1.0f), Mul(ahead, -0.35f)); V re = Bend(rs, hand, 0.33f, 0.32f, Add(hang, Mul(right, 0.6f)));
        V free = Upper(Vec(-0.33f + 0.10f * Clamp(b.arms, 0.0f, 1.0f) * b.go, 0.98f + (0.10f + 0.12f * b.arms) * b.go, 0.06f + 0.34f * b.arms * b.go), p.lean, p.squash);
        V lt = Mid(Sub(hand, Mul(blade, 0.13f)), free, OneHand(b.go)); V lh = Within(ls, lt, 0.645f); V le = Bend(ls, lh, 0.33f, 0.32f, Add(hang, Mul(right, -0.6f)));
        bones[B_ARMS] = Piece(rs, re, ahead, 0.13f); bones[B_ARMS + 1] = Piece(re, hand, ahead, 0.10f);
        bones[B_ARMS + 2] = Piece(ls, le, ahead, 0.13f); bones[B_ARMS + 3] = Piece(le, lh, ahead, 0.10f);

        for (int i = 0; i < 2; i++)
        {
            V top = Add(hip, Mul(hipR, Side(i) * 0.10f)); V foot = Within(top, ankle[i], 0.878f); V along = Turn(ahead, Wrap((i == 0 ? b.yawR : b.yawL) - figFace) * 0.5f + Side(i) * 9.0f);
            V knee = Bend(top, foot, Thigh, Shin, along); int n = B_LEGS + i * 3;
            bones[n] = Piece(top, knee, along, 0.17f); bones[n + 1] = Piece(knee, foot, along, 0.13f);
            V heel = Sub(foot, Add(Mul(toe[i], 0.08f), Mul(sole[i], 0.04f))); bones[n + 2] = Piece(heel, Add(heel, Mul(toe[i], 0.25f)), sole[i], 0.12f);
        }

        if (fallen) { LayDown(Smooth(fallT / 0.5f)); }

        // Sandbag on its rope
        V bag = Vec(prevBagX + (bagX - prevBagX) * alpha, 1.15f, prevBagZ + (bagZ - prevBagZ) * alpha); V hook = Vec(0.0f, 6.5f, 0.0f); V rope = Norm(Sub(hook, bag));
        float fat = 0.74f * (1.0f + bagSquash * 0.35f); float half = 0.72f * (1.0f - bagSquash * 0.25f);
        bones[B_BAG] = Piece(Sub(bag, Mul(rope, half)), Add(bag, Mul(rope, half)), Vec(0.0f, 0.0f, 1.0f), fat);
        bones[B_ROPE] = Piece(Add(bag, Mul(rope, half)), hook, Vec(0.0f, 0.0f, 1.0f), 0.05f);
    }

    // How much the left hand lets go. Blended, so it never snaps on or off the grip.
    float oneHand = 0.0f, oneHandWas = 0.0f;
    float OneHand(float go) { return Smooth(M.Max(oneHandWas + (oneHand - oneHandWas) * alpha, go * 1.6f)); }
    void StepHands()
    {
        oneHandWas = oneHand; float want = 0.0f; if (state == DASH || y > 0.05f || fallen) { want = 1.0f; }
        if (state == CUT && cut == THRUST) { want = 1.0f; }
        oneHand = Chase(oneHand, want, 22.0f);
    }

    static Body Between(Body a, Body b, float k)
    {
        Body o = b; o.footR = Mid(a.footR, b.footR, k); o.footL = Mid(a.footL, b.footL, k); o.yawR = a.yawR + Wrap(b.yawR - a.yawR) * k; o.yawL = a.yawL + Wrap(b.yawL - a.yawL) * k;
        o.downR = a.downR + (b.downR - a.downR) * k; o.downL = a.downL + (b.downL - a.downL) * k; o.drop = a.drop + (b.drop - a.drop) * k; o.bob = a.bob + (b.bob - a.bob) * k; o.sway = a.sway + (b.sway - a.sway) * k;
        o.lean = a.lean + (b.lean - a.lean) * k; o.roll = a.roll + (b.roll - a.roll) * k; o.hipTurn = a.hipTurn + (b.hipTurn - a.hipTurn) * k; o.chestTurn = a.chestTurn + (b.chestTurn - a.chestTurn) * k; o.arms = a.arms + (b.arms - a.arms) * k; o.go = a.go + (b.go - a.go) * k; o.low = a.low + (b.low - a.low) * k;
        return o;
    }

    // How far through the dangerous part of the cut the drawn frame is. 0 = blade starts moving, 1 = fully through.
    public float CutProgress() { return (t - TICK * (1.0f - alpha) - Windup(cut)) / Active(cut); }

    // Where a point on the blade is at any moment of the current cut. along = metres from the hand toward the tip.
    public V CutPoint(float p, float along)
    {
        Pose q = CutPose(cut, p); V hand = Upper(q.hand, q.lean, q.squash); return Add(hand, Mul(Clear(hand, Turn(q.blade, drawYaw)), along));
    }

    // ---- Geometry ----
    public static V Vec(float x, float y, float z) { V v = new V(); v.x = x; v.y = y; v.z = z; return v; }
    public static V Add(V a, V b) { return Vec(a.x + b.x, a.y + b.y, a.z + b.z); }
    public static V Sub(V a, V b) { return Vec(a.x - b.x, a.y - b.y, a.z - b.z); }
    public static V Mul(V a, float k) { return Vec(a.x * k, a.y * k, a.z * k); }
    public static V Mid(V a, V b, float k) { return Add(a, Mul(Sub(b, a), k)); }
    public static float Len(V a) { return M.Sqrt(a.x * a.x + a.y * a.y + a.z * a.z); }
    public static V Norm(V a) { float l = Len(a); if (l < 0.0001f) { return Vec(0.0f, 1.0f, 0.0f); } return Mul(a, 1.0f / l); }
    public static float Dot(V a, V b) { return a.x * b.x + a.y * b.y + a.z * b.z; }
    // Around the up axis, clockwise seen from above
    public static V Turn(V p, float deg) { float r = Rad(deg); return Vec(p.x * M.Cos(r) + p.z * M.Sin(r), p.y, -p.x * M.Sin(r) + p.z * M.Cos(r)); }
    // Tips a point forward
    public static V Tip(V p, float deg) { float r = Rad(deg); return Vec(p.x, p.y * M.Cos(r) - p.z * M.Sin(r), p.y * M.Sin(r) + p.z * M.Cos(r)); }
    // Tilts a point around the forward axis: right goes toward up
    public static V RollBy(V p, float deg) { float r = Rad(deg); return Vec(p.x * M.Cos(r) - p.y * M.Sin(r), p.x * M.Sin(r) + p.y * M.Cos(r), p.z); }
    static V Within(V from, V to, float most) { V d = Sub(to, from); float l = Len(d); if (l <= most) { return to; } return Add(from, Mul(d, most / l)); }
    static Bone Piece(V a, V b, V up, float w) { Bone o = new Bone(); o.a = a; o.b = b; o.up = up; o.w = w; return o; }

    // Elbow or knee: the bend between two points, leaning toward hint
    static V Bend(V a, V b, float upper, float lower, V hint)
    {
        V d = Sub(b, a); float l = M.Max(0.05f, M.Min(Len(d), upper + lower - 0.001f)); V n = Norm(d);
        float along = (upper * upper - lower * lower + l * l) / (2.0f * l); float off = M.Sqrt(M.Max(0.0f, upper * upper - along * along));
        return Add(a, Add(Mul(n, along), Mul(Norm(Sub(hint, Mul(n, Dot(hint, n)))), off)));
    }
}
}
