using NUnit.Framework;
using SwordAndSpirit.Core;

namespace SwordAndSpirit.Tests
{
    /// <summary>Knockback and combos: one hit leads to the next, with any weapon, and there is always an end to it.</summary>
    public class ComboTests
    {
        static (Sim us, Sim him) Duel(float worn)
        {
            var us = new Sim { aim_dot = 0f, partner_helps = 0f, round_wait = 0f }; var him = new Sim(); us.Start(); him.Start(); us.StartMatch(him); us.phase = him.phase = Sim.FIGHT; us.mageOut = him.mageOut = true; us.bow_spread = 0f; us.breath_hit = 100f;
            us.x = him.x = 0f; us.z = us.prevZ = -0.9f; him.z = him.prevZ = 0.9f; him.yaw = 180f; him.health = him.fighter_health * (1f - worn); return (us, him);
        }
        static void Go(Sim us, Sim him, Controls c, Controls his = new Controls()) { us.Step(c); us.StepMage(new Controls(), Sim.TICK); him.Step(his); us.noteCount = him.noteCount = us.numberCount = him.numberCount = 0; }

        // Presses the next thing a moment after every hit. l = cut, u = cut stepping back, e = finisher, j = jump and cut, 1 2 3 = that weapon, and an attack with it
        static int Combo(Sim us, Sim him, string presses, Controls his = new Controls())
        {
            int hits = 0, k = 0, known = 0; float since = 9f; bool cut = false;
            for (int i = 0; i < 900; i++)
            {
                var c = new Controls { jumpHeld = us.vy > 0f }; char now = k < presses.Length ? presses[k] : ' '; if (now == 'u') { c.moveY = -1f; }
                if (cut && since > 0.16f) { c.light = true; cut = false; }
                else if (k == 0 || (known < him.juggle && since > 0.05f && !cut))
                {
                    known = him.juggle; if (now == 'l' || now == 'u' || now == '1' || now == '2' || now == '3') { c.light = true; } if (now >= '1' && now <= '3') { c.weapon = now - '0'; } if (now == 'e') { c.heavy = true; } if (now == 'j') { c.jump = c.jumpHeld = true; cut = true; } k++;
                }
                float before = him.health; Go(us, him, c, his); if (him.health < before) { hits++; since = 0f; } else { since += Sim.TICK; } if (hits > 0 && him.juggle == 0) { break; }
            }
            return hits;
        }

        [Test]
        public void HitsWithOneWeaponLinkUp() { var (us, him) = Duel(0f); Assert.That(Combo(us, him, "llll"), Is.EqualTo(4)); }

        [Test]
        public void HitsWithDifferentWeaponsLinkUp()
        {
            var (us, him) = Duel(0f); Assert.That(Combo(us, him, "l3l1e"), Is.EqualTo(5)); // sword, spear, spear, sword, finisher
            (us, him) = Duel(0f); Assert.That(Combo(us, him, "u222"), Is.EqualTo(4)); Assert.That(us.weapon, Is.EqualTo(Sim.BOW)); // up, and three arrows before he lands
        }

        [Test]
        public void HeCanBeFollowedIntoTheAir() { foreach (float worn in new[] { 0f, 0.4f }) { var (us, him) = Duel(worn); him.health = 1000f; him.fighter_health = 1000f / (1f - worn); Assert.That(Combo(us, him, "ujll"), Is.GreaterThan(3)); } }

        static float Thrown(float worn, bool up = false)
        {
            var (us, him) = Duel(worn); him.health = him.fighter_health * (1f - worn); Go(us, him, new Controls { light = true, moveY = up ? -1f : 1f }); for (int i = 0; i < 60 && him.juggle == 0; i++) { Go(us, him, new Controls()); } return up ? him.vy : him.flew;
        }

        [Test]
        public void TheMoreHeIsHurtTheFurtherHeFlies() { Assert.That(Thrown(0.7f), Is.GreaterThan(Thrown(0f) * 1.6f)); Assert.That(Thrown(0f, true), Is.GreaterThan(5f)); }

        [Test]
        public void RepeatingYourselfIsWorthLess()
        {
            var (us, him) = Duel(0f); Combo(us, him, "llll"); float same = him.fighter_health - him.health; Assert.That(same, Is.LessThan(us.cut_hurt * 4f * 0.75f));
        }

        [Test]
        public void NobodyIsHeldForEver()
        {
            var (us, him) = Duel(0f); us.combo_limit = 6f; him.health = him.fighter_health = 5000f; int most = 0; for (int i = 0; i < 1500; i++) { Go(us, him, new Controls { light = us.touched && us.touchAge > 0.04f && us.link == 0 || us.state == Sim.MOVE, moveY = 0f }); most = System.Math.Max(most, him.juggle); if (him.juggle == 6) { break; } } Assert.That(most, Is.EqualTo(6)); Assert.That(him.safeT, Is.GreaterThan(1f));
        }

        [Test]
        public void LeaningOnTheKeysBendsTheFlight()
        {
            float Side(float lean) { var (us, him) = Duel(0.3f); him.robot = false; him.camYaw = 180f; for (int i = 0; i < 70; i++) { Go(us, him, new Controls { light = i == 0, moveY = 1f }, new Controls { moveX = lean }); } return him.x; }
            Assert.That(System.Math.Abs(Side(1f) - Side(-1f)), Is.GreaterThan(0.5f));
        }

        [Test]
        public void ASwingThatMissesCannotBeBrokenOff()
        {
            var (us, him) = Duel(0f); him.z = him.prevZ = 9f; Go(us, him, new Controls { light = true }); int held = 0; while (us.weapon == Sim.SWORD && held < 200) { held++; Go(us, him, new Controls { weapon = 3, light = held == 5 }); }
            var (a, b) = Duel(0f); Go(a, b, new Controls { light = true }); int quick = 0; while (a.weapon == Sim.SWORD && quick < 200) { quick++; if (a.freeze > 0f) { quick--; } Go(a, b, new Controls { weapon = 3 }); } Assert.That(quick + 10, Is.LessThan(held));
        }

        [Test]
        public void HeCanGetOutOfTheAirOnceHeHasHisWitsBack()
        {
            var (us, him) = Duel(0.6f); him.robot = false; Go(us, him, new Controls { heavy = true }); bool dashed = false; for (int i = 0; i < 700 && !dashed; i++) { if (him.doomer != null) { him.doomAge += Sim.TICK; } Go(us, him, new Controls(), new Controls { dash = him.flung && him.reel <= 0f }); dashed |= him.state == Sim.DASH; } Assert.That(dashed, Is.True);
        }

        [Test]
        public void WithoutTheSettingNothingChanges() { var (us, him) = Duel(0.7f); us.melee = him.melee = 0f; Combo(us, him, "ll"); Assert.That(him.juggle, Is.EqualTo(0)); Assert.That(him.flew, Is.EqualTo(0f)); }

        [Test]
        public void TheComboTestCanStartHimHurt()
        {
            var us = new Sim(); var him = new Sim(); us.Start(); him.Start(); us.StartTraining(him, Sim.COMBOS); Assert.That(him.Worn(), Is.EqualTo(0f)); us.Frame(new Controls { foes = true }, Sim.TICK); us.Frame(new Controls(), Sim.TICK * 2f); Assert.That(him.Worn(), Is.EqualTo(0.35f)); Assert.That(him.health, Is.EqualTo(him.fighter_health));
            us.Frame(new Controls { foes = true }, Sim.TICK); us.Frame(new Controls { foes = true }, Sim.TICK); Assert.That(him.Worn(), Is.EqualTo(0f));
        }
    }
}
