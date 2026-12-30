using UnityEngine;

namespace SwordAndSpirit.Presentation
{
    /// <summary>
    /// The mage's open book. Every sheet of paper is the same flat model, bent into place: two lie open at the spell she has chosen, one turns when she picks another,
    /// and a few stand loose and stir in the wind. What is written on them comes from SpellPages.png, two pages per spell and two for the loose sheets.
    /// </summary>
    class SpellBookView
    {
        const float Wide = 0.160f, Half = 0.113f; const int Steps = 32, Loose = 6; // Loose = the first picture for the loose sheets
        static readonly Vector2 Sewn = new Vector2(0f, -0.008f); // where the sheets meet the spine, in the model

        class Sheet { public Transform piece; public Mesh mesh; public Vector3[] points, normals; public Vector2[] uv; public int front = -1, back = -1; }
        // How far over a loose sheet leans (0 = lying on the right, 1 = on the left), how much its outer edge curls, and its own rhythm
        static readonly Vector4[] Stray = { new Vector4(0.19f, 2f, 1.1f, 0.0f), new Vector4(0.26f, -8f, 1.5f, 2.1f), new Vector4(0.31f, -20f, 1.3f, 4.0f), new Vector4(0.35f, -17f, 1.2f, 5.2f) };

        readonly Vector3[] flat; readonly Vector2[] flatUv; readonly Sheet right, left, turning; readonly Sheet[] loose = new Sheet[Stray.Length];
        readonly Vector2[] line = new Vector2[Steps + 1], way = new Vector2[Steps + 1]; float gust;

        public SpellBookView(ArtSet art, Transform book)
        {
            NoShadow(Convert.Piece("Spell book", art.spellBook, art.prop, book));
            var paper = new Material(art.prop) { name = "Spell pages" }; paper.SetTexture("_FaceTex", art.spellPages); paper.SetFloat("_Outline", 0.7f); paper.SetFloat("_Rim", 0.08f); // a strong edge light would bleach the ink on a sheet seen from the side
            flat = art.spellPage.vertices; flatUv = art.spellPage.uv;
            right = New("Right page"); left = New("Left page"); turning = New("Turning page"); for (int i = 0; i < loose.Length; i++) { loose[i] = New("Loose page"); Write(loose[i], Loose + i % 2, Loose + (i + 1) % 2); }
            Shape(right, 0f, 0f, 0f, 0f); Shape(left, 1f, 0f, 0f, 0f);

            Sheet New(string name)
            {
                var sheet = new Sheet { mesh = Object.Instantiate(art.spellPage), points = new Vector3[flat.Length], normals = new Vector3[flat.Length], uv = new Vector2[flat.Length] };
                sheet.mesh.MarkDynamic(); sheet.piece = Convert.Piece(name, sheet.mesh, paper, book); NoShadow(sheet.piece); return sheet;
            }
        }

        static void NoShadow(Transform piece) { piece.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }

        /// <param name="turned">0 to 1: how far she has got with turning from one spell to the other</param>
        /// <param name="wind">0 to 1: a spell is leaving her hand, and the loose sheets feel it</param>
        public void Draw(int from, int to, float turned, float wind, float time, float dt, bool cards = false)
        {
            bool moving = turned < 1f && from != to, forward = to > from; if (!moving) { from = to; }
            Write(left, -1, 2 * (moving && forward ? from : to)); Write(right, 2 * (moving && !forward ? from : to) + 1, -1);
            if (turning.piece.gameObject.activeSelf != moving) { turning.piece.gameObject.SetActive(moving); }
            float s = Mathf.SmoothStep(0f, 1f, turned);
            if (moving) { Write(turning, 2 * (forward ? from : to) + 1, 2 * (forward ? to : from)); Shape(turning, forward ? s : 1f - s, Mathf.Sin(s * Mathf.PI) * (forward ? -46f : 46f), 0f, 0f); }

            gust = Mathf.Lerp(gust, Mathf.Max(wind, moving ? Mathf.Sin(s * Mathf.PI) : 0f), 1f - Mathf.Exp(-10f * dt));
            Shape(right, 0f, 0f, 15f + 3f * Mathf.Sin(time * 0.9f) + 14f * gust, 0.004f); // the page she reads lifts a little at its outer edge
            for (int i = 0; i < loose.Length; i++)
            {
                Vector4 l = Stray[i]; if (cards) { l.x = i % 2 == 0 ? 0.035f + 0.012f * i : 0.965f - 0.012f * i; l.y *= 0.3f; } float t = time * l.z + l.w, stir = Mathf.Sin(t) + 0.5f * Mathf.Sin(t * 2.3f + 1f), shiver = gust * Mathf.Sin(time * 23f + l.w);
                Shape(loose[i], l.x + 0.008f * stir + 0.05f * gust * (0.5f - l.x) + 0.006f * shiver, l.y * 0.25f + 3f * shiver, l.y + 5f * Mathf.Sin(t * 1.3f) + 16f * gust * Mathf.Sign(l.y), 0.0035f * Mathf.Sin(t * 0.9f));
            }
        }

        /// <summary>The middle of the spell circle on the left page, and its two half-widths, in the book's own space.</summary>
        public static void Circle(out Vector3 at, out Vector3 across, out Vector3 along)
        {
            float u = 0f, a; Vector2 p = Sewn; for (; u < Wide * 0.5f; u += Wide / Steps) { a = Lie(u + Wide * 0.5f / Steps) * Mathf.Deg2Rad; p += new Vector2(-Mathf.Cos(a), Mathf.Sin(a)) * (Wide / Steps); }
            a = Lie(Wide * 0.5f) * Mathf.Deg2Rad; at = new Vector3(p.x + Mathf.Sin(a) * 0.004f, p.y + Mathf.Cos(a) * 0.004f, Half * 0.061f); across = new Vector3(Mathf.Cos(a), -Mathf.Sin(a), 0f) * 0.0505f; along = Vector3.forward * 0.0515f;
        }

        // The slope of an open page this far from the spine, in degrees. The same curve as in Tools/ModelGenerator/spellbook.py
        static float Lie(float u) => 8f + 58f * Mathf.Exp(-u / 0.020f);

        // Bends a sheet. turn = 0 lies on the right, 1 on the left. bend and curl = degrees by its outer edge, all along it or mostly at the end. wave lifts one corner more than the other.
        void Shape(Sheet sheet, float turn, float bend, float curl, float wave)
        {
            Vector2 at = Sewn; float step = Wide / Steps;
            for (int i = 0; i <= Steps; i++)
            {
                float k = (i + 0.5f) / Steps, lie = Lie(k * Wide), a = (Mathf.Lerp(lie, 180f - lie, turn) + bend * k + curl * k * k) * Mathf.Deg2Rad; way[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); line[i] = at; at += way[i] * step;
            }
            for (int i = 0; i < flat.Length; i++)
            {
                Vector3 v = flat[i]; float s = Mathf.Clamp(v.x * Steps, 0f, Steps); int j = Mathf.Min((int)s, Steps - 1); Vector2 p = line[j] + way[j] * ((s - j) * step), d = Vector2.Lerp(way[Mathf.Max(0, j - 1)], way[j], 0.5f + 0.5f * (s - j)).normalized, up = new Vector2(-d.y, d.x);
                float off = 0.0010f * v.y * 2f * 0.5f + v.x * v.x * wave * v.z; if (turn <= 0f) { off += 0.0012f; } else if (turn >= 1f) { off -= 0.0012f; } // the two that lie open rest just above the block
                sheet.points[i] = new Vector3(p.x + up.x * off, p.y + up.y * off, v.z * Half); sheet.normals[i] = v.y > 0f ? new Vector3(up.x, up.y, 0f) : new Vector3(-up.x, -up.y, 0f);
            }
            sheet.mesh.vertices = sheet.points; sheet.mesh.normals = sheet.normals; sheet.mesh.RecalculateBounds();
        }

        // Which of the eight pictures is on each side. -1 = that side is never seen
        void Write(Sheet sheet, int front, int back)
        {
            if (sheet.front == front && sheet.back == back) { return; } sheet.front = front; sheet.back = back; front = Mathf.Max(front, 0); back = Mathf.Max(back, 0);
            for (int i = 0; i < flat.Length; i++)
            {
                bool face = flat[i].y > 0f; int page = face ? front : back; float u = face ? flatUv[i].x : 1f - flatUv[i].x;
                sheet.uv[i] = new Vector2((page % 4 + Mathf.Lerp(0.004f, 0.996f, u)) * 0.25f, (page < 4 ? 0.5f : 0f) + Mathf.Lerp(0.002f, 0.998f, flatUv[i].y) * 0.5f);
            }
            sheet.mesh.uv = sheet.uv;
        }
    }
}
