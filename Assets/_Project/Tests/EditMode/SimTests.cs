using NUnit.Framework;
using SwordAndSpirit.Core;

namespace SwordAndSpirit.Tests
{
    /// <summary>Protects the feel: if a change alters timing, reach or determinism by accident, one of these fails.</summary>
    public class SimTests
    {
        static Sim Fight(float distance)
        {
            var sim = new Sim { duel_rules = 0f, aim_dot = 0f, cut_angle = 0f };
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
        public void FirstStrikeLandsOnTime()
        {
            var result = Play(Fight(1.8f), new Controls { light = true }, 1f);
            Assert.That(result.firstHit, Is.EqualTo(0.15f).Within(0.02f));
        }

        [Test]
        public void OverheadIsSlowerThanThrustWhichIsSlowerThanAStrike()
        {
            float side = Play(Fight(1.8f), new Controls { light = true }, 1f).firstHit;
            float thrust = Play(Fight(1.8f), new Controls { thrust = true }, 1f).firstHit;
            float overhead = Play(Fight(1.8f), new Controls { heavy = true }, 1f).firstHit;
            Assert.That(side, Is.LessThan(thrust));
            Assert.That(thrust, Is.LessThan(overhead));
        }

        [Test]
        public void ThreeClicksPlayThreeStrikesAndTheLastHitsHardest()
        {
            Assert.That(Strikes(3, 0.3f), Is.EqualTo("5 6 7"));
            Assert.That(Strikes(4, 0.3f), Is.EqualTo("5 6 7 5"));
            Assert.That(Strikes(2, 0.65f), Is.EqualTo("5 5")); // too slow: the combo starts over
            var sim = new Sim { duel_rules = 0f };
            Assert.That(sim.Damage(Sim.STRIKE1), Is.LessThan(sim.Damage(Sim.STRIKE3)));
        }

        // Clicks at a steady pace and lists the cuts that came out
        static string Strikes(int clicks, float every)
        {
            Sim sim = Fight(6f); string played = ""; int was = Sim.MOVE; float before = 0f;
            for (int i = 0; i < (int)((clicks * every + 1.5f) / Sim.TICK); i++)
            {
                bool click = i / (int)(every / Sim.TICK) < clicks && i % (int)(every / Sim.TICK) == 0;
                sim.Step(new Controls { light = click });
                if (sim.state == Sim.CUT && (was != Sim.CUT || sim.t < before)) { played += sim.cut + " "; }
                was = sim.state; before = sim.t;
            }
            return played.Trim();
        }

        [Test]
        public void PlantedFeetNeverSlide()
        {
            Sim sim = Fight(6f); int steps = 0;
            for (int i = 0; i < 480; i++)
            {
                Foot right = sim.feet[0], left = sim.feet[1];
                sim.Step(new Controls { moveX = i / 90 % 2 == 0 ? 1f : 0f, moveY = 1f });
                if ((sim.TakeEvents() & Sim.EV_STEP) != 0) { steps++; }
                if (right.planted && sim.feet[0].planted) { Assert.That(Sim.Len(Sim.Sub(sim.feet[0].at, right.at)), Is.LessThan(0.001)); }
                if (left.planted && sim.feet[1].planted) { Assert.That(Sim.Len(Sim.Sub(sim.feet[1].at, left.at)), Is.LessThan(0.001)); }
            }
            Assert.That(8, Is.LessThan(steps)); // four seconds of running is at least eight footsteps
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

        // Holds guard and jump for a while, lets go, and reports how high he got and what happened
        static (float top, int events) SuperJump(float held)
        {
            Sim sim = Fight(6f); float top = 0f; int events = 0;
            for (int i = 0; i < 1200; i++)
            {
                float t = i * Sim.TICK; bool jump = t >= 0.2f && t < 0.2f + held;
                sim.Step(new Controls { block = t < 0.3f + held, jumpHeld = jump, jump = jump && t - Sim.TICK < 0.2f });
                events |= sim.TakeEvents(); top = System.Math.Max(top, sim.y);
            }
            Assert.That(sim.y, Is.EqualTo(0f).Within(0.001));
            return (top, events);
        }

        [Test]
        public void ChargingLongerJumpsHigher()
        {
            var full = SuperJump(1.2f); var tap = SuperJump(0.1f); var sim = new Sim { duel_rules = 0f };
            Assert.That(sim.super_height, Is.LessThan(full.top)); // the float at the top adds a little
            Assert.That(full.top, Is.LessThan(sim.super_height * 1.2));
            Assert.That(tap.top, Is.LessThan(full.top * 0.5));
            Assert.That(full.events & Sim.EV_SLAM, Is.Not.Zero);
        }

        static Sim Mage(int spell, float x, float z)
        {
            Sim sim = Fight(6f); sim.SwapTo(true); sim.spell = spell;
            float dx = x - sim.mageX, dz = z - sim.mageZ;
            sim.mageYaw = Sim.Deg(M.Atan2(dx, dz)); sim.magePitch = Sim.Deg(M.Atan2(sim.mageY, M.Sqrt(dx * dx + dz * dz)));
            sim.Frame(new Controls { light = true }, 1f / 60f);
            return sim;
        }

        [Test]
        public void StarsAndSpiritsHitTheSandbag()
        {
            foreach (int spell in new[] { Sim.STAR, Sim.SPIRIT })
            {
                Sim sim = Mage(spell, 0.8f, 0f);
                for (int i = 0; i < 300; i++) { sim.Frame(new Controls(), 1f / 60f); }
                Assert.That(0f, Is.LessThan(sim.totalDamage));
            }
        }

        [Test]
        public void AStoneUnderTheSwordsmanThrowsHim()
        {
            Sim sim = Mage(Sim.STONE, 0f, -6f); float top = 0f;
            for (int i = 0; i < 90; i++) { sim.Frame(new Controls(), 1f / 60f); top = System.Math.Max(top, sim.y); }
            Assert.That(3f, Is.LessThan(top));
        }

        static Sim BesideStone()
        {
            Sim sim = Fight(6f); sim.stones[0] = new Stone { on = true, x = 0f, z = -4.4f, age = 1f, top = Sim.STONE_H }; return sim;
        }

        [Test]
        public void TheSwordCutsStones()
        {
            Sim once = BesideStone(); Play(once, new Controls { light = true }, 0.5f);
            Assert.That(once.stones[0].on, Is.EqualTo(true)); Assert.That(once.stones[0].top, Is.LessThan(1.6)); // the top slid off
            Play(once, new Controls { light = true }, 0.5f);
            Assert.That(once.stones[0].on, Is.EqualTo(false));
            Sim heavy = BesideStone(); Play(heavy, new Controls { heavy = true }, 0.8f);
            Assert.That(heavy.stones[0].on, Is.EqualTo(false)); // one heavy cut is enough
        }

        // Lets him fall onto a stone from just above it
        static Sim OnTopOf(int i, Sim sim)
        {
            sim.x = sim.stones[i].x; sim.z = sim.stones[i].z; sim.y = sim.StoneTop(i) + 1f; sim.vy = -1f; for (int k = 0; k < 60; k++) { sim.Frame(new Controls(), 1f / 60f); } return sim;
        }

        static void Wait(Sim sim, float seconds) { for (int k = 0; k < seconds * 60f; k++) { sim.Frame(new Controls(), 1f / 60f); } }

        [Test]
        public void SquareTopsAreGround()
        {
            Sim sim = OnTopOf(Sim.COLUMN, Fight(20f)); Assert.That(sim.Grounded(), Is.EqualTo(true)); Assert.That(sim.y, Is.EqualTo(7.42f));
            for (int k = 0; k < 6; k++) { Play(sim, new Controls { light = true, moveY = 1f }, 0.4f); } Assert.That(sim.y, Is.EqualTo(7.42f)); // attacking does not carry him over the edge
            for (int k = 0; k < 120; k++) { sim.Frame(new Controls { moveY = 1f }, 1f / 60f); } Assert.That(sim.y, Is.EqualTo(0f)); // walking does
            Sim broken = OnTopOf(Sim.COLUMN + 1, Fight(20f)); for (int k = 0; k < 120; k++) { broken.Frame(new Controls(), 1f / 60f); } Assert.That(broken.y, Is.EqualTo(0f));
        }

        [Test]
        public void TheCameraIsAsHighOnAColumnAsOnTheFloor()
        {
            float Above(Sim sim, bool aim) { for (int k = 0; k < 120; k++) { sim.camPitch = 0f; sim.Frame(new Controls { weapon = k == 0 ? Sim.BOW : 0, block = aim }, 1f / 60f); } return sim.eyeY - sim.y; }
            foreach (bool aim in new[] { false, true }) { Assert.That(Above(OnTopOf(Sim.COLUMN, Fight(20f)), aim), Is.EqualTo(Above(Fight(9f), aim)).Within(0.05)); }
        }

        [Test]
        public void HeCanAimAlmostStraightUp()
        {
            Sim sim = Fight(9f); for (int k = 0; k < 120; k++) { sim.Frame(new Controls { weapon = k == 0 ? Sim.BOW : 0, block = true, lookY = 2f }, 1f / 60f); }
            Assert.That(sim.camPitch, Is.LessThan(-70)); Assert.That(0.8f, Is.LessThan(sim.eyeY - sim.y)); // and the camera stays off the ground
        }

        [Test]
        public void ACutStoneNoLongerCarriesHim()
        {
            Sim sim = OnTopOf(0, BesideStone()); Assert.That(sim.y, Is.EqualTo(Sim.STONE_H));
            sim.stones[0].cuts = 1; sim.stones[0].top = 1.2f; for (int k = 0; k < 90; k++) { sim.Frame(new Controls(), 1f / 60f); } Assert.That(sim.y, Is.EqualTo(0f));
        }

        [Test]
        public void ThreeCutsFellAColumnAndItComesBack()
        {
            Sim sim = Fight(20f); int i = Sim.COLUMN; float d = M.Sqrt(sim.stones[i].x * sim.stones[i].x + sim.stones[i].z * sim.stones[i].z), k = (d - 1.5f) / d;
            sim.x = sim.stones[i].x * k; sim.z = sim.stones[i].z * k; sim.camYaw = sim.yaw = Sim.Deg(M.Atan2(sim.x, sim.z));
            Play(sim, new Controls { light = true }, 0.6f); Play(sim, new Controls { light = true }, 0.6f); Assert.That(sim.Square(i), Is.EqualTo(true)); Assert.That(sim.StoneTop(i), Is.EqualTo(7.42f)); // sliced, but standing
            Play(sim, new Controls { light = true }, 0.6f); Assert.That(sim.Square(i), Is.EqualTo(false)); Assert.That(sim.StoneTop(i), Is.LessThan(1.9)); Assert.That(sim.BagOn(), Is.EqualTo(false)); Play(sim, new Controls { light = true }, 0.6f); // and he can still swing with no sandbag there
            Wait(sim, 3f); Assert.That(0f, Is.LessThan(sim.crashes));
            sim.x = 0f; sim.z = 0f; Wait(sim, sim.column_back + 2f); Assert.That(sim.Square(i), Is.EqualTo(true)); Assert.That(sim.StoneTop(i), Is.EqualTo(7.42f));
        }

        // Takes the bow, puts the dot on the sandbag, draws for this long and lets go
        static Sim Shoot(float draw, bool cancel = false)
        {
            Sim sim = Fight(9f); sim.Frame(new Controls { weapon = Sim.BOW }, 1f / 60f);
            for (int k = 0; k < 150; k++)
            {
                float at = k / 60f - 0.5f, dx = sim.bagX - sim.eyeX, dz = sim.bagZ - sim.eyeZ; if (at < 0f) { sim.camYaw = Sim.Deg(M.Atan2(dx, dz)); sim.camPitch = Sim.Deg(M.Atan2(sim.eyeY - 1.2f, M.Sqrt(dx * dx + dz * dz))); }
                bool pull = at >= 0f && at < draw; sim.Frame(new Controls { block = !cancel || at < draw - 0.05f, light = pull && at < 0.01f, lightHeld = pull }, 1f / 60f);
            }
            return sim;
        }

        [Test]
        public void ALongerDrawHitsHarderAndTheSweetSpotHardest()
        {
            float tap = Shoot(0.10f).totalDamage, half = Shoot(0.45f).totalDamage, perfect = Shoot(0.92f).totalDamage, late = Shoot(1.4f).totalDamage;
            Assert.That(0f, Is.LessThan(tap)); Assert.That(tap, Is.LessThan(half)); Assert.That(half, Is.LessThan(late)); Assert.That(late, Is.LessThan(perfect)); Assert.That(late, Is.EqualTo(22f)); Assert.That(perfect, Is.EqualTo(22f * 1.8f).Within(0.001));
            Assert.That(Shoot(0.92f, true).totalDamage, Is.EqualTo(0f)); // letting go of the aim keeps the arrow
        }

        [Test]
        public void AParriedArrowComesBack()
        {
            Sim a = new Sim { duel_rules = 0f }, b = new Sim { duel_rules = 0f }; a.StartMatch(b); a.partner_helps = 0f; a.weapon = Sim.BOW; a.phase = Sim.OVER; a.phaseT = 0f; a.z = -4f; b.z = 4f; b.yaw = b.camYaw = 180f; b.blocking = true; b.blockT = 0f; float health = a.health;
            a.arrows[0] = new Arrow { on = true, at = new V { x = 0f, y = 1.2f, z = 3f }, v = new V { x = 0f, y = 0f, z = 50f }, power = 1f, damage = 22f, stone = -1, id = 1 };
            for (int k = 0; k < 4; k++) { b.blocking = true; b.blockT = 0f; b.StepMage(new Controls(), Sim.TICK); a.StepMage(new Controls(), Sim.TICK); } Assert.That(a.arrows[0].on, Is.EqualTo(false)); Assert.That(b.arrows[0].on, Is.EqualTo(true));
            for (int k = 0; k < 60; k++) { b.StepMage(new Controls(), Sim.TICK); } Assert.That(a.health, Is.LessThan(health));
        }

        [Test]
        public void TheStanceCanBeWidenedAndOldPoseFilesStillLoad()
        {
            float Apart(float wide, float at)
            {
                Sim sim = new Sim { duel_rules = 0f }; sim.Start(); string line = "0 0.1 1.03 0.42 -8 40 0 4 14 10 0.06 1 -0.3 1 0.2 0 0"; Assert.That(sim.moves.Read("[idle]\n" + line + (wide == 0f ? "" : " " + wide.ToString(System.Globalization.CultureInfo.InvariantCulture) + " 0 0 0 0 0")), Is.EqualTo(""));
                foreach (float[] key in sim.moves.Find("cut 1").keys) { key[KeyPart.WIDE] = wide; } sim.Preview(at < 0f ? 0 : Sim.CUTS, System.Math.Max(0f, at), Sim.Vec(0f, 0f, 0f), null); return sim.FootAt(0).x - sim.FootAt(1).x;
            }
            Assert.That(Apart(0.4f, -1f) - Apart(0f, -1f), Is.EqualTo(0.4f).Within(0.03)); Assert.That(Apart(0.4f, 0.12f) - Apart(0f, 0.12f), Is.EqualTo(0.4f).Within(0.05));
            MoveBook book = MoveBook.Standard(); string text = book.Write(); Assert.That(new MoveBook().Read(text), Is.EqualTo("")); // what the workshop saves can be read again
        }

        [Test]
        public void EveryMoveHasItsPosesAndAnOldBowPoseKeepsItsHands()
        {
            MoveBook book = MoveBook.Standard(); foreach (string name in Sim.MoveNames) { Assert.That(book.Find(name) != null, Is.EqualTo(true)); }
            float tilt = book.Find("bow").keys[0][KeyPart.PITCH]; string before = "[bow]\n0 0.31 0.88 0.06 30 -60 0 3 -8 -4 0.05 0 -0.34 0.92 0.24 0 0\n";
            book.Read(before); Assert.That(book.Find("bow").keys[0][KeyPart.SIDE], Is.EqualTo(0.31f)); Assert.That(book.Find("bow").keys[0][KeyPart.PITCH], Is.EqualTo(tilt)); // the bow is not held upside down
            book.Read(before + "[bow walk] loop\n0 0 0 0 0 0 0 0 0 0 0 0 0 0 0 0 0\n"); Assert.That(book.Find("bow").keys[0][KeyPart.PITCH], Is.EqualTo(-60f)); // from now on it is his to choose
        }

        [Test]
        public void TheBowCanBePosedAndFollowsThrough()
        {
            Sim sim = new Sim { duel_rules = 0f }; sim.Start(); V place = Sim.Vec(0f, 0f, 0f); sim.Preview(Sim.BOW_AIM, sim.bow_full * 0.98f, place, null); float upright = sim.bowUp.y, high = sim.bowGrip.y;
            sim.Preview(Sim.BOW_AIM, sim.bow_full + sim.bow_follow * 0.95f, place, null); Assert.That(sim.bowUp.y, Is.LessThan(upright - 0.1)); Assert.That(sim.bowGrip.y, Is.LessThan(high - 0.1)); // after the shot it tips and sinks
            foreach (float[] key in sim.moves.Find("bow run").keys) { key[KeyPart.ARROW] = 1f; key[KeyPart.BEND] = 0.5f; } sim.Preview(Sim.BOW_RUN, 0.1f, place, null); Assert.That(sim.bowArrow, Is.EqualTo(1f).Within(0.001)); Assert.That(sim.bowBend, Is.EqualTo(0.5f).Within(0.001));
            string saved = sim.moves.Write(); MoveBook again = MoveBook.Standard(); Assert.That(again.Read(saved), Is.EqualTo("")); Assert.That(again.Find("bow run").keys[0][KeyPart.BEND], Is.EqualTo(0.5f));
            foreach (float[] key in sim.moves.Find("bow aim").keys) { key[KeyPart.PITCH] = 0f; } again.Read(sim.moves.Write()); Assert.That(again.Find("bow aim").keys[2][KeyPart.PITCH], Is.EqualTo(0f)); // a follow-through he takes out stays out
        }

        [Test]
        public void TheArrowPointsWhereItIsAimedHoweverHeIsPosed()
        {
            foreach (float across in new[] { -0.45f, -0.1f, 0.2f }) foreach (float pitch in new[] { -30f, 2f, 20f })
            {
                Sim sim = new Sim { duel_rules = 0f }; sim.Start(); sim.z = -9f; sim.camYaw = 40f; foreach (float[] key in sim.moves.Find("bow aim").keys) { key[KeyPart.LSIDE] = across; }
                for (int i = 0; i < 90; i++) { sim.camPitch = pitch; sim.camYaw = 40f; Controls c = new Controls(); c.weapon = i == 0 ? Sim.BOW : 0; c.block = true; c.lightHeld = i >= 30; sim.Frame(c, 1f / 60f); }
                V arrow = Sim.Norm(Sim.Sub(Sim.Add(sim.bowGrip, Sim.Mul(sim.bowUp, 0.03f)), sim.nock)), way = Sim.Norm(Sim.Sub(sim.bowTarget, sim.nock)); Assert.That(1f - Sim.Dot(arrow, way), Is.LessThan(0.0005f)); // within two degrees
            }
        }

        static Sim Raising(int casts, float across)
        {
            Sim sim = new Sim { duel_rules = 0f }; sim.Start(); sim.mageMode = true; sim.magePitch = 45f;
            for (int k = 0; k < casts; k++) { sim.mageYaw = k * across; Controls c = new Controls(); c.spell = Sim.STONE + 1; sim.Frame(c, 1f / 60f); c.spell = 0; c.light = true; sim.Frame(c, 1f / 60f); for (int i = 0; i < 80; i++) { sim.Frame(new Controls(), 1f / 60f); } } return sim;
        }
        static int Standing(Sim sim) { int n = 0; for (int i = 0; i < Sim.COLUMN; i++) { if (sim.StoneUp(i) > 0.9f) { n++; } } return n; }

        [Test]
        public void TheMagesStonesStayUntilThereAreTooMany()
        {
            Sim sim = Raising(4, 12f); Assert.That(Standing(sim), Is.EqualTo(4)); for (int i = 0; i < 7200; i++) { sim.Frame(new Controls(), 1f / 60f); } Assert.That(Standing(sim), Is.EqualTo(4)); // two minutes on
            Assert.That(Standing(Raising(14, 12f)), Is.EqualTo(10));
        }

        [Test]
        public void StonesRaisedInOnePlaceStandSideBySide()
        {
            Sim sim = Raising(5, 0f); Assert.That(Standing(sim), Is.EqualTo(5));
            for (int a = 0; a < Sim.COLUMN; a++) for (int b = 0; b < a; b++) { if (sim.stones[a].on && sim.stones[b].on) { float x = sim.stones[a].x - sim.stones[b].x, z = sim.stones[a].z - sim.stones[b].z; Assert.That(1.7f - M.Sqrt(x * x + z * z), Is.LessThan(0f)); } }
        }

        [Test]
        public void APerfectShotStrikesTheMomentItLeaves()
        {
            foreach (bool perfect in new[] { true, false })
            {
                Sim sim = new Sim { duel_rules = 0f }; sim.Start(); sim.z = -12f; int struck = 0; int full = (int)(sim.bow_full * 60f);
                for (int i = 0; i < 40 + full + 6 && struck == 0; i++)
                {
                    sim.camPitch = 3f; sim.camYaw = 0f; Controls c = new Controls(); c.weapon = i == 0 ? Sim.BOW : 0; c.block = true; c.lightHeld = i >= 40 && i < (perfect ? 40 + full + 4 : 40 + full - 8); sim.Frame(c, 1f / 60f);
                    bool loosed = false; for (int k = 0; k < sim.noteCount; k++) { loosed = loosed || sim.notes[k].kind == Sim.NOTE_LOOSE; if (sim.notes[k].kind == Sim.NOTE_HIT) { struck = loosed || sim.looseT < 0.01f ? 1 : 2; } } sim.noteCount = 0; if (loosed && struck == 0) { struck = 3; }
                }
                Assert.That(sim.beams, Is.EqualTo(perfect ? 1 : 0)); Assert.That(struck, Is.EqualTo(perfect ? 1 : 3)); // 1 = hit in the frame it was let go, 3 = still on its way
            }
        }

        [Test]
        public void TheSwordCutsDownEnemySpirits()
        {
            Sim sim = Fight(6f); sim.foes[0] = new Foe { on = true, health = sim.foe_health, at = new V { x = 0f, y = 0f, z = -4.6f }, hurt = 9f, rest = 9f };
            int events = Play(sim, new Controls { light = true }, 0.3f).events; Assert.That(events & Sim.EV_FOEHIT, Is.Not.Zero);
            sim.foes[0].at = new V { x = 0f, y = 0f, z = sim.z + 1.4f }; sim.foes[0].rest = 9f;
            events = Play(sim, new Controls { light = true }, 0.6f).events; Assert.That(events & Sim.EV_FOEDOWN, Is.Not.Zero);
        }

        // Sends one flying enemy at the mage. She raises her shield when it starts to charge, or keeps it down.
        static (Sim sim, int events) Raid(int count, bool shield, float late)
        {
            Sim sim = Fight(6f); sim.SwapTo(true); int events = 0;
            for (int n = 0; n < count; n++)
            {
                sim.foes[0] = new Foe { on = true, hunter = true, health = 10f, at = new V { x = sim.mageX, y = sim.mageY - 3f, z = sim.mageZ + 4f }, hurt = 9f, age = 2f };
                for (int i = 0; i < 480 && sim.foes[0].on; i++) { float w = sim.foes[0].wind; sim.Frame(new Controls { block = shield && w > late && w < 1.2f }, Sim.TICK); int e = sim.TakeEvents(); events |= e; if ((e & (Sim.EV_MAGEHIT | Sim.EV_WARDHIT)) != 0) { break; } }
            }
            return (sim, events);
        }

        [Test]
        public void TheShieldStopsAttackersAndGoodTimingThrowsThemBack()
        {
            Assert.That(Raid(1, false, 0f).events & Sim.EV_MAGEHIT, Is.Not.Zero);
            var early = Raid(1, true, 0.05f); Assert.That(early.events & Sim.EV_WARDHIT, Is.Not.Zero); Assert.That(early.events & Sim.EV_MAGEHIT, Is.EqualTo(0));
            var timed = Raid(1, true, 0.76f); Assert.That(timed.events & Sim.EV_REFLECT, Is.Not.Zero); Assert.That(timed.sim.foes[0].on, Is.EqualTo(false));
        }

        [Test]
        public void ThreeHitsKnockTheMageDownAndSheGetsBackUp()
        {
            var raid = Raid(3, false, 0f); Assert.That(raid.events & Sim.EV_FALL, Is.Not.Zero); raid.sim.foes[0].on = false; float low = 99f;
            for (int i = 0; i < 900; i++) { raid.sim.Frame(new Controls(), Sim.TICK); low = System.Math.Min(low, raid.sim.mageY); }
            Assert.That(low, Is.LessThan(1.5)); Assert.That(1.6f, Is.LessThan(raid.sim.mageY)); Assert.That(raid.sim.mageHealth, Is.EqualTo(3));
        }

        [Test]
        public void PlayingTheMageLeavesTheSwordsmanStill()
        {
            Sim sim = Fight(6f); sim.SwapTo(true); float x = sim.x, z = sim.z;
            for (int i = 0; i < 120; i++) { sim.Frame(new Controls { moveY = 1f, dash = i == 30, heavy = i == 60 }, 1f / 60f); }
            Assert.That(sim.x, Is.EqualTo(x)); Assert.That(sim.z, Is.EqualTo(z)); Assert.That(sim.state, Is.EqualTo(Sim.MOVE));
        }

        // ---- Two teams ----
        // Both teams, face to face, with the computer asleep
        static (Sim us, Sim them) Duel(float distance)
        {
            var us = new Sim { duel_rules = 0f, aim_dot = 0f, partner_helps = 0f, round_wait = 0f }; var them = new Sim { duel_rules = 0f }; us.Start(); them.Start(); us.StartMatch(them); us.phase = Sim.FIGHT;
            us.x = them.x = 0f; us.z = us.prevZ = -distance * 0.5f; them.z = them.prevZ = distance * 0.5f; return (us, them);
        }

        // Steps both swordsmen by hand. Returns everything that happened to each.
        static (int us, int them) Trade(Sim us, Sim them, Controls first, System.Func<float, Controls> answer, float seconds)
        {
            int a = 0, b = 0;
            for (int i = 0; i < (int)(seconds / Sim.TICK); i++) { us.Step(i == 0 ? first : new Controls()); them.Step(answer(i * Sim.TICK)); a |= us.TakeEvents(); b |= them.TakeEvents(); }
            return (a, b);
        }

        [Test]
        public void CutsHurtTheEnemyAndGuardStopsThem()
        {
            var (us, them) = Duel(1.7f); Trade(us, them, new Controls { light = true }, t => new Controls(), 0.4f);
            Assert.That(them.health, Is.EqualTo(them.fighter_health - us.side_damage)); Assert.That(us.health, Is.EqualTo(us.fighter_health));
            var (we, they) = Duel(1.7f); Trade(we, they, new Controls(), t => new Controls { block = true }, 0.4f); var stopped = Trade(we, they, new Controls { light = true }, t => new Controls { block = true }, 0.4f);
            Assert.That(they.health, Is.EqualTo(they.fighter_health)); Assert.That(stopped.them & Sim.EV_BLOCK, Is.Not.Zero); Assert.That(they.guard, Is.LessThan(they.guard_max));
        }

        [Test]
        public void ABlockedCutBouncesOffAndLocksTheAttackerOut()
        {
            var (us, them) = Duel(1.7f); Controls guard = new Controls { block = true }; Trade(us, them, new Controls(), t => guard, 0.4f);
            float before = us.z; Trade(us, them, new Controls { light = true }, t => guard, 0.32f); Assert.That(us.state, Is.EqualTo(Sim.REBOUND)); Assert.That(us.z, Is.LessThan(before + 0.6f));
            for (int i = 0; i < (int)((us.rebound_time - 0.2f) / Sim.TICK); i++) { us.Step(new Controls { light = i % 10 == 0, block = i % 20 < 10 }); them.Step(guard); Assert.That(us.state == Sim.CUT, Is.EqualTo(false)); } // neither mashing nor tapping guard gets around it
            Trade(us, them, new Controls(), t => guard, 1f); Trade(us, them, new Controls { light = true }, t => guard, 0.05f); Assert.That(us.state, Is.EqualTo(Sim.CUT)); // and then he can swing again
        }

        [Test]
        public void AParryStaggersTheAttacker()
        {
            var (us, them) = Duel(1.7f); var after = Trade(us, them, new Controls { light = true }, t => new Controls { block = t > 0.08f }, 0.3f);
            Assert.That(after.them & Sim.EV_PARRY, Is.Not.Zero); Assert.That(us.state, Is.EqualTo(Sim.STUN)); Assert.That(them.health, Is.EqualTo(them.fighter_health));
        }

        [Test]
        public void StarsHurtTheEnemyButNeverAFriend()
        {
            var (us, them) = Duel(1.7f); us.stars[0] = new Star { on = true, to = new V { x = 0f, y = 0.1f, z = 0f }, time = 0.05f };
            for (int i = 0; i < 24; i++) { us.Frame(new Controls(), Sim.TICK); }
            Assert.That(them.health, Is.LessThan(them.fighter_health)); Assert.That(us.health, Is.EqualTo(us.fighter_health));
        }

        [Test]
        public void TheSwordFinishesAMageWhoIsDown()
        {
            var (us, them) = Duel(12f); them.downT = 3f; them.mageHealth = 0; them.mageY = 1.25f; them.mageX = 0f; them.mageZ = us.z + 1.5f;
            Trade(us, them, new Controls { light = true }, t => new Controls(), 0.4f); Assert.That(them.mageLife, Is.EqualTo(them.mage_life - us.side_damage)); Assert.That(them.mageOut, Is.EqualTo(false));
            them.mageLife = 5f; them.mageZ = us.z + 1.5f; Trade(us, them, new Controls { light = true }, t => new Controls(), 0.6f); Assert.That(them.mageOut, Is.EqualTo(true));
        }

        [Test]
        public void AKnockoutEndsTheRoundAndTheNextOneStartsFresh()
        {
            var (us, them) = Duel(1.7f); them.health = 5f; us.Frame(new Controls { light = true }, Sim.TICK); for (int i = 0; i < 60; i++) { us.Frame(new Controls(), Sim.TICK); }
            Assert.That(them.fallen, Is.EqualTo(true)); Assert.That(us.wins, Is.EqualTo(1)); Assert.That(us.phase, Is.EqualTo(Sim.OVER));
            for (int i = 0; i < 300; i++) { us.Frame(new Controls(), 1f / 60f); }
            Assert.That(them.fallen, Is.EqualTo(false)); Assert.That(them.health, Is.EqualTo(them.fighter_health)); Assert.That(us.wins, Is.EqualTo(1));
        }

        // The computer plays all four. Returns how the match went, down to the last number.
        static string Watch(uint seed)
        {
            var us = new Sim { duel_rules = 0f }; var them = new Sim { duel_rules = 0f }; us.Start(); them.Start(); us.StartMatch(them); us.autoplay = true; us.brain.Seed(seed); them.brain.Seed(seed * 7u + 1u); int frames = 0;
            while (!us.matchOver && frames < 60 * 600) { us.Frame(new Controls(), 1f / 60f); frames++; }
            return us.matchOver + " " + us.wins + "-" + them.wins + " " + frames + " " + us.x.ToString("R") + " " + them.health.ToString("R");
        }

        [Test]
        public void ComputerMatchesAlwaysFinishAndReplayExactly()
        {
            for (uint seed = 1; seed < 6; seed++) { string once = Watch(seed); Assert.That(once.StartsWith("True"), Is.EqualTo(true)); Assert.That(Watch(seed), Is.EqualTo(once)); }
        }

        [Test]
        public void TheSpiritKeyDoesNotRestartAMatch()
        {
            var (us, them) = Duel(6f); them.health = 50f; us.Frame(new Controls { foes = true }, Sim.TICK); Assert.That(them.health, Is.EqualTo(50f)); Assert.That(us.foesOn, Is.EqualTo(false));
        }

        [Test]
        public void PracticeStillHasTheSandbagAndNoEnemies()
        {
            var (us, them) = Duel(6f); us.EndMatch(); us.z = us.prevZ = -1.8f; Assert.That(us.Fighting(), Is.EqualTo(false));
            Assert.That(Play(us, new Controls { light = true }, 0.5f).events & Sim.EV_HIT, Is.Not.Zero);
        }

        [Test]
        public void MovesSurviveSavingAndLoading()
        {
            var book = MoveBook.Standard(); book.Find("cut 1").keys[1][KeyPart.TWIST] = 51.5f; string text = book.Write();
            var again = MoveBook.Standard(); Assert.That(again.Read(text), Is.EqualTo("")); Assert.That(again.Write(), Is.EqualTo(text)); Assert.That(again.Find("cut 1").keys[1][KeyPart.TWIST], Is.EqualTo(51.5f));
        }

        [Test]
        public void ABadLineInTheMovesFileIsReportedAndTheMoveStillPlays()
        {
            var book = MoveBook.Standard(); int keys = book.Find("cut 1").keys.Count;
            Assert.That(book.Read("[cut 1]\n0 1 2 oops\n"), Is.EqualTo("line 2")); Assert.That(book.Find("cut 1").keys.Count, Is.EqualTo(keys));
        }

        [Test]
        public void TheWorkshopShowsWhatTheGamePlays()
        {
            foreach (int move in new[] { Sim.CUTS, Sim.CUTS + 3, Sim.CUTS + 4 })
            {
                Sim game = Fight(6f), shown = Fight(6f); for (int i = 0; i < 90; i++) { game.Step(new Controls()); } int k = move - Sim.CUTS;
                game.Step(new Controls { light = k == 0, heavy = k == 3, thrust = k == 4 });
                for (int i = 0; i < 30; i++) { game.Step(new Controls()); }
                Assert.That(game.state, Is.EqualTo(Sim.CUT)); shown.Preview(move, game.t - Sim.TICK * 0.5f, Sim.Vec(0f, 0f, 0f), null);
                Assert.That(Sim.Len(Sim.Sub(shown.pose.hand, game.pose.hand)), Is.LessThan(0.03)); Assert.That(System.Math.Abs(shown.pose.turn - game.pose.turn), Is.LessThan(8.0));
            }
        }

        [Test]
        public void NewPosesNeverChangeTheFight()
        {
            Sim plain = Fight(1.6f), odd = Fight(1.6f); foreach (Move m in odd.moves.moves) { foreach (float[] key in m.keys) { key[KeyPart.TURN] += 90f; key[KeyPart.UP] += 0.3f; } }
            var one = Play(plain, new Controls { light = true }, 1f); var two = Play(odd, new Controls { light = true }, 1f); Assert.That(two.firstHit, Is.EqualTo(one.firstHit)); Assert.That(odd.x, Is.EqualTo(plain.x)); Assert.That(odd.z, Is.EqualTo(plain.z));
        }

        // How far a swing carries him toward where he was looking, with W held (1), nothing (0) or S (-1), metres. running = he was already running that way
        static float Carried(float push, Controls swing, float before)
        {
            Sim sim = Fight(9f); for (int i = 0; i < 60; i++) { sim.Step(new Controls { moveY = before }); }
            float from = sim.z; swing.moveY = push; sim.Step(swing); for (int i = 0; i < 90 && sim.state == Sim.CUT; i++) { sim.Step(new Controls { moveY = push }); } return sim.z - from;
        }

        [Test]
        public void EachStanceStepsItsOwnWay()
        {
            foreach (var swing in new[] { new Controls { light = true }, new Controls { heavy = true }, new Controls { thrust = true } })
            {
                Assert.That(0.15, Is.LessThan(Carried(1f, swing, 0f))); Assert.That(Carried(0f, swing, 0f), Is.EqualTo(0f));
                float back = Carried(-1f, swing, 0f); Assert.That(back, Is.LessThan(-0.15)); Assert.That(-1.3, Is.LessThan(back));
            }
        }

        [Test]
        public void SwingingOnTheRunInNeutralPlantsHimAtOnce()
        {
            Assert.That(Carried(0f, new Controls { light = true }, 1f), Is.LessThan(0.45));
        }

        [Test]
        public void NeutralFeetStayPlantedThroughAWholeCombo()
        {
            Sim sim = Fight(9f); for (int i = 0; i < 120; i++) { sim.Step(new Controls()); } V right = sim.feet[0].at, left = sim.feet[1].at;
            for (int i = 0; i < 160; i++) { sim.Step(new Controls { light = i % 20 == 0 && i < 100 }); Assert.That(Sim.Len(Sim.Sub(sim.feet[0].at, right)) + Sim.Len(Sim.Sub(sim.feet[1].at, left)), Is.LessThan(0.001)); }
        }

        [Test]
        public void EveryStanceStillHits()
        {
            foreach (float push in new[] { 1f, 0f, -1f }) { Assert.That(Play(Fight(1.8f), new Controls { light = true, moveY = push }, 0.5f).events & Sim.EV_HIT, Is.Not.Zero); }
        }

        [Test]
        public void RunningAwayHeSpinsAndCutsBehindHim()
        {
            // He runs from the bag toward the camera with S held, and swings. The cut faces the bag, and he keeps backing away.
            Sim sim = Fight(1.0f); int i = 0; for (; i < 60 && sim.z > -1.6f; i++) { sim.Step(new Controls { moveY = -1f }); } float from = sim.z; int hits = 0;
            sim.Step(new Controls { moveY = -1f, light = true }); for (i = 0; i < 60 && sim.state == Sim.CUT; i++) { hits |= sim.TakeEvents() & Sim.EV_HIT; if (sim.t >= sim.Windup(sim.cut)) { Assert.That(System.Math.Abs(Sim.Wrap(sim.yaw - sim.camYaw)), Is.LessThan(20.0)); } sim.Step(new Controls { moveY = -1f }); }
            Assert.That(sim.z, Is.LessThan(from - 0.2f)); Assert.That(hits, Is.Not.Zero);
        }

        // ---- Spear ----
        static Sim Spear(Sim sim) { sim.Step(new Controls { weapon = Sim.SPEAR }); for (int i = 0; i < 24; i++) { sim.Step(new Controls()); } sim.TakeEvents(); sim.noteCount = 0; return sim; }

        [Test]
        public void SpearJabsTwiceThenReachesFurther()
        {
            Sim sim = Spear(Fight(2.0f)); int hits = 0, big = 0; var tips = new float[3];
            for (int i = 0; i < 150; i++)
            {
                sim.Frame(new Controls { light = i % 24 == 0 && i < 72 }, Sim.TICK); int e = sim.TakeEvents(); if ((e & Sim.EV_HIT) != 0) { hits++; } if ((e & Sim.EV_BIGHIT) != 0) { big++; } int n = sim.cut - Sim.STRIKE1;
                if (sim.state == Sim.CUT && n >= 0 && n < 3) { V tip = Sim.Sub(sim.bones[Sim.B_BLADE].b, Sim.Vec(sim.x, 0f, sim.z)); tips[n] = System.Math.Max(tips[n], tip.z); }
            }
            Assert.That(hits, Is.EqualTo(2)); Assert.That(big, Is.EqualTo(1)); Assert.That(tips[0] + 0.35f, Is.LessThan(tips[2])); Assert.That(tips[1] + 0.35f, Is.LessThan(tips[2]));
        }

        [Test]
        public void SweepGoesThroughAGuardButNotUnderAJump()
        {
            var (us, them) = Duel(1.9f); Spear(us); Controls guard = new Controls { block = true }; Trade(us, them, new Controls(), t => guard, 0.4f); float health = them.health, near = them.z - us.z;
            Trade(us, them, new Controls { heavy = true }, t => guard, 0.7f); Assert.That(them.health, Is.LessThan(health - 5f)); Assert.That(them.state, Is.EqualTo(Sim.STUN)); Assert.That(them.tripped, Is.EqualTo(true)); Assert.That(near, Is.LessThan(them.z - us.z - 0.5f));
            var (we, they) = Duel(1.9f); Spear(we); health = they.health; Trade(we, they, new Controls { heavy = true }, t => new Controls { jump = t > 0.12f && t < 0.14f, jumpHeld = true }, 0.6f); Assert.That(they.health, Is.EqualTo(health));
        }

        [Test]
        public void SpinningTheSpearBlocks()
        {
            var (us, them) = Duel(1.7f); Spear(us); Trade(them, us, new Controls(), t => new Controls { block = true }, 0.4f); float health = us.health; Assert.That(us.spinning, Is.EqualTo(1f).Within(0.05));
            var got = Trade(them, us, new Controls { light = true }, t => new Controls { block = true }, 0.4f); Assert.That(got.them & Sim.EV_BLOCK, Is.Not.Zero); Assert.That(us.health, Is.EqualTo(health));
        }

        [Test]
        public void AThrownSpearStrikesAtOnceAndComesBack()
        {
            Sim sim = Spear(Fight(9f)); int pierced = 0, back = 0; float left = -1f, home = -1f; bool swung = false;
            for (int i = 0; i < 480; i++)
            {
                sim.Step(new Controls { thrust = i == 10, light = i % 30 == 0 && i > 60 && i < 260 }); float t = i * Sim.TICK; for (int k = 0; k < sim.noteCount; k++) { if (sim.notes[k].kind == Sim.NOTE_PIERCE) { pierced++; left = t; } if (sim.notes[k].kind == Sim.NOTE_RETURN) { back++; home = t; } } sim.noteCount = 0;
                if (sim.spearAway > 0.2f && sim.state == Sim.CUT && sim.cut != Sim.THRUST) { swung = true; }
            }
            Assert.That(pierced, Is.EqualTo(1)); Assert.That(back, Is.EqualTo(1)); Assert.That(swung, Is.EqualTo(false)); Assert.That(left, Is.EqualTo(10 * Sim.TICK + sim.throw_windup + 0.04f).Within(0.03)); Assert.That(home - left, Is.EqualTo(sim.spear_back).Within(0.1)); Assert.That(sim.SpearHere(), Is.EqualTo(1f));
        }

        [Test]
        public void HoldingTheThrowAimsAndWaits()
        {
            Sim sim = Spear(Fight(9f)); for (int i = 0; i < 90; i++) { sim.Frame(new Controls { thrust = i == 0, thrustHeld = true }, 1f / 60f); } Assert.That(sim.cocking, Is.EqualTo(true)); Assert.That(sim.beams, Is.EqualTo(0)); Assert.That(1f - sim.aimIn, Is.LessThan(0.05));
            for (int i = 0; i < 12; i++) { sim.Frame(new Controls(), 1f / 60f); } Assert.That(sim.beams, Is.EqualTo(1)); Assert.That(sim.SpearHere(), Is.EqualTo(0f));
        }

        // ---- Training against the other swordsman ----
        // Plays one kind of partner. Returns how often he swung, guarded and dashed, how often he hit us, and how often he went down.
        static (int swings, int guards, int dashes, int hits, int downs, Sim us, Sim him) Spar(int kind, float seconds, System.Func<int, Sim, Sim, Controls> play)
        {
            var us = new Sim { duel_rules = 0f }; var him = new Sim { duel_rules = 0f }; us.Start(); him.Start(); us.StartTraining(him, kind); int swings = 0, guards = 0, dashes = 0, hits = 0, downs = 0, was = 0; bool guarding = false, down = false; float health = us.health;
            for (int i = 0; i < (int)(seconds * 60f); i++)
            {
                us.camYaw = Sim.Deg(System.MathF.Atan2(him.x - us.x, him.z - us.z)); us.Frame(play(i, us, him), 1f / 60f); us.TakeEvents(); him.TakeEvents(); us.noteCount = him.noteCount = 0;
                if (him.state == Sim.CUT && was != Sim.CUT) { swings++; } if (him.state == Sim.DASH && was != Sim.DASH) { dashes++; } if (him.blocking && !guarding) { guards++; } if (him.fallen && !down) { downs++; } if (us.health < health - 1f) { hits++; }
                was = him.state; guarding = him.blocking; down = him.fallen; health = us.health;
            }
            return (swings, guards, dashes, hits, downs, us, him);
        }

        [Test]
        public void ThePartnerWhoStandsStillOnlyTakesIt()
        {
            var got = Spar(Sim.STANDS, 25f, (i, us, him) => new Controls { moveY = 1f, light = i % 8 == 0 }); Assert.That(got.swings, Is.EqualTo(0)); Assert.That(got.hits, Is.EqualTo(0)); Assert.That(got.downs, Is.Not.Zero); Assert.That(got.us.Fighting(), Is.EqualTo(true));
            var rested = Spar(Sim.STANDS, 6f, (i, us, him) => new Controls { moveY = i < 60 ? 1f : i < 90 ? -1f : 0f, light = i == 40 }); Assert.That(rested.him.health, Is.EqualTo(rested.him.fighter_health)); // left alone, he heals
        }

        [Test]
        public void ThePartnerWhoGuardsStopsCuts()
        {
            var got = Spar(Sim.GUARDS, 3f, (i, us, him) => new Controls { moveY = i < 40 ? 1f : 0f, light = i == 45 }); Assert.That(got.guards, Is.Not.Zero); Assert.That(got.swings, Is.EqualTo(0)); Assert.That(got.him.health, Is.EqualTo(got.him.fighter_health));
        }

        [Test]
        public void ThePartnerWhoSwingsKeepsABeat()
        {
            var got = Spar(Sim.SWINGS, 16f, (i, us, him) => new Controls { block = true }); Assert.That(System.Math.Abs(got.swings - 9), Is.LessThan(2.5)); Assert.That(got.downs, Is.EqualTo(0));
        }

        [Test]
        public void ThePartnerWhoPunishesComesInBehindAMiss()
        {
            var got = Spar(Sim.PUNISHES, 20f, (i, us, him) => new Controls { heavy = i % 120 == 60 }); Assert.That(got.dashes, Is.Not.Zero); Assert.That(got.hits, Is.Not.Zero);
            var calm = Spar(Sim.PUNISHES, 10f, (i, us, him) => new Controls()); Assert.That(calm.hits, Is.EqualTo(0)); // no swing, no answer
        }

        [Test]
        public void TrainingEndsInAMatchWithBothMages()
        {
            var us = new Sim { duel_rules = 0f }; var him = new Sim { duel_rules = 0f }; us.Start(); him.Start(); us.StartTraining(him, Sim.FIGHTS); Assert.That(him.mageOut, Is.EqualTo(true)); us.StartMatch(him); Assert.That(us.training, Is.EqualTo(0)); Assert.That(him.mageOut, Is.EqualTo(false)); Assert.That(us.phase, Is.EqualTo(Sim.READY));
            us.StartTraining(him, Sim.STANDS); us.EndMatch(); Assert.That(us.Fighting(), Is.EqualTo(false)); Assert.That(us.training, Is.EqualTo(0));
        }

        [Test]
        public void TuningFileAppliesAndReportsTypos()
        {
            var sim = new Sim { duel_rules = 0f };
            string unknown = FeelFile.Apply(sim, "run_speed = 9.5  # faster\nrun_sped = 3\n");
            Assert.That(sim.run_speed, Is.EqualTo(9.5f));
            Assert.That(unknown.Trim(), Is.EqualTo("run_sped"));
        }
    }
}
