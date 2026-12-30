using NUnit.Framework;
using SwordAndSpirit.Core;

namespace SwordAndSpirit.Tests
{
    /// <summary>Split screen: several people, one fight.</summary>
    public class CouchTests
    {
        static readonly Controls None = new Controls();

        static (Sim teal, Sim red) Match(int teals, bool tealMage, int reds, bool redMage)
        {
            var teal = new Sim { round_wait = 0f }; var red = new Sim { round_wait = 0f }; teal.Start(); red.Start(); teal.StartCouch(red, teals, tealMage, reds, redMage); return (teal, red);
        }
        static void Go(Sim teal, Sim red, Controls a, Controls aMage, Controls b, Controls bMage, int frames = 1) { for (int i = 0; i < frames; i++) { teal.FrameCouch(a, aMage, b, bMage, 1f / 60f); teal.noteCount = red.noteCount = 0; } }

        [Test]
        public void EachPersonMovesTheirOwnSwordsman()
        {
            var (teal, red) = Match(1, false, 1, false); teal.partner_helps = red.partner_helps = 0f; Go(teal, red, None, None, None, None, 5); float z = teal.z, x = red.x;
            Go(teal, red, new Controls { moveY = -1f }, None, None, None, 30); Assert.That(teal.z, Is.LessThan(z - 0.5f)); Assert.That(red.x, Is.EqualTo(x).Within(0.05)); z = teal.z;
            Go(teal, red, None, None, new Controls { moveX = 1f }, None, 40); Assert.That(System.Math.Abs(red.x - x), Is.GreaterThan(0.5)); Assert.That(teal.robot || red.robot, Is.False);
        }

        [Test]
        public void EitherCanHurtTheOther()
        {
            foreach (bool redStrikes in new[] { false, true })
            {
                var (teal, red) = Match(1, false, 1, false); teal.partner_helps = red.partner_helps = 0f; Go(teal, red, None, None, None, None, 3);
                teal.x = teal.prevX = 0f; teal.z = teal.prevZ = -0.8f; red.x = red.prevX = 0f; red.z = red.prevZ = 0.8f; var hit = new Controls { light = true };
                Go(teal, red, redStrikes ? None : hit, None, redStrikes ? hit : None, None); Go(teal, red, None, None, None, None, 60);
                Assert.That((redStrikes ? teal : red).health, Is.LessThan((redStrikes ? teal : red).fighter_health)); Assert.That((redStrikes ? red : teal).health, Is.EqualTo((redStrikes ? red : teal).fighter_health));
            }
        }

        [Test]
        public void TwoFriendsShareOneTeam()
        {
            var (teal, red) = Match(2, false, 0, false); red.partner_helps = 0f; Go(teal, red, None, None, None, None, 5); float x = teal.x, high = teal.mageY, looks = teal.mageYaw;
            Go(teal, red, new Controls { moveX = 1f }, new Controls { jumpHeld = true, lookX = 1f }, None, None, 20);
            Assert.That(System.Math.Abs(teal.x - x), Is.GreaterThan(0.2)); Assert.That(teal.mageY, Is.GreaterThan(high)); Assert.That(teal.mageYaw, Is.Not.EqualTo(looks)); Assert.That(teal.robot || teal.mageDriven, Is.False); Assert.That(red.robot && red.mageDriven, Is.True);
            Eye his = teal.EyeOf(false), hers = teal.EyeOf(true); Assert.That(hers.y - his.y, Is.GreaterThan(4f)); // two pairs of eyes
            float mana = teal.mana; Go(teal, red, None, new Controls { light = true }, None, None, 3); Assert.That(teal.mana, Is.LessThan(mana)); Assert.That(teal.state, Is.EqualTo(Sim.MOVE)); // she cast, he did not swing
        }

        [Test]
        public void TheComputerPlaysWhoeverIsLeft()
        {
            var (teal, red) = Match(1, true, 1, false); Go(teal, red, None, None, None, None, 2); Assert.That(teal.robot && !teal.mageDriven, Is.True); Assert.That(!red.robot && red.mageDriven, Is.True);
            float z = teal.z, x = teal.x; Go(teal, red, None, None, None, None, 240); Assert.That(System.Math.Abs(teal.z - z) + System.Math.Abs(teal.x - x), Is.GreaterThan(0.5)); // his partner goes out and fights
            Go(teal, red, new Controls { swap = true }, None, None, None); Assert.That(teal.mageMode, Is.False); Assert.That(teal.humans, Is.EqualTo(1)); Go(teal, red, None, None, None, None, 2); Assert.That(teal.robot, Is.False);
        }

        [Test]
        public void NobodyGetsAHeadStart()
        {
            var (teal, red) = Match(1, false, 1, false); Go(teal, red, None, None, None, None, 60); Assert.That(teal.swordTell + red.swordTell + teal.spellTell + red.spellTell, Is.EqualTo(0f)); Assert.That(teal.brain.skill, Is.EqualTo(red.brain.skill));
        }

        [Test]
        public void ADeadlyBlowSlowsTimeForWhoeverItIsAimedAt()
        {
            var (teal, red) = Match(1, false, 1, false); teal.partner_helps = red.partner_helps = 0f; Go(teal, red, None, None, None, None, 3); teal.x = teal.prevX = 0f; teal.z = teal.prevZ = -0.8f; red.x = red.prevX = 0f; red.z = red.prevZ = 0.8f;
            Go(teal, red, None, None, new Controls { heavy = true }, None); bool slow = false; int way = -1;
            for (int i = 0; i < 400 && way < 0; i++) { Go(teal, red, None, None, None, None); if (teal.doomer != null) { slow |= teal.tempo < 0.6f && red.tempo == teal.tempo; if (teal.doomAge > 0.2f) { way = 1; } } }
            Assert.That(slow, Is.True); Assert.That(way, Is.EqualTo(1));
        }

        [Test]
        public void FourPeopleAndThenOneAgain()
        {
            var (teal, red) = Match(2, false, 2, false); Go(teal, red, None, new Controls { moveY = 1f }, None, new Controls { moveY = 1f }, 30); Assert.That(teal.robot || teal.mageDriven || red.robot || red.mageDriven, Is.False);
            teal.EndCouch(); teal.StartMatch(red); teal.Frame(None, 1f / 60f); Assert.That(teal.couch || red.couch, Is.False); Assert.That(red.robot && red.mageDriven && teal.mageDriven && !teal.robot, Is.True);
        }

        [Test]
        public void AMatchWithTwoPeopleComesToAnEnd()
        {
            var (teal, red) = Match(1, false, 1, false); red.health = 0.5f; teal.partner_helps = red.partner_helps = 0f; Go(teal, red, None, None, None, None, 3); red.fallen = true; Go(teal, red, None, None, None, None, 30);
            Assert.That(teal.lastWinner, Is.EqualTo(1)); Assert.That(red.lastWinner, Is.EqualTo(2)); // each hears it from their own side
        }
    }
}
