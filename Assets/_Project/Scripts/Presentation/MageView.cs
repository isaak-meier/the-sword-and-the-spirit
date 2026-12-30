using SwordAndSpirit.Core;
using UnityEngine;

namespace SwordAndSpirit.Presentation
{
    /// <summary>The mage. Through her eyes: a spell book in the left hand, a casting right hand. From the ground: a figure floating in the sky.</summary>
    public class MageView : MonoBehaviour
    {
        static readonly HandPose Ward = new HandPose(0.09f, -0.13f, 0.50f, -70f, -10f, 2f, 0.00f, 0.00f, 0.00f, 0.02f, 0.02f); // palm out
        static readonly HandPose Rest = new HandPose(0.27f, -0.235f, 0.44f, -14f, -14f, 12f, 0.10f, 0.48f, 0.58f, 0.62f, 0.55f); // pointing, relaxed

        // The book lies on her open palm, fingers fanned underneath and the thumb hooked over the edge
        static readonly HandPose Reading = new HandPose(0.020f, -0.040f, -0.205f, 10f, -6f, 180f, 0.02f, 0.00f, 0.00f, 0.02f, 0.05f);

        struct Key { public float time; public HandPose pose; public Key(float time, HandPose pose) { this.time = time; this.pose = pose; } }

        // One gesture per spell. The spell leaves her hand at Sim.CAST_LEAD (0.2 s).
        static readonly Key[][] Gestures =
        {
            new[] // star: reach up, then hurl it down
            {
                new Key(0.13f, new HandPose(0.31f, -0.03f, 0.40f, -78f, -8f, 4f, 0.22f, 0.25f, 0.28f, 0.30f, 0.20f)),
                new Key(0.23f, new HandPose(0.17f, -0.13f, 0.57f, -46f, -14f, -4f, 0.00f, 0.00f, 0.02f, 0.04f, 0.05f)),
                new Key(0.40f, new HandPose(0.16f, -0.16f, 0.58f, -34f, -14f, -6f, 0.04f, 0.06f, 0.09f, 0.12f, 0.10f)),
            },
            new[] // stone: a low fist, turned palm up, dragged out of the ground
            {
                new Key(0.14f, new HandPose(0.24f, -0.34f, 0.46f, 6f, -10f, 172f, 0.85f, 0.88f, 0.90f, 0.92f, 0.80f)),
                new Key(0.34f, new HandPose(0.21f, -0.09f, 0.50f, -18f, -12f, 176f, 0.42f, 0.44f, 0.46f, 0.50f, 0.35f)),
                new Key(0.55f, new HandPose(0.21f, -0.07f, 0.50f, -20f, -12f, 176f, 0.36f, 0.38f, 0.42f, 0.46f, 0.30f)),
            },
            new[] // spirit: one finger draws the circle (see Circle), then the hand opens
            {
                new Key(0.05f, new HandPose(0.20f, -0.14f, 0.50f, -22f, -14f, 6f, 0.02f, 0.72f, 0.80f, 0.84f, 0.70f)),
                new Key(0.32f, new HandPose(0.20f, -0.14f, 0.50f, -22f, -14f, 6f, 0.02f, 0.72f, 0.80f, 0.84f, 0.70f)),
                new Key(0.46f, new HandPose(0.18f, -0.17f, 0.54f, -44f, -16f, 24f, 0.02f, 0.04f, 0.08f, 0.12f, 0.05f)),
                new Key(0.60f, new HandPose(0.18f, -0.17f, 0.54f, -40f, -16f, 28f, 0.06f, 0.08f, 0.12f, 0.17f, 0.08f)),
            },
        };

        Transform eyes, book, leftSleeve, rightSleeve; HandRig left, right; GlowSheet glow; ArtSet art; MageFigure figure;
        SpellBookView spells; CardView cards; float reading;
        Vector3 lag; float lastYaw, lastPitch, raised; int turnedFrom, layer = -1;

        /// <param name="hands">false for a mage nobody looks through the eyes of. She gets them once somebody does</param>
        public void Build(ArtSet set, bool hands = true)
        {
            art = set; glow = new GlowSheet("Mage glow", art, transform, 80);
            figure = new MageFigure(art, transform, hands ? new Color(0.62f, 0.72f, 1f) : new Color(1f, 0.52f, 0.62f)); if (hands) { Hands(); }
        }

        void Hands()
        {
            eyes = new GameObject("Eyes").transform; eyes.SetParent(transform, false);

            // Left: the book lies open on her palm, thumb and little finger holding the pages
            book = new GameObject("Book").transform; book.SetParent(eyes, false);
            spells = new SpellBookView(art, book); cards = new CardView(art, book);
            left = new HandRig("Left hand", art, book, true);
            left.Set(Reading);
            leftSleeve = Sleeve();

            right = new HandRig("Right hand", art, eyes, false);
            rightSleeve = Sleeve();
        }

        Transform Sleeve() { Transform sleeve = Convert.Piece("Sleeve", art.mageSleeve, art.prop, eyes); NoShadow(sleeve); return sleeve; }

        // The cuff follows the wrist; the other end stays by her elbow, out of sight.
        void PlaceSleeve(Transform sleeve, Transform hand, Vector3 elbow)
        {
            Vector3 wrist = eyes.InverseTransformPoint(hand.TransformPoint(0f, 0f, -0.050f)), along = wrist - elbow;
            sleeve.localPosition = wrist; sleeve.localRotation = Quaternion.LookRotation(along, Vector3.up); sleeve.localScale = Vector3.one;
        }

        static void NoShadow(Transform piece) { piece.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }

        public void Draw(Sim sim, Audience audience, float dt)
        {
            Viewer me = audience.Mage(sim); bool inside = me != null && me.inside > 0.6f && !sim.SeesInside(); if (inside && eyes == null) { Hands(); layer = -1; }
            if (eyes != null && eyes.gameObject.activeSelf != inside) { eyes.gameObject.SetActive(inside); }
            glow.Begin(audience); if (inside) { if (layer != Audience.Only(me.index)) { layer = Audience.Only(me.index); Audience.Put(eyes, layer); } glow.For(me.Bit); DrawHands(sim, me, dt); }
            // She does not see herself, but everyone else does
            bool hidden = me != null && me.inside >= 0.35f; int where = hidden ? Audience.NotFor(me.index) : 0; figure.Layer(where); DrawFigure(sim, hidden ? ~me.Bit : Audience.Everyone, dt); if (inside) { glow.For(me.Bit); Rush(sim, me, dt); }
            glow.End();
        }

        void DrawHands(Sim sim, Viewer me, float dt)
        {
            Transform view = me.eye;
            float time = Time.time, enter = Mathf.SmoothStep(0f, 1f, (me.inside - 0.6f) / 0.4f);
            float narrow = Mathf.Clamp01((1f - me.width) * 2f), flat = Mathf.Clamp01(me.width - 1f); eyes.SetPositionAndRotation(view.position + view.forward * (0.20f * narrow + 0.08f * flat) + view.up * (0.065f * flat), view.rotation); // on a narrow or a flat piece of the screen she holds everything where it still fits

            // Hands trail a little behind the head and drift with her floating
            var turn = new Vector3(Mathf.Clamp(Sim.Wrap(sim.mageYaw - lastYaw) / Mathf.Max(dt, 0.001f), -300f, 300f), Mathf.Clamp((sim.magePitch - lastPitch) / Mathf.Max(dt, 0.001f), -300f, 300f), 0f);
            lastYaw = sim.mageYaw; lastPitch = sim.magePitch;
            lag = Vector3.Lerp(lag, new Vector3(-turn.x, turn.y, 0f) * 0.00012f, 1f - Mathf.Exp(-9f * dt));
            var sway = new Vector3(0.006f * Mathf.Sin(time * 0.9f), 0.008f * Mathf.Sin(time * 1.3f + 0.6f), 0f) + lag + Vector3.down * (0.5f * (1f - enter));

            float turnAge = sim.spellT, flip = Mathf.Clamp01(turnAge / 0.38f), cast = Mathf.Clamp01(1f - Mathf.Abs(sim.castT - 0.22f) / 0.45f);
            // While she chooses, the book comes up so the cards can be read. Then it sinks out of the way
            bool deck = sim.Magic(); reading = Mathf.Lerp(reading, deck && Mathf.Min(sim.pickT, turnAge) < 1.3f && !sim.warding ? 1f : 0f, 1f - Mathf.Exp(-9f * dt)); Vector3 rest = deck ? Vector3.Lerp(new Vector3(-0.27f, -0.205f, 0.55f), new Vector3(-0.17f, -0.125f, 0.47f), reading) : new Vector3(-0.27f, -0.175f, 0.56f);
            book.localPosition = rest + Vector3.up * (0.015f * cast) + sway * 0.8f; book.localScale = Vector3.one * 0.86f;
            book.localRotation = Quaternion.Euler((deck ? -52f : -40f) - 4f * cast, 14f - 5f * reading, 5f - 3f * reading + 1.5f * Mathf.Sin(time * 0.8f));
            spells.Draw(turnedFrom, sim.spell, flip, cast * cast, time, dt, deck); int page = turnedFrom; if (flip >= 1f) { turnedFrom = sim.spell; }

            int casts = Sim.PageOf(sim.castKind); HandPose pose = Gesture(casts, sim.castT); pose.at += sway;
            if (flip < 1f && sim.castT > 0.7f) { pose = HandPose.Mix(pose, new HandPose(-0.02f, -0.17f, 0.46f, -20f, -46f, 20f, 0.15f, 0.40f, 0.55f, 0.6f, 0.45f), Mathf.Sin(flip * Mathf.PI)); } // she turns the page herself
            raised = Mathf.Lerp(raised, sim.warding ? 1f : 0f, 1f - Mathf.Exp(-26f * dt)); if (raised > 0.01f) { HandPose up = Ward; up.at += sway; pose = HandPose.Mix(pose, up, raised); }
            pose.index += 0.03f * Mathf.Sin(time * 1.7f); pose.middle += 0.03f * Mathf.Sin(time * 1.4f + 1f);
            right.Set(pose);
            PlaceSleeve(rightSleeve, right.Root, new Vector3(0.40f, -0.52f, 0.02f)); PlaceSleeve(leftSleeve, left.Root, new Vector3(-0.42f, -0.62f, 0.06f));

            cards.Draw(sim, glow, page, flip, eyes, right.PalmCentre, time, dt); cards.DrawChain(sim, glow, eyes, sway, right.PalmCentre, time, dt);

            // The drawing on the page glows in the colour of the spell, and so does the hand that casts it
            Color colour = art.spells[sim.spell], casting = art.spells[casts];
            SpellBookView.Circle(out Vector3 mark, out Vector3 across, out Vector3 along);
            if (raised > 0.02f) { DrawWard(sim, view, sway, time); }
            float ready = sim.Magic() ? sim.mana >= sim.Price() ? 1f : 0.35f : sim.ready[sim.spell] <= 0f ? 1f : 0.45f;
            if (!deck) { glow.Flat(book.TransformPoint(mark), book.TransformVector(across), book.TransformVector(along), colour, Mathf.Clamp01(flip * 2f - 1f) * (0.55f * ready + 0.45f * cast), Glow.MagicCircle, time * 0.5f); }
            if (sim.castT < 0.75f)
            {
                float light = Mathf.Clamp01(sim.castT / 0.1f) * Mathf.Clamp01((0.75f - sim.castT) / 0.35f);
                Vector3 hand = casts == Sim.SPIRIT && sim.castT < 0.33f ? right.Fingertip : right.PalmCentre;
                glow.Billboard(hand, 0.10f, casting, light * 0.8f, Glow.Soft);
                if (casts == Sim.STAR && sim.castT < Sim.CAST_LEAD) { glow.Billboard(hand, 0.05f * Mathf.Clamp01(sim.castT / 0.12f), casting, 1f, Glow.Flash, time * 9f); }
                if (casts == Sim.STONE) { glow.Flat(hand, view.right * 0.085f, view.up * 0.085f, casting, light * 0.7f, Glow.MagicCircle, time * 2f); }
                if (casts == Sim.SPIRIT) { glow.Flat(eyes.TransformPoint(CircleCentre + sway), view.right * 0.075f, view.up * 0.075f, casting, light, Glow.MagicCircle, time); }
            }
        }

        // A wide circle of light between her palm and whatever is coming. It flares when it stops something, and thins as it wears out.
        void DrawWard(Sim sim, Transform view, Vector3 sway, float time)
        {
            Color colour = SpellView.WardColour; float fresh = Mathf.Clamp01(1f - sim.wardT / 0.25f), strong = 0.35f + 0.55f * sim.ward / sim.ward_max; Vector3 at = eyes.TransformPoint(new Vector3(0.05f, -0.02f, 0.95f) + sway * 0.5f);
            float size = 0.62f * (0.6f + 0.4f * raised) * (1f + 0.25f * fresh);
            glow.Flat(at, view.right * size, view.up * size, Color.Lerp(colour, Color.white, fresh), raised * strong, Glow.MagicCircle, time * 0.9f); glow.Flat(at + view.forward * 0.06f, view.right * (size * 0.55f), view.up * (size * 0.55f), colour, raised * strong * 0.7f, Glow.MagicCircle, -time * 1.6f);
            glow.Billboard(right.PalmCentre, 0.12f, colour, raised * 0.8f, Glow.Soft);
        }

        static readonly Vector3 CircleCentre = new Vector3(0.165f, -0.075f, 0.62f);

        static HandPose Gesture(int spell, float t)
        {
            Key[] keys = Gestures[spell]; Key last = keys[keys.Length - 1];
            if (t > last.time) { return HandPose.Mix(last.pose, Rest, Mathf.SmoothStep(0f, 1f, (t - last.time) / 0.38f)); }
            HandPose from = Rest; float since = 0f;
            foreach (Key key in keys)
            {
                if (t <= key.time)
                {
                    HandPose pose = HandPose.Mix(from, key.pose, Mathf.SmoothStep(0f, 1f, (t - since) / (key.time - since)));
                    if (spell == Sim.SPIRIT && t < 0.32f) { float a = Mathf.Clamp01(t / 0.30f) * Mathf.PI * 2f + 1.2f; pose.at += new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.05f; }
                    return pose;
                }
                from = key.pose; since = key.time;
            }
            return Rest;
        }

        // ---- Seen from the arena ----
        void DrawFigure(Sim sim, int others, float dt)
        {
            float time = Time.time, want = sim.Fighting() ? sim.mageYaw : Mathf.Atan2(sim.x - sim.mageX, sim.z - sim.mageZ) * Mathf.Rad2Deg; // in practice she watches him; in a match she looks where she aims
            float size = sim.dive == Sim.OUTSIDE ? 1f : sim.dive == Sim.GOING_IN ? Mathf.Clamp01(1f - sim.diveT / Sim.DIVE_IN) : sim.dive == Sim.PLAYING ? 0f : Mathf.Clamp01(sim.diveT / Sim.DIVE_OUT); figure.Draw(sim, want, size, time, dt); if (size <= 0f || sim.downT > 0f) { return; }
            glow.For(others); if (sim.castT < 0.5f) { float light = 1f - sim.castT / 0.5f; Vector3 hand = figure.Body.TransformPoint(-0.34f, 1.25f, 0.5f); glow.Billboard(hand, 0.9f * light + 0.2f, art.spells[Sim.PageOf(sim.castKind)], light, Glow.Flash, time * 6f); glow.Billboard(hand, 1.1f, art.spells[Sim.PageOf(sim.castKind)], light * 0.7f, Glow.Soft); }
            if (sim.mageStands) { return; } float still = Mathf.Clamp01(1f - sim.MagePace() / 5f) * Mathf.Clamp01(1f - Mathf.Abs(sim.mageVY) / 4f) * size, sit = sim.Flies() ? Mathf.SmoothStep(0f, 1f, sim.sit) : 0f; var under = new Vector3(sim.mageX, sim.mageY - Mathf.Lerp(1.75f, 1.36f, sit), sim.mageZ); Color ink = art.spells[sim.spell];
            glow.Flat(under, Vector3.right * 1.25f, Vector3.forward * 1.25f, ink, 0.8f * still * (1f - sit), Glow.MagicCircle, time * 0.4f); if (sit <= 0f) { return; }
            // Sitting, she rests on a wide slow circle, and small lights rise around her. She sees only a hint of it, or it would be in the way when she aims
            float breath = 1f + 0.04f * Mathf.Sin(time * 1.1f), wide = (1.2f + 0.45f * sit) * breath; for (int own = 0; own < (others == Audience.Everyone ? 1 : 2); own++)
            {
                glow.For(own == 0 ? others : ~others); float much = own == 0 ? sit : 0.16f * sit; glow.Flat(under, Vector3.right * wide, Vector3.forward * wide, ink, 0.85f * much, Glow.MagicCircle, time * 0.22f); if (own == 0) { glow.Flat(under + Vector3.down * 0.10f, Vector3.right * (wide * 0.62f), Vector3.forward * (wide * 0.62f), Color.Lerp(ink, Color.white, 0.5f), 0.6f * sit, Glow.MagicCircle, -time * 0.35f); glow.Flat(under, Vector3.right * (wide * 1.5f), Vector3.forward * (wide * 1.5f), ink, 0.30f * sit, Glow.Soft, 0f); }
                for (int i = 0; i < 12; i++) { float u = Mathf.Repeat(time * (0.13f + 0.03f * (i % 3)) + i * 0.37f, 1f), a = i * 2.4f + time * 0.25f, far = (own == 0 ? 1.0f : 1.9f) + 0.35f * Mathf.Sin(i * 1.7f); glow.Billboard(under + new Vector3(Mathf.Cos(a) * far, u * 2.0f, Mathf.Sin(a) * far), (0.05f + 0.025f * (i % 3)) * (own == 0 ? 1f : 0.7f), Color.Lerp(ink, Color.white, 0.6f), sit * Mathf.Sin(u * Mathf.PI) * (own == 0 ? 0.9f : 0.45f), Glow.Flash, time * 2f + i); }
            }
        }

        // Air rushing past her when she is fast
        void Rush(Sim sim, Viewer me, float dt)
        {
            if (!sim.Flies() || sim.Inside() || sim.downT > 0f) { return; } var way = new Vector3(sim.mageVX, sim.mageVY, sim.mageVZ); float pace = way.magnitude, much = Mathf.Clamp01((pace - 10.5f) / 8f); rush += dt * pace * 0.10f; if (much <= 0f) { return; } way /= pace; Vector3 side = Vector3.Cross(way, Mathf.Abs(way.y) > 0.9f ? Vector3.right : Vector3.up).normalized, over = Vector3.Cross(side, way);
            for (int i = 0; i < 14; i++) { float u = Mathf.Repeat(rush + i * 0.377f, 1f), a = i * 2.4f, far = 1.7f + 0.9f * Mathf.Repeat(i * 0.61f, 1f); Vector3 at = me.eye.position + side * (Mathf.Cos(a) * far) + over * (Mathf.Sin(a) * far) + way * Mathf.Lerp(7f, -2f, u); glow.Streak(at - way * (0.5f + 0.9f * much), at + way * (0.5f + 0.9f * much), 0.022f, Color.white, 0.55f * much * Mathf.Sin(u * Mathf.PI)); }
        }
        float rush;
    }
}
