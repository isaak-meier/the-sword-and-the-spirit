// Shows one move by itself, frozen at any moment, for the animation workshop. It runs the same code as the game, so what you see is what you get.
namespace SwordAndSpirit.Core
{
public partial class Sim
{
    const float WalkPace = 1.7f;

    static int CutKind(int move) { move = Plain(move); return move == CUTS + 1 ? STRIKE2 : move == CUTS + 2 ? STRIKE3 : move == CUTS + 3 || (move >= FINISH_RIGHT && move <= FINISH_LOW) || move == HEART_STAB || move == JUMP_SMASH ? OVERHEAD : move == CUTS + 4 ? THRUST : STRIKE1; }
    float StepSpeed(int move) { return Plain(move) == RUN ? run_speed : WalkPace; }
    // Which of the sword's moves a bow move stands in for
    static int Plain(int move)
    {
        if (move >= FINISH_RIGHT) { return move; } if (move >= SPEAR_CUTS) { return move - SPEAR_CUTS + CUTS; } if (move >= SPEAR_HOLD) { return move - SPEAR_HOLD; }
        if (move == BOW_HOLD) { return IDLE; } if (move == BOW_WALK) { return WALK; } if (move == BOW_RUN) { return RUN; } if (move == BOW_DASHING) { return DASHING; } if (move == BOW_CHARGING) { return CHARGING; } if (move == BOW_SOARING) { return SOARING; } if (move == BOW_DIVING) { return DIVING; } return move;
    }
    static bool Steps(int move) { return Plain(move) == WALK || Plain(move) == RUN; }

    static int WeaponOf(int move) { return move >= FINISH_RIGHT ? SWORD : move >= SPEAR_HOLD ? SPEAR : move >= BOW_HOLD ? BOW : SWORD; }
    // How long a move takes. A spin: once round. Walk and run: one step of each foot
    public float MoveSeconds(int move)
    {
        if (move == BOW_AIM) { return bow_full + bow_follow; }
        weapon = WeaponOf(move); stabbing = move == HEART_STAB; smashing = move == JUMP_SMASH; if (move == SPEAR_GUARD) { return 1.0f / M.Max(0.1f, spin_speed); }
        if (IsCut(move)) { int k = CutKind(move); return Windup(k) + Active(k) + Recovery(k); }
        if (IsShot(move)) { return move >= NECK_SLICE ? kill_time : move == BEATING ? 0.30f : slip_time; }
        if (Steps(move)) { return (1.25f + 0.27f * StepSpeed(move)) * step_length / StepSpeed(move); }
        return 1.0f;
    }

    // From seconds to the clock the key poses use, and back
    public float MoveClock(int move, float seconds) { if (move == BOW_AIM) { return seconds < bow_full ? BowClock(seconds) : 1.0f + Clamp((seconds - bow_full) / bow_follow, 0.0f, 1.0f); } if (IsCut(move)) { weapon = WeaponOf(move); stabbing = move == HEART_STAB; smashing = move == JUMP_SMASH; return CutClock(CutKind(move), seconds); } return Steps(move) || move == SPEAR_GUARD || IsShot(move) ? seconds / MoveSeconds(move) : 0.0f; }
    public float MoveMoment(int move, float clock)
    {
        float low = 0.0f; float high = MoveSeconds(move); for (int i = 0; i < 24; i++) { float mid = (low + high) * 0.5f; if (MoveClock(move, mid) < clock) { low = mid; } else { high = mid; } } return (low + high) * 0.5f;
    }

    // Poses the figure as it looks this many seconds into a move. trail, if given, receives where the sword tip and both hands were at every moment up to then: 3 points each.
    public void Preview(int move, float seconds, V place, System.Collections.Generic.List<V> trail)
    {
        x = 0.0f; y = 0.0f; under = 0.0f; z = 0.0f; vx = 0.0f; vy = 0.0f; vz = 0.0f; yaw = 0.0f; state = MOVE; t = 0.0f; blocking = false; charging = false; charge = 0.0f; super = false; fallen = false; parried = false; swordTell = 0.0f;
        hurtT = 9.0f; stopT = 9.0f; slamT = 9.0f; landT = 9.0f; cutPitch = 0.0f; cutRoll = 0.0f; breath = 0.0f; gait = 0.0f; walking = false; loose = false; footMode = 0; calmX = 0.0f; calmZ = 0.0f; body = new Body(); prevX = 0.0f; prevY = 0.0f; prevZ = 0.0f; prevYaw = 0.0f; StartMotion();

        ResetSkill(); ResetKill(); stabbing = move == HEART_STAB; smashing = move == JUMP_SMASH; touched = true; spent = 0.0f; lane = move == FINISH_RIGHT ? FROM_LEFT : move == FINISH_LEFT ? FROM_RIGHT : move == FINISH_LOW ? LOW : HIGH; bool archer = move >= BOW_HOLD && move < SPEAR_HOLD; posing = true; weapon = WeaponOf(move); ResetSpear(); wanted = weapon; aiming = false; pulling = false; pullT = 0.0f; looseT = 9.0f; snapT = 0.0f; raise = 0.0f; raiseWas = 0.0f; bowTilt = 0.0f; strung = 0.0f; bowCd = 0.0f; bowTarget = Vec(0.0f, 1.42f, 30.0f);
        bool steps = Steps(move);
        if (steps) { vz = StepSpeed(move); calmZ = vz; float last = 0.0f; for (int i = 0; i < 600; i++) { last = gait; PreviewTick(); if (i > 150 && gait < last) { break; } } } // a second to get going, then start as the right foot lands
        else if (IsCut(move)) { for (int i = 0; i < 60; i++) { PreviewTick(); } cut = CutKind(move); faceTo = yaw; footing = stance; PickStep(cut); Enter(CUT); }
        else
        {
            aiming = move == BOW_AIM; move = Plain(move); if (move == DASHING) { state = DASH; } if (move == GUARDING) { blocking = true; } if (move == CHARGING) { charging = true; charge = 1.0f; }
            if (move == WINDED) { winded = true; }
            if (move == SOARING || move == DIVING) { super = true; y = 1.0f; vy = move == SOARING ? 14.0f : -9.0f; }
            for (int i = 0; i < 90; i++) { PreviewTick(); } pulling = aiming; pullT = 0.0f; if (move == NECK_SLICE) { Enter(KILL); } else if (move == SLAIN) { slain = SLICED; Enter(KO); } else if (IsShot(move)) { slipWay = move - DODGE_UP; Enter(SLIP); }
        }

        int whole = (int)(seconds / TICK); if (trail != null) { trail.Clear(); }
        for (int i = 0; i <= whole; i++)
        {
            if (aiming) { pullT = i * TICK; if (pulling && pullT >= bow_full) { pulling = false; looseT = 0.0f; strung = 0.0f; } looseT = pulling ? 9.0f : M.Min(pullT - bow_full, bow_follow - 0.0001f); bowCd = pulling ? 0.0f : 1.0f; }
            PreviewTick(); if (trail == null) { continue; }
            alpha = 1.0f; BuildFigure(0.0f); V back = Vec(place.x - x, place.y - y, place.z - z); trail.Add(Add(archer ? BowTip() : bones[B_BLADE].b, back)); trail.Add(Add(bones[B_FISTS].a, back)); trail.Add(Add(bones[B_FISTS + 1].a, back));
        }
        alpha = Clamp(seconds / TICK - whole, 0.0f, 1.0f);

        // Bring him back to his mark, feet and all
        V d = Vec(place.x - (prevX + (x - prevX) * alpha), place.y - y, place.z - (prevZ + (z - prevZ) * alpha)); x = x + d.x; z = z + d.z; y = y + d.y; prevX = prevX + d.x; prevZ = prevZ + d.z; prevY = prevY + d.y;
        for (int i = 0; i < 2; i++) { feet[i].at = Add(feet[i].at, d); feet[i].from = Add(feet[i].from, d); }
        body.footR = Add(body.footR, d); body.footL = Add(body.footL, d); bodyWas.footR = Add(bodyWas.footR, d); bodyWas.footL = Add(bodyWas.footL, d);
        BuildFigure(0.0f); events = 0;
    }

    void PreviewTick() { prevX = x; prevY = y; prevZ = z; prevYaw = yaw; prevPose = pose; t = t + TICK; x = x + vx * TICK; z = z + vz * TICK; StepPose(TICK); StepMotion(TICK); }

    // The same for a foot, which stays on the ground
    public V DragToFeet(V d) { V o = Turn(d, -figFace); o.y = 0.0f; return o; }
    public V FootAt(int side) { Bone b = bones[B_LEGS + side * 3 + 2]; return Mid(b.a, b.b, 0.45f); }

    // Turns a drag in the world into a change of a hand's place in the current pose
    public V DragToPose(V d) { return Tip(Turn(d, -figFace), -(pose.lean + figLean)); }
}
}
