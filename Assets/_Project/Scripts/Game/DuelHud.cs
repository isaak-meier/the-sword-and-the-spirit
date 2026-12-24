using SwordAndSpirit.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SwordAndSpirit.Game
{
    /// <summary>Guard bar, aiming dot and a help panel (H). A stand-in until the game has a designed interface.</summary>
    [RequireComponent(typeof(DuelController))]
    public class DuelHud : MonoBehaviour
    {
        static readonly Color Gold = new Color(1f, 0.82f, 0.25f), Teal = new Color(0.2f, 0.85f, 0.87f);

        DuelController duel; GUIStyle text; Texture2D dot;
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

            if (sim.mageMode) { DrawMage(sim, w, h, unit); return; }
            float bar = 300f * unit, y = h - 40f * unit;
            Bar(w, y, bar, unit, sim.guard / sim.guard_max, sim.blocking ? Color.white : Teal);
            if (sim.charging) { Bar(w, y - 20f * unit, bar, unit, sim.charge, sim.charge >= 1f && Mathf.Repeat(Time.time * 8f, 1f) > 0.5f ? Color.white : Gold); }
            if (sim.combo > 1) { Label(w - 130f * unit, 14f * unit, sim.combo + " hits"); }
            if (sim.dotLive) { DrawAim(sim, w, h); }
            if (duel.FeelNote.Length > 0) { Label(16f * unit, 14f * unit, duel.FeelNote); }
            if (!help) { return; }
            Panel(unit, sim, "WASD move    Space jump    Shift dash    Left click x3 combo    E overhead    Q thrust    Tab: play the mage",
                "Right click guard    In guard: hold Space, let go to super jump    T: sandbag fights " + (sim.bagFights ? "ON" : "OFF") + "    R: enemy spirits " + (sim.foesOn ? "ON" : "OFF"));
        }

        void Panel(float unit, Sim sim, string first, string second)
        {
            Box(8f * unit, 32f * unit, 850f * unit, 74f * unit, new Color(0.08f, 0.07f, 0.16f, 0.6f));
            Label(16f * unit, 36f * unit, Mathf.RoundToInt(1f / Mathf.Max(0.001f, smoothDt)) + " fps      H hides this");
            Label(16f * unit, 58f * unit, first); Label(16f * unit, 80f * unit, second);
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
            if (hurt > 0f) { Color red = new Color(0.9f, 0.15f, 0.22f, 0.5f * hurt); float edge = 70f * unit; Box(0f, 0f, w, edge, red); Box(0f, h - edge, w, edge, red); Box(0f, edge, edge, h - edge * 2f, red); Box(w - edge, edge, edge, h - edge * 2f, red); }
            if (sim.downT > 0f) { Label(w * 0.5f - 60f * unit, h * 0.5f + 30f * unit, "Knocked down!"); }
            Bar(w, h - 84f * unit, 300f * unit, unit, sim.ward / sim.ward_max, sim.warding ? Color.white : Teal);
            for (int i = 0; i < (int)sim.mage_hits; i++) { Box(w * 0.5f + (i - (sim.mage_hits - 1f) * 0.5f) * 26f * unit - 9f * unit, h - 108f * unit, 18f * unit, 8f * unit, i < sim.mageHealth ? new Color(1f, 0.45f, 0.55f) : new Color(0.08f, 0.07f, 0.16f, 0.6f)); }
            foreach (Foe foe in sim.foes) { if (foe.on && foe.hunter) { Warn(foe, w, h, unit); } }
            for (int i = 0; i < Sim.SPELLS; i++)
            {
                float x = w * 0.5f + (i - 1) * 130f * unit - 58f * unit, y = h - 58f * unit; bool open = sim.spell == i;
                Box(x, y, 116f * unit, 34f * unit, new Color(0.08f, 0.07f, 0.16f, open ? 0.85f : 0.5f));
                if (open) { Box(x, y + 31f * unit, 116f * unit * (1f - Mathf.Clamp01(sim.ready[i] / sim.SpellEvery(i))), 3f * unit, Gold); }
                Label(x + 12f * unit, y + 6f * unit, SpellNames[i]);
            }
            if (help) { Panel(unit, sim, "Mouse look    WASD drift    Space up    Shift down    1 2 3 or scroll: pick a spell    Left click cast", "Right click: hold your shield, or raise it just in time to throw them back    Tab: swordsman    R: enemy spirits " + (sim.foesOn ? "ON" : "OFF")); }
        }

        // Marks an enemy coming for her, held at the edge of the screen when it is out of view
        void Warn(Foe foe, float w, float h, float unit)
        {
            Vector3 p = duel.View.WorldToViewportPoint(new Vector3(foe.at.x, foe.at.y + 0.3f, foe.at.z)); float x = (p.x - 0.5f) * 2f, y = (p.y - 0.5f) * 2f; if (p.z < 0f) { x = -x; y = -1f; }
            float far = Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)); bool off = p.z < 0f || far > 0.94f; if (off) { x = x / Mathf.Max(far, 0.01f) * 0.94f; y = y / Mathf.Max(far, 0.01f) * 0.94f; }
            float beat = foe.wind > 0f ? 1.6f : 1f; Spot(w, h, x * w / h, y, (off ? 20f : 9f) * beat * unit, foe.wind > 0f ? Color.white : new Color(1f, 0.35f, 0.42f));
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
