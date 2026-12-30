using NUnit.Framework;
using SwordAndSpirit.Core;

namespace SwordAndSpirit.Tests
{
    /// <summary>How the mage moves: beats of her wings, gliding, diving, sitting in the air and walking.</summary>
    public class FlyTests
    {
        static (Sim us, Sim him) Pair()
        {
            var us = new Sim { partner_helps = 0f, round_wait = 0f, dive_reach = 0f }; var him = new Sim(); us.Start(); him.Start(); us.StartTraining(him, Sim.STANDS); us.SwapTo(true); us.mana = 100f; him.mageOut = true; us.mageX = 0f; us.mageZ = -8f; us.mageY = 13f; us.mageYaw = 0f; us.x = us.prevX = 9f; return (us, him);
        }
        static void Go(Sim us, Sim him, Controls c, float time)
        {
            for (int i = 0; i < time * 120f; i++) { us.Step(new Controls()); us.StepMage(c, Sim.TICK); him.Step(new Controls()); us.noteCount = him.noteCount = 0; c.jump = false; }
        }

        [Test]
        public void ABeatOfHerWingsThrowsHerUpAndThereSheStays()
        {
            var (us, him) = Pair(); Go(us, him, new Controls { jump = true, jumpHeld = true }, 0.05f); Go(us, him, new Controls(), 1.5f); Assert.That(us.mageY, Is.GreaterThan(14.5)); Assert.That(us.mageY, Is.LessThan(17f)); float high = us.mageY; Go(us, him, new Controls(), 5f); Assert.That(us.mageY, Is.EqualTo(high).Within(0.01f)); Assert.That(us.Meditating(), Is.EqualTo(true));
        }

        [Test]
        public void SheStopsAnywhereAndGetsUpTheMomentSheMoves()
        {
            var (us, him) = Pair(); Go(us, him, new Controls { moveY = 1f }, 1f); float fast = us.MagePace(); Assert.That(fast, Is.GreaterThan(8)); Assert.That(us.mageY < 13f && us.mageY > 11.5f, Is.EqualTo(true)); Go(us, him, new Controls(), 2.5f); float x = us.mageX, z = us.mageZ; Go(us, him, new Controls(), 3f);
            Assert.That(us.mageX, Is.EqualTo(x).Within(0.001f)); Assert.That(us.mageZ, Is.EqualTo(z).Within(0.001f)); Assert.That(us.Meditating(), Is.EqualTo(true)); Go(us, him, new Controls { moveX = 1f }, 0.4f); Assert.That(us.Meditating(), Is.EqualTo(false));
        }

        [Test]
        public void ADiveTurnsIntoSpeed()
        {
            var (us, him) = Pair(); us.mageY = 20f; us.mageZ = -16f; Go(us, him, new Controls { moveY = 1f, sink = true }, 0.75f); Go(us, him, new Controls { moveY = 1f }, 0.5f); Assert.That(us.MagePace(), Is.GreaterThan(us.mage_speed + 3f)); Assert.That(us.mageY, Is.GreaterThan(5)); float held = us.MagePace(); Go(us, him, new Controls { moveY = 1f }, 0.5f); Assert.That(us.MagePace(), Is.GreaterThan(us.mage_speed + 1f)); Assert.That(us.MagePace(), Is.LessThan(held));
        }

        [Test]
        public void SheLandsSoftlyWalksAndTakesOffAgain()
        {
            var (us, him) = Pair(); us.mageX = 3f; float hard = 0f; for (int i = 0; i < 600 && !us.mageStands; i++) { hard = -us.mageVY; Go(us, him, new Controls { sink = true }, Sim.TICK * 1.01f); }
            Assert.That(us.mageStands, Is.EqualTo(true)); Assert.That(hard, Is.LessThan(5f)); Assert.That(us.mageY, Is.EqualTo(Sim.HER_EYES).Within(0.02f)); Go(us, him, new Controls { moveY = 1f }, 1f); Assert.That(us.MagePace(), Is.EqualTo(us.mage_walk).Within(0.1f)); Assert.That(us.mageStands, Is.EqualTo(true)); Go(us, him, new Controls(), 2f); Assert.That(us.MagePace(), Is.LessThan(0.05f)); Assert.That(us.sit, Is.EqualTo(0f));
            Go(us, him, new Controls { jump = true, jumpHeld = true }, 0.4f); Assert.That(us.mageStands, Is.EqualTo(false)); Assert.That(us.mageY, Is.GreaterThan(3));
        }

        [Test]
        public void ColumnsAreInHerWayAndSheCanStandOnThem()
        {
            var (us, him) = Pair(); int i = Sim.COLUMN; while (!us.Square(i)) { i++; } Stone s = us.stones[i]; us.mageX = s.x; us.mageZ = s.z - 5f; us.mageY = Sim.HER_EYES; us.mageYaw = 0f; Go(us, him, new Controls { moveY = 1f }, 3f); float dx = us.mageX - s.x, dz = us.mageZ - s.z; Assert.That(System.Math.Sqrt(dx * dx + dz * dz), Is.GreaterThan(us.StoneR(i)));
            us.mageX = s.x; us.mageZ = s.z; us.mageVX = us.mageVZ = 0f; us.mageY = us.StoneTop(i) + 4f; Go(us, him, new Controls { sink = true }, 3f); Assert.That(us.mageStands, Is.EqualTo(true)); Assert.That(us.mageY, Is.EqualTo(us.StoneTop(i) + Sim.HER_EYES).Within(0.05f));
        }

        [Test]
        public void SheStaysInsideTheWallsLowDown()
        {
            var (us, him) = Pair(); us.mageX = 0f; us.mageZ = -6f; us.mageY = Sim.HER_EYES; us.mageYaw = 200f; Go(us, him, new Controls { moveY = 1f }, 8f); Assert.That(System.Math.Sqrt(us.mageX * us.mageX + us.mageZ * us.mageZ), Is.LessThan(Sim.ARENA_R - 0.7f));
        }

        [Test]
        public void ASwordCanReachHerOnTheGround()
        {
            var (us, him) = Pair(); him.mageOut = false; us.StartTraining(him, Sim.STANDS); him.mageOut = false; him.mageX = us.x; him.mageZ = us.z + 1.4f; him.mageY = Sim.HER_EYES; us.yaw = us.camYaw = 0f; him.x = 12f; float life = him.mageLife; for (int i = 0; i < 90; i++) { us.Step(new Controls { light = i == 3 }); him.Step(new Controls()); us.noteCount = him.noteCount = 0; } Assert.That(him.mageLife, Is.LessThan(life));
        }
    }
}
