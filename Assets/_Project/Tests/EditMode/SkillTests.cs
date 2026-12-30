using NUnit.Framework;
using SwordAndSpirit.Core;

namespace SwordAndSpirit.Tests
{
    /// <summary>The rules that make the sword a game of timing: commitment, rhythm, breath, the deadly moment and the standoff.</summary>
    public class SkillTests
    {
        // Two swordsmen facing each other. Nobody moves unless told to.
        static (Sim us, Sim him) Duel(float distance)
        {
            var us = new Sim { aim_dot = 0f, partner_helps = 0f, round_wait = 0f }; var him = new Sim(); us.Start(); him.Start(); us.StartMatch(him); us.phase = him.phase = Sim.FIGHT; us.mageOut = him.mageOut = true;
            us.x = him.x = 0f; us.z = us.prevZ = -distance * 0.5f; him.z = him.prevZ = distance * 0.5f; return (us, him);
        }

        // One step of the fight, and which of these happened to him
        static bool Step(Sim us, Sim him, Controls c, int note, bool his = false)
        {
            us.noteCount = him.noteCount = 0; us.Step(c); him.Step(new Controls()); Sim who = his ? him : us;
            for (int i = 0; i < who.noteCount; i++) { if (who.notes[i].kind == note) { return true; } } return false;
        }

        // Cuts, and keeps cutting with the given delay after every touch. Returns how many were in time.
        static int Combo(Sim us, Sim him, int cuts, float delay)
        {
            int good = 0; bool pressed = false; Controls c = new Controls { light = true };
            for (int i = 0; i < 400; i++)
            {
                if (Step(us, him, c, Sim.NOTE_ONTIME)) { good++; } c = new Controls(); if (!us.touched) { pressed = false; }
                if (us.touched && !pressed && good < cuts && us.touchAge >= delay) { pressed = true; c.light = true; } if (us.state == Sim.MOVE && i > 20) { break; }
            }
            return good;
        }

        static float Busy(float distance)
        {
            var (us, him) = Duel(distance); int steps = 0; us.Step(new Controls { light = true }); for (int i = 0; us.state == Sim.CUT && i < 400; i++) { if (us.freeze <= 0f) { steps++; } us.Step(new Controls()); him.Step(new Controls()); } return steps * Sim.TICK;
        }

        [Test]
        public void AMissLeavesYouOpen() { Assert.That(Busy(9f), Is.Not.Zero); Assert.That(Busy(1.7f) + 0.10f, Is.LessThan(Busy(9f))); }

        [Test]
        public void ACutInRhythmFollowsOnAndOneOutOfRhythmDoesNot()
        {
            var (us, him) = Duel(1.7f); Assert.That(Combo(us, him, 2, 0.06f), Is.EqualTo(2)); Assert.That(him.health, Is.LessThan(him.fighter_health - us.cut_hurt * 1.5f));
            (us, him) = Duel(1.7f); Assert.That(Combo(us, him, 2, us.combo_window + 0.10f), Is.EqualTo(0));
        }

        [Test]
        public void MashingDropsTheCombo()
        {
            var (us, him) = Duel(1.7f); int linked = 0; for (int i = 0; i < 240; i++) { if (Step(us, him, new Controls { light = i % 9 == 0 }, Sim.NOTE_ONTIME) && us.chain > 1) { linked++; } } Assert.That(linked, Is.EqualTo(0));
        }

        [Test]
        public void ASwingCanBeTakenBackButNotOnceItComes()
        {
            var (us, him) = Duel(1.7f); Step(us, him, new Controls { heavy = true }, 0); for (int i = 0; i < 6; i++) { Step(us, him, new Controls(), 0); } Assert.That(Step(us, him, new Controls { block = true }, Sim.NOTE_FEINT), Is.EqualTo(true)); Assert.That(us.state, Is.EqualTo(Sim.MOVE));
            (us, him) = Duel(9f); Step(us, him, new Controls { heavy = true }, 0); while (us.t < us.Windup(us.cut)) { Step(us, him, new Controls(), 0); } Step(us, him, new Controls { block = true }, 0); Assert.That(us.state, Is.EqualTo(Sim.CUT));
        }

        [Test]
        public void SwingingAtNothingWearsYouOutAndRestBringsItBack()
        {
            var (us, him) = Duel(12f); bool spent = false; for (int i = 0; i < 1800 && !spent; i++) { spent = Step(us, him, new Controls { light = us.state == Sim.MOVE, dash = i % 60 == 0 }, Sim.NOTE_WINDED); }
            Assert.That(spent, Is.EqualTo(true)); while (us.state != Sim.MOVE) { Step(us, him, new Controls(), 0); } Step(us, him, new Controls { light = true }, 0); Assert.That(us.state, Is.EqualTo(Sim.MOVE)); // too tired to swing
            for (int i = 0; i < 240; i++) { Step(us, him, new Controls(), 0); } Step(us, him, new Controls { light = true }, 0); Assert.That(us.state, Is.EqualTo(Sim.CUT));
        }

        static (float flew, float hurt) Finish(int cuts)
        {
            var (us, him) = Duel(1.7f); float before = him.health; bool pressed = false; Controls c = new Controls { light = cuts > 0, heavy = cuts == 0 }; float start = 0f;
            for (int i = 0; i < 700; i++)
            {
                if (Step(us, him, c, Sim.NOTE_FLUNG, true)) { start = him.z; before = him.health; } c = new Controls(); if (!us.touched) { pressed = false; }
                if (us.touched && !pressed && us.cut != Sim.OVERHEAD && us.touchAge > 0.04f) { pressed = true; if (us.chain >= cuts) { c.heavy = true; } else { c.light = true; } }
            }
            return (him.z - start, before);
        }

        [Test]
        public void TheLongerTheComboTheFurtherTheFinisherThrowsHim() { Assert.That(Finish(0).flew, Is.Not.Zero); Assert.That(Finish(0).flew + 0.8f, Is.LessThan(Finish(3).flew)); Assert.That(Finish(3).hurt, Is.LessThan(Finish(0).hurt)); }

        [Test]
        public void OnlyAFinisherGoesThroughAGuard()
        {
            foreach (bool heavy in new[] { false, true })
            {
                var (us, him) = Duel(1.7f); for (int i = 0; i < 120; i++) { us.Step(new Controls { light = !heavy && i == 10, heavy = heavy && i == 10 }); him.Step(new Controls { block = true }); us.noteCount = him.noteCount = 0; }
                Assert.That(him.health < him.fighter_health, Is.EqualTo(heavy));
            }
        }

        // Someone who does nothing but finish, from the side given, against a player with real frames. answer is told how long the moment has lasted.
        static Sim Doomed(int lane, System.Func<Sim, Controls> answer, out float slowest, out bool came)
        {
            var us = new Sim { aim_dot = 0f }; var him = new Sim(); us.Start(); him.Start(); us.StartTraining(him, Sim.FINISHES); us.phase = Sim.FIGHT; us.x = him.x = 0f; us.z = -1f; him.z = 1f; slowest = 1f; came = false;
            for (int i = 0; i < 60 * 12; i++)
            {
                if (him.state != Sim.CUT) { him.lane = lane; } him.lane = lane; Controls c = us.doomer != null ? answer(us) : new Controls(); us.Frame(c, 1f / 60f); us.noteCount = him.noteCount = 0;
                if (us.doomer != null) { came = true; if (us.tempo < slowest) { slowest = us.tempo; } } else if (came && him.state != Sim.CUT) { break; } if (us.state == Sim.STUN && came) { break; }
            }
            return us;
        }

        [Test]
        public void TimeSlowsForADeadlyBlowAndDoingNothingHurts()
        {
            Sim us = Doomed(Sim.HIGH, s => new Controls(), out float slowest, out bool came); Assert.That(came, Is.EqualTo(true)); Assert.That(slowest, Is.LessThan(0.25f)); Assert.That(us.health, Is.LessThan(us.fighter_health - 40f)); Assert.That(us.flung, Is.EqualTo(true));
        }

        [Test]
        public void OneWayOutOfFourIsTheRightOne()
        {
            for (int lane = 0; lane < 4; lane++)
            {
                int safe = 0;
                for (int key = 0; key < 4; key++)
                {
                    int k = key; Sim us = Doomed(lane, s => s.doomAge < 0.3f ? new Controls() : new Controls { moveY = k == Sim.UP ? 1f : k == Sim.DOWN ? -1f : 0f, moveX = k == Sim.LEFT ? -1f : k == Sim.RIGHT ? 1f : 0f }, out _, out bool came); Assert.That(came, Is.EqualTo(true));
                    bool whole = us.health >= us.fighter_health; Assert.That(whole, Is.EqualTo(k == Sim.WayOut(lane))); if (whole) { safe++; }
                }
                Assert.That(safe, Is.EqualTo(1));
            }
        }

        [Test]
        public void ClickingTheDotParriesAndClickingBesideItDoesNot()
        {
            for (int lane = 0; lane < 4; lane++)
            {
                // Moves the crosshair toward the dot, and clicks once it is there
                Sim us = Doomed(lane, s => { float a = (s.tipX - s.dotX) * 25f, b = (s.tipY - s.dotY) * 25f; bool on = a * a + b * b < 4f; return new Controls { lookX = System.Math.Max(-3f, System.Math.Min(3f, a)), lookY = System.Math.Max(-3f, System.Math.Min(3f, b)), light = on && s.doomAge > 0.1f }; }, out _, out bool came);
                Assert.That(came, Is.EqualTo(true)); Assert.That(us.health, Is.EqualTo(us.fighter_health)); Assert.That(us.rival.Rebounding(), Is.EqualTo(true));
                us = Doomed(lane, s => new Controls { light = s.doomAge > 0.2f }, out _, out came); Assert.That(us.health, Is.LessThan(us.fighter_health));
            }
        }

        [Test]
        public void LandingOnYourFeetGetsYouOutOfIt()
        {
            foreach (bool tries in new[] { true, false })
            {
                Sim us = Doomed(Sim.HIGH, s => new Controls(), out _, out _); bool up = false; for (int i = 0; i < 120 && !up; i++) { us.Frame(new Controls { jump = tries && us.vy < 0f && us.y < 0.5f && us.flung }, 1f / 60f); up = us.state == Sim.DASH; } Assert.That(up, Is.EqualTo(tries));
            }
        }

        [Test]
        public void StandingOffSharpensTheBlade()
        {
            var (us, him) = Duel(4f); for (int i = 0; i < 240; i++) { Step(us, him, new Controls(), 0); } Assert.That(us.focused, Is.EqualTo(true)); Assert.That(us.tension, Is.EqualTo(1f).Within(0.01)); him.z = him.prevZ = us.z + 1.7f;
            Step(us, him, new Controls { light = true }, 0); for (int i = 0; i < 60; i++) { Step(us, him, new Controls(), 0); } Assert.That(him.fighter_health - him.health, Is.EqualTo(us.cut_hurt * us.focus_power).Within(0.5)); Assert.That(us.focused, Is.EqualTo(false));
        }

        // Someone who runs in and clicks as fast as he can
        [Test]
        public void MashingLosesToTheComputer()
        {
            int won = 0; for (uint seed = 1; seed <= 12; seed++)
            {
                var us = new Sim { partner_helps = 0f }; var him = new Sim(); us.Start(); him.Start(); us.StartMatch(him); us.phase = Sim.FIGHT; us.brain.Seed(seed); him.brain.Seed(seed * 7u + 1u); us.mageOut = him.mageOut = true;
                for (int i = 0; i < 60 * 60 && !us.fallen && !him.fallen; i++) { us.mageOut = him.mageOut = true; us.camYaw = (float)(System.Math.Atan2(him.x - us.x, him.z - us.z) * 180.0 / System.Math.PI); us.Frame(new Controls { moveY = us.doomer == null ? 1f : 0f, light = i % 6 == 0 }, 1f / 60f); us.noteCount = him.noteCount = 0; } if (him.fallen) { won++; }
            }
            Assert.That(won, Is.LessThan(4));
        }

        [Test]
        public void TheOldRulesAreOneSwitchAway()
        {
            var (us, him) = Duel(1.7f); us.duel_rules = him.duel_rules = 0f; Step(us, him, new Controls { light = true }, 0); for (int i = 0; i < 60; i++) { Step(us, him, new Controls(), 0); } Assert.That(us.touched, Is.EqualTo(false)); Assert.That(him.health, Is.EqualTo(him.fighter_health - us.side_damage).Within(0.5));
        }
    }
}
