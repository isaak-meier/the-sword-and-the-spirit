// Several people on one screen. Each team is played by nobody, by one person who can be either fighter, or by two:
// one swordsman and one mage. The computer plays whoever is left.
namespace SwordAndSpirit.Core
{
// Where one player looks from
public struct Eye { public float x; public float y; public float z; public float yaw; public float pitch; public float roll; public float fov; }

public partial class Sim
{
    public bool couch = false;                // true = split screen
    public int humans = 0;                    // how many people play on this team in split screen
    public float fovMore = 0.0f;              // a narrow piece of the screen sees more, a flat one less
    public Eye mageEye;                       // her eyes, when two people share the team. Otherwise there is only one camera: eyeX and the rest

    public bool Shared() { return couch && humans > 1; }
    public bool Played() { return mageMode || Shared(); } // is a person playing the mage?
    public bool Handicapped() { return couch ? humans == 0 : stoneBase != 0; } // the computer's own team goes easy on people. A computer beside a person does not

    // asMage and theirAsMage only matter for a team with one person
    public void StartCouch(Sim other, int mine, bool asMage, int theirs, bool theirAsMage)
    {
        couch = true; other.couch = true; humans = mine; other.humans = theirs; mageMode = mine == 1 && asMage; other.mageMode = theirs == 1 && theirAsMage; swoop = 1.0f; other.swoop = 1.0f;
        StartMatch(other); Seats(); other.Seats(); Sees(0.0f); other.Sees(0.0f);
    }

    public void EndCouch()
    {
        if (!couch) { return; } Sim r = rival; couch = false; humans = 0; fovMore = 0.0f; mageMode = false; if (r != null) { r.couch = false; r.humans = 0; r.fovMore = 0.0f; r.mageMode = false; } EndMatch();
    }

    // Who the computer plays
    void Seats()
    {
        bool helps = partner_helps > 0.5f; robot = humans == 0 || (humans == 1 && mageMode); mageDriven = humans == 0 || (humans == 1 && !mageMode && helps); if (!robot || !Handicapped()) { swordTell = 0.0f; } if (!Handicapped()) { spellTell = 0.0f; }
    }
    bool Helped() { return humans == 0 || partner_helps > 0.5f; }

    // One frame for everybody. A team with one person takes its controls from sword; a shared one from both
    public void FrameCouch(Controls sword, Controls mage, Controls theirSword, Controls theirMage, float dt)
    {
        if (dt > 0.1f) { dt = 0.1f; } Sim r = rival; if (r == null) { return; }
        if (matchOver && phaseT > 1.5f && (sword.light || sword.jump || mage.light || mage.jump || theirSword.light || theirSword.jump || theirMage.light || theirMage.jump)) { NewRound(); sword = new Controls(); mage = sword; theirSword = sword; theirMage = sword; }
        Listen(sword, mage, dt); r.Listen(theirSword, theirMage, dt);
        tempo = Pace(dt); r.tempo = tempo; bank = bank + dt * tempo;
        while (bank >= TICK) { StepTeams(held, mageHeld); Spent(); r.Spent(); bank = bank - TICK; }
        alpha = bank / TICK; r.alpha = alpha; r.lastWinner = lastWinner == 0 ? 0 : 3 - lastWinner; r.matchOver = matchOver;
        Sees(dt); r.Sees(dt);
    }

    void Listen(Controls c, Controls m, float dt)
    {
        if (humans == 0) { return; } if (humans == 1) { m = c; if (c.swap) { SwapTo(!mageMode); } } Hear(c, m, dt);
    }

    void Sees(float dt)
    {
        if (humans == 0) { BuildFigure(dt); if (shake > 0.0f && rival != null) { rival.AddShake(shake * 0.35f); shake = 0.0f; } return; }
        See(dt); if (Shared()) { mageEye = HerEye(0.35f); }
    }

    // What she sees. jolt = how much of the shaking reaches her: up there she feels less of what happens to him
    Eye HerEye(float much)
    {
        Eye e = new Eye(); float jolt = shake * shake * 0.05f * cam_shake * much; e.x = mageWasX + (mageX - mageWasX) * alpha + M.Sin(shakeT * 97.0f) * jolt; e.z = mageWasZ + (mageZ - mageWasZ) * alpha + M.Sin(shakeT * 89.0f + 2.0f) * jolt;
        e.y = mageWasY + (mageY - mageWasY) * alpha + (Flies() ? HerBob() : M.Sin(hover * 1.1f) * 0.10f * Clamp((mageY - 2.0f) * 0.3f, 0.0f, 1.0f)) + M.Sin(shakeT * 113.0f + 1.0f) * jolt; e.yaw = mageYaw; e.pitch = magePitch; e.fov = 70.0f + fovMore + fovFly;
        e.roll = Flies() ? mageLean : -(mageVX * M.Cos(Rad(mageYaw)) - mageVZ * M.Sin(Rad(mageYaw))) * 0.35f; if (downT > 0.0f) { e.roll = e.roll + 9.0f * Smooth(downT); } if (Inside()) { e.roll = 0.0f; } if (SeesInside()) { V v = Hollow(Side()); e.x = v.x; e.y = v.y; e.z = v.z; e.yaw = 0.0f; e.pitch = 0.0f; e.fov = 60.0f; } return e;
    }

    // Breathing in the air, a small step on the ground, and lower down once she sits
    float HerBob() { float feet = Clamp(MagePace() / 4.0f, 0.0f, 1.0f); return mageStands ? -M.Abs(M.Sin(herStride / 1.15f * Pi)) * 0.035f * feet : M.Sin(hover * 1.1f) * 0.045f * (1.0f - Clamp(MagePace() / 5.0f, 0.0f, 1.0f)) - 0.30f * Smooth(sit); }

    // What the camera for one of this team's two fighters should do
    public Eye EyeOf(bool mage)
    {
        if (mage && Shared()) { return mageEye; } Eye e = new Eye(); e.x = eyeX; e.y = eyeY; e.z = eyeZ; e.yaw = lookYaw; e.pitch = lookPitch; e.roll = eyeRoll; e.fov = fov; return e;
    }
}
}
