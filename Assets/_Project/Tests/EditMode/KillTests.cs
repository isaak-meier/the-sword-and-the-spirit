using NUnit.Framework;
using SwordAndSpirit.Core;

namespace SwordAndSpirit.Tests
{
    /// <summary>The two ways a sword fight ends: a stab for someone on his back, a slice for someone on his feet.</summary>
    public class KillTests
    {
        static (Sim us, Sim him) Duel(float distance)
        {
            var us = new Sim { aim_dot = 0f }; var him = new Sim(); us.Start(); him.Start(); us.StartTraining(him, Sim.STANDS); us.x = us.prevX = him.x = him.prevX = 0f; us.z = us.prevZ = -distance * 0.5f; him.z = him.prevZ = distance * 0.5f; return (us, him);
        }

        // Real frames, until something is true
        static bool Until(Sim us, Sim him, float seconds, System.Func<Controls> press, System.Func<bool> done)
        {
            for (int i = 0; i < seconds * 60f; i++) { us.Frame(press(), 1f / 60f); if (done()) { return true; } us.noteCount = him.noteCount = 0; } return false;
        }
        static bool Told(Sim sim, int note) { for (int i = 0; i < sim.noteCount; i++) { if (sim.notes[i].kind == note) { return true; } } return false; }

        // Throws him, runs after him, and stabs as soon as he can
        static (Sim us, Sim him) Chase(bool stab)
        {
            var (us, him) = Duel(1.7f); bool first = true; Until(us, him, 2f, () => { bool now = first; first = false; return new Controls { heavy = now }; }, () => him.flung); Assert.That(him.flung, Is.EqualTo(true));
            Until(us, him, 3f, () => new Controls { moveY = 1f, heavy = stab && us.StabReady() }, () => stab ? us.stabbing : him.Down()); return (us, him);
        }

        [Test]
        public void SomeoneOnHisBackCanBeStabbedThroughTheHeart()
        {
            var (us, him) = Chase(true); Assert.That(us.stabbing, Is.EqualTo(true)); Assert.That(Until(us, him, 4f, () => new Controls(), () => Told(us, Sim.NOTE_STAB)), Is.EqualTo(true));
            Assert.That(him.fallen, Is.EqualTo(true)); Assert.That(him.slain, Is.EqualTo(Sim.STABBED)); Assert.That(us.phase, Is.EqualTo(Sim.OVER));
        }

        [Test]
        public void LeftAloneHeGetsUpAgain() { var (us, him) = Chase(false); Assert.That(him.Down(), Is.EqualTo(true)); Assert.That(Until(us, him, 3f, () => new Controls(), () => him.state == Sim.MOVE), Is.EqualTo(true)); Assert.That(him.fallen, Is.EqualTo(false)); }

        [Test]
        public void EAgainstSomeoneOnHisFeetIsAnOrdinaryFinisher() { var (us, him) = Duel(1.7f); us.Frame(new Controls { heavy = true }, 1f / 60f); us.Frame(new Controls(), 1f / 60f); Assert.That(us.state, Is.EqualTo(Sim.CUT)); Assert.That(us.stabbing, Is.EqualTo(false)); }

        [Test]
        public void TheLastCutIsASliceAcrossTheNeck()
        {
            var (us, him) = Duel(1.7f); bool first = true; Assert.That(Until(us, him, 4f, () => { bool now = first; first = false; if (!him.fallen) { him.health = 5f; } return new Controls { light = now }; }, () => Told(us, Sim.NOTE_SLICE)), Is.EqualTo(true));
            Assert.That(him.slain, Is.EqualTo(Sim.SLICED)); Assert.That(Until(us, him, 4f, () => new Controls(), () => Told(him, Sim.NOTE_COLLAPSE)), Is.EqualTo(true)); Assert.That(us.z > him.z + 1f, Is.EqualTo(true)); // he ended up behind him
            Assert.That(Until(us, him, 5f, () => new Controls(), () => us.state == Sim.MOVE && !him.fallen), Is.EqualTo(true)); // and in training, he gets up again
        }

        [Test]
        public void SomeoneWhoWasThrownEarlierCanStillBeSliced()
        {
            var (us, him) = Chase(false); Assert.That(Until(us, him, 3f, () => new Controls(), () => him.state == Sim.MOVE), Is.EqualTo(true)); him.safeT = 0f;
            us.x = us.prevX = him.x = him.prevX = 0f; us.z = us.prevZ = -0.85f; him.z = him.prevZ = 0.85f; us.vx = us.vz = him.vx = him.vz = 0f; us.yaw = 0f; Until(us, him, 1f, () => new Controls(), () => us.state == Sim.MOVE);
            bool first = true; Assert.That(Until(us, him, 4f, () => { bool now = first; first = false; if (!him.fallen) { him.health = 5f; } return new Controls { light = now }; }, () => Told(us, Sim.NOTE_SLICE)), Is.EqualTo(true)); Assert.That(him.slain, Is.EqualTo(Sim.SLICED));
        }

        // You are on your back, and he comes for you
        static Sim Stabbed(int side, System.Func<Sim, Controls> answer)
        {
            var (us, him) = Duel(1.8f); var fling = typeof(Sim).GetMethod("FlingRival", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); him.yaw = 180f; us.yaw = 0f; us.health = us.fighter_health;
            fling.Invoke(him, new object[] { us, Sim.Vec(0f, 0f, -1f), 0.8f, 4f, 1f }); Until(us, him, 2f, () => new Controls(), () => us.Down()); him.botLane = side; Assert.That(him.StabReady(), Is.EqualTo(true)); him.StartCut(Sim.OVERHEAD, 0f, -1f, 1f); him.lane = side == 0 ? Sim.FROM_LEFT : Sim.FROM_RIGHT;
            Assert.That(him.stabbing, Is.EqualTo(true)); Assert.That(Until(us, him, 2f, () => new Controls(), () => us.doomer != null), Is.EqualTo(true)); for (int i = 0; i < 150; i++) { us.Frame(us.doomer != null ? answer(us) : new Controls(), 1f / 60f); us.noteCount = him.noteCount = 0; if (us.fallen) { break; } } return us;
        }

        [Test]
        public void RollingTheRightWaySavesYouFromTheStab()
        {
            for (int side = 0; side < 2; side++) { for (int key = 0; key < 4; key++)
            {
                int k = key; Sim us = Stabbed(side, s => s.doomAge < 0.3f ? new Controls() : new Controls { moveY = k == Sim.UP ? 1f : k == Sim.DOWN ? -1f : 0f, moveX = k == Sim.LEFT ? -1f : k == Sim.RIGHT ? 1f : 0f });
                Assert.That(us.fallen, Is.EqualTo(k != (side == 0 ? Sim.RIGHT : Sim.LEFT)));
            } }
        }

        [Test]
        public void KillMovesCanBeTurnedOff()
        {
            var (us, him) = Duel(1.7f); us.kill_moves = him.kill_moves = 0f; bool first = true; Until(us, him, 1.5f, () => { bool now = first; first = false; if (!him.fallen) { him.health = 5f; } return new Controls { light = now }; }, () => him.fallen); Assert.That(him.fallen, Is.EqualTo(true)); Assert.That(him.slain, Is.EqualTo(Sim.WHOLE));
        }

        [Test]
        public void AControllerGetsABiggerDot()
        {
            foreach (bool pad in new[] { false, true })
            {
                var us = new Sim { aim_dot = 0f }; var him = new Sim(); us.Start(); him.Start(); us.StartTraining(him, Sim.FINISHES); us.z = -1f; him.z = 1f; Until(us, him, 12f, () => new Controls { pad = pad }, () => us.doomer != null && us.doomAge > 0.1f);
                Assert.That(us.dotReach, Is.EqualTo(us.dot_size * (pad ? us.pad_dot : 1f)).Within(0.0001));
            }
        }
    }
}
