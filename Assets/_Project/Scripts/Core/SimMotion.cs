// How the swordsman's body moves: footsteps, weight, and the shape of every cut.
// Everything here is for show. It reads the fight and never changes it, so motion can be polished without changing the rules.
namespace SwordAndSpirit.Core
{
public struct Pose
{
    public V hand; public float turn; public float pitch; public float roll; // sword hand, where the blade points, and which way its edge faces. See KeyPart
    public V left; public float grip;                                       // left hand: 1 = on the sword, 0 = free, at left
    public float lean; public float twist; public float hips; public float drop; // body, degrees and metres
    public float squash;                                                    // 1 = normal height
    public float elbowR; public float elbowL;
    public float wide; public float split; public float feetSide; public float feetAhead; public float toes; public float knees;
    public float swing; public float tip; public float cant; public float bend; public float stringBack; public float onString; public float arrow; public float slide; public float apart; // the bow and the spear. See KeyPart
    // legs, on top of the footwork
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
    public float drop; public float bob; public float sway; public float lean; public float roll; public float hipTurn; public float chestTurn; public float low;
}

public partial class Sim
{
    const float Pi = 3.14159265f;
    const float Thigh = 0.44f, Shin = 0.44f, Ankle = 0.09f, Ball = 0.13f;

    // Pieces of the figure, by position in bones[]
    public const int B_TORSO = 0; public const int B_HEAD = 1; public const int B_BLADE = 2; public const int B_ARMS = 3; public const int B_LEGS = 7;
    public const int B_FISTS = 13; public const int B_BAG = 15; public const int B_ROPE = 16; public const int BONES = 17;
    public Bone[] bones = new Bone[BONES];
    public float drawYaw = 0.0f;

    // ---- Stances ---- what the feet do in a cut: step in, stay planted, or step back. The movement keys choose.
    public const int ATTACK = 0; public const int NEUTRAL = 1; public const int RETREAT = 2;
    public int stance = NEUTRAL; public int footing = ATTACK; // footing = the stance the current cut started in

    // ---- Footsteps ----
    public Foot[] feet = new Foot[2]; // 0 = right, 1 = left
    public float gait = 0.0f;         // 0..1 over one step of each foot. A foot lands when its own count wraps to 0
    Body body = new Body(), bodyWas = new Body();
    int footMode = 0; bool walking = false; bool loose = false; int stepFoot = -1; float calmX = 0.0f; float calmZ = 0.0f; float breath = 0.0f;

    void StartMotion()
    {
        pose = Hold(IDLE, 0.0f); prevPose = pose; lastPose = pose; source = -1; fadeFor = 0.0f; stride = 0.0f; grown = 0.0f;
        for (int i = 0; i < 2; i++) { feet[i].at = Rest(i, 0.0f); feet[i].yaw = yaw; feet[i].planted = true; feet[i].s = 1.0f; }
        body.drop = 0.05f; Gather(); bodyWas = body;
    }

    static float Side(int i) { return i == 0 ? 1.0f : -1.0f; }
    static float Smooth(float v) { v = Clamp(v, 0.0f, 1.0f); return v * v * (3.0f - 2.0f * v); }
    static float Frac(float v) { return v - System.MathF.Floor(v); }
    float Chase(float from, float to, float rate) { return from + (to - from) * (1.0f - M.Exp(-rate * TICK)); }

    // Standing: left foot leads, right foot back, weight between them
    V Rest(int i, float wider)
    {
        // Neutral stands wide. Retreat keeps the weight on a back foot that is further back.
        if (stance == NEUTRAL && !robot) { return Add(Vec(x, y, z), Turn(Vec(Side(i) * (0.20f + wider * 0.3f), 0.0f, -Side(i) * (0.18f + wider) + 0.07f), yaw)); }
        if (stance == RETREAT && !robot) { return Add(Vec(x, y, z), Turn(Vec(Side(i) * (0.14f + wider * 0.3f), 0.0f, -Side(i) * (0.22f + wider) + 0.02f), yaw)); }
        return Add(Vec(x, y, z), Turn(Vec(Side(i) * (0.15f + wider * 0.3f), 0.0f, -Side(i) * (0.17f + wider) + 0.06f), yaw));
    }

    // Which foot moves in this cut: the leading one in an attack, the one already further back in a retreat
    void PickStep(int kind)
    {
        stepFoot = kind == STRIKE2 || weapon == SPEAR ? 1 : 0; if (footing != RETREAT) { return; }
        V face = Turn(Vec(0.0f, 0.0f, 1.0f), faceTo); stepFoot = Dot(Sub(feet[0].at, feet[1].at), face) < 0.0f ? 0 : 1;
    }

    void StepMotion(float dt)
    {
        bodyWas = body;
        float speed = M.Sqrt(vx * vx + vz * vz); V way = Turn(Vec(0.0f, 0.0f, 1.0f), yaw); V face = way;
        if (speed > 0.2f) { way = Vec(vx / speed, 0.0f, vz / speed); }
        float go = Clamp(speed / run_speed, 0.0f, 1.0f); bool grounded = Grounded(); if (grounded) { for (int i = 0; i < 2; i++) { if (feet[i].planted) { feet[i].at.y = y; } } }
        float sprint = Smooth((speed - 2.2f) / 3.0f);

        // Faster means longer steps, and less of each step spent on the ground
        float length = (1.25f + 0.27f * speed) * step_length; if (blocking) { length = length * 0.72f; }
        float duty = Clamp(0.80f / length, 0.24f, 0.62f);

        if (!grounded || state == DASH) { FreeFeet(dt); walking = false; loose = true; }
        else
        {
            if (loose) { loose = false; for (int i = 0; i < 2; i++) { feet[i].from = feet[i].at; feet[i].s = 0.0f; feet[i].planted = false; } gait = 0.88f; if (landT < 0.02f) { gait = 0.95f; } if (!(smashing && state == CUT)) { source = -1; } } // the arms blend across the new count too
            bool walk = (state == MOVE || state == SLIP) && speed > 0.6f; int mode = walk ? 1 : state == CUT ? 1 + cut : 0;
            if (mode != footMode || (state == CUT && t < TICK * 1.5f)) { footMode = mode; for (int i = 0; i < 2; i++) { if (!feet[i].planted) { feet[i].from = feet[i].at; feet[i].s = 0.0f; } } }
            if (state == CUT) { if (footing == NEUTRAL) { PlantedFeet(dt); } else if (footing == RETREAT) { RetreatFeet(dt, face); } else { CutFeet(dt, face); } walking = false; }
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
        breath = breath + dt; StepBowPose(dt); StepSpin(dt);
        body.bob = Chase(body.bob, bob + 0.006f * M.Sin(breath * 1.9f), 30.0f);
        body.sway = Chase(body.sway, M.Cos(beat) * (0.030f - 0.012f * sprint) * move, 25.0f);
        body.hipTurn = Chase(body.hipTurn, -M.Cos(beat + 0.5f) * 9.0f * move * go, 25.0f);
        body.chestTurn = Chase(body.chestTurn, M.Cos(beat + 0.3f) * (5.0f + 8.0f * sprint) * move, 25.0f);
        stride = gait;
        float drop = pose.drop;
        if (slamT < 0.45f && grounded) { drop = M.Max(drop, 0.40f * slam * (1.0f - Smooth((slamT - 0.12f) / 0.33f))); }
        body.drop = Chase(body.drop, drop, 26.0f);

        // Lean into a start or a turn, and back when braking
        calmX = Chase(calmX, vx, 8.0f); calmZ = Chase(calmZ, vz, 8.0f);
        V lag = Turn(Vec(vx - calmX, 0.0f, vz - calmZ), -yaw); float feel = state == MOVE && grounded ? 1.0f : state == SLIP ? 2.0f : 0.0f; float away = state == CUT && footing == RETREAT && grounded && t < Windup(cut) + Active(cut) + 0.08f ? -9.0f : 0.0f;
        body.lean = Chase(body.lean, Clamp(lag.z * 2.6f, -13.0f, 12.0f) * feel + away, 14.0f);
        body.roll = Chase(body.roll, Clamp(lag.x * 2.4f, -11.0f, 11.0f) * feel, state == SLIP ? 30.0f : 14.0f);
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
        return Clamp(sink, 0.0f, 0.24f + M.Min(0.22f, 0.5f * (M.Abs(pose.wide) + M.Abs(pose.split)))); // a stance widened by hand may take him lower
    }

    V[] nudge = { default, default }; float[] hop = { 0.0f, 0.0f };
    void Gather()
    {
        // The pose moves each foot from where the footwork has it, in the foot's own directions, so a foot on the ground stays put while he turns.
        // A foot that has to travel lifts a little on the way instead of sliding.
        for (int i = 0; i < 2; i++)
        {
            V to = Vec(Side(i) * pose.wide * 0.5f + pose.feetSide, 0.0f, -Side(i) * pose.split * 0.5f + pose.feetAhead); float moved = Len(Sub(to, nudge[i])) / TICK; nudge[i] = to;
            hop[i] = Chase(hop[i], feet[i].planted && moved > 0.4f ? M.Min(0.05f, moved * 0.025f) : 0.0f, 26.0f); V at = Add(feet[i].at, Turn(to, feet[i].yaw)); at.y = at.y + hop[i]; if (i == 0) { body.footR = at; } else { body.footL = at; }
        }
        body.yawR = feet[0].yaw + pose.toes; body.yawL = feet[1].yaw - pose.toes; body.downR = feet[0].down; body.downL = feet[1].down;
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
                source = -1;
            }
        }
        float on = speed * dt / length; gait = Frac(gait + on);
        V here = Vec(x, under, z); V side = Turn(Vec(1.0f, 0.0f, 0.0f), yaw); float lead = duty * length * 0.42f + 0.04f * go;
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
        float w = Windup(cut); float land = w + Active(cut) * 0.55f; int i = stepFoot; int o = 1 - i; V side = Turn(Vec(1.0f, 0.0f, 0.0f), yaw); V here = Vec(x, under, z);
        float reach = cut == STRIKE3 || cut == OVERHEAD ? 0.52f : cut == THRUST ? 0.56f : 0.44f;
        if (t < land && t > w * 0.2f)
        {
            if (feet[i].planted) { Lift(i); }
            float left = land - t; feet[i].s = feet[i].s + (1.0f - feet[i].s) * M.Min(1.0f, dt / M.Max(dt, left));
            V to = Add(here, Add(Mul(face, reach + Dot(Vec(vx, 0.0f, vz), face) * left), Mul(side, Side(i) * 0.13f)));
            Swing(i, to, cut == STRIKE3 ? 0.20f : 0.10f, 16.0f);
        }
        if (t >= land && !feet[i].planted) { Plant(i, true); }
        if (feet[i].planted) { feet[i].down = Chase(feet[i].down, 0.0f, 40.0f); }
        if (feet[i].planted && t >= land)
        {
            // A long lunge carries him past his own step, so the front foot skids along under him
            float ahead = Dot(Sub(feet[i].at, here), face); float least = cut == THRUST ? 0.46f : cut == STRIKE3 || cut == OVERHEAD ? 0.30f : 0.16f; if (ahead < least) { feet[i].at = Add(feet[i].at, Mul(face, least - ahead)); }
        }

        V back = Add(here, Add(Mul(face, cut == THRUST ? -0.46f : -0.40f), Mul(side, Side(o) * 0.16f)));
        if (feet[o].planted)
        {
            float away = Dot(Sub(here, feet[o].at), face);
            feet[o].down = Chase(feet[o].down, Smooth((away - 0.08f) / 0.5f) * 58.0f, 30.0f);
            if (feet[i].planted && t > land && Len(Sub(here, feet[o].at)) > 0.66f) { Lift(o); }
        }
        else { feet[o].s = feet[o].s + dt / 0.14f; Swing(o, back, 0.05f, 25.0f); if (feet[o].s >= 1.0f) { Plant(o, false); } }
    }

    // Neutral stance: both feet hold the ground and the hips do the work. Coming out of a run he catches himself first.
    void PlantedFeet(float dt)
    {
        float speed = M.Sqrt(vx * vx + vz * vz); float coast = speed / (2.0f * stance_stop);
        for (int i = 0; i < 2; i++)
        {
            V rest = Add(Rest(i, 0.02f), Vec(vx * coast, 0.0f, vz * coast));
            if (feet[i].planted && speed > 0.5f && feet[1 - i].planted && Len(Sub(rest, feet[i].at)) > 0.30f) { Lift(i); }
            if (feet[i].planted) { feet[i].down = Chase(feet[i].down, i == 0 ? 20.0f : 0.0f, 22.0f); feet[i].yaw = TurnTo(feet[i].yaw, yaw + (i == 0 ? 14.0f : 0.0f), 200.0f * dt); continue; } // the back heel turns out
            feet[i].s = feet[i].s + dt / 0.10f; Swing(i, rest, 0.05f, 12.0f); if (feet[i].s >= 1.0f) { Plant(i, speed > 1.0f); }
        }
    }

    // Retreat stance: the back foot reaches behind him as the blade comes through, then the front foot follows
    void RetreatFeet(float dt, V face)
    {
        float w = Windup(cut); float land = w + Active(cut) * 0.55f; int i = stepFoot; int o = 1 - i; V side = Turn(Vec(1.0f, 0.0f, 0.0f), yaw); V here = Vec(x, under, z);
        if (t < land && t > w * 0.2f)
        {
            if (feet[i].planted) { Lift(i); }
            float left = land - t; feet[i].s = feet[i].s + (1.0f - feet[i].s) * M.Min(1.0f, dt / M.Max(dt, left));
            Swing(i, Add(here, Add(Mul(face, -0.46f + Dot(Vec(vx, 0.0f, vz), face) * left), Mul(side, Side(i) * 0.15f))), 0.09f, 26.0f);
        }
        if (t >= land && !feet[i].planted) { Plant(i, true); }
        if (feet[i].planted) { feet[i].down = Chase(feet[i].down, 10.0f, 30.0f); }

        V front = Add(here, Add(Mul(face, 0.20f), Mul(side, Side(o) * 0.14f)));
        if (feet[o].planted) { feet[o].down = Chase(feet[o].down, 0.0f, 30.0f); if (t > land && feet[i].planted && Dot(Sub(feet[o].at, here), face) > 0.42f) { Lift(o); } }
        else { feet[o].s = feet[o].s + dt / 0.13f; Swing(o, front, 0.05f, 4.0f); if (feet[o].s >= 1.0f) { Plant(o, false); } }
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
            if (feet[i].at.y < under) { feet[i].at.y = under; }
            feet[i].down = Chase(feet[i].down, down, 18.0f); feet[i].yaw = TurnTo(feet[i].yaw, yaw, 1500.0f * dt); feet[i].planted = false;
        }
    }

    void Lift(int i) { feet[i].planted = false; feet[i].s = 0.0f; feet[i].from = feet[i].at; }
    void Plant(int i, bool heard) { if (feet[i].at.y > under + 0.07f) { return; } feet[i].planted = true; feet[i].s = 1.0f; feet[i].at.y = under; if (heard) { events = events | EV_STEP; } }

    void Swing(int i, V to, float high, float toes)
    {
        float s = Clamp(feet[i].s, 0.0f, 1.0f); V at = Mid(feet[i].from, to, Smooth(s));
        float up = M.Sin(Pi * s * (1.35f - 0.35f * s)); // rises quickly behind, comes down gently in front
        at.y = under + (feet[i].from.y - under) * (1.0f - Smooth(s)) + high * up;
        V body = Add(feet[i].at, Vec(x - prevX, 0.0f, z - prevZ)); // no foot swings faster than a leg can throw it
        feet[i].at = Within(body, at, 0.13f); feet[i].down = Chase(feet[i].down, toes * (1.0f - s) * (1.0f - s) * 1.3f - 11.0f * s, 32.0f);
        feet[i].yaw = TurnTo(feet[i].yaw, yaw, 1400.0f * TICK);
    }

    // ---- Poses ----
    public MoveBook moves = MoveBook.Standard();
    public const int IDLE = 0, WALK = 1, RUN = 2, DASHING = 3, GUARDING = 4, CHARGING = 5, SOARING = 6, DIVING = 7, CUTS = 8, BOW_HOLD = 13, BOW_AIM = 14; // the cuts are 8 to 12
    public const int BOW_WALK = 15, BOW_RUN = 16, BOW_DASHING = 17, BOW_CHARGING = 18, BOW_SOARING = 19, BOW_DIVING = 20;
    public const int SPEAR_HOLD = 21, SPEAR_WALK = 22, SPEAR_RUN = 23, SPEAR_DASHING = 24, SPEAR_GUARD = 25, SPEAR_CHARGING = 26, SPEAR_SOARING = 27, SPEAR_DIVING = 28, SPEAR_CUTS = 29; // the attacks are 29 to 33, in the same order as the sword's
    public static bool IsCut(int move) { return (move >= CUTS && move < BOW_HOLD) || (move >= SPEAR_CUTS && move <= FINISH_LOW) || move == HEART_STAB || move == JUMP_SMASH; }
    public const int FINISH_RIGHT = 34, FINISH_LEFT = 35, FINISH_LOW = 36, DODGE_UP = 37, DODGE_DOWN = 38, DODGE_LEFT = 39, DODGE_RIGHT = 40, BEATING = 41, WINDED = 42; // more of the sword's: the finishers, the ways out of one, and out of breath
    public const int HEART_STAB = 43, NECK_SLICE = 44, SLAIN = 45, JUMP_SMASH = 46; // the two kills, and going down after the slice
    public static bool IsShot(int move) { return (move >= DODGE_UP && move <= BEATING) || move == NECK_SLICE || move == SLAIN; } // once through, from 0 to 1
    public static readonly string[] MoveNames = { "idle", "walk", "run", "dash", "guard", "charge", "soar", "dive", "cut 1", "cut 2", "cut 3", "overhead", "thrust", "bow", "bow aim", "bow walk", "bow run", "bow dash", "bow charge", "bow soar", "bow dive",
        "spear", "spear walk", "spear run", "spear dash", "spear spin", "spear charge", "spear soar", "spear dive", "jab 1", "jab 2", "long jab", "sweep", "throw",
        "finish right", "finish left", "finish low", "dodge up", "dodge down", "dodge left", "dodge right", "parry", "winded", "heart stab", "neck slice", "slain", "jump smash" };
    // The same move with the bow or the spear in his hand
    int With(int move)
    {
        if (weapon == SPEAR) { return move <= DIVING ? SPEAR_HOLD + move : move >= CUTS && move < BOW_HOLD ? SPEAR_CUTS + move - CUTS : move; }
        if (weapon != BOW) { return move; } if (move == IDLE) { return BOW_HOLD; } if (move == WALK) { return BOW_WALK; } if (move == RUN) { return BOW_RUN; } if (move == DASHING) { return BOW_DASHING; }
        if (move == CHARGING) { return BOW_CHARGING; } if (move == SOARING) { return BOW_SOARING; } if (move == DIVING) { return BOW_DIVING; } return move;
    }
    static int MoveOf(int k) { if (k == STRIKE2 || k == TO_RIGHT) { return CUTS + 1; } if (k == STRIKE3) { return CUTS + 2; } if (k == OVERHEAD) { return CUTS + 3; } if (k == THRUST) { return CUTS + 4; } return CUTS; }
    Move Named(int i) { Move m = moves.Find(MoveNames[i]); return m != null ? m : moves.moves[0]; }

    float spent = 0.0f; float stride = 0.0f; float grown = 0.0f; // where in the arm swing he is, and how much of the run shows
    int source = -1; Pose lastPose = new Pose(); Pose gap = new Pose(); Pose drift = new Pose(); float fadeT = 0.0f; float fadeFor = 0.0f;

    public void Enter(int s) { state = s; t = 0.0f; source = -1; }

    // One key pose of a move, at a moment between its keys
    public static Pose At(Move m, float at)
    {
        Pose p = new Pose(); p.squash = 1.0f;
        p.hand = Vec(m.Value(KeyPart.SIDE, at), m.Value(KeyPart.UP, at), m.Value(KeyPart.AHEAD, at)); p.turn = m.Value(KeyPart.TURN, at); p.pitch = m.Value(KeyPart.PITCH, at); p.roll = m.Value(KeyPart.ROLL, at);
        p.left = Vec(m.Value(KeyPart.LSIDE, at), m.Value(KeyPart.LUP, at), m.Value(KeyPart.LAHEAD, at)); p.grip = m.Value(KeyPart.GRIP, at);
        p.lean = m.Value(KeyPart.LEAN, at); p.twist = m.Value(KeyPart.TWIST, at); p.hips = m.Value(KeyPart.HIPS, at); p.drop = m.Value(KeyPart.DROP, at); p.elbowR = m.Value(KeyPart.ELBOWR, at); p.elbowL = m.Value(KeyPart.ELBOWL, at);
        p.wide = m.Value(KeyPart.WIDE, at); p.split = m.Value(KeyPart.LONG, at); p.feetSide = m.Value(KeyPart.FEETSIDE, at); p.feetAhead = m.Value(KeyPart.FEETAHEAD, at); p.toes = m.Value(KeyPart.TOES, at); p.knees = m.Value(KeyPart.KNEES, at);
        p.bend = m.Value(KeyPart.BEND, at); p.stringBack = m.Value(KeyPart.STRINGBACK, at); p.onString = m.Value(KeyPart.ONSTRING, at); p.arrow = m.Value(KeyPart.ARROW, at); p.slide = m.Value(KeyPart.SLIDE, at); p.apart = m.Value(KeyPart.APART, at);
        return p;
    }
    Pose Hold(int i, float at) { return At(Named(i), at); }

    // a * ka + b * kb, number by number
    static Pose Sum(Pose a, float ka, Pose b, float kb)
    {
        Pose p = new Pose(); p.hand = Add(Mul(a.hand, ka), Mul(b.hand, kb)); p.left = Add(Mul(a.left, ka), Mul(b.left, kb)); p.turn = a.turn * ka + b.turn * kb; p.pitch = a.pitch * ka + b.pitch * kb; p.roll = a.roll * ka + b.roll * kb;
        p.grip = a.grip * ka + b.grip * kb; p.lean = a.lean * ka + b.lean * kb; p.twist = a.twist * ka + b.twist * kb; p.hips = a.hips * ka + b.hips * kb; p.drop = a.drop * ka + b.drop * kb; p.squash = a.squash * ka + b.squash * kb;
        p.wide = a.wide * ka + b.wide * kb; p.split = a.split * ka + b.split * kb; p.feetSide = a.feetSide * ka + b.feetSide * kb; p.feetAhead = a.feetAhead * ka + b.feetAhead * kb; p.toes = a.toes * ka + b.toes * kb; p.knees = a.knees * ka + b.knees * kb;
        p.swing = a.swing * ka + b.swing * kb; p.tip = a.tip * ka + b.tip * kb; p.cant = a.cant * ka + b.cant * kb; p.bend = a.bend * ka + b.bend * kb; p.stringBack = a.stringBack * ka + b.stringBack * kb; p.onString = a.onString * ka + b.onString * kb; p.arrow = a.arrow * ka + b.arrow * kb; p.slide = a.slide * ka + b.slide * kb; p.apart = a.apart * ka + b.apart * kb;
        p.elbowR = a.elbowR * ka + b.elbowR * kb; p.elbowL = a.elbowL * ka + b.elbowL * kb; return p;
    }
    static Pose Mix(Pose a, Pose b, float k) { return Sum(a, 1.0f - k, b, k); }

    static V BladeOf(Pose p) { float a = Rad(p.turn); float b = Rad(p.pitch); return Vec(M.Sin(a) * M.Cos(b), M.Sin(b), M.Cos(a) * M.Cos(b)); }
    static V EdgeOf(Pose p)
    {
        float a = Rad(p.turn); float b = Rad(p.pitch); float r = Rad(p.roll); V under = Vec(M.Sin(a) * M.Sin(b), -M.Cos(b), M.Cos(a) * M.Sin(b));
        return Add(Mul(under, M.Cos(r)), Mul(Vec(M.Cos(a), 0.0f, -M.Sin(a)), M.Sin(r)));
    }

    static V Cross(V a, V b) { return Vec(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x); }
    static V Spin(V p, V axis, float rad) { float c = M.Cos(rad); return Add(Add(Mul(p, c), Mul(Cross(axis, p), M.Sin(rad))), Mul(axis, Dot(axis, p) * (1.0f - c))); }

    // ---- Cuts ----
    // A blade has weight: it starts slow, whips through the middle and is still moving when it leaves.
    static float Whip(float u) { u = Clamp(u, 0.0f, 1.0f); float c = u * u * u; float q = u * u; return (c - 2.0f * q + u) * 0.25f + 3.0f * q - 2.0f * c + (c - q) * 0.55f; }

    // How far through its path the blade is, u seconds after the cut turns dangerous. 1 = the end of the dangerous part, 2 = back to rest.
    public float BladePath(float u)
    {
        float a = Active(cut); if (u <= a) { return Whip(u / a); }
        float r = Recovery(cut); float v = Clamp((u - a) / r, 0.0f, 1.0f); float s = M.Min(0.55f * r / a, 2.6f); // leaves the cut at the speed it arrived with
        return 1.0f + (v * v * v - 2.0f * v * v + v) * s + 3.0f * v * v - 2.0f * v * v * v;
    }

    // The angle of a sideways cut along its path. 0 = straight ahead, positive = to his right.
    public float Sweep(float p)
    {
        if (Spears(OVERHEAD)) { return 125.0f - 245.0f * p; }                      // round his feet, right to left
        if (cut == STRIKE1) { return 118.0f - 222.0f * p; }                        // high right to low left
        if (cut == STRIKE2) { return -112.0f + 216.0f * p; }                       // back across, rising
        if (cut == TO_LEFT) { return 120.0f - 240.0f * p; }
        return -120.0f + 240.0f * p;
    }

    // A cut runs on its own clock: 0 = the button, 1 = the blade turns dangerous, 2 = it stops being dangerous, 3 = back to rest.
    // Key poses sit on that clock, so changing a cut's speed in feel.txt never needs new poses.
    public float CutClock(int k, float seconds)
    {
        float w = Windup(k); if (seconds < w) { float u = seconds / w; return u + u * u - u * u * u; } // off at once, settling as it loads
        int was = cut; cut = k; float p = BladePath(seconds - w); cut = was; return 1.0f + p;
    }

    // Where the sword and body are during a cut. p: 0 = drawn back, 1 = fully through, 2 = back to rest.
    public Pose CutPose(int k, float p)
    {
        bool stab = stabbing && k == OVERHEAD; Move m = Named(stab ? HEART_STAB : smashing && k == OVERHEAD ? JUMP_SMASH : With(k == OVERHEAD && weapon == SWORD && lane != HIGH && (Rules() || posing) ? lane == LOW ? FINISH_LOW : lane == FROM_LEFT ? FINISH_RIGHT : FINISH_LEFT : MoveOf(k))); float at = Clamp(1.0f + p, 0.0f, 3.0f); Pose q = At(m, at); if (stab) { if (lane == FROM_RIGHT && !posing) { float over = Smooth(at / 0.5f) * (1.0f - Smooth((at - 2.5f) / 0.5f)); Pose o = q; o.hand.x = -q.hand.x; o.turn = -q.turn; o.twist = -q.twist; o.hips = -q.hips; q = Mix(q, o, over); } return q; }
        // The cutting edge faces the way the blade travels
        float mid = Clamp(at, 1.15f, 1.85f); float dt = M.Cos(Rad(m.Value(KeyPart.PITCH, mid))) * (m.Value(KeyPart.TURN, mid + 0.08f) - m.Value(KeyPart.TURN, mid - 0.08f)); float dp = m.Value(KeyPart.PITCH, mid + 0.08f) - m.Value(KeyPart.PITCH, mid - 0.08f);
        if (k != THRUST && (weapon != SPEAR || k == OVERHEAD) && M.Abs(dt) + M.Abs(dp) > 0.5f) { q.roll = q.roll + Deg(M.Atan2(dt, -dp)) * Smooth(at / 0.8f) * (1.0f - Smooth((at - 2.35f) / 0.55f)); }
        if ((k == THRUST || (weapon == SPEAR && k != OVERHEAD)) && cutPitch != 0.0f) { q.hand.y = q.hand.y + M.Sin(Rad(cutPitch)) * q.hand.z; q.pitch = q.pitch + cutPitch * Smooth(at) * (1.0f - Smooth((at - 2.3f) / 0.6f)); }
        return q;
    }

    // A quick push that dies away: 0 at once, 1 after a few hundredths, then fading
    static float Jolt(float since, float fade) { return since < 0.0f ? 0.0f : (1.0f - M.Exp(-since * 75.0f)) * M.Exp(-since * fade); }

    // What he should look like right now, before blending from whatever he was doing. kind says which move that is.
    Pose Wanted(float dt, out int kind, out float blend)
    {
        float pace = M.Min(run_speed, M.Sqrt(vx * vx + vz * vz)); if (state == DASH) { grown = pace; } else { grown = Chase(grown, state == MOVE && !blocking ? pace : 0.0f, 12.0f); }
        if (state == KILL) { kind = 70; blend = 0.12f; return Hold(NECK_SLICE, Clamp(t / kill_time, 0.0f, 1.0f)); } if (state == KO && slain == SLICED && weapon == SWORD) { kind = 71; blend = 0.10f; return Hold(SLAIN, Clamp(t / kill_time, 0.0f, 1.0f)); }
        if (state == CUT) { kind = (stabbing ? 72 : 100 + cut); blend = Windup(cut); return CutPose(cut, CutClock(cut, t) - 1.0f); }
        Pose p = Hold(With(IDLE), 0.0f); Pose rest = p; kind = 0; blend = 0.20f;
        if (state == KO) { kind = 1; blend = 0.35f; p.hand = Vec(0.44f, 0.86f, 0.04f); p.turn = 84.0f; p.pitch = -34.0f; p.grip = 0.0f; p.left = Vec(-0.42f, 0.92f, 0.05f); p.lean = -6.0f; if (weapon == BOW) { p.turn = rest.turn; p.pitch = rest.pitch; } if (slain == STABBED) { float jolt = Jolt(t, 7.0f); p.lean = p.lean + 20.0f * jolt; p.left.y = p.left.y + 0.30f * jolt; p.left.z = p.left.z + 0.25f * jolt; } return p; } // the sword falls to his side
        if (Rebounding())
        {
            // The blade springs back along its own path, past where it started, shivers, and comes down slowly
            kind = 2; blend = 0.03f; float all = parried ? 0.42f : 0.36f; float u = Clamp(t / (stunFor * all), 0.0f, 1.0f); float back = 1.0f - (1.0f - u) * (1.0f - u) * (1.0f - u); float hum = M.Sin(t * 82.0f) * M.Exp(-t * 9.0f);
            Pose q = CutPose(cut, bounceP + (-(parried ? 0.10f : 0.03f) - bounceP) * back);
            q.lean = q.lean - (parried ? 34.0f : 20.0f) * back; q.twist = q.twist + hum * 7.0f; q.hips = q.hips * (1.0f - 0.5f * back); q.hand.y = q.hand.y + (parried ? 0.16f : 0.07f) * back + hum * 0.02f; q.turn = q.turn + hum * 7.0f; q.pitch = q.pitch + hum * 9.0f;
            return Mix(q, p, Smooth((t / stunFor - 0.62f) / 0.38f));
        }
        if (state == STUN)
        {
            // Thrown toward the side the blow came from, hardest at first
            kind = 3; blend = 0.07f; float hard = (hurtHeavy ? 1.0f : 0.72f) * (1.0f - 0.45f * Clamp(t / M.Max(0.05f, stunFor), 0.0f, 1.0f));
            p.hand = Vec(0.42f + 0.10f * hurtSide, 0.96f, 0.18f); p.turn = 40.0f + 30.0f * hurtSide; p.pitch = -28.0f; p.lean = -38.0f * hard; p.twist = -46.0f * hurtSide * hard; p.hips = p.twist * 0.35f; p.squash = 1.0f - 0.07f * hard;
            p.grip = 0.0f; p.left = Vec(-0.46f + 0.06f * hurtSide, 1.16f + 0.10f * hard, 0.16f + 0.12f * hard); if (weapon == BOW) { p.turn = rest.turn - 20.0f; p.pitch = rest.pitch + 25.0f * hard; }
            if (tripped) { p.lean = -10.0f; p.twist = -20.0f * hurtSide; p.hips = p.twist; p.squash = 1.0f; p.left = Vec(-0.56f, 1.30f, 0.10f); p.hand = Vec(0.52f, 1.22f, 0.10f); p.wide = 0.18f; } return p;
        }
        if (state == SLIP) { kind = 60 + slipWay; blend = 0.07f; return Hold(DODGE_UP + (slipWay < 0 ? BEAT : slipWay), Clamp(t / (slipWay == BEAT ? 0.30f : slip_time), 0.0f, 1.0f)); }
        if (state == DASH) { kind = 4; blend = 0.05f; p = Hold(With(DASHING), 0.0f); p.squash = 0.88f; }
        else if (charging) { kind = 5; blend = 0.09f; p = Mix(weapon != SWORD ? rest : Hold(GUARDING, 0.0f), Hold(With(CHARGING), 0.0f), Smooth(charge * 2.5f)); p.drop = p.drop + 0.20f * Smooth(charge * 1.2f - 0.2f); }
        else if (BowUp()) { kind = looseT < bow_follow && !pulling ? 9 : 10; blend = kind == 9 ? 0.03f : looseT < 0.8f ? 0.18f : pulling ? 0.05f : 0.12f; return BowPose(); }
        else if (cocking) { float u = Clamp(cockT / throw_windup, 0.0f, 1.0f); kind = 100 + THRUST; blend = 0.10f; return CutPose(THRUST, u + u * u - u * u * u - 1.0f); } // the same clock as in CutClock, so the throw carries straight on
        else if (blocking)
        {
            kind = 6; blend = 0.08f; p = Hold(With(GUARDING), weapon == SPEAR ? Frac(spin) : 0.0f); float give = (stopHeavy ? 1.2f : 0.8f) * Jolt(stopT, 11.0f); // the blow drives his guard back
            p.hand.z = p.hand.z - 0.20f * give; p.hand.y = p.hand.y + 0.06f * give; p.lean = p.lean - 22.0f * give; p.twist = p.twist - 16.0f * give; p.hips = p.hips - 6.0f * give;
        }
        else if (super) { kind = 7; blend = 0.12f; p = Mix(Hold(With(DIVING), 0.0f), Hold(With(SOARING), 0.0f), Smooth((vy + 9.0f) / 16.0f)); }
        else if (y > under + 0.05f) { kind = 8; blend = 0.16f; p = Mix(Mix(p, Hold(With(RUN), 0.0f), Smooth(M.Sqrt(vx * vx + vz * vz) / run_speed)), Hold(With(DIVING), 0.0f), 0.25f * Smooth(-vy / 7.0f)); p.grip = 0.0f; p.squash = 1.0f + Clamp(vy * 0.012f, -0.04f, 0.10f); }
        else
        {
            // Standing, walking and running are one move: how fast he steps decides how much of each shows
            Pose walk = Hold(With(WALK), stride); Pose run = Hold(With(RUN), stride); p = Mix(p, Mix(walk, run, Smooth((grown - 1.2f) / (run_speed * 0.55f))), Smooth(grown / 1.5f)); p.hand.y = p.hand.y + 0.006f * M.Sin(breath * 1.9f - 0.6f);
        }
        spent = Chase(spent, winded && state == MOVE ? 1.0f : 0.0f, 9.0f); if (spent > 0.01f && weapon == SWORD) { Pose tired = Hold(WINDED, 0.0f); tired.lean = tired.lean + 5.0f * M.Sin(breath * 9.0f); tired.hand.y = tired.hand.y + 0.025f * M.Sin(breath * 9.0f - 0.7f); p = Mix(p, tired, Smooth(spent) * (blocking ? 0.35f : 1.0f - 0.6f * Smooth(grown / run_speed))); }
        if (weapon == BOW) { kind = kind + 20; p.grip = 0.0f; } if (weapon == SPEAR) { kind = kind + 40; }
        if (slamT < 0.55f && y <= under && state == MOVE) { float k = Jolt(slamT, 0.0f) * (1.0f - Smooth((slamT - 0.22f) / 0.33f)); p.lean = p.lean + (24.0f - p.lean) * k; p.squash = p.squash * (1.0f - 0.10f * slam * k); }
        if (landT < 0.40f && state != DASH) { p.squash = p.squash * (1.0f - 0.24f * Jolt(landT, 13.0f)); }
        return p;
    }

    void StepPose(float dt)
    {
        int kind; float blend; Pose want = Wanted(dt, out kind, out blend); if (weapon == SPEAR && spearAway > 0.0f) { want.grip = 0.0f; }
        if (source < 0 || kind != source)
        {
            // A new move starts from exactly where he is, moving the way he was already moving. The difference then melts away.
            if (source != kind) { gap = Sum(pose, 1.0f, want, -1.0f); gap.turn = Wrap(gap.turn); gap.roll = Wrap(gap.roll); drift = Sum(pose, 1.0f / dt, lastPose, -1.0f / dt); drift.turn = Wrap(drift.turn * dt) / dt; drift.roll = 0.0f; fadeT = 0.0f; fadeFor = blend; }
            source = kind;
        }
        lastPose = pose; fadeT = fadeT + dt;
        if (fadeT < fadeFor)
        {
            float u = fadeT / fadeFor; float a = 2.0f * u * u * u - 3.0f * u * u + 1.0f; float b = M.Min(fadeFor, 0.14f) * (u * u * u - 2.0f * u * u + u);
            want = Sum(want, 1.0f, Sum(gap, a, drift, b), 1.0f);
        }
        pose = Shape(want);
    }

    // Keeps the hands outside the chest, whatever the curves do
    static Pose Shape(Pose p)
    {
        float r = M.Sqrt(p.hand.x * p.hand.x + p.hand.z * p.hand.z); if (r < 0.22f && r > 0.001f && p.hand.y < 1.42f) { p.hand.z = p.hand.z + (0.22f - r); }
        p.grip = Clamp(p.grip, 0.0f, 1.0f); return p;
    }

    // ---- The figure: where every piece of the body is for the drawn frame ----
    V figAt; float figFace, figDrop, figBob, figSway, figLean, figRoll, figLow;

    V Clear(V hand, V blade)
    {
        float lowest = Clamp((under + (stabbing && (state == CUT || posing) ? -0.80f : 0.05f) - hand.y) / (weapon == SPEAR ? SPEAR_TIP - pose.slide : 1.32f), -0.98f, 0.9f); if (blade.y >= lowest) { return blade; }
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

    // Where his shoulders and hands end up: as posed, but never further than his arms are long
    void Reach(Pose p, V neck, V chestU, V chestR, out V rs, out V ls, out V hand, out V lh, out V blade)
    {
        hand = Upper(p.hand, p.lean, p.squash); rs = Add(neck, Add(Mul(chestR, 0.225f), Mul(chestU, -0.065f))); ls = Add(neck, Add(Mul(chestR, -0.225f), Mul(chestU, -0.065f)));
        rs = Give(rs, hand); hand = Within(rs, hand, 0.640f); blade = Clear(hand, Turn(BladeOf(p), figFace));
        V free = Upper(p.left, p.lean, p.squash); V held = Sub(hand, Mul(blade, 0.13f));
        if (weapon == SPEAR) { float out_ = SPREAD + p.apart; for (int i = 0; i < 24; i++) { held = Add(hand, Mul(blade, out_)); if (Len(Sub(held, ls)) < 0.665f || out_ < 0.10f) { break; } out_ = out_ - 0.03f; } } // his left hand holds the shaft in front of the right, as far out as he can reach
        lh = Mid(free, held, Smooth(p.grip)); ls = Give(ls, lh); lh = Within(ls, lh, weapon == BOW ? 0.649f : 0.640f); // the arm that holds the bow can lock straight
    }

    void BuildFigure(float dt)
    {
        V up = Vec(0.0f, 1.0f, 0.0f); Pose was = prevPose; was.turn = pose.turn + Wrap(prevPose.turn - pose.turn); was.roll = pose.roll + Wrap(prevPose.roll - pose.roll); Pose p = Mix(was, pose, alpha); Body b = Between(bodyWas, body, alpha);
        figAt = Vec(prevX + (x - prevX) * alpha, prevY + (y - prevY) * alpha, prevZ + (z - prevZ) * alpha);
        figFace = prevYaw + Wrap(yaw - prevYaw) * alpha; drawYaw = figFace;
        figDrop = b.drop; figBob = b.bob; figSway = b.sway; figLean = b.lean; figRoll = b.roll; figLow = b.low;
        V ahead = Turn(Vec(0.0f, 0.0f, 1.0f), figFace); V right = Turn(Vec(1.0f, 0.0f, 0.0f), figFace);

        V hipR = Turn(right, b.hipTurn + p.hips); V[] ankle = { default, default }; V[] toe = { default, default }; V[] sole = { default, default };
        for (int i = 0; i < 2; i++) { PlaceFoot(b, i, out ankle[i], out toe[i], out sole[i]); }
        V hip = Hips(p.lean, p.squash); V neck = Upper(Vec(0.0f, 1.45f - figDrop * 0.4f, 0.0f), p.lean, p.squash);
        float chest = p.twist + b.chestTurn; V chestF = Turn(ahead, chest); V chestR = Turn(right, chest);
        bones[B_TORSO] = Piece(hip, neck, chestF, 0.36f);
        V headLow = Add(neck, Mul(up, 0.05f)); bones[B_HEAD] = Piece(headLow, Add(headLow, Add(Mul(up, 0.29f), Mul(ahead, 0.03f))), Turn(ahead, chest * 0.18f * (1.0f - raise) + (weapon == BOW ? bowTurn * raise : 0.0f)), 0.25f);

        // Sword and arms. The shoulders give a little toward whatever the hands reach for.
        V chestU = Norm(Sub(neck, hip)); V rs, ls, hand, lh, blade; Reach(p, neck, chestU, chestR, out rs, out ls, out hand, out lh, out blade); V edge = Turn(EdgeOf(p), figFace); float grip = Smooth(p.grip);
        V along2 = blade; if (weapon == BOW) { PlaceBow(hand, lh, Turn(BladeOf(p), figFace), Turn(EdgeOf(p), figFace), ahead, right, p); }
        V re = Bend(rs, hand, 0.33f, 0.32f, Elbow(rs, hand, chestF, chestR, chestU, p.elbowR)); V le = Bend(ls, lh, 0.33f, 0.32f, Elbow(ls, lh, chestF, Mul(chestR, -1.0f), chestU, -p.elbowL));
        bones[B_BLADE] = Piece(Add(hand, Mul(blade, 0.16f)), Add(hand, Mul(blade, 1.28f)), edge, 0.022f);
        if (weapon == SPEAR) { float round = -2.0f * Pi * (spinWas + (spin - spinWas) * alpha); V shaft = Spin(blade, ahead, round); V back = Sub(hand, Mul(shaft, p.slide)); V tip = Add(hand, Mul(shaft, SPEAR_TIP - p.slide));
            if (round != 0.0f) { float sunk = figAt.y + 0.05f - M.Min(tip.y, back.y - shaft.y * SPEAR_BUTT); if (sunk > 0.0f) { back.y = back.y + sunk; tip.y = tip.y + sunk; } } // a turning end never goes through the floor
            bones[B_BLADE] = Piece(back, tip, Spin(edge, ahead, round), 0.022f); }
        V foreR = Norm(Sub(hand, re)); V foreL = Norm(Sub(lh, le)); V thumb = Add(chestU, Mul(ahead, 0.8f)); thumb = Norm(Sub(thumb, Mul(foreL, Dot(thumb, foreL))));
        bones[B_ARMS] = Piece(rs, re, foreR, 0.13f); bones[B_ARMS + 1] = Piece(re, hand, blade, 0.10f); bones[B_FISTS] = Piece(hand, Add(hand, Mul(blade, 0.1f)), foreR, 0.10f);
        along2 = Norm(Mid(thumb, blade, grip)); if (weapon == BOW) { along2 = bowUp; V hang = Sub(Add(chestU, Mul(ahead, 0.8f)), Mul(foreR, Dot(Add(chestU, Mul(ahead, 0.8f)), foreR))); V palm = Norm(Mid(Norm(hang), bowUp, raise)); // open at his side, or on the string
             bones[B_ARMS + 1] = Piece(re, hand, palm, 0.10f); bones[B_FISTS] = Piece(hand, Add(hand, Mul(palm, 0.1f)), foreR, 0.10f); } bones[B_ARMS + 2] = Piece(ls, le, foreL, 0.13f); bones[B_ARMS + 3] = Piece(le, lh, along2, 0.10f); bones[B_FISTS + 1] = Piece(lh, Add(lh, Mul(along2, 0.1f)), foreL, 0.10f);
        hipTurn = Wrap(b.hipTurn + p.hips - chest);

        for (int i = 0; i < 2; i++)
        {
            V top = Add(hip, Mul(hipR, Side(i) * 0.10f)); V foot = Within(top, ankle[i], 0.878f); V along = Turn(ahead, Wrap((i == 0 ? b.yawR : b.yawL) - figFace) * 0.5f + Side(i) * (9.0f + p.knees));
            V knee = Bend(top, foot, Thigh, Shin, along); int n = B_LEGS + i * 3;
            bones[n] = Piece(top, knee, along, 0.17f); bones[n + 1] = Piece(knee, foot, along, 0.13f);
            V heel = Sub(foot, Add(Mul(toe[i], 0.08f), Mul(sole[i], 0.04f))); bones[n + 2] = Piece(heel, Add(heel, Mul(toe[i], 0.25f)), sole[i], 0.12f);
        }

        float flat = Lying(t - TICK * (1.0f - alpha)); if (getUp > 0.0f && state != STUN) { flat = Smooth(getUp / 0.18f); } if (flat > 0.0f && !fallen) { LayDown(flat); }
        if (fallen) { LayDown(Falling(fallT)); if (weapon == BOW) { DropBow(Smooth(fallT / 0.5f)); } }

        // Sandbag on its rope
        V bag = Vec(prevBagX + (bagX - prevBagX) * alpha, 1.15f, prevBagZ + (bagZ - prevBagZ) * alpha); V hook = Vec(0.0f, 6.5f, 0.0f); V rope = Norm(Sub(hook, bag));
        float fat = 0.74f * (1.0f + bagSquash * 0.35f); float half = 0.72f * (1.0f - bagSquash * 0.25f);
        bones[B_BAG] = Piece(Sub(bag, Mul(rope, half)), Add(bag, Mul(rope, half)), Vec(0.0f, 0.0f, 1.0f), fat);
        bones[B_ROPE] = Piece(Add(bag, Mul(rope, half)), hook, Vec(0.0f, 0.0f, 1.0f), 0.05f);
    }

    public float hipTurn = 0.0f; // how far the hips are turned from the chest in the drawn frame, degrees. The torso twists by this much

    // Shoulders slide up to a hand's width toward a far reach
    static V Give(V shoulder, V hand) { V d = Sub(hand, shoulder); float l = Len(d); return Add(shoulder, Mul(d, 0.075f * Smooth((l - 0.42f) / 0.24f) / M.Max(l, 0.01f))); }

    // Which way an elbow points: down and out, behind him when the hand is low, in front when it is over his head
    static V Elbow(V shoulder, V hand, V front, V outward, V up, float swing)
    {
        V d = Norm(Sub(hand, shoulder)); float high = Smooth((Dot(d, up) + 0.25f) / 0.9f);
        V way = Add(Add(Mul(up, -1.0f), Mul(outward, 0.38f + 0.45f * high)), Mul(front, -0.45f + 1.05f * high)); if (swing != 0.0f) { way = Spin(way, d, Rad(swing)); } return way;
    }

    static Body Between(Body a, Body b, float k)
    {
        Body o = b; o.footR = Mid(a.footR, b.footR, k); o.footL = Mid(a.footL, b.footL, k); o.yawR = a.yawR + Wrap(b.yawR - a.yawR) * k; o.yawL = a.yawL + Wrap(b.yawL - a.yawL) * k;
        o.downR = a.downR + (b.downR - a.downR) * k; o.downL = a.downL + (b.downL - a.downL) * k; o.drop = a.drop + (b.drop - a.drop) * k; o.bob = a.bob + (b.bob - a.bob) * k; o.sway = a.sway + (b.sway - a.sway) * k;
        o.lean = a.lean + (b.lean - a.lean) * k; o.roll = a.roll + (b.roll - a.roll) * k; o.hipTurn = a.hipTurn + (b.hipTurn - a.hipTurn) * k; o.chestTurn = a.chestTurn + (b.chestTurn - a.chestTurn) * k; o.low = a.low + (b.low - a.low) * k;
        return o;
    }

    // How far through the dangerous part of the cut the drawn frame is. 0 = blade starts moving, 1 = fully through.
    public float CutProgress() { return (t - TICK * (1.0f - alpha) - Windup(cut)) / Active(cut); }

    // Where a point on the blade is at any moment of the current cut. along = metres from the hand toward the tip.
    public V CutPoint(float p, float along)
    {
        Pose q = CutPose(cut, p); V hand = Upper(q.hand, q.lean, q.squash); return Add(hand, Mul(Clear(hand, Turn(BladeOf(q), drawYaw)), weapon == SPEAR ? along - q.slide : along));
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
