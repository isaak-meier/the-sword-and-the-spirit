// How the mage moves. She is a bird: a beat of her wings throws her up, moving means gliding, and diving turns height into speed.
// Let go of everything and she stops where she is, and after a moment she sits down in the air. She can also come down and walk.
namespace SwordAndSpirit.Core
{
public partial class Sim
{
    public const float HER_EYES = 1.62f; const float CEILING = 24.0f;                 // from the soles of her feet to her eyes, and as high as she can go
    public const int NOTE_FLAP = 52, NOTE_TOUCH = 53, NOTE_SIT = 54, NOTE_PACE = 55;   // touch: power = how hard she came down

    public bool mageStands = false; public float flapT = 9.0f; public float sit = 0.0f; // on her feet. Seconds since the last beat of her wings. 0..1 how far she has sat down
    public bool diving = false; public float herStride = 0.0f; public float mageLean = 0.0f; // herStride = metres walked, mageLean = degrees she leans into a turn
    public float mageGround = 0.0f; float perchT = 0.0f; float flapDue = 0.0f; bool sat = false; float fovFly = 0.0f; float diveFor = 0.0f;

    public bool Flies() { return Rules() && fly > 0.5f; }
    public float MagePace() { return M.Sqrt(mageVX * mageVX + mageVZ * mageVZ); }
    public bool Meditating() { return sit > 0.5f; }

    void ClearFlight() { mageStands = false; flapT = 9.0f; sit = 0.0f; diving = false; herStride = 0.0f; mageLean = 0.0f; mageGround = 0.0f; perchT = 0.0f; flapDue = 0.0f; sat = false; fovFly = 0.0f; }

    void StepFlight(Controls c, float dt)
    {
        float r = Rad(mageYaw); float mag = M.Max(1.0f, M.Sqrt(c.moveX * c.moveX + c.moveY * c.moveY)); float sx = c.moveX / mag; float sy = c.moveY / mag; float wx = sx * M.Cos(r) + sy * M.Sin(r); float wz = sy * M.Cos(r) - sx * M.Sin(r); float want = M.Sqrt(wx * wx + wz * wz);
        bool moves = want > 0.08f; float pace = MagePace(); flapT = flapT + dt; float feet = mageY - HER_EYES; mageGround = HerGround(feet); bool stood = mageStands;

        // ---- Along the ground, or through the air ----
        if (mageStands)
        {
            float k = 1.0f - M.Exp(-13.0f * dt); mageVX = mageVX + (wx * mage_walk - mageVX) * k; mageVZ = mageVZ + (wz * mage_walk - mageVZ) * k; float before = herStride; herStride = herStride + pace * dt; if (pace > 1.0f && (int)(before / 1.15f) != (int)(herStride / 1.15f)) { Tell(NOTE_PACE, Vec(mageX, feet, mageZ), Vec(0.0f, 1.0f, 0.0f), 0.0f, false); }
        }
        else if (moves)
        {
            // Speed she has from a dive is hers to spend. It fades slowly, and she can steer it
            float k = 1.0f - M.Exp(-fly_turn * dt); float top = M.Max(mage_speed * want, pace); mageVX = mageVX + (wx / want * top - mageVX) * k; mageVZ = mageVZ + (wz / want * top - mageVZ) * k;
            if (pace > mage_speed) { float now = M.Max(0.01f, MagePace()); float keep = M.Max(mage_speed, pace - fly_carry * dt - M.Max(0.0f, pace - now) * 0.10f) / now; mageVX = mageVX * keep; mageVZ = mageVZ * keep; } // turning costs a little, not everything
        }
        else { float k = M.Exp(-fly_stop * dt); float now = MagePace(); k = now < 0.01f ? 0.0f : M.Max(0.0f, k - 1.5f * dt / now); mageVX = mageVX * k; mageVZ = mageVZ * k; if (MagePace() < 0.04f) { mageVX = 0.0f; mageVZ = 0.0f; } }

        // ---- Up and down ----
        bool beat = c.jump && flapT > 0.16f; if (c.jumpHeld && !c.sink && flapT > fly_every && mageVY < fly_jump * 0.35f) { beat = true; }
        if (beat) { flapT = 0.0f; flapDue = fly_jump - M.Min(mageVY, fly_jump * 0.6f); mageStands = false; if (moves) { mageVX = mageVX + wx / want * fly_push; mageVZ = mageVZ + wz / want * fly_push; float fast = MagePace(); float most = M.Max(pace, mage_speed + fly_push * 1.5f); if (fast > most) { mageVX = mageVX * most / fast; mageVZ = mageVZ * most / fast; } } Tell(NOTE_FLAP, Vec(mageX, mageY - 0.5f, mageZ), Vec(0.0f, 1.0f, 0.0f), 0.0f, false); }
        if (flapDue > 0.0f) { float give = M.Min(flapDue, fly_jump * dt / 0.09f); flapDue = flapDue - give; mageVY = mageVY + give; } // a push, not a jerk
        bool wasDiving = diving; diving = c.sink && !mageStands;
        if (!mageStands)
        {
            if (diving)
            {
                float room = M.Max(0.0f, feet - mageGround); float most = M.Min(fly_dive, 1.6f + M.Sqrt(2.0f * 26.0f * room) * 0.8f); diveFor = diveFor + dt; mageVY = mageVY - (9.0f + 18.0f * Clamp(diveFor / 0.45f, 0.0f, 1.0f)) * dt; if (mageVY < -most) { mageVY = M.Min(-most, mageVY + 60.0f * dt); } // she spreads her wings before she lands
            }
            else
            {
                diveFor = 0.0f; float rest = moves ? -fly_sink : 0.0f;
                if (mageVY > rest && flapDue <= 0.0f) { mageVY = M.Max(rest, mageVY - (mageVY > 0.0f ? fly_fall : 5.0f) * dt); }
                else if (mageVY < rest)
                {
                    // Out of a dive: what she stops falling with, she flies with
                    float up = M.Min(rest - mageVY, 30.0f * dt); mageVY = mageVY + up; if (moves) { float now = M.Max(0.01f, MagePace()); float more = M.Min(up * fly_swoop, M.Max(0.0f, fly_fast - now)); mageVX = mageVX + mageVX / now * more; mageVZ = mageVZ + mageVZ / now * more; }
                }
            }
        }
        mageX = mageX + mageVX * dt; mageZ = mageZ + mageVZ * dt; mageY = M.Min(CEILING, mageY + mageVY * dt); if (mageY >= CEILING && mageVY > 0.0f) { mageVY = 0.0f; }

        // ---- What is in the way ----
        HerWalls(); feet = mageY - HER_EYES; mageGround = HerGround(M.Max(feet, mageWasY - HER_EYES)); float gap = feet - mageGround;
        if (stood && mageStands && gap > 0.0f && gap < 0.25f) { feet = mageGround; gap = 0.0f; mageY = feet + HER_EYES; } // it sinks, and she goes down with it
        if (gap <= 0.0f && (mageVY <= 0.0f || stood))
        {
            if (!mageStands) { Tell(NOTE_TOUCH, Vec(mageX, mageGround, mageZ), Vec(0.0f, 1.0f, 0.0f), Clamp(-mageVY / 8.0f, 0.0f, 1.0f), false); herStride = 0.0f; } mageStands = flapDue <= 0.0f; mageVY = 0.0f; mageY = M.Min(mageGround + HER_EYES, mageY + 14.0f * dt); if (gap > -0.05f) { mageY = mageGround + HER_EYES; } // a stone that rises under her lifts her
        }
        else if (gap > 0.05f) { mageStands = false; }

        // ---- Sitting down in the air ----
        bool still = !mageStands && !moves && !c.jumpHeld && !c.sink && MagePace() < 0.5f && M.Abs(mageVY) < 0.3f && !warding; perchT = still ? perchT + dt : 0.0f; bool sits = perchT > fly_sit; if (sits && !sat) { Tell(NOTE_SIT, Vec(mageX, mageY - 0.6f, mageZ), Vec(0.0f, 1.0f, 0.0f), 0.0f, false); } sat = sits; sit = Clamp(sit + (sits ? dt / 0.9f : -dt / 0.30f), 0.0f, 1.0f);
        float side = mageVX * M.Cos(r) - mageVZ * M.Sin(r); mageLean = mageLean + (Clamp(-side * fly_lean, -6.0f, 6.0f) - mageLean) * (1.0f - M.Exp(-5.0f * dt)); if (mageStands) { mageLean = mageLean * M.Exp(-10.0f * dt); } float quick = Clamp((MagePace() - mage_speed) / M.Max(1.0f, fly_fast - mage_speed), 0.0f, 1.0f); fovFly = fovFly + (quick * fly_fov - fovFly) * (1.0f - M.Exp(-4.0f * dt));
    }

    // The highest square top at or just below her feet, or the arena floor
    float HerGround(float feet) { return Under(mageX, feet, mageZ); }

    // Low down she has to go round stones and stay inside the walls. High up she may float a little way past them
    void HerWalls()
    {
        float feet = mageY - HER_EYES; float body = 0.35f;
        for (int i = 0; i < stones.Length; i++)
        {
            float top = StoneTop(i); if (top < 0.3f || feet >= top - 0.35f) { continue; } if (mageStands && StoneUp(i) < 1.0f && Square(i) && OnTop(i, mageX, mageZ)) { mageY = M.Min(top + HER_EYES, mageY + 14.0f * TICK + 0.02f); continue; }
            float dx = mageX - stones[i].x; float dz = mageZ - stones[i].z; float d = M.Sqrt(dx * dx + dz * dz); float room = StoneR(i) + body; if (d >= room) { continue; } if (d < 0.01f) { dx = 0.0f; dz = -1.0f; d = 1.0f; }
            float nx = dx / d; float nz = dz / d; mageX = stones[i].x + nx * room; mageZ = stones[i].z + nz * room; float into = mageVX * nx + mageVZ * nz; if (into < 0.0f) { mageVX = mageVX - nx * into; mageVZ = mageVZ - nz * into; }
        }
        float out_ = M.Sqrt(mageX * mageX + mageZ * mageZ); float most = ARENA_R - 0.8f + 2.8f * Clamp((feet - 2.0f) / 3.0f, 0.0f, 1.0f); if (out_ <= most) { return; }
        float ox = mageX / out_; float oz = mageZ / out_; mageX = ox * most; mageZ = oz * most; float away = mageVX * ox + mageVZ * oz; if (away > 0.0f) { mageVX = mageVX - ox * away; mageVZ = mageVZ - oz * away; } // she slides along the wall
    }
}
}
