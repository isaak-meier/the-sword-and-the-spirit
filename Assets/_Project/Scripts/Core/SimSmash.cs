// The jump smash: a finisher pressed in the air. He lifts the sword over his head, comes straight down, and the ground around him feels it.
// It can be blocked or walked away from, and the long crouch after it is the price.
namespace SwordAndSpirit.Core
{
public partial class Sim
{
    public bool smashing = false; bool smashed = false; float smashTop = 0.0f; float smashX = 0.0f; float smashZ = 1.0f; bool smashAt = false; float smashBite = -1.0f; float smashHold = 0.0f;

    bool SmashReady() { return weapon == SWORD && Skilled() && !Grounded() && !flung && y - under > 0.05f; }

    void StartSmash()
    {
        smashed = false; smashBite = -1.0f; smashTop = y - under; super = false; jumping = false; lane = HIGH; footing = NEUTRAL; cutPitch = 0.0f; dotCut = false; smashX = M.Sin(Rad(faceTo)); smashZ = M.Cos(Rad(faceTo)); smashAt = false; vy = M.Max(vy, smash_hop); Sim r = rival;
        if (r != null && !r.fallen)
        {
            float dx = r.x - x; float dz = r.z - z; float d = M.Sqrt(dx * dx + dz * dz); if (d < smash_leap && d > 0.05f && (dx * smashX + dz * smashZ) / d > 0.4f) { smashAt = true; smashX = dx / d; smashZ = dz / d; }
        }
        faceTo = Deg(M.Atan2(smashX, smashZ));
    }

    // Up with the sword, then down like a stone
    void StepSmash(float dt)
    {
        yaw = TurnTo(yaw, faceTo, turn_rate * 2.0f * dt); smashTop = M.Max(smashTop, y - under); if (smashed) { if (smashBite >= 0.0f) { smashBite = smashBite - dt; if (smashBite < 0.0f) { freeze = smashHold; } } vx = vx * M.Exp(-16.0f * dt); vz = vz * M.Exp(-16.0f * dt); return; }
        float w = Windup(cut); if (t >= w) { vy = M.Min(vy, -smash_speed); Spike(rival); } float left = M.Max(0.0f, w - t) + M.Max(0.0f, y - under) / M.Max(1.0f, smash_speed); // until he lands
        t = M.Min(t, w + Active(cut) * 0.92f * Clamp(1.0f - (y - under) / smash_speed / 0.12f, 0.0f, 1.0f) + (t < w ? 9.0f : 0.0f)); // the blade waits over his head until the ground is near
        float go = smashAt && rival != null ? Clamp((((rival.x - x) * smashX + (rival.z - z) * smashZ) - 1.15f) / M.Max(left, dt), 0.0f, smash_drive) : M.Min(smash_drive * 0.55f, M.Max(0.0f, vx * smashX + vz * smashZ)); vx = smashX * go; vz = smashZ * go;
    }

    // He has just touched the ground. The moment holds once the blade is in it, not before
    void Smash() { SmashGround(); smashHold = freeze; freeze = 0.0f; smashBite = 0.045f; }

    void SmashGround()
    {
        smashed = true; vx = vx * 0.12f; vz = vz * 0.12f; t = M.Max(t, Windup(cut) + Active(cut) * 0.92f); float high = Clamp((smashTop - 1.5f) / 8.0f, 0.0f, 1.0f); slam = 0.55f + 0.45f * high; slamT = 0.0f; landT = 0.0f; freeze = (0.05f + 0.04f * high) * hit_stop; AddShake(0.6f + 0.4f * high); Kick(-0.35f, 0.0f); events = events | EV_SLAM;
        Sim r = rival; float hurt = (smash_hurt + smash_high * high) * (sharp ? focus_power : 1.0f);
        if (r == null) { float bx = bagX - x; float bz = bagZ - z; float b = M.Max(0.1f, M.Sqrt(bx * bx + bz * bz)); if (b < smash_reach && BagOn()) { bagVX = bagVX + bx / b * 6.0f; bagVZ = bagVZ + bz / b * 6.0f; bagSquash = 0.8f; Touch(); chain = 0; } return; }
        float dx = r.x - x; float dz = r.z - z; float d = M.Max(0.05f, M.Sqrt(dx * dx + dz * dz)); if (d > smash_reach || M.Abs(r.y - y) > 1.0f || r.fallen || r.Untouchable() || r.safeT > 0.0f || r.doomer != null || (bodyCut & 1) != 0 || r.Sheltered(Vec(x, y + 0.5f, z))) { return; }
        V way = d > 0.3f ? Vec(dx / d, 0.0f, dz / d) : Vec(smashX, 0.0f, smashZ); bodyCut = bodyCut | 1; r.guardSpot = Vec(r.x - way.x * 0.55f, r.y + 1.2f, r.z - way.z * 0.55f);
        if (r.blocking && M.Abs(Wrap(Deg(M.Atan2(-way.x, -way.z)) - r.yaw)) < 90.0f)
        {
            r.Spend(smash_block); r.freeze = 0.10f; r.AddShake(0.6f); r.stopT = 0.0f; r.stopHeavy = true; r.Kick(0.45f, 0.0f); r.vx = way.x * 7.0f; r.vz = way.z * 7.0f; r.events = r.events | EV_BLOCK;
            if (r.guard <= 0.0f) { r.Stagger(break_time, way.x * 7.0f, way.z * 7.0f); r.events = r.events | EV_BREAK; r.guard = winded_until * 0.5f; } Touch(); chain = 0; return;
        }
        if (d < smash_reach * 0.65f) { FlingRival(r, way, smash_knock, smash_lift, hurt); } // under the blade
        else { hurt = hurt * 0.5f; r.hurtSide = Side(way, r.yaw); r.hurtHeavy = true; r.Stagger(cut_stun + 0.15f, way.x * 6.0f, way.z * 6.0f); r.hurtRun = 0; r.AddShake(0.7f); r.Kick(0.4f, r.hurtSide * 2.4f); r.events = r.events | EV_HURT; Struck(r, hurt, true, way); r.Wound(hurt); } // the edge of it
        Touch(); chain = 0;
    }
}
}
