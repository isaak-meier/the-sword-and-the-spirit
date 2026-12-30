// How a sword fight ends. Someone thrown on his back can be stabbed through the heart, unless he rolls away in time. A cut that takes the last of
// someone's health on his feet becomes a slice across the neck: one step past him, a held breath, and he falls.
namespace SwordAndSpirit.Core
{
public partial class Sim
{
    public const int KILL = 7;                                                                   // state: the neck slice, from the coil to flicking the blade clean
    public const int NOTE_BLEED = 26, NOTE_SLICE = 27, NOTE_STAB = 28, NOTE_COLLAPSE = 29;       // bleed: power = how much, perfect = a small pool on the ground
    public const int WHOLE = 0, SLICED = 1, STABBED = 2;
    const float COIL = 0.24f, SLICE_AT = 0.285f, PASSED = 0.34f, FLICK = 0.80f, BUCKLE = 0.74f;  // moments of the slice, as shares of kill_time
    const float CHEST = 1.18f, OVER_HIM = 0.78f;                                                 // how far from his feet the heart is when he lies down, and how far from it the other one stands

    public int slain = WHOLE;            // how he went
    public bool stabbing = false;        // this finisher is the stab
    public Sim prey; float killX = 0.0f; float killZ = 1.0f; bool through = false; bool dropped_ = false;
    public float bloody = 0.0f;          // 1 = his blade is wet, until he flicks it clean
    public float killIn = 0.0f;          // 0..1, how far the camera has moved round to watch
    float killAge = 9.0f; float getUp = 0.0f;

    void ResetKill() { slain = WHOLE; stabbing = false; smashing = false; smashed = false; prey = null; through = false; dropped_ = false; bloody = 0.0f; killAge = 9.0f; getUp = 0.0f; }

    // On his back, and not up again just yet
    public bool Down() { return state == STUN && tripped && !flung && !fallen && Grounded() && t < stunFor - 0.12f; }
    float ChestX() { return x - M.Sin(Rad(yaw)) * CHEST; }
    float ChestZ() { return z - M.Cos(Rad(yaw)) * CHEST; }

    // Is there someone on his back within a leap?
    public bool StabReady()
    {
        Sim r = rival; if (r == null || kill_moves < 0.5f || !Skilled() || fallen || winded || !Grounded() || !r.Down() || r.doomer != null || M.Abs(r.y - y) > 0.5f) { return false; }
        float dx = r.ChestX() - x; float dz = r.ChestZ() - z; return dx * dx + dz * dz < stab_reach * stab_reach;
    }

    void StartStab()
    {
        Sim r = rival; float dx = r.ChestX() - x; float dz = r.ChestZ() - z; float d = M.Sqrt(dx * dx + dz * dz); if (d > 0.35f) { killX = dx / d; killZ = dz / d; } else { killX = -M.Sin(Rad(r.yaw)); killZ = -M.Cos(Rad(r.yaw)); }
        int side = robot ? botLane & 1 : keyX < -0.4f ? 1 : keyX > 0.4f ? 0 : ticks & 1; lane = side == 0 ? FROM_LEFT : FROM_RIGHT; faceTo = Deg(M.Atan2(killX, killZ)); footing = NEUTRAL; cutPitch = 0.0f; dotCut = false;
        r.stunFor = M.Max(r.stunFor, r.t + Windup(OVERHEAD) + Active(OVERHEAD) + 0.60f); r.vx = r.vx * 0.2f; r.vz = r.vz * 0.2f;
        vy = Windup(OVERHEAD) * 0.88f * gravity / (1.0f + 1.0f / M.Sqrt(M.Max(0.1f, fall_gravity))); y = under + 0.01f; jumping = false; // the hop lasts as long as the wind-up
    }

    // The leap: over him by the time the blade comes down
    void StepStab(float dt)
    {
        Sim r = rival; float left = Windup(cut) * 0.92f - t; if (left > 0.0f && r != null)
        {
            float gx = r.ChestX() - killX * OVER_HIM - x; float gz = r.ChestZ() - killZ * OVER_HIM - z; if (r.doomer == this) { gx = 0.0f; gz = 0.0f; } left = M.Max(left, dt); vx = gx / left; vz = gz / left;
            float fast = M.Sqrt(vx * vx + vz * vz); if (fast > 15.0f) { vx = vx / fast * 15.0f; vz = vz / fast * 15.0f; }
        }
        else { vx = 0.0f; vz = 0.0f; }
        yaw = TurnTo(yaw, faceTo, turn_rate * 2.0f * dt);
    }

    void Stab(Sim r)
    {
        float hurt = M.Min(stab_hurt, r.health); r.hurtSide = 0.0f; r.hurtHeavy = false; V heart = Vec(r.ChestX(), r.y + 0.26f, r.ChestZ()); hitSpot = heart; hitWay = Vec(0.0f, -1.0f, 0.0f); totalDamage = totalDamage + hurt; r.Wound(hurt); r.vx = 0.0f; r.vz = 0.0f;
        if (r.fallen) { r.vy = 0.0f; r.y = r.under; r.fallT = 0.60f; r.slain = STABBED; r.killAge = 0.0f; killAge = 0.0f; r.Tell(NOTE_BLEED, Vec(heart.x, r.under, heart.z), Vec(0.0f, 1.0f, 0.0f), 0.7f, true); } else { r.stunFor = r.t + 0.55f; }
        Tell(NOTE_STAB, heart, Vec(0.0f, 1.0f, 0.0f), 1.0f, r.fallen); r.Tell(NOTE_BLEED, heart, Vec(-killX * 0.35f, 1.0f, -killZ * 0.35f), 0.7f, false); bloody = 1.0f;
        freeze = 0.10f * hit_stop; r.freeze = freeze + 0.02f; AddShake(0.55f); r.AddShake(0.8f); Kick(-0.40f, 0.0f); Touch(); chain = 0;
    }

    // ---- The neck slice ----
    bool CanSlay(Sim r) { return kill_moves > 0.5f && Skilled() && !r.fallen && !(r.tripped && r.state == STUN) && !r.flung && y < under + 0.6f && r.y < r.under + 0.6f && M.Abs(r.y - y) < 0.7f; }

    // The blow has landed and it was his last
    void Slay(Sim r, float hurt)
    {
        V way = Norm(Vec(r.x - x, 0.0f, r.z - z)); killX = way.x; killZ = way.z; prey = r; through = false; r.hurtSide = Side(way, r.yaw); r.hurtHeavy = false; Struck(r, hurt, false, way); r.Wound(hurt); r.events = r.events & ~EV_KO; // that comes with the slice
        r.slain = SLICED; r.killAge = 0.0f; r.dropped_ = false; r.vx = way.x * 0.6f; r.vz = way.z * 0.6f; r.vy = 0.0f; r.y = r.under; r.yaw = Deg(M.Atan2(-way.x, -way.z)); r.freeze = freeze + 0.02f;
        vy = 0.0f; y = under; blocking = false; ClearQueue(); link = 0; early = 0; chain = 0; bufCut = 0.0f; stabbing = false; safeT = 3.0f; killAge = 0.0f; Enter(KILL);
    }

    // One step past him, the blade going through on the way
    void StepKill(float dt)
    {
        float u = t / kill_time; float gx; float gz; vx = 0.0f; vz = 0.0f; yaw = TurnTo(yaw, Deg(M.Atan2(killX, killZ)), turn_rate * dt); if (prey == null || u >= 1.0f) { prey = null; Enter(MOVE); return; }
        float past = u < COIL ? -1.25f : 1.55f; gx = prey.x + killX * past - killZ * 0.52f - x; gz = prey.z + killZ * past + killX * 0.52f - z; // he goes by on the left, the sword is in his right hand
        if (u < PASSED) { float left = M.Max(dt, ((u < COIL ? COIL : PASSED) - u) * kill_time); vx = gx / left; vz = gz / left; float most = u < COIL ? 5.0f : 40.0f; float fast = M.Sqrt(vx * vx + vz * vz); if (fast > most) { vx = vx / fast * most; vz = vz / fast * most; } }
        if (!through && u >= SLICE_AT)
        {
            through = true; bloody = 1.0f; V neck = Vec(prey.x, prey.y + 1.46f, prey.z); V right = Vec(killZ, 0.0f, -killX); hitSpot = neck; hitWay = right; prey.events = prey.events | EV_KO; Tell(NOTE_SLICE, neck, right, 1.0f, true);
            prey.Tell(NOTE_BLEED, neck, Norm(Vec(right.x + killX * 0.35f, 0.30f, right.z + killZ * 0.35f)), 1.0f, false); freeze = 0.07f * hit_stop; prey.freeze = freeze; AddShake(0.35f); prey.AddShake(0.35f);
        }
        if (u > FLICK) { bloody = M.Max(0.0f, bloody - 9.0f * dt); }
    }

    // Knees, then the ground
    float Falling(float since) { return slain == SLICED ? Smooth((since - BUCKLE * kill_time) / 0.34f) : Smooth(since / 0.5f); }

    void StepFall()
    {
        if (slain != SLICED || dropped_ || fallT < BUCKLE * kill_time + 0.27f) { return; } dropped_ = true; V head = Vec(x + M.Sin(Rad(yaw)) * 1.45f, under, z + M.Cos(Rad(yaw)) * 1.45f);
        Tell(NOTE_COLLAPSE, Vec(x + M.Sin(Rad(yaw)) * 0.8f, under + 0.05f, z + M.Cos(Rad(yaw)) * 0.8f), Vec(0.0f, 1.0f, 0.0f), 1.0f, false); Tell(NOTE_BLEED, head, Vec(0.0f, 1.0f, 0.0f), 0.6f, true);
    }

    // Time while it happens: held back as he coils, almost still as the blade goes through, then let go
    bool KillPace(out float pace)
    {
        pace = 1.0f; Sim k = state == KILL ? this : rival != null && rival.state == KILL ? rival : null; if (k == null) { return false; } float u = k.t / kill_time;
        pace = u < 0.16f ? 0.60f : u < PASSED + 0.02f ? kill_slow : u < 0.52f ? kill_slow + (1.0f - kill_slow) * Smooth((u - PASSED - 0.02f) / 0.16f) : 1.0f; return true;
    }

    // The camera comes round to the side, so you see both of them
    void KillCamera(float dt)
    {
        bool watch = rival != null && !robot && (state == KILL || rival.state == KILL || killAge < 1.25f); killAge = killAge + dt * tempo; killIn = killIn + ((watch ? 1.0f : 0.0f) - killIn) * (1.0f - M.Exp((watch ? -5.0f : -3.0f) * dt)); if (killIn < 0.001f) { killIn = 0.0f; }
        if (!watch || kill_camera <= 0.0f) { return; } Sim k = fallen ? rival : this; float line = Deg(M.Atan2(k.killX, k.killZ)); float a = Wrap(camYaw - line); float side = a < 0.0f ? -1.0f : 1.0f; float want = Wrap(line + side * M.Max(M.Min(M.Abs(a), 118.0f), 58.0f));
        float ease = (1.0f - M.Exp(-3.2f * dt)) * Clamp(kill_camera, 0.0f, 1.0f); camYaw = Wrap(camYaw + Wrap(want - camYaw) * ease); camPitch = camPitch + (6.0f - camPitch) * ease;
    }
}
}
