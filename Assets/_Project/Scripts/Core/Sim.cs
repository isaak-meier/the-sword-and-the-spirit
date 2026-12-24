// The rules of the sword fight: movement, cuts, guard, sandbag, camera and poses.
// Knows nothing about Unity. It runs in fixed steps of 1/120 second, so the same inputs always give the same fight.
// Units: metres, seconds, degrees. x = right, y = up, z = forward. Yaw turns clockwise seen from above.
using System;
using System.Globalization;

namespace SwordAndSpirit.Core
{
public static class M
{
    public static float Sin(float v) { return MathF.Sin(v); }
    public static float Cos(float v) { return MathF.Cos(v); }
    public static float Exp(float v) { return MathF.Exp(v); }
    public static float Sqrt(float v) { return MathF.Sqrt(v); }
    public static float Abs(float v) { return MathF.Abs(v); }
    public static float Atan2(float a, float b) { return MathF.Atan2(a, b); }
    public static float Min(float a, float b) { return MathF.Min(a, b); }
    public static float Max(float a, float b) { return MathF.Max(a, b); }
    public static int Low(int a, int b) { return a < b ? a : b; }
}
public struct Pose
{
    public float hx; public float hy; public float hz;   // hand, relative to the body
    public float yaw; public float pitch;                // blade direction, degrees
    public float lean; public float twist;               // body, degrees
    public float squash;                                 // 1 = normal height
    public float roll;                                   // tilt of the whole swing, degrees. 0 = level
    public float lift;                                   // aims the tilted swing up or down, degrees
}

public struct Controls
{
    public float moveX; public float moveY;      // camera-relative stick, -1..1
    public float lookX; public float lookY;      // camera turn this frame, degrees
    public bool light; public bool heavy; public bool thrust; public bool dash; public bool jump; // pressed this frame
    public bool block; public bool jumpHeld; public bool lightHeld; // held
    public bool mouseLook;                       // look came from a mouse (the no-dot mode reads flicks from it)
}

public struct V
{
    public float x; public float y; public float z;
}

// One drawn piece: a box (0), cylinder (1) or ball (2) stretched from a to b.
public struct Bone
{
    public V a; public V b; public V up;   // up = which way the "h" side faces
    public float w; public float h; public int shape; public int colour;
}

public class Sim
{
    // Defaults. feel.txt overrides these while the game runs.
    public float aim_dot = 2.0f; // 2 = the dot shows only while you hold guard, and cuts from guard go to it. 1 = always. 0 = never
    public float cut_angle = 0.0f; // from guard: 0 = left or right cuts. 1 = click while swiping, any angle. 2 = draw the cut with left click held
    public float cut_queue = 3.0f; // drawing only: how many cuts can wait their turn
    public float draw_help = 15.0f; // drawing only: degrees a line may miss the bag and still count. 0 = strict
    public float draw_min = 0.05f; // drawing only: shortest line that counts, as a share of half the screen height. Shorter is a level cut
    public float swing_look = 0.4f; // only when cut_angle is 1: how much the mouse turns the camera during a cut. 1 = fully, 0 = not at all
    public float run_speed = 7.5f; // top running speed, metres per second
    public float accel = 80.0f; // how hard you push off. Higher = snappier starts
    public float decel = 65.0f; // how hard you stop. Lower = icier
    public float air_accel = 28.0f; // steering while airborne
    public float turn_rate = 1200.0f; // degrees per second the body turns
    public float jump_speed = 9.0f; // take-off speed
    public float gravity = 26.0f; // pull on the way up
    public float fall_gravity = 1.45f; // extra pull on the way down. Higher = less floaty
    public float short_hop = 0.5f; // speed kept if you let go of jump early
    public float coyote = 0.08f; // seconds you can still jump after leaving the ground
    public float dash_speed = 20.0f; // metres per second
    public float dash_time = 0.15f; // seconds
    public float dash_cooldown = 0.22f; // seconds before the next dash
    public float dash_exit_speed = 9.0f; // speed you come out with if you hold a direction
    public float input_buffer = 0.15f; // seconds an early press is remembered
    public float side_windup = 0.13f; // seconds before the blade moves
    public float side_active = 0.09f; // seconds the blade is dangerous
    public float side_recovery = 0.24f; // seconds to return to neutral
    public float side_cancel = 0.3f; // share of recovery before the next cut can start
    public float side_lunge = 3.5f; // forward speed during the cut
    public float side_reach = 2.1f; // metres
    public float side_arc = 130.0f; // dot only: degrees covered, centred on the dot
    public float side_damage = 10.0f; // also drives camera shake
    public float side_knock = 5.0f; // how hard the bag flies
    public float side_freeze = 0.05f; // seconds everything stops on hit
    public float over_windup = 0.30f; // seconds before the blade moves
    public float over_active = 0.08f; // seconds the blade is dangerous
    public float over_recovery = 0.36f; // seconds to return to neutral
    public float over_cancel = 0.5f; // share of recovery before the next cut can start
    public float over_lunge = 2.5f; // forward speed during the cut
    public float over_reach = 2.2f; // metres
    public float over_arc = 16.0f; // dot only: degrees of forgiveness either side of the dot, combined
    public float over_damage = 28.0f; // also drives camera shake
    public float over_knock = 3.5f; // how hard the bag flies
    public float over_freeze = 0.10f; // seconds everything stops on hit
    public float thrust_windup = 0.17f; // seconds before the blade moves
    public float thrust_active = 0.08f; // seconds the blade is dangerous
    public float thrust_recovery = 0.28f; // seconds to return to neutral
    public float thrust_cancel = 0.45f; // share of recovery before the next cut can start
    public float thrust_lunge = 12.0f; // forward speed during the cut
    public float thrust_reach = 2.6f; // metres
    public float thrust_arc = 10.0f; // dot only: degrees of forgiveness either side of the dot, combined
    public float thrust_damage = 16.0f; // also drives camera shake
    public float thrust_knock = 8.5f; // how hard the bag flies
    public float thrust_freeze = 0.06f; // seconds everything stops on hit
    public float attack_move = 0.35f; // share of run speed you can steer with mid-cut
    public float aim_range = 4.0f; // dot only: metres within which the dot gets a little help. 0 = off
    public float aim_angle = 5.0f; // dot only: how near the bag the dot must be to snap to it, degrees. 0 = no help
    public float block_move = 0.45f; // share of run speed while blocking
    public float guard_max = 100.0f; // full guard
    public float guard_on_hit = 14.0f; // guard gained by landing a cut
    public float block_cost = 25.0f; // guard lost per blocked hit
    public float parry_window = 0.15f; // seconds after pressing block that count as a parry
    public float parry_refund = 30.0f; // guard gained by a parry
    public float bag_spring = 26.0f; // how fast it swings back
    public float bag_damp = 1.7f; // how fast it settles
    public float bag_warn = 0.5f; // seconds of warning before it swings at you
    public float bag_every = 1.6f; // seconds between its swings
    public float swing_volume = 0.8f; // loudness of the sword swing. 0 = off
    public float swing_lead = 0.10f; // seconds the swing sound starts before the blade moves. Raise it if the sound feels late
    public float cam_distance = 4.0f; // metres behind you
    public float cam_height = 1.6f; // metres above your feet
    public float cam_shoulder = 0.7f; // metres to the side
    public float cam_follow = 14.0f; // higher = stuck to you, lower = floatier
    public float cam_shake = 1.0f; // shake and tilt on hits. 0 = off
    public float cam_dash_zoom = 9.0f; // how much the view widens on a dash. 0 = off
    public float cam_fov = 64.0f; // degrees
    public float mouse_sens = 1.0f; // mouse look speed
    public float stick_sens = 220.0f; // stick look speed, degrees per second
    public float flick_degrees = 1.5f; // dot only: how far the dot must be moving to choose the side of a side cut

    public bool Set(string name, float value)
    {
        if (name == "aim_dot") { aim_dot = value; return true; }
        if (name == "cut_angle") { cut_angle = value; return true; }
        if (name == "cut_queue") { cut_queue = value; return true; }
        if (name == "draw_help") { draw_help = value; return true; }
        if (name == "draw_min") { draw_min = value; return true; }
        if (name == "swing_look") { swing_look = value; return true; }
        if (name == "run_speed") { run_speed = value; return true; }
        if (name == "accel") { accel = value; return true; }
        if (name == "decel") { decel = value; return true; }
        if (name == "air_accel") { air_accel = value; return true; }
        if (name == "turn_rate") { turn_rate = value; return true; }
        if (name == "jump_speed") { jump_speed = value; return true; }
        if (name == "gravity") { gravity = value; return true; }
        if (name == "fall_gravity") { fall_gravity = value; return true; }
        if (name == "short_hop") { short_hop = value; return true; }
        if (name == "coyote") { coyote = value; return true; }
        if (name == "dash_speed") { dash_speed = value; return true; }
        if (name == "dash_time") { dash_time = value; return true; }
        if (name == "dash_cooldown") { dash_cooldown = value; return true; }
        if (name == "dash_exit_speed") { dash_exit_speed = value; return true; }
        if (name == "input_buffer") { input_buffer = value; return true; }
        if (name == "side_windup") { side_windup = value; return true; }
        if (name == "side_active") { side_active = value; return true; }
        if (name == "side_recovery") { side_recovery = value; return true; }
        if (name == "side_cancel") { side_cancel = value; return true; }
        if (name == "side_lunge") { side_lunge = value; return true; }
        if (name == "side_reach") { side_reach = value; return true; }
        if (name == "side_arc") { side_arc = value; return true; }
        if (name == "side_damage") { side_damage = value; return true; }
        if (name == "side_knock") { side_knock = value; return true; }
        if (name == "side_freeze") { side_freeze = value; return true; }
        if (name == "over_windup") { over_windup = value; return true; }
        if (name == "over_active") { over_active = value; return true; }
        if (name == "over_recovery") { over_recovery = value; return true; }
        if (name == "over_cancel") { over_cancel = value; return true; }
        if (name == "over_lunge") { over_lunge = value; return true; }
        if (name == "over_reach") { over_reach = value; return true; }
        if (name == "over_arc") { over_arc = value; return true; }
        if (name == "over_damage") { over_damage = value; return true; }
        if (name == "over_knock") { over_knock = value; return true; }
        if (name == "over_freeze") { over_freeze = value; return true; }
        if (name == "thrust_windup") { thrust_windup = value; return true; }
        if (name == "thrust_active") { thrust_active = value; return true; }
        if (name == "thrust_recovery") { thrust_recovery = value; return true; }
        if (name == "thrust_cancel") { thrust_cancel = value; return true; }
        if (name == "thrust_lunge") { thrust_lunge = value; return true; }
        if (name == "thrust_reach") { thrust_reach = value; return true; }
        if (name == "thrust_arc") { thrust_arc = value; return true; }
        if (name == "thrust_damage") { thrust_damage = value; return true; }
        if (name == "thrust_knock") { thrust_knock = value; return true; }
        if (name == "thrust_freeze") { thrust_freeze = value; return true; }
        if (name == "attack_move") { attack_move = value; return true; }
        if (name == "aim_range") { aim_range = value; return true; }
        if (name == "aim_angle") { aim_angle = value; return true; }
        if (name == "block_move") { block_move = value; return true; }
        if (name == "guard_max") { guard_max = value; return true; }
        if (name == "guard_on_hit") { guard_on_hit = value; return true; }
        if (name == "block_cost") { block_cost = value; return true; }
        if (name == "parry_window") { parry_window = value; return true; }
        if (name == "parry_refund") { parry_refund = value; return true; }
        if (name == "bag_spring") { bag_spring = value; return true; }
        if (name == "bag_damp") { bag_damp = value; return true; }
        if (name == "bag_warn") { bag_warn = value; return true; }
        if (name == "bag_every") { bag_every = value; return true; }
        if (name == "swing_volume") { swing_volume = value; return true; }
        if (name == "swing_lead") { swing_lead = value; return true; }
        if (name == "cam_distance") { cam_distance = value; return true; }
        if (name == "cam_height") { cam_height = value; return true; }
        if (name == "cam_shoulder") { cam_shoulder = value; return true; }
        if (name == "cam_follow") { cam_follow = value; return true; }
        if (name == "cam_shake") { cam_shake = value; return true; }
        if (name == "cam_dash_zoom") { cam_dash_zoom = value; return true; }
        if (name == "cam_fov") { cam_fov = value; return true; }
        if (name == "mouse_sens") { mouse_sens = value; return true; }
        if (name == "stick_sens") { stick_sens = value; return true; }
        if (name == "flick_degrees") { flick_degrees = value; return true; }
        return false;
    }

    public const int MOVE = 0; public const int CUT = 1; public const int DASH = 2; public const int STUN = 3;
    public const int TO_RIGHT = 1; public const int TO_LEFT = 2; public const int OVERHEAD = 3; public const int THRUST = 4;
    public const int EV_SWING = 1; public const int EV_HEAVY = 2; public const int EV_HIT = 4; public const int EV_BIGHIT = 8;
    public const int EV_PARRY = 16; public const int EV_BLOCK = 32; public const int EV_DASH = 64; public const int EV_JUMP = 128;
    public const int EV_LAND = 256; public const int EV_HURT = 512; public const int EV_BREAK = 1024;
    public const float TICK = 1.0f / 120.0f;
    public const float BODY_R = 0.4f; public const float BAG_R = 0.38f; public const float ARENA_R = 15.0f;
    public const int PILLARS = 8; public const float PILLAR_R = 0.7f; public const float PILLAR_RING = 11.0f;

    // Swordsman
    public float x = 0.0f; public float y = 0.0f; public float z = -5.0f;
    public float vx = 0.0f; public float vy = 0.0f; public float vz = 0.0f;
    public float yaw = 0.0f; public int state = 0; public float t = 0.0f; public int cut = 0; public bool cutHit = false; public bool swung = true;
    public bool blocking = false; public float blockT = 0.0f; public float guard = 100.0f; public float stunFor = 0.0f;
    public float freeze = 0.0f; public float airT = 0.0f; public bool airDash = false; public float dashCd = 0.0f;
    public float dashX = 0.0f; public float dashZ = 0.0f; public float faceTo = 0.0f; public int lastSide = 2;
    public int combo = 0; public float comboT = 0.0f; public float totalDamage = 0.0f; public float landT = 1.0f;
    public float bufCut = 0.0f; public int bufCutKind = 0; public float bufDash = 0.0f; public float bufJump = 0.0f;
    public bool jumping = false; public bool blockWas = false;
    public Pose pose = new Pose(); public Pose poseFrom = new Pose(); public Pose prevPose = new Pose();
    public float prevX = 0.0f; public float prevY = 0.0f; public float prevZ = -5.0f; public float prevYaw = 0.0f;

    // Sandbag
    public float bagX = 0.0f; public float bagZ = 0.0f; public float bagVX = 0.0f; public float bagVZ = 0.0f;
    public float prevBagX = 0.0f; public float prevBagZ = 0.0f; public float bagSquash = 0.0f;
    public bool bagFights = false; public int bagState = 0; public float bagT = 0.0f;
    public float bagDirX = 0.0f; public float bagDirZ = 0.0f; public float bagFromX = 0.0f; public float bagFromZ = 0.0f;
    public float bagToX = 0.0f; public float bagToZ = 0.0f;

    // Camera
    public float camYaw = 0.0f; public float camPitch = 14.0f; public float camX = 0.0f; public float camY = 0.0f; public float camZ = -5.0f;
    public float shake = 0.0f; public float shakeT = 0.0f; public float fovKick = 0.0f; public float flickX = 0.0f; public float flickY = 0.0f;
    public float eyeX = 0.0f; public float eyeY = 3.0f; public float eyeZ = -10.0f; public float eyeRoll = 0.0f; public float fov = 68.0f;

    // Aim: the dot in the middle of the screen
    public float aimX = 0.0f; public float aimY = 1.2f; public float aimZ = 0.0f;   // the spot under the dot
    public float aimYaw = 0.0f; public float aimPitch = 0.0f;                        // from the swordsman to that spot
    public bool aimOnBag = false; public bool aimInReach = false; public float cutPitch = 0.0f;

    // Angled cuts: the angle the blade travels on screen. 0 = right, 90 = up, 180 = left, -90 = down
    public float cutAngle = 0.0f; public float cutRoll = 0.0f; public float bufAngle = 0.0f; public float bufFlick = 0.0f; public float pressAge = 9.0f;

    // Guard stance: the dot, and cuts at any angle, only exist while it is on
    public bool dotLive = false;      // the dot is showing right now
    public bool bufDot = false;       // the waiting press was made with the dot on
    public bool dotCut = false;       // the current cut was started with the dot on
    public bool swipeLock = false; public float offBag = 9.0f; public float bagPitch = 0.0f; // a swipe may drag the dot off the target; the target stays

    // Drawn cuts: hold the button to draw a line with the dot, let go to queue a cut along it.
    // Screen positions run from the middle of the screen; 1 = half the screen height.
    public const int QUEUE = 8;
    public float dotX = 0.0f; public float dotY = 0.0f;                       // where the dot is
    public bool drawing = false; public float drawX = 0.0f; public float drawY = 0.0f; public bool lineOnBag = false; // the line being drawn
    public int queued = 0;                                                    // cuts waiting; slot 0 goes next
    public int[] qKind = new int[QUEUE]; public float[] qAngle = new float[QUEUE]; public bool[] qBag = new bool[QUEUE]; public float[] qPitch = new float[QUEUE];
    public float[] qAimX = new float[QUEUE]; public float[] qAimY = new float[QUEUE]; public float[] qAimZ = new float[QUEUE];
    public float[] qX0 = new float[QUEUE]; public float[] qY0 = new float[QUEUE]; public float[] qX1 = new float[QUEUE]; public float[] qY1 = new float[QUEUE];
    public bool drawn = false; public bool tgtBag = false; public float tgtPitch = 0.0f; public float tgtX = 0.0f; public float tgtY = 0.0f; public float tgtZ = 0.0f; // the queued cut now playing
    public float castX = 0.0f; public float castY = 0.0f; public float castZ = 0.0f; public bool castBag = false;

    // Clock
    public float bank = 0.0f; public float alpha = 1.0f; public int events = 0; public int ticks = 0;
    public Controls held = new Controls();

    public void Start()
    {
        pose = IdlePose(); prevPose = pose; poseFrom = pose; guard = guard_max; fov = cam_fov; Camera(0.0f); Aim(); BuildArena(); BuildFigure(0.0f);
    }

    // Call once per drawn frame. Runs the rules in fixed steps, whatever the frame rate.
    public void Frame(Controls c, float dt)
    {
        if (dt > 0.1f) { dt = 0.1f; }
        bool draw = cut_angle > 1.5f && DotWanted(c);
        if (!draw) { drawing = false; }
        if (draw && c.light) { drawing = true; drawX = dotX; drawY = dotY; }
        float turn = 1.0f; if (dotCut && !drawn && cut_angle > 0.5f && state == CUT) { turn = swing_look; } // mid-swing the mouse is a sword, not a head
        if (drawing)
        {
            // The camera holds still while you draw; only the dot moves.
            turn = 0.0f; float unit = 0.017453293f / TanHalf();
            dotX = Clamp(dotX + c.lookX * unit, -1.4f, 1.4f); dotY = Clamp(dotY + c.lookY * unit, -0.92f, 0.92f);
        }
        else { float home = M.Exp(-dt / 0.09f); dotX = dotX * home; dotY = dotY * home; }
        camYaw = Wrap(camYaw + c.lookX * turn);
        camPitch = Clamp(camPitch - c.lookY * turn, -15.0f, 65.0f);
        float keep = M.Exp(-dt / 0.07f);
        flickX = flickX * keep; flickY = flickY * keep;
        if (dotLive || c.mouseLook) { flickX = flickX + c.lookX; flickY = flickY + c.lookY; }
        Aim();
        if (drawing)
        {
            lineOnBag = FindOnLine(drawX, drawY, dotX, dotY);
            if (!c.lightHeld) { drawing = false; QueueLine(c); }
        }
        if (draw && c.heavy) { QueueCut(OVERHEAD, 0.0f, dotX, dotY, dotX, dotY); }
        if (draw && c.thrust) { QueueCut(THRUST, 0.0f, dotX, dotY, dotX, dotY); }
        if (draw) { c.light = false; c.heavy = false; c.thrust = false; } // these went to the queue
        // A press waits here until a step picks it up, so none are lost between frames.
        held.moveX = c.moveX; held.moveY = c.moveY; held.block = c.block; held.jumpHeld = c.jumpHeld;
        held.light = held.light || c.light; held.heavy = held.heavy || c.heavy; held.thrust = held.thrust || c.thrust;
        held.dash = held.dash || c.dash; held.jump = held.jump || c.jump;
        bank = bank + dt;
        while (bank >= TICK)
        {
            Step(held);
            held.light = false; held.heavy = false; held.thrust = false; held.dash = false; held.jump = false;
            bank = bank - TICK;
        }
        alpha = bank / TICK;
        Camera(dt);
        Aim();
        BuildFigure(dt);
    }

    public int TakeEvents() { int e = events; events = 0; return e; }

    public void Step(Controls c)
    {
        float dt = TICK;
        ticks = ticks + 1;
        prevX = x; prevY = y; prevZ = z; prevYaw = yaw; prevPose = pose; prevBagX = bagX; prevBagZ = bagZ;

        dotLive = DotWanted(c);
        offBag = offBag + dt; if (dotLive && aimOnBag) { offBag = 0.0f; bagPitch = aimPitch; }

        // Presses are remembered briefly, even while everything is frozen on a hit.
        if (c.light || c.heavy || c.thrust) { bufDot = dotLive; }
        if (c.light) { bufCut = input_buffer; bufCutKind = PickSide(c); pressAge = 0.0f; bufFlick = 0.0f; ReadAngle(); }
        if (c.heavy) { bufCut = input_buffer; bufCutKind = OVERHEAD; }
        if (c.thrust) { bufCut = input_buffer; bufCutKind = THRUST; }
        // A swipe that starts just after the click still counts
        pressAge = pressAge + dt;
        if (bufDot && cut_angle > 0.5f && cut_angle < 1.5f && pressAge < 0.05f)
        {
            ReadAngle();
            if (bufFlick > 0.0f && bufCut > 0.0f && IsSide(bufCutKind)) { bufCutKind = SideOf(bufAngle); }
            else if (bufFlick > 0.0f && state == CUT && t < pressAge + dt * 1.5f && IsSide(cut)) { SetAngle(bufAngle); }
        }
        if (c.dash) { bufDash = input_buffer; }
        if (c.jump) { bufJump = input_buffer; }

        float slack = 0.0f; if (drawn) { slack = 0.001f; } // do not lose a step to rounding between queued cuts
        if (freeze > slack) { freeze = freeze - dt; return; }

        // Stick to world direction
        float cr = Rad(camYaw);
        float mag = M.Sqrt(c.moveX * c.moveX + c.moveY * c.moveY);
        float sx = c.moveX; float sy = c.moveY;
        if (mag > 1.0f) { sx = sx / mag; sy = sy / mag; mag = 1.0f; }
        float wx = sx * M.Cos(cr) + sy * M.Sin(cr);
        float wz = -sx * M.Sin(cr) + sy * M.Cos(cr);

        t = t + dt; dashCd = dashCd - dt;
        // How far past the earliest moment for the next cut this step landed. A queued cut starts with that time already on its clock.
        float over = 0.0f;
        if (state == CUT && drawn && Recovered()) { over = t - Windup(cut) - Active(cut) - Recovery(cut) * CancelAt(cut); if (over > dt) { over = 0.0f; } } landT = landT + dt;
        comboT = comboT + dt; if (comboT > 1.4f) { combo = 0; }
        bool ground = y <= 0.0f && vy <= 0.0f;
        if (ground) { airT = 0.0f; airDash = false; jumping = false; } else { airT = airT + dt; }

        // Blocking
        bool canGuard = ground && (state == MOVE || (state == CUT && Recovered()));
        if (c.block && canGuard)
        {
            if (state == CUT) { Enter(MOVE); }
            if (!blockWas) { blockT = 0.0f; }
            blocking = true; blockWas = true; blockT = blockT + dt;
        }
        else { blocking = false; if (!c.block) { blockWas = false; } }

        // What can start right now
        bool dashReady = dashCd <= 0.0f && (ground || !airDash) && state != STUN && state != DASH;
        if (state == CUT && t < Windup(cut) + Active(cut)) { dashReady = false; }
        bool cutReady = state == MOVE || (state == CUT && Recovered()) || (state == DASH && t > dash_time * 0.6f);
        bool jumpReady = airT <= coyote && !jumping && (state == MOVE || (state == CUT && Recovered()) || state == DASH);

        if (bufDash > 0.0f && dashReady)
        {
            bufDash = 0.0f; blocking = false;
            if (mag > 0.2f) { dashX = wx / mag; dashZ = wz / mag; } else { dashX = M.Sin(Rad(yaw)); dashZ = M.Cos(Rad(yaw)); }
            if (!ground) { airDash = true; }
            ClearQueue(); Enter(DASH); vy = 0.0f; events = events | EV_DASH;
        }
        else if (bufJump > 0.0f && jumpReady)
        {
            bufJump = 0.0f; blocking = false; jumping = true;
            ClearQueue(); Enter(MOVE); vy = jump_speed; airT = coyote + 1.0f; events = events | EV_JUMP; ground = false;
        }
        else if (queued > 0 && cutReady)
        {
            blocking = false; StartQueued(); t = over;
        }
        else if (bufCut > 0.0f && cutReady)
        {
            bufCut = 0.0f; blocking = false; drawn = false; StartCut(bufCutKind, wx, wz, mag);
        }
        bufCut = bufCut - dt; bufDash = bufDash - dt; bufJump = bufJump - dt;

        // Movement
        float tx = 0.0f; float tz = 0.0f; float rate = decel;
        if (state == MOVE)
        {
            float top = run_speed; if (blocking) { top = top * block_move; }
            tx = wx * top; tz = wz * top;
            if (mag > 0.05f) { rate = accel; }
            if (!ground) { rate = air_accel; if (mag < 0.05f) { rate = air_accel * 0.25f; } }
            if (blocking) { yaw = TurnTo(yaw, GuardYaw(), turn_rate * dt); }
            else if (mag > 0.1f) { yaw = TurnTo(yaw, Deg(M.Atan2(wx, wz)), turn_rate * dt); }
        }
        else if (state == CUT)
        {
            // Follow the dot early in the wind-up, then commit. The lunge moves the camera, which would drag the dot off your target.
            if (dotCut && t < Windup(cut) * 0.45f) { AimCut(); }
            float fx = M.Sin(Rad(faceTo)); float fz = M.Cos(Rad(faceTo));
            tx = wx * run_speed * attack_move; tz = wz * run_speed * attack_move;
            bool driving = t > Windup(cut) * 0.45f && t < Windup(cut) + Active(cut);
            if (driving && !BagInFace(1.45f)) { tx = tx + fx * Lunge(cut); tz = tz + fz * Lunge(cut); rate = accel * 2.5f; }
            else if (!driving && t < Windup(cut)) { rate = decel * 0.4f; }
            if (!ground) { rate = rate * 0.5f; }
            yaw = TurnTo(yaw, faceTo, turn_rate * 2.0f * dt);
        }
        else if (state == DASH)
        {
            vx = dashX * dash_speed; vz = dashZ * dash_speed; tx = vx; tz = vz; vy = 0.0f;
            yaw = TurnTo(yaw, Deg(M.Atan2(dashX, dashZ)), turn_rate * 2.0f * dt);
            if (t >= dash_time)
            {
                float keep = 0.0f; if (mag > 0.2f) { keep = dash_exit_speed; }
                vx = dashX * keep; vz = dashZ * keep; dashCd = dash_cooldown; Enter(MOVE);
            }
        }
        else if (t >= stunFor) { Enter(MOVE); }

        if (state != DASH)
        {
            float dx = tx - vx; float dz = tz - vz; float dl = M.Sqrt(dx * dx + dz * dz);
            float most = rate * dt; if (state == STUN) { most = decel * 0.35f * dt; }
            if (dl <= most || dl < 0.0001f) { vx = tx; vz = tz; } else { vx = vx + dx / dl * most; vz = vz + dz / dl * most; }
            if (!ground)
            {
                if (jumping && vy > 0.0f && !c.jumpHeld) { vy = vy * short_hop; jumping = false; }
                float g = gravity; if (vy < 0.0f) { g = g * fall_gravity; }
                vy = vy - g * dt;
            }
        }
        x = x + vx * dt; z = z + vz * dt; y = y + vy * dt;
        if (y <= 0.0f && vy <= 0.0f)
        {
            if (vy < -4.0f) { landT = 0.0f; events = events | EV_LAND; }
            y = 0.0f; vy = 0.0f;
        }
        Walls();

        if (state == CUT)
        {
            SwingSound();
            if (!cutHit) { TryHit(); }
            if (state == CUT && t >= Windup(cut) + Active(cut) + Recovery(cut)) { Enter(MOVE); }
        }
        StepBag(dt);
        StepPose(dt);
        stride = stride + M.Sqrt(vx * vx + vz * vz) * dt * 2.3f;
    }

    // ---- Cuts ----
    public float Windup(int k) { if (k == OVERHEAD) { return over_windup; } if (k == THRUST) { return thrust_windup; } return side_windup; }
    public float Active(int k) { if (k == OVERHEAD) { return over_active; } if (k == THRUST) { return thrust_active; } return side_active; }
    public float Recovery(int k) { if (k == OVERHEAD) { return over_recovery; } if (k == THRUST) { return thrust_recovery; } return side_recovery; }
    public float CancelAt(int k) { if (k == OVERHEAD) { return over_cancel; } if (k == THRUST) { return thrust_cancel; } return side_cancel; }
    public float Lunge(int k) { if (k == OVERHEAD) { return over_lunge; } if (k == THRUST) { return thrust_lunge; } return side_lunge; }
    public float Reach(int k) { if (k == OVERHEAD) { return over_reach; } if (k == THRUST) { return thrust_reach; } return side_reach; }
    public float Arc(int k) { if (k == OVERHEAD) { return over_arc; } if (k == THRUST) { return thrust_arc; } return side_arc; }
    public float Damage(int k) { if (k == OVERHEAD) { return over_damage; } if (k == THRUST) { return thrust_damage; } return side_damage; }
    public float Knock(int k) { if (k == OVERHEAD) { return over_knock; } if (k == THRUST) { return thrust_knock; } return side_knock; }
    public float Freeze(int k) { if (k == OVERHEAD) { return over_freeze; } if (k == THRUST) { return thrust_freeze; } return side_freeze; }

    public bool Recovered() { return t >= Windup(cut) + Active(cut) + Recovery(cut) * CancelAt(cut); }

    // Left click is always a side cut. It travels the way the dot is moving; with the dot still, sides alternate.
    // aim_dot: 0 = never, 1 = always, 2 = only while guarding (a cut thrown from guard counts as guarding)
    public bool DotWanted(Controls c)
    {
        if (aim_dot < 0.5f) { return false; }
        if (aim_dot < 1.5f) { return true; }
        return c.block && y <= 0.0f && vy <= 0.0f && state != STUN && state != DASH;
    }
    // Any direction the mouse is moving becomes the direction of the cut
    public bool Angled() { return dotCut && cut_angle > 0.5f; }
    public bool IsSide(int k) { return k == 0 || k == TO_LEFT || k == TO_RIGHT; }
    public int SideOf(float angle) { if (M.Abs(angle) > 90.0f) { return TO_LEFT; } return TO_RIGHT; }
    public void ReadAngle()
    {
        float f = M.Sqrt(flickX * flickX + flickY * flickY);
        if (f > 2.5f && f > bufFlick) { bufFlick = f; bufAngle = Deg(M.Atan2(flickY, flickX)); }
    }
    public void SetAngle(float angle)
    {
        cutAngle = angle; cut = SideOf(angle); lastSide = cut;
        cutRoll = angle; if (cut == TO_LEFT) { cutRoll = Wrap(angle - 180.0f); }
    }

    public int PickSide(Controls c)
    {
        if (bufDot && cut_angle > 0.5f)
        {
            if (flickX * flickX + flickY * flickY > 6.25f) { return SideOf(Deg(M.Atan2(flickY, flickX))); }
            if (c.moveX > 0.4f) { return TO_RIGHT; }
            if (c.moveX < -0.4f) { return TO_LEFT; }
            return 0;
        }
        if (!bufDot)
        {
            float ax = M.Abs(flickX); float ay = M.Abs(flickY);
            if (ax > 2.5f || ay > 2.5f)
            {
                if (ay > ax) { if (flickY > 0.0f) { return OVERHEAD; } return THRUST; }
                if (flickX > 0.0f) { return TO_RIGHT; }
                return TO_LEFT;
            }
            if (c.moveX > 0.4f) { return TO_RIGHT; }
            if (c.moveX < -0.4f) { return TO_LEFT; }
            return 0;
        }
        if (flickX > flick_degrees) { return TO_RIGHT; }
        if (flickX < -flick_degrees) { return TO_LEFT; }
        return 0;
    }

    public void StartCut(int kind, float wx, float wz, float mag)
    {
        if (kind == 0) { kind = TO_LEFT; if (lastSide == TO_LEFT) { kind = TO_RIGHT; } }
        if (kind == TO_LEFT || kind == TO_RIGHT) { lastSide = kind; }
        cut = kind; cutHit = false;
        dotCut = bufDot; swipeLock = false; cutRoll = 0.0f; cutAngle = 0.0f; if (kind == TO_LEFT) { cutAngle = 180.0f; }
        if (Angled() && IsSide(kind) && bufFlick > 0.0f) { SetAngle(bufAngle); }
        if (dotCut) { AimCut(); } else { SteerCut(wx, wz, mag); }
        Enter(CUT);
        swung = false;
    }

    // The swing sound swells before its loudest moment, so it starts early and peaks as the blade moves.
    public void SwingSound()
    {
        float lead = swing_lead; if (cut == OVERHEAD) { lead = lead * 1.2f; } // the overhead plays deeper, so it swells slower
        if (swung || t < Windup(cut) - lead) { return; }
        swung = true;
        if (cut == OVERHEAD) { events = events | EV_HEAVY; } else { events = events | EV_SWING; }
    }

    // Points the cut at the dot, up and down as well as left and right.
    public void AimCut()
    {
        float bx = bagX - x; float bz = bagZ - z;
        if (drawn)
        {
            if (tgtBag) { faceTo = Deg(M.Atan2(bx, bz)); cutPitch = tgtPitch; return; }
            float ax = tgtX - x; float az = tgtZ - z; float al = M.Sqrt(ax * ax + az * az);
            if (al > 0.6f) { faceTo = Deg(M.Atan2(ax, az)); }
            cutPitch = Clamp(Deg(M.Atan2(tgtY - (y + 1.25f), M.Max(0.6f, al))), -45.0f, 50.0f);
            return;
        }
        faceTo = aimYaw; cutPitch = aimPitch;
        if (M.Sqrt(bx * bx + bz * bz) > aim_range) { return; }
        float toBag = Deg(M.Atan2(bx, bz));
        // Swiping through the target: aim where the dot was when the swipe began, not where the swipe carried it.
        if (Angled() && bufFlick > 0.0f && offBag < 0.18f) { swipeLock = true; }
        if (swipeLock) { faceTo = toBag; cutPitch = bagPitch; return; }
        if (M.Abs(Wrap(toBag - faceTo)) < aim_angle) { faceTo = toBag; }
    }

    // No-dot mode: your movement keys steer the cut, and a nearby bag pulls it in.
    public void SteerCut(float wx, float wz, float mag)
    {
        cutPitch = 0.0f; faceTo = yaw; if (mag > 0.3f) { faceTo = Deg(M.Atan2(wx, wz)); }
        float bx = bagX - x; float bz = bagZ - z;
        if (M.Sqrt(bx * bx + bz * bz) >= 5.0f) { return; }
        float toBag = Deg(M.Atan2(bx, bz));
        bool pushed = M.Abs(Wrap(toBag - faceTo)) < 70.0f;
        bool close = M.Sqrt(bx * bx + bz * bz) < Reach(cut) + 1.0f;
        bool looking = M.Abs(Wrap(toBag - yaw)) < 70.0f || M.Abs(Wrap(toBag - camYaw)) < 70.0f;
        if (pushed || (close && looking)) { faceTo = toBag; }
    }

    // Finds what the dot is over: the bag, a pillar, the floor, or open air.
    public void Aim()
    {
        Cast(dotX, dotY, 0.04f); aimX = castX; aimY = castY; aimZ = castZ; aimOnBag = castBag;
        float dx = aimX - x; float dz = aimZ - z; float flat = M.Sqrt(dx * dx + dz * dz);
        aimYaw = camYaw; if (flat > 0.6f) { aimYaw = Deg(M.Atan2(dx, dz)); }
        aimPitch = PitchTo(aimY, flat);
        float qx = bagX - x; float qz = bagZ - z;
        aimInReach = aimOnBag && M.Sqrt(qx * qx + qz * qz) - BAG_R < side_reach;
    }

    public float PitchTo(float high, float flat) { return Clamp(Deg(M.Atan2(high - (y + 1.25f), M.Max(0.6f, flat))), -45.0f, 50.0f); }
    public float TanHalf() { float h = Rad(fov * 0.5f); return M.Sin(h) / M.Cos(h); }

    // What lies under a spot on the screen. pad widens the bag a little.
    public void Cast(float sx, float sy, float pad)
    {
        float cy = Rad(camYaw); float cp = Rad(camPitch); float th = TanHalf();
        float ux = M.Sin(cy) * M.Cos(cp); float uy = -M.Sin(cp); float uz = M.Cos(cy) * M.Cos(cp);
        float ox = camX - ux * cam_distance + M.Cos(cy) * cam_shoulder; float oz = camZ - uz * cam_distance - M.Sin(cy) * cam_shoulder;
        float oy = M.Max(0.25f, camY + cam_height - uy * cam_distance);
        // forward + right + up, by how far the spot is from the middle
        float fx = ux + M.Cos(cy) * sx * th + M.Sin(cy) * M.Sin(cp) * sy * th;
        float fy = uy + M.Cos(cp) * sy * th;
        float fz = uz - M.Sin(cy) * sx * th + M.Cos(cy) * M.Sin(cp) * sy * th;
        float fl = M.Sqrt(fx * fx + fy * fy + fz * fz); fx = fx / fl; fy = fy / fl; fz = fz / fl;
        float skip = cam_distance * 0.85f; float best = 40.0f; castBag = false; // ignore anything between the camera and you
        if (fy < -0.001f) { float f = -oy / fy; if (f > skip && f < best) { best = f; } }
        for (int i = 0; i < PILLARS; i++)
        {
            float h = RayPost(ox, oz, fx, fz, PillarX(i), PillarZ(i), PILLAR_R);
            if (h > skip && h < best && oy + fy * h < 5.0f) { best = h; }
        }
        float b = RayPost(ox, oz, fx, fz, bagX, bagZ, BAG_R + pad); float by = oy + fy * b;
        if (b > skip * 0.75f && b < best && by > 0.38f - pad && by < 1.95f + pad) { best = b; castBag = true; }
        castX = ox + fx * best; castY = oy + fy * best; castZ = oz + fz * best;
    }

    // ---- Drawing and queueing cuts ----
    // Looks along a line for the bag, middle first. Leaves the cast on the bag if found, otherwise on the middle of the line.
    public bool FindOnLine(float ax, float ay, float bx, float by)
    {
        for (int i = 0; i <= 12; i++)
        {
            float k = 0.5f + (float)((i + 1) / 2) / 12.0f; if (i % 2 == 0) { k = 1.0f - k; }
            Cast(ax + (bx - ax) * k, ay + (by - ay) * k, 0.2f);
            if (castBag) { return true; }
        }
        // Fast strokes often pass just over or under. If any part of the line points at a nearby bag, it still counts.
        float qx = bagX - x; float qz = bagZ - z; float reachable = M.Sqrt(qx * qx + qz * qz);
        if (reachable < aim_range && draw_help > 0.0f)
        {
            float toBag = Deg(M.Atan2(qx, qz)); float half = Deg(M.Atan2(BAG_R, M.Max(0.5f, reachable)));
            for (int i = 0; i <= 12; i++)
            {
                float k = (float)i / 12.0f; Cast(ax + (bx - ax) * k, ay + (by - ay) * k, 0.0f);
                float dx = castX - x; float dz = castZ - z;
                if (dx * dx + dz * dz > 0.3f && M.Abs(Wrap(Deg(M.Atan2(dx, dz)) - toBag)) < half + draw_help) { return true; }
            }
        }
        Cast((ax + bx) * 0.5f, (ay + by) * 0.5f, 0.0f);
        return false;
    }

    public void QueueLine(Controls c)
    {
        float dx = dotX - drawX; float dy = dotY - drawY;
        if (dx * dx + dy * dy > draw_min * draw_min)
        {
            float angle = Deg(M.Atan2(dy, dx)); QueueCut(SideOf(angle), angle, drawX, drawY, dotX, dotY);
            return;
        }
        // A tap without drawing: a level cut at the dot
        int kind = 0; if (c.moveX > 0.4f) { kind = TO_RIGHT; } if (c.moveX < -0.4f) { kind = TO_LEFT; }
        QueueCut(kind, 0.0f, dotX, dotY, dotX, dotY);
    }

    public void QueueCut(int kind, float angle, float ax, float ay, float bx, float by)
    {
        if (queued >= QUEUE || (float)queued >= cut_queue) { return; }
        bool on = FindOnLine(ax, ay, bx, by); int q = queued; queued = queued + 1;
        if (on) { castY = Clamp(castY, 0.55f, 1.6f); } // the edge of the bag still means the bag
        float dx = castX - x; float dz = castZ - z;
        qKind[q] = kind; qAngle[q] = angle; qBag[q] = on; qPitch[q] = PitchTo(castY, M.Sqrt(dx * dx + dz * dz));
        qAimX[q] = castX; qAimY[q] = castY; qAimZ[q] = castZ; qX0[q] = ax; qY0[q] = ay; qX1[q] = bx; qY1[q] = by;
    }

    public void ClearQueue() { queued = 0; drawing = false; }

    public void StartQueued()
    {
        int kind = qKind[0]; float angle = qAngle[0]; bool line = qX0[0] != qX1[0] || qY0[0] != qY1[0];
        tgtBag = qBag[0]; tgtPitch = qPitch[0]; tgtX = qAimX[0]; tgtY = qAimY[0]; tgtZ = qAimZ[0];
        for (int i = 1; i < queued; i++)
        {
            qKind[i - 1] = qKind[i]; qAngle[i - 1] = qAngle[i]; qBag[i - 1] = qBag[i]; qPitch[i - 1] = qPitch[i];
            qAimX[i - 1] = qAimX[i]; qAimY[i - 1] = qAimY[i]; qAimZ[i - 1] = qAimZ[i];
            qX0[i - 1] = qX0[i]; qY0[i - 1] = qY0[i]; qX1[i - 1] = qX1[i]; qY1[i - 1] = qY1[i];
        }
        queued = queued - 1; drawn = true; bufDot = true; bufFlick = 0.0f;
        StartCut(kind, 0.0f, 0.0f, 0.0f);
        if (line) { SetAngle(angle); }
    }

    // Distance along a ray to an upright post, or -1
    public static float RayPost(float ox, float oz, float fx, float fz, float cx, float cz, float r)
    {
        float a = fx * fx + fz * fz; if (a < 0.0001f) { return -1.0f; }
        float dx = ox - cx; float dz = oz - cz; float b = dx * fx + dz * fz; float q = b * b - a * (dx * dx + dz * dz - r * r);
        if (q < 0.0f) { return -1.0f; }
        return (-b - M.Sqrt(q)) / a;
    }

    public bool BagInFace(float dist)
    {
        float bx = bagX - x; float bz = bagZ - z;
        if (M.Sqrt(bx * bx + bz * bz) > dist) { return false; }
        return M.Abs(Wrap(Deg(M.Atan2(bx, bz)) - faceTo)) < 60.0f;
    }

    public void TryHit()
    {
        float p = (t - Windup(cut)) / Active(cut);
        if (p < 0.0f || p > 1.0f) { return; }
        float bx = bagX - x; float bz = bagZ - z; float d = M.Sqrt(bx * bx + bz * bz);
        if (d - BAG_R > Reach(cut) || y > 2.1f) { return; }
        float rel = Wrap(Deg(M.Atan2(bx, bz)) - yaw);
        // The bag has width: clipping its edge counts.
        float edge = 90.0f; if (d > BAG_R + 0.02f) { edge = Deg(M.Atan2(BAG_R, M.Sqrt(d * d - BAG_R * BAG_R))); }
        float wide = Arc(cut) * 0.5f + edge;
        if (cutRoll != 0.0f) { wide = edge + Arc(cut) * 0.5f * (1.0f - 0.8f * M.Abs(M.Sin(Rad(cutRoll)))); }
        if (!dotCut) { wide = 100.0f; if (cut == OVERHEAD) { wide = 30.0f; } if (cut == THRUST) { wide = 18.0f; } }
        if (M.Abs(rel) > wide) { return; }
        // A side cut lands when the blade reaches the bag, not when the swing starts.
        float across = rel * M.Cos(Rad(cutRoll)); // a steep cut meets the bag as it passes the middle
        if (cut == TO_RIGHT && Sweep(p) < across) { return; }
        if (cut == TO_LEFT && Sweep(p) > across) { return; }
        if (cut == OVERHEAD && p < 0.55f) { return; }
        if (cut == THRUST && p < 0.3f) { return; }
        // Aim over or under the bag and you miss it. The overhead sweeps top to bottom, so height does not matter.
        float high = y + 1.25f + M.Sin(Rad(cutPitch)) / M.Cos(Rad(cutPitch)) * M.Max(0.0f, d - BAG_R);
        if (dotCut && cut != OVERHEAD && (high < 0.25f || high > 2.1f)) { return; }
        cutHit = true; combo = combo + 1; comboT = 0.0f; totalDamage = totalDamage + Damage(cut);
        guard = M.Min(guard_max, guard + guard_on_hit);
        float fx = M.Sin(Rad(yaw)); float fz = M.Cos(Rad(yaw));
        float side = 0.0f; if (cut == TO_RIGHT) { side = 0.75f * M.Cos(Rad(cutRoll)); } if (cut == TO_LEFT) { side = -0.75f * M.Cos(Rad(cutRoll)); }
        float k = Knock(cut);
        bagVX = bagVX * 0.3f + (fx + fz * side) * k; bagVZ = bagVZ * 0.3f + (fz - fx * side) * k;
        bagSquash = 0.3f + 0.35f * M.Max(0.0f, -M.Sin(Rad(cutAngle))) * M.Abs(M.Sin(Rad(cutRoll))); if (cut == OVERHEAD) { bagSquash = 0.8f; }
        bagState = 0; bagT = 0.0f;
        freeze = Freeze(cut); AddShake(Damage(cut) / 28.0f);
        if (cut == OVERHEAD) { events = events | EV_BIGHIT; } else { events = events | EV_HIT; }
        if (y > 0.0f && vy < 2.0f) { vy = 2.0f; }
    }

    // ---- Sandbag ----
    public void StepBag(float dt)
    {
        bagSquash = bagSquash * M.Exp(-9.0f * dt); bagT = bagT + dt;
        float px = x - bagX; float pz = z - bagZ; float d = M.Sqrt(px * px + pz * pz); if (d < 0.001f) { d = 0.001f; }
        if (bagState == 0)
        {
            bagVX = bagVX + (-bag_spring * bagX - bag_damp * bagVX) * dt; bagVZ = bagVZ + (-bag_spring * bagZ - bag_damp * bagVZ) * dt;
            bagX = bagX + bagVX * dt; bagZ = bagZ + bagVZ * dt;
            float r = M.Sqrt(bagX * bagX + bagZ * bagZ);
            if (r > 2.2f) { bagX = bagX * 2.2f / r; bagZ = bagZ * 2.2f / r; bagVX = bagVX * 0.5f; bagVZ = bagVZ * 0.5f; }
            if (bagFights && bagT > bag_every && d < 4.5f)
            {
                bagState = 1; bagT = 0.0f; bagFromX = bagX; bagFromZ = bagZ;
                bagDirX = px / d; bagDirZ = pz / d; bagVX = 0.0f; bagVZ = 0.0f;
            }
        }
        else if (bagState == 1)
        {
            float p = Clamp(bagT / bag_warn, 0.0f, 1.0f); float e = 1.0f - (1.0f - p) * (1.0f - p);
            bagX = bagFromX + (-bagDirX * 1.1f - bagFromX) * e; bagZ = bagFromZ + (-bagDirZ * 1.1f - bagFromZ) * e;
            if (p >= 1.0f)
            {
                bagState = 2; bagT = 0.0f; bagFromX = bagX; bagFromZ = bagZ;
                float qx = x; float qz = z; float ql = M.Sqrt(qx * qx + qz * qz); if (ql < 0.001f) { ql = 0.001f; }
                float reachOut = Clamp(ql - 0.8f, 0.4f, 2.4f); bagDirX = qx / ql; bagDirZ = qz / ql;
                bagToX = bagDirX * reachOut; bagToZ = bagDirZ * reachOut;
            }
        }
        else
        {
            float p = Clamp(bagT / 0.1f, 0.0f, 1.0f);
            bagX = bagFromX + (bagToX - bagFromX) * p; bagZ = bagFromZ + (bagToZ - bagFromZ) * p;
            if (p >= 1.0f)
            {
                bagState = 0; bagT = 0.0f; bagVX = bagDirX * 3.0f; bagVZ = bagDirZ * 3.0f;
                px = x - bagX; pz = z - bagZ;
                if (M.Sqrt(px * px + pz * pz) < 1.35f && y < 1.4f && state != DASH) { TakeHit(); }
            }
        }
    }

    public void TakeHit()
    {
        float bx = bagX - x; float bz = bagZ - z;
        bool facing = M.Abs(Wrap(Deg(M.Atan2(bx, bz)) - yaw)) < 90.0f;
        if (blocking && facing && blockT <= parry_window)
        {
            guard = M.Min(guard_max, guard + parry_refund); freeze = 0.10f; AddShake(0.5f);
            bagVX = -bagDirX * 10.0f; bagVZ = -bagDirZ * 10.0f; events = events | EV_PARRY;
            return;
        }
        if (blocking && facing)
        {
            guard = guard - block_cost; freeze = 0.04f; AddShake(0.3f); vx = bagDirX * 6.0f; vz = bagDirZ * 6.0f;
            bagVX = -bagDirX * 3.0f; bagVZ = -bagDirZ * 3.0f; events = events | EV_BLOCK;
            if (guard > 0.0f) { return; }
            guard = guard_max * 0.4f; blocking = false; stunFor = 0.9f; ClearQueue(); Enter(STUN); events = events | EV_BREAK;
            return;
        }
        blocking = false; combo = 0; stunFor = 0.35f; ClearQueue(); Enter(STUN); freeze = 0.07f; AddShake(0.8f);
        vx = bagDirX * 8.0f; vz = bagDirZ * 8.0f; events = events | EV_HURT;
    }

    public float GuardYaw()
    {
        if (aim_dot > 0.5f) { return aimYaw; }
        float bx = bagX - x; float bz = bagZ - z;
        if (M.Sqrt(bx * bx + bz * bz) < 5.0f) { return Deg(M.Atan2(bx, bz)); }
        return camYaw;
    }

    // ---- Collisions ----
    public float PillarX(int i) { return M.Sin(Rad(22.5f + 360.0f / PILLARS * i)) * PILLAR_RING; }
    public float PillarZ(int i) { return M.Cos(Rad(22.5f + 360.0f / PILLARS * i)) * PILLAR_RING; }

    public void PushOut(float cx, float cz, float r)
    {
        float dx = x - cx; float dz = z - cz; float d = M.Sqrt(dx * dx + dz * dz);
        if (d >= r) { return; }
        if (d < 0.001f) { dz = -1.0f; d = 1.0f; dx = 0.0f; }
        float nx = dx / d; float nz = dz / d; x = cx + nx * r; z = cz + nz * r;
        float into = vx * nx + vz * nz; if (into < 0.0f) { vx = vx - nx * into; vz = vz - nz * into; }
    }

    public void Walls()
    {
        for (int i = 0; i < PILLARS; i++) { PushOut(PillarX(i), PillarZ(i), PILLAR_R + BODY_R); }
        if (y < 1.9f)
        {
            float bx = x - bagX; float bz = z - bagZ;
            if (M.Sqrt(bx * bx + bz * bz) < BAG_R + BODY_R && bagState == 0) { bagVX = bagVX + vx * 0.05f; bagVZ = bagVZ + vz * 0.05f; }
            PushOut(bagX, bagZ, BAG_R + BODY_R);
        }
        float d = M.Sqrt(x * x + z * z); float edge = ARENA_R - BODY_R;
        if (d > edge)
        {
            float nx = x / d; float nz = z / d; x = nx * edge; z = nz * edge;
            float into = vx * nx + vz * nz; if (into > 0.0f) { vx = vx - nx * into; vz = vz - nz * into; }
        }
    }

    // ---- Animation (all poses are computed, so timing changes never need new art) ----
    public void Enter(int s) { state = s; t = 0.0f; poseFrom = pose; }

    public Pose MakePose(float hx, float hy, float hz, float by, float bp, float lean, float twist)
    {
        Pose p = new Pose(); p.hx = hx; p.hy = hy; p.hz = hz; p.yaw = by; p.pitch = bp; p.lean = lean; p.twist = twist; p.squash = 1.0f; p.roll = 0.0f; p.lift = 0.0f; return p;
    }
    public Pose Mix(Pose a, Pose b, float k)
    {
        Pose p = new Pose();
        p.hx = a.hx + (b.hx - a.hx) * k; p.hy = a.hy + (b.hy - a.hy) * k; p.hz = a.hz + (b.hz - a.hz) * k;
        p.yaw = a.yaw + (b.yaw - a.yaw) * k; p.pitch = a.pitch + (b.pitch - a.pitch) * k;
        p.lean = a.lean + (b.lean - a.lean) * k; p.twist = a.twist + (b.twist - a.twist) * k; p.squash = a.squash + (b.squash - a.squash) * k; p.roll = a.roll + (b.roll - a.roll) * k; p.lift = a.lift + (b.lift - a.lift) * k;
        return p;
    }
    public Pose IdlePose() { return MakePose(0.36f, 1.02f, 0.36f, -14.0f, 42.0f, 2.0f, 12.0f); }
    public Pose RunPose() { return MakePose(0.50f, 0.92f, -0.22f, 155.0f, -6.0f, 14.0f, 18.0f); }
    public Pose GuardPose() { return MakePose(-0.34f, 1.18f, 0.50f, 68.0f, 28.0f, -3.0f, -14.0f); }

    // Where the blade is during a cut. p: 0 = drawn back, 1 = fully through.
    // Sideways position of the blade within its swing. A cut toward the floor stops short so the tip stays above ground.
    public float Sweep(float p)
    {
        float from = 120.0f; float to = 120.0f; float s = M.Sin(Rad(cutAngle)); float steep = M.Sqrt(M.Abs(M.Sin(Rad(cutRoll))));
        if (steep > 0.01f) { if (s < 0.0f) { to = 120.0f - 96.0f * steep; } else { from = 120.0f - 96.0f * steep; } }
        float a = -from + (from + to) * p;
        if (cut == TO_LEFT) { return -a; }
        return a;
    }

    public Pose CutPose(int k, float p)
    {
        if (k == OVERHEAD)
        {
            float low = Clamp(cutPitch - 35.0f, -65.0f, 25.0f); // finishes through the dot
            float bp = 145.0f + (low - 145.0f) * p; float r = Rad(bp);
            return MakePose(0.06f, 1.38f + M.Sin(r) * 0.45f, 0.10f + M.Cos(r) * 0.50f, 0.0f, bp, -12.0f + 34.0f * p, 0.0f);
        }
        if (k == THRUST)
        {
            if (!dotCut) { return MakePose(0.34f - 0.26f * p, 1.12f + 0.10f * p, -0.32f + 1.22f * p, 0.0f, 0.0f, -4.0f + 22.0f * p, 38.0f - 62.0f * p); }
            float r = Rad(cutPitch); float push = -0.32f + 1.22f * p;
            return MakePose(0.34f - 0.26f * p, 1.18f + 0.05f * p + M.Sin(r) * push, M.Cos(r) * push, 0.0f, cutPitch, -4.0f + 22.0f * p, 38.0f - 62.0f * p);
        }
        float a = 120.0f - 240.0f * p; float tilt = 10.0f - 16.0f * p;
        if (k == TO_RIGHT) { a = -a; }
        if (cutRoll != 0.0f)
        {
            a = Sweep(p); float tip = Rad(a); float rr = Rad(cutRoll); float down = -M.Sin(Rad(cutAngle));
            float lift = Clamp(cutPitch, -18.0f, 40.0f); if (lift < 0.0f || down > 0.0f) { lift = lift * (1.0f - 0.9f * M.Sqrt(M.Abs(M.Sin(rr)))); }
            V grip = LiftBy(Vec(M.Sin(tip) * M.Cos(rr) * 0.58f, M.Sin(tip) * M.Sin(rr) * 0.58f, M.Cos(tip) * 0.58f), lift);
            Pose o = MakePose(grip.x, 1.18f + grip.y + 0.16f * p * M.Max(0.0f, down), grip.z + 0.05f, a, 0.0f, 4.0f + 6.0f * p + down * (-10.0f + 26.0f * p), a * 0.40f * M.Cos(rr));
            o.roll = cutRoll; o.lift = lift; return o;
        }
        float ar = Rad(a);
        float rise = cutPitch * M.Cos(ar); // tips the whole swing so its middle passes through the dot
        return MakePose(M.Sin(ar) * 0.58f, 1.16f + M.Sin(Rad(rise)) * 0.5f, M.Cos(ar) * 0.58f + 0.05f, a, tilt + rise, 4.0f + 6.0f * p, a * 0.40f);
    }

    public void StepPose(float dt)
    {
        if (state == CUT)
        {
            float w = Windup(cut); float a = Active(cut); float r = Recovery(cut);
            if (t < w) { float q = Clamp(t / (w * 0.7f), 0.0f, 1.0f); q = 1.0f - (1.0f - q) * (1.0f - q) * (1.0f - q);
                if (Angled() && IsSide(cut)) { pose = Mix(pose, CutPose(cut, 0.0f), 1.0f - M.Exp(-42.0f * dt)); return; } // chases, so a late swipe can still bend it
                pose = Mix(poseFrom, CutPose(cut, 0.0f), q); return; }
            if (t < w + a) { pose = CutPose(cut, (t - w) / a); return; }
            float e = Clamp(((t - w - a) / r - 0.35f) / 0.65f, 0.0f, 1.0f); e = e * e * (3.0f - 2.0f * e);
            pose = Mix(CutPose(cut, 1.0f), IdlePose(), e);
            return;
        }
        Pose goal = IdlePose(); float speed = M.Sqrt(vx * vx + vz * vz); float rate = 16.0f;
        if (state == DASH) { goal = RunPose(); goal.lean = 30.0f; goal.squash = 0.86f; rate = 40.0f; }
        else if (state == STUN) { goal.lean = -22.0f; goal.pitch = -20.0f; rate = 30.0f; }
        else if (blocking) { goal = GuardPose(); rate = 45.0f; }
        else { goal = Mix(goal, RunPose(), Clamp(speed / run_speed, 0.0f, 1.0f)); }
        if (y > 0.0f && state == MOVE) { goal.squash = 1.0f + Clamp(vy * 0.018f, -0.05f, 0.16f); }
        if (landT < 0.09f) { goal.squash = 0.78f; rate = 45.0f; }
        pose = Mix(pose, goal, 1.0f - M.Exp(-rate * dt));
    }

    // ---- Camera ----
    public void AddShake(float amount) { shake = M.Min(1.2f, shake + amount); }

    public void Camera(float dt)
    {
        float k = 1.0f - M.Exp(-cam_follow * dt);
        float px = prevX + (x - prevX) * alpha; float py = prevY + (y - prevY) * alpha; float pz = prevZ + (z - prevZ) * alpha;
        camX = camX + (px - camX) * k; camZ = camZ + (pz - camZ) * k; camY = camY + (py * 0.6f - camY) * k;
        float cy = Rad(camYaw); float cp = Rad(camPitch);
        float fx = M.Sin(cy) * M.Cos(cp); float fy = -M.Sin(cp); float fz = M.Cos(cy) * M.Cos(cp);
        eyeX = camX - fx * cam_distance + M.Cos(cy) * cam_shoulder; eyeZ = camZ - fz * cam_distance - M.Sin(cy) * cam_shoulder;
        eyeY = M.Max(0.25f, camY + cam_height - fy * cam_distance);
        shake = shake * M.Exp(-9.0f * dt); shakeT = shakeT + dt;
        float s = shake * shake * 0.22f * cam_shake;
        eyeX = eyeX + M.Sin(shakeT * 97.0f) * s; eyeY = eyeY + M.Sin(shakeT * 113.0f + 1.0f) * s; eyeZ = eyeZ + M.Sin(shakeT * 89.0f + 2.0f) * s;
        eyeRoll = M.Sin(shakeT * 71.0f) * s * 9.0f;
        float want = 0.0f; if (state == DASH) { want = cam_dash_zoom; }
        fovKick = fovKick + (want - fovKick) * (1.0f - M.Exp(-16.0f * dt)); fov = cam_fov + fovKick;
    }

    // ---- Drawing: the figure as a list of pieces. FighterView attaches models to them by position in the list. ----
    public const int MAX_BONES = 96; public const int MAX_ARENA = 260; public const int TRAIL = 16;
    public const int C_CLOTH = 0; public const int C_SKIN = 1; public const int C_STEEL = 2; public const int C_SCARF = 3; public const int C_HAIR = 4;
    public const int C_CANVAS = 5; public const int C_STONE = 6; public const int C_STONE_DARK = 7; public const int C_STONE_LIGHT = 8; public const int C_WARN = 9; public const int C_TRAIL = 10;
    public const int COLOURS = 11;
    public Bone[] bones = new Bone[MAX_BONES]; public int boneCount = 0;
    public Bone[] arena = new Bone[MAX_ARENA]; public int arenaCount = 0;
    public V[] trailA = new V[TRAIL]; public V[] trailB = new V[TRAIL]; public float[] trailAge = new float[TRAIL]; public int trailCount = 0;
    public V[] scarf = new V[5]; public bool scarfReady = false; public float stride = 0.0f; public float drawYaw = 0.0f;

    // Red, green, blue of each colour, 0..1
    public static float Colour(int c, int channel)
    {
        V v = Vec(0.10f, 0.11f, 0.20f);
        if (c == C_SKIN) { v = Vec(0.95f, 0.74f, 0.60f); } if (c == C_STEEL) { v = Vec(0.86f, 0.92f, 0.98f); }
        if (c == C_SCARF) { v = Vec(0.05f, 0.70f, 0.72f); } if (c == C_HAIR) { v = Vec(0.90f, 0.90f, 0.96f); }
        if (c == C_CANVAS) { v = Vec(0.85f, 0.80f, 0.62f); } if (c == C_STONE) { v = Vec(0.50f, 0.25f, 0.17f); }
        if (c == C_STONE_DARK) { v = Vec(0.32f, 0.14f, 0.10f); } if (c == C_STONE_LIGHT) { v = Vec(0.66f, 0.37f, 0.25f); }
        if (c == C_WARN) { v = Vec(0.45f, 0.95f, 1.0f); } if (c == C_TRAIL) { v = Vec(1.0f, 1.0f, 1.0f); }
        if (channel == 0) { return v.x; } if (channel == 1) { return v.y; } return v.z;
    }

    public static V Vec(float x, float y, float z) { V v = new V(); v.x = x; v.y = y; v.z = z; return v; }
    public static V Add(V a, V b) { return Vec(a.x + b.x, a.y + b.y, a.z + b.z); }
    public static V Sub(V a, V b) { return Vec(a.x - b.x, a.y - b.y, a.z - b.z); }
    public static V Mul(V a, float k) { return Vec(a.x * k, a.y * k, a.z * k); }
    public static V Mid(V a, V b, float k) { return Add(a, Mul(Sub(b, a), k)); }
    public static float Len(V a) { return M.Sqrt(a.x * a.x + a.y * a.y + a.z * a.z); }
    public static V Norm(V a) { float l = Len(a); if (l < 0.0001f) { return Vec(0.0f, 1.0f, 0.0f); } return Mul(a, 1.0f / l); }
    public static float Dot(V a, V b) { return a.x * b.x + a.y * b.y + a.z * b.z; }
    public static V Turn(V p, float deg) { float r = Rad(deg); return Vec(p.x * M.Cos(r) + p.z * M.Sin(r), p.y, -p.x * M.Sin(r) + p.z * M.Cos(r)); }
    // Tips a point forward around the feet
    public static V Tip(V p, float deg) { float r = Rad(deg); return Vec(p.x, p.y * M.Cos(r) - p.z * M.Sin(r), p.y * M.Sin(r) + p.z * M.Cos(r)); }

    // Tilts a point around the forward axis: right goes toward up
    public static V RollBy(V p, float deg) { if (deg == 0.0f) { return p; } float r = Rad(deg); return Vec(p.x * M.Cos(r) - p.y * M.Sin(r), p.x * M.Sin(r) + p.y * M.Cos(r), p.z); }

    // Tilts a point around the sideways axis: forward goes toward up
    public static V LiftBy(V p, float deg) { if (deg == 0.0f) { return p; } float r = Rad(deg); return Vec(p.x, p.y * M.Cos(r) + p.z * M.Sin(r), p.z * M.Cos(r) - p.y * M.Sin(r)); }

    public static Bone Piece(V a, V b, V up, float w, float h, int shape, int colour)
    {
        Bone o = new Bone(); o.a = a; o.b = b; o.up = up; o.w = w; o.h = h; o.shape = shape; o.colour = colour; return o;
    }
    public void Draw(V a, V b, V up, float w, float h, int shape, int colour)
    {
        if (boneCount < MAX_BONES) { bones[boneCount] = Piece(a, b, up, w, h, shape, colour); boneCount = boneCount + 1; }
    }
    public void Build(V a, V b, V up, float w, float h, int shape, int colour)
    {
        if (arenaCount < MAX_ARENA) { arena[arenaCount] = Piece(a, b, up, w, h, shape, colour); arenaCount = arenaCount + 1; }
    }

    // Elbow or knee: the bend between two points, leaning toward hint
    public static V Bend(V a, V b, float upper, float lower, V hint)
    {
        V d = Sub(b, a); float l = M.Max(0.05f, M.Min(Len(d), upper + lower - 0.001f)); V n = Norm(d);
        float along = (upper * upper - lower * lower + l * l) / (2.0f * l);
        float off = M.Sqrt(M.Max(0.0f, upper * upper - along * along));
        V side = Norm(Sub(hint, Mul(n, Dot(hint, n))));
        return Add(a, Add(Mul(n, along), Mul(side, off)));
    }

    public void BuildArena()
    {
        arenaCount = 0; V up = Vec(0.0f, 1.0f, 0.0f); V fwd = Vec(0.0f, 0.0f, 1.0f);
        Build(Vec(0.0f, -0.5f, 0.0f), Vec(0.0f, 0.0f, 0.0f), fwd, 32.0f, 32.0f, 1, C_STONE);
        // Paving joints. They also let your eye judge speed.
        for (int ring = 1; ring <= 4; ring++)
        {
            float r = 3.4f * (float)ring; int n = 12 + ring * 6;
            for (int i = 0; i < n; i++)
            {
                float a = 360.0f / (float)n * (float)i; float b = 360.0f / (float)n * (float)(i + 1);
                Build(Turn(Vec(0.0f, 0.004f, r), a), Turn(Vec(0.0f, 0.004f, r), b), up, 0.05f, 0.012f, 0, C_STONE_DARK);
                if (i % 2 == ring % 2) { Build(Turn(Vec(0.0f, 0.004f, r - 3.4f), a), Turn(Vec(0.0f, 0.004f, r), a), up, 0.05f, 0.012f, 0, C_STONE_DARK); }
            }
        }
        for (int i = 0; i < PILLARS; i++)
        {
            float px = PillarX(i); float pz = PillarZ(i); float tall = 5.0f; if (i % 3 == 1) { tall = 3.1f; }
            Build(Vec(px, 0.0f, pz), Vec(px, 0.45f, pz), fwd, 1.7f, 1.7f, 1, C_STONE_DARK);
            Build(Vec(px, 0.45f, pz), Vec(px, tall, pz), fwd, 1.25f, 1.25f, 1, C_STONE_LIGHT);
            if (tall > 4.0f) { Build(Vec(px, tall, pz), Vec(px, tall + 0.4f, pz), fwd, 1.8f, 1.8f, 0, C_STONE_DARK); }
        }
        for (int i = 0; i < 32; i++)
        {
            float tall = 1.3f; if (i % 4 == 0) { tall = 1.9f; }
            V a = Turn(Vec(0.0f, tall * 0.5f, 15.4f), 11.25f * (float)i); V b = Turn(Vec(0.0f, tall * 0.5f, 15.4f), 11.25f * (float)(i + 1));
            int col = C_STONE_LIGHT; if (i % 2 == 0) { col = C_STONE_DARK; }
            Build(a, b, up, 0.8f, tall, 0, col);
        }
    }

    public V At(V local, float lean, float squash, V foot, float face)
    {
        local.y = local.y * squash; return Add(foot, Turn(Tip(local, lean), face));
    }

    public void BuildFigure(float dt)
    {
        boneCount = 0; V up = Vec(0.0f, 1.0f, 0.0f);
        Pose p = Mix(prevPose, pose, alpha);
        V foot = Vec(prevX + (x - prevX) * alpha, prevY + (y - prevY) * alpha, prevZ + (z - prevZ) * alpha);
        float face = prevYaw + Wrap(yaw - prevYaw) * alpha; drawYaw = face;
        V ahead = Turn(Vec(0.0f, 0.0f, 1.0f), face); V right = Turn(Vec(1.0f, 0.0f, 0.0f), face);
        float speed = M.Sqrt(vx * vx + vz * vz); float go = Clamp(speed / run_speed, 0.0f, 1.0f);
        float drop = 0.05f + go * 0.05f; if (state == CUT) { drop = 0.13f; } if (blocking) { drop = 0.10f; }

        // Torso and head
        V hip = At(Vec(0.0f, 0.95f - drop, 0.0f), p.lean, p.squash, foot, face);
        V neck = At(Vec(0.0f, 1.45f - drop, 0.0f), p.lean, p.squash, foot, face);
        V chestF = Turn(ahead, p.twist); V chestR = Turn(right, p.twist);
        Draw(hip, neck, chestF, 0.36f, 0.22f, 0, C_CLOTH);
        Draw(Add(hip, Mul(up, -0.03f)), Add(hip, Mul(up, 0.06f)), chestF, 0.39f, 0.25f, 0, C_SCARF);
        V headLow = Add(neck, Mul(up, 0.05f)); V headTop = Add(headLow, Add(Mul(up, 0.29f), Mul(ahead, 0.03f)));
        Draw(headLow, headTop, ahead, 0.25f, 0.27f, 2, C_SKIN);
        // Hair: spikes swept back
        for (int i = 0; i < 5; i++)
        {
            float s = (float)i - 2.0f; V root = Add(headTop, Add(Mul(right, s * 0.035f), Add(Mul(up, -0.10f), Mul(ahead, -0.05f))));
            V tip = Add(root, Add(Mul(right, s * 0.045f), Add(Mul(up, 0.20f - M.Abs(s) * 0.06f - go * 0.08f), Mul(ahead, -0.14f - go * 0.10f))));
            Draw(root, tip, up, 0.07f, 0.08f, 0, C_HAIR);
        }
        Draw(Add(headTop, Add(Mul(up, -0.09f), Mul(ahead, -0.14f))), Add(headTop, Add(Mul(up, -0.02f), Mul(ahead, 0.09f))), up, 0.24f, 0.09f, 0, C_HAIR);

        // Sword
        V hand = At(Vec(p.hx, p.hy - drop * 0.6f, p.hz), p.lean, p.squash, foot, face);
        float by = Rad(p.yaw); float bp = Rad(p.pitch);
        V blade = Turn(LiftBy(RollBy(Vec(M.Sin(by) * M.Cos(bp), M.Sin(bp), M.Cos(by) * M.Cos(bp)), p.roll), p.lift), face);
        V flat = up; if (M.Abs(blade.y) > 0.6f) { flat = ahead; } // the edge faces along the swing
        if (state == CUT && (cut == TO_LEFT || cut == TO_RIGHT)) 
        {
            flat = Turn(Vec(blade.x, 0.0f, blade.z), 90.0f);
            if (cutRoll != 0.0f) { flat = Turn(LiftBy(RollBy(Vec(M.Cos(by), 0.0f, -M.Sin(by)), p.roll), p.lift), face); }
        }
        V bladeA = Add(hand, Mul(blade, 0.16f)); V bladeB = Add(hand, Mul(blade, 1.28f));
        Draw(Sub(hand, Mul(blade, 0.18f)), Add(hand, Mul(blade, 0.12f)), flat, 0.045f, 0.06f, 0, C_SCARF);
        Draw(Add(hand, Mul(blade, 0.12f)), bladeA, flat, 0.09f, 0.20f, 0, C_STEEL);
        Draw(bladeA, bladeB, flat, 0.022f, 0.085f, 0, C_STEEL);

        // Arms: right hand leads, left joins the grip except at a run
        V down = Add(Mul(up, -1.0f), Mul(ahead, -0.35f));
        V rs = Add(neck, Add(Mul(chestR, 0.23f), Mul(up, -0.06f))); V ls = Add(neck, Add(Mul(chestR, -0.23f), Mul(up, -0.06f)));
        V rh = Mid(rs, hand, M.Min(1.0f, 0.64f / M.Max(0.01f, Len(Sub(hand, rs))))); V re = Bend(rs, rh, 0.33f, 0.32f, Add(down, Mul(right, 0.6f)));
        V grip = Sub(hand, Mul(blade, 0.13f)); float loose = 0.0f; if (state == MOVE && !blocking) { loose = go; } if (state == DASH || y > 0.05f) { loose = 1.0f; } if (state == CUT && cut == THRUST) { loose = 1.0f; }
        V free = At(Vec(-0.36f, 1.02f - drop + M.Sin(stride) * 0.10f * go, -0.10f - M.Sin(stride) * 0.30f * go), p.lean, p.squash, foot, face);
        V lt = Mid(grip, free, loose); V lh = Mid(ls, lt, M.Min(1.0f, 0.64f / M.Max(0.01f, Len(Sub(lt, ls))))); V le = Bend(ls, lh, 0.33f, 0.32f, Add(down, Mul(right, -0.6f)));
        Draw(rs, re, ahead, 0.13f, 0.13f, 0, C_CLOTH); Draw(re, rh, ahead, 0.10f, 0.10f, 0, C_SKIN);
        Draw(ls, le, ahead, 0.13f, 0.13f, 0, C_CLOTH); Draw(le, lh, ahead, 0.10f, 0.10f, 0, C_SKIN);

        // Legs
        V move = ahead; if (speed > 0.3f) { move = Vec(vx / speed, 0.0f, vz / speed); }
        for (int i = 0; i < 2; i++)
        {
            float s = 1.0f; if (i == 1) { s = -1.0f; }
            float ph = stride + (float)i * 3.14159f; V f = Add(foot, Mul(right, s * 0.13f));
            if (y > 0.05f || state == DASH) { f = Add(f, Add(Mul(ahead, s * 0.26f - 0.08f), Mul(up, 0.22f + s * 0.10f))); }
            else if (state == CUT || blocking || go < 0.12f)
            {
                float spread = 0.20f; if (state == CUT) { spread = 0.42f; }
                f = Add(f, Mul(ahead, -s * spread)); f = Add(f, Mul(right, s * 0.05f));
            }
            else { f = Add(f, Add(Mul(move, M.Sin(ph) * 0.52f * go), Mul(up, M.Max(0.0f, M.Cos(ph)) * 0.34f * go))); }
            f.y = f.y + 0.09f;
            V top = Add(hip, Mul(right, s * 0.10f)); V reach = Sub(f, top); float len = Len(reach); if (len > 0.86f) { f = Add(top, Mul(reach, 0.86f / len)); }
            V knee = Bend(top, f, 0.44f, 0.44f, Add(ahead, Mul(right, s * 0.15f)));
            Draw(top, knee, ahead, 0.17f, 0.17f, 0, C_CLOTH); Draw(knee, f, ahead, 0.13f, 0.13f, 0, C_CLOTH);
            Draw(Add(f, Add(Mul(ahead, -0.08f), Mul(up, -0.04f))), Add(f, Add(Mul(ahead, 0.17f), Mul(up, -0.05f))), up, 0.12f, 0.09f, 0, C_SCARF);
        }

        // Scarf: each point drags behind the last
        V root2 = Add(neck, Mul(ahead, -0.12f));
        if (!scarfReady) { for (int i = 0; i < 5; i++) { scarf[i] = Add(root2, Mul(ahead, -0.2f * (float)i)); } scarfReady = true; }
        scarf[0] = root2;
        for (int i = 1; i < 5; i++)
        {
            V want = Add(scarf[i], Vec(0.0f, -1.6f * dt, 0.0f)); V d = Sub(want, scarf[i - 1]); scarf[i] = Add(scarf[i - 1], Mul(Norm(d), 0.22f));
            Draw(scarf[i - 1], scarf[i], up, 0.15f - (float)i * 0.02f, 0.03f, 0, C_SCARF);
        }
        Draw(Add(neck, Mul(up, -0.05f)), Add(neck, Mul(up, 0.06f)), ahead, 0.27f, 0.27f, 0, C_SCARF);

        // Blade trail: a ribbon of the last few blade positions
        for (int i = 0; i < trailCount; i++) { if (freeze <= 0.0f) { trailAge[i] = trailAge[i] + dt; } }
        while (trailCount > 0 && trailAge[trailCount - 1] > 0.12f) { trailCount = trailCount - 1; }
        bool sharp = state == CUT && t >= Windup(cut) - 0.01f && t < Windup(cut) + Active(cut) + 0.02f;
        if (sharp && freeze <= 0.0f)
        {
            int last = M.Low(trailCount, TRAIL - 1);
            for (int i = last; i > 0; i--) { trailA[i] = trailA[i - 1]; trailB[i] = trailB[i - 1]; trailAge[i] = trailAge[i - 1]; }
            trailA[0] = bladeA; trailB[0] = bladeB; trailAge[0] = 0.0f; trailCount = M.Low(trailCount + 1, TRAIL);
        }
        for (int i = 1; i < trailCount; i++)
        {
            float k = 1.0f - trailAge[i] / 0.13f; if (k <= 0.0f || Len(Sub(trailB[i], trailB[i - 1])) > 2.6f) { continue; }
            // Split each gap so fast swings still draw a curve
            V da = Norm(Sub(trailB[i - 1], trailA[i - 1])); V db = Norm(Sub(trailB[i], trailA[i])); V ha = trailA[i - 1]; V hb = trailA[i];
            V last = Add(ha, Mul(da, 0.85f));
            for (int j = 1; j <= 3; j++)
            {
                float q = (float)j / 3.0f; V dir = Norm(Mid(da, db, q)); V next = Add(Mid(ha, hb, q), Mul(dir, 0.85f));
                Draw(last, next, dir, 0.012f, 0.55f * k, 0, C_TRAIL); last = next;
            }
        }

        // Sandbag on its rope
        V bag = Vec(prevBagX + (bagX - prevBagX) * alpha, 1.15f, prevBagZ + (bagZ - prevBagZ) * alpha);
        V hook = Vec(0.0f, 6.5f, 0.0f); V along = Norm(Sub(hook, bag)); float fat = 0.74f * (1.0f + bagSquash * 0.35f); float half = 0.72f * (1.0f - bagSquash * 0.25f);
        int cloth = C_CANVAS; if (bagState == 1) { cloth = C_WARN; }
        Draw(Sub(bag, Mul(along, half)), Add(bag, Mul(along, half)), Vec(0.0f, 0.0f, 1.0f), fat, fat, 1, cloth);
        Draw(Add(bag, Mul(along, half * 0.45f)), Add(bag, Mul(along, half * 0.60f)), Vec(0.0f, 0.0f, 1.0f), fat + 0.03f, fat + 0.03f, 1, C_STONE_DARK);
        Draw(Add(bag, Mul(along, half)), hook, Vec(0.0f, 0.0f, 1.0f), 0.05f, 0.05f, 1, C_STONE_DARK);
    }

    // How far through the dangerous part of the cut the drawn frame is. 0 = blade starts moving, 1 = fully through.
    public float CutProgress() { return (t - TICK * (1.0f - alpha) - Windup(cut)) / Active(cut); }

    // Where a point on the blade is at any moment of the current cut. along = metres from the hand toward the tip.
    public V CutPoint(float p, float along)
    {
        Pose q = CutPose(cut, p);
        V foot = Vec(prevX + (x - prevX) * alpha, prevY + (y - prevY) * alpha, prevZ + (z - prevZ) * alpha);
        V hand = At(Vec(q.hx, q.hy - 0.078f, q.hz), q.lean, q.squash, foot, drawYaw);
        float by = Rad(q.yaw); float bp = Rad(q.pitch);
        V blade = Turn(LiftBy(RollBy(Vec(M.Sin(by) * M.Cos(bp), M.Sin(bp), M.Cos(by) * M.Cos(bp)), q.roll), q.lift), drawYaw);
        return Add(hand, Mul(blade, along));
    }

    // ---- Sound: every effect is generated, so there are no files to import ----
    // kind: 0 swing, 1 heavy swing, 2 hit, 3 big hit, 4 parry, 5 block, 6 dash, 7 step, 8 hurt
    public static float SoundLength(int kind)
    {
        if (kind == 4) { return 0.9f; } if (kind == 3) { return 0.45f; } if (kind == 1) { return 0.42f; } if (kind == 7) { return 0.08f; }
        return 0.26f;
    }
    // Fills one sample at a time; noise is -1..1 and low is a slowly smoothed copy of it.
    public static float SoundSample(int kind, float s, float noise, float low)
    {
        float T = 6.2831853f; float len = SoundLength(kind); float p = s / len;
        if (kind == 0) { float b = M.Sin(p * 3.14159f); return (low * 1.6f + noise * 0.12f) * b * b * 0.7f; }
        if (kind == 1) { float b = Clamp((p - 0.35f) / 0.65f, 0.0f, 1.0f); b = M.Sin(b * 3.14159f); return (low * 2.2f + noise * 0.08f) * b * 0.8f; }
        if (kind == 2) { return M.Sin(T * (150.0f * s - 190.0f * s * s)) * M.Exp(-s * 24.0f) * 0.8f + noise * M.Exp(-s * 90.0f) * 0.7f; }
        if (kind == 3) { return M.Sin(T * (95.0f * s - 70.0f * s * s)) * M.Exp(-s * 10.0f) * 0.95f + noise * M.Exp(-s * 55.0f) * 0.8f; }
        if (kind == 4) { return (M.Sin(T * 2150.0f * s) + M.Sin(T * 3170.0f * s) * 0.7f + M.Sin(T * 4730.0f * s) * 0.5f) * M.Exp(-s * 6.5f) * 0.28f + noise * M.Exp(-s * 160.0f) * 0.5f; }
        if (kind == 5) { return (M.Sin(T * 640.0f * s) + M.Sin(T * 1130.0f * s) * 0.6f) * M.Exp(-s * 26.0f) * 0.4f + noise * M.Exp(-s * 70.0f) * 0.4f; }
        if (kind == 6) { return low * 2.0f * (1.0f - p) * M.Min(1.0f, p * 12.0f) * 0.7f; }
        if (kind == 7) { return (M.Sin(T * 80.0f * s) * 0.5f + low * 0.8f) * (1.0f - p) * 0.5f; }
        return (M.Sin(T * (210.0f * s - 260.0f * s * s)) + noise * 0.4f) * M.Exp(-s * 14.0f) * 0.6f;
    }

    // ---- Small helpers ----
    public static float Rad(float d) { return d * 0.017453293f; }
    public static float Deg(float r) { return r * 57.29578f; }
    public static float Clamp(float v, float lo, float hi) { if (v < lo) { return lo; } if (v > hi) { return hi; } return v; }
    public static float Wrap(float a) { while (a > 180.0f) { a = a - 360.0f; } while (a < -180.0f) { a = a + 360.0f; } return a; }
    public static float TurnTo(float from, float to, float most) { float d = Wrap(to - from); return Wrap(from + Clamp(d, -most, most)); }
}

public static class FeelFile
{
    // Reads "name = value  # note" lines. Returns the names it did not recognise.
    public static string Apply(Sim sim, string text)
    {
        string bad = "";
        foreach (string raw in text.Split('\n'))
        {
            string line = raw; int hash = line.IndexOf('#'); if (hash >= 0) { line = line.Substring(0, hash); }
            int eq = line.IndexOf('='); if (eq < 0) { continue; }
            string name = line.Substring(0, eq).Trim(); string num = line.Substring(eq + 1).Trim();
            float v;
            if (!float.TryParse(num, NumberStyles.Float, CultureInfo.InvariantCulture, out v) || !sim.Set(name, v)) { bad += name + " "; }
        }
        return bad;
    }
}
}
