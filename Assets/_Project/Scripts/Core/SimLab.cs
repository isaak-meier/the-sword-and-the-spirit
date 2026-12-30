// The combo test. The other swordsman never defends and never dies of cuts. Everything from the first hit until he can move again is one combo, and all of it is written down.
namespace SwordAndSpirit.Core
{
public partial class Sim
{
    public const int LAB_CUT = 0, LAB_THRUST = 1, LAB_FINISH = 2, LAB_STAB = 3, LAB_JAB = 4, LAB_SWEEP = 5, LAB_THROW = 6, LAB_ARROW = 7, LAB_SMASH = 8;
    public const int CLICK_GOOD = 0, CLICK_EARLY = 1, CLICK_LATE = 2, CLICK_TWICE = 3; // what a click in a combo was
    public struct LabHit { public int kind; public float hurt; }
    public struct LabClick { public int verdict; public float off; }                    // off = seconds after the blade landed. Less than zero = before it

    public bool labLive = false; public float labAge = 99.0f;                           // a combo is going on, and how long ago the last one ended
    public LabHit[] labHits = new LabHit[24]; public int labCount = 0; public float labHurt = 0.0f; public float labFar = 0.0f;
    public LabClick[] labClicks = new LabClick[24]; public int labClickCount = 0;
    public int labBestHits = 0; public float labBestHurt = 0.0f; float labFree = 0.0f; float labX = 0.0f; float labZ = 0.0f; bool labThrown = false;

    public float labWorn = 0.0f; // how hurt he counts as when a combo starts: the more, the further everything throws him. He never runs out of health here

    public bool Testing() { return training == COMBOS; }
    void WearLab() { labWorn = labWorn < 0.1f ? 0.35f : labWorn < 0.5f ? 0.7f : 0.0f; ClearLab(); }
    void ClearLab() { labLive = false; labAge = 99.0f; labCount = 0; labHurt = 0.0f; labFar = 0.0f; labClickCount = 0; labBestHits = 0; labBestHurt = 0.0f; }

    // He was hit by something of ours
    void LabWrite(float hurt)
    {
        if (!labLive) { labLive = true; labCount = 0; labHurt = 0.0f; labFar = 0.0f; labClickCount = 0; labThrown = false; } labFree = 0.0f; labHurt = labHurt + hurt; bool swing = state == CUT;
        int kind = weapon == BOW ? LAB_ARROW : weapon == SPEAR ? (!swing ? LAB_THROW : cut == OVERHEAD ? LAB_SWEEP : LAB_JAB) : stabbing ? LAB_STAB : smashing && swing ? LAB_SMASH : cut == OVERHEAD ? LAB_FINISH : cut == THRUST ? LAB_THRUST : LAB_CUT;
        if (labCount < labHits.Length) { labHits[labCount].kind = kind; labHits[labCount].hurt = hurt; } labCount = labCount + 1;
    }

    void LabPress(int verdict, float off)
    {
        if (training != COMBOS || labClickCount >= labClicks.Length) { return; } labClicks[labClickCount].verdict = verdict; labClicks[labClickCount].off = off; labClickCount = labClickCount + 1;
    }

    void StepLab(float dt)
    {
        Sim r = rival; if (!labLive) { labAge = labAge + dt; if (labAge > 0.8f && state == MOVE) { guard = guard_max; winded = false; } return; } // a fresh breath for every try
        if (r.flung && !labThrown) { labThrown = true; labX = r.x; labZ = r.z; } if (labThrown) { labFar = M.Max(labFar, M.Sqrt((r.x - labX) * (r.x - labX) + (r.z - labZ) * (r.z - labZ))); }
        if (r.state == STUN || r.fallen) { labFree = 0.0f; return; } labFree = labFree + dt; if (labFree < 0.02f) { return; }
        labLive = false; labAge = 0.0f; labBestHits = labCount > labBestHits ? labCount : labBestHits; labBestHurt = M.Max(labBestHurt, labHurt);
    }
}
}
