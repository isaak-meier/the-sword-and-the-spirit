using NUnit.Framework;
using SwordAndSpirit.Core;

namespace SwordAndSpirit.Tests
{
    /// <summary>The mage's cards, her mana, the spirit tree, her minions and the mark she jumps to.</summary>
    public class MageTests
    {
        static (Sim us, Sim him) Pair()
        {
            var us = new Sim { partner_helps = 0f, round_wait = 0f }; var him = new Sim(); us.Start(); him.Start(); us.StartTraining(him, Sim.STANDS); us.SwapTo(true); us.mana = 100f; us.dive_reach = 0f; him.mageOut = true; us.x = us.prevX = 9f; return (us, him);
        }
        static void Go(Sim us, Sim him, Controls c, int frames = 1) { for (int i = 0; i < frames; i++) { us.Frame(c, 1f / 60f); us.noteCount = him.noteCount = 0; } }

        // Looks at a spot on the floor
        static void Aim(Sim us, float x, float z)
        {
            float dx = x - us.mageX, dz = z - us.mageZ; us.mageYaw = (float)(System.Math.Atan2(dx, dz) * 57.29578); us.magePitch = (float)(System.Math.Atan2(us.mageY, System.Math.Sqrt(dx * dx + dz * dz)) * 57.29578);
        }
        // Puts one spell in her hand
        static void Hold(Sim us, int kind) { us.spell = Sim.PageOf(kind); us.picked[us.spell] = System.Array.IndexOf(Sim.Pages[us.spell], kind); }
        static void Cast(Sim us, Sim him, int kind, float x, float z) { Go(us, him, new Controls()); Hold(us, kind); Aim(us, x, z); Go(us, him, new Controls()); Hold(us, kind); Go(us, him, new Controls { light = true }); }
        static int Count(Sim him, int kind) { int n = 0; foreach (Foe f in him.foes) { if (f.on && f.kind == kind) { n++; } } return n; }

        [Test]
        public void AnySpellIsAtMostAFewKeysAway()
        {
            var (us, him) = Pair(); Go(us, him, new Controls()); Assert.That(us.Card(), Is.EqualTo(Sim.STAR));
            foreach (var (key, kind) in new[] { (1, Sim.LANCE), (1, Sim.COMET), (1, Sim.STAR), (2, Sim.PILLAR), (2, Sim.WALL), (3, Sim.SWORDMAN), (3, Sim.BOWMAN), (2, Sim.WALL), (1, Sim.STAR) }) { Go(us, him, new Controls { card = key }); Go(us, him, new Controls()); Assert.That(us.Card(), Is.EqualTo(kind)); }
            var seen = new System.Collections.Generic.HashSet<int>(); int all = Sim.KINDS - 2; for (int i = 0; i < all; i++) { seen.Add(us.Card()); Go(us, him, new Controls { cardStep = 1 }); } Assert.That(seen.Count, Is.EqualTo(all)); Assert.That(us.Card(), Is.EqualTo(Sim.STAR)); Go(us, him, new Controls { cardStep = -1 }); Assert.That(us.Card(), Is.EqualTo(Sim.BIRD));
        }

        [Test]
        public void TheSameSpellGoesOnAsLongAsTheManaLasts()
        {
            var (us, him) = Pair(); us.mana_trickle = 0f; Aim(us, -9f, 0f); int cast = 0; for (int i = 0; i < 1200; i++) { float had = us.mana; Go(us, him, new Controls { light = i % 5 == 0 }); if (us.mana < had) { cast++; } } Assert.That(cast, Is.EqualTo((int)(100f / us.star_mana))); Assert.That(us.Card(), Is.EqualTo(Sim.STAR));
        }

        [Test]
        public void NothingIsCastWithoutMana() { var (us, him) = Pair(); us.mana = 5f; us.mana_trickle = 0f; Cast(us, him, Sim.COMET, 0f, 0f); Assert.That(us.dryT, Is.LessThan(0.2)); Assert.That(us.Card(), Is.EqualTo(Sim.COMET)); }

        [Test]
        public void APillarIsAsTallAsSheLooksUp()
        {
            foreach (float up in new[] { -30f, 0f, 45f })
            {
                var (us, him) = Pair(); Go(us, him, new Controls()); Hold(us, Sim.PILLAR); Aim(us, 3f, 3f); Go(us, him, new Controls()); Hold(us, Sim.PILLAR); float pitch = us.magePitch; Go(us, him, new Controls { light = true, lightHeld = true }); Go(us, him, new Controls { lightHeld = true, lookY = up / 30f }, 30); Assert.That(us.magePitch, Is.EqualTo(pitch).Within(0.01));
                Go(us, him, new Controls(), 60); float top = 0f; for (int i = 0; i < Sim.COLUMN; i++) { top = System.Math.Max(top, us.StoneTop(i)); } Assert.That(top, Is.EqualTo(System.Math.Max(0.8f, Sim.STONE_H + up * us.pillar_sens)).Within(0.1));
            }
        }

        [Test]
        public void AWallIsAsLongAsSheDrawsIt()
        {
            foreach (float far in new[] { 4f, 16f })
            {
                var (us, him) = Pair(); us.mageZ = 0f; Go(us, him, new Controls()); Hold(us, Sim.WALL); Aim(us, -far / 2f, 8f); Go(us, him, new Controls()); Hold(us, Sim.WALL); Go(us, him, new Controls { light = true, lightHeld = true }); Aim(us, far / 2f, 8f); Go(us, him, new Controls { lightHeld = true }, 2); int want = us.WallStones(); Go(us, him, new Controls(), 60);
                int n = 0; for (int i = 0; i < Sim.COLUMN; i++) { if (us.StoneTop(i) > 1f) { n++; } } Assert.That(n, Is.EqualTo(want)); Assert.That(System.Math.Abs(n - (1 + far / Sim.WALL_STEP)), Is.LessThan(1.1)); Assert.That(us.mana, Is.EqualTo(100 - n * us.wall_mana).Within(3));
            }
        }

        [Test]
        public void AQuakeTripsWhoeverStands() { var (us, him) = Pair(); Cast(us, him, Sim.QUAKE, him.x, him.z); bool down = false; for (int i = 0; i < 90; i++) { Go(us, him, new Controls()); down |= him.state == Sim.STUN; } Assert.That(down, Is.EqualTo(true)); }

        [Test]
        public void TheBoulderGoesWhereSheLooks()
        {
            var (us, him) = Pair(); Cast(us, him, Sim.BOULDER, -8f, 0f); Go(us, him, new Controls(), 40); Assert.That(us.boulder.on, Is.EqualTo(true)); float health = him.health; Aim(us, him.x, him.z); bool hit = false; for (int i = 0; i < 160; i++) { Aim(us, him.x, him.z); Go(us, him, new Controls()); hit |= him.health < health - 1f; } Assert.That(hit, Is.EqualTo(true));
            Go(us, him, new Controls(), 400); Assert.That(us.boulder.on, Is.EqualTo(false));
        }

        [Test]
        public void CometAndLanceHurt() { foreach (int kind in new[] { Sim.LANCE, Sim.COMET }) { var (us, him) = Pair(); him.training = 0; Cast(us, him, kind, him.x, him.z); float least = 999f; for (int i = 0; i < 130; i++) { Go(us, him, new Controls()); least = System.Math.Min(least, him.health); } Assert.That(least, Is.LessThan(him.fighter_health - 12f)); } }

        [Test]
        public void EveryKindOfMinionReachesTheSwordsman()
        {
            foreach (int kind in new[] { Sim.SWORDMAN, Sim.BOWMAN, Sim.BIRD })
            {
                var (us, him) = Pair(); Cast(us, him, kind, 5f, -4f); Go(us, him, new Controls(), 30); Assert.That(Count(him, kind - Sim.SWORDMAN + 1), Is.EqualTo(1)); float least = 999f; for (int i = 0; i < 900; i++) { Go(us, him, new Controls()); least = System.Math.Min(least, him.health); } Assert.That(least, Is.LessThan(him.fighter_health - 4f));
            }
        }

        [Test]
        public void AsManyMinionsAsShePaysFor() { var (us, him) = Pair(); for (int i = 0; i < 6; i++) { Cast(us, him, Sim.SWORDMAN, 6f, -6f + i); Go(us, him, new Controls(), 30); } Assert.That(Count(him, 1), Is.EqualTo(6)); Assert.That(us.mana, Is.LessThan(12)); }

        [Test]
        public void MinionsHoldThePlaceSheShows()
        {
            var (us, him) = Pair(); Cast(us, him, Sim.SWORDMAN, 0f, -4f); Go(us, him, new Controls(), 30); Aim(us, -15f, 0f); Go(us, him, new Controls()); Go(us, him, new Controls { heavy = true }); Assert.That(us.minionOrder, Is.EqualTo(Sim.RALLY)); Go(us, him, new Controls(), 500);
            foreach (Foe f in him.foes) { if (f.on) { Assert.That(System.Math.Abs(f.at.x - us.rallyX) + System.Math.Abs(f.at.z - us.rallyZ), Is.LessThan(4)); } } Aim(us, him.x, him.z); us.magePitch -= 2f; Go(us, him, new Controls { heavy = true }); Assert.That(us.minionOrder, Is.EqualTo(Sim.AT_SWORDSMAN));
        }

        // Flies to the nearest portal and plays the dots, clicking this many seconds late. Returns the mana she comes out with
        static float Dive(Sim us, Sim him, float late, bool blind = false)
        {
            us.dive_reach = 3f; us.mana = 0f; us.mana_trickle = 0f; int next = -1; for (int i = 0; i < 1200 && us.dive == Sim.OUTSIDE; i++) { int gate = us.NearestPortal(out float _); if (gate >= 0) { V at = us.tree.At(gate); us.mageX = at.x; us.mageZ = at.z; } Go(us, him, new Controls()); }
            Assert.That(us.dive, Is.EqualTo(Sim.GOING_IN)); Assert.That(us.MageHere(), Is.EqualTo(false));
            for (int i = 0; i < 1200 && us.dive != Sim.OUTSIDE; i++) { var c = new Controls(); if (us.dive == Sim.PLAYING && us.dotNext < us.dotCount && !blind) { Dot d = us.dots[us.dotNext]; us.diveX = d.x; us.diveY = d.y; if (next != us.dotNext && us.diveT >= d.when + late) { next = us.dotNext; c.light = true; } } Go(us, him, c); }
            Assert.That(us.dive, Is.EqualTo(Sim.OUTSIDE)); return us.mana;
        }

        [Test]
        public void TheDotsInTheTreeGiveMana()
        {
            var (us, him) = Pair(); float good = Dive(us, him, 0f); Assert.That(us.dotCount, Is.EqualTo(3)); Assert.That(good, Is.EqualTo(us.dive_mana * 3f * 1.2f).Within(0.01f)); Assert.That(us.dots[0].grade, Is.EqualTo(Sim.PERFECT));
            (us, him) = Pair(); float late = Dive(us, him, 0.08f); Assert.That(late < good && late > good * 0.5f, Is.EqualTo(true)); (us, him) = Pair(); Assert.That(Dive(us, him, 0f, true), Is.EqualTo(us.dive_least).Within(0.01f));
        }

        [Test]
        public void ABranchGrowsEveryTimeAndPortalsGetMore()
        {
            var (us, him) = Pair(); var tree = us.tree; Assert.That(ReferenceEquals(tree, him.tree), Is.EqualTo(true)); Assert.That(tree.branches, Is.EqualTo(0)); Assert.That(tree.portals[0].who, Is.EqualTo(3)); float before = 0f;
            for (int turn = 1; turn <= 24; turn++)
            {
                float got = Dive(us, him, 0f); us.mana = 0f; us.dive_reach = 0f; Assert.That(tree.branches, Is.EqualTo(turn)); int shared = 0; var where = new System.Collections.Generic.HashSet<int>(); foreach (Portal p in tree.portals) { if (p.on && p.who == 0) { shared++; where.Add(p.bud); } }
                Assert.That(shared, Is.EqualTo(turn <= 3 ? 1 : turn <= 7 ? 2 : 3)); Assert.That(where.Count, Is.EqualTo(shared)); if (turn <= Grove.LIMBS) { Assert.That(where.Contains(Grove.Tip(turn - 1)), Is.EqualTo(true)); } Assert.That(us.dotCount, Is.EqualTo(turn <= 4 ? 3 : turn <= 8 ? 4 : 5)); Assert.That(got >= before, Is.EqualTo(true)); before = System.Math.Min(got, 80f);
            }
            Assert.That(tree.portals[0].on && tree.portals[0].who == 2, Is.EqualTo(true)); // the other mage has not used hers yet
        }

        [Test]
        public void OnlyOneMageFitsThroughASharedPortal()
        {
            var (us, him) = Pair(); him.mageOut = false; Dive(us, him, 0f); for (int i = 0; i < 400; i++) { us.dive_reach = 0f; Go(us, him, new Controls()); } int gate = us.NearestPortal(out float _); Assert.That(gate >= 0, Is.EqualTo(true)); us.tree.Enter(gate, 0); Assert.That(us.NearestPortal(out float _), Is.EqualTo(-1)); us.tree.Leave(true, false); Go(us, him, new Controls()); Go(us, him, new Controls());
            int open = 0; foreach (Portal p in us.tree.portals) { if (p.on && p.who == 0) { open++; } } Assert.That(open, Is.EqualTo(1)); // the round ended while she was in there: another one opens
        }

        [Test]
        public void NobodyCanHurtHerInThere()
        {
            var (us, him) = Pair(); us.dive_reach = 3f; us.mana = 0f; for (int i = 0; i < 1200 && us.dive != Sim.PLAYING; i++) { V at = us.tree.At(0); us.mageX = at.x; us.mageZ = at.z; Go(us, him, new Controls()); } int before = us.mageHealth; typeof(Sim).GetMethod("MageStruck", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(us, new object[] { Sim.Vec(0f, 0f, 1f) }); Assert.That(us.mageHealth, Is.EqualTo(before));
        }

        [Test]
        public void TheMarkBringsHerBackAndATrapBringsHerDown()
        {
            foreach (bool trap in new[] { false, true })
            {
                var (us, him) = Pair(); us.mageX = 5f; Go(us, him, new Controls { thrust = true }); Assert.That(us.markOn, Is.EqualTo(true)); us.mageX = -12f; Go(us, him, new Controls(), 5); if (trap) { him.LayTrap(); Assert.That(us.trapped, Is.EqualTo(true)); }
                Go(us, him, new Controls { thrust = true }); Assert.That(us.mageX, Is.EqualTo(5f).Within(0.2)); Assert.That(us.downT > 0f, Is.EqualTo(trap)); Assert.That(us.markSeen, Is.EqualTo(!trap));
            }
        }

        // Both mages with everything, and nothing breaks
        [Test]
        public void MatchesWithMagicComeToAnEnd()
        {
            for (uint seed = 1; seed <= 4; seed++)
            {
                var us = new Sim { autoplay = true }; var him = new Sim(); us.Start(); him.Start(); us.StartMatch(him); us.brain.Seed(seed); him.brain.Seed(seed + 50u); int most = 0; int i = 0; for (; i < 60 * 400 && !us.matchOver; i++) { us.Frame(new Controls(), 1f / 60f); us.noteCount = him.noteCount = 0; most = System.Math.Max(most, us.tree.open); Assert.That(float.IsNaN(us.mageX + him.mageX + us.x + him.x), Is.EqualTo(false)); }
                Assert.That(us.matchOver, Is.EqualTo(true)); Assert.That(most > 4, Is.EqualTo(true));
            }
        }

        // ---- The chain ----
        static void Add(Sim us, Sim him, int page, int card) { Go(us, him, new Controls { chainPage = page }); Go(us, him, new Controls { chainCard = card }); }

        [Test]
        public void AChainIsCastInTheOrderItWasMade()
        {
            var (us, him) = Pair(); us.mana_max = us.mana = 400f; Aim(us, -9f, 0f); Add(us, him, 1, 2); Add(us, him, 3, 1); Add(us, him, 1, 1); Assert.That(us.chainCount, Is.EqualTo(3)); Assert.That(us.mana, Is.EqualTo(400f)); // nothing is paid yet
            var cast = new System.Collections.Generic.List<int>(); int before = us.chainCast; for (int i = 0; i < 90; i++) { Go(us, him, new Controls { light = i % 6 == 0 }); if (us.chainCast > before) { before = us.chainCast; cast.Add(us.castKind); } }
            Assert.That(string.Join(" ", cast), Is.EqualTo(Sim.LANCE + " " + Sim.SWORDMAN + " " + Sim.STAR)); Assert.That(us.chainCount, Is.EqualTo(0));
        }

        [Test]
        public void HoldingTheButtonEmptiesTheChainAndThenStops()
        {
            var (us, him) = Pair(); us.mana_max = us.mana = 400f; us.mana_trickle = 0f; Aim(us, -9f, 0f); for (int i = 0; i < 5; i++) { Add(us, him, 1, 1); } int frames = 0; Go(us, him, new Controls { light = true, lightHeld = true }); while (us.chainCount > 0 && frames < 200) { frames++; Go(us, him, new Controls { lightHeld = true }); }
            Assert.That(frames, Is.LessThan(60)); Assert.That(frames, Is.GreaterThan(20)); float left = us.mana; Go(us, him, new Controls { lightHeld = true }, 60); Assert.That(us.mana, Is.EqualTo(left)); Assert.That(us.chainCast, Is.EqualTo(5));
        }

        [Test]
        public void AChainStopsWhereTheManaDoes()
        {
            var (us, him) = Pair(); us.mana_trickle = 0f; us.mana = us.star_mana + us.lance_mana + 1f; Aim(us, -9f, 0f); Add(us, him, 1, 1); Add(us, him, 1, 2); Add(us, him, 1, 3); Go(us, him, new Controls { light = true, lightHeld = true }); Go(us, him, new Controls { lightHeld = true }, 60);
            Assert.That(us.chainCount, Is.EqualTo(1)); Assert.That(us.Card(), Is.EqualTo(Sim.COMET)); us.mana = 100f; Go(us, him, new Controls()); Go(us, him, new Controls { light = true }); Assert.That(us.chainCount, Is.EqualTo(0)); // it waits for her
        }

        [Test]
        public void ATowerInAChainCanStillBeShapedWithItsOwnClick()
        {
            var (us, him) = Pair(); us.mana = 100f; Aim(us, -9f, 0f); Add(us, him, 2, 1); Add(us, him, 1, 1); Go(us, him, new Controls { light = true, lightHeld = true }); Assert.That(us.holding, Is.True); Go(us, him, new Controls { lightHeld = true, chainPage = 1 }); Go(us, him, new Controls { lightHeld = true, chainCard = 1 }); // she can go on choosing meanwhile, one hand on each
            Assert.That(us.chainCount, Is.GreaterThan(2)); Go(us, him, new Controls()); Assert.That(us.castKind, Is.EqualTo(Sim.PILLAR));
        }

        [Test]
        public void CardsCanBeTakenOffAgainAndTheChainHasAnEnd()
        {
            var (us, him) = Pair(); for (int i = 0; i < 20; i++) { Add(us, him, 1, 1); } Assert.That(us.chainCount, Is.EqualTo(us.ChainMost())); Go(us, him, new Controls { unchain = true }); Assert.That(us.chainCount, Is.EqualTo(us.ChainMost() - 1));
            Go(us, him, new Controls { unchainHeld = true }, 40); Assert.That(us.chainCount, Is.EqualTo(0)); Go(us, him, new Controls { card = 2 }); Go(us, him, new Controls { chain = true }); Assert.That(us.chainCount, Is.EqualTo(1)); Assert.That(us.waiting[0], Is.EqualTo(us.Chosen()));
        }

        // ---- Quicksand and the air shield ----
        static float Walked(Sim us, Sim him, Controls his, int steps) { float x = him.x, z = him.z; for (int i = 0; i < steps; i++) { us.StepMage(new Controls(), Sim.TICK); him.Step(his); us.noteCount = him.noteCount = 0; } return (float)System.Math.Sqrt((him.x - x) * (him.x - x) + (him.z - z) * (him.z - z)); }

        [Test]
        public void QuicksandSlowsWhoeverWadesIn()
        {
            var (us, him) = Pair(); him.x = him.prevX = 0f; him.z = him.prevZ = 0f; var run = new Controls { moveY = 1f }; float free = Walked(us, him, run, 60); him.x = him.prevX = 0f; him.z = him.prevZ = 0f; us.sand_radius = 20f; us.mana = 100f; Assert.That(us.Command(Sim.SAND, 0f, 0f, 0f), Is.True); Walked(us, him, new Controls(), 120);
            Assert.That(him.grabbed, Is.True); him.x = him.prevX = 0f; him.z = him.prevZ = 0f; Assert.That(Walked(us, him, run, 60), Is.LessThan(free * 0.45f)); Assert.That(us.mired, Is.EqualTo(0f)); // it does nothing to her own
        }

        [Test]
        public void ADashPullsHisLegsOutForAMoment()
        {
            var (us, him) = Pair(); him.x = him.prevX = 0f; him.z = him.prevZ = 0f; us.sand_radius = 20f; us.mana = 100f; us.Command(Sim.SAND, 0f, 0f, 0f); Walked(us, him, new Controls(), 120); Assert.That(him.grabbed, Is.True); him.Step(new Controls { dash = true, moveY = 1f }); Assert.That(him.grabbed, Is.False);
            Walked(us, him, new Controls(), 30); Assert.That(him.grabbed, Is.False); Walked(us, him, new Controls(), 200); Assert.That(him.grabbed, Is.True);
        }

        // A shield in the middle, facing him or not. His swordsman stands at z = 5, ours in the shield
        static (Sim us, Sim him) Shield(bool facing)
        {
            var (us, him) = Pair(); us.x = us.prevX = 0f; us.z = us.prevZ = 0f; him.x = him.prevX = 0f; him.z = him.prevZ = 5f; him.yaw = 180f; us.mana = 100f; us.Command(Sim.GALE, 0f, 0f, facing ? 0f : 180f); for (int i = 0; i < 90; i++) { us.StepMage(new Controls(), Sim.TICK); us.noteCount = 0; } Assert.That(us.gales[0].on, Is.True); return (us, him);
        }

        [Test]
        public void TheWindStopsArrowsFromTheFrontButNotFromBehind()
        {
            foreach (bool facing in new[] { true, false })
            {
                var (us, him) = Shield(facing); float health = us.health; him.Fly(Sim.Vec(0f, 1.2f, 5f), Sim.Vec(0f, 0.5f, -40f), 1f, 20f, false, false, 5f); for (int i = 0; i < 60; i++) { him.StepMage(new Controls(), Sim.TICK); us.Step(new Controls()); him.noteCount = us.noteCount = 0; }
                Assert.That(us.health < health, Is.EqualTo(!facing)); Assert.That(us.gales[0].left < us.gale_health, Is.EqualTo(facing));
            }
        }

        [Test]
        public void NobodyWalksInThroughTheFrontAndTheShieldStaysWhereItIs()
        {
            foreach (bool facing in new[] { true, false }) { var (us, him) = Shield(facing); us.x = us.prevX = 9f; him.camYaw = 180f; for (int i = 0; i < 150; i++) { him.Step(new Controls { moveY = 1f }); us.StepMage(new Controls(), Sim.TICK); us.noteCount = him.noteCount = 0; } Assert.That(him.z > 2f, Is.EqualTo(facing)); Assert.That(us.gales[0].at.x, Is.EqualTo(0f)); }
        }

        [Test]
        public void ASwordBouncesOffTheWindAndEnoughOfThatBreaksIt()
        {
            var (us, him) = Shield(true); him.z = him.prevZ = 3.2f; float health = us.health; him.Step(new Controls { light = true }); bool bounced = false; for (int i = 0; i < 60; i++) { him.Step(new Controls()); bounced |= him.state == Sim.REBOUND; } Assert.That(bounced, Is.True); Assert.That(us.health, Is.EqualTo(health)); Assert.That(us.gales[0].left, Is.LessThan(us.gale_health));
            us.gales[0].left = 5f; for (int i = 0; i < 120 && him.state != Sim.MOVE; i++) { him.Step(new Controls()); } him.z = him.prevZ = 3.2f; him.Step(new Controls { light = true }); for (int i = 0; i < 60; i++) { him.Step(new Controls()); } Assert.That(us.gales[0].on, Is.False);
        }
    }
}
