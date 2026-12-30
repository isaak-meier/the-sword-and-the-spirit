using NUnit.Framework;
using SwordAndSpirit.Core;

namespace SwordAndSpirit.Tests
{
    /// <summary>The mage's cards, her mana, the spirit tree, her minions and the mark she jumps to.</summary>
    public class MageTests
    {
        static (Sim us, Sim him) Pair(int cards = Sim.LINED)
        {
            var us = new Sim { card_system = cards, partner_helps = 0f, round_wait = 0f }; var him = new Sim { card_system = cards }; us.Start(); him.Start(); us.StartTraining(him, Sim.STANDS); us.SwapTo(true); us.mana = 100f; us.tree_reach = 0f; him.mageOut = true; us.x = us.prevX = 9f; return (us, him);
        }
        static void Go(Sim us, Sim him, Controls c, int frames = 1) { for (int i = 0; i < frames; i++) { us.Frame(c, 1f / 60f); us.noteCount = him.noteCount = 0; } }

        // Looks at a spot on the floor
        static void Aim(Sim us, float x, float z)
        {
            float dx = x - us.mageX, dz = z - us.mageZ; us.mageYaw = (float)(System.Math.Atan2(dx, dz) * 57.29578); us.magePitch = (float)(System.Math.Atan2(us.mageY, System.Math.Sqrt(dx * dx + dz * dz)) * 57.29578);
        }
        // Fills her hand with one card, whatever system
        static void Hold(Sim us, int kind) { us.card_queue = 1f; us.hand[0] = kind; us.handCount = 1; us.handNext = 0; }
        static void Cast(Sim us, Sim him, int kind, float x, float z) { Go(us, him, new Controls()); Hold(us, kind); Aim(us, x, z); Go(us, him, new Controls()); Hold(us, kind); Go(us, him, new Controls { light = true }); }
        static int Count(Sim him, int kind) { int n = 0; foreach (Foe f in him.foes) { if (f.on && f.kind == kind) { n++; } } return n; }

        [Test]
        public void AHandIsPickedFirstAndThenCastInThatOrder()
        {
            var (us, him) = Pair(); us.card_queue = 3f; Go(us, him, new Controls()); foreach (int key in new[] { 1, 2, 3, 1, 1 }) { Go(us, him, new Controls { card = key }); } Assert.That(us.Card(), Is.EqualTo(Sim.NO_CARD)); // two and a half cards
            Go(us, him, new Controls { card = 1 }); Assert.That(us.handCount, Is.EqualTo(3)); int[] want = { Sim.LANCE, Sim.SWORDMAN, Sim.STAR }; Aim(us, 3f, 0f);
            foreach (int kind in want) { Assert.That(us.Card(), Is.EqualTo(kind)); Go(us, him, new Controls { card = 2 }); Assert.That(us.handCount, Is.EqualTo(3)); Go(us, him, new Controls { light = true }); Go(us, him, new Controls(), 40); }
            Assert.That(us.handCount, Is.EqualTo(0)); Assert.That(us.mana, Is.LessThan(100 - us.lance_mana - us.swordman_mana - us.star_mana + 4));
        }

        [Test]
        public void APatternBringsUpOneOfItsCards()
        {
            for (int page = 1; page <= 4; page++)
            {
                var seen = new System.Collections.Generic.HashSet<int>(); var (us, him) = Pair(Sim.PATTERN); Go(us, him, new Controls());
                for (int i = 0; i < 60; i++) { us.handCount = 0; Go(us, him, new Controls { card = page }); int k = us.Card(); seen.Add(k); if (page < 4) { Assert.That(Sim.PageOf(k), Is.EqualTo(page - 1)); } Assert.That(us.lucky, Is.EqualTo(page == 4)); }
                Assert.That(seen.Count >= 3, Is.EqualTo(true));
            }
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

        [Test]
        public void TheTreeFeedsHerAndGrows()
        {
            var (us, him) = Pair(); us.tree_reach = 3.6f; us.mana = 0f; us.mana_trickle = 0f; int open = us.tree.open; for (int turn = 0; turn < 40; turn++) { int best = -1; for (int i = 0; i < us.tree.open; i++) { if (us.tree.buds[i].fruit >= 1f) { best = i; } } if (best >= 0) { us.mageX = us.tree.buds[best].at.x; us.mageZ = us.tree.buds[best].at.z; } us.mana = System.Math.Min(us.mana, 50f); Go(us, him, new Controls(), 45); }
            Assert.That(us.mana, Is.Not.Zero); Assert.That(us.tree.open > open + 8, Is.EqualTo(true)); Assert.That(ReferenceEquals(us.tree, him.tree), Is.EqualTo(true));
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
                var us = new Sim { card_system = 1f, autoplay = true }; var him = new Sim { card_system = 1f }; us.Start(); him.Start(); us.StartMatch(him); us.brain.Seed(seed); him.brain.Seed(seed + 50u); int most = 0; int i = 0; for (; i < 60 * 400 && !us.matchOver; i++) { us.Frame(new Controls(), 1f / 60f); us.noteCount = him.noteCount = 0; most = System.Math.Max(most, us.tree.open); Assert.That(float.IsNaN(us.mageX + him.mageX + us.x + him.x), Is.EqualTo(false)); }
                Assert.That(us.matchOver, Is.EqualTo(true)); Assert.That(most > Grove.FIRST + 3, Is.EqualTo(true));
            }
        }
    }
}
