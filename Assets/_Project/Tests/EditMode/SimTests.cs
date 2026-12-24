using NUnit.Framework;
using SwordAndSpirit.Core;

namespace SwordAndSpirit.Tests
{
    /// <summary>Protects the feel: if a change alters timing, reach or determinism by accident, one of these fails.</summary>
    public class SimTests
    {
        static Sim Fight(float distance)
        {
            var sim = new Sim { aim_dot = 0f, cut_angle = 0f };
            sim.Start();
            sim.z = sim.prevZ = sim.camZ = -distance;
            return sim;
        }

        // Presses on the first step, then lets go. Returns every event with the time it happened.
        static (int events, float firstHit) Play(Sim sim, Controls press, float seconds)
        {
            int all = 0; float hit = -1f; int steps = (int)(seconds / Sim.TICK);
            for (int i = 0; i < steps; i++)
            {
                sim.Step(i == 0 ? press : new Controls { block = press.block });
                int e = sim.TakeEvents(); all |= e;
                if (hit < 0f && (e & (Sim.EV_HIT | Sim.EV_BIGHIT)) != 0) { hit = (i + 1) * Sim.TICK; }
            }
            return (all, hit);
        }

        [Test]
        public void SideCutLandsOnTime()
        {
            var result = Play(Fight(1.8f), new Controls { light = true }, 1f);
            Assert.That(result.firstHit, Is.EqualTo(0.18f).Within(0.02f));
        }

        [Test]
        public void OverheadIsSlowerThanThrustWhichIsSlowerThanASideCut()
        {
            float side = Play(Fight(1.8f), new Controls { light = true }, 1f).firstHit;
            float thrust = Play(Fight(1.8f), new Controls { thrust = true }, 1f).firstHit;
            float overhead = Play(Fight(1.8f), new Controls { heavy = true }, 1f).firstHit;
            Assert.That(side, Is.LessThan(thrust));
            Assert.That(thrust, Is.LessThan(overhead));
        }

        [Test]
        public void CutsOutOfReachMiss()
        {
            Assert.That(Play(Fight(6f), new Controls { light = true }, 1f).firstHit, Is.LessThan(0f));
        }

        [Test]
        public void LateGuardParriesAndEarlyGuardOnlyBlocks()
        {
            Assert.That(GuardAgainstBag(0.52f) & Sim.EV_PARRY, Is.Not.Zero);
            Assert.That(GuardAgainstBag(0f) & Sim.EV_BLOCK, Is.Not.Zero);
            Assert.That(GuardAgainstBag(9f) & Sim.EV_HURT, Is.Not.Zero);
        }

        // Raises guard a set time after the sandbag starts its warning.
        static int GuardAgainstBag(float delay)
        {
            Sim sim = Fight(1.8f); sim.bagFights = true;
            int events = 0; float warned = -1f;
            for (int i = 0; i < 360; i++)
            {
                float now = i * Sim.TICK;
                if (sim.bagState == 1 && warned < 0f) { warned = now; }
                bool guard = warned >= 0f && now >= warned + delay;
                sim.Step(new Controls { block = guard });
                events |= sim.TakeEvents();
                if (warned >= 0f && now > warned + 0.75f) { break; }
            }
            return events;
        }

        [Test]
        public void SameInputsAlwaysGiveTheSameFight()
        {
            Assert.That(RandomFight(1f / 60f), Is.EqualTo(RandomFight(1f / 60f)));
        }

        static string RandomFight(float dt)
        {
            Sim sim = Fight(3f); var random = new System.Random(5); var controls = new Controls();
            for (int i = 0; i < 3000; i++)
            {
                if (i % 20 == 0) { controls.moveX = random.Next(3) - 1; controls.moveY = random.Next(3) - 1; controls.block = random.Next(4) == 0; }
                controls.light = random.Next(15) == 0; controls.heavy = random.Next(50) == 0; controls.dash = random.Next(60) == 0; controls.jump = random.Next(70) == 0;
                controls.lookX = random.Next(5) - 2;
                sim.Frame(controls, dt);
            }
            return sim.x + " " + sim.z + " " + sim.yaw + " " + sim.bagX + " " + sim.totalDamage;
        }

        [Test]
        public void TuningFileAppliesAndReportsTypos()
        {
            var sim = new Sim();
            string unknown = FeelFile.Apply(sim, "run_speed = 9.5  # faster\nrun_sped = 3\n");
            Assert.That(sim.run_speed, Is.EqualTo(9.5f));
            Assert.That(unknown.Trim(), Is.EqualTo("run_sped"));
        }
    }
}
