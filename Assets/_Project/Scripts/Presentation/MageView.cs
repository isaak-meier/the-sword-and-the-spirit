using System.Collections.Generic;
using SwordAndSpirit.Core;
using UnityEngine;

namespace SwordAndSpirit.Presentation
{
    /// <summary>The mage. Through her eyes: a spell book in the left hand, a casting right hand. From the ground: a figure floating in the sky.</summary>
    public class MageView : MonoBehaviour
    {
        const int PageSteps = 9;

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

        Transform eyes, book, page, figure, leftSleeve, rightSleeve; HandRig left, right; GlowSheet glow; ArtSet art;
        Mesh pageMesh; readonly Vector3[] pagePoints = new Vector3[(PageSteps + 1) * 4], pageNormals = new Vector3[(PageSteps + 1) * 4];
        Vector3 lag; float lastYaw, lastPitch, figureYaw, raised; int turnedFrom;

        /// <param name="hands">false for a mage nobody here looks through the eyes of</param>
        public void Build(ArtSet set, bool hands = true)
        {
            art = set; glow = new GlowSheet("Mage glow", art, transform, 40);
            figure = Convert.Piece("Mage, seen from the arena", art.mage, art.character, transform); if (!hands) { return; }
            eyes = new GameObject("Eyes").transform; eyes.SetParent(transform, false);

            // Left: the book lies open on her palm, thumb and little finger holding the pages
            book = new GameObject("Book").transform; book.SetParent(eyes, false);
            NoShadow(Convert.Piece("Spell book", art.spellBook, art.prop, book));
            page = Convert.Piece("Turning page", MakePage(), art.prop, book); NoShadow(page);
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

        public void Draw(Sim sim, Transform view, float dt)
        {
            bool inside = sim.mageMode && sim.swoop > 0.6f;
            if (eyes != null && eyes.gameObject.activeSelf != inside) { eyes.gameObject.SetActive(inside); }
            glow.Begin(view);
            if (inside) { DrawHands(sim, view, dt); }
            DrawFigure(sim, dt);
            glow.End();
        }

        void DrawHands(Sim sim, Transform view, float dt)
        {
            float time = Time.time, enter = Mathf.SmoothStep(0f, 1f, (sim.swoop - 0.6f) / 0.4f);
            eyes.SetPositionAndRotation(view.position, view.rotation);

            // Hands trail a little behind the head and drift with her floating
            var turn = new Vector3(Mathf.Clamp(Sim.Wrap(sim.mageYaw - lastYaw) / Mathf.Max(dt, 0.001f), -300f, 300f), Mathf.Clamp((sim.magePitch - lastPitch) / Mathf.Max(dt, 0.001f), -300f, 300f), 0f);
            lastYaw = sim.mageYaw; lastPitch = sim.magePitch;
            lag = Vector3.Lerp(lag, new Vector3(-turn.x, turn.y, 0f) * 0.00012f, 1f - Mathf.Exp(-9f * dt));
            var sway = new Vector3(0.006f * Mathf.Sin(time * 0.9f), 0.008f * Mathf.Sin(time * 1.3f + 0.6f), 0f) + lag + Vector3.down * (0.5f * (1f - enter));

            float turnAge = sim.spellT, flip = Mathf.Clamp01(turnAge / 0.38f), cast = Mathf.Clamp01(1f - Mathf.Abs(sim.castT - 0.22f) / 0.45f);
            book.localPosition = new Vector3(-0.27f, -0.175f + 0.015f * cast, 0.56f) + sway * 0.8f; book.localScale = Vector3.one * 0.86f;
            book.localRotation = Quaternion.Euler(-40f - 4f * cast, 14f, 5f + 1.5f * Mathf.Sin(time * 0.8f));
            TurnPage(flip, sim.spell >= turnedFrom); if (flip >= 1f) { turnedFrom = sim.spell; }

            HandPose pose = Gesture(sim.castKind, sim.castT); pose.at += sway;
            if (flip < 1f && sim.castT > 0.7f) { pose = HandPose.Mix(pose, new HandPose(-0.02f, -0.17f, 0.46f, -20f, -46f, 20f, 0.15f, 0.40f, 0.55f, 0.6f, 0.45f), Mathf.Sin(flip * Mathf.PI)); } // she turns the page herself
            raised = Mathf.Lerp(raised, sim.warding ? 1f : 0f, 1f - Mathf.Exp(-26f * dt)); if (raised > 0.01f) { HandPose up = Ward; up.at += sway; pose = HandPose.Mix(pose, up, raised); }
            pose.index += 0.03f * Mathf.Sin(time * 1.7f); pose.middle += 0.03f * Mathf.Sin(time * 1.4f + 1f);
            right.Set(pose);
            PlaceSleeve(rightSleeve, right.Root, new Vector3(0.40f, -0.52f, 0.02f)); PlaceSleeve(leftSleeve, left.Root, new Vector3(-0.42f, -0.62f, 0.06f));

            // The drawing on the page glows in the colour of the spell, and so does the hand that casts it
            Color colour = art.spells[sim.spell], casting = art.spells[sim.castKind];
            Vector3 mark = book.TransformPoint(new Vector3(-0.094f, 0.018f, 0f));
            if (raised > 0.02f) { DrawWard(sim, view, sway, time); }
            float ready = sim.ready[sim.spell] <= 0f ? 1f : 0.45f;
            glow.Flat(mark, book.right * 0.057f + book.up * -0.009f, book.forward * 0.057f, colour, Mathf.Clamp01(flip * 2f - 1f) * (0.55f * ready + 0.45f * cast), Glow.MagicCircle, time * 0.5f);
            if (sim.castT < 0.75f)
            {
                float light = Mathf.Clamp01(sim.castT / 0.1f) * Mathf.Clamp01((0.75f - sim.castT) / 0.35f);
                Vector3 hand = sim.castKind == Sim.SPIRIT && sim.castT < 0.33f ? right.Fingertip : right.PalmCentre;
                glow.Billboard(hand, 0.10f, casting, light * 0.8f, Glow.Soft);
                if (sim.castKind == Sim.STAR && sim.castT < Sim.CAST_LEAD) { glow.Billboard(hand, 0.05f * Mathf.Clamp01(sim.castT / 0.12f), casting, 1f, Glow.Flash, time * 9f); }
                if (sim.castKind == Sim.STONE) { glow.Flat(hand, view.right * 0.085f, view.up * 0.085f, casting, light * 0.7f, Glow.MagicCircle, time * 2f); }
                if (sim.castKind == Sim.SPIRIT) { glow.Flat(eyes.TransformPoint(CircleCentre + sway), view.right * 0.075f, view.up * 0.075f, casting, light, Glow.MagicCircle, time); }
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

        // ---- A single page that lifts, bends and falls on the other side ----
        Mesh MakePage()
        {
            int rows = PageSteps + 1; var lit = new Color[rows * 4]; var rg = new Vector2[rows * 4]; var b = new Vector2[rows * 4]; var triangles = new List<int>();
            for (int i = 0; i < lit.Length; i++) { lit[i] = new Color32(0xFF, 0xF6, 0xE0, 255); rg[i] = new Vector2(0.80f, 0.71f); b[i] = new Vector2(0.82f, 0f); }
            for (int i = 0; i < PageSteps; i++) { int v = i * 4; triangles.AddRange(new[] { v, v + 1, v + 4, v + 4, v + 1, v + 5, v + 2, v + 6, v + 3, v + 6, v + 7, v + 3 }); }
            pageMesh = new Mesh { name = "Page" }; pageMesh.MarkDynamic(); pageMesh.vertices = pagePoints; pageMesh.normals = pageNormals; pageMesh.colors = lit;
            pageMesh.SetUVs(0, new Vector2[rows * 4]); pageMesh.SetUVs(1, rg); pageMesh.SetUVs(2, b); pageMesh.SetTriangles(triangles, 0);
            return pageMesh;
        }

        void TurnPage(float k, bool forward)
        {
            bool moving = k > 0f && k < 1f; if (page.gameObject.activeSelf != moving) { page.gameObject.SetActive(moving); }
            if (!moving) { return; }
            float s = Mathf.SmoothStep(0f, 1f, k), angle = Mathf.Lerp(12f, 168f, forward ? s : 1f - s), bend = Mathf.Sin(s * Mathf.PI) * (forward ? -42f : 42f), step = 0.166f / PageSteps;
            Vector3 at = new Vector3(0f, 0.004f, 0f);
            for (int i = 0; i <= PageSteps; i++)
            {
                float a = (angle + bend * (i / (float)PageSteps)) * Mathf.Deg2Rad; var way = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f); var face = new Vector3(-way.y, way.x, 0f);
                for (int j = 0; j < 4; j++) { pagePoints[i * 4 + j] = at + Vector3.forward * (j % 2 == 0 ? -0.115f : 0.115f) + face * (j < 2 ? 0.0006f : -0.0006f); pageNormals[i * 4 + j] = j < 2 ? face : -face; }
                at += way * step;
            }
            pageMesh.vertices = pagePoints; pageMesh.normals = pageNormals; pageMesh.RecalculateBounds();
        }

        // ---- Seen from the arena ----
        void DrawFigure(Sim sim, float dt)
        {
            bool seen = !sim.mageMode || sim.swoop < 0.35f; if (figure.gameObject.activeSelf != seen) { figure.gameObject.SetActive(seen); }
            if (!seen) { return; }
            float time = Time.time; var at = new Vector3(sim.mageX, sim.mageY - 1.6f + 0.18f * Mathf.Sin(time * 1.1f), sim.mageZ);
            float want = sim.Fighting() ? sim.mageYaw : Mathf.Atan2(sim.x - at.x, sim.z - at.z) * Mathf.Rad2Deg; figureYaw += Sim.Wrap(want - figureYaw) * (1f - Mathf.Exp((sim.Fighting() ? -9f : -2.5f) * dt)); // in practice she watches him; in a match she looks where she aims
            if (sim.downT > 0f) { at.y = sim.mageY < 1.4f ? 0.30f : sim.mageY - 1.0f; figure.SetPositionAndRotation(at, Quaternion.Euler(sim.mageY < 1.4f ? -82f : -40f, figureYaw, 0f)); return; } // knocked out of the sky
            if (sim.castT < 0.5f) { float light = 1f - sim.castT / 0.5f; Vector3 hand = figure.TransformPoint(-0.34f, 1.25f, 0.5f); glow.Billboard(hand, 0.9f * light + 0.2f, art.spells[sim.castKind], light, Glow.Flash, time * 6f); glow.Billboard(hand, 1.1f, art.spells[sim.castKind], light * 0.7f, Glow.Soft); }
            figure.SetPositionAndRotation(at, Quaternion.Euler(8f + 2f * Mathf.Sin(time * 0.8f), figureYaw, 2f * Mathf.Sin(time * 0.6f)));
            glow.Flat(at + Vector3.down * 0.15f, Vector3.right * 1.25f, Vector3.forward * 1.25f, art.spells[sim.spell], 0.8f, Glow.MagicCircle, time * 0.4f);
        }
    }
}
