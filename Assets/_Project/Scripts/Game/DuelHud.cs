using SwordAndSpirit.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SwordAndSpirit.Game
{
    /// <summary>Health, rounds, guard bar, aiming dot and a help panel (H). A stand-in until the game has a designed interface.</summary>
    [RequireComponent(typeof(DuelController))]
    public class DuelHud : MonoBehaviour
    {
        static readonly Color Gold = new Color(1f, 0.82f, 0.25f), Teal = new Color(0.2f, 0.85f, 0.87f), Scarlet = new Color(0.86f, 0.07f, 0.11f), Dark = new Color(0.08f, 0.07f, 0.16f, 0.7f);

        DuelController duel; GUIStyle text, title; Texture2D dot; readonly float[] trail = { 1f, 1f, 1f, 1f }; // health a moment ago, so each hit shows what it took
        float smoothDt = 0.016f; bool help = true;

        void Awake() { duel = GetComponent<DuelController>(); }

        void Update()
        {
            smoothDt = Mathf.Lerp(smoothDt, Time.unscaledDeltaTime, 0.05f);
            if (Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame) { help = !help; }
        }

        void OnGUI()
        {
            Sim sim = duel.Sim;
            if (sim == null || Event.current.type != EventType.Repaint) { return; }
            float w = Screen.width, h = Screen.height, unit = h / 900f;
            if (text == null) { text = new GUIStyle(GUI.skin.label); }
            text.fontSize = Mathf.RoundToInt(15f * unit);

            if (sim.Fighting()) { DrawTeams(sim, w, h, unit); }
            if (sim.mageMode) { DrawMage(sim, w, h, unit); return; }
            Edges(w, h, unit, Mathf.Clamp01(1f - sim.hurtT / 0.45f));
            float bar = 300f * unit, y = h - 40f * unit;
            Bar(w, y, bar, unit, sim.guard / sim.guard_max, sim.blocking ? Color.white : Teal);
            if (sim.charging) { Bar(w, y - 20f * unit, bar, unit, sim.charge, sim.charge >= 1f && Mathf.Repeat(Time.time * 8f, 1f) > 0.5f ? Color.white : Gold); }
            if (sim.combo > 1) { Label(w * 0.5f + 190f * unit, h - 48f * unit, sim.combo + " hits"); }
            if (sim.dotLive) { DrawAim(sim, w, h); }
            if (duel.FeelNote.Length > 0) { Label(16f * unit, h - 30f * unit, duel.FeelNote); }
            if (!help) { return; }
            Panel(unit, sim, "WASD move    Space jump    Shift dash    Left click x3 combo    E overhead    Q thrust    Tab: play the mage",
                "Right click guard    In guard: hold Space, let go to super jump" + Extra(sim, true));
        }

        void Panel(float unit, Sim sim, string first, string second)
        {
            float y = sim.Fighting() ? 92f * unit : 14f * unit; string sharp = duel.PictureScale < 0.99f ? " at " + Mathf.RoundToInt(duel.PictureScale * 100f) + "% sharpness" : "";
            Box(8f * unit, y, 850f * unit, 74f * unit, new Color(0.08f, 0.07f, 0.16f, 0.6f));
            Label(16f * unit, y + 4f * unit, Mathf.RoundToInt(1f / Mathf.Max(0.001f, smoothDt)) + " fps" + sharp + "      H hides this");
            Label(16f * unit, y + 26f * unit, first); Label(16f * unit, y + 48f * unit, second);
        }

        static string Extra(Sim sim, bool sword)
        {
            if (sim.Fighting()) { return "    R: new round    P: practice"; }
            return (sword ? "    T: sandbag fights " + (sim.bagFights ? "ON" : "OFF") : "") + "    R: enemy spirits " + (sim.foesOn ? "ON" : "OFF") + "    P: fight";
        }

        // ---- The match ----
        void DrawTeams(Sim sim, float w, float h, float unit)
        {
            Sim enemy = sim.rival; Health(sim, w, unit, false, Teal, 0); Health(enemy, w, unit, true, Scarlet, 2);
            for (int i = 0; i < (int)sim.rounds_to_win; i++)
            {
                float x = (22f + i * 24f) * unit, size = 14f * unit;
                Box(w * 0.5f - x - size, 22f * unit, size, size, i < sim.wins ? Gold : Dark); Box(w * 0.5f + x, 22f * unit, size, size, i < enemy.wins ? Gold : Dark);
            }
            if (!enemy.fallen) { Follow(new Vector3(enemy.x, enemy.y + 2.15f, enemy.z), w, h, unit, enemy.health / enemy.fighter_health); }
            if (sim.phase == Sim.READY) { Title(w, h, unit, sim.phaseT < sim.round_wait * 0.62f ? "Round " + (sim.wins + enemy.wins + 1) : "Ready"); }
            if (sim.phase == Sim.FIGHT && sim.phaseT < 0.7f) { Title(w, h, unit, "Fight!"); }
            if (sim.phase != Sim.OVER) { return; }
            string words = sim.lastWinner == 0 ? "Double knockout" : sim.lastWinner == 1 ? "Knockout!" : "You are down"; if (sim.matchOver && sim.phaseT > 1.4f) { words = sim.wins > enemy.wins ? "You win the match!" : "They win the match"; }
            Title(w, h, unit, words); if (sim.matchOver && sim.phaseT > 1.8f) { Label(w * 0.5f - 72f * unit, h * 0.22f + 74f * unit, "Click to fight again"); }
        }

        // A swordsman's long bar with the mage's short one underneath. The enemy's side is mirrored.
        void Health(Sim team, float w, float unit, bool right, Color colour, int slot)
        {
            float wide = 460f * unit, x = right ? w - 16f * unit - wide : 16f * unit, sword = team.health / team.fighter_health, mage = team.mageLife / team.mage_life;
            trail[slot] = Mathf.Max(sword, Mathf.MoveTowards(trail[slot], sword, Time.unscaledDeltaTime * 0.35f)); trail[slot + 1] = Mathf.Max(mage, Mathf.MoveTowards(trail[slot + 1], mage, Time.unscaledDeltaTime * 0.35f));
            Meter(x, 16f * unit, wide, 20f * unit, unit, sword, trail[slot], right, colour);
            float thin = wide * 0.52f, mx = right ? x + wide - thin : x; Meter(mx, 44f * unit, thin, 10f * unit, unit, mage, trail[slot + 1], right, Color.Lerp(colour, new Color(0.62f, 0.45f, 1f), 0.65f));
            string sheLies = team.mageOut ? "Mage out" : team.downT > 0f ? "Mage down!" : "Mage"; float tag = right ? mx - 98f * unit : mx + thin + 8f * unit; Box(tag, 38f * unit, 90f * unit, 22f * unit, Dark); Label(tag + 6f * unit, 38f * unit, sheLies);
        }

        static void Meter(float x, float y, float wide, float tall, float unit, float full, float was, bool right, Color c)
        {
            full = Mathf.Clamp01(full); was = Mathf.Clamp01(was); Box(x - 3f * unit, y - 3f * unit, wide + 6f * unit, tall + 6f * unit, Dark);
            Box(right ? x + wide * (1f - was) : x, y, wide * was, tall, new Color(1f, 0.95f, 0.85f, 0.9f)); Box(right ? x + wide * (1f - full) : x, y, wide * full, tall, c);
        }

        // A small bar over the enemy's head, or a marker at the edge of the screen when he is out of sight
        void Follow(Vector3 at, float w, float h, float unit, float full)
        {
            Vector3 p = duel.View.WorldToViewportPoint(at); bool off = p.z < 0f || p.x < 0.02f || p.x > 0.98f || p.y < 0.03f || p.y > 0.97f;
            if (!off) { float wide = 74f * unit; Meter(p.x * w - wide * 0.5f, (1f - p.y) * h, wide, 5f * unit, unit * 0.6f, full, full, false, Scarlet); return; }
            float x = (p.x - 0.5f) * 2f, y = (p.y - 0.5f) * 2f; if (p.z < 0f) { x = -x; y = -1f; } float far = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y), 0.01f); Spot(w, h, x / far * 0.94f * w / h, y / far * 0.90f, 20f * unit, Scarlet);
        }

        void Title(float w, float h, float unit, string words)
        {
            if (title == null) { title = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold }; } title.fontSize = Mathf.RoundToInt(54f * unit);
            var area = new Rect(0f, h * 0.22f - 40f * unit, w, 90f * unit); area.x += 3f * unit; area.y += 3f * unit; GUI.color = new Color(0.1f, 0.05f, 0.12f, 0.8f); GUI.Label(area, words, title);
            area.x -= 3f * unit; area.y -= 3f * unit; GUI.color = new Color(1f, 0.97f, 0.90f); GUI.Label(area, words, title); GUI.color = Color.white;
        }

        static void Edges(float w, float h, float unit, float strength)
        {
            if (strength <= 0f) { return; } Color red = new Color(0.9f, 0.15f, 0.22f, 0.5f * strength); float edge = 70f * unit;
            Box(0f, 0f, w, edge, red); Box(0f, h - edge, w, edge, red); Box(0f, edge, edge, h - edge * 2f, red); Box(w - edge, edge, edge, h - edge * 2f, red);
        }

        static void Bar(float w, float y, float wide, float unit, float full, Color c)
        {
            Box(w * 0.5f - wide * 0.5f - 3f * unit, y - 3f * unit, wide + 6f * unit, 12f * unit, new Color(0.08f, 0.07f, 0.16f, 0.7f));
            Box(w * 0.5f - wide * 0.5f, y, wide * Mathf.Clamp01(full), 6f * unit, c);
        }

        static readonly string[] SpellNames = { "1  Star", "2  Stone", "3  Spirit" };

        void DrawMage(Sim sim, float w, float h, float unit)
        {
            Spot(w, h, 0f, 0f, 7f * unit, Color.white);
            float hurt = Mathf.Clamp01(1f - sim.mageHurt / 0.6f); if (sim.downT > 0f) { hurt = Mathf.Max(hurt, 0.35f); }
            Edges(w, h, unit, hurt);
            if (sim.mageOut) { Label(w * 0.5f - 130f * unit, h * 0.5f + 30f * unit, "Out for this round. Tab: play the swordsman"); } else if (sim.downT > 0f) { Label(w * 0.5f - 60f * unit, h * 0.5f + 30f * unit, "Knocked down!"); }
            Bar(w, h - 84f * unit, 300f * unit, unit, sim.ward / sim.ward_max, sim.warding ? Color.white : Teal);
            for (int i = 0; i < (int)sim.mage_hits; i++) { Box(w * 0.5f + (i - (sim.mage_hits - 1f) * 0.5f) * 26f * unit - 9f * unit, h - 108f * unit, 18f * unit, 8f * unit, i < sim.mageHealth ? new Color(1f, 0.45f, 0.55f) : new Color(0.08f, 0.07f, 0.16f, 0.6f)); }
            foreach (Foe foe in sim.foes) { if (foe.on && foe.hunter) { Warn(new Vector3(foe.at.x, foe.at.y + 0.3f, foe.at.z), foe.wind > 0f, w, h, unit); } }
            if (sim.rival != null) { for (int i = 0; i < sim.rival.stars.Length; i++) { if (sim.rival.stars[i].on && sim.rival.stars[i].high) { V at = sim.rival.StarAt(i); Warn(new Vector3(at.x, at.y, at.z), true, w, h, unit); } } if (sim.rival.y > 4f) { Warn(new Vector3(sim.rival.x, sim.rival.y + 1f, sim.rival.z), true, w, h, unit); } }
            for (int i = 0; i < Sim.SPELLS; i++)
            {
                float x = w * 0.5f + (i - 1) * 130f * unit - 58f * unit, y = h - 58f * unit; bool open = sim.spell == i;
                Box(x, y, 116f * unit, 34f * unit, new Color(0.08f, 0.07f, 0.16f, open ? 0.85f : 0.5f));
                if (open) { Box(x, y + 31f * unit, 116f * unit * (1f - Mathf.Clamp01(sim.ready[i] / sim.SpellEvery(i))), 3f * unit, Gold); }
                Label(x + 12f * unit, y + 6f * unit, SpellNames[i]);
            }
            if (help) { Panel(unit, sim, "Mouse look    WASD drift    Space up    Shift down    1 2 3 or scroll: pick a spell    Left click cast", "Right click: hold your shield, or raise it just in time to throw them back    Tab: swordsman" + Extra(sim, false)); }
        }

        // Marks an enemy coming for her, held at the edge of the screen when it is out of view
        void Warn(Vector3 at, bool striking, float w, float h, float unit)
        {
            Vector3 p = duel.View.WorldToViewportPoint(at); float x = (p.x - 0.5f) * 2f, y = (p.y - 0.5f) * 2f; if (p.z < 0f) { x = -x; y = -1f; }
            float far = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)); bool off = p.z < 0f || far > 0.94f; if (off) { x = x / Mathf.Max(far, 0.01f) * 0.94f; y = y / Mathf.Max(far, 0.01f) * 0.94f; }
            float beat = striking ? 1.6f : 1f; Spot(w, h, x * w / h, y, (off ? 20f : 9f) * beat * unit, striking ? Color.white : new Color(1f, 0.35f, 0.42f));
        }

        // Screen spots run from the middle; 1 = half the screen height.
        void DrawAim(Sim sim, float w, float h)
        {
            float size = Mathf.Max(7f, h * 0.0095f);
            for (int i = sim.queued - 1; i >= 0; i--)
            {
                Color c = sim.qBag[i] ? Gold : Color.white; c.a = i == 0 ? 0.7f : 0.4f;
                Line(w, h, sim.qX0[i], sim.qY0[i], sim.qX1[i], sim.qY1[i], size * 0.55f, c);
            }
            if (sim.drawing) { Line(w, h, sim.drawX, sim.drawY, sim.dotX, sim.dotY, size * 0.6f, sim.lineOnBag ? Gold : Color.white); }
            bool hot = sim.drawing ? sim.lineOnBag : sim.aimInReach;
            Spot(w, h, sim.dotX, sim.dotY, size * (sim.freeze > 0f ? 1.8f : 1f), hot ? Gold : Color.white);
        }

        void Line(float w, float h, float x0, float y0, float x1, float y1, float size, Color c)
        {
            int n = Mathf.Min(48, (int)(new Vector2(x1 - x0, y1 - y0).magnitude / 0.04f));
            for (int i = 0; i <= n; i++) { float k = n == 0 ? 0f : i / (float)n; Spot(w, h, Mathf.Lerp(x0, x1, k), Mathf.Lerp(y0, y1, k), size, c); }
        }

        void Spot(float w, float h, float x, float y, float size, Color c)
        {
            if (dot == null) { dot = MakeDot(); }
            float px = w * 0.5f + x * h * 0.5f, py = h * 0.5f - y * h * 0.5f, big = size * 1.5f;
            GUI.color = new Color(0f, 0f, 0f, 0.6f * c.a); GUI.DrawTexture(new Rect(px - big * 0.5f, py - big * 0.5f, big, big), dot);
            GUI.color = c; GUI.DrawTexture(new Rect(px - size * 0.5f, py - size * 0.5f, size, size), dot);
            GUI.color = Color.white;
        }

        static Texture2D MakeDot()
        {
            var picture = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++) { for (int x = 0; x < 32; x++) { picture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(15.5f - new Vector2(x - 15.5f, y - 15.5f).magnitude))); } }
            picture.Apply();
            return picture;
        }

        static void Box(float x, float y, float w, float h, Color c) { GUI.color = c; GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture); GUI.color = Color.white; }

        void Label(float x, float y, string words)
        {
            var area = new Rect(x + 1f, y + 1f, 2400f, 60f);
            GUI.color = new Color(0f, 0f, 0f, 0.7f); GUI.Label(area, words, text);
            area.x -= 1f; area.y -= 1f;
            GUI.color = Color.white; GUI.Label(area, words, text);
        }
    }
}
